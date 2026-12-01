namespace api.Managers.FamilyMembers.Dtos;

public enum FollowerResult
{
    Success,

    /// <summary>Medlemmet findes ikke i familien. Dexcom er ikke kaldt.</summary>
    MemberNotFound,

    /// <summary>Medlemmets Dexcom-login virker ikke: medlemmet er passivt, eller Dexcom afviste det gemte login nu.</summary>
    MemberPassive,

    /// <summary>Medlemmets Dexcom-konto har allerede en kontakt med navnet. Intet er oprettet.</summary>
    ContactNameAlreadyExists,

    /// <summary>Kontakten står ikke i medlemmets følgerliste, eller den er allerede slettet.</summary>
    FollowerNotFound
}
