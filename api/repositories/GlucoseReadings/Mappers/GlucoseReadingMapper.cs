using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.GlucoseReadings.Dtos;

namespace api.Repositories.GlucoseReadings.Mappers;

public static class GlucoseReadingMapper
{
    public static readonly Expression<Func<GlucoseReading, GlucoseReadingDto>> ToDtoExpression = x => new GlucoseReadingDto
    {
        TimestampUtc = x.TimestampUtc,
        ValueMgdl = x.ValueMgdl,
        Trend = x.Trend
    };

    private static readonly Func<GlucoseReading, GlucoseReadingDto> CompiledToDto = ToDtoExpression.Compile();

    public static GlucoseReadingDto ToDto(this GlucoseReading entity) => CompiledToDto(entity);

    public static GlucoseReading ToEntity(this CreateGlucoseReadingDto dto, Guid familyMemberId) => new()
    {
        FamilyMemberId = familyMemberId,
        TimestampUtc = DateTime.SpecifyKind(dto.TimestampUtc, DateTimeKind.Utc),
        ValueMgdl = dto.ValueMgdl,
        Trend = dto.Trend
    };
}
