using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Common;

public class TopLogProbDto
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;

    [JsonPropertyName("logprob")]
    public double LogProb { get; set; }
}
