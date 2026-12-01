using api.Dtos.Follow;
using api.Infrastructure.Authentication;
using api.Managers.FamilyMembers.Dtos;
using api.Managers.FamilyMembers.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

// Følgere på et familiemedlems Dexcom-konto. familyMemberId er medlemmets id fra Family, og familien er standard-nøglen,
// der kalder. Et medlem i en anden familie giver 404. Følgerne gemmes ikke i app.db, men hentes fra Dexcom ved hvert kald.
[ApiController]
[Route("api/[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
public class FollowController(IFamilyMemberManager familyMemberManager) : ControllerBase
{
    [HttpGet("{familyMemberId:guid}")]
    public async Task<ActionResult<List<GetFollowersFollowResponseDto>>> GetFollowers(Guid familyMemberId, CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.GetFollowersAsync(FamilyId, familyMemberId, cancellationToken);
        if (result.Result != FollowerResult.Success)
        {
            return Failure(result.Result);
        }

        return Ok(result.Followers.Select(x => x.ToGetFollowersFollowResponseDto()).ToList());
    }

    [HttpPost("{familyMemberId:guid}")]
    public async Task<ActionResult<InviteFollowResponseDto>> Invite(
        Guid familyMemberId,
        InviteFollowRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.InviteFollowerAsync(FamilyId, familyMemberId, request.ToInviteFollowerDto(), cancellationToken);
        if (result.Result != FollowerResult.Success)
        {
            return Failure(result.Result);
        }

        return CreatedAtAction(nameof(GetFollowers), new { familyMemberId }, result.ToInviteFollowResponseDto());
    }

    [HttpDelete("{familyMemberId:guid}/{contactId:guid}")]
    public async Task<IActionResult> Delete(Guid familyMemberId, Guid contactId, CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.DeleteFollowerAsync(FamilyId, familyMemberId, contactId, cancellationToken);
        return result == FollowerResult.Success ? NoContent() : Failure(result);
    }

    private ActionResult Failure(FollowerResult result) => result switch
    {
        FollowerResult.MemberPassive => Problem(statusCode: StatusCodes.Status409Conflict,
            title: "Medlemmet er passivt",
            detail: "Medlemmets Dexcom-login virker ikke. Giv medlemmet nyt login med Family/UpdateLogin, og prøv igen."),
        FollowerResult.ContactNameAlreadyExists => Problem(statusCode: StatusCodes.Status409Conflict,
            title: "Navnet findes allerede",
            detail: "Medlemmets Dexcom-konto har allerede en følger eller kontakt med det navn."),
        FollowerResult.FollowerNotFound => Problem(statusCode: StatusCodes.Status404NotFound,
            title: "Følgeren findes ikke",
            detail: "Kontakten står ikke i medlemmets følgerliste."),
        _ => NotFound()
    };

    // StandardKeyOnly sikrer, at kalderen er en standard-nøgle og dermed har et nøgle-id.
    private Guid FamilyId => ApiKeyPrincipal.GetKeyId(User)
        ?? throw new InvalidOperationException("Kalderen har intet nøgle-id, selv om StandardKeyOnly kræver det.");
}
