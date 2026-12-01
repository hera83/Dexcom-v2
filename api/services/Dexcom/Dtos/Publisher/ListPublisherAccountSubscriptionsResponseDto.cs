namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>
/// Én følger (eller invitation) på kontoen. Indeholder persondata (navne), så den må ikke logges.
/// Datoerne kommer som <c>{ "DateTime", "OffsetMinutes" }</c> og læses af DexcomDateJsonConverter.
/// </summary>
public sealed class ListPublisherAccountSubscriptionsResponseDto
{
    /// <summary>Kontaktens id. Bruges, når kontakten skal slettes. En kontakt uden invitation er ikke med i listen.</summary>
    public Guid ContactId { get; set; }

    /// <summary>Kontaktens navn (følgerens navn hos brugeren).</summary>
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Det navn, følgeren ser brugeren under.</summary>
    public string DisplayName { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public bool IsMonitoringSessionActive { get; set; }

    /// <summary>Følgerens rettigheder som Dexcoms tal. 1 betyder, at følgeren kan se grafen. Resten af betydningen kendes ikke.</summary>
    public int Permissions { get; set; }

    /// <summary>
    /// Invitationens eller abonnementets tilstand som Dexcoms tal. Betydningen kendes ikke sikkert.
    /// Set i testene 2026-11-11: 2 for en ny invitation, der ikke er accepteret (IsEnabled = false),
    /// 6 sammen med IsEnabled = true og 7 sammen med IsEnabled = false.
    /// </summary>
    public int State { get; set; }

    /// <summary>
    /// Følgerens id hos Dexcom. Nul-GUID'en for en invitation, der ikke er accepteret. I testen 2026-11-11 var den
    /// også nul for én aktiv følger, så nul betyder ikke sikkert, at invitationen ikke er accepteret.
    /// </summary>
    public Guid SubscriberId { get; set; }

    /// <summary>Abonnementets id. Det er det id, CreateSubscriptionInvitationAsync giver.</summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>Var nul-GUID'en for alle følgere og for en ny invitation i testen 2026-11-11.</summary>
    public Guid InvitationId { get; set; }

    public DateTimeOffset? DateTimeCreated { get; set; }

    public DateTimeOffset? DateTimeModified { get; set; }

    /// <summary>Hvornår invitationen udløber: ca. 7 dage efter oprettelsen (6 dage og 20 timer i testen 2026-11-11).</summary>
    public DateTimeOffset? InviteExpires { get; set; }
}
