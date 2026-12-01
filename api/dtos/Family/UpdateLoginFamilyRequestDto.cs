using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

[Description("Et nyt Dexcom-login til medlemmet. Login tjekkes hos Dexcom, og et passivt medlem bliver aktivt igen. Navnet ændres ikke.")]
public class UpdateLoginFamilyRequestDto
{
    [Description("Nyt Dexcom-brugernavn, e-mail eller telefonnummer med + og landekode, eller tom for uændret. Det skal høre til den samme Dexcom-konto som medlemmets.")]
    [StringLength(200)]
    public string? AccountName { get; set; }

    [Description("Dexcom-adgangskoden (ny eller den samme). Gemmes krypteret og vises aldrig igen.")]
    [Required]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;
}
