using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Keys;

[Description("Nøglens nye oplysninger. Alle felter overskrives.")]
public class UpdateKeysRequestDto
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

    [Description("Om nøglen virker. false slår den fra uden at slette den.")]
    public bool IsActive { get; set; } = true;
}
