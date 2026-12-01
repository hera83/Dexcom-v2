namespace api.Dtos.Family;

/// <summary>Én glukoseværdi i mmol/L.</summary>
public class GlucoseValueDto
{
    /// <summary>Målingens tidspunkt (UTC).</summary>
    public DateTime TimestampUtc { get; set; }

    /// <summary>Værdien i mmol/L med én decimal.</summary>
    public decimal Value { get; set; }

    /// <summary>Trendpilen: DoubleUp, SingleUp, FortyFiveUp, Flat, FortyFiveDown, SingleDown, DoubleDown, NotComputable, RateOutOfRange, None eller Unknown.</summary>
    public string Trend { get; set; } = string.Empty;
}
