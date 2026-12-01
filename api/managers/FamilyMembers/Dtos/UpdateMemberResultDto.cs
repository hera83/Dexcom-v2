using api.Repositories.FamilyMembers.Dtos;

namespace api.Managers.FamilyMembers.Dtos;

public class UpdateMemberResultDto
{
    public UpdateMemberResult Result { get; set; }

    /// <summary>Medlemmet efter rettelsen. Kun sat ved Success.</summary>
    public FamilyMemberDto? Member { get; set; }
}
