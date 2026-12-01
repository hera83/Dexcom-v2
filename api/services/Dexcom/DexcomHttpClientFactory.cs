using System.Net;
using System.Net.Http.Headers;

namespace api.Services.Dexcom;

// Serveren kommer fra Dexcom:BaseUrl. Timeout og User-Agent er faste (se api/.claude/CLAUDE.md).
public class DexcomHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    /// <summary>Navnet på den navngivne HttpClient.</summary>
    public const string ClientName = "Dexcom";

    /// <summary>Samme timeout som xDrip4iOS.</summary>
    public const int RequestTimeoutSeconds = 30;

    // En neutral værdi: servicen udgiver sig ikke for at være Dexcoms app.
    private const string UserAgent = "ShareWebServicesClient/1.0";

    public HttpClient Create(DexcomSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
        {
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomErrorKind.Configuration, "Dexcom:BaseUrl er ikke sat.");
        }

        // Kun https, fordi brugerens Dexcom-adgangskode sendes i login-kaldene.
        if (!Uri.TryCreate(settings.BaseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var baseAddress) ||
            baseAddress.Scheme != Uri.UriSchemeHttps)
        {
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomErrorKind.Configuration,
                "Dexcom:BaseUrl er ikke en gyldig https-adresse.");
        }

        var client = httpClientFactory.CreateClient(ClientName);
        client.BaseAddress = baseAddress;
        client.Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        return client;
    }
}
