using System.ComponentModel;

namespace api.Dtos.Logs;

[Description("En side med log-linjer, nyeste først.")]
public class SearchLogsResponseDto
{
    [Description("Linjerne på siden, nyeste først.")]
    public List<LogItemDto> Items { get; set; } = [];

    [Description("Antal linjer, der matcher søgningen i alt.")]
    public int TotalCount { get; set; }

    [Description("Sidenummeret.")]
    public int Page { get; set; }

    [Description("Linjer pr. side.")]
    public int PageSize { get; set; }
}
