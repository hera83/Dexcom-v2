using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class DeleteModelRequestDto
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;
}
