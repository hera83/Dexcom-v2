using System.Text.Json.Serialization;
using System.Text.Json;

namespace api.Services.Ollama.Dtos.Chat;

public class ToolCallFunctionDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("arguments")]
    public JsonElement? Arguments { get; set; }
}
