using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Errors;

public class ErrorResponseDto
{
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}
