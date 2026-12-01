using api.Data.Models;
using api.Managers.FamilyMembers.Dtos;
using api.Repositories.FamilyMembers.Dtos;
using api.Services.Dexcom;
using api.Services.Dexcom.Dtos.Publisher;

namespace api.Managers.FamilyMembers;

// Følgere på medlemmets Dexcom-konto (FollowController). Sessionen genbruges som i synkroniseringen. Et passivt medlem får
// intet login-forsøg her, så et afvist login ikke prøves igen (kontolås). Navne og e-mailadresser logges aldrig, kun id'er.
public partial class FamilyMemberManager
{
    public async Task<GetFollowersResultDto> GetFollowersAsync(Guid apiKeyId, Guid memberId, CancellationToken cancellationToken = default)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(apiKeyId, memberId, cancellationToken);
        if (member is null)
        {
            return new GetFollowersResultDto { Result = FollowerResult.MemberNotFound };
        }

        var followers = await WithSessionAsync(member,
            sessionId => dexcomService.ListPublisherAccountSubscriptionsAsync(sessionId, cancellationToken), cancellationToken);
        return followers is null
            ? new GetFollowersResultDto { Result = FollowerResult.MemberPassive }
            : new GetFollowersResultDto { Result = FollowerResult.Success, Followers = followers.Value.Value };
    }

    public async Task<InviteFollowerResultDto> InviteFollowerAsync(
        Guid apiKeyId,
        Guid memberId,
        InviteFollowerDto dto,
        CancellationToken cancellationToken = default)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(apiKeyId, memberId, cancellationToken);
        if (member is null)
        {
            return new InviteFollowerResultDto { Result = FollowerResult.MemberNotFound };
        }

        // Dexcom ser "Anne" og "Anne " som to navne, så navnene trimmes, før de tjekkes og sendes.
        var contactName = dto.ContactName.Trim();
        var emailAddress = dto.EmailAddress.Trim();
        var displayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? member.Name : dto.DisplayName.Trim();

        // Kun det første kald kan give et nyt login. De næste kald bruger samme session, så kontakten aldrig oprettes to gange.
        var exists = await WithSessionAsync(member, sessionId => dexcomService.DoesContactExistByNameAsync(sessionId,
            new DoesContactExistByNameRequestDto { ContactName = contactName }, cancellationToken), cancellationToken);
        if (exists is null)
        {
            return new InviteFollowerResultDto { Result = FollowerResult.MemberPassive };
        }

        var (session, alreadyExists) = exists.Value;
        if (alreadyExists)
        {
            return new InviteFollowerResultDto { Result = FollowerResult.ContactNameAlreadyExists };
        }

        var contactId = await dexcomService.CreateContactAsync(session,
            new CreateContactRequestDto { ContactName = contactName, EmailAddress = emailAddress }, cancellationToken);

        // En kontakt uden invitation kan ikke ses i følgerlisten. Fejler invitationen (også ved annullering), slettes den igen.
        Guid subscriptionId;
        try
        {
            subscriptionId = await dexcomService.CreateSubscriptionInvitationAsync(session, contactId,
                new CreateSubscriptionInvitationRequestDto { AlertSettings = dto.AlertSettings, DisplayName = displayName }, cancellationToken);
        }
        catch
        {
            await DeleteContactAfterFailedInvitationAsync(memberId, session, contactId);
            throw;
        }

        logger.LogInformation("Follower {ContactId} invited to family member {MemberId}", contactId, memberId);
        return new InviteFollowerResultDto
        {
            Result = FollowerResult.Success,
            ContactId = contactId,
            SubscriptionId = subscriptionId,
            ContactName = contactName,
            EmailAddress = emailAddress,
            DisplayName = displayName,
            AlertSettings = dto.AlertSettings
        };
    }

    public async Task<FollowerResult> DeleteFollowerAsync(Guid apiKeyId, Guid memberId, Guid contactId, CancellationToken cancellationToken = default)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(apiKeyId, memberId, cancellationToken);
        if (member is null)
        {
            return FollowerResult.MemberNotFound;
        }

        // Kun en kontakt fra medlemmets egen følgerliste slettes, så et forkert id aldrig rammer noget andet.
        var followers = await WithSessionAsync(member,
            sessionId => dexcomService.ListPublisherAccountSubscriptionsAsync(sessionId, cancellationToken), cancellationToken);
        if (followers is null)
        {
            return FollowerResult.MemberPassive;
        }

        var (session, list) = followers.Value;
        if (list.All(x => x.ContactId != contactId) || !await dexcomService.DeleteContactAsync(session, contactId, cancellationToken))
        {
            return FollowerResult.FollowerNotFound;
        }

        logger.LogInformation("Follower {ContactId} deleted from family member {MemberId}", contactId, memberId);
        return FollowerResult.Success;
    }

    // Kalder Dexcom med medlemmets gemte session. Mangler den, eller er den udløbet, logges der ind én gang med det gemte
    // login, og kaldet prøves én gang til. Giver sessionen og svaret, eller null, hvis medlemmet er (eller nu blev) passivt.
    private async Task<(Guid SessionId, T Value)?> WithSessionAsync<T>(
        FamilyMemberDto member,
        Func<Guid, Task<T>> call,
        CancellationToken cancellationToken)
    {
        if (member.Status == FamilyMemberStatus.Passive)
        {
            return null;
        }

        var credentials = await familyMemberRepository.GetCredentialsAsync(member.Id, cancellationToken);
        if (credentials is null)
        {
            return null;
        }

        var sessionId = credentials.SessionId ?? await LoginWithStoredCredentialsAsync(member, credentials, cancellationToken);
        if (sessionId is null)
        {
            return null;
        }

        try
        {
            return (sessionId.Value, await call(sessionId.Value));
        }
        catch (DexcomException ex) when (ex.ErrorKind == DexcomErrorKind.SessionExpired)
        {
            logger.LogInformation("Dexcom session for family member {MemberId} expired. Logging in again", member.Id);
            var renewed = await LoginWithStoredCredentialsAsync(member, credentials, cancellationToken);
            if (renewed is null)
            {
                return null;
            }

            return (renewed.Value, await call(renewed.Value));
        }
    }

    // Oprydning efter en fejlet invitation. Den oprindelige fejl kastes bagefter, så her logges kun, om oprydningen lykkedes.
    private async Task DeleteContactAfterFailedInvitationAsync(Guid memberId, Guid sessionId, Guid contactId)
    {
        try
        {
            await dexcomService.DeleteContactAsync(sessionId, contactId, CancellationToken.None);
            logger.LogWarning("The invitation of follower {ContactId} to family member {MemberId} failed. The contact was deleted again",
                contactId, memberId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "The invitation of follower {ContactId} to family member {MemberId} failed, and the contact could not be deleted again",
                contactId, memberId);
        }
    }
}
