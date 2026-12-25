using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BrightPAS.Core.Setup;
using BrightPAS.Shared;

namespace BrightPAS.Web.Security;

/// <summary>What Setup stored about the patient gateway (core.Settings gateway.*).</summary>
public sealed record PatientGatewaySettings(bool Enabled, int Port, IReadOnlyList<IPAddress> Addresses, string? ClientThumbprint,
    DateTimeOffset? ClientCertExpires, DateTimeOffset? ServerCertExpires)
{
    public static readonly PatientGatewaySettings Off = new(false, PatientGateway.DefaultPort, [], null, null, null);
}

/// <summary>
/// 0.42 (ADR 0059): the main server's side of the patient gateway. When a gateway (second server in a DMZ) is set up, patient pages reach
/// this server only on a second HTTPS port (8443 by default) and only from the gateway. On that port every request must come from the
/// gateway's address AND present the gateway's client certificate (mutual TLS, pinned by its SHA-256 thumbprint); only patient addresses
/// (<see cref="PatientRoutes"/>) are answered; anything else gets a plain 404 so nothing is given away. The real patient address comes from
/// the gateway's header, and the request counts as coming from outside.
/// <para>Single-server mode (no gateway) changes nothing: the port check never matches.</para>
/// </summary>
public sealed class PatientGatewayService(IServiceScopeFactory scopes, ILogger<PatientGatewayService> log)
{
    public const string ModeKey = "gateway.mode";
    public const string PortKey = "gateway.port";
    public const string AddressKey = "gateway.address";
    public const string ClientThumbprintKey = "gateway.clientThumbprint";
    public const string ClientExpiresKey = "gateway.clientCertExpires";
    public const string ServerExpiresKey = "gateway.serverCertExpires";
    public const int DefaultPort = PatientGateway.DefaultPort;
    public const string ViaGatewayItem = "pas:via-gateway";

    private volatile PatientGatewaySettings _current = PatientGatewaySettings.Off;
    private DateTimeOffset _loaded = DateTimeOffset.MinValue;

    public PatientGatewaySettings Current => _current;

    /// <summary>Tests and the start-up code set the settings directly.</summary>
    public void Use(PatientGatewaySettings s) { _current = s; _loaded = DateTimeOffset.UtcNow; }

    public static async Task<PatientGatewaySettings> ReadAsync(SettingsService settings, CancellationToken ct = default)
    {
        if (!string.Equals(await settings.GetAsync(ModeKey, ct), "gateway", StringComparison.OrdinalIgnoreCase)) return PatientGatewaySettings.Off;
        var port = int.TryParse(await settings.GetAsync(PortKey, ct), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var p) && p is > 0 and < 65536 ? p : DefaultPort;
        var addresses = (await settings.GetAsync(AddressKey, ct) ?? "")
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(a => IPAddress.TryParse(a, out var ip) ? Normal(ip) : null).Where(a => a is not null).Select(a => a!).ToList();
        return new PatientGatewaySettings(true, port, addresses, (await settings.GetAsync(ClientThumbprintKey, ct))?.Replace(":", "").Trim().ToUpperInvariant(),
            When(await settings.GetAsync(ClientExpiresKey, ct)), When(await settings.GetAsync(ServerExpiresKey, ct)));
    }

