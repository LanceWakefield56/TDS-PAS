using System.IO.Compression;
using System.Net.Security;
using System.Runtime.Versioning;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using BrightPAS.Shared;

namespace BrightPAS.Setup.Install;

/// <summary>0.42 (ADR 0059): the steps that turn a fresh Windows Server 2025 VM in the DMZ into the BrightPAS patient gateway.</summary>
public static class GatewayInstaller
{
    public static IReadOnlyList<IInstallStep> Steps() =>
    [
        new GatewayServerCheckStep(), new InstallIisStep(), new HardenTlsStep(), new HardenIisStep(), new HostingBundleStep(),
        new ImportGatewayCertificatesStep(), new DeployGatewayFilesStep(), new ConfigureGatewaySiteStep(), new GatewaySecurityReportStep(), new GatewayLinkTestStep()
    ];

    /// <summary>Finds BrightPAS-Gateway-&lt;version&gt;.zip next to Setup.exe (or the given path).</summary>
    public static string? FindZip(string? explicitPath, string folder)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath)) return File.Exists(explicitPath) ? explicitPath : null;
        return Directory.Exists(folder)
            ? Directory.GetFiles(folder, "BrightPAS-Gateway-*.zip").OrderByDescending(f => Version.TryParse(Path.GetFileNameWithoutExtension(f)["BrightPAS-Gateway-".Length..], out var v) ? v : new Version(0, 0)).FirstOrDefault()
            : null;
    }
}

/// <summary>Setup step: checks that the gateway server is ready.</summary>
public sealed class GatewayServerCheckStep : IInstallStep
{
    public string Name => "Check this gateway server";
    public string Description => "Windows Server, 64-bit, run as administrator, the gateway package, Cloudflare origin certificate and gateway files present.";

    public Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        var g = c.Gateway;
        var problems = new List<string>();
        if (c.Probe.IsWindows && !c.Probe.IsAdministrator) problems.Add("Run Setup as administrator (right-click → Run as administrator)");
        if (c.Probe.IsWindows && c.Probe.WindowsInstallationType is "Client") c.Log.Warn("This is not Windows Server. The design uses Windows Server 2025 for the gateway (a Windows 10/11 machine is for testing only).");
        if (string.IsNullOrWhiteSpace(g.PackageFile) || !File.Exists(g.PackageFile)) problems.Add("the gateway package file (made on the main server with Setup → Patient gateway) was not found");
        if (string.IsNullOrWhiteSpace(g.OriginCertificate) || !File.Exists(g.OriginCertificate)) problems.Add("the Cloudflare origin certificate file (.pem) was not found");
        if (string.IsNullOrWhiteSpace(g.OriginKey) || !File.Exists(g.OriginKey)) problems.Add("the Cloudflare origin private key file (.pem) was not found");
        if (GatewayInstaller.FindZip(g.GatewayZip, c.SetupFolder) is null) problems.Add("BrightPAS-Gateway-<version>.zip was not found next to Setup.exe");
        if (string.IsNullOrEmpty(c.GatewayPassword)) problems.Add("the gateway package password was not given");
        c.Log.Debug($"Gateway check: OS {c.Probe.OsVersion} ({c.Probe.WindowsInstallationType ?? "-"}), memory {c.Probe.TotalMemoryBytes / 1073741824.0:0.0} GB.");
        if (c.Probe.TotalMemoryBytes > 0 && c.Probe.TotalMemoryBytes < 2L * 1024 * 1024 * 1024) c.Log.Warn("Less than 2 GB of memory – the gateway needs 2–4 GB.");
        return Task.FromResult(problems.Count == 0 ? StepResult.Done("Gateway server is ready to continue.") : StepResult.Fail("Fix first: " + string.Join("; ", problems) + "."));
    }
}

/// <summary>Imports the client certificate (from the package) and the Cloudflare origin certificate into the computer's store, writes gateway.json.</summary>
public sealed class ImportGatewayCertificatesStep : IInstallStep
{
    public string Name => "Import the gateway certificates";
    public string Description => "The gateway's client certificate (from the password-protected package) and the Cloudflare origin certificate go into the computer's certificate store; private keys cannot be exported again.";

