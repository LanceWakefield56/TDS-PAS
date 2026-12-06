using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Modules.Theatre;
using BrightPAS.Web.Api;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BrightPAS.Web.Tests;

/// <summary>0.40.0 (ADR 0057): patient detail on lists by role, access from outside, Microsoft 365 sign-in, no calendar feeds.</summary>
public class ListPrivacyTests
{
    private static readonly Guid Surgeon = Guid.NewGuid(), Anaesthetist = Guid.NewGuid();

    private static BookingView Booking() => new(Guid.NewGuid(), Guid.NewGuid(), "EXAMPLE, Jane Mary", "ZZZ0016", "MRN123", new DateOnly(1970, 5, 1), 1, "Laparoscopic hysterectomy",
        "NotApplicable", 120, "General", "Booked", null, "Lives alone – daughter Sarah to collect", new(8, 0), new(10, 0), false, "Insurer", "$300 shortfall", ["consent"], true,
        null, null, "Lap set", null, null, null, "021 555 0101");

    private static SessionView Session(params BookingView[] b) => new(Guid.NewGuid(), Guid.NewGuid(), "Theatre 1", new DateOnly(2026, 12, 3), new(8, 0), new(16, 0), "Surgical",
        Surgeon, "Dr A Surgeon", Anaesthetist, "Dr B Gas", null, false, 120, 480, false, b);

    [Theory]
    [InlineData("EXAMPLE, Jane Mary", "J. E.")]
    [InlineData("Jane Mary Example", "J. E.")]
    [InlineData("Cher", "C.")]
    [InlineData("O'BRIEN, Mary-Jane", "M. O.")]
    [InlineData("", "?")]
    public void Initials(string name, string expected) => Assert.Equal(expected, ListPrivacy.Initials(name));

    [Fact]
    public void Nhi_is_masked_to_the_last_three_characters()
    {
        Assert.Equal("···016", ListPrivacy.MaskNhi("ZZZ0016"));
        Assert.Null(ListPrivacy.MaskNhi(null));
        Assert.Equal("···", ListPrivacy.MaskNhi("AB"));
    }

    [Fact]
    public void Without_the_details_permission_lists_show_initials_and_nothing_identifying()
    {
        var b = ListPrivacy.Fixed(full: false, office: false).Apply(Session(Booking())).Bookings.Single();
        Assert.Equal("J. E.", b.PatientName);
        Assert.Equal("···016", b.Nhi);
        Assert.Equal("", b.Mrn);
        Assert.Equal(default, b.DateOfBirth);
        Assert.Null(b.Notes);
        Assert.Null(b.Phone);
        Assert.Equal("", b.Payment);
        Assert.Null(b.DepositNote);
        Assert.False(b.BilledExternally);
        Assert.Equal("Laparoscopic hysterectomy", b.Procedure); // what is happening stays – CSSD and theatre staff need it
        Assert.Equal("Lap set", b.TraysNeeded);
    }

    [Fact]
    public void The_lists_own_surgeon_or_anaesthetist_sees_it_in_full_but_office_fields_need_booking_permission()
    {
        var mine = ListPrivacy.Fixed(full: false, office: false, Anaesthetist).Apply(Session(Booking())).Bookings.Single();
        Assert.Equal("EXAMPLE, Jane Mary", mine.PatientName);
        Assert.Equal("ZZZ0016", mine.Nhi);
        Assert.NotNull(mine.Notes);
        Assert.Null(mine.Phone); // phone, payment and deposit are office fields
        var office = ListPrivacy.Fixed(full: true, office: true).Apply(Session(Booking())).Bookings.Single();
        Assert.Equal("021 555 0101", office.Phone);
        Assert.Equal("Insurer", office.Payment);
    }

