using api.Managers.FamilyMembers.Dtos;

namespace api.Managers.FamilyMembers.Interfaces;

/// <summary>
/// Familiens medlemmer: login hos Dexcom og hentning af glukoseværdier til app.db. Se Documents/FamilyMembers.md.
/// </summary>
public interface IFamilyMemberManager
{
    /// <summary>
    /// Tjekker login hos Dexcom, opretter medlemmet som aktivt og henter det seneste døgns værdier.
    /// </summary>
    Task<CreateMemberResultDto> CreateAsync(Guid apiKeyId, CreateMemberDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retter det, der ikke har med login at gøre (navnet). Kalder ikke Dexcom.
    /// </summary>
    Task<UpdateMemberResultDto> UpdateAsync(Guid apiKeyId, Guid id, UpdateMemberDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Giver medlemmet et nyt Dexcom-login: login tjekkes hos Dexcom, medlemmet bliver aktivt, og det manglende fra det
    /// seneste døgn hentes. Navnet ændres ikke. Intet ændres, hvis login fejler.
    /// </summary>
    Task<UpdateMemberLoginResultDto> UpdateLoginAsync(Guid apiKeyId, Guid id, UpdateMemberLoginDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Id'erne på de medlemmer, der skal hentes nu: aktive, hvis næste hentning er nået, og passive, hvis det er tid til
    /// et nyt automatisk login-forsøg. Kun medlemmer, hvis nøgle er aktiv og ikke udløbet.
    /// </summary>
    Task<List<Guid>> GetDueForSyncAsync(SyncSettingsDto settings, CancellationToken cancellationToken = default);

    /// <summary>
    /// Henter medlemmets nye værdier fra Dexcom med ét kald (to ved en udløbet session) og beregner næste hentning.
    /// Et passivt medlem får ét login-forsøg. Afvises login, bliver medlemmet passivt.
    /// </summary>
    Task<SyncResult> SyncAsync(Guid memberId, SyncSettingsDto settings, CancellationToken cancellationToken = default);

    /// <summary>Medlemmets gemte værdier i perioden, ældste først, eller null, hvis medlemmet ikke findes i familien.</summary>
    Task<MemberValuesDto?> GetValuesAsync(Guid apiKeyId, Guid memberId, GetValuesDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Statistik for medlemmets gemte værdier i perioden: andelen i, under og over Low-High, gennemsnit, spredning, CV og GMI.
    /// null, hvis medlemmet ikke findes i familien.
    /// </summary>
    Task<MemberStatisticsDto?> GetStatisticsAsync(Guid apiKeyId, Guid memberId, GetStatisticsDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Følgerne og invitationerne på medlemmets Dexcom-konto, hentet fra Dexcom med medlemmets gemte session.
    /// Udfald: Success, MemberNotFound eller MemberPassive.
    /// </summary>
    Task<GetFollowersResultDto> GetFollowersAsync(Guid apiKeyId, Guid memberId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tjekker kontaktnavnet, opretter kontakten og inviterer den som følger. Dexcom sender invitationen som e-mail med det samme.
    /// Fejler invitationen, slettes kontakten igen. Udfald: Success, MemberNotFound, MemberPassive eller ContactNameAlreadyExists.
    /// </summary>
    Task<InviteFollowerResultDto> InviteFollowerAsync(Guid apiKeyId, Guid memberId, InviteFollowerDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sletter en følger eller invitation, der står i medlemmets følgerliste. Følgeren får hverken data eller alarmer mere.
    /// Udfald: Success, MemberNotFound, MemberPassive eller FollowerNotFound.
    /// </summary>
    Task<FollowerResult> DeleteFollowerAsync(Guid apiKeyId, Guid memberId, Guid contactId, CancellationToken cancellationToken = default);
}
