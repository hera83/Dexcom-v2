namespace api.Managers.FamilyMembers.Dtos;

public enum SyncResult
{
    /// <summary>Hentningen lykkedes (også hvis der ikke var nye værdier).</summary>
    Synced,

    /// <summary>Medlemmet findes ikke (mere).</summary>
    NotFound,

    /// <summary>Login blev afvist, eller det gemte login kan ikke læses. Medlemmet er passivt.</summary>
    Passive,

    /// <summary>Dexcom svarede med en anden fejl. Medlemmet prøves igen om 5 minutter.</summary>
    Failed,

    /// <summary>Dexcom kan ikke nås, svarede ikke i tide eller begrænser kaldene. Workeren holder pause med alle kald.</summary>
    DexcomUnavailable
}
