using System.ComponentModel;

namespace api.Dtos.Logs;

[Description("Én linje i API'ets log.")]
public class LogItemDto
{
    [Description("Linjens nummer i log.db.")]
    public long Id { get; set; }

    [Description("Hvornår linjen blev skrevet (UTC).")]
    public DateTime TimestampUtc { get; set; }

    [Description("Serilog-niveau, fx Information, Warning eller Error.")]
    public string Level { get; set; } = string.Empty;

    [Description("Den renderede besked.")]
    public string Message { get; set; } = string.Empty;

    [Description("Exception med stack trace, eller null.")]
    public string? Exception { get; set; }

    [Description("Linjens egenskaber som JSON, eller null.")]
    public string? Properties { get; set; }
}
