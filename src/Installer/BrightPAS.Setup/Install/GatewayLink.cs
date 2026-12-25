using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using BrightPAS.Setup.Checks;
using BrightPAS.Shared;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Install;

/// <summary>JSON settings shared by the gateway link files.</summary>
internal static class GatewayJsonOptions
{
    public static readonly JsonSerializerOptions Indented = new(JsonSerializerOptions.Web) { WriteIndented = true };
}

/// <summary>Options for the patient gateway (0.42, ADR 0059).</summary>
public sealed record GatewayOptions
{
    /// <summary>The gateway server's address as the main server sees it (the only address allowed on port 8443).</summary>
    public string? GatewayAddress { get; init; }
    /// <summary>The main server's address as the gateway reaches it (IP address or DNS name inside the hospital network).</summary>
    public string? MainAddress { get; init; }
    public int Port { get; init; } = PatientGateway.DefaultPort;
    public string? PackageFile { get; init; }
    /// <summary>The public patients address (e.g. https://patients.example.co.nz) – patients' links start with it.</summary>
    public string? PatientsUrl { get; init; }
    /// <summary>0.90: standby main servers (farm nodes or the disaster-recovery server) the gateway switches to when this one can't be reached; each needs the same gateway-link certificate.</summary>
    public IReadOnlyList<string> StandbyAddresses { get; init; } = [];
    /// <summary>Cloudflare Origin CA certificate and key (PEM files from the Cloudflare dashboard) for the gateway's local HTTPS.</summary>
    public string? OriginCertificate { get; init; }
    public string? OriginKey { get; init; }
    public string? GatewayZip { get; init; }
    public string InstallDir { get; init; } = @"C:\Program Files\BrightPAS\Gateway";
    public string DataDir { get; init; } = @"C:\ProgramData\BrightPAS\Gateway";
    public string SiteName { get; init; } = "BrightPAS Gateway";
    public string AppPoolName { get; init; } = "BrightPAS Gateway";
    public int CertificateYears { get; init; } = 2;
}

/// <summary>0.90: the gateway-link certificate (PFX protected by the package password) for standby main servers.</summary>
public sealed record StandbyFile
{
    public int Format { get; init; } = 1;
    public required string ServerPfx { get; init; }
    public required string GatewayAddress { get; init; }
    public int Port { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    public static void Write(string path, StandbyFile f) => File.WriteAllText(path, JsonSerializer.Serialize(f, GatewayJsonOptions.Indented));

    public static StandbyFile Read(string path) =>
        JsonSerializer.Deserialize<StandbyFile>(File.ReadAllText(path), JsonSerializerOptions.Web) is { Format: 1 } f
            ? f : throw new InvalidDataException($"{path} is not a BrightPAS standby file.");
}

/// <summary>The password-protected file Setup makes on the main server and imports on the gateway server.</summary>
public sealed record GatewayPackage
{
    public int Format { get; init; } = 1;
    public required string MainServer { get; init; }
    public required string MainServerSha256 { get; init; }
    public required DateTimeOffset MainServerCertExpires { get; init; }
    /// <summary>The gateway's client certificate and private key as a PFX protected by the package password.</summary>
    public required string ClientPfx { get; init; }
    public required string ClientThumbprint { get; init; }
    public required string ClientSha256 { get; init; }
    public required DateTimeOffset ClientCertExpires { get; init; }
    public required string GatewayAddress { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string? CreatedOn { get; init; }
    public string? Version { get; init; }
    /// <summary>0.90: https addresses of standby main servers (same link certificate).</summary>
    public IReadOnlyList<string> StandbyServers { get; init; } = [];

    public static void Write(string path, GatewayPackage p) => File.WriteAllText(path, JsonSerializer.Serialize(p, GatewayJsonOptions.Indented));

    public static GatewayPackage Read(string path) =>
        JsonSerializer.Deserialize<GatewayPackage>(File.ReadAllText(path), JsonSerializerOptions.Web) is { Format: 1 } p
            ? p : throw new InvalidDataException($"{path} is not a BrightPAS gateway package (or was made by a newer Setup).");

    /// <summary>Opens the client certificate with the package password; a wrong password throws.</summary>
    public X509Certificate2 OpenClient(string password, X509KeyStorageFlags flags = X509KeyStorageFlags.EphemeralKeySet) =>
        X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(ClientPfx), password, flags);
}

/// <summary>Certificates for the gateway link. Both sides pin each other's exact certificate, so no certificate authority is involved.</summary>
public static class GatewayCertificates
{
    public static string Sha256(X509Certificate2 c) => Convert.ToHexString(c.GetCertHash(HashAlgorithmName.SHA256));

