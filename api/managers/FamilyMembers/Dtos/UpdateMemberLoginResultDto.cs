using api.Repositories.FamilyMembers.Dtos;

namespace api.Managers.FamilyMembers.Dtos;

public class UpdateMemberLoginResultDto
{
    public UpdateMemberLoginResult Result { get; set; }

    /// <summary>Medlemmet efter det nye login. Kun sat ved Success.</summary>
    public FamilyMemberDto? Member { get; set; }

    /// <summary>Antal værdier, der blev hentet fra Dexcom og gemt efter login. 0 kan betyde, at deling er slået fra hos Dexcom.</summary>
    public int ImportedReadings { get; set; }
}