    public string? OriginThumbprint { get; private set; }

    /// <summary>Reads the package from the main server and puts its certificates in the Windows store of the gateway server.</summary>
    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        var g = c.Gateway;
        GatewayPackage package;
        try { package = GatewayPackage.Read(g.PackageFile!); }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException) { return StepResult.Fail($"Could not read the gateway package: {ex.Message}"); }
        try { using var test = package.OpenClient(c.GatewayPassword!); }
        catch (System.Security.Cryptography.CryptographicException) { return StepResult.Fail("The gateway package password is wrong (or the file is damaged)."); }
        c.Log.Detail($"Package from {package.CreatedOn} ({package.CreatedAt:yyyy-MM-dd}): main server {package.MainServer}, client certificate {package.ClientThumbprint} valid to {package.ClientCertExpires:yyyy-MM-dd}.");

        X509Certificate2 origin;
        try { origin = X509Certificate2.CreateFromPemFile(g.OriginCertificate!, g.OriginKey!); }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or IOException) { return StepResult.Fail($"Could not read the Cloudflare origin certificate and key: {ex.Message}"); }
        using (origin)
        {
            OriginThumbprint = origin.Thumbprint;
            c.Log.Detail($"Cloudflare origin certificate: {origin.Subject}, valid to {origin.NotAfter:yyyy-MM-dd}, thumbprint {origin.Thumbprint}.");
            if (origin.NotAfter < c.Clock.GetUtcNow().UtcDateTime.AddDays(60)) c.Log.Warn("The Cloudflare origin certificate expires within 60 days – make a new one in the Cloudflare dashboard.");
            if (c.Options.WhatIf) return StepResult.Planned("Would import the client and origin certificates and write gateway.json.");
            if (!c.Probe.IsWindows) return StepResult.Skip("Not Windows: certificates not imported.");
            if (OperatingSystem.IsWindows()) Import(package, c.GatewayPassword!, origin);
        }
        Directory.CreateDirectory(g.DataDir);
        var json = Path.Combine(g.DataDir, "gateway.json");
        await File.WriteAllTextAsync(json, GatewayCertificates.GatewayJson(package, g), ct);
        c.Log.Detail($"Gateway settings written: {json}");
        GatewayState.OriginThumbprint = OriginThumbprint;
        GatewayState.Package = package;
        return StepResult.Done("Certificates imported (private keys not exportable) and gateway settings written.");
    }

    [SupportedOSPlatform("windows")]
    private static void Import(GatewayPackage package, string password, X509Certificate2 origin)
    {
        const X509KeyStorageFlags Machine = X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet;
        using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadWrite);
        foreach (var old in store.Certificates.Where(x => x.FriendlyName is "BrightPAS gateway client" or "BrightPAS Cloudflare origin").ToList())
            if (old.Thumbprint != package.ClientThumbprint && old.Thumbprint != origin.Thumbprint) store.Remove(old);
        using var client = package.OpenClient(password, Machine);
        client.FriendlyName = "BrightPAS gateway client";
        store.Add(client);
        var pfxPassword = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        using var originStored = X509CertificateLoader.LoadPkcs12(origin.Export(X509ContentType.Pfx, pfxPassword), pfxPassword, Machine);
        originStored.FriendlyName = "BrightPAS Cloudflare origin";
        store.Add(originStored);
    }
}

/// <summary>Values one gateway step hands to the next during a single Setup run.</summary>
internal static class GatewayState
{
    public static string? OriginThumbprint { get; set; }
    public static GatewayPackage? Package { get; set; }
}

