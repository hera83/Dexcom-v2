using api.Repositories.GlucoseReadings.Dtos;

namespace api.Managers.FamilyMembers.Dtos;

public class MemberValuesDto
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }

    /// <summary>Værdierne i perioden i mg/dL, ældste først.</summary>
    public List<GlucoseReadingDto> Readings { get; set; } = [];
}
