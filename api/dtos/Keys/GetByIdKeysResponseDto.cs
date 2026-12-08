using System.ComponentModel;

namespace api.Dtos.Keys;

[Description("Én API-nøgle. Den rå værdi vises aldrig.")]
public class GetByIdKeysResponseDto
{
    [Description("Nøglens id (GUID).")]
    public Guid Id { get; set; }

    [Description("Nøglens navn. For en standard-nøgle er det familiens navn.")]
    public string Name { get; set; } = string.Empty;

    [Description("Nøglens første 12 tegn, så den kan genkendes.")]
    public string KeyPreview { get; set; } = string.Empty;

    [Description("Om nøglen virker. false slår den fra uden at slette den.")]
    public bool IsActive { get; set; }

    [Description("Kontaktperson for nøglen, eller null.")]
    public string? ContactName { get; set; }

    [Description("Note om nøglen, eller null.")]
    public string? ContactNote { get; set; }

    [Description("Hvornår nøglen holder op med at virke (UTC), eller null for aldrig.")]
    public DateTime? ExpiresAtUtc { get; set; }

    [Description("Hvornår nøglen blev oprettet (UTC).")]
    public DateTime CreatedAtUtc { get; set; }

    [Description("Hvornår nøglen sidst blev ændret (UTC).")]
    public DateTime UpdatedAtUtc { get; set; }

    [Description("Hvornår nøglen sidst fik en ny værdi med Keys/Rollover (UTC), eller null.")]
    public DateTime? RolledOverAtUtc { get; set; }
}