    private static DateTimeOffset? When(string? v) =>
        DateTimeOffset.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var d) ? d : null;

    private static IPAddress Normal(IPAddress a) => a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a;

    public static string Sha256Thumbprint(X509Certificate2 cert) => Convert.ToHexString(cert.GetCertHash(HashAlgorithmName.SHA256));

    private async Task RefreshIfStaleAsync()
    {
        if (DateTimeOffset.UtcNow - _loaded < TimeSpan.FromMinutes(1)) return;
        _loaded = DateTimeOffset.UtcNow;
        try
        {
            using var scope = scopes.CreateScope();
            _current = await ReadAsync(scope.ServiceProvider.GetRequiredService<SettingsService>());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "Could not read the patient gateway settings; keeping the previous ones");
        }
    }

    /// <summary>Why a request on the gateway port is refused, or null when it may go on.</summary>
    public string? Refusal(PatientGatewaySettings s, IPAddress? remote, X509Certificate2? cert, DateTimeOffset now)
    {
        if (remote is null || !s.Addresses.Contains(Normal(remote))) return "not from the gateway's address";
        if (cert is null) return "no client certificate";
        if (string.IsNullOrEmpty(s.ClientThumbprint) || !CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(Sha256Thumbprint(cert)), System.Text.Encoding.ASCII.GetBytes(s.ClientThumbprint)))
            return "client certificate is not the gateway's";
        if (now < cert.NotBefore.ToUniversalTime() || now > cert.NotAfter.ToUniversalTime()) return "client certificate has expired or is not yet valid";
        return null;
    }

    /// <summary>The patient's own address as the gateway reported it (the gateway takes it from Cloudflare).</summary>
    public static IPAddress? ClientFromHeader(string? header) =>
        IPAddress.TryParse(header?.Split(',')[0].Trim(), out var ip) ? Normal(ip) : null;

    /// <summary>Middleware for the gateway port: checks that the request really comes from the gateway and is a patient page, and refuses the rest.</summary>
    public async Task InvokeAsync(HttpContext ctx, Func<Task> next)
    {
        await RefreshIfStaleAsync();
        var s = _current;
        if (!s.Enabled || ctx.Connection.LocalPort != s.Port) { await next(); return; }

        var remote = ctx.Connection.RemoteIpAddress;
        var cert = ctx.Connection.ClientCertificate ?? await ctx.Connection.GetClientCertificateAsync(ctx.RequestAborted);
        var refusal = Refusal(s, remote, cert, DateTimeOffset.UtcNow);
        if (refusal is not null)
        {
            log.LogWarning("Gateway port {Port}: refused {Method} {Path} from {Remote}: {Why}", s.Port, ctx.Request.Method, PatientRoutes.LogLabel(ctx.Request.Path.Value), remote, refusal);
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        if (ctx.Request.Path.Equals(PatientGateway.PingPath, StringComparison.Ordinal))
        {
            await ctx.Response.WriteAsJsonAsync(new { ok = true, product = "BrightPAS", version = typeof(PatientGatewayService).Assembly.GetName().Version?.ToString(3) });
            return;
        }
        if (!PatientRoutes.IsAllowed(ctx.Request.Method, ctx.Request.Path.Value))
        {
            log.LogWarning("Gateway port {Port}: {Method} {Path} is not a patient address – answered 404", s.Port, ctx.Request.Method, PatientRoutes.LogLabel(ctx.Request.Path.Value));
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        ctx.Request.Headers.Remove("Cookie"); // staff sign-in cookies have no business on the patient port
        var patient = ClientFromHeader(ctx.Request.Headers[PatientGateway.ClientIpHeader].FirstOrDefault());
        if (patient is not null) ctx.Connection.RemoteIpAddress = patient;
        ctx.Items[ViaGatewayItem] = true;
        await next();
    }

    public static bool ViaGateway(HttpContext ctx) => ctx.Items.TryGetValue(ViaGatewayItem, out var v) && v is true;

    /// <summary>System health lines: certificate expiry 60 days ahead.</summary>
    public static IEnumerable<HealthItem> Health(PatientGatewaySettings s, DateTimeOffset now)
    {
        const string Area = "Patient gateway";
        if (!s.Enabled)
        {
            yield return new(Area, "Patient pages from the internet", "info", "Single server: no patient gateway is set up.", null);
            yield break;
        }
        yield return new(Area, "Gateway link", s.Addresses.Count == 0 || string.IsNullOrEmpty(s.ClientThumbprint) ? "fail" : "ok",
            s.Addresses.Count == 0 ? "No gateway address is stored." : $"Patient pages arrive on port {s.Port} from {string.Join(", ", s.Addresses)} only (mutual TLS).",
            s.Addresses.Count == 0 ? "Run BrightPAS Setup → Patient gateway → Make the gateway package on this server again." : null);
        foreach (var (name, expires) in new[] { ("Gateway client certificate", s.ClientCertExpires), ("Gateway link certificate (this server)", s.ServerCertExpires) })
        {
            if (expires is null) continue;
            var days = (int)Math.Floor((expires.Value - now).TotalDays);
            yield return new(Area, name, days < 0 ? "fail" : days <= 60 ? "warn" : "ok",
                days < 0 ? $"Expired {-days} day(s) ago – patient pages stop working." : $"Expires in {days} day(s) ({expires.Value:yyyy-MM-dd}).",
                days <= 60 ? "Run BrightPAS Setup → Patient gateway → Make the gateway package again, then import it on the gateway server." : null);
        }
    }
}

/// <summary>Lets only the patient pages through when a request comes from the patient gateway.</summary>
public static class PatientGatewayExtensions
{
    /// <summary>Must run first after error handling: it decides what the gateway port may reach and who the client really is.</summary>
    public static IApplicationBuilder UsePatientGateway(this IApplicationBuilder app)
    {
        var svc = app.ApplicationServices.GetRequiredService<PatientGatewayService>();
        return app.Use((ctx, next) => svc.InvokeAsync(ctx, () => next()));
    }
}

/// <summary>
/// 0.42: the address patients' links start with. With a patient gateway it is the public patients hostname (core.Settings
/// patients.publicUrl, set by Setup → 10); otherwise the address staff are using, as before.
/// </summary>
public static class PatientLinks
{
    public const string PublicUrlKey = "patients.publicUrl";

    public static bool Valid(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(u.Query) && (u.AbsolutePath is "/" or "");

    public static async Task<string> BaseAsync(HttpContext http)
    {
        var configured = await http.RequestServices.GetRequiredService<SettingsService>().GetAsync(PublicUrlKey, http.RequestAborted);
        return Valid(configured) ? configured!.TrimEnd('/') : $"{http.Request.Scheme}://{http.Request.Host}";
    }
}
