namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>En ny kontakt (kommende følger). Indeholder persondata, så den må ikke logges.</summary>
public sealed class CreateContactRequestDto
{
    /// <summary>
    /// Kontaktens navn, som det skal stå i følgerlisten (ContactName). Sendes præcis som givet. Navnet skal være unikt
    /// på kontoen uden forskel på store og små bogstaver. Tjek først med DoesContactExistByNameAsync, om det findes.
    /// </summary>
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Kontaktens e-mailadresse (kun selve adressen). CreateSubscriptionInvitationAsync sender invitationen hertil.</summary>
    public string EmailAddress { get; set; } = string.Empty;
}
