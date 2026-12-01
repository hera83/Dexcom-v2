using System.Text.Json.Serialization;

namespace api.Services.AiGateway.Dtos.KnowledgeBase;

public class DocumentTextResponseDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("groupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("fileName")]
    public string? FileName { get; set; }

    /// <summary>Processing, Indexed eller Failed.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("errorMessage")]
    public string? ErrorMessage { get; set; }

    /// <summary>Al tekst udtrukket fra filen (inkl. OCR). Kun sat, når dokumentet er Indexed.</summary>
    [JsonPropertyName("text")]
    public string? Text { get; set; }
}
