using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

/// <summary>Et nyt Dexcom-login til medlemmet. Login tjekkes hos Dexcom, og et passivt medlem bliver aktivt igen.</summary>
public class UpdateLoginFamilyRequestDto
{
    /// <summary>
    /// Nyt Dexcom-brugernavn, e-mail eller telefonnummer med + og landekode, eller tom for uændret. Det skal høre til den samme
    /// Dexcom-konto som medlemmets.
    /// </summary>
    [StringLength(200)]
    public string? AccountName { get; set; }

    /// <summary>Dexcom-adgangskoden (ny eller den samme). Gemmes krypteret og vises aldrig igen.</summary>
    [Required]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;
}
