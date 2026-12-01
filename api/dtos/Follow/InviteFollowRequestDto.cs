using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Follow;

[Description("En ny følger til medlemmets Dexcom-konto. Dexcom sender invitationen som e-mail med det samme.")]
public class InviteFollowRequestDto : IValidatableObject
{
    [Description("Følgerens navn i medlemmets følgerliste, fx Mormor. Skal være unikt på medlemmets Dexcom-konto (store og små bogstaver tæller ikke).")]
    [Required]
    [StringLength(200)]
    public string ContactName { get; set; } = string.Empty;

    [Description("Følgerens e-mailadresse. Dexcom sender invitationen hertil med det samme.")]
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string EmailAddress { get; set; } = string.Empty;

    [Description("Det navn, følgeren ser medlemmet under, og som står i invitationens e-mail. Standard: medlemmets navn i familien.")]
    [StringLength(200)]
    public string? DisplayName { get; set; }

    [Description("Følgerens alarmer. Udeladte alarmer og felter får standardværdierne fra Dexcoms egen app.")]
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
