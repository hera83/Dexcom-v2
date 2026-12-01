namespace api.Repositories.FamilyMembers.Dtos;

/// <summary>
/// Medlemmets dekrypterede Dexcom-login og session. Kun til manageren, der logger ind hos Dexcom.
/// Må aldrig logges eller sendes i et svar. Et felt er null, hvis det mangler eller ikke kan dekrypteres.
/// </summary>
public class FamilyMemberCredentialsDto
{
    public Guid Id { get; set; }
    public Guid DexcomAccountId { get; set; }
    public string? AccountName { get; set; }
    public string? Password { get; set; }
    public Guid? SessionId { get; set; }
}
