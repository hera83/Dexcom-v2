using System.ComponentModel;

namespace api.Dtos.Family;

[Description("Et medlems gemte glukoseværdier i perioden, ældste først.")]
public class GetValuesFamilyResponseDto
{
    [Description("Medlemmets id.")]
    public Guid MemberId { get; set; }

    [Description("Periodens start (UTC), fra og med.")]
    public DateTime FromUtc { get; set; }

    [Description("Periodens slut (UTC), til men ikke med.")]
    public DateTime ToUtc { get; set; }

    [Description("Enheden for Value: mmol/L.")]
    public string Unit { get; set; } = string.Empty;

    [Description("Antal værdier i Items.")]
    public int Count { get; set; }

    [Description("Værdierne i perioden, ældste først.")]
    public List<GlucoseValueDto> Items { get; set; } = [];
}
