using api.Data.Models;

namespace api.Repositories.FamilyMembers.Dtos;

/// <summary>Et medlem uden adgangskode og session. AccountName er dekrypteret.</summary>
public class FamilyMemberDto
{
    public Guid Id { get; set; }
    public Guid ApiKeyId { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Dexcom-brugernavnet, eller null, hvis det ikke kan dekrypteres (fx fordi Family:EncryptionKey er skiftet).</summary>
    public string? AccountName { get; set; }

    public Guid DexcomAccountId { get; set; }
    public FamilyMemberStatus Status { get; set; }
    public FamilyMemberStatusReason? StatusReason { get; set; }
    public DateTime StatusChangedAtUtc { get; set; }
    public DateTime? LastReadingAtUtc { get; set; }
    public DateTime? LastSyncAtUtc { get; set; }
    public DateTime NextSyncAtUtc { get; set; }
    public DateTime? LastGapCheckAtUtc { get; set; }
    public DateTime? LastLoginAttemptAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
