using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Setup;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BrightPAS.Web.Tests;

/// <summary>0.48.0 (ADR 0065): single sign-on with any OpenID Connect provider, audit copy to a SIEM, data residency register.</summary>
public class GovernmentReadyWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";
    private const string Issuer = "https://idp.test";
    private static readonly RSA Key = RSA.Create(2048);

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<BrightPAS.Identity.PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new BrightPAS.Identity.PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, role);
            }
        }
        var c = factory.NewClient();
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var done = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", done.GetProperty("next").GetString());
        return c;
    }

    /// <summary>Plays an OpenID Connect provider (Okta, Keycloak…): discovery, keys and a token endpoint that returns an ID token made here.</summary>
    private sealed class FakeIdp : HttpMessageHandler
    {
        public string? Nonce { get; set; }
        public bool EmailVerified { get; set; } = true;
        public bool BadSignature { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var url = r.RequestUri!.ToString();
            object body;
            if (url == Issuer + "/.well-known/openid-configuration")
                body = new { issuer = Issuer, jwks_uri = Issuer + "/keys", authorization_endpoint = Issuer + "/authorize", token_endpoint = Issuer + "/token" };
            else if (url == Issuer + "/keys")
            {
                var p = Key.ExportParameters(false);
                body = new { keys = new[] { new { kty = "RSA", use = "sig", kid = "k1", n = Base64UrlEncoder.Encode(p.Modulus), e = Base64UrlEncoder.Encode(p.Exponent) } } };
            }
            else if (url == Issuer + "/token")
            {
                var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
                {
                    Issuer = Issuer,
                    Audience = "brightpas",
                    Expires = DateTime.UtcNow.AddMinutes(10),
                    Claims = new Dictionary<string, object> { ["sub"] = "u-42", ["nonce"] = Nonce ?? "", ["email"] = "sso.nurse@hospital.example", ["email_verified"] = EmailVerified, ["amr"] = new[] { "pwd", "otp" } },
                    SigningCredentials = new SigningCredentials(new RsaSecurityKey(BadSignature ? RSA.Create(2048) : Key) { KeyId = "k1" }, SecurityAlgorithms.RsaSha256),
                });
                body = new { id_token = token };
            }
            else return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
        }
    }

    private static readonly FakeIdp Idp = new();
    private static readonly object Gate = new();
    private static bool _wired;

    private async Task<OidcSignInService> SsoAsync(AsyncServiceScope scope)
    {
        lock (Gate)
            if (!_wired)
            {
                var cache = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitorCache<Microsoft.Extensions.Http.HttpClientFactoryOptions>>();
                var options = new Microsoft.Extensions.Http.HttpClientFactoryOptions();
                options.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = Idp);
                cache.TryRemove(OidcSignInService.HttpClientName);
                cache.TryAdd(OidcSignInService.HttpClientName, options);
                _wired = true;
            }
        var svc = scope.ServiceProvider.GetRequiredService<OidcSignInService>();
        Assert.Empty(await svc.SaveAsync(new(true, "Sign in with Okta", Issuer, "brightpas", "idp-s3cret", "https://pas.hospital.example", true, "groups"), "admin"));
        return svc;
    }

    private static (string State, string Nonce) FromStart(string url)
    {
        Assert.StartsWith(Issuer + "/authorize", url, StringComparison.Ordinal);
        var q = QueryHelpers.ParseQuery(new Uri(url).Query);
        Assert.Equal("S256", q["code_challenge_method"].ToString());
        Assert.Equal("https://pas.hospital.example/api/auth/oidc/callback", q["redirect_uri"].ToString());
        Assert.Equal("openid profile email groups", q["scope"].ToString());
        return (q["state"].ToString(), q["nonce"].ToString());
    }

    [SqlServerFact]
    public async Task Single_sign_on_settings_are_checked_and_the_secret_is_kept_encrypted()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = await SsoAsync(scope);
        var errors = await svc.SaveAsync(new(true, "", "http://idp.test", "", null, "https://pas.example/sub", false, "bad;scope"), "admin");
        Assert.Equal(5, errors.Count); // button, https issuer, client id, public address, scopes (secret already saved)
        var shown = await svc.GetAsync();
        Assert.True(shown.HasSecret);
        Assert.DoesNotContain("idp-s3cret", JsonSerializer.Serialize(shown), StringComparison.Ordinal);
        Assert.NotEqual("idp-s3cret", await scope.ServiceProvider.GetRequiredService<SettingsService>().GetAsync(OidcSignInService.SecretKey));
    }

    [SqlServerFact]
    public async Task A_good_sign_in_is_accepted_once_and_forged_replayed_or_unverified_ones_are_not_trusted()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = await SsoAsync(scope);
        Idp.BadSignature = false; Idp.EmailVerified = true;

        var (state, nonce) = FromStart((await svc.StartAsync())!);
        Idp.Nonce = nonce;
        var (who, error) = await svc.CompleteAsync("c1", state);
        Assert.Null(error);
        Assert.Equal($"{Issuer}|u-42", who!.Key);
        Assert.Equal("sso.nurse@hospital.example", who.Email);
        Assert.True(who.MfaDone);
        Assert.Null((await svc.CompleteAsync("c1", state)).Who); // state is single-use

        (state, _) = FromStart((await svc.StartAsync())!);
        Idp.Nonce = "not-ours";
        Assert.Null((await svc.CompleteAsync("c2", state)).Who);

        (state, nonce) = FromStart((await svc.StartAsync())!);
        Idp.Nonce = nonce; Idp.BadSignature = true;
        Assert.Null((await svc.CompleteAsync("c3", state)).Who);
        Idp.BadSignature = false;

        (state, nonce) = FromStart((await svc.StartAsync())!);
        Idp.Nonce = nonce; Idp.EmailVerified = false;
        var (unverified, _) = await svc.CompleteAsync("c4", state);
        Assert.NotEqual("sso.nurse@hospital.example", unverified!.Email); // never link on an address the provider has not verified
        Idp.EmailVerified = true;

        var info = await (await factory.NewClient().GetAsync("/api/auth/oidc/info")).Json();
        Assert.True(info.GetProperty("enabled").GetBoolean());
        Assert.Equal("Sign in with Okta", info.GetProperty("button").GetString());
    }

    [SqlServerFact]
    public async Task Audit_events_are_copied_to_a_folder_once_each_without_names()
    {
        var folder = Path.Combine(Path.GetTempPath(), "brightpas-siem-" + Guid.NewGuid().ToString("N"));
        try
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var fwd = scope.ServiceProvider.GetRequiredService<AuditForwarder>();
            Assert.NotEmpty(await fwd.SaveAsync(new("file", "relative\\path", null, 0, true), "admin"));
            Assert.Empty(await fwd.SaveAsync(new("file", folder, null, 6514, true), "admin"));
            var audit = scope.ServiceProvider.GetRequiredService<AuditWriter>();
            var marker = "siem-" + Guid.NewGuid().ToString("N")[..8];
            await audit.WriteAsync("user-1", "View", "Patient", marker, reason: "Care");
            var sent = 0;
            while (true) { var n = await fwd.RunOnceAsync(); sent += n; if (n < AuditForwarder.Batch) break; }
            Assert.True(sent >= 1);
            var text = string.Concat(Directory.GetFiles(folder, "brightpas-audit-*.jsonl").Select(File.ReadAllText));
            Assert.Contains(marker, text, StringComparison.Ordinal);
            Assert.Single(text.Split('\n'), l => l.Contains(marker, StringComparison.Ordinal));
            var line = JsonDocument.Parse(text.Split('\n').First(l => l.Contains(marker, StringComparison.Ordinal))).RootElement;
            Assert.Equal("BrightPAS", line.GetProperty("product").GetString());
            Assert.False(string.IsNullOrEmpty(line.GetProperty("hash").GetString()));
        }
        finally
        {
            await using var scope = factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AuditForwarder>().SaveAsync(new("off", null, null, 6514, true), "admin");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Syslog_messages_are_rfc5424_and_carry_no_free_text_fields()
    {
        var e = new AuditEvent { Sequence = 7, OccurredAt = DateTimeOffset.Parse("2026-12-07T01:02:03Z", System.Globalization.CultureInfo.InvariantCulture), UserId = "u1", Action = "BreakGlass", EntityType = "Patient", EntityId = "p1", Hash = "abc", PreviousHash = "000" };
        var s = AuditForwarder.Syslog(e, "PAS SERVER");
        Assert.StartsWith("<108>1 2026-12-07T01:02:03.000Z PASSERVER BrightPAS - BreakGlass - {", s, StringComparison.Ordinal); // facility 13, warning
        Assert.Contains("\"seq\":7", s, StringComparison.Ordinal);
    }

    [SqlServerFact]
    public async Task Audit_events_reach_a_syslog_server_with_octet_counting()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        try
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var fwd = scope.ServiceProvider.GetRequiredService<AuditForwarder>();
            Assert.Empty(await fwd.SaveAsync(new("syslog", null, "127.0.0.1", port, false), "admin"));
            var marker = "sys-" + Guid.NewGuid().ToString("N")[..8];
            await scope.ServiceProvider.GetRequiredService<AuditWriter>().WriteAsync("user-2", "View", "Patient", marker);
            var accept = Task.Run(async () =>
            {
                var sb = new StringBuilder();
                while (!sb.ToString().Contains(marker, StringComparison.Ordinal))
                {
                    using var c = await listener.AcceptTcpClientAsync();
                    using var r = new StreamReader(c.GetStream(), Encoding.UTF8);
                    sb.Append(await r.ReadToEndAsync());
                }
                return sb.ToString();
            });
            for (var i = 0; i < 20 && !accept.IsCompleted; i++) await fwd.RunOnceAsync();
            var got = await accept.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Matches(@"^\d+ <\d+>1 ", got);
            Assert.Contains(marker, got, StringComparison.Ordinal);
        }
        finally
        {
            listener.Stop();
            await using var scope = factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AuditForwarder>().SaveAsync(new("off", null, null, 6514, true), "admin");
        }
    }

    [SqlServerFact]
    public async Task Data_residency_lists_outside_connections_and_only_administrators_change_it()
    {
        using var admin = await SignInAsync("residency.admin", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        using var nurse = await SignInAsync("residency.nurse", BrightPAS.Identity.DefaultRoles.Nurse);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/admin/residency")).StatusCode);
        var s = await (await admin.GetAsync("/api/admin/residency")).Json();
        Assert.False(s.GetProperty("strict").GetBoolean());
        Assert.Contains(s.GetProperty("connections").EnumerateArray(), c => c.GetProperty("name").GetString()!.StartsWith("Database", StringComparison.Ordinal));
        Assert.False(BrightPAS.Core.DataResidency.Strict);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/admin/residency", new { strict = true })).StatusCode);
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/residency", new { strict = true })).StatusCode);
            Assert.True((await (await admin.GetAsync("/api/admin/residency")).Json()).GetProperty("strict").GetBoolean());
            Assert.True(BrightPAS.Core.DataResidency.Strict);
        }
        finally { await admin.PutAsJsonAsync("/api/admin/residency", new { strict = false }); }
        Assert.False(BrightPAS.Core.DataResidency.Strict);
    }

    [Fact]
    public void Strict_residency_refuses_cloud_services()
    {
        Assert.Contains("country", BrightPAS.Core.DataResidency.Refused, StringComparison.OrdinalIgnoreCase);
    }
}
