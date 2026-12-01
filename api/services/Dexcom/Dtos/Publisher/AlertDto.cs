using System.Text.Json.Serialization;

namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>
/// Én af følgerens alarmer i en invitation. Varighederne sendes i ISO 8601-format ("PT30M") af DexcomDurationJsonConverter.
/// Felterne står i samme rækkefølge som i Dexcoms egen app.
/// </summary>
public sealed class AlertDto
{
    /// <summary>Alarmens nedre grænse i mg/dL (39-401). I Dexcoms egen app er høj-alarmen 200-401, altså over 200.</summary>
    [JsonPropertyName("MinValue")]
    public int MinValue { get; set; }

    /// <summary>Hvor længe tilstanden skal vare, før alarmen udløses (0-24 timer). For ingen data er det tiden uden data.</summary>
    [JsonPropertyName("AlarmDelay")]
    public TimeSpan AlarmDelay { get; set; }

    /// <summary>Alarmens type som Dexcoms tal: 1 høj, 2 lav, 3 akut lav og 4 ingen data.</summary>
    [JsonPropertyName("AlertType")]
    public int AlertType { get; set; }

    [JsonPropertyName("IsEnabled")]
    public bool IsEnabled { get; set; }

    /// <summary>Hvor længe der går, før alarmen gentages (0-24 timer).</summary>
    [JsonPropertyName("RealarmDelay")]
    public TimeSpan RealarmDelay { get; set; }

    /// <summary>Lyden i følgerens app, fx "High.wav".</summary>
    [JsonPropertyName("Sound")]
    public string Sound { get; set; } = string.Empty;

    /// <summary>Alarmens øvre grænse i mg/dL (39-401). I Dexcoms egen app er lav-alarmerne 39-70 og 39-55, altså under 70 og 55.</summary>
    [JsonPropertyName("MaxValue")]
    public int MaxValue { get; set; }
}
