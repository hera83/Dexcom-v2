namespace api.Services.Dexcom.Dtos.Publisher;

public sealed class ReadPublisherLatestGlucoseValuesRequestDto
{
    /// <summary>Hvor langt tilbage der hentes, i minutter (1-1440). Standarden 10 giver den aktuelle værdi.</summary>
    public int Minutes { get; set; } = 10;

    /// <summary>Højst så mange værdier (1-288). Dexcom har én værdi pr. 5 minutter, så 288 er et døgn.</summary>
    public int MaxCount { get; set; } = 1;
}
