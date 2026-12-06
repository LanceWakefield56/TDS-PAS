using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BrightPAS.Shared;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace BrightPAS.Web.Tests;

/// <summary>0.42 (ADR 0059): the main server's gateway port and the patient address list checked against every real endpoint.</summary>
public class PatientGatewayWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private static X509Certificate2 Cert(string cn, DateTimeOffset? from = null, DateTimeOffset? to = null)
    {
        using var key = RSA.Create(2048);
        return new CertificateRequest($"CN={cn}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(from ?? DateTimeOffset.UtcNow.AddDays(-1), to ?? DateTimeOffset.UtcNow.AddYears(1));
    }

    private static readonly X509Certificate2 Gateway = Cert("gateway");
    private static readonly IPAddress GatewayIp = IPAddress.Parse("10.0.50.10");

    private static PatientGatewayService Service(bool enabled = true)
    {
        var s = new PatientGatewayService(null!, NullLogger<PatientGatewayService>.Instance);
        s.Use(enabled ? new PatientGatewaySettings(true, 8443, [GatewayIp], PatientGatewayService.Sha256Thumbprint(Gateway), null, null) : PatientGatewaySettings.Off);
        return s;
    }

    private static async Task<(HttpContext Ctx, bool NextCalled)> Send(PatientGatewayService svc, string path, IPAddress? from = null, X509Certificate2? cert = null, int port = 8443, string method = "GET")
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.Path = path;
        ctx.Connection.LocalPort = port;
        ctx.Connection.RemoteIpAddress = from ?? GatewayIp;
        ctx.Connection.ClientCertificate = cert;
        ctx.Request.Headers[PatientGateway.ClientIpHeader] = "203.0.113.9";
        ctx.Request.Headers.Cookie = "pas.auth=x";
        ctx.Response.Body = new MemoryStream();
        var called = false;
        await svc.InvokeAsync(ctx, () => { called = true; return Task.CompletedTask; });
        return (ctx, called);
    }

    [Fact]
    public async Task Gateway_port_answers_only_the_gateway_with_its_certificate_and_only_patient_addresses()
    {
        var svc = Service();
        var (ok, okNext) = await Send(svc, "/api/q/tok123/open", cert: Gateway);
        Assert.True(okNext);
        Assert.Equal(IPAddress.Parse("203.0.113.9"), ok.Connection.RemoteIpAddress);
        Assert.True(PatientGatewayService.ViaGateway(ok));
        Assert.False(ok.Request.Headers.ContainsKey("Cookie"));

        foreach (var (path, from, cert) in new (string, IPAddress?, X509Certificate2?)[]
        {
            ("/api/q/tok123/open", IPAddress.Parse("10.0.50.11"), Gateway), // another machine with the right certificate
            ("/api/q/tok123/open", GatewayIp, null),                       // no certificate
            ("/api/q/tok123/open", GatewayIp, Cert("someone else")),       // wrong certificate
            ("/api/q/tok123/open", GatewayIp, Cert("expired", DateTimeOffset.UtcNow.AddYears(-2), DateTimeOffset.UtcNow.AddDays(-1))),
            ("/api/auth/login", GatewayIp, Gateway),                        // staff address
            ("/signin", GatewayIp, Gateway),
            ("/api/admin/health", GatewayIp, Gateway),
        })
        {
            var (ctx, next) = await Send(svc, path, from, cert);
            Assert.False(next, $"{path} from {from} should be refused");
            Assert.Equal(StatusCodes.Status404NotFound, ctx.Response.StatusCode);
        }
    }

    [Fact]
    public async Task Link_test_answers_once_the_checks_pass_and_other_ports_are_untouched()
    {
        var (ping, next) = await Send(Service(), PatientGateway.PingPath, cert: Gateway);
        Assert.False(next);
        Assert.Equal(StatusCodes.Status200OK, ping.Response.StatusCode);
        Assert.Equal(StatusCodes.Status404NotFound, (await Send(Service(), PatientGateway.PingPath, cert: null)).Ctx.Response.StatusCode);

        var (staff, staffNext) = await Send(Service(), "/api/auth/login", IPAddress.Parse("192.168.1.20"), port: 443);
        Assert.True(staffNext); // the normal staff port is not the gateway's business
        Assert.False(PatientGatewayService.ViaGateway(staff));
        Assert.True((await Send(Service(enabled: false), "/api/admin/health", IPAddress.Parse("192.168.1.20"))).NextCalled); // single server: nothing changes
    }

    [Fact]
    public void Certificate_expiry_shows_on_system_health_60_days_ahead()
    {
        var now = new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);
        var s = new PatientGatewaySettings(true, 8443, [GatewayIp], "AB", now.AddDays(45), now.AddDays(400));
        var items = PatientGatewayService.Health(s, now).ToList();
        Assert.Equal("warn", items.Single(i => i.Name == "Gateway client certificate").Level);
        Assert.Equal("ok", items.Single(i => i.Name.StartsWith("Gateway link certificate", StringComparison.Ordinal)).Level);
        Assert.Equal("fail", PatientGatewayService.Health(s with { ClientCertExpires = now.AddDays(-1) }, now).Single(i => i.Name == "Gateway client certificate").Level);
        Assert.Equal("info", PatientGatewayService.Health(PatientGatewaySettings.Off, now).Single().Level);
    }

    [Fact]
    public void Patients_address_must_be_a_plain_https_address()
    {
        Assert.True(PatientLinks.Valid("https://patients.example.co.nz"));
        Assert.True(PatientLinks.Valid("https://patients.example.co.nz/"));
        Assert.False(PatientLinks.Valid("http://patients.example.co.nz"));
        Assert.False(PatientLinks.Valid("https://patients.example.co.nz/x?y=1"));
        Assert.False(PatientLinks.Valid(null));
    }

    private static string Sample(string route) =>
        System.Text.RegularExpressions.Regex.Replace(route, @"\{[^}]+\}", m => m.Value.Contains(":guid", StringComparison.Ordinal) ? Guid.NewGuid().ToString() : "tok123");

    /// <summary>Every endpoint the gateway would let through must be a reviewed public patient endpoint – nothing staff-facing passes.</summary>
    [SqlServerFact]
    public void Only_reviewed_public_patient_endpoints_pass_the_gateway()
    {
        using var _ = factory.CreateClient();
        var problems = new List<string>();
        var passing = 0;
        foreach (var e in factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var route = "/" + (e.RoutePattern.RawText ?? "").TrimStart('/');
            if (route.Contains("{*", StringComparison.Ordinal) || route.Contains("{**", StringComparison.Ordinal)) continue; // catch-alls (404 / app shell)
            var methods = e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"];
            foreach (var m in methods)
            {
                if (!PatientRoutes.IsAllowed(m, Sample(route))) continue;
                passing++;
                var reviewed = EndpointSecurityTests.PublicAllowList.Any(p => string.Equals(p.Route.TrimEnd('/'), route.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
                if (e.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is null || !reviewed)
                    problems.Add($"{m} {route} passes the gateway but is not a reviewed public patient endpoint.");
            }
        }
        Assert.True(passing > 20, $"Only {passing} patient endpoints found – the check is not seeing the app.");
        Assert.True(problems.Count == 0, string.Join("\n", problems));

        // And every reviewed patient endpoint does pass, so patients are not locked out.
        foreach (var p in EndpointSecurityTests.PublicAllowList.Where(p => PatientRoutes.ApiPrefixes.Any(a => p.Route.StartsWith(a, StringComparison.Ordinal) || p.Route == "/api/pay-notify/")))
            Assert.True(PatientRoutes.IsAllowed("POST", Sample(p.Route).TrimEnd('/') + (p.Route.EndsWith("{token}/", StringComparison.Ordinal) ? "/" : "")) || PatientRoutes.IsAllowed("GET", Sample(p.Route)), p.Route);
    }
}
