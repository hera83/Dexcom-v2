using System.Security.Cryptography;
using System.Text;
using api.Infrastructure.Security.Interfaces;

namespace api.Infrastructure.Security;

// AES-GCM med en 256-bit nøgle fra Family:EncryptionKey (base64). Hver værdi får sin egen tilfældige nonce, og
// tagget afslører, hvis værdien er ændret eller krypteret med en anden nøgle. Formatet er "v1:" + base64(nonce | tag | data),
// så formatet kan skiftes senere uden at gætte på, hvordan en gammel værdi er krypteret.
public class SecretProtector(IConfiguration configuration) : ISecretProtector
{
    public const string KeySetting = "Family:EncryptionKey";

    private const string Prefix = "v1:";
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public string Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var key = GetKey();
        var data = Encoding.UTF8.GetBytes(plaintext);
        var buffer = new byte[NonceSize + TagSize + data.Length];
        var nonce = buffer.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, data, buffer.AsSpan(NonceSize + TagSize), buffer.AsSpan(NonceSize, TagSize));
        return Prefix + Convert.ToBase64String(buffer);
    }

    public bool TryUnprotect(string protectedValue, out string plaintext)
    {
        plaintext = string.Empty;
        if (string.IsNullOrEmpty(protectedValue) || !protectedValue.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        // En manglende eller ugyldig nøgle er en konfigurationsfejl og ikke en ugyldig værdi, så den kastes.
        var key = GetKey();

        byte[] buffer;
        try
        {
            buffer = Convert.FromBase64String(protectedValue[Prefix.Length..]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (buffer.Length < NonceSize + TagSize)
        {
            return false;
        }

        var data = new byte[buffer.Length - NonceSize - TagSize];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(buffer.AsSpan(0, NonceSize), buffer.AsSpan(NonceSize + TagSize), buffer.AsSpan(NonceSize, TagSize), data);
        }
        catch (CryptographicException)
        {
            // Forkert nøgle eller ændret værdi.
            return false;
        }

        plaintext = Encoding.UTF8.GetString(data);
        return true;
    }

    // Læses ved hvert kald, så en ny nøgle i konfigurationen bruges uden genstart. Beskeden nævner kun nøglens navn.
    private byte[] GetKey()
    {
        var value = configuration[KeySetting];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{KeySetting} er ikke sat. Den skal være {KeySize} tilfældige bytes i base64.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(value.Trim());
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{KeySetting} er ikke gyldig base64. Den skal være {KeySize} tilfældige bytes i base64.");
        }

        return key.Length == KeySize
            ? key
            : throw new InvalidOperationException($"{KeySetting} skal være {KeySize} bytes i base64 (var {key.Length} bytes).");
    }
}
