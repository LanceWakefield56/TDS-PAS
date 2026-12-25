using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BrightPAS.Gateway;
using BrightPAS.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging.Abstractions;

namespace BrightPAS.Gateway.Tests;

/// <summary>0.42 (ADR 0059): the patient address list, and the gateway forwarding over real mutual TLS to a stand-in main server.</summary>
public class PatientRoutesTests
{
    [Theory]
    [InlineData("GET", "/q/Ab-12_x")]
    [InlineData("GET", "/pay/tok123/done")]
    [InlineData("POST", "/api/q/tok123/submit")]
    [InlineData("POST", "/api/e/tok123/sign")]
    [InlineData("GET", "/api/my/tok123/open")]
    [InlineData("POST", "/api/pay-notify")]
    [InlineData("POST", "/api/hooks/sms/key1/inbound")]
    [InlineData("GET", "/assets/index-abc123.js")]
    [InlineData("HEAD", "/manifest.webmanifest")]
    public void Patient_addresses_are_allowed(string method, string path) => Assert.True(PatientRoutes.IsAllowed(method, path));

    [Theory]
    [InlineData("GET", "/")]
    [InlineData("GET", "/signin")]
    [InlineData("GET", "/setup")]
    [InlineData("POST", "/api/auth/login")]
    [InlineData("GET", "/api/setup/status")]
    [InlineData("GET", "/api/admin/health")]
    [InlineData("GET", "/api/patients")]
    [InlineData("POST", "/api/mcp")]
    [InlineData("POST", "/api/integration/in/lab")]
    [InlineData("POST", "/api/scribe/inbound")]
    [InlineData("GET", "/health")]
    [InlineData("GET", "/sw.js")]
    [InlineData("GET", "/q/")]
    [InlineData("GET", "/api/q/")]
    [InlineData("PUT", "/api/q/tok/save")]
    [InlineData("DELETE", "/api/my/tok/open")]
    [InlineData("POST", "/q/tok")]
    [InlineData("POST", "/assets/x.js")]
    [InlineData("GET", "/api/q/../admin/health")]
    [InlineData("GET", "/api/q/tok/%2e%2e/admin")]
    [InlineData("GET", "/api/q//admin")]
    [InlineData("GET", "/api/q/tok\\..\\admin")]
    [InlineData("GET", "/api/q/.hidden")]
    [InlineData("GET", "/API/Q/tok/open")]
    [InlineData("GET", "/api/q/t%00ok")]
    [InlineData("GET", "/q/tök")]
    public void Everything_else_is_refused(string method, string path) => Assert.False(PatientRoutes.IsAllowed(method, path));

    [Fact]
    public void Long_addresses_are_refused_and_logs_never_hold_the_token()
    {
        Assert.False(PatientRoutes.IsAllowed("GET", "/q/" + new string('a', 400)));
        Assert.Equal("/api/q/…", PatientRoutes.LogLabel("/api/q/SECRET-TOKEN/open"));
        Assert.Equal("/my/…", PatientRoutes.LogLabel("/my/SECRET"));
        Assert.DoesNotContain("SECRET", PatientRoutes.LogLabel("/pay/SECRET/done"), StringComparison.Ordinal);
    }

    [Fact]
    public void Cloudflare_address_is_trusted_only_from_the_local_connector()
    {
        string[] local = ["127.0.0.1", "::1"];
        Assert.Equal(IPAddress.Parse("203.0.113.9"), Forwarder.ClientAddress(IPAddress.Loopback, "203.0.113.9", local));
        Assert.Equal(IPAddress.Parse("198.51.100.4"), Forwarder.ClientAddress(IPAddress.Parse("198.51.100.4"), "203.0.113.9", local));
        Assert.Equal(IPAddress.Loopback, Forwarder.ClientAddress(IPAddress.Loopback, "not-an-ip", local));
    }

