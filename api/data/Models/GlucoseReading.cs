namespace api.Data.Models;

public class GlucoseReading : EntityBase
{
    public Guid FamilyMemberId { get; set; }
    public FamilyMember? FamilyMember { get; set; }

    /// <summary>Målingens tidspunkt i UTC (Dexcoms WT).</summary>
    public DateTime TimestampUtc { get; set; }

    /// <summary>Værdien i mg/dL, som Dexcom leverer den.</summary>
    public int ValueMgdl { get; set; }

    /// <summary>Trendpilen som tekst, fx Flat.</summary>
    public string Trend { get; set; } = string.Empty;
}
