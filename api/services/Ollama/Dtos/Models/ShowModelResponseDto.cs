using System.Text.Json.Serialization;
using System.Text.Json;

namespace api.Services.Ollama.Dtos.Models;

public class ShowModelResponseDto
{
    [JsonPropertyName("parameters")]
    public string? Parameters { get; set; }

    [JsonPropertyName("license")]
    public string? License { get; set; }

    [JsonPropertyName("modified_at")]
    public DateTimeOffset? ModifiedAt { get; set; }

    [JsonPropertyName("details")]
    public ModelDetailsDto? Details { get; set; }

    [JsonPropertyName("template")]
    public string? Template { get; set; }

    [JsonPropertyName("capabilities")]
    public List<string>? Capabilities { get; set; }

    [JsonPropertyName("model_info")]
    public Dictionary<string, JsonElement>? ModelInfo { get; set; }
}
