namespace api.Managers.FamilyMembers.Dtos;

/// <summary>Perioden for et medlems værdier: fra og med FromUtc til (men ikke med) ToUtc.</summary>
public class GetValuesDto
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
}
