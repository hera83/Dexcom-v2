namespace api.Dtos.Family;

/// <summary>Statistik for et medlem. Uden værdier i perioden er ReadingCount 0, og tallene er null.</summary>
public class GetStatisticsFamilyResponseDto
{
    public Guid MemberId { get; set; }
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }

    /// <summary>Enheden for Low, High, Average, StandardDeviation, Minimum og Maximum: mmol/L.</summary>
    public string Unit { get; set; } = string.Empty;

    public decimal Low { get; set; }
    public decimal High { get; set; }

    /// <summary>Antal værdier i perioden.</summary>
    public int ReadingCount { get; set; }

    /// <summary>Antal mulige værdier (én pr. 5 minutter) i perioden frem til nu.</summary>
    public int ExpectedReadingCount { get; set; }

    /// <summary>ReadingCount i procent af ExpectedReadingCount.</summary>
    public decimal? CoveragePercent { get; set; }

    /// <summary>Andelen af værdierne fra og med Low til og med High (Time in Range).</summary>
    public decimal? InRangePercent { get; set; }

    /// <summary>Andelen af værdierne under Low.</summary>
    public decimal? BelowRangePercent { get; set; }

    /// <summary>Andelen af værdierne over High.</summary>
    public decimal? AboveRangePercent { get; set; }

    public decimal? Average { get; set; }
    public decimal? StandardDeviation { get; set; }
    public decimal? Minimum { get; set; }
    public decimal? Maximum { get; set; }

    /// <summary>Variationskoefficienten: standardafvigelse i procent af gennemsnittet. Under 36 % regnes som stabilt.</summary>
    public decimal? CoefficientOfVariationPercent { get; set; }

    /// <summary>Estimeret HbA1c (Glucose Management Indicator) i %.</summary>
    public decimal? GmiPercent { get; set; }

    /// <summary>Estimeret HbA1c (GMI) i mmol/mol, som er den danske enhed.</summary>
    public decimal? GmiMmolPerMol { get; set; }
}
