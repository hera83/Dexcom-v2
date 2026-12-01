namespace api.Managers.FamilyMembers.Dtos;

/// <summary>
/// Statistik for et medlem i en periode. Glukoseværdier i mmol/L og procenter, alle med én decimal.
/// Uden værdier i perioden er ReadingCount 0, og de øvrige tal er null.
/// </summary>
public class MemberStatisticsDto
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public decimal Low { get; set; }
    public decimal High { get; set; }

    public int ReadingCount { get; set; }

    /// <summary>Antal mulige værdier (én pr. 5 minutter) fra FromUtc til ToUtc, dog højst til nu.</summary>
    public int ExpectedReadingCount { get; set; }

    public decimal? CoveragePercent { get; set; }
    public decimal? InRangePercent { get; set; }
    public decimal? BelowRangePercent { get; set; }
    public decimal? AboveRangePercent { get; set; }
    public decimal? Average { get; set; }
    public decimal? StandardDeviation { get; set; }
    public decimal? Minimum { get; set; }
    public decimal? Maximum { get; set; }
    public decimal? CoefficientOfVariationPercent { get; set; }
    public decimal? GmiPercent { get; set; }
    public decimal? GmiMmolPerMol { get; set; }
}