    /// <summary>The main server's certificate for port 8443 (server authentication), naming the address the gateway uses.</summary>
    public static X509Certificate2 CreateServer(string mainAddress, DateTimeOffset now, int years, IReadOnlyList<string>? standby = null)
    {
        using var key = RSA.Create(3072);
        var req = new CertificateRequest($"CN=BrightPAS gateway link ({Clean(mainAddress)})", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        if (IPAddress.TryParse(mainAddress, out var ip)) san.AddIpAddress(ip); else san.AddDnsName(mainAddress);
        san.AddDnsName(Environment.MachineName);
        foreach (var sb in standby ?? []) if (IPAddress.TryParse(sb.Trim(), out var sip)) san.AddIpAddress(sip); else san.AddDnsName(sb.Trim());
        req.CertificateExtensions.Add(san.Build());
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        return req.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(years));
    }

    /// <summary>The gateway's client certificate (client authentication only).</summary>
    public static X509Certificate2 CreateClient(string gatewayAddress, DateTimeOffset now, int years)
    {
        using var key = RSA.Create(3072);
        var req = new CertificateRequest($"CN=BrightPAS patient gateway ({Clean(gatewayAddress)})", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.2")], false));
        return req.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(years));
    }

    private static string Clean(string s) => new([.. s.Where(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '-' or ':')]);

    /// <summary>Makes both certificates and the package. The server certificate (with key) stays on the main server.</summary>
    public static (X509Certificate2 Server, GatewayPackage Package) MakePackage(GatewayOptions o, string password, DateTimeOffset now, string version)
    {
        if (string.IsNullOrWhiteSpace(o.GatewayAddress) || !IPAddress.TryParse(o.GatewayAddress, out _)) throw new ArgumentException("Give the gateway server's IP address (--gateway-address), e.g. 10.20.30.40.");
        if (string.IsNullOrWhiteSpace(o.MainAddress)) throw new ArgumentException("Give this server's address as the gateway reaches it (--main-address).");
        if (password.Length < 16) throw new ArgumentException("The package password must be at least 16 characters.");
        if (!string.IsNullOrWhiteSpace(o.PatientsUrl) && !(Uri.TryCreate(o.PatientsUrl, UriKind.Absolute, out var pu) && pu.Scheme == Uri.UriSchemeHttps && pu.AbsolutePath == "/"))
            throw new ArgumentException("The patients address must look like https://patients.your-domain.co.nz (--patients-url).");
        if (o.StandbyAddresses.Count > 5 || o.StandbyAddresses.Any(a => string.IsNullOrWhiteSpace(a) || Clean(a) != a.Trim()))
            throw new ArgumentException("Give up to 5 standby server addresses (--standby-address), each an IP address or DNS name.");
        var server = CreateServer(o.MainAddress, now, o.CertificateYears, o.StandbyAddresses);
        using var client = CreateClient(o.GatewayAddress, now, o.CertificateYears);
        var host = IPAddress.TryParse(o.MainAddress, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? $"[{o.MainAddress}]" : o.MainAddress;
        var package = new GatewayPackage
        {
            MainServer = $"https://{host}:{o.Port}/",
            MainServerSha256 = Sha256(server),
            MainServerCertExpires = server.NotAfter.ToUniversalTime(),
            ClientPfx = Convert.ToBase64String(client.ExportPkcs12(new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 200_000), password)),
            ClientThumbprint = client.Thumbprint,
            ClientSha256 = Sha256(client),
            ClientCertExpires = client.NotAfter.ToUniversalTime(),
            GatewayAddress = o.GatewayAddress,
            CreatedAt = now,
            CreatedOn = Environment.MachineName,
            Version = version,
            StandbyServers = [.. o.StandbyAddresses.Select(a => $"https://{(IPAddress.TryParse(a.Trim(), out var sip) && sip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? $"[{a.Trim()}]" : a.Trim())}:{o.Port}/")],
        };
        return (server, package);
    }

