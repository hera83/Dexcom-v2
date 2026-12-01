namespace api.Services.Dexcom.Dtos.General;

public sealed class AuthenticatePublisherAccountRequestDto
{
    /// <summary>Dexcom-brugernavnet, e-mailadressen eller telefonnummeret med + og landekode (fx +4512345678).</summary>
    public string AccountName { get; set; } = string.Empty;

    /// <summary>Dexcom-adgangskoden. Sendes kun i body'en og kommer aldrig i fejlbeskeder.</summary>
    public string Password { get; set; } = string.Empty;
}
