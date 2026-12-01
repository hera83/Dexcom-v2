using api.Services.Dexcom.Dtos.Publisher;

namespace api.Managers.FamilyMembers.Dtos;

/// <summary>En ny følger på medlemmets Dexcom-konto. Indeholder persondata, så den må ikke logges.</summary>
public class InviteFollowerDto
{
    /// <summary>Følgerens navn i følgerlisten. Trimmes, og skal være unikt på kontoen.</summary>
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Følgerens e-mailadresse. Dexcom sender invitationen hertil med det samme.</summary>
    public string EmailAddress { get; set; } = string.Empty;

    /// <summary>Det navn, følgeren ser medlemmet under. null eller tom: medlemmets navn i familien.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Følgerens alarmer i mg/dL. Standarden er den, Dexcoms egen app sender.</summary>
    public AlertSettingsDto AlertSettings { get; set; } = new();
}
