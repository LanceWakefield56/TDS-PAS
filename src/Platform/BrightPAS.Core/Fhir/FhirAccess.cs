using System.Security.Cryptography;
using System.Text;

namespace BrightPAS.Core.Fhir;

/// <summary>
/// A system allowed to read BrightPAS through the FHIR R4 API (0.47.0, ADR 0064) using SMART Backend Services: it asks
/// /fhir/r4/auth/token for a one-hour access token, proving itself with a signed JWT (private_key_jwt, preferred) or a client secret.
/// </summary>
public sealed class FhirClient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>The client_id the system sends (random, shown to the administrator).</summary>
    public string ClientId { get; set; } = "";
    /// <summary>SHA-256 of the client secret (client_secret_basic/post); null when the client signs with a key.</summary>
    public string? SecretHash { get; set; }
    /// <summary>PEM public key (RSA or EC P-384/P-256) for private_key_jwt.</summary>
    public string? PublicKeyPem { get; set; }
    /// <summary>Space-separated scopes it may be given, e.g. "system/Patient.read system/Appointment.read".</summary>
    public string Scopes { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? LastUsedAt { get; set; }
}

/// <summary>An issued access token (hash only) – valid for one hour.</summary>
public sealed class FhirToken
{
    public string TokenHash { get; set; } = "";
    /// <summary>The connected system.</summary>
    public Guid ClientId { get; set; }
    /// <summary>What it may read or write.</summary>
    public string Scopes { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>A JWT assertion id already used (stops replay of a client's signed assertion).</summary>
public sealed class FhirJti
{
    public string Id { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>Makes and checks the secrets and tokens of connected FHIR systems. Only hashes are stored.</summary>
public static class FhirSecrets
{
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string NewToken(string prefix) => prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static bool SameHash(string a, string b) => CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));
}
