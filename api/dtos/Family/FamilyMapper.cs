using api.Extensions;
using api.Managers.FamilyMembers.Dtos;
using api.Repositories.FamilyMembers.Dtos;

namespace api.Dtos.Family;

public static class FamilyMapper
{
    public static CreateMemberDto ToCreateMemberDto(this CreateFamilyRequestDto request) => new()
    {
        Name = request.Name,
        AccountName = request.AccountName,
        Password = request.Password
    };

    public static UpdateMemberDto ToUpdateMemberDto(this UpdateFamilyRequestDto request) => new()
    {
        Name = request.Name
    };

    public static UpdateMemberLoginDto ToUpdateMemberLoginDto(this UpdateLoginFamilyRequestDto request) => new()
    {
        AccountName = request.AccountName,
        Password = request.Password
    };

    public static GetValuesDto ToGetValuesDto(this GetValuesFamilyRequestDto request, DateTime nowUtc)
    {
        var (from, to) = (request.FromUtc, request.ToUtc).ToPeriod(GetValuesFamilyRequestDto.DefaultPeriod, nowUtc);
        return new GetValuesDto { FromUtc = from, ToUtc = to };
    }

    public static GetStatisticsDto ToGetStatisticsDto(this GetStatisticsFamilyRequestDto request, DateTime nowUtc)
    {
        var (from, to) = (request.FromUtc, request.ToUtc).ToPeriod(GetStatisticsFamilyRequestDto.DefaultPeriod, nowUtc);
        return new GetStatisticsDto
        {
            FromUtc = from,
            ToUtc = to,
            Low = GlucoseUnitHelper.OneDecimal((decimal)request.Low),
            High = GlucoseUnitHelper.OneDecimal((decimal)request.High)
        };
    }

    public static GetValuesFamilyResponseDto ToGetValuesFamilyResponseDto(this MemberValuesDto values, Guid memberId) => new()
    {
        MemberId = memberId,
        FromUtc = values.FromUtc,
        ToUtc = values.ToUtc,
        Unit = GlucoseUnitHelper.Unit,
        Count = values.Readings.Count,
        Items = values.Readings.Select(x => new GlucoseValueDto
        {
            TimestampUtc = x.TimestampUtc,
            Value = GlucoseUnitHelper.ToMmol(x.ValueMgdl),
            Trend = x.Trend
        }).ToList()
    };

    public static GetStatisticsFamilyResponseDto ToGetStatisticsFamilyResponseDto(this MemberStatisticsDto statistics, Guid memberId) => new()
    {
        MemberId = memberId,
        FromUtc = statistics.FromUtc,
        ToUtc = statistics.ToUtc,
        Unit = GlucoseUnitHelper.Unit,
        Low = statistics.Low,
        High = statistics.High,
        ReadingCount = statistics.ReadingCount,
        ExpectedReadingCount = statistics.ExpectedReadingCount,
        CoveragePercent = statistics.CoveragePercent,
        InRangePercent = statistics.InRangePercent,
        BelowRangePercent = statistics.BelowRangePercent,
        AboveRangePercent = statistics.AboveRangePercent,
        Average = statistics.Average,
        StandardDeviation = statistics.StandardDeviation,
        Minimum = statistics.Minimum,
        Maximum = statistics.Maximum,
        CoefficientOfVariationPercent = statistics.CoefficientOfVariationPercent,
        GmiPercent = statistics.GmiPercent,
        GmiMmolPerMol = statistics.GmiMmolPerMol
    };

    public static GetAllFamilyResponseDto ToGetAllFamilyResponseDto(this FamilyMemberDto member) => new()
    {
        Id = member.Id,
        Name = member.Name,
        AccountName = member.AccountName,
        Status = member.Status.ToString(),
        StatusReason = member.StatusReason?.ToString(),
        StatusChangedAtUtc = member.StatusChangedAtUtc,
        LastReadingAtUtc = member.LastReadingAtUtc,
        LastSyncAtUtc = member.LastSyncAtUtc,
        CreatedAtUtc = member.CreatedAtUtc,
        UpdatedAtUtc = member.UpdatedAtUtc
    };

    public static GetByIdFamilyResponseDto ToGetByIdFamilyResponseDto(this FamilyMemberDto member) => new()
    {
        Id = member.Id,
        Name = member.Name,
        AccountName = member.AccountName,
        Status = member.Status.ToString(),
        StatusReason = member.StatusReason?.ToString(),
        StatusChangedAtUtc = member.StatusChangedAtUtc,
        LastReadingAtUtc = member.LastReadingAtUtc,
        LastSyncAtUtc = member.LastSyncAtUtc,
        CreatedAtUtc = member.CreatedAtUtc,
        UpdatedAtUtc = member.UpdatedAtUtc
    };

    public static CreateFamilyResponseDto ToCreateFamilyResponseDto(this FamilyMemberDto member, int importedReadings) => new()
    {
        Id = member.Id,
        Name = member.Name,
        AccountName = member.AccountName,
        Status = member.Status.ToString(),
        StatusReason = member.StatusReason?.ToString(),
        StatusChangedAtUtc = member.StatusChangedAtUtc,
        LastReadingAtUtc = member.LastReadingAtUtc,
        LastSyncAtUtc = member.LastSyncAtUtc,
        CreatedAtUtc = member.CreatedAtUtc,
        UpdatedAtUtc = member.UpdatedAtUtc,
        ImportedReadings = importedReadings
    };

    public static UpdateFamilyResponseDto ToUpdateFamilyResponseDto(this FamilyMemberDto member) => new()
    {
        Id = member.Id,
        Name = member.Name,
        AccountName = member.AccountName,
        Status = member.Status.ToString(),
        StatusReason = member.StatusReason?.ToString(),
        StatusChangedAtUtc = member.StatusChangedAtUtc,
        LastReadingAtUtc = member.LastReadingAtUtc,
        LastSyncAtUtc = member.LastSyncAtUtc,
        CreatedAtUtc = member.CreatedAtUtc,
        UpdatedAtUtc = member.UpdatedAtUtc
    };

    public static UpdateLoginFamilyResponseDto ToUpdateLoginFamilyResponseDto(this FamilyMemberDto member, int importedReadings) => new()
    {
        Id = member.Id,
        Name = member.Name,
        AccountName = member.AccountName,
        Status = member.Status.ToString(),
        StatusReason = member.StatusReason?.ToString(),
        StatusChangedAtUtc = member.StatusChangedAtUtc,
        LastReadingAtUtc = member.LastReadingAtUtc,
        LastSyncAtUtc = member.LastSyncAtUtc,
        CreatedAtUtc = member.CreatedAtUtc,
        UpdatedAtUtc = member.UpdatedAtUtc,
        ImportedReadings = importedReadings
    };
}
