using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class ShowModelRequestDto
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("verbose")]
    public bool? Verbose { get; set; }
}
