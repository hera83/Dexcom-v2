using System.ComponentModel;

namespace api.Dtos.Family;

[Description("Statistik for et medlems gemte værdier i perioden. Uden værdier i perioden er ReadingCount 0, og tallene er null. Alle tal har én decimal.")]
public class GetStatisticsFamilyResponseDto
{
    [Description("Medlemmets id.")]
    public Guid MemberId { get; set; }

    [Description("Periodens start (UTC), fra og med.")]
    public DateTime FromUtc { get; set; }

    [Description("Periodens slut (UTC), til men ikke med.")]
    public DateTime ToUtc { get; set; }

    [Description("Enheden for Low, High, Average, StandardDeviation, Minimum og Maximum: mmol/L.")]
    public string Unit { get; set; } = string.Empty;

    [Description("Intervallets nedre grænse i mmol/L (fra og med).")]
    public decimal Low { get; set; }

    [Description("Intervallets øvre grænse i mmol/L (til og med).")]
    public decimal High { get; set; }

    [Description("Antal værdier i perioden.")]
    public int ReadingCount { get; set; }

    [Description("Antal mulige værdier (én pr. 5 minutter) i perioden frem til nu.")]
    public int ExpectedReadingCount { get; set; }

    [Description("Dækningen: ReadingCount i procent af ExpectedReadingCount (højst 100). Er den lav, bygger procenterne på få målinger.")]
    public decimal? CoveragePercent { get; set; }

    [Description("Time in Range: andelen af tiden i procent fra og med Low til og med High.")]
    public decimal? InRangePercent { get; set; }

    [Description("Andelen af tiden i procent under Low.")]
    public decimal? BelowRangePercent { get; set; }

    [Description("Andelen af tiden i procent over High.")]
    public decimal? AboveRangePercent { get; set; }

    [Description("Gennemsnittet i mmol/L.")]
    public decimal? Average { get; set; }

    [Description("Standardafvigelsen i mmol/L.")]
    public decimal? StandardDeviation { get; set; }

    [Description("Den laveste værdi i mmol/L.")]
    public decimal? Minimum { get; set; }

    [Description("Den højeste værdi i mmol/L.")]
    public decimal? Maximum { get; set; }

    [Description("Variationskoefficienten: standardafvigelsen i procent af gennemsnittet. Under 36 % regnes som stabilt.")]
    public decimal? CoefficientOfVariationPercent { get; set; }

    [Description("Estimeret HbA1c (Glucose Management Indicator) i %. Et estimat, ikke en blodprøve.")]
    public decimal? GmiPercent { get; set; }

    [Description("Estimeret HbA1c (GMI) i mmol/mol, som er den danske enhed. Et estimat, ikke en blodprøve.")]
    public decimal? GmiMmolPerMol { get; set; }
}
