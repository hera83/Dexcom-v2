using System.Text.Json.Serialization;

namespace api.Services.Ollama.Dtos.Common;

public class LogProbDto
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;

    [JsonPropertyName("logprob")]
    public double LogProb { get; set; }

    [JsonPropertyName("top_logprobs")]
    public List<TopLogProbDto>? TopLogProbs { get; set; }
}
