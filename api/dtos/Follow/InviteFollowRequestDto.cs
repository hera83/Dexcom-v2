using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Follow;

public class InviteFollowRequestDto : IValidatableObject
{
    /// <summary>Følgerens navn i medlemmets følgerliste, fx Mormor. Skal være unikt på medlemmets Dexcom-konto.</summary>
    [Required]
    [StringLength(200)]
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Følgerens e-mailadresse. Dexcom sender invitationen hertil med det samme.</summary>
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string EmailAddress { get; set; } = string.Empty;

    /// <summary>Det navn, følgeren ser medlemmet under, og som står i invitationens e-mail. Standard: medlemmets navn i familien.</summary>
    [StringLength(200)]
    public string? DisplayName { get; set; }

    /// <summary>Følgerens alarmer. Udeladte alarmer og felter får standardværdierne fra Dexcoms egen app.</summary>
    public FollowAlertsDto? Alerts { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Alerts?.UrgentLow?.Threshold is not null)
        {
            yield return new ValidationResult("Akut lav har den faste grænse 3.1 og kan ikke ændres.", ["Alerts.UrgentLow.Threshold"]);
        }

        if (Alerts?.NoData?.Threshold is not null)
        {
            yield return new ValidationResult("Ingen data har ingen grænse.", ["Alerts.NoData.Threshold"]);
        }

        var settings = Alerts.ToAlertSettingsDto();
        if (settings.LowAlert.MaxValue >= settings.HighAlert.MinValue)
        {
            yield return new ValidationResult("Grænsen for lav skal være under grænsen for høj.", ["Alerts.Low.Threshold", "Alerts.High.Threshold"]);
        }
    }
}
