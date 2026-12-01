using System.Text.Json.Serialization;

namespace api.Services.AiGateway.Dtos.KnowledgeBase;

public class AgentSourceDto
{
    /// <summary>Det [n], svaret henviser til kilden med.</summary>
    [JsonPropertyName("number")]
    public int Number { get; set; }

    /// <summary>Om svaret faktisk henviser til kilden.</summary>
    [JsonPropertyName("cited")]
    public bool Cited { get; set; }

    [JsonPropertyName("chunkId")]
    public Guid ChunkId { get; set; }

    [JsonPropertyName("documentId")]
    public Guid DocumentId { get; set; }

    [JsonPropertyName("documentFileName")]
    public string? DocumentFileName { get; set; }

    [JsonPropertyName("groupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("score")]
    public double Score { get; set; }
}
