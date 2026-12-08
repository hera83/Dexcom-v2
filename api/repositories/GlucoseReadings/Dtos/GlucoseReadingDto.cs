namespace api.Repositories.GlucoseReadings.Dtos;

public class GlucoseReadingDto
{
    /// <summary>Målingens tidspunkt i UTC.</summary>
    public DateTime TimestampUtc { get; set; }

    /// <summary>Værdien i mg/dL.</summary>
    public int ValueMgdl { get; set; }

    /// <summary>Trendpilen som tekst, fx Flat.</summary>
    public string Trend { get; set; } = string.Empty;
}
