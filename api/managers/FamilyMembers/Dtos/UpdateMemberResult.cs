namespace api.Managers.FamilyMembers.Dtos;

public enum UpdateMemberResult
{
    Success,

    /// <summary>Medlemmet findes ikke i familien.</summary>
    NotFound,

    /// <summary>Familien har allerede et andet medlem med navnet. Dexcom er ikke kaldt.</summary>
    NameAlreadyExists,

    /// <summary>Dexcom afviste brugernavn eller adgangskode. Intet er ændret.</summary>
    DexcomAccountNotFound,

    /// <summary>Dexcom har låst kontoen efter for mange forkerte login-forsøg. Intet er ændret.</summary>
    DexcomAccountLocked,

    /// <summary>Det nye brugernavn hører til en anden Dexcom-konto end medlemmets. Intet er ændret.</summary>
    DifferentDexcomAccount
}
