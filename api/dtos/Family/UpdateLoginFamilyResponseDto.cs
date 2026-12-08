using System.ComponentModel;

namespace api.Dtos.Family;

[Description("Medlemmet efter det nye login og antallet af værdier, der blev hentet fra Dexcom.")]
public class UpdateLoginFamilyResponseDto
{
    [Description("Medlemmets id (GUID). Bruges som id og familyMemberId i de andre kald.")]
    public Guid Id { get; set; }

    [Description("Medlemmets navn i familien, fx Emma.")]
    public string Name { get; set; } = string.Empty;

    [Description("Medlemmets Dexcom-brugernavn, e-mail eller telefonnummer, eller null, hvis det ikke kan læses (fx efter et nyt Family:EncryptionKey).")]
    public string? AccountName { get; set; }

    [Description("Active (værdierne hentes fra Dexcom) eller Passive (Dexcom afviser login, og der hentes ingen nye værdier).")]
    public string Status { get; set; } = string.Empty;

    [Description("Hvorfor medlemmet er passivt: InvalidCredentials (forkert login), AccountLocked (kontoen er låst) eller CredentialsUnreadable (det gemte login kan ikke læses). null for et aktivt medlem.")]
    public string? StatusReason { get; set; }

    [Description("Hvornår Status sidst skiftede (UTC).")]
    public DateTime StatusChangedAtUtc { get; set; }

    [Description("Tidspunktet for den nyeste gemte glukoseværdi (UTC), eller null, hvis der ingen værdier er.")]
    public DateTime? LastReadingAtUtc { get; set; }

    [Description("Den sidste vellykkede hentning fra Dexcom (UTC), eller null.")]
    public DateTime? LastSyncAtUtc { get; set; }

    [Description("Hvornår medlemmet blev tilføjet (UTC).")]
    public DateTime CreatedAtUtc { get; set; }

    [Description("Hvornår medlemmet sidst blev ændret (UTC).")]
    public DateTime UpdatedAtUtc { get; set; }

    [Description("Antal manglende værdier fra det seneste døgn, der blev hentet fra Dexcom og gemt efter login. 0 kan betyde, at intet manglede, eller at deling er slået fra hos Dexcom.")]
    public int ImportedReadings { get; set; }
}