    [Fact]
    public void Appointments_follow_the_same_rule()
    {
        var clinician = Guid.NewGuid();
        var a = new AppointmentView(Guid.NewGuid(), Guid.NewGuid(), "EXAMPLE, Jane", "ZZZ0016", "MRN1", new DateOnly(2026, 12, 3), new(9, 0), new(9, 15), 15, "Consultation",
            clinician, "Dr C", "Clinic 1", false, false, "Booked", null, "Bring scans");
        var hidden = ListPrivacy.Fixed(false, false).Apply(a);
        Assert.Equal("J. E.", hidden.PatientName);
        Assert.Null(hidden.Notes);
        Assert.Equal("EXAMPLE, Jane", ListPrivacy.Fixed(false, false, clinician).Apply(a).PatientName);
    }
}

public class RemoteAccessTests
{
    private static RemoteAccessService Service() => new(new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), NullLogger<RemoteAccessService>.Instance);

    [Fact]
    public void The_real_address_header_is_believed_only_from_a_trusted_proxy()
    {
        var s = Service();
        string? Header(string h) => h == "CF-Connecting-IP" ? "203.0.113.9" : null;
        Assert.Equal(IPAddress.Parse("203.0.113.9"), s.ClientAddress(IPAddress.Loopback, Header)); // Cloudflare Tunnel on this server
        Assert.Equal(IPAddress.Parse("198.51.100.4"), s.ClientAddress(IPAddress.Parse("198.51.100.4"), Header)); // forged header from outside: ignored
        Assert.Equal(IPAddress.Parse("192.168.1.20"), s.ClientAddress(IPAddress.Parse("::ffff:192.168.1.20"), _ => null));
    }

    [Fact]
    public void Private_networks_count_as_inside_by_default()
    {
        var s = Service();
        Assert.True(s.IsInternal(IPAddress.Parse("192.168.1.20")));
        Assert.True(s.IsInternal(IPAddress.Parse("10.4.5.6")));
        Assert.False(s.IsInternal(IPAddress.Parse("203.0.113.9")));
        Assert.True(s.IsInternal(null)); // in-process hosts
    }

    [Fact]
    public async Task From_outside_admin_areas_are_refused_but_patient_links_and_clinical_screens_work()
    {
        var s = Service();
        async Task<int> Call(string path, string ip)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Path = path;
            ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip);
            ctx.Response.Body = new MemoryStream();
            var reached = false;
            await s.InvokeAsync(ctx, () => { reached = true; return Task.CompletedTask; });
            return reached ? 200 : ctx.Response.StatusCode;
        }
        Assert.Equal(403, await Call("/api/admin/users", "203.0.113.9"));
        Assert.Equal(403, await Call("/api/messaging/interfaces", "203.0.113.9"));
        Assert.Equal(403, await Call("/api/payments/settings", "203.0.113.9"));
        Assert.Equal(200, await Call("/api/pay/abc", "203.0.113.9")); // patient payment link
        Assert.Equal(200, await Call("/api/q/abc", "203.0.113.9")); // patient questionnaire
        Assert.Equal(200, await Call("/api/theatre/myday", "203.0.113.9"));
        Assert.Equal(200, await Call("/api/admin/users", "192.168.1.20")); // on site
    }

    [Fact]
    public void Settings_are_checked()
    {
        Assert.Empty(RemoteAccessService.Validate(new(["192.168.0.0/16"], ["127.0.0.1/32"], "CF-Connecting-IP", ["admin"])));
        var bad = RemoteAccessService.Validate(new(["192.168.0.0/33", "nonsense"], [], "Bad Header!", ["nope"]));
        Assert.Equal(4, bad.Count);
    }
}

