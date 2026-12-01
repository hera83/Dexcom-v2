using System.Globalization;
using api.Services.Dexcom.Dtos.Publisher;
using Microsoft.AspNetCore.WebUtilities;

namespace api.Services.Dexcom;

// Gruppen Publisher: kald med en session fra LoginPublisherAccountByIdAsync. Session-id'et står i query-strengen.
public partial class DexcomService
{
    private const int MaxMinutes = 1440;
    private const int MaxReadings = 288;

    // Grænserne for følgerens alarmer i en invitation. 39 og 401 er Dexcoms egne yderværdier (under LOW og over HIGH).
    private const int MinAlertValue = 39;
    private const int MaxAlertValue = 401;
    private static readonly TimeSpan MaxAlertDelay = TimeSpan.FromHours(24);

    public async Task<IReadOnlyList<ReadPublisherLatestGlucoseValuesResponseDto>> ReadPublisherLatestGlucoseValuesAsync(
        Guid sessionId,
        ReadPublisherLatestGlucoseValuesRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireId(sessionId, nameof(sessionId));
        RequireRange(request.Minutes, 1, MaxMinutes, nameof(request.Minutes));
        RequireRange(request.MaxCount, 1, MaxReadings, nameof(request.MaxCount));

        const string path = "Publisher/ReadPublisherLatestGlucoseValues";
        var relativeUrl = WithSession(path, sessionId,
            ("minutes", request.Minutes.ToString(CultureInfo.InvariantCulture)),
            ("maxCount", request.MaxCount.ToString(CultureInfo.InvariantCulture)));

        var (statusCode, payload) = await PostAsync(path, relativeUrl, body: null, isLogin: false, [], cancellationToken);
        return Deserialize<List<ReadPublisherLatestGlucoseValuesResponseDto>>(payload, path, statusCode);
    }

    public async Task<bool> IsRemoteMonitoringSessionActiveAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        RequireId(sessionId, nameof(sessionId));