/// <summary>Setup step: copies the gateway program files.</summary>
public sealed class DeployGatewayFilesStep : IInstallStep
{
    public string Name => "Install the gateway files";
    public string Description => "Copies the gateway program into its folder (the old files are replaced on an upgrade).";

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        var zip = GatewayInstaller.FindZip(c.Gateway.GatewayZip, c.SetupFolder);
        if (zip is null) return StepResult.Fail("BrightPAS-Gateway-<version>.zip was not found next to Setup.exe.");
        if (c.Options.WhatIf) return StepResult.Planned($"Would install {Path.GetFileName(zip)} into {c.Gateway.InstallDir}.");
        Directory.CreateDirectory(c.Gateway.InstallDir);
        var offline = Path.Combine(c.Gateway.InstallDir, "app_offline.htm");
        await File.WriteAllTextAsync(offline, "<!doctype html><title>Updating</title><p>BrightPAS is being updated. Please try again in a minute.</p>", ct);
        await Task.Delay(TimeSpan.FromSeconds(c.Probe.IsWindows ? 3 : 0), ct);
        await using (var archive = await ZipFile.OpenReadAsync(zip, ct))
            foreach (var entry in archive.Entries)
            {
                var target = Path.GetFullPath(Path.Combine(c.Gateway.InstallDir, entry.FullName));
                if (!target.StartsWith(Path.GetFullPath(c.Gateway.InstallDir), StringComparison.OrdinalIgnoreCase)) return StepResult.Fail($"Unsafe path in the gateway package: {entry.FullName}");
                if (entry.FullName.EndsWith('/')) { Directory.CreateDirectory(target); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                await entry.ExtractToFileAsync(target, overwrite: true, ct);
            }
        File.Delete(offline);
        return StepResult.Done($"Gateway files installed in {c.Gateway.InstallDir} from {Path.GetFileName(zip)}.");
    }
}

/// <summary>Setup step: creates the gateway's IIS site and certificate binding.</summary>
public sealed class ConfigureGatewaySiteStep : IInstallStep
{
    public string Name => "Publish the gateway in IIS (127.0.0.1:443 only)";
    public string Description => "A dedicated app pool and site bound to this server's own address only, with the Cloudflare origin certificate; rights for the pool to read its client key and write its logs.";

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (!c.Probe.IsWindows) return StepResult.Skip("Not running on Windows.");
        if (c.Options.WhatIf) return StepResult.Planned($"Would create the app pool and site '{c.Gateway.SiteName}' on https://127.0.0.1/.");
        if (GatewayState.OriginThumbprint is null || GatewayState.Package is null) return StepResult.Fail("The certificates were not imported (previous step).");
        var script = GatewayScripts.ConfigureGatewaySite(c.Gateway, GatewayState.OriginThumbprint, GatewayState.Package.ClientThumbprint);
        c.Log.Block("PowerShell (gateway site)", script);
        var r = await c.Processes.RunPowerShellAsync(script, ct);
        c.Log.Block("PowerShell output", r.Output);
        return r.ExitCode == 0 ? StepResult.Done("Gateway site published on https://127.0.0.1/ (this server only).") : StepResult.Fail("Gateway site set-up failed. The exact error is shown above and in the log file.");
    }
}

/// <summary>Reports TLS 1.0/1.1 state, inbound firewall openings and domain membership – things the gateway design depends on.</summary>
public sealed class GatewaySecurityReportStep : IInstallStep
{
    public string Name => "Check the gateway's security settings";
    public string Description => "TLS 1.0 and 1.1 must be off; no inbound web ports should be open (Cloudflare Tunnel dials out); the server should not be domain-joined.";

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (!c.Probe.IsWindows) return StepResult.Skip("Not running on Windows.");
        var problems = new List<string>();
        foreach (var proto in new[] { "SSL 3.0", "TLS 1.0", "TLS 1.1" })
        {
            var on = c.Probe.TlsProtocolServerEnabled(proto);
            c.Log.Detail($"{proto}: {(on is false ? "off" : on is true ? "ON" : "Windows default")}");
            if (on is not false) problems.Add($"{proto} is not switched off");
        }
        if (c.Options.WhatIf) return StepResult.Planned("Would check firewall and domain membership.");
        var r = await c.Processes.RunPowerShellAsync(GatewayScripts.CheckNoInboundWeb, ct);
        c.Log.Block("PowerShell output", r.Output);
        foreach (var l in r.Output.Split('\n').Where(l => l.TrimStart().StartsWith("WARNING", StringComparison.Ordinal))) c.Log.Warn(l.Trim());
        if (problems.Count > 0) c.RebootRequired = true;
        return problems.Count == 0 ? StepResult.Done("TLS 1.0/1.1 are off.") : StepResult.Done($"Restart needed: {string.Join("; ", problems)} until this server restarts.");
    }
}

