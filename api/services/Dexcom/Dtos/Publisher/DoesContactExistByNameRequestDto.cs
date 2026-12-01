namespace api.Services.Dexcom.Dtos.Publisher;

public sealed class DoesContactExistByNameRequestDto
{
    /// <summary>
    /// Kontaktens navn, som det står i Dexcoms følgerliste (ContactName). Dexcom skelner ikke mellem store og små
    /// bogstaver, men mellemrum før og efter tæller med, så navnet sendes præcis som givet.
    /// </summary>
    public string ContactName { get; set; } = string.Empty;
}
