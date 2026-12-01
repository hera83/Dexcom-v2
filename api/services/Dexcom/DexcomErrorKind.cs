namespace api.Services.Dexcom;

/// <summary>Hvad der gik galt i et kald til Dexcom, så en kalder kan reagere (fx logge ind igen ved SessionExpired).</summary>
public enum DexcomErrorKind
{
    /// <summary>Et argument er ugyldigt. Tjekket før kaldet, eller afvist af Dexcom.</summary>
    InvalidArgument,

    /// <summary>Forkert brugernavn, e-mail, telefonnummer, konto-id eller adgangskode. Prøv ikke igen med samme login.</summary>
    InvalidCredentials,

    /// <summary>Dexcom har låst kontoen efter for mange forkerte login-forsøg (ca. 10-15 minutter).</summary>
    AccountLocked,

    /// <summary>Sessionen er udløbet eller ukendt. Log ind igen.</summary>
    SessionExpired,

    /// <summary>Kontoen har allerede en kontakt med det navn. Vælg et andet navn, eller brug den eksisterende kontakt.</summary>
    ContactNameAlreadyExists,

    /// <summary>Kontakten er slettet hos Dexcom.</summary>
    ContactNotFound,

    /// <summary>Dexcom kunne ikke nås, svarede ikke i tide eller begrænser antallet af kald.</summary>
    Unavailable,

    /// <summary>Dexcoms svar kunne ikke læses (fx HTML eller et ændret format).</summary>
    InvalidResponse,

    /// <summary>Dexcom:BaseUrl eller Dexcom:ApplicationId mangler eller er ugyldig. Dexcom er ikke kaldt.</summary>
    Configuration,

    /// <summary>En fejl, servicen ikke kender.</summary>
    Unknown
}
