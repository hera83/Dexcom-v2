using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace api.Services.AiGateway.Dtos.KnowledgeBase;

public class AgentChatRequestDto
{
    [JsonPropertyName("model")]
    [Required]
    [MinLength(1)]
    public string Model { get; set; } = string.Empty;

    /// <summary>Hele samtalen, ældste først. Ved "NeedsClarification" tilføjes agentens svar og brugerens svar, og det hele sendes igen.</summary>
    [JsonPropertyName("messages")]
    [Required]
    [MinLength(1)]
    public List<ChatMessageDto> Messages { get; set; } = [];

    /// <summary>Begrænser researchen til én gruppe. Null bruger alle grupper.</summary>
    [JsonPropertyName("groupId")]
    public Guid? GroupId { get; set; }

    /// <summary>Researcher med det samme uden først at stille opklarende spørgsmål.</summary>
    [JsonPropertyName("skipClarification")]
    public bool SkipClarification { get; set; }
}
