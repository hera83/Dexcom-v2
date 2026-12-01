namespace api.Managers.FamilyMembers.Dtos;

public enum CreateMemberResult
{
    Success,

    /// <summary>Familien har allerede et medlem med navnet. Dexcom er ikke kaldt.</summary>
    NameAlreadyExists,

    /// <summary>Dexcom afviste brugernavn eller adgangskode.</summary>
    DexcomAccountNotFound,

    /// <summary>Dexcom har låst kontoen efter for mange forkerte login-forsøg.</summary>
    DexcomAccountLocked,

    /// <summary>Dexcom-kontoen er allerede medlem af en familie.</summary>
    DexcomAccountAlreadyMember
}
