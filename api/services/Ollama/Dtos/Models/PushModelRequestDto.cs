using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class PushModelRequestDto
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("insecure")]
    public bool? Insecure { get; set; }

    [JsonPropertyName("stream")]
    public bool? Stream { get; set; }
}