        const string path = "Publisher/IsRemoteMonitoringSessionActive";
        var (statusCode, payload) = await PostAsync(path, WithSession(path, sessionId), body: null, isLogin: false, [], cancellationToken);
        return ReadBoolean(payload, path, statusCode);
    }

    public async Task<IReadOnlyList<ListPublisherAccountSubscriptionsResponseDto>> ListPublisherAccountSubscriptionsAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        RequireId(sessionId, nameof(sessionId));

        const string path = "Publisher/ListPublisherAccountSubscriptions";
        var (statusCode, payload) = await PostAsync(path, WithSession(path, sessionId), body: null, isLogin: false, [], cancellationToken);
        return Deserialize<List<ListPublisherAccountSubscriptionsResponseDto>>(payload, path, statusCode);
    }

    public async Task<bool> DoesContactExistByNameAsync(
        Guid sessionId,
        DoesContactExistByNameRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireId(sessionId, nameof(sessionId));

        // Navnet sendes præcis som givet: Dexcom skelner ikke mellem store og små bogstaver, men mellemrum før og efter
        // tæller med ("Christina" fandt ikke "Christina " i testen 2026-11-11). Navnet er persondata og maskeres i fejltekster.
        var contactName = RequireText(request.ContactName, nameof(request.ContactName));
        const string path = "Publisher/DoesContactExistByName";
        var (statusCode, payload) = await PostAsync(path, WithSession(path, sessionId, ("contactName", contactName)),
            body: null, isLogin: false, [contactName], cancellationToken);
        return ReadBoolean(payload, path, statusCode);
    }

    public async Task<Guid> CreateContactAsync(Guid sessionId, CreateContactRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireId(sessionId, nameof(sessionId));

        // Navnet sendes præcis som givet, så det er det samme navn, DoesContactExistByNameAsync slår op.
        // Navn og e-mailadresse er persondata, så de maskeres, hvis Dexcom gentager dem i en fejltekst.
        var contactName = RequireText(request.ContactName, nameof(request.ContactName));
        var emailAddress = RequireEmail(request.EmailAddress, nameof(request.EmailAddress));
        const string path = "Publisher/CreateContact";
        var (statusCode, payload) = await PostAsync(path,
            WithSession(path, sessionId, ("contactName", contactName), ("emailAddress", emailAddress)),
            body: null, isLogin: false, [contactName, emailAddress], cancellationToken);
        return RequireNewIdentifier(ReadIdentifier(payload, path, statusCode), path, statusCode);
    }

    public async Task<Guid> CreateSubscriptionInvitationAsync(
        Guid sessionId,
        Guid contactId,
        CreateSubscriptionInvitationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireId(sessionId, nameof(sessionId));
        RequireId(contactId, nameof(contactId));
        var displayName = RequireText(request.DisplayName, nameof(request.DisplayName));
        RequireAlertSettings(request.AlertSettings);

        // Dto'en er body'en. Visningsnavnet står i invitationens e-mail og maskeres i fejltekster.
        const string path = "Publisher/CreateSubscriptionInvitation";
        var (statusCode, payload) = await PostAsync(path, WithSession(path, sessionId, ("contactId", contactId.ToString())),
            request, isLogin: false, [displayName], cancellationToken);
        return RequireNewIdentifier(ReadIdentifier(payload, path, statusCode), path, statusCode);
    }

    public async Task<bool> DeleteContactAsync(Guid sessionId, Guid contactId, CancellationToken cancellationToken = default)
    {
        RequireId(sessionId, nameof(sessionId));
        RequireId(contactId, nameof(contactId));

        // En kontakt, der allerede er slettet, giver false ligesom "ikke fundet" i de andre services.
        const string path = "Publisher/DeleteContact";
        var expectedErrorCode = await PostExpectingErrorAsync(path, WithSession(path, sessionId, ("contactId", contactId.ToString())),
            ContactDeletedCodes, cancellationToken);
        return expectedErrorCode is null;
    }

    // Tjekkes før kaldet, så en invitation aldrig sendes med alarmer, følgerens app ikke kan bruge.
    private static void RequireAlertSettings(AlertSettingsDto? settings)
    {
        const string name = nameof(CreateSubscriptionInvitationRequestDto.AlertSettings);
        if (settings is null)
        {
            throw InvalidArgument($"{name} mangler.");
        }

        RequireAlert(settings.HighAlert, 1, $"{name}.{nameof(AlertSettingsDto.HighAlert)}");
        RequireAlert(settings.LowAlert, 2, $"{name}.{nameof(AlertSettingsDto.LowAlert)}");
        RequireAlert(settings.FixedLowAlert, 3, $"{name}.{nameof(AlertSettingsDto.FixedLowAlert)}");
        RequireAlert(settings.NoDataAlert, 4, $"{name}.{nameof(AlertSettingsDto.NoDataAlert)}");
    }

    private static void RequireAlert(AlertDto? alert, int alertType, string name)
    {
        if (alert is null)
        {
            throw InvalidArgument($"{name} mangler.");
        }

        if (alert.AlertType != alertType)
        {
            throw InvalidArgument($"{name}.AlertType skal være {alertType} (var {alert.AlertType}).");
        }

        RequireRange(alert.MinValue, MinAlertValue, MaxAlertValue, $"{name}.MinValue");
        RequireRange(alert.MaxValue, MinAlertValue, MaxAlertValue, $"{name}.MaxValue");
        if (alert.MinValue > alert.MaxValue)
        {
            throw InvalidArgument($"{name}.MinValue må ikke være større end MaxValue ({alert.MinValue} > {alert.MaxValue}).");
        }

        RequireDuration(alert.AlarmDelay, MaxAlertDelay, $"{name}.AlarmDelay");
        RequireDuration(alert.RealarmDelay, MaxAlertDelay, $"{name}.RealarmDelay");
        RequireText(alert.Sound, $"{name}.Sound");
    }

    private static string WithSession(string path, Guid sessionId, params (string Name, string Value)[] parameters)
    {
        var query = new Dictionary<string, string?> { ["sessionId"] = sessionId.ToString() };
        foreach (var (name, value) in parameters)
        {
            query[name] = value;
        }

        return QueryHelpers.AddQueryString(path, query);
    }
}