    [Fact]
    public void Gateway_settings_are_validated()
    {
        var good = new GatewayConfig { MainServer = new Uri("https://10.0.10.5:8443/"), MainServerSha256 = new string('A', 64), ClientCertificateThumbprint = new string('B', 40) };
        Assert.Empty(good.Validate());
        Assert.NotEmpty((good with { MainServer = new Uri("http://10.0.10.5:8443/") }).Validate());
        Assert.NotEmpty((good with { MainServerSha256 = "abc" }).Validate());
        Assert.NotEmpty((good with { TrustedLocalProxies = ["somewhere"] }).Validate());
        Assert.Equal(-1, CertificateWatch.DaysLeft(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(60, CertificateWatch.DaysLeft(new DateTime(2027, 1, 30, 12, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc)));
    }
}

public sealed class ForwarderTests : IAsyncLifetime
{
    private static X509Certificate2 Cert(string cn, string eku, bool server)
    {
        using var key = RSA.Create(2048);
        var req = new CertificateRequest($"CN={cn}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(eku)], false));
        if (server) { var san = new SubjectAlternativeNameBuilder(); san.AddIpAddress(IPAddress.Loopback); req.CertificateExtensions.Add(san.Build()); }
        using var c = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(1));
        return X509CertificateLoader.LoadPkcs12(c.Export(X509ContentType.Pfx, "x"), "x"); // usable key for TLS on every platform
    }

    private readonly X509Certificate2 _server = Cert("main", "1.3.6.1.5.5.7.3.1", true);
    private readonly X509Certificate2 _client = Cert("gateway", "1.3.6.1.5.5.7.3.2", false);
    private WebApplication? _main;
    private Uri _mainUri = null!;
    private int _mainHits;

    public async Task InitializeAsync()
    {
        // Stand-in for the main server's gateway port: requires the gateway's client certificate (mutual TLS) and echoes what arrived.
        var b = WebApplication.CreateSlimBuilder();
        b.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0, l => l.UseHttps(new HttpsConnectionAdapterOptions
        {
            ServerCertificate = _server,
            ClientCertificateMode = ClientCertificateMode.RequireCertificate,
            ClientCertificateValidation = (c, _, _) => c.Thumbprint == _client.Thumbprint,
        })));
        _main = b.Build();
        _main.Run(async ctx =>
        {
            Interlocked.Increment(ref _mainHits);
            ctx.Response.Headers["X-Echo-Client-Ip"] = ctx.Request.Headers[PatientGateway.ClientIpHeader].ToString();
            ctx.Response.Headers["X-Echo-Cookie"] = ctx.Request.Headers.Cookie.ToString();
            ctx.Response.Headers["X-Echo-Cert"] = ctx.Connection.ClientCertificate?.Thumbprint ?? "";
            ctx.Response.Headers["X-Echo-Path"] = ctx.Request.Path + ctx.Request.QueryString;
            using var r = new StreamReader(ctx.Request.Body);
            await ctx.Response.WriteAsync("body:" + await r.ReadToEndAsync());
        });
        await _main.StartAsync();
        _mainUri = new Uri(_main.Urls.First() + "/");
    }

    public async Task DisposeAsync()
    {
        if (_main is not null) await _main.DisposeAsync();
        _server.Dispose(); _client.Dispose();
    }

    private async Task<(TestServer Server, HttpClient Client)> GatewayAsync(string pin, Uri? main = null, IReadOnlyList<GatewayServer>? standby = null, TimeProvider? clock = null, Action<Forwarder>? got = null)
    {
        var config = new GatewayConfig { MainServer = main ?? _mainUri, MainServerSha256 = pin, ClientCertificateThumbprint = _client.Thumbprint, StandbyServers = standby ?? [] };
        Assert.Empty(config.Validate());
        var b = WebApplication.CreateSlimBuilder();
        b.WebHost.UseTestServer();
        var app = b.Build();
        var fwd = new Forwarder(new HttpMessageInvoker(Forwarder.Handler(config, _client)), config, NullLogger<Forwarder>.Instance, clock);
        got?.Invoke(fwd);
        app.Use((ctx, next) => { ctx.Connection.RemoteIpAddress = IPAddress.Loopback; return next(ctx); }); // as if cloudflared on the same server
        app.Run(fwd.HandleAsync);
        await app.StartAsync();
        var server = app.GetTestServer();
        return (server, server.CreateClient());
    }

