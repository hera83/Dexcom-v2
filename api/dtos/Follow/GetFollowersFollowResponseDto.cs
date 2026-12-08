using System.ComponentModel;

namespace api.Dtos.Follow;

[Description("Én følger eller invitation på medlemmets Dexcom-konto. Navne og e-mailadresser er persondata.")]
public class GetFollowersFollowResponseDto
{
    [Description("Kontaktens id hos Dexcom. Bruges som contactId, når følgeren skal slettes (Follow/Delete).")]
    public Guid ContactId { get; set; }

    [Description("Følgerens navn i medlemmets følgerliste, fx Mormor.")]
    public string ContactName { get; set; } = string.Empty;

    [Description("Det navn, følgeren ser medlemmet under.")]
    public string DisplayName { get; set; } = string.Empty;

    [Description("Om følgeren får data. false for en invitation, der ikke er accepteret, og for en følger, der er slået fra i Dexcom-appen.")]
    public bool IsEnabled { get; set; }

    [Description("Tilstanden som Dexcoms tal. Betydningen kendes ikke sikkert. Set indtil nu: 2 for en invitation, der ikke er accepteret, 6 for en følger, der er slået til, og 7 for en følger, der er slået fra.")]
    public int State { get; set; }

    [Description("Dexcoms felt IsMonitoringSessionActive for følgeren.")]
    public bool IsMonitoringSessionActive { get; set; }

    [Description("Følgerens rettigheder som Dexcoms tal. 1 betyder, at følgeren kan se grafen.")]
    public int Permissions { get; set; }

    [Description("Abonnementets eller invitationens id hos Dexcom.")]
    public Guid SubscriptionId { get; set; }

    [Description("Hvornår følgeren blev inviteret (UTC).")]
    public DateTime? CreatedAtUtc { get; set; }

    [Description("Hvornår følgeren sidst blev ændret hos Dexcom (UTC).")]
    public DateTime? ModifiedAtUtc { get; set; }

    [Description("Hvornår invitationen udløber (UTC), ca. 7 dage efter den blev sendt. Har kun betydning, mens den ikke er accepteret.")]
    public DateTime? InviteExpiresAtUtc { get; set; }
}
