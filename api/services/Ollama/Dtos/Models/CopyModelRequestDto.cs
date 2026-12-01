using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class CopyModelRequestDto
{
    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("destination")]
    public string Destination { get; set; } = string.Empty;
}
