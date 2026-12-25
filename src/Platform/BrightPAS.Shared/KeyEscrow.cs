using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BrightPAS.Shared;

/// <summary>
/// 0.41.0 (ADR 0058): sealed copy of BrightPAS's encryption keys (the ASP.NET Data Protection key ring that protects patient documents,
/// stored passwords and sign-in cookies). On Windows those keys are locked to the server (DPAPI), so a database backup alone cannot open
/// documents on a replacement server. The web application seals the key ring with the organisation's recovery PUBLIC key and keeps the
/// sealed copy in the database (so every database backup carries it). Only the recovery PRIVATE key – a file the administrator downloaded
/// once, encrypted with their passphrase, kept offline – can open it. BrightPAS never stores the private key or the passphrase.
/// <para>Format: AES-256-GCM over the key ring XML; the AES key wrapped with RSA-OAEP-SHA256 (3072-bit). JSON envelope, version 1.</para>
/// </summary>
public static class KeyEscrow
{
    /// <summary>Returned by KeyEscrow.Read and KeyEscrow.InvalidDataException.</summary>
    public sealed record Envelope(int Version, string Fingerprint, DateTimeOffset SealedAt, int KeyCount, string WrappedKey, string Nonce, string Tag, string Cipher);

    /// <summary>A new recovery key pair: the public key (PEM) to keep in BrightPAS, the private key (encrypted PEM) to download once.</summary>
    public static (string PublicPem, string EncryptedPrivatePem, string Fingerprint) NewRecoveryKey(string passphrase)
    {
        ValidatePassphrase(passphrase);
        using var rsa = RSA.Create(3072);
        var pub = rsa.ExportSubjectPublicKeyInfoPem();
        var priv = rsa.ExportEncryptedPkcs8PrivateKeyPem(passphrase, new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000));
        return (pub, priv, Fingerprint(pub));
    }

    public static void ValidatePassphrase(string passphrase)
    {
        if (string.IsNullOrEmpty(passphrase) || passphrase.Length < 16)
            throw new ArgumentException("Use a recovery passphrase of at least 16 characters (a few words is fine) and keep it in the safe.", nameof(passphrase));
    }

    /// <summary>Short, readable fingerprint of a public key (first 16 hex characters of its SHA-256), to match a recovery file to its key.</summary>
    public static string Fingerprint(string publicPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(publicPem);
        return Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()))[..16];
    }

    public static string Seal(string publicPem, string keyRingXml, int keyCount, DateTimeOffset now)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(publicPem);
        var aes = RandomNumberGenerator.GetBytes(32);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plain = Encoding.UTF8.GetBytes(keyRingXml);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using (var gcm = new AesGcm(aes, 16)) gcm.Encrypt(nonce, plain, cipher, tag);
        CryptographicOperations.ZeroMemory(plain);
        var env = new Envelope(1, Fingerprint(publicPem), now, keyCount, Convert.ToBase64String(rsa.Encrypt(aes, RSAEncryptionPadding.OaepSHA256)),
            Convert.ToBase64String(nonce), Convert.ToBase64String(tag), Convert.ToBase64String(cipher));
        CryptographicOperations.ZeroMemory(aes);
        return JsonSerializer.Serialize(env, JsonSerializerOptions.Web);
    }

    public static Envelope Read(string sealedJson) =>
        JsonSerializer.Deserialize<Envelope>(sealedJson, JsonSerializerOptions.Web) ?? throw new InvalidDataException("The sealed key copy could not be read.");

    /// <summary>Opens a sealed copy with the recovery private key file and its passphrase. Throws on a wrong key, passphrase or damaged copy.</summary>
    public static string Open(string sealedJson, string encryptedPrivatePem, string passphrase)
    {
        var env = Read(sealedJson);
        if (env.Version != 1) throw new InvalidDataException($"Unknown sealed key copy version {env.Version}.");
        using var rsa = RSA.Create();
        try { rsa.ImportFromEncryptedPem(encryptedPrivatePem, passphrase); }
        catch (CryptographicException) { throw new CryptographicException("The recovery passphrase is wrong, or this is not a BrightPAS recovery key file."); }
        var fp = Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()))[..16];
        if (fp != env.Fingerprint) throw new CryptographicException($"This recovery key ({fp}) is not the one the keys were sealed with ({env.Fingerprint}).");
        var aes = rsa.Decrypt(Convert.FromBase64String(env.WrappedKey), RSAEncryptionPadding.OaepSHA256);
        var cipher = Convert.FromBase64String(env.Cipher);
        var plain = new byte[cipher.Length];
        using (var gcm = new AesGcm(aes, 16)) gcm.Decrypt(Convert.FromBase64String(env.Nonce), cipher, Convert.FromBase64String(env.Tag), plain);
        CryptographicOperations.ZeroMemory(aes);
        return Encoding.UTF8.GetString(plain);
    }
}
