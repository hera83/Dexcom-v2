using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

public class UpdateFamilyRequestDto : IValidatableObject
{
    /// <summary>Medlemmets navn i familien. Unikt i familien.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Nyt Dexcom-brugernavn, eller tom for uændret. Kræver Password.</summary>
    [StringLength(200)]
    public string? AccountName { get; set; }

    /// <summary>
    /// Dexcom-adgangskoden (ny eller den samme), eller tom for uændret. Når den er sendt med, tjekkes login hos Dexcom,
    /// og et passivt medlem bliver aktivt igen.
    /// </summary>
    [StringLength(200)]
    public string? Password { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(AccountName) && string.IsNullOrEmpty(Password))
        {
            yield return new ValidationResult("Password skal sendes med, når AccountName ændres.", [nameof(Password)]);
        }
    }
}
