namespace api.Dtos.Follow;

public class InviteFollowResponseDto
{
    /// <summary>Den nye kontakts id hos Dexcom. Bruges i Follow/Delete.</summary>
    public Guid ContactId { get; set; }

    /// <summary>Invitationens id (SubscriptionId i Follow/GetFollowers).</summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>Følgerens navn i følgerlisten, som det blev sendt til Dexcom.</summary>
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Adressen, Dexcom har sendt invitationen til.</summary>
    public string EmailAddress { get; set; } = string.Empty;

    /// <summary>Det navn, følgeren ser medlemmet under.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>De alarmer, invitationen blev sendt med, i mmol/L.</summary>
    public FollowAlertsDto Alerts { get; set; } = new();
}
