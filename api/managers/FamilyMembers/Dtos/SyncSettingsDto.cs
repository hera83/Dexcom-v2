namespace api.Managers.FamilyMembers.Dtos;

/// <summary>Indstillingerne for synkroniseringen. Læses af FamilySyncWorker fra sektionen Family.</summary>
public class SyncSettingsDto
{
    /// <summary>Hvor længe et passivt medlem venter før næste automatiske login-forsøg (Family:PassiveRetryMinutes).</summary>
    public TimeSpan PassiveRetryInterval { get; set; } = TimeSpan.FromHours(6);

    /// <summary>Hvor ofte der højst ledes efter huller i det seneste døgn (Family:GapCheckIntervalMinutes).</summary>
    public TimeSpan GapCheckInterval { get; set; } = TimeSpan.FromHours(1);
}
