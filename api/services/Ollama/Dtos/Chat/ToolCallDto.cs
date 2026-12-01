using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Chat;

public class ToolCallDto
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("function")]
    public ToolCallFunctionDto? Function { get; set; }
}
