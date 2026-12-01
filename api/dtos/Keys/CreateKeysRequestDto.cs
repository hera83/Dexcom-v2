using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Keys;

[Description("En ny standard-nøgle. En standard-nøgle er en familie, og navnet er familiens navn.")]
public class CreateKeysRequestDto
{
    [Description("Nøglens navn, fx familiens navn.")]
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Description("Kontaktperson for nøglen (valgfri).")]
    [StringLength(200)]
    public string? ContactName { get; set; }

    [Description("Note om nøglen (valgfri).")]
    [StringLength(1000)]
    public string? ContactNote { get; set; }

    [Description("Hvornår nøglen holder op med at virke (UTC), eller null for aldrig.")]
    public DateTime? ExpiresAt { get; set; }
}
