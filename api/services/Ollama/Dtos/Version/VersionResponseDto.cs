using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Version;

public class VersionResponseDto
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;
}
