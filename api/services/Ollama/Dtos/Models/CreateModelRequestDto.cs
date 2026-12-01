using System.Text.Json.Serialization;
using System.Text.Json;
using api.Services.Ollama.Dtos.Chat;

namespace api.Services.Ollama.Dtos.Models;

public class CreateModelRequestDto
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("from")]
    public string? From { get; set; }

    [JsonPropertyName("template")]
    public string? Template { get; set; }

    [JsonPropertyName("license")]
    public JsonElement? License { get; set; }

    [JsonPropertyName("system")]
    public string? System { get; set; }

    [JsonPropertyName("parameters")]
    public Dictionary<string, JsonElement>? Parameters { get; set; }

    [JsonPropertyName("messages")]
    public List<ChatMessageDto>? Messages { get; set; }

    [JsonPropertyName("quantize")]
    public string? Quantize { get; set; }

    [JsonPropertyName("stream")]
    public bool? Stream { get; set; }
}
