using System.ComponentModel;

namespace api.Dtos.Keys;

[Description("Nøglen med sin nye rå værdi, som kun vises her. Den gamle værdi virker ikke mere.")]
public class RolloverKeysResponseDto
{
    [Description("Nøglens id (GUID).")]
    public Guid Id { get; set; }

    [Description("Nøglens navn. For en standard-nøgle er det familiens navn.")]
    public string Name { get; set; } = string.Empty;

    [Description("Den rå nøgle. På /api sendes den i headeren x-api-key, og på /mcp som Authorization: Bearer <nøgle>. Vises kun i dette svar og gemmes aldrig.")]
    public string Key { get; set; } = string.Empty;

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
