namespace api.Services.Dexcom.Dtos.General;

public sealed class LoginPublisherAccountByIdRequestDto
{
    /// <summary>Konto-id'et fra AuthenticatePublisherAccountAsync eller fra URL'en på Dexcoms kontoside.</summary>
    public Guid AccountId { get; set; }

    /// <summary>Dexcom-adgangskoden. Sendes kun i body'en og kommer aldrig i fejlbeskeder.</summary>
    public string Password { get; set; } = string.Empty;
}
