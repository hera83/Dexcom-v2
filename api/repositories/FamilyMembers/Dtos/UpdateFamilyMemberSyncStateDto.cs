namespace api.Repositories.FamilyMembers.Dtos;

/// <summary>Resultatet af en hentning fra Dexcom.</summary>
public class UpdateFamilyMemberSyncStateDto
{
    public DateTime? LastReadingAt { get; set; }
    public DateTime LastSyncAt { get; set; }
    public DateTime NextSyncAt { get; set; }

    /// <summary>Tidspunktet for en hulsøgning, eller null for uændret.</summary>
    public DateTime? LastGapCheckAt { get; set; }
}
