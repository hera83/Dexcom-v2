using api.Repositories.FamilyMembers.Dtos;

namespace api.Managers.FamilyMembers.Dtos;

public class UpdateMemberResultDto
{
    public UpdateMemberResult Result { get; set; }

    /// <summary>Medlemmet efter rettelsen. Kun sat ved Success.</summary>
    public FamilyMemberDto? Member { get; set; }

    /// <summary>Antal værdier, der blev hentet efter et nyt login. 0, når login ikke er ændret.</summary>
    public int ImportedReadings { get; set; }
}
