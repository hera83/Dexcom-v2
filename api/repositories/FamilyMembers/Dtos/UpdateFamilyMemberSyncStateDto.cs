namespace api.Repositories.FamilyMembers.Dtos;

/// <summary>Resultatet af en hentning fra Dexcom.</summary>
public class UpdateFamilyMemberSyncStateDto
{
    public DateTime? LastReadingAtUtc { get; set; }
    public DateTime LastSyncAtUtc { get; set; }
    public DateTime NextSyncAtUtc { get; set; }

    /// <summary>Tidspunktet for en hulsøgning, eller null for uændret.</summary>
    public DateTime? LastGapCheckAtUtc { get; set; }
}
