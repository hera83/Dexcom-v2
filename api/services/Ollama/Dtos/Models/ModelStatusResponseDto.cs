using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class ModelStatusResponseDto
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}
