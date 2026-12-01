using System.Text.Json.Serialization;

namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>
/// Én glukoseværdi fra Dexcom Share. Datoerne læses af DexcomDateJsonConverter og trenden af GlucoseTrendJsonConverter.
/// Mangler et af de fire tidspunkt- og værdifelter, afvises svaret, så en ændring i Dexcoms format aldrig giver en forkert værdi.
/// </summary>
public sealed class ReadPublisherLatestGlucoseValuesResponseDto
{
    /// <summary>Målingens tidspunkt i UTC (Dexcoms "WT"). Brug dette som målingens tidspunkt.</summary>
    [JsonPropertyName("WT")]
    [JsonRequired]
    public DateTimeOffset WallTime { get; set; }

    /// <summary>Enhedens systemtid i UTC (Dexcoms "ST").</summary>
    [JsonPropertyName("ST")]
    [JsonRequired]
    public DateTimeOffset SystemTime { get; set; }

    /// <summary>Tidspunktet, som det vises på enheden, med enhedens tidszone som offset (Dexcoms "DT").</summary>
    [JsonPropertyName("DT")]
    [JsonRequired]
    public DateTimeOffset DisplayTime { get; set; }

    /// <summary>Glukoseværdien i mg/dL. Omregning: mmol/L = mg/dL / 18.</summary>
    [JsonRequired]
    public int Value { get; set; }

    /// <summary>Trendpilen. Unknown, hvis Dexcom sender en ukendt værdi eller ingen.</summary>
    public GlucoseTrend Trend { get; set; } = GlucoseTrend.Unknown;
}
