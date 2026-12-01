using System.Text.Json.Serialization;

namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>
/// Følgerens alarmer i en invitation. Standarden er den, Dexcoms egen app sendte ifølge gisten fra 2015:
/// høj over 200 mg/dL (fra), lav under 70 (fra), akut lav under 55 (til) og ingen data i 1 time (fra).
/// Ret felterne i standardalarmerne i stedet for at lave nye AlertDto'er, så AlertType passer til alarmen.
/// </summary>
public sealed class AlertSettingsDto
{
    /// <summary>Høj (AlertType 1).</summary>
    [JsonPropertyName("HighAlert")]
    public AlertDto HighAlert { get; set; } = new()
    {
        MinValue = 200,
        AlarmDelay = TimeSpan.FromHours(1),
        AlertType = 1,
        IsEnabled = false,
        RealarmDelay = TimeSpan.FromHours(2),
        Sound = "High.wav",
        MaxValue = 401
    };

    /// <summary>Lav (AlertType 2).</summary>
    [JsonPropertyName("LowAlert")]
    public AlertDto LowAlert { get; set; } = new()
    {
        MinValue = 39,
        AlarmDelay = TimeSpan.FromMinutes(30),
        AlertType = 2,
        IsEnabled = false,
        RealarmDelay = TimeSpan.FromHours(2),
        Sound = "Low.wav",
        MaxValue = 70
    };

    /// <summary>Akut lav (AlertType 3).</summary>
    [JsonPropertyName("FixedLowAlert")]
    public AlertDto FixedLowAlert { get; set; } = new()
    {
        MinValue = 39,
        AlarmDelay = TimeSpan.Zero,
        AlertType = 3,
        IsEnabled = true,
        RealarmDelay = TimeSpan.FromMinutes(30),
        Sound = "UrgentLow.wav",
        MaxValue = 55
    };

    /// <summary>Ingen data (AlertType 4). AlarmDelay er tiden uden data, før alarmen udløses.</summary>
    [JsonPropertyName("NoDataAlert")]
    public AlertDto NoDataAlert { get; set; } = new()
    {
        MinValue = 39,
        AlarmDelay = TimeSpan.FromHours(1),
        AlertType = 4,
        IsEnabled = false,
        RealarmDelay = TimeSpan.Zero,
        Sound = "NoData.wav",
        MaxValue = 401
    };
}
