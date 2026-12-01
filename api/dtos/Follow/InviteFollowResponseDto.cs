using System.ComponentModel;

namespace api.Dtos.Follow;

[Description("Den sendte invitation. Følgeren står i følgerlisten med IsEnabled false, indtil invitationen er accepteret.")]
public class InviteFollowResponseDto
{
    [Description("Den nye kontakts id hos Dexcom. Bruges som contactId, hvis følgeren skal slettes igen (Follow/Delete).")]
    public Guid ContactId { get; set; }

    [Description("Invitationens id (SubscriptionId i følgerlisten).")]
    public Guid SubscriptionId { get; set; }

    [Description("Følgerens navn i følgerlisten, som det blev sendt til Dexcom.")]
    public string ContactName { get; set; } = string.Empty;

    [Description("Adressen, Dexcom har sendt invitationen til.")]
    public string EmailAddress { get; set; } = string.Empty;

    [Description("Det navn, følgeren ser medlemmet under.")]
    public string DisplayName { get; set; } = string.Empty;

    [Description("De alarmer, invitationen blev sendt med, i mmol/L.")]
    public FollowAlertsDto Alerts { get; set; } = new();
}
