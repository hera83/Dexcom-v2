namespace api.Managers.FamilyMembers.Dtos;

/// <summary>Et nyt Dexcom-login til et medlem. Navnet rettes med UpdateMemberDto.</summary>
public class UpdateMemberLoginDto
{
    /// <summary>Nyt Dexcom-brugernavn, eller null for det gemte konto-id.</summary>
    public string? AccountName { get; set; }

    /// <summary>Adgangskoden (ny eller den samme). Login tjekkes altid hos Dexcom.</summary>
    public string Password { get; set; } = string.Empty;
}
