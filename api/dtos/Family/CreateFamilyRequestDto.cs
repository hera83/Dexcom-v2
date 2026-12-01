using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

[Description("Et nyt medlem med medlemmets eget Dexcom-login. Login tjekkes hos Dexcom, før medlemmet gemmes.")]
public class CreateFamilyRequestDto
{
    [Description("Medlemmets navn i familien, fx Emma. Unikt i familien.")]
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Description("Sensorbærerens Dexcom-brugernavn, e-mail eller telefonnummer med + og landekode (fx +4512345678).")]
    [Required]
    [StringLength(200)]
    public string AccountName { get; set; } = string.Empty;

    [Description("Dexcom-adgangskoden. Gemmes krypteret og vises aldrig igen.")]
    [Required]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;
}
