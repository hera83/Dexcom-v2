using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Chat;

public class ToolFunctionDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("parameters")]
    public object? Parameters { get; set; }
}
