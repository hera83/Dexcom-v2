namespace api.Managers.FamilyMembers.Dtos;

/// <summary>Perioden (fra og med FromUtc til, men ikke med, ToUtc) og intervallet Low-High i mmol/L.</summary>
public class GetStatisticsDto
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public decimal Low { get; set; }
    public decimal High { get; set; }
}