/// <summary>Microsoft 365 sign-in against a stand-in for Microsoft's sign-in service (no outside calls).</summary>
public class MicrosoftSignInTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Client = "66666666-7777-8888-9999-000000000000";
    private static readonly RSA Key = RSA.Create(2048);

    /// <summary>Plays Microsoft: discovery document, signing keys and the token endpoint (which returns an ID token made here).</summary>
    private sealed class FakeMicrosoft : HttpMessageHandler
    {
        public string? Nonce { get; set; }
        public string? Oid { get; set; } = "oid-1";
        public string Email { get; set; } = "jane.nurse@tds.example";
        public string[] Amr { get; set; } = ["pwd", "mfa"];
        public bool BadSignature { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var url = r.RequestUri!.ToString();
            object body;
            if (url.EndsWith("/.well-known/openid-configuration", StringComparison.Ordinal))
                body = new { issuer = $"https://login.microsoftonline.com/{Tenant}/v2.0", jwks_uri = "https://login.test/keys", authorization_endpoint = "https://login.test/authorize", token_endpoint = "https://login.test/token" };
            else if (url == "https://login.test/keys")
            {
                var p = Key.ExportParameters(false);
                body = new { keys = new[] { new { kty = "RSA", use = "sig", kid = "k1", n = Base64UrlEncoder.Encode(p.Modulus), e = Base64UrlEncoder.Encode(p.Exponent) } } };
            }
            else if (url.EndsWith("/oauth2/v2.0/token", StringComparison.Ordinal))
            {
                var signer = BadSignature ? RSA.Create(2048) : Key;
                var claims = new Dictionary<string, object> { ["nonce"] = Nonce ?? "", ["email"] = Email, ["name"] = "Jane Nurse", ["amr"] = Amr, ["tid"] = Tenant };
                if (Oid is not null) claims["oid"] = Oid;
                var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
                {
                    Issuer = $"https://login.microsoftonline.com/{Tenant}/v2.0",
                    Audience = Client,
                    Claims = claims,
                    Expires = DateTime.UtcNow.AddMinutes(10),
                    SigningCredentials = new SigningCredentials(new RsaSecurityKey(signer) { KeyId = "k1" }, SecurityAlgorithms.RsaSha256),
                });
                body = new { id_token = token };
            }
            else return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
        }
    }

    // One stand-in for the whole class: the app's HTTP client for Microsoft is pointed at it once (no second web host, which would
    // disturb other test classes sharing static library set-up).
    private static readonly FakeMicrosoft Ms = new();
    private static readonly object Gate = new();
    private static bool _wired;

    private async Task<(PasWebFactory App, FakeMicrosoft Ms)> AppAsync(bool trustMfa)
    {
        MicrosoftSignInService.Authority = "https://login.test";
        lock (Gate)
            if (!_wired)
            {
                var cache = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitorCache<Microsoft.Extensions.Http.HttpClientFactoryOptions>>();
                var options = new Microsoft.Extensions.Http.HttpClientFactoryOptions();
                options.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = Ms);
                cache.TryRemove(MicrosoftSignInService.HttpClientName);
                cache.TryAdd(MicrosoftSignInService.HttpClientName, options);
                _wired = true;
            }
        Ms.BadSignature = false; Ms.Oid = "oid-1"; Ms.Email = "jane.nurse@tds.example"; Ms.Amr = ["pwd", "mfa"];
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<MicrosoftSignInService>();
        Assert.Empty(await svc.SaveAsync(new(true, Tenant, Client, "s3cret", "https://pas.tds.example", trustMfa), "admin"));
        return (factory, Ms);
    }

    private static (string State, string Nonce) FromStart(string url)
    {
        var q = QueryHelpers.ParseQuery(new Uri(url).Query);
        Assert.Equal("S256", q["code_challenge_method"].ToString());
        Assert.Equal("https://pas.tds.example/api/auth/microsoft/callback", q["redirect_uri"].ToString());
        Assert.StartsWith($"https://login.test/{Tenant}/oauth2/v2.0/authorize", url, StringComparison.Ordinal);
        return (q["state"].ToString(), q["nonce"].ToString());
    }

    [SqlServerFact]
    public async Task Settings_are_checked_and_the_secret_is_never_returned()
    {
        var (app, _) = await AppAsync(trustMfa: false);
        await using var scope = app.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<MicrosoftSignInService>();
        var errors = await svc.SaveAsync(new(true, "not-a-guid", Client, null, "http://insecure.example", false), "admin");
        Assert.Equal(2, errors.Count); // tenant id and https address (the secret is already saved)
        var shown = await svc.GetAsync();
        Assert.True(shown.HasSecret);
        Assert.DoesNotContain("s3cret", JsonSerializer.Serialize(shown), StringComparison.Ordinal);
        var stored = await scope.ServiceProvider.GetRequiredService<SettingsService>().GetAsync(MicrosoftSignInService.SecretKey);
        Assert.NotEqual("s3cret", stored); // encrypted at rest
    }

    [SqlServerFact]
    public async Task A_good_microsoft_sign_in_is_accepted_once_and_a_forged_or_replayed_one_is_not()
    {
        var (app, ms) = await AppAsync(trustMfa: true);
        await using var scope = app.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<MicrosoftSignInService>();

        var (state, nonce) = FromStart((await svc.StartAsync())!);
        ms.Nonce = nonce;
        var (who, error) = await svc.CompleteAsync("code-1", state);
        Assert.Null(error);
        Assert.Equal($"{Tenant}:oid-1", who!.Key);
        Assert.True(who.MfaDone);
        Assert.Equal("jane.nurse@tds.example", who.Email);

        var (again, replay) = await svc.CompleteAsync("code-1", state); // the same state cannot be used twice
        Assert.Null(again);
        Assert.NotNull(replay);

        (state, nonce) = FromStart((await svc.StartAsync())!);
        ms.Nonce = "someone-elses-nonce";
        Assert.Null((await svc.CompleteAsync("code-2", state)).Who);

        (state, nonce) = FromStart((await svc.StartAsync())!);
        ms.Nonce = nonce; ms.BadSignature = true;
        Assert.Null((await svc.CompleteAsync("code-3", state)).Who);
        ms.BadSignature = false;

        Assert.Null((await svc.CompleteAsync("code-4", "made-up-state")).Who);
    }

    [SqlServerFact]
    public async Task The_callback_links_by_email_asks_for_the_brightpas_code_and_never_creates_accounts()
    {
        var (app, ms) = await AppAsync(trustMfa: false);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync("jane.nurse") is null)
            {
                var u = new PasUser { UserName = "jane.nurse", DisplayName = "Jane Nurse", Email = "Jane.Nurse@tds.example" };
                Assert.True((await users.CreateAsync(u, "correct horse battery staple")).Succeeded);
                await users.AddToRoleAsync(u, DefaultRoles.Nurse);
            }
        }
        using var c = app.NewClient();
        Assert.True((await (await c.GetAsync("/api/auth/microsoft/info")).Json()).GetProperty("enabled").GetBoolean());

        async Task<string> SignIn(string email, string oid)
        {
            var start = await c.GetAsync("/api/auth/microsoft/start");
            Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
            var (state, nonce) = FromStart(start.Headers.Location!.ToString());
            ms.Nonce = nonce; ms.Email = email; ms.Oid = oid;
            var back = await c.GetAsync($"/api/auth/microsoft/callback?code=abc&state={Uri.EscapeDataString(state)}");
            Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
            return back.Headers.Location!.ToString();
        }

        Assert.Equal("/signin?ms=noaccount", await SignIn("stranger@elsewhere.example", "oid-stranger"));
        Assert.Equal("/signin?step=enrol", await SignIn("jane.nurse@tds.example", "oid-jane")); // linked; BrightPAS code still needed
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            Assert.Equal("jane.nurse", (await users.FindByLoginAsync(MicrosoftSignInService.Provider, $"{Tenant}:oid-jane"))?.UserName);
            Assert.Null(await users.FindByEmailAsync("stranger@elsewhere.example"));
        }
        // Once linked, the Microsoft account finds the BrightPAS account even if the email changes.
        Assert.Equal("/signin?step=enrol", await SignIn("jane.renamed@tds.example", "oid-jane"));
    }
}
