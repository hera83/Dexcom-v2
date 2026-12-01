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
    public DateTime StatusChangedAt { get; set; }
    public DateTime? LastReadingAt { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public DateTime NextSyncAt { get; set; }
    public DateTime? LastGapCheckAt { get; set; }
    public DateTime? LastLoginAttemptAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
