using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Chat;

public class ToolDto
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "function";

    [JsonPropertyName("function")]
    public ToolFunctionDto Function { get; set; } = new();
}
