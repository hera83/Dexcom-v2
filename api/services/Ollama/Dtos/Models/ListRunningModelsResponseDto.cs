using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class ListRunningModelsResponseDto
{
    [JsonPropertyName("models")]
    public List<RunningModelDto> Models { get; set; } = [];
}
