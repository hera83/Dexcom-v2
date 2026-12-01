using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

/// <summary>Det, der kan rettes på et medlem uden Dexcom-login. Et nyt login gives med UpdateLogin.</summary>
public class UpdateFamilyRequestDto
{
    /// <summary>Medlemmets navn i familien. Unikt i familien.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
}
