using System.Net;
using BrightPAS.Core.Setup;

namespace BrightPAS.Web.Security;

/// <summary>A part of BrightPAS that can be closed to people connecting from outside the hospital network (ADR 0057).</summary>
public sealed record RemoteArea(string Key, string Label, string[] Prefixes);

/// <summary>Administrator settings for access from outside (phones at home, contractors through Cloudflare Access).</summary>
public sealed record RemoteAccessSettings(
    IReadOnlyList<string> InternalNetworks,
    IReadOnlyList<string> TrustedProxies,
    string ClientIpHeader,
    IReadOnlyList<string> BlockedAreas);

/// <summary>
/// 0.40.0 (ADR 0057): works out whether a request comes from inside the hospital network or from outside, and keeps chosen areas
/// (administration, integration, audit, billing…) on site or VPN only.
/// <para>Behind Cloudflare Tunnel every request reaches BrightPAS from the tunnel connector, so the real address is taken from the
/// connector's header (CF-Connecting-IP) – but only when the request comes from an address listed as a trusted proxy. Anything else
/// claiming a header is ignored, so the header cannot be forged from outside. The real address then also drives rate limits and the
/// audit log's workstation column.</para>
/// <para>Patient-facing links (questionnaires, e-consent, payments, portal) are never blocked: they are made for outside use.</para>
/// </summary>
public sealed class RemoteAccessService(IServiceScopeFactory scopes, ILogger<RemoteAccessService> log)
{
    public const string InternalKey = "access.internalNetworks";
    public const string ProxiesKey = "access.trustedProxies";
    public const string HeaderKey = "access.clientIpHeader";
    public const string BlockedKey = "access.blockedAreas";
    public const string ExternalItem = "pas:external";

