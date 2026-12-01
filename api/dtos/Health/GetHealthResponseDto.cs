using System.ComponentModel;

namespace api.Dtos.Health;

[Description("Om API'et kører.")]
public class GetHealthResponseDto
{
    [Description("Healthy, når API'et kører.")]
    public string Status { get; set; } = string.Empty;

    [Description("Serverens tid (UTC).")]
    public DateTime TimestampUtc { get; set; }
}
