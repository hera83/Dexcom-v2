namespace api.Services.AiGateway.Dtos.KnowledgeBase;

/// <summary>Svaret fra ExportDocumentMarkdown, som gatewayen sender som text/markdown med metadata i headers.</summary>
public class DocumentMarkdownResponseDto
{
    public string Markdown { get; set; } = string.Empty;

    /// <summary>Filnavnet fra Content-Disposition, fx "Journal.md".</summary>
    public string? FileName { get; set; }

    /// <summary>X-Markdown-Source: "Structure", "LlmPending" (en LLM forbedrer layoutet om lidt) eller "Llm".</summary>
    public string? Source { get; set; }

    /// <summary>X-Markdown-Llm-Progress, fx "12/50", mens LLM'en arbejder. Ellers null.</summary>
    public string? LlmProgress { get; set; }
}
