namespace api.Repositories.FamilyMembers.Dtos;

/// <summary>Et nyt, aktivt medlem med et login, Dexcom har godkendt. Login og session krypteres af repositoriet.</summary>
public class CreateFamilyMemberDto
{
    public Guid ApiKeyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public Guid DexcomAccountId { get; set; }
    public Guid SessionId { get; set; }

    /// <summary>Hvornår workeren tidligst må hente medlemmet.</summary>
    public DateTime NextSyncAtUtc { get; set; }
}
