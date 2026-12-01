using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Logs;

public class SearchLogsRequestDto
{
    /// <summary>Præcist Serilog-niveau, fx Information, Warning eller Error.</summary>
    public string? Level { get; set; }

    /// <summary>Tekst, som den renderede besked skal indeholde. % og _ søges bogstaveligt.</summary>
    public string? Text { get; set; }

    /// <summary>Fra og med dette tidspunkt (UTC).</summary>
    public DateTime? FromUtc { get; set; }

    /// <summary>Til, men ikke med, dette tidspunkt (UTC).</summary>
    public DateTime? ToUtc { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 500)]
    public int PageSize { get; set; } = 50;
}