    public static readonly string[] DefaultInternal = ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "::1/128", "fc00::/7", "fe80::/10"];
    public static readonly string[] DefaultProxies = ["127.0.0.1/32", "::1/128"];
    public const string DefaultHeader = "CF-Connecting-IP";

    public static readonly IReadOnlyList<RemoteArea> Areas =
    [
        new("admin", "Administration: users, roles, modules, licence, organisation, security settings, database", ["/api/admin", "/api/setup"]),
        new("integration", "Messaging and integration engine", ["/api/messaging"]),
        new("audit", "Audit log and privacy reports", ["/api/audit"]),
        new("billing", "Billing, claims and taking payments", ["/api/billing", "/api/claims", "/api/payments"]),
        new("research", "Research and de-identified extracts", ["/api/research"]),
        new("coding", "Clinical coding and statutory files", ["/api/coding"]),
        new("quality", "Quality, incidents and complaints", ["/api/quality"]),
    ];
    public static readonly string[] DefaultBlocked = ["admin", "integration", "audit", "billing", "research"];

    private volatile Compiled _current = Compile(new(DefaultInternal, DefaultProxies, DefaultHeader, DefaultBlocked));
    private DateTimeOffset _loaded = DateTimeOffset.MinValue;

    /// <summary>Returned by RemoteAccessService.Compile.</summary>
    private sealed record Compiled(RemoteAccessSettings Settings, IPNetwork[] Internal, IPNetwork[] Proxies, string[] BlockedPrefixes);

    public RemoteAccessSettings Current => _current.Settings;

    private static IPNetwork[] Parse(IEnumerable<string> cidrs) =>
        [.. cidrs.Select(c => IPNetwork.TryParse(c.Trim(), out var n) ? (IPNetwork?)n : null).Where(n => n is not null).Select(n => n!.Value)];

    private static Compiled Compile(RemoteAccessSettings s) => new(s, Parse(s.InternalNetworks), Parse(s.TrustedProxies),
        [.. Areas.Where(a => s.BlockedAreas.Contains(a.Key, StringComparer.Ordinal)).SelectMany(a => a.Prefixes)]);

    public static IReadOnlyList<string> Validate(RemoteAccessSettings s)
    {
        var errors = new List<string>();
        foreach (var c in s.InternalNetworks.Concat(s.TrustedProxies))
            if (!IPNetwork.TryParse(c.Trim(), out _)) errors.Add($"'{c}' is not a network address (use the form 192.168.1.0/24).");
        if (s.InternalNetworks.Count == 0) errors.Add("List at least one inside network.");
        if (string.IsNullOrWhiteSpace(s.ClientIpHeader) || s.ClientIpHeader.Length > 60 || s.ClientIpHeader.Any(ch => !(char.IsAsciiLetterOrDigit(ch) || ch == '-')))
            errors.Add("Enter the header the tunnel or proxy puts the real address in (for Cloudflare: CF-Connecting-IP).");
        foreach (var a in s.BlockedAreas)
            if (Areas.All(x => x.Key != a)) errors.Add($"Unknown area '{a}'.");
        return errors;
    }

    public async Task<RemoteAccessSettings> LoadAsync(SettingsService settings, CancellationToken ct = default)
    {
        static string[] List(string? v, string[] d) => v is null ? d : [.. v.Split([',', '\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        var s = new RemoteAccessSettings(
            List(await settings.GetAsync(InternalKey, ct), DefaultInternal),
            List(await settings.GetAsync(ProxiesKey, ct), DefaultProxies),
            await settings.GetAsync(HeaderKey, ct) ?? DefaultHeader,
            List(await settings.GetAsync(BlockedKey, ct), DefaultBlocked));
        _current = Compile(s);
        _loaded = DateTimeOffset.UtcNow;
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveAsync(RemoteAccessSettings s, SettingsService settings, string user, CancellationToken ct = default)
    {
        var errors = Validate(s);
        if (errors.Count > 0) return errors;
        await settings.SetAsync(InternalKey, string.Join(", ", s.InternalNetworks.Select(x => x.Trim())), user, ct);
        await settings.SetAsync(ProxiesKey, string.Join(", ", s.TrustedProxies.Select(x => x.Trim())), user, ct);
        await settings.SetAsync(HeaderKey, s.ClientIpHeader.Trim(), user, ct);
        await settings.SetAsync(BlockedKey, string.Join(",", s.BlockedAreas.Distinct(StringComparer.Ordinal)), user, ct);
        await LoadAsync(settings, ct);
        return errors;
    }

    /// <summary>Re-reads settings at most once a minute (so a second server picks up a change without a restart).</summary>
    private async Task RefreshIfStaleAsync()
    {
        if (DateTimeOffset.UtcNow - _loaded < TimeSpan.FromMinutes(1)) return;
        _loaded = DateTimeOffset.UtcNow; // one refresh at a time; a failure keeps the last good settings
        try
        {
            using var scope = scopes.CreateScope();
            await LoadAsync(scope.ServiceProvider.GetRequiredService<SettingsService>());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "Could not read the remote access settings; keeping the previous ones");
        }
    }

    /// <summary>The real client address: the proxy header only counts when the request comes from a trusted proxy.</summary>
    public IPAddress? ClientAddress(IPAddress? remote, Func<string, string?> header)
    {
        var c = _current;
        if (remote is null) return null;
        var r = remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote;
        if (!c.Proxies.Any(p => p.Contains(r))) return r;
        var h = header(c.Settings.ClientIpHeader);
        if (string.IsNullOrWhiteSpace(h)) return r;
        var first = h.Split(',')[0].Trim(); // X-Forwarded-For style lists: the left-most entry is the client
        return IPAddress.TryParse(first, out var ip) ? (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip) : r;
    }

    public bool IsInternal(IPAddress? address)
    {
        if (address is null) return true; // in-process test hosts have no address
        var a = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return _current.Internal.Any(n => n.Contains(a));
    }

    public bool IsBlockedFromOutside(PathString path) =>
        _current.BlockedPrefixes.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));

    public async Task InvokeAsync(HttpContext ctx, Func<Task> next)
    {
        await RefreshIfStaleAsync();
        if (PatientGatewayService.ViaGateway(ctx))
        {
            // 0.42: the gateway already checked the route and passed on the patient's address; it is always outside.
            ctx.Items[ExternalItem] = true;
            await next();
            return;
        }
        var real = ClientAddress(ctx.Connection.RemoteIpAddress, h => ctx.Request.Headers[h].FirstOrDefault());
        if (real is not null && !real.Equals(ctx.Connection.RemoteIpAddress)) ctx.Connection.RemoteIpAddress = real;
        var external = !IsInternal(real);
        ctx.Items[ExternalItem] = external;
        if (external && IsBlockedFromOutside(ctx.Request.Path))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { errors = new[] { "This part of BrightPAS is only available on site or over the hospital VPN." }, onSiteOnly = true });
            return;
        }
        await next();
    }

    public static bool IsExternal(HttpContext ctx) => ctx.Items.TryGetValue(ExternalItem, out var v) && v is true;
}

/// <summary>Rules for use from outside the hospital network.</summary>
public static class RemoteAccessExtensions
{
    /// <summary>Must run before rate limiting, CSRF and sign-in, so they all see the real client address.</summary>
    public static IApplicationBuilder UseRemoteAccess(this IApplicationBuilder app)
    {
        var svc = app.ApplicationServices.GetRequiredService<RemoteAccessService>();
        return app.Use((ctx, next) => svc.InvokeAsync(ctx, () => next()));
    }
}
