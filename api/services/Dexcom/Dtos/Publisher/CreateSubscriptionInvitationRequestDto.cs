using System.Text.Json.Serialization;

namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>
/// Invitationen til en kontakt fra CreateContactAsync. Dto'en er body'en, som Dexcom forventer i PascalCase
/// og i samme rækkefølge som Dexcoms egen app. Kontaktens id er en parameter til metoden.
/// </summary>
public sealed class CreateSubscriptionInvitationRequestDto
{
    /// <summary>Følgerens alarmer. Standarden er den, Dexcoms egen app sender (se AlertSettingsDto).</summary>
    [JsonPropertyName("AlertSettings")]
    public AlertSettingsDto AlertSettings { get; set; } = new();

    /// <summary>Følgerens rettigheder som Dexcoms tal. 1 betyder, at følgeren kan se grafen.</summary>
    [JsonPropertyName("Permissions")]
    public int Permissions { get; set; } = 1;

    /// <summary>Det navn, følgeren ser brugeren under (DisplayName i følgerlisten). Står også i invitationens e-mail.</summary>
    [JsonPropertyName("DisplayName")]
    public string DisplayName { get; set; } = string.Empty;
}
