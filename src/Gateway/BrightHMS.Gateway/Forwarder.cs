using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BrightHMS.Shared;

namespace BrightHMS.Gateway;

/// <summary>
/// Forwards one patient request to the main server's gateway port and copies the answer back. Anything that is not a patient address
/// (<see cref="PatientRoutes"/>) is answered 404 here and never reaches the main server.
/// </summary>
public sealed class Forwarder(HttpMessageInvoker http, GatewayConfig config, ILogger<Forwarder> log)
{
    // Connection-level headers never travel across a proxy (RFC 9110 §7.6.1), plus headers the gateway sets itself.
    private static readonly HashSet<string> DropRequest = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Connection", "Proxy-Authorization", "TE", "Trailer", "Transfer-Encoding", "Upgrade", "Host",
        "Cookie", "Authorization", "Forwarded", "X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "X-Real-IP",
        "CF-Connecting-IP", "True-Client-IP", "X-Original-URL", "X-Rewrite-URL", PatientGateway.ClientIpHeader,
    };
    private static readonly HashSet<string> DropResponse = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Connection", "TE", "Trailer", "Transfer-Encoding", "Upgrade", "Server", "X-Powered-By",
    };

    /// <summary>Builds the HTTPS connection to the main server: TLS 1.2/1.3, the gateway's client certificate, the main server's certificate pinned.</summary>
    public static SocketsHttpHandler Handler(GatewayConfig config, X509Certificate2 clientCertificate) => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        AutomaticDecompression = DecompressionMethods.None,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectTimeout = TimeSpan.FromSeconds(10),
        SslOptions = new SslClientAuthenticationOptions
        {
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            ClientCertificates = [clientCertificate],
            LocalCertificateSelectionCallback = (_, _, _, _, _) => clientCertificate,
            // The link certificate is made by Setup (not by a public authority), so trust is by exact thumbprint – nothing else is accepted.
            RemoteCertificateValidationCallback = (_, cert, _, _) => cert is not null && PinMatches(cert, config.MainServerSha256),
        },
    };

    public static bool PinMatches(X509Certificate cert, string expectedSha256)
    {
        using var c2 = new X509Certificate2(cert);
        return CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.ASCII.GetBytes(GatewayConfig.Sha256(c2)), System.Text.Encoding.ASCII.GetBytes(expectedSha256.ToUpperInvariant()));
    }

    /// <summary>The patient's own address: Cloudflare's header when the request came through the local tunnel connector, otherwise the caller.</summary>
    public static IPAddress? ClientAddress(IPAddress? remote, string? cfConnectingIp, IReadOnlyList<string> trustedLocal)
    {
        if (remote is null) return null;
        var r = remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote;
        if (!trustedLocal.Any(t => IPAddress.TryParse(t, out var a) && a.Equals(r))) return r;
        return IPAddress.TryParse(cfConnectingIp?.Split(',')[0].Trim(), out var ip) ? (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip) : r;
    }

    public async Task HandleAsync(HttpContext ctx)
    {
        var watch = Stopwatch.StartNew();
        var path = ctx.Request.Path.Value;
        var client = ClientAddress(ctx.Connection.RemoteIpAddress, ctx.Request.Headers["CF-Connecting-IP"].FirstOrDefault(), config.TrustedLocalProxies);
        if (!PatientRoutes.IsAllowed(ctx.Request.Method, path))
        {
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            log.LogInformation("{Client} {Method} {Path} -> 404 (not a patient address)", client, ctx.Request.Method, PatientRoutes.LogLabel(path));
            return;
        }

        var target = new Uri(config.MainServer, path + ctx.Request.QueryString.Value);
        using var request = new HttpRequestMessage(new HttpMethod(ctx.Request.Method), target) { Version = HttpVersion.Version11, VersionPolicy = HttpVersionPolicy.RequestVersionOrLower };
        var hasBody = HttpMethods.IsPost(ctx.Request.Method);
        if (hasBody) request.Content = new StreamContent(ctx.Request.Body);
        foreach (var (name, values) in ctx.Request.Headers)
        {
            if (DropRequest.Contains(name) || name.StartsWith("CF-", StringComparison.OrdinalIgnoreCase)) continue;
            if (!request.Headers.TryAddWithoutValidation(name, values.ToArray()) && hasBody)
                request.Content!.Headers.TryAddWithoutValidation(name, values.ToArray());
        }
        if (client is not null) request.Headers.TryAddWithoutValidation(PatientGateway.ClientIpHeader, client.ToString());

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(config.TimeoutSeconds));
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, timeout.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or AuthenticationException)
        {
            if (ctx.RequestAborted.IsCancellationRequested) return;
            log.LogWarning("{Client} {Method} {Path} -> 502: main server not reachable ({Error})", client, ctx.Request.Method, PatientRoutes.LogLabel(path), ex.GetBaseException().Message);
            ctx.Response.StatusCode = StatusCodes.Status502BadGateway;
            ctx.Response.ContentType = "text/plain; charset=utf-8";
            await ctx.Response.WriteAsync("BrightHMS is not available right now. Please try again in a few minutes.", ctx.RequestAborted);
            return;
        }
        using (response)
        {
            ctx.Response.StatusCode = (int)response.StatusCode;
            foreach (var (name, values) in response.Headers.Concat(response.Content.Headers))
                if (!DropResponse.Contains(name)) ctx.Response.Headers[name] = values.ToArray();
            if (!HttpMethods.IsHead(ctx.Request.Method))
                await response.Content.CopyToAsync(ctx.Response.Body, ctx.RequestAborted);
        }
        log.LogInformation("{Client} {Method} {Path} -> {Status} in {Ms} ms", client, ctx.Request.Method, PatientRoutes.LogLabel(path), (int)response.StatusCode, watch.ElapsedMilliseconds);
    }
}