    [Fact]
    public async Task Patient_request_is_forwarded_over_mutual_tls_with_the_patient_address_and_no_cookies()
    {
        var (_, http) = await GatewayAsync(GatewayConfig.Sha256(_server));
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/q/tok123/submit?x=1") { Content = new StringContent("answers") };
        req.Headers.Add("CF-Connecting-IP", "203.0.113.9");
        req.Headers.Add("Cookie", "pas.auth=staff-session");
        req.Headers.Add(PatientGateway.ClientIpHeader, "10.0.0.1"); // forged by the caller – replaced
        var res = await http.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("body:answers", await res.Content.ReadAsStringAsync());
        Assert.Equal("203.0.113.9", res.Headers.GetValues("X-Echo-Client-Ip").Single());
        Assert.Equal(_client.Thumbprint, res.Headers.GetValues("X-Echo-Cert").Single());
        Assert.Equal("/api/q/tok123/submit?x=1", res.Headers.GetValues("X-Echo-Path").Single());
        Assert.Equal("", res.Headers.GetValues("X-Echo-Cookie").Single());
    }

    [Fact]
    public async Task Staff_addresses_never_reach_the_main_server()
    {
        var (_, http) = await GatewayAsync(GatewayConfig.Sha256(_server));
        var before = _mainHits;
        foreach (var path in new[] { "/signin", "/api/auth/login", "/api/admin/health", "/api/setup/status", "/", "/api/q/../admin" })
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/api/auth/login", new StringContent("{}"))).StatusCode);
        Assert.Equal(before, _mainHits);
    }

    [Fact]
    public async Task A_main_server_with_another_certificate_is_refused()
    {
        var (_, http) = await GatewayAsync(new string('0', 64));
        var before = _mainHits;
        var res = await http.GetAsync("/api/my/tok/open");
        Assert.Equal(HttpStatusCode.BadGateway, res.StatusCode);
        Assert.Equal(before, _mainHits);
    }

    private sealed class FakeClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task When_the_main_server_is_down_the_gateway_switches_to_the_standby_and_back()
    {
        // A port nothing listens on stands in for a main server that has stopped.
        var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); var deadPort = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        var dead = new Uri($"https://127.0.0.1:{deadPort}/");
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        Forwarder? fwd = null;
        var (_, http) = await GatewayAsync(GatewayConfig.Sha256(_server), dead, [new GatewayServer(_mainUri)], clock, f => fwd = f);
        var before = _mainHits;
        var res = await http.GetAsync("/api/my/tok/open");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode); // tried the main server, then the standby, in one request
        Assert.Equal(before + 1, _mainHits);
        Assert.Equal(_mainUri.Authority, fwd!.Current.Authority);
        // While the main server is marked down, requests with a body go straight to the standby.
        Assert.Equal("body:answers", await (await http.PostAsync("/api/q/tok123/submit", new StringContent("answers"))).Content.ReadAsStringAsync());
        // After 30 seconds the main server is tried first again (still down here, so the standby answers again).
        clock.Now += Forwarder.DownFor + TimeSpan.FromSeconds(1);
        Assert.Equal(dead.Authority, fwd.Current.Authority);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/my/tok/open")).StatusCode);
        Assert.Equal(_mainUri.Authority, fwd.Current.Authority);

        var bad = new GatewayConfig { MainServer = _mainUri, MainServerSha256 = new string('0', 64), ClientCertificateThumbprint = _client.Thumbprint, StandbyServers = [new(new Uri("http://x/")), new(_mainUri, "12")] };
        Assert.Contains("Each standby server must be an https:// address.", bad.Validate());
        Assert.Contains("A standby server's Sha256 must be a 64-character SHA-256 thumbprint.", bad.Validate());
    }
}