/// <summary>Proves the whole path: this server → main server (mutual TLS, pinned), and the local gateway site forwards patient pages but refuses staff pages.</summary>
public sealed class GatewayLinkTestStep : IInstallStep
{
    public string Name => "Test the link to the main server";
    public string Description => "Connects to the main server's gateway port with the client certificate, then checks the gateway forwards a patient address and refuses a staff address.";

    /// <summary>Calls the main server through the new gateway link and explains what is wrong when it does not answer.</summary>
    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (c.Options.WhatIf) return StepResult.Planned("Would test the gateway link.");
        var p = GatewayState.Package;
        if (p is null || !c.Probe.IsWindows) return StepResult.Skip("Link not tested on this run.");
        X509Certificate2? client = null;
        if (OperatingSystem.IsWindows())
        {
            using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly);
            client = store.Certificates.Find(X509FindType.FindByThumbprint, p.ClientThumbprint, false).FirstOrDefault();
        }
        if (client is null) return StepResult.Fail("The client certificate is not in the store.");
        var pinOk = false;
        using var handler = new SocketsHttpHandler
        {
            UseProxy = false,
            SslOptions = new SslClientAuthenticationOptions
            {
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                ClientCertificates = [client],
                LocalCertificateSelectionCallback = (_, _, _, _, _) => client,
                RemoteCertificateValidationCallback = (_, cert, _, _) =>
                {
                    if (cert is null) return false;
                    using var c2 = new X509Certificate2(cert);
                    return pinOk = string.Equals(GatewayCertificates.Sha256(c2), p.MainServerSha256, StringComparison.OrdinalIgnoreCase);
                },
            },
        };
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        try
        {
            var res = await http.GetAsync(new Uri(new Uri(p.MainServer), PatientGateway.PingPath), ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            c.Log.Detail($"Main server answered HTTP {(int)res.StatusCode}: {body}");
            if (!res.IsSuccessStatusCode) return StepResult.Fail($"The main server refused the gateway (HTTP {(int)res.StatusCode}). Check the main server's gateway address matches this server's address as the main server sees it, and that the package is the newest one.");
        }
        catch (HttpRequestException ex)
        {
            return StepResult.Fail(pinOk || ex.GetBaseException() is not AuthenticationException
                ? $"Could not reach {p.MainServer}: {ex.GetBaseException().Message}. Check the firewall between the DMZ and the main server allows TCP {new Uri(p.MainServer).Port} from this server, and that Setup → Patient gateway was run on the main server."
                : "The main server's certificate is not the one in the package (someone may be intercepting the connection, or the package is old). Make a new package on the main server.");
        }

        using var local = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true }; // local test only: the origin certificate is trusted by Cloudflare, not by Windows
        using var web = new HttpClient(local) { Timeout = TimeSpan.FromSeconds(30) };
        string last = "";
        for (var attempt = 0; attempt < 8; attempt++)
        {
            try
            {
                var patient = await web.GetAsync(new Uri("https://127.0.0.1/manifest.webmanifest"), ct);
                var staff = await web.GetAsync(new Uri("https://127.0.0.1/api/admin/health"), ct);
                var signin = await web.GetAsync(new Uri("https://127.0.0.1/signin"), ct);
                c.Log.Detail($"Through the gateway: patient file HTTP {(int)patient.StatusCode}; staff address HTTP {(int)staff.StatusCode}; sign-in page HTTP {(int)signin.StatusCode}.");
                if (patient.IsSuccessStatusCode && (int)staff.StatusCode == 404 && (int)signin.StatusCode == 404)
                    return StepResult.Done("Link works: patient pages are forwarded; staff pages and sign-in are refused (404).");
                last = $"patient {(int)patient.StatusCode}, staff {(int)staff.StatusCode}, sign-in {(int)signin.StatusCode}";
            }
            catch (HttpRequestException ex) { last = ex.Message; }
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
        return StepResult.Fail($"The gateway site did not behave as expected ({last}). Look in {Path.Combine(c.Gateway.DataDir, "Logs")} and the Windows Event Log (Application, 'BrightPAS Gateway' and 'IIS AspNetCore Module').");
    }
}
