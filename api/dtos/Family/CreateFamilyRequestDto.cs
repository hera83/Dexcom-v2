using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

public class CreateFamilyRequestDto
{
    /// <summary>Medlemmets navn i familien, fx Emma. Unikt i familien.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sensorbærerens Dexcom-brugernavn, e-mail eller telefonnummer med + og landekode (fx +4512345678).</summary>
    [Required]
    [StringLength(200)]
    public string AccountName { get; set; } = string.Empty;

    /// <summary>Dexcom-adgangskoden. Gemmes krypteret og vises aldrig igen.</summary>
    [Required]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;
}
