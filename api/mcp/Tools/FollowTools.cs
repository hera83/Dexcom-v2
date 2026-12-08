using System.ComponentModel;
using api.Dtos.Follow;
using api.Infrastructure.Authentication;
using api.Infrastructure.Mcp;
using api.Managers.FamilyMembers.Dtos;
using api.Managers.FamilyMembers.Interfaces;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

// Tvillingen til FollowController: samme kald, DTO'er, mapper og adgang (StandardKeyOnly). Følgerne hentes og ændres direkte hos Dexcom.
[McpServerToolType]
public class FollowTools(IFamilyMemberManager familyMemberManager)
{
    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "follow_get_followers", Title = "Hent et medlems følgere",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("""
        Henter følgerne og de ventende invitationer på et medlems Dexcom-konto, dvs. de personer, der ser medlemmets værdier og får alarmer i appen Dexcom Follow. Hentes direkte fra Dexcom og indeholder navne (persondata).
        Find familyMemberId med family_get_all. Brug contactId fra svaret til follow_delete.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 404, hvis medlemmet ikke findes i familien, 409, hvis medlemmet er passivt, 502/504, hvis Dexcom ikke kan nås.
        API: GET /api/Follow/GetFollowers/{familyMemberId}
        """)]
    public async Task<List<GetFollowersFollowResponseDto>> GetFollowers(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid familyMemberId,
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.GetFollowersAsync(FamilyId(context), familyMemberId, cancellationToken);
        if (result.Result != FollowerResult.Success)
        {
            throw Failure(result.Result, familyMemberId);
        }

        return result.Followers.Select(x => x.ToGetFollowersFollowResponseDto()).ToList();
    }

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "follow_invite", Title = "Invitér en følger",
        ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [Description("""
        Inviterer en ny følger til et medlems Dexcom-konto med valgfrie alarmer i mmol/L. Dexcom sender invitationen som e-mail til følgeren med det samme, og følgeren skal acceptere den i appen Dexcom Follow inden for 7 dage.
        Find familyMemberId med family_get_all, og tjek med follow_get_followers, at contactName ikke er brugt. Bekræft navn og e-mailadresse med brugeren før kaldet: e-mailen kan ikke kaldes tilbage, og hvert kald sender en ny invitation.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 400 ved ugyldigt input (fx e-mailadresse eller alarmgrænser), 404, hvis medlemmet ikke findes i familien, 409, hvis navnet findes, eller medlemmet er passivt.
        API: POST /api/Follow/Invite/{familyMemberId}
        """)]
    public async Task<InviteFollowResponseDto> Invite(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid familyMemberId,
        [Description("Den nye følger og evt. alarmer.")] InviteFollowRequestDto request,
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var result = await familyMemberManager.InviteFollowerAsync(FamilyId(context), familyMemberId, request.ToInviteFollowerDto(), cancellationToken);
        if (result.Result != FollowerResult.Success)
        {
            throw Failure(result.Result, familyMemberId);
        }

        return result.ToInviteFollowResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "follow_delete", Title = "Fjern en følger",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true)]
    [Description("""
        Fjerner en følger eller trækker en invitation tilbage på et medlems Dexcom-konto. Følgeren får hverken data eller alarmer mere og får ingen besked.
        Find contactId med follow_get_followers. Kan ikke fortrydes: følgeren skal inviteres igen og vælge sine alarmer igen. Bekræft med brugeren før kaldet.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 404, hvis medlemmet ikke findes i familien, eller kontakten ikke står i følgerlisten, 409, hvis medlemmet er passivt.
        API: DELETE /api/Follow/Delete/{familyMemberId}/{contactId}
        """)]
    public async Task<string> Delete(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid familyMemberId,
        [Description("Følgerens contactId (GUID) fra follow_get_followers.")] Guid contactId,
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.DeleteFollowerAsync(FamilyId(context), familyMemberId, contactId, cancellationToken);
        return result == FollowerResult.Success
            ? $"Følgeren {contactId} er fjernet fra medlemmets Dexcom-konto."
            : throw Failure(result, familyMemberId);
    }

    // Samme statuskoder som FollowController.Failure.
    private static Exception Failure(FollowerResult result, Guid familyMemberId) => result switch
    {
        FollowerResult.MemberPassive => McpErrors.Conflict(
            "Medlemmet er passivt: Dexcom afviser medlemmets login. Et nyt login gives af en person via API'et (Family/UpdateLogin), ikke via MCP. Se status med family_get_by_id."),
        FollowerResult.ContactNameAlreadyExists => McpErrors.Conflict(
            "Medlemmets Dexcom-konto har allerede en følger eller kontakt med det navn. Se navnene med follow_get_followers, og vælg et andet contactName."),
        FollowerResult.FollowerNotFound => McpErrors.NotFound(
            "Kontakten står ikke i medlemmets følgerliste. Find gyldige contactId'er med follow_get_followers."),
        _ => McpErrors.NotFound($"Medlemmet {familyMemberId} findes ikke i familien. Find gyldige id'er med family_get_all.")
    };

    // StandardKeyOnly på hvert tool sikrer, at kalderen er en standard-nøgle og dermed har et nøgle-id (familien).
    private static Guid FamilyId(RequestContext<CallToolRequestParams> context) =>
        (context.User is null ? null : ApiKeyPrincipal.GetKeyId(context.User))
        ?? throw new InvalidOperationException("Kalderen har intet nøgle-id, selv om StandardKeyOnly kræver det.");
}