    /// <summary>The gateway's settings file (no secrets: the private key stays in the certificate store).</summary>
    public static string GatewayJson(GatewayPackage p, GatewayOptions o) => JsonSerializer.Serialize(new
    {
        mainServer = p.MainServer,
        mainServerSha256 = p.MainServerSha256,
        standbyServers = p.StandbyServers.Select(a => new { address = a }).ToArray(),
        clientCertificateThumbprint = p.ClientThumbprint,
        trustedLocalProxies = new[] { "127.0.0.1", "::1" },
        maxRequestMb = 12,
        requestsPerMinute = 300,
        timeoutSeconds = 60,
        logFolder = Path.Combine(o.DataDir, "Logs"),
        keepLogDays = 30,
    }, GatewayJsonOptions.Indented);

    /// <summary>The gateway.* rows in core.Settings that switch the main server's gateway port on.</summary>
    public static IReadOnlyList<(string Key, string Value)> MainSettings(GatewayPackage p, int port, string? patientsUrl = null) =>
    [
        .. (string.IsNullOrWhiteSpace(patientsUrl) ? Array.Empty<(string, string)>() : [("patients.publicUrl", patientsUrl.Trim().TrimEnd('/'))]),
        ("gateway.mode", "gateway"),
        ("gateway.port", port.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        ("gateway.address", p.GatewayAddress),
        ("gateway.clientThumbprint", p.ClientSha256),
        ("gateway.clientCertExpires", p.ClientCertExpires.ToString("O", System.Globalization.CultureInfo.InvariantCulture)),
        ("gateway.serverCertExpires", p.MainServerCertExpires.ToString("O", System.Globalization.CultureInfo.InvariantCulture)),
    ];

    public static async Task SaveSettingsAsync(string connectionString, IEnumerable<(string Key, string Value)> rows, DateTimeOffset now, CancellationToken ct)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync(ct);
        foreach (var (k, v) in rows)
        {
            await using var cmd = new SqlCommand("""
                MERGE [core].[Settings] AS t USING (SELECT @k AS [Key]) AS s ON t.[Key] = s.[Key]
                WHEN MATCHED THEN UPDATE SET [Value] = @v, [UpdatedAt] = @now, [UpdatedBy] = N'BrightPAS Setup'
                WHEN NOT MATCHED THEN INSERT ([Key], [Value], [UpdatedAt], [UpdatedBy]) VALUES (@k, @v, @now, N'BrightPAS Setup');
                """, conn);
            cmd.Parameters.AddWithValue("@k", k);
            cmd.Parameters.AddWithValue("@v", v);
            cmd.Parameters.AddWithValue("@now", now);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}

/// <summary>PowerShell for both servers. Values are quoted with Q (single quotes doubled), never pasted raw.</summary>
public static class GatewayScripts
{
    private static string Q(string v) => "'" + v.Replace("'", "''") + "'";
    private static string N(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Main server: the gateway port on the BrightPAS site with client certificates negotiated, and a firewall rule for the gateway only.</summary>
    public static string OpenMainPort(string site, int port, string serverThumbprint, string gatewayAddress) => """
        $ErrorActionPreference = 'Stop'
        Import-Module WebAdministration
        $site = __SITE__; $port = __PORT__; $thumb = __THUMB__; $gw = __GW__
        if (-not (Get-Website -Name $site -ErrorAction SilentlyContinue)) { throw "The BrightPAS website '$site' is not installed on this server. Install BrightPAS first." }
        if (-not (Get-WebBinding -Name $site -Protocol https -Port $port)) { New-WebBinding -Name $site -Protocol https -Port $port -IPAddress '*' | Out-Null; "Added https binding on port $port." }
        # HTTP.sys certificate for the port, asking for the client certificate during the TLS handshake (mutual TLS).
        & netsh.exe http delete sslcert ipport=0.0.0.0:$port 2>&1 | Out-Null
        $appId = '{4dc3e181-e14b-4a21-b022-59fc669b0914}'
        $out = & netsh.exe http add sslcert ipport=0.0.0.0:$port certhash=$thumb appid=$appId certstorename=MY clientcertnegotiation=enable verifyclientcertrevocation=disable 2>&1
        if ($LASTEXITCODE -ne 0) { throw "netsh could not bind the certificate to port ${port}: $out" }
        "Certificate bound to port $port with client certificates required (mutual TLS)."
        $name = "BrightPAS patient gateway ($port)"
        Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
        New-NetFirewallRule -DisplayName $name -Direction Inbound -Protocol TCP -LocalPort $port -RemoteAddress $gw -Action Allow -Profile Any | Out-Null
        "Firewall: port $port open to $gw only."
        $others = Get-NetFirewallRule -Direction Inbound -Enabled True -Action Allow -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -ne $name } |
            Get-NetFirewallPortFilter | Where-Object { $_.LocalPort -eq "$port" -or $_.LocalPort -eq 'Any' -and $_.Protocol -eq 'TCP' }
        if ($others) { "WARNING: other firewall rules also allow port ${port} – check Windows Defender Firewall and remove them." }
        """.Replace("__SITE__", Q(site)).Replace("__PORT__", N(port)).Replace("__THUMB__", Q(serverThumbprint)).Replace("__GW__", Q(gatewayAddress));

    /// <summary>Main server: back to a single server (gateway port, certificate binding and firewall rule removed).</summary>
    public static string CloseMainPort(string site, int port) => """
        $ErrorActionPreference = 'Continue'
        Import-Module WebAdministration
        $site = __SITE__; $port = __PORT__
        Get-WebBinding -Name $site -Protocol https -Port $port | Remove-WebBinding
        & netsh.exe http delete sslcert ipport=0.0.0.0:$port 2>&1 | Out-Null
        Get-NetFirewallRule -DisplayName "BrightPAS patient gateway ($port)" -ErrorAction SilentlyContinue | Remove-NetFirewallRule
        Get-ChildItem Cert:\LocalMachine\My | Where-Object { $_.FriendlyName -eq 'BrightPAS gateway link' } | Remove-Item
        "Gateway port $port closed."
        """.Replace("__SITE__", Q(site)).Replace("__PORT__", N(port));

    /// <summary>Gateway server: app pool and site on 127.0.0.1:443 only, private key and folder rights for the pool, event log source.</summary>
    public static string ConfigureGatewaySite(GatewayOptions o, string originThumbprint, string clientThumbprint) => """
        $ErrorActionPreference = 'Stop'
        Import-Module WebAdministration
        $pool = __POOL__; $site = __SITE__; $path = __PATH__; $data = __DATA__; $origin = __ORIGIN__; $client = __CLIENT__
        if (-not (Test-Path "IIS:\AppPools\$pool")) { New-WebAppPool -Name $pool | Out-Null }
        Set-ItemProperty "IIS:\AppPools\$pool" -Name managedRuntimeVersion -Value ''
        Set-ItemProperty "IIS:\AppPools\$pool" -Name startMode -Value 'AlwaysRunning'
        Set-ItemProperty "IIS:\AppPools\$pool" -Name processModel.idleTimeout -Value ([TimeSpan]::Zero)
        Set-ItemProperty "IIS:\AppPools\$pool" -Name processModel.identityType -Value 'ApplicationPoolIdentity'
        # Nothing else on this server answers web requests.
        if (Get-Website -Name 'Default Web Site' -ErrorAction SilentlyContinue) { Stop-Website -Name 'Default Web Site'; Set-ItemProperty 'IIS:\Sites\Default Web Site' -Name serverAutoStart -Value $false; 'Default Web Site stopped.' }
        if (-not (Get-Website -Name $site -ErrorAction SilentlyContinue)) {
            New-Website -Name $site -PhysicalPath $path -ApplicationPool $pool -Port 443 -IPAddress '127.0.0.1' -Ssl | Out-Null
        } else {
            Set-ItemProperty "IIS:\Sites\$site" -Name physicalPath -Value $path
            Set-ItemProperty "IIS:\Sites\$site" -Name applicationPool -Value $pool
        }
        Get-WebBinding -Name $site | Where-Object { $_.bindingInformation -ne '127.0.0.1:443:' } | Remove-WebBinding
        if (-not (Get-WebBinding -Name $site -Protocol https -IPAddress '127.0.0.1' -Port 443)) { New-WebBinding -Name $site -Protocol https -Port 443 -IPAddress '127.0.0.1' | Out-Null }
        Remove-Item 'IIS:\SslBindings\127.0.0.1!443' -ErrorAction SilentlyContinue
        (Get-WebBinding -Name $site -Protocol https -IPAddress '127.0.0.1' -Port 443).AddSslCertificate($origin, 'my')
        'Site bound to 127.0.0.1:443 only (reachable from this server only – Cloudflare Tunnel connects locally).'
        $account = "IIS AppPool\$pool"
        $cert = Get-Item "Cert:\LocalMachine\My\$client"
        $rsa = [System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
        $keyFile = Join-Path "$env:ProgramData\Microsoft\Crypto\Keys" $rsa.Key.UniqueName
        if (-not (Test-Path $keyFile)) { $keyFile = Join-Path "$env:ProgramData\Microsoft\Crypto\RSA\MachineKeys" $rsa.Key.UniqueName }
        & icacls.exe $keyFile /grant "${account}:R" | Out-Null
        'Gateway app pool may read the client certificate key (nothing else).'
        New-Item -ItemType Directory -Force -Path (Join-Path $data 'Logs') | Out-Null
        & icacls.exe $data /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' "${account}:(OI)(CI)R" | Out-Null
        & icacls.exe (Join-Path $data 'Logs') /grant:r "${account}:(OI)(CI)M" | Out-Null
        & icacls.exe $path /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' "${account}:(OI)(CI)RX" | Out-Null
        if (-not [System.Diagnostics.EventLog]::SourceExists('BrightPAS Gateway')) { New-EventLog -LogName Application -Source 'BrightPAS Gateway' }
        Start-WebAppPool -Name $pool -ErrorAction SilentlyContinue
        Restart-WebAppPool -Name $pool -ErrorAction SilentlyContinue
        Start-Website -Name $site
        "Gateway site ready: $site"
        """.Replace("__POOL__", Q(o.AppPoolName)).Replace("__SITE__", Q(o.SiteName)).Replace("__PATH__", Q(o.InstallDir)).Replace("__DATA__", Q(o.DataDir))
           .Replace("__ORIGIN__", Q(originThumbprint)).Replace("__CLIENT__", Q(clientThumbprint));

    /// <summary>Gateway server: no inbound firewall openings are needed at all (Cloudflare Tunnel dials out). Reports any that exist for web ports.</summary>
    public const string CheckNoInboundWeb = """
        $ErrorActionPreference = 'Continue'
        $open = Get-NetFirewallRule -Direction Inbound -Enabled True -Action Allow -ErrorAction SilentlyContinue | Get-NetFirewallPortFilter |
            Where-Object { $_.Protocol -eq 'TCP' -and ($_.LocalPort -contains '443' -or $_.LocalPort -contains '80') }
        if ($open) { 'WARNING: inbound firewall rules allow web ports 80/443 on this gateway server. With Cloudflare Tunnel none are needed – remove them.' }
        else { 'Firewall: no inbound web ports are open (correct for Cloudflare Tunnel).' }
        $joined = (Get-CimInstance Win32_ComputerSystem).PartOfDomain
        if ($joined) { 'WARNING: this gateway server is joined to a domain. The design keeps it in a workgroup so a break-in here cannot reach the domain.' }
        else { 'Workgroup server (not domain-joined) – as designed.' }
        """;
}

/// <summary>The main server's side: make the package and open the gateway port, or go back to a single server.</summary>
public static class GatewayMainServer
{
    /// <summary>Prepares the main server for a patient gateway: makes both certificates, opens the port to the gateway only, saves the settings and writes the package file for the gateway server.</summary>
    public static async Task<StepResult> MakePackageAsync(InstallOptions db, WebDeployOptions web, GatewayOptions g, string password, IInstallLog log, IProcessRunner ps, ISystemProbe probe, TimeProvider clock, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        X509Certificate2 server;
        GatewayPackage package;
        try { (server, package) = GatewayCertificates.MakePackage(g, password, now, db.Version); }
        catch (ArgumentException ex) { return StepResult.Fail(ex.Message); }
        using (server)
        {
            log.Detail($"Gateway link certificate for this server: {server.Subject}, valid to {server.NotAfter:yyyy-MM-dd}, SHA-256 {GatewayCertificates.Sha256(server)}.");
            log.Detail($"Gateway client certificate: {package.ClientThumbprint}, valid to {package.ClientCertExpires:yyyy-MM-dd}.");
            if (db.WhatIf) return StepResult.Planned($"Would open port {g.Port} for {g.GatewayAddress} only and write the gateway package.");
            if (probe.IsWindows && OperatingSystem.IsWindows())
            {
                var thumb = ImportServer(server);
                var script = GatewayScripts.OpenMainPort(web.SiteName, g.Port, thumb, g.GatewayAddress!);
                log.Block("PowerShell (gateway port)", script);
                var r = await ps.RunPowerShellAsync(script, ct);
                log.Block("PowerShell output", r.Output);
                if (r.ExitCode != 0) return StepResult.Fail("Could not open the gateway port. The exact error is shown above and in the log file.");
                foreach (var l in r.Output.Split('\n').Where(l => l.TrimStart().StartsWith("WARNING", StringComparison.Ordinal))) log.Warn(l.Trim());
            }
            else log.Warn("Not Windows: the IIS binding, certificate and firewall rule were not changed.");
        }
        try { await GatewayCertificates.SaveSettingsAsync(db.ConnectionString(), GatewayCertificates.MainSettings(package, g.Port, g.PatientsUrl), now, ct); }
        catch (SqlException ex) { return StepResult.Fail($"Could not save the gateway settings in the database: {SqlHelp.For(ex)}"); }
        var file = g.PackageFile ?? Path.Combine(AppContext.BaseDirectory, $"BrightPAS-gateway-package-{now:yyyyMMdd}.bhgw");
        GatewayPackage.Write(file, package);
        log.Info($"Gateway package written: {file}");
        if (g.StandbyAddresses.Count > 0)
        {
            // 0.90 automatic failover: each standby main server needs the same link certificate, so the gateway accepts it too.
            var standby = Path.ChangeExtension(file, ".bhsb");
            StandbyFile.Write(standby, new StandbyFile { ServerPfx = Convert.ToBase64String(server.Export(X509ContentType.Pfx, password)), GatewayAddress = g.GatewayAddress!, Port = g.Port, CreatedAt = now });
            log.Info($"Standby file written: {standby} – on each standby server run: Setup.exe gateway-standby --package-file {Path.GetFileName(standby)}");
        }
        return StepResult.Done($"Port {g.Port} accepts only {g.GatewayAddress} with the gateway certificate. Copy {Path.GetFileName(file)} to the gateway server (USB or a share) and delete it from here afterwards; give the password separately.");
    }

    /// <summary>
    /// 0.90: on a standby main server (another farm node or the disaster-recovery server) – installs the same gateway-link certificate and opens
    /// the gateway port for the gateway's address only, so the gateway can switch to this server when the main one stops.
    /// </summary>
    public static async Task<StepResult> StandbyAsync(InstallOptions db, WebDeployOptions web, GatewayOptions g, string password, IInstallLog log, IProcessRunner ps, ISystemProbe probe, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(g.PackageFile) || !File.Exists(g.PackageFile)) return StepResult.Fail("Give the standby file (.bhsb) made with the gateway package (--package-file).");
        StandbyFile f;
        X509Certificate2 server;
        try
        {
            f = StandbyFile.Read(g.PackageFile);
            server = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(f.ServerPfx), password, X509KeyStorageFlags.Exportable);
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or CryptographicException or JsonException) { return StepResult.Fail("The standby file could not be opened – check the password and that it is the .bhsb file: " + ex.Message); }
        using (server)
        {
            log.Detail($"Gateway link certificate {server.Subject}, SHA-256 {Sha(server)}, for gateway {f.GatewayAddress} on port {f.Port}.");
            if (db.WhatIf) return StepResult.Planned($"Would install the gateway link certificate and open port {f.Port} for {f.GatewayAddress} only.");
            if (!(probe.IsWindows && OperatingSystem.IsWindows())) { log.Warn("Not Windows: the IIS binding, certificate and firewall rule were not changed."); return StepResult.Done("Nothing changed (not Windows)."); }
            var thumb = ImportServer(server);
            var r = await ps.RunPowerShellAsync(GatewayScripts.OpenMainPort(web.SiteName, f.Port, thumb, f.GatewayAddress), ct);
            log.Block("PowerShell output", r.Output);
            if (r.ExitCode != 0) return StepResult.Fail("Could not open the gateway port. The exact error is shown above and in the log file.");
        }
        return StepResult.Done($"This server is a standby for the patient gateway: port {f.Port} accepts only {f.GatewayAddress}. Delete the .bhsb file from here.");
    }

    private static string Sha(X509Certificate2 c) => GatewayCertificates.Sha256(c);

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static string ImportServer(X509Certificate2 server)
    {
        var pw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        using var stored = X509CertificateLoader.LoadPkcs12(server.Export(X509ContentType.Pfx, pw), pw, X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet);
        using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadWrite);
        foreach (var old in store.Certificates.Where(x => x.FriendlyName == "BrightPAS gateway link").ToList()) store.Remove(old);
        stored.FriendlyName = "BrightPAS gateway link";
        store.Add(stored);
        return stored.Thumbprint;
    }

    public static async Task<StepResult> SwitchOffAsync(InstallOptions db, WebDeployOptions web, int port, IInstallLog log, IProcessRunner ps, ISystemProbe probe, TimeProvider clock, CancellationToken ct = default)
    {
        if (db.WhatIf) return StepResult.Planned($"Would close port {port} and switch the patient gateway off.");
        if (probe.IsWindows)
        {
            var r = await ps.RunPowerShellAsync(GatewayScripts.CloseMainPort(web.SiteName, port), ct);
            log.Block("PowerShell output", r.Output);
        }
        try { await GatewayCertificates.SaveSettingsAsync(db.ConnectionString(), [("gateway.mode", "single")], clock.GetUtcNow(), ct); }
        catch (SqlException ex) { return StepResult.Fail($"Could not save the setting: {SqlHelp.For(ex)}"); }
        return StepResult.Done("Single server again: the gateway port is closed. Patient links work only if this server is reachable for them some other way.");
    }
}
