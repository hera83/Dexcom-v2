using System.Text.Json.Serialization;

namespace api.Services.AiGateway.Dtos.KnowledgeBase;

public class AgentChatResponseDto
{
    /// <summary>"NeedsClarification" (Message og Questions indeholder spørgsmål) eller "Answered" (Message er svaret i Markdown med [n]-kildehenvisninger).</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    /// <summary>Opgaven, som agenten forstod den ud fra samtalen.</summary>
    [JsonPropertyName("task")]
    public string? Task { get; set; }

    [JsonPropertyName("message")]
    public ChatMessageDto? Message { get; set; }

    [JsonPropertyName("questions")]
    public List<string> Questions { get; set; } = [];

    /// <summary>De søgninger, agenten kørte, i rækkefølge.</summary>
    [JsonPropertyName("queries")]
    public List<string> Queries { get; set; } = [];

    [JsonPropertyName("sources")]
    public List<AgentSourceDto> Sources { get; set; } = [];
}
