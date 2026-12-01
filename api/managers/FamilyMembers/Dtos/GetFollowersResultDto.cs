using api.Services.Dexcom.Dtos.Publisher;

namespace api.Managers.FamilyMembers.Dtos;

public class GetFollowersResultDto
{
    public FollowerResult Result { get; set; }

    /// <summary>Medlemmets følgere og invitationer fra Dexcom. Kun sat ved Success. Indeholder persondata, så den må ikke logges.</summary>
    public IReadOnlyList<ListPublisherAccountSubscriptionsResponseDto> Followers { get; set; } = [];
}
