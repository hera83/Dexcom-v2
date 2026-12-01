namespace api.Infrastructure.Security.Interfaces;

/// <summary>
/// Krypterer værdier, der skal gemmes og kunne læses igen, fx et Dexcom-login. Nøglen står i Family:EncryptionKey.
/// </summary>
public interface ISecretProtector
{
    /// <summary>Krypterer teksten. Giver en ny værdi hver gang, også for samme tekst.</summary>
    string Protect(string plaintext);

    /// <summary>
    /// Dekrypterer en værdi fra Protect. false, hvis værdien er ugyldig eller er krypteret med en anden nøgle
    /// (fx fordi Family:EncryptionKey er skiftet).
    /// </summary>
    bool TryUnprotect(string protectedValue, out string plaintext);
}
