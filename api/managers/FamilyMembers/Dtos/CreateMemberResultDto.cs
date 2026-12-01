using api.Repositories.FamilyMembers.Dtos;

namespace api.Managers.FamilyMembers.Dtos;

public class CreateMemberResultDto
{
    public CreateMemberResult Result { get; set; }

    /// <summary>Det nye medlem. Kun sat ved Success.</summary>
    public FamilyMemberDto? Member { get; set; }

    /// <summary>Antal værdier, der blev hentet fra Dexcom og gemt. 0 kan betyde, at deling er slået fra hos Dexcom.</summary>
    public int ImportedReadings { get; set; }
}
