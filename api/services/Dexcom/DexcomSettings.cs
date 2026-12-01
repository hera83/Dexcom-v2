namespace api.Services.Dexcom;

// Kun serveren. Brugerens login og session følger med hvert kald og står aldrig i konfigurationen (se api/.claude/CLAUDE.md).
public class DexcomSettings
{
    /// <summary>Dexcom Share-serverens adresse (Dexcom:BaseUrl). Skal være https.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Dexcom Share-appens application ID (Dexcom:ApplicationId), en GUID. Offentligt kendt og ikke en secret.</summary>
    public string ApplicationId { get; set; } = string.Empty;
}
