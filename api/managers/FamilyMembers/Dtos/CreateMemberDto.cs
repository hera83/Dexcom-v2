namespace api.Managers.FamilyMembers.Dtos;

public class CreateMemberDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Sensorbærerens Dexcom-brugernavn, e-mail eller telefonnummer med + og landekode.</summary>
    public string AccountName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
