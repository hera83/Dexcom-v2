namespace api.Repositories.GlucoseReadings.Dtos;

/// <summary>Optællingen af et medlems værdier i en periode, lavet i databasen. Alle værdier er i mg/dL.</summary>
public class GlucoseStatisticsDto
{
    public int Count { get; set; }
    public int BelowRange { get; set; }
    public int InRange { get; set; }
    public int AboveRange { get; set; }
    public long Sum { get; set; }
    public long SumOfSquares { get; set; }
    public int? Minimum { get; set; }
    public int? Maximum { get; set; }
}
