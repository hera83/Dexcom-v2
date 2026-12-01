namespace api.Dtos.Family;

public class UpdateLoginFamilyResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Dexcom-brugernavnet, eller null, hvis det ikke kan læses (fx efter et nyt Family:EncryptionKey).</summary>
    public string? AccountName { get; set; }

    /// <summary>Active (data hentes) eller Passive (login virker ikke).</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Hvorfor medlemmet er passivt: InvalidCredentials, AccountLocked eller CredentialsUnreadable. Ellers null.</summary>
    public string? StatusReason { get; set; }

    public DateTime StatusChangedAt { get; set; }

    /// <summary>Tidspunktet for den nyeste gemte værdi (UTC), eller null.</summary>
    public DateTime? LastReadingAt { get; set; }

    /// <summary>Den sidste vellykkede hentning fra Dexcom (UTC), eller null.</summary>
    public DateTime? LastSyncAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Antal værdier, der blev hentet fra Dexcom og gemt efter login. 0 kan betyde, at deling er slået fra hos Dexcom.</summary>
    public int ImportedReadings { get; set; }
}
