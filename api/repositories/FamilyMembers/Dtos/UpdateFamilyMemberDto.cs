namespace api.Repositories.FamilyMembers.Dtos;

public class UpdateFamilyMemberDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Nyt Dexcom-brugernavn, eller null for uændret.</summary>
    public string? AccountName { get; set; }

    /// <summary>Ny Dexcom-adgangskode, eller null for uændret.</summary>
    public string? Password { get; set; }

    /// <summary>En ny session efter et godkendt login. Når den er sat, bliver medlemmet aktivt.</summary>
    public Guid? SessionId { get; set; }
}
