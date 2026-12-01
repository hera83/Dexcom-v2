using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Logs;

[Description("Søgning i API'ets log. Alle felter er valgfrie.")]
public class SearchLogsRequestDto
{
    [Description("Præcist Serilog-niveau, fx Information, Warning eller Error.")]
    public string? Level { get; set; }

    [Description("Tekst, som den renderede besked skal indeholde. % og _ søges bogstaveligt.")]
    public string? Text { get; set; }

    [Description("Fra og med dette tidspunkt (UTC).")]
    public DateTime? FromUtc { get; set; }

    [Description("Til, men ikke med, dette tidspunkt (UTC).")]
    public DateTime? ToUtc { get; set; }

    [Description("Sidenummer, mindst 1. Standard 1.")]
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Description("Linjer pr. side, 1-500. Standard 50.")]
    [Range(1, 500)]
    public int PageSize { get; set; } = 50;
}
