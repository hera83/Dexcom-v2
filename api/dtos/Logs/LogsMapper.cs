using api.Repositories.Logs.Dtos;

namespace api.Dtos.Logs;

public static class LogsMapper
{
    public static SearchLogsDto ToSearchLogsDto(this SearchLogsRequestDto request) => new()
    {
        Level = request.Level,
        Text = request.Text,
        FromUtc = request.FromUtc,
        ToUtc = request.ToUtc,
        Page = request.Page,
        PageSize = request.PageSize
    };

    public static SearchLogsResponseDto ToSearchLogsResponseDto(this LogSearchResultDto result) => new()
    {
        Items = result.Items.Select(x => x.ToLogItemDto()).ToList(),
        TotalCount = result.TotalCount,
        Page = result.Page,
        PageSize = result.PageSize
    };

    public static LogItemDto ToLogItemDto(this LogDto log) => new()
    {
        Id = log.Id,
        TimestampUtc = log.TimestampUtc,
        Level = log.Level,
        Message = log.Message,
        Exception = log.Exception,
        Properties = log.Properties
    };
}
