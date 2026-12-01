using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Family;

[Description("Det, der kan rettes på et medlem uden Dexcom-login (i dag navnet). Et nyt login gives med Family/UpdateLogin.")]
public class UpdateFamilyRequestDto
{
    [Description("Medlemmets nye navn i familien. Unikt i familien (store og små bogstaver tæller ikke).")]
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
}
