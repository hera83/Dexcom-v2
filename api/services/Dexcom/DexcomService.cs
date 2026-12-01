using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using api.Services.Dexcom.Dtos.Errors;
using api.Services.Dexcom.Interfaces;

namespace api.Services.Dexcom;

// Full pattern, hvor konfigurationen kun er serveren (Dexcom:BaseUrl og Dexcom:ApplicationId, se api/.claude/CLAUDE.md):
// login og session følger med hvert kald, så servicen kan bruges af flere brugere. Den er tilstandsløs og prøver aldrig
// et kald igen, fordi gentagne fejl-logins låser brugerens Dexcom-konto i ca. 10-15 minutter. De public metoder ligger
// i en partial-fil pr. gruppe.
public partial class DexcomService(
    IDexcomConfigurationProvider configurationProvider,
    DexcomHttpClientFactory httpClientFactory) : IDexcomService
{
    private const string InvalidCredentialsMessage = "Dexcom afviste login: forkert brugernavn, konto-id eller adgangskode.";
    private const int MaxDexcomMessageLength = 300;

    // Dexcom svarer i PascalCase og forventer camelCase i login-bodies. Invitationens body er PascalCase via
    // [JsonPropertyName] på Dto'erne. Tal kan komme som tekst (det skete i 2021).
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new DexcomDateJsonConverter(), new GlucoseTrendJsonConverter(), new DexcomDurationJsonConverter() }
    };

    // Body'en på kald uden data i body'en. Den sendes som {}, ligesom pydexcom gør.
    private static readonly object EmptyBody = new();

    private static readonly HashSet<string> InvalidCredentialsCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SSO_AuthenticatePasswordInvalid",
        "SSO_AuthenticateAccountNotFound",
        "AccountPasswordInvalid"
    };

    private static readonly HashSet<string> SessionExpiredCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SessionIdNotFound",
        "SessionNotValid"
    };

    // Dexcoms svar, når en kontakt slettes igen (set i testen 2026-11-11). DeleteContactAsync giver så false.
    private static readonly HashSet<string> ContactDeletedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ContactAlreadyDeleted"
    };

    // GET uden body. Kun General/SystemUtcTime, som ikke kræver login.
    private async Task<(HttpStatusCode StatusCode, string Payload)> GetAsync(string path, CancellationToken cancellationToken)
    {
        var response = await CallAsync(HttpMethod.Get, path, path, body: null, isLogin: false, [], expectedErrorCodes: null, cancellationToken);
        return (response.StatusCode, response.Payload);
    }

    // POST med en JSON-body. Uden body sendes {}.
    private async Task<(HttpStatusCode StatusCode, string Payload)> PostAsync(
        string path,
        string relativeUrl,
        object? body,
        bool isLogin,
        IReadOnlyCollection<string?> sensitiveValues,
        CancellationToken cancellationToken)
    {
        var response = await CallAsync(HttpMethod.Post, path, relativeUrl, body ?? EmptyBody, isLogin, sensitiveValues, expectedErrorCodes: null, cancellationToken);
        return (response.StatusCode, response.Payload);
    }

    // POST uden body, hvor bestemte Dexcom-koder er et forventet udfald (fx en kontakt, der allerede er slettet).
    // Giver koden i stedet for en exception, så metoden kan returnere false. null betyder, at kaldet lykkedes.
    private async Task<string?> PostExpectingErrorAsync(
        string path,
        string relativeUrl,
        IReadOnlySet<string> expectedErrorCodes,
        CancellationToken cancellationToken)
    {
        var response = await CallAsync(HttpMethod.Post, path, relativeUrl, EmptyBody, isLogin: false, [], expectedErrorCodes, cancellationToken);
        return response.ExpectedErrorCode;
    }

    // Alle kald går herigennem. path er endpointet uden query-streng og er det eneste af URL'en, der kommer i
    // fejlbeskeder, fordi session-id'et står i query-strengen. sensitiveValues (fx brugerens login) maskeres i Dexcoms fejltekst.
    private async Task<(HttpStatusCode StatusCode, string Payload, string? ExpectedErrorCode)> CallAsync(
        HttpMethod method,
        string path,
        string relativeUrl,
        object? body,
        bool isLogin,
        IReadOnlyCollection<string?> sensitiveValues,
        IReadOnlySet<string>? expectedErrorCodes,
        CancellationToken cancellationToken)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings);
        using var message = new HttpRequestMessage(method, relativeUrl);
        if (body is not null)
        {
            message.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
        }

        using var response = await SendAsync(client, message, path, cancellationToken);
        var expectedErrorCode = await EnsureSuccessAsync(response, path, isLogin, sensitiveValues, expectedErrorCodes, cancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken), expectedErrorCode);
    }

    // Application ID'et fra Dexcom:ApplicationId, som begge login-kald sender med. Det tjekkes før kaldet,
    // så en forkert indstilling aldrig når Dexcom og aldrig kan tælle mod brugerens kontolås.
    private async Task<string> GetApplicationIdAsync(CancellationToken cancellationToken)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(settings.ApplicationId))
        {
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomErrorKind.Configuration, "Dexcom:ApplicationId er ikke sat.");
        }

        return Guid.TryParse(settings.ApplicationId.Trim(), out var applicationId) && applicationId != Guid.Empty
            ? applicationId.ToString()
            : throw new DexcomException(HttpStatusCode.InternalServerError, DexcomErrorKind.Configuration,
                "Dexcom:ApplicationId er ikke et gyldigt id (GUID).");
    }

    // Netværksfejl og timeouts bliver til 502/504. Kalderens egen annullering sendes videre uændret.
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, string path, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.Unavailable,
                $"Kunne ikke forbinde til Dexcom Share ({client.BaseAddress?.Host}) på {path}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DexcomException(HttpStatusCode.GatewayTimeout, DexcomErrorKind.Unavailable,
                $"Dexcom Share svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder på {path}.");
        }
    }

    // Giver null ved succes og Dexcoms kode, hvis den er en af expectedErrorCodes. Alle andre fejl kastes.
    private static async Task<string?> EnsureSuccessAsync(
        HttpResponseMessage response,
        string path,
        bool isLogin,
        IReadOnlyCollection<string?> sensitiveValues,
        IReadOnlySet<string>? expectedErrorCodes,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return null;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        ErrorResponseDto? error = null;
        try
        {
            error = JsonSerializer.Deserialize<ErrorResponseDto>(raw, JsonOptions);
        }
        catch (JsonException)
        {
            // Body'en er ikke Dexcoms fejlformat (fx HTML fra Cloudflare eller en tom body).
        }

        var code = error?.Code?.Trim();
        if (code is not null && expectedErrorCodes?.Contains(code) == true)
        {
            return code;
        }

        throw TranslateError(response.StatusCode, code, error?.Message, path, isLogin, sensitiveValues);
    }

    // Oversættelsen afviger bevidst fra services.md regel 15 (se Documents/Dexcom.md): login og session er kalderens
    // input, så de giver 400, en låst konto giver 429, og Dexcom bruger HTTP 500 til alle fejl, så ukendte koder giver 502.
    private static DexcomException TranslateError(
        HttpStatusCode upstream,
        string? code,
        string? dexcomMessage,
        string path,
        bool isLogin,
        IReadOnlyCollection<string?> sensitiveValues)
    {
        if (!string.IsNullOrEmpty(code))
        {
            var safeCode = CodePattern().IsMatch(code) ? code : null;

            if (InvalidCredentialsCodes.Contains(code) ||
                (code.Equals("SSO_InternalError", StringComparison.OrdinalIgnoreCase) &&
                 dexcomMessage?.Contains("Cannot Authenticate", StringComparison.OrdinalIgnoreCase) == true))
            {
                return new DexcomException(HttpStatusCode.BadRequest, DexcomErrorKind.InvalidCredentials, InvalidCredentialsMessage, upstream, safeCode);
            }

            // Dexcom staver koden både "…Exceeded" og "…Exceeed".
            if (code.StartsWith("SSO_AuthenticateMaxAttemptsExcee", StringComparison.OrdinalIgnoreCase))
            {
                return new DexcomException(HttpStatusCode.TooManyRequests, DexcomErrorKind.AccountLocked,
                    "Dexcom har låst kontoen efter for mange forkerte login-forsøg. Vent ca. 15 minutter, før der logges ind igen.", upstream, safeCode);
            }

            if (SessionExpiredCodes.Contains(code))
            {
                return new DexcomException(HttpStatusCode.BadRequest, DexcomErrorKind.SessionExpired,
                    $"Dexcom-sessionen er udløbet eller ugyldig ({safeCode}) på {path}. Log ind igen.", upstream, safeCode);
            }

            if (code.Equals("InvalidArgument", StringComparison.OrdinalIgnoreCase))
            {
                return new DexcomException(HttpStatusCode.BadRequest, DexcomErrorKind.InvalidArgument,
                    $"Dexcom afviste et argument på {path}{Describe(dexcomMessage, sensitiveValues)}", upstream, safeCode);
            }

            if (code.Equals("ContactNameAlreadyExists", StringComparison.OrdinalIgnoreCase))
            {
                return new DexcomException(HttpStatusCode.Conflict, DexcomErrorKind.ContactNameAlreadyExists,
                    $"Kontoen har allerede en kontakt med det navn ({path}). Vælg et andet navn, eller brug den eksisterende kontakt.", upstream, safeCode);
            }

            // DeleteContact giver false for koden (se ContactDeletedCodes). Andre endpoints får 404.
            if (code.Equals("ContactAlreadyDeleted", StringComparison.OrdinalIgnoreCase))
            {
                return new DexcomException(HttpStatusCode.NotFound, DexcomErrorKind.ContactNotFound,
                    $"Kontakten er slettet hos Dexcom ({path}).", upstream, safeCode);
            }

            return new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.Unknown,
                $"Dexcom svarede {(int)upstream} med fejlkoden {safeCode ?? "(ukendt format)"} på {path}{Describe(dexcomMessage, sensitiveValues)}",
                upstream, safeCode);
        }

        return upstream switch
        {
            // Et login har ingen session, så 401 betyder her et afvist login. Det må ikke ligne en udløbet session,
            // for så ville en kalder logge ind igen og igen og låse kontoen.
            HttpStatusCode.Unauthorized when isLogin => new DexcomException(HttpStatusCode.BadRequest, DexcomErrorKind.InvalidCredentials,
                InvalidCredentialsMessage, upstream),
            HttpStatusCode.Unauthorized => new DexcomException(HttpStatusCode.BadRequest, DexcomErrorKind.SessionExpired,
                $"Dexcom afviste sessionen (401) på {path}. Log ind igen.", upstream),
            HttpStatusCode.TooManyRequests => new DexcomException(HttpStatusCode.TooManyRequests, DexcomErrorKind.Unavailable,
                $"Dexcom begrænser antallet af kald (429) på {path}. Vent lidt, før der kaldes igen.", upstream),
            _ => new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.Unknown,
                $"Dexcom svarede {(int)upstream} uden en fejlkode på {path}.", upstream)
        };
    }

    // Dexcom svarer med et id som JSON-streng ("…"). Et id uden anførselstegn accepteres også.
    private static Guid ReadIdentifier(string payload, string path, HttpStatusCode statusCode) =>
        Guid.TryParse(Unquote(payload), out var id)
            ? id
            : throw new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.InvalidResponse,
                $"Uventet svar fra Dexcom på {path}: forventede et id.", statusCode);

    // Dexcom svarer true eller false, både som JSON og som ren tekst.
    private static bool ReadBoolean(string payload, string path, HttpStatusCode statusCode) =>
        bool.TryParse(Unquote(payload), out var value)
            ? value
            : throw new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.InvalidResponse,
                $"Uventet svar fra Dexcom på {path}: forventede true eller false.", statusCode);

    private static string Unquote(string payload)
    {
        var text = payload.Trim();
        return text.Length >= 2 && text[0] == '"' && text[^1] == '"' ? text[1..^1].Trim() : text;
    }

    private static T Deserialize<T>(string payload, string path, HttpStatusCode statusCode)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.InvalidResponse,
                $"Uventet svar fra Dexcom på {path}: kunne ikke læses som {TypeName(typeof(T))}. {ex.Message}", statusCode);
        }
    }

    private static DexcomException InvalidCredentials(HttpStatusCode statusCode) =>
        new(HttpStatusCode.BadRequest, DexcomErrorKind.InvalidCredentials, InvalidCredentialsMessage, statusCode);

    // Et nyt id må ikke være nul-GUID'en. Så har Dexcom ikke oprettet noget, og kalderen må ikke bruge id'et.
    private static Guid RequireNewIdentifier(Guid id, string path, HttpStatusCode statusCode) =>
        id != Guid.Empty
            ? id
            : throw new DexcomException(HttpStatusCode.BadGateway, DexcomErrorKind.InvalidResponse,
                $"Uventet svar fra Dexcom på {path}: id'et var nul-GUID'en.", statusCode);

    // Validering før kaldet, så fejl i input aldrig når Dexcom og aldrig tæller mod kontolåsen.
    private static string RequireText(string? value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw InvalidArgument($"{name} mangler.") : value;

    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
        {
            throw InvalidArgument($"{name} mangler (nul-GUID).");
        }
    }

    private static void RequireRange(int value, int min, int max, string name)
    {
        if (value < min || value > max)
        {
            throw InvalidArgument($"{name} skal være mellem {min} og {max} (var {value}).");
        }
    }

    // Kun selve adressen (uden visningsnavn). Adressen er persondata og kommer ikke med i fejlbeskeden.
    private static string RequireEmail(string? value, string name)
    {
        var email = RequireText(value, name).Trim();
        return MailAddress.TryCreate(email, out var address) && address.Address == email
            ? email
            : throw InvalidArgument($"{name} er ikke en gyldig e-mailadresse.");
    }

    private static void RequireDuration(TimeSpan value, TimeSpan max, string name)
    {
        if (value < TimeSpan.Zero || value > max)
        {
            throw InvalidArgument($"{name} skal være mellem 0 og {max.TotalHours:0} timer (var {DexcomDurationJsonConverter.Format(value)}).");
        }
    }

    private static DexcomException InvalidArgument(string message) =>
        new(HttpStatusCode.BadRequest, DexcomErrorKind.InvalidArgument, message);

    // Dexcoms fejltekst kan indeholde id'er, e-mailadresser, telefonnumre eller brugerens login. Alt det maskeres.
    private static string Describe(string? dexcomMessage, IReadOnlyCollection<string?> sensitiveValues)
    {
        if (string.IsNullOrWhiteSpace(dexcomMessage))
        {
            return ".";
        }

        var masked = dexcomMessage.Trim();
        foreach (var value in sensitiveValues)
        {
            if (!string.IsNullOrEmpty(value))
            {
                masked = masked.Replace(value, "***", StringComparison.OrdinalIgnoreCase);
            }
        }

        masked = GuidPattern().Replace(masked, "<id>");
        masked = EmailPattern().Replace(masked, "<e-mail>");
        masked = LongNumberPattern().Replace(masked, "<nummer>");
        if (masked.Length > MaxDexcomMessageLength)
        {
            masked = masked[..MaxDexcomMessageLength] + "…";
        }

        return $": {masked}";
    }

    private static string TypeName(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(TypeName))}>"
            : type.Name;

    [GeneratedRegex(@"^[A-Za-z0-9_.\-]{1,100}$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();

    [GeneratedRegex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}|\b[0-9a-fA-F]{32}\b", RegexOptions.CultureInvariant)]
    private static partial Regex GuidPattern();

    [GeneratedRegex(@"[^\s@""'<>()\[\],;:]+@[^\s@""'<>()\[\],;:]+", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"\+?\d{8,}", RegexOptions.CultureInvariant)]
    private static partial Regex LongNumberPattern();
}
