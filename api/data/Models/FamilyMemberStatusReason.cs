namespace api.Data.Models;

/// <summary>Hvorfor et medlem er passivt. Gemmes som tekst.</summary>
public enum FamilyMemberStatusReason
{
    /// <summary>Dexcom afviste brugernavn eller adgangskode, fx fordi adgangskoden er skiftet.</summary>
    InvalidCredentials,

    /// <summary>Dexcom har låst kontoen efter for mange forkerte login-forsøg.</summary>
    AccountLocked,

    /// <summary>Det gemte login kan ikke dekrypteres, fx fordi Family:EncryptionKey er skiftet.</summary>
    CredentialsUnreadable
}
