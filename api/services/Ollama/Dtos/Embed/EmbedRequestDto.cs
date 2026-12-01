using System.Text.Json.Serialization;
using System.Text.Json;
using api.Services.Ollama.Dtos.Common;

namespace api.Services.Ollama.Dtos.Embed;

public class EmbedRequestDto
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("input")]
    public JsonElement Input { get; set; }

    [JsonPropertyName("truncate")]
    public bool? Truncate { get; set; }

    [JsonPropertyName("dimensions")]
    public int? Dimensions { get; set; }

    [JsonPropertyName("keep_alive")]
    public string? KeepAlive { get; set; }

    [JsonPropertyName("options")]
    public RuntimeOptionsDto? Options { get; set; }

    public static EmbedRequestDto FromSingleInput(string model, string input)
    {
        return new EmbedRequestDto
        {
            Model = model,
            Input = JsonSerializer.SerializeToElement(input)
        };
    }

    public static EmbedRequestDto FromMultipleInput(string model, IEnumerable<string> input)
    {
        return new EmbedRequestDto
        {
            Model = model,
            Input = JsonSerializer.SerializeToElement(input)
        };
    }
}
