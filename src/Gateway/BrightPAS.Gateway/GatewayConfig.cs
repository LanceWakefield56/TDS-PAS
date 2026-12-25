using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace BrightPAS.Gateway;

/// <summary>
/// The gateway's settings, written by BrightPAS Setup when it imports the gateway package (gateway.json, readable by the gateway's app
/// pool only). No secrets are stored here: the client certificate's private key stays in the Windows certificate store.
/// </summary>
/// <summary>A standby main server for the gateway (0.90).</summary>
public sealed record GatewayServer(Uri Address, string? Sha256 = null);

/// <summary>Input to Forwarder.Handler.</summary>
public sealed record GatewayConfig
{
    /// <summary>Every server the gateway may forward to, main first, each with the certificate thumbprint it must show.</summary>
    public IReadOnlyList<(Uri Address, string Sha256)> Servers() =>
        [(MainServer, MainServerSha256), .. StandbyServers.Select(s => (s.Address, string.IsNullOrEmpty(s.Sha256) ? MainServerSha256 : s.Sha256))];

    /// <summary>The main server's gateway port, e.g. https://10.20.0.5:8443/.</summary>
    public required Uri MainServer { get; init; }
    /// <summary>SHA-256 thumbprint of the main server's gateway-link certificate (pinned: no other certificate is accepted).</summary>
    public required string MainServerSha256 { get; init; }
    /// <summary>
    /// 0.90: standby main servers (other web servers of a farm, or the disaster-recovery server), tried in order when the main server cannot
    /// be reached. Each has the gateway-link certificate installed; Sha256 empty = the same certificate as the main server.
    /// </summary>
    public IReadOnlyList<GatewayServer> StandbyServers { get; init; } = [];
    /// <summary>Windows thumbprint (SHA-1, as the certificate store shows it) of the gateway's client certificate in LocalMachine\My.</summary>
    public required string ClientCertificateThumbprint { get; init; }
    /// <summary>Addresses allowed to hand over the patient's address in CF-Connecting-IP (cloudflared runs on this server).</summary>
    public IReadOnlyList<string> TrustedLocalProxies { get; init; } = ["127.0.0.1", "::1"];
    /// <summary>Largest request accepted (the patient portal takes 10 MB documents).</summary>
    public int MaxRequestMb { get; init; } = 12;
    /// <summary>Requests a minute from one patient address before "try again later" (the main server has its own, stricter limits).</summary>
    public int RequestsPerMinute { get; init; } = 300;
    public int TimeoutSeconds { get; init; } = 60;
    public string LogFolder { get; init; } = @"C:\ProgramData\BrightPAS\Gateway\Logs";
    public int KeepLogDays { get; init; } = 30;

    public static GatewayConfig Load(string path)
    {
        if (!File.Exists(path)) throw new InvalidOperationException($"Gateway settings not found at {path}. Run BrightPAS Setup → Patient gateway server on this server.");
        var c = JsonSerializer.Deserialize<GatewayConfig>(File.ReadAllText(path), JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException($"{path} is empty.");
        var errors = c.Validate();
        return errors.Count == 0 ? c : throw new InvalidOperationException($"{path}: {string.Join(" ", errors)}");
    }

    public IReadOnlyList<string> Validate()
    {
        var e = new List<string>();
        if (MainServer.Scheme != Uri.UriSchemeHttps) e.Add("MainServer must be an https:// address.");
        if (MainServerSha256.Length != 64 || !MainServerSha256.All(char.IsAsciiHexDigit)) e.Add("MainServerSha256 must be a 64-character SHA-256 thumbprint.");
        if (ClientCertificateThumbprint.Length != 40 || !ClientCertificateThumbprint.All(char.IsAsciiHexDigit)) e.Add("ClientCertificateThumbprint must be a 40-character certificate thumbprint.");
        if (StandbyServers.Count > 5) e.Add("At most 5 StandbyServers.");
        foreach (var sb in StandbyServers)
        {
            if (sb.Address is null || sb.Address.Scheme != Uri.UriSchemeHttps) e.Add("Each standby server must be an https:// address.");
            if (!string.IsNullOrEmpty(sb.Sha256) && (sb.Sha256.Length != 64 || !sb.Sha256.All(char.IsAsciiHexDigit))) e.Add("A standby server's Sha256 must be a 64-character SHA-256 thumbprint.");
        }
        if (TrustedLocalProxies.Any(p => !IPAddress.TryParse(p, out _))) e.Add("TrustedLocalProxies must be IP addresses.");
        if (MaxRequestMb is < 1 or > 50) e.Add("MaxRequestMb must be 1–50.");
        if (RequestsPerMinute is < 10 or > 10000) e.Add("RequestsPerMinute must be 10–10000.");
        if (TimeoutSeconds is < 5 or > 300) e.Add("TimeoutSeconds must be 5–300.");
        return e;
    }

    /// <summary>The client certificate from LocalMachine\My (with its private key).</summary>
    public X509Certificate2 FindClientCertificate()
    {
        using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, ClientCertificateThumbprint, validOnly: false);
        var cert = found.Count > 0 ? found[0] : null;
        if (cert is null || !cert.HasPrivateKey)
            throw new InvalidOperationException($"The gateway client certificate {ClientCertificateThumbprint} (with its private key) is not in the computer's certificate store. Import the gateway package again with Setup.");
        return cert;
    }

    public static string Sha256(X509Certificate2 cert) => Convert.ToHexString(cert.GetCertHash(HashAlgorithmName.SHA256));
}
