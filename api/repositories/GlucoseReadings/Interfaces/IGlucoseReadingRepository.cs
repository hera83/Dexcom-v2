using api.Repositories.GlucoseReadings.Dtos;

namespace api.Repositories.GlucoseReadings.Interfaces;

public interface IGlucoseReadingRepository
{
    /// <summary>Medlemmets værdier fra og med fromUtc til (men ikke med) toUtc, ældste først.</summary>
    Task<List<GlucoseReadingDto>> GetByMemberAsync(Guid familyMemberId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Optællingen af medlemmets værdier fra og med fromUtc til (men ikke med) toUtc: antal, antal under lowMgdl, fra og med
    /// lowMgdl til og med highMgdl og over highMgdl, sum, kvadratsum, minimum og maksimum. Lavet i databasen.
    /// </summary>
    Task<GlucoseStatisticsDto> GetStatisticsAsync(
        Guid familyMemberId,
        DateTime fromUtc,
        DateTime toUtc,
        int lowMgdl,
        int highMgdl,
        CancellationToken cancellationToken = default);

    /// <summary>Tidspunkterne for medlemmets værdier fra og med fromUtc, ældste først. Til hulsøgningen.</summary>
    Task<List<DateTime>> GetTimestampsSinceAsync(Guid familyMemberId, DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer de værdier, hvis tidspunkt medlemmet ikke har i forvejen, og giver antallet af nye værdier.
    /// Samme måling kan derfor sendes flere gange uden at blive gemt to gange.
    /// </summary>
    Task<int> AddMissingAsync(Guid familyMemberId, IReadOnlyCollection<CreateGlucoseReadingDto> readings, CancellationToken cancellationToken = default);
}
