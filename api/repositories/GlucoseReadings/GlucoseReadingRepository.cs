using api.Data;
using api.Repositories.GlucoseReadings.Dtos;
using api.Repositories.GlucoseReadings.Interfaces;
using api.Repositories.GlucoseReadings.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.GlucoseReadings;

public class GlucoseReadingRepository(ApiDbContext dbContext) : IGlucoseReadingRepository
{
    public Task<List<GlucoseReadingDto>> GetByMemberAsync(Guid familyMemberId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        dbContext.GlucoseReadings.AsNoTracking()
            .Where(x => x.FamilyMemberId == familyMemberId && x.Timestamp >= fromUtc && x.Timestamp < toUtc)
            .OrderBy(x => x.Timestamp)
            .Select(GlucoseReadingMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<GlucoseStatisticsDto> GetStatisticsAsync(
        Guid familyMemberId,
        DateTime fromUtc,
        DateTime toUtc,
        int lowMgdl,
        int highMgdl,
        CancellationToken cancellationToken = default)
    {
        // Én forespørgsel med optællingen i SQL, så værdierne ikke skal hentes ind i hukommelsen.
        var statistics = await dbContext.GlucoseReadings.AsNoTracking()
            .Where(x => x.FamilyMemberId == familyMemberId && x.Timestamp >= fromUtc && x.Timestamp < toUtc)
            .GroupBy(x => 1)
            .Select(g => new GlucoseStatisticsDto
            {
                Count = g.Count(),
                BelowRange = g.Count(x => x.ValueMgdl < lowMgdl),
                InRange = g.Count(x => x.ValueMgdl >= lowMgdl && x.ValueMgdl <= highMgdl),
                AboveRange = g.Count(x => x.ValueMgdl > highMgdl),
                Sum = g.Sum(x => (long)x.ValueMgdl),
                SumOfSquares = g.Sum(x => (long)x.ValueMgdl * x.ValueMgdl),
                Minimum = g.Min(x => (int?)x.ValueMgdl),
                Maximum = g.Max(x => (int?)x.ValueMgdl)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return statistics ?? new GlucoseStatisticsDto();
    }

    public Task<List<DateTime>> GetTimestampsSinceAsync(Guid familyMemberId, DateTime fromUtc, CancellationToken cancellationToken = default) =>
        dbContext.GlucoseReadings.AsNoTracking()
            .Where(x => x.FamilyMemberId == familyMemberId && x.Timestamp >= fromUtc)
            .OrderBy(x => x.Timestamp)
            .Select(x => x.Timestamp)
            .ToListAsync(cancellationToken);

    public async Task<int> AddMissingAsync(
        Guid familyMemberId,
        IReadOnlyCollection<CreateGlucoseReadingDto> readings,
        CancellationToken cancellationToken = default)
    {
        if (readings.Count == 0)
        {
            return 0;
        }

        // Én måling pr. tidspunkt, også hvis Dexcom sender det samme tidspunkt to gange.
        var unique = readings
            .GroupBy(x => x.Timestamp)
            .Select(x => x.First())
            .ToList();
        var from = unique.Min(x => x.Timestamp);
        var to = unique.Max(x => x.Timestamp);

        var existing = await dbContext.GlucoseReadings.AsNoTracking()
            .Where(x => x.FamilyMemberId == familyMemberId && x.Timestamp >= from && x.Timestamp <= to)
            .Select(x => x.Timestamp)
            .ToListAsync(cancellationToken);
        var known = existing.ToHashSet();

        var entities = unique
            .Where(x => !known.Contains(x.Timestamp))
            .Select(x => x.ToEntity(familyMemberId))
            .ToList();
        if (entities.Count == 0)
        {
            return 0;
        }

        dbContext.GlucoseReadings.AddRange(entities);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entities.Count;
    }
}
