namespace api.Dtos.Follow;

/// <summary>Én følger eller invitation på medlemmets Dexcom-konto.</summary>
public class GetFollowersFollowResponseDto
{
    /// <summary>Kontaktens id hos Dexcom. Bruges i Follow/Delete.</summary>
    public Guid ContactId { get; set; }

    /// <summary>Følgerens navn i medlemmets følgerliste.</summary>
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Det navn, følgeren ser medlemmet under.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Om følgeren får data. false for en invitation, der ikke er accepteret, og for en følger, der er slået fra.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Tilstanden som Dexcoms tal. Betydningen kendes ikke sikkert. Set indtil nu: 2 for en invitation, der ikke er
    /// accepteret, 6 for en følger, der er slået til, og 7 for en følger, der er slået fra.
    /// </summary>
    public int State { get; set; }

    /// <summary>Dexcoms felt IsMonitoringSessionActive for følgeren.</summary>
    public bool IsMonitoringSessionActive { get; set; }

    /// <summary>Følgerens rettigheder som Dexcoms tal. 1 betyder, at følgeren kan se grafen.</summary>
    public int Permissions { get; set; }

    /// <summary>Abonnementets eller invitationens id hos Dexcom.</summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>Hvornår følgeren blev inviteret (UTC).</summary>
    public DateTime? CreatedAt { get; set; }

    /// <summary>Hvornår følgeren sidst blev ændret hos Dexcom (UTC).</summary>
    public DateTime? ModifiedAt { get; set; }

    /// <summary>Hvornår invitationen udløber (UTC), ca. 7 dage efter den blev sendt.</summary>
    public DateTime? InviteExpiresAt { get; set; }
}
