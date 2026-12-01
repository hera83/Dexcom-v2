namespace api.Managers.FamilyMembers.Dtos;

public class UpdateMemberDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Nyt Dexcom-brugernavn, eller null for uændret. Kræver Password.</summary>
    public string? AccountName { get; set; }

    /// <summary>Adgangskoden (ny eller den samme), eller null. Når den er sat, tjekkes login hos Dexcom.</summary>
    public string? Password { get; set; }
}
