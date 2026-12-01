using api.Services.Dexcom.Dtos.Publisher;

namespace api.Managers.FamilyMembers.Dtos;

public class InviteFollowerResultDto
{
    public FollowerResult Result { get; set; }

    /// <summary>Den nye kontakts id hos Dexcom. Kun sat ved Success.</summary>
    public Guid ContactId { get; set; }

    /// <summary>Invitationens id (SubscriptionId i følgerlisten). Kun sat ved Success.</summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>Kontaktnavnet, som det blev sendt til Dexcom (trimmet).</summary>
    public string ContactName { get; set; } = string.Empty;

    public string EmailAddress { get; set; } = string.Empty;

    /// <summary>Visningsnavnet, som det blev sendt til Dexcom (trimmet, eller medlemmets navn).</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>De alarmer, invitationen blev sendt med. Kun sat ved Success.</summary>
    public AlertSettingsDto? AlertSettings { get; set; }
}
