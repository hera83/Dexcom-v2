using api.Services.Dexcom.Dtos.General;
using api.Services.Dexcom.Dtos.Publisher;

namespace api.Services.Dexcom.Interfaces;

/// <summary>
/// Dexcom Share (uofficielt API, serveren uden for USA). Tilstandsløs: login og session følger med hvert kald,
/// og servicen prøver aldrig et kald igen. Alle fejl kastes som DexcomException (se Documents/Dexcom.md).
/// </summary>
public interface IDexcomService
{
    /// <summary>Dexcom-serverens tid. Kræver ingen session.</summary>
    Task<GetSystemUtcTimeResponseDto> GetSystemUtcTimeAsync(CancellationToken cancellationToken = default);

    /// <summary>Login trin 1: giver konto-id'et for et brugernavn, en e-mail eller et telefonnummer.</summary>
    Task<Guid> AuthenticatePublisherAccountAsync(AuthenticatePublisherAccountRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Login trin 2: giver et session-id (gyldigt i højst ca. 24 timer).</summary>
    Task<Guid> LoginPublisherAccountByIdAsync(LoginPublisherAccountByIdRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>De seneste glukoseværdier. En tom liste er et normalt svar.</summary>
    Task<IReadOnlyList<ReadPublisherLatestGlucoseValuesResponseDto>> ReadPublisherLatestGlucoseValuesAsync(
        Guid sessionId,
        ReadPublisherLatestGlucoseValuesRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>Om kontoen har en aktiv fjernovervågning (upload fra en modtager eller app).</summary>
    Task<bool> IsRemoteMonitoringSessionActiveAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Kontoens følgere og invitationer. Indeholder persondata.</summary>
    Task<IReadOnlyList<ListPublisherAccountSubscriptionsResponseDto>> ListPublisherAccountSubscriptionsAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>Om kontoen har en kontakt med det navn (uden forskel på store og små bogstaver, men mellemrum tæller med).</summary>
    Task<bool> DoesContactExistByNameAsync(
        Guid sessionId,
        DoesContactExistByNameRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>Opretter en kontakt (kommende følger) og giver kontakt-id'et. Sender ingen e-mail. Tjek først med DoesContactExistByNameAsync.</summary>
    Task<Guid> CreateContactAsync(Guid sessionId, CreateContactRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inviterer kontakten som følger og giver subscription-id'et. Dexcom sender en e-mail med invitationen
    /// til kontaktens adresse. Følgeren ser først data, når invitationen er accepteret i Dexcom Follow.
    /// </summary>
    Task<Guid> CreateSubscriptionInvitationAsync(
        Guid sessionId,
        Guid contactId,
        CreateSubscriptionInvitationRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sletter kontakten og dermed følgeren eller invitationen med det samme. Følgeren får hverken data eller alarmer mere.
    /// </summary>
    Task<bool> DeleteContactAsync(Guid sessionId, Guid contactId, CancellationToken cancellationToken = default);
}
