namespace api.Managers.FamilyMembers.Dtos;

public enum UpdateMemberLoginResult
{
    Success,

    /// <summary>Medlemmet findes ikke i familien.</summary>
    NotFound,

    /// <summary>Dexcom afviste brugernavn eller adgangskode. Intet er ændret.</summary>
    DexcomAccountNotFound,

    /// <summary>Dexcom har låst kontoen efter for mange forkerte login-forsøg. Intet er ændret.</summary>
    DexcomAccountLocked,

    /// <summary>Det nye brugernavn hører til en anden Dexcom-konto end medlemmets. Intet er ændret.</summary>
    DifferentDexcomAccount
}
