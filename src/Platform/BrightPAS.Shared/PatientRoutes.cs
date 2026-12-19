namespace BrightPAS.Shared;

/// <summary>
/// 0.42 (ADR 0059): the only addresses that may reach BrightPAS from the internet through the patient gateway (DMZ server).
/// Used twice – by the gateway, which forwards nothing else, and by the main server's gateway port (8443), which answers nothing
/// else – so a mistake on one side is caught by the other. Everything here is made for patients: secret links checked with the
/// date of birth (questionnaires, follow-up check-ins, e-consent, payments, the patient portal, 0.81.0 e-signature links) plus the SMS and card-payment
/// providers' callbacks, and (0.43.0) the screen words for the patient's language. Staff pages, sign-in and administration are never listed.
/// </summary>
public static class PatientRoutes
{
    /// <summary>Browser pages (served by the app shell). The page itself holds no data; its API calls are checked again.</summary>
    public static readonly IReadOnlyList<string> PagePrefixes = ["/q/", "/c/", "/e/", "/pay/", "/my/", "/s/"];

    /// <summary>API addresses the patient pages and the providers use.</summary>
    public static readonly IReadOnlyList<string> ApiPrefixes =
        ["/api/q/", "/api/c/", "/api/e/", "/api/pay/", "/api/pay-notify/", "/api/my/", "/api/s/", "/api/hooks/sms/", "/api/i18n/"];

    /// <summary>Exact API addresses (GET only): 0.44.0 the regional formats.</summary>
    public static readonly IReadOnlyList<string> ApiExact = ["/api/regional"];

    /// <summary>Scripts, styles and icons the pages need (built files, no data).</summary>
    public static readonly IReadOnlyList<string> StaticPrefixes = ["/assets/"];

    public static readonly IReadOnlyList<string> StaticFiles =
        ["/manifest.webmanifest", "/icon-192.png", "/icon-512.png", "/icon-maskable-512.png", "/apple-touch-icon.png", "/favicon.ico"];

    public static readonly IReadOnlyList<string> Methods = ["GET", "HEAD", "POST"];

    /// <summary>Longest address accepted (patient tokens are about 40 characters).</summary>
    public const int MaxPathLength = 300;

    /// <summary>True only for a patient address, sent with GET, HEAD or POST, written plainly (no tricks such as /../ or encoded slashes).</summary>
    public static bool IsAllowed(string method, string? path)
    {
        if (!Methods.Contains(method.ToUpperInvariant())) return false;
        if (!IsPlain(path)) return false;
        var p = path!;
        if (StaticFiles.Contains(p) || ApiExact.Contains(p)) return HttpGetOrHead(method);
        if (StaticPrefixes.Any(s => p.StartsWith(s, StringComparison.Ordinal))) return HttpGetOrHead(method);
        if (PagePrefixes.Any(s => p.StartsWith(s, StringComparison.Ordinal) && p.Length > s.Length)) return HttpGetOrHead(method);
        return ApiPrefixes.Any(s => p.StartsWith(s, StringComparison.Ordinal) && p.Length > s.Length)
            || string.Equals(p, "/api/pay-notify", StringComparison.Ordinal);
    }

    private static bool HttpGetOrHead(string method) =>
        method.Equals("GET", StringComparison.OrdinalIgnoreCase) || method.Equals("HEAD", StringComparison.OrdinalIgnoreCase);

    /// <summary>Lower-case letters, digits and - _ . / ~ only; no empty, dot or double segments; within the length limit.</summary>
    public static bool IsPlain(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > MaxPathLength || path[0] != '/') return false;
        foreach (var ch in path)
            if (!(char.IsAsciiLetterOrDigit(ch) || ch is '/' or '-' or '_' or '.' or '~')) return false; // no %, \, :, spaces or unicode
        if (path.Contains("//", StringComparison.Ordinal)) return false;
        foreach (var segment in path.Split('/'))
            if (segment is "." or ".." || segment.StartsWith('.')) return false;
        return true;
    }

    /// <summary>A short, token-free label for logs (patient links carry a secret in the address, so it is never logged).</summary>
    public static string LogLabel(string? path)
    {
        if (string.IsNullOrEmpty(path)) return "/";
        foreach (var s in ApiPrefixes.Concat(PagePrefixes).Concat(StaticPrefixes))
            if (path.StartsWith(s, StringComparison.Ordinal)) return s + "…";
        return path.Length > 40 ? path[..40] + "…" : path;
    }
}

/// <summary>0.42: fixed values shared by the gateway, the main server and Setup.</summary>
public static class PatientGateway
{
    /// <summary>The main server's second HTTPS port, answering the gateway only.</summary>
    public const int DefaultPort = 8443;
    /// <summary>Header the gateway puts the patient's own address in (taken from Cloudflare's CF-Connecting-IP).</summary>
    public const string ClientIpHeader = "X-BrightPAS-Client-IP";
    /// <summary>Link test: the main server answers it on the gateway port once the address and certificate check pass.</summary>
    public const string PingPath = "/gateway-link/ping";
}
