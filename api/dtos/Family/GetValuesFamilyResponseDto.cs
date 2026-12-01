namespace api.Dtos.Family;

public class GetValuesFamilyResponseDto
{
    public Guid MemberId { get; set; }
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }

    /// <summary>Enheden for Value: mmol/L.</summary>
    public string Unit { get; set; } = string.Empty;

    public int Count { get; set; }

    /// <summary>Værdierne i perioden, ældste først.</summary>
    public List<GlucoseValueDto> Items { get; set; } = [];
}
