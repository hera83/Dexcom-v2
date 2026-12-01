namespace api.Data.Models;

public class FamilyMember : EntityBase
{
    /// <summary>Familien er en standard-nøgle. Slettes nøglen, slettes medlemmet også.</summary>
    public Guid ApiKeyId { get; set; }
    public ApiKey? ApiKey { get; set; }

    public string Name { get; set; } = string.Empty;
    public string AccountNameEncrypted { get; set; } = string.Empty;
    public string PasswordEncrypted { get; set; } = string.Empty;
    public Guid DexcomAccountId { get; set; }
    public string? SessionIdEncrypted { get; set; }

    public FamilyMemberStatus Status { get; set; } = FamilyMemberStatus.Active;
    public FamilyMemberStatusReason? StatusReason { get; set; }
    public DateTime StatusChangedAt { get; set; }

    public DateTime? LastReadingAt { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public DateTime NextSyncAt { get; set; }

    /// <summary>Sidste gang workeren ledte efter huller i det seneste døgn, eller null.</summary>
    public DateTime? LastGapCheckAt { get; set; }

    /// <summary>Sidste login-forsøg hos Dexcom (godkendt eller afvist), eller null.</summary>
    public DateTime? LastLoginAttemptAt { get; set; }
}
