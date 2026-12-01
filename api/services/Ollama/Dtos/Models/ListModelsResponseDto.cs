using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Models;

public class ListModelsResponseDto
{
    [JsonPropertyName("models")]
    public List<ModelSummaryDto> Models { get; set; } = [];
}
