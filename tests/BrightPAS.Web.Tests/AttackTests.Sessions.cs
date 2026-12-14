using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Identity;
using BrightPAS.Modules.Ed;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Web.Tests;

/// <summary>0.78.0: the attack robot's sign-in, session, flood and other-hospital attacks.</summary>
public partial class AttackTests
{
    [SqlServerFact]
    public async Task Password_guessing_locks_the_account_and_sprays_are_throttled()
    {
        await LicenceEverythingAsync();
        using var guesser = await SignInAsync("atk.victim", DefaultRoles.Nurse);
        // Five wrong passwords lock the account – after that even the right password is refused.
        using var c = Client();
        for (var i = 0; i < 5; i++)
            Assert.Contains((await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "atk.victim", password = "wrong password " + i })).Json()).GetProperty("next").GetString(), (string[])(i < 4 ? ["failed"] : ["failed", "locked"]));
        var right = await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "atk.victim", password = Pw })).Json();
        Assert.Equal("locked", right.GetProperty("next").GetString());
        // Unknown and real names answer the same way (no account guessing).
        var ghost = await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "no.such.person", password = "x" })).Json();
        Assert.Equal("failed", ghost.GetProperty("next").GetString());
        // One address spraying one password across many accounts is slowed to a stop.
        using var spray = Client("10.99.0.1");
        var limited = false;
        for (var i = 0; i < 40 && !limited; i++)
            limited = (await spray.PostAsJsonAsync("/api/auth/login", new { userName = $"user{i}", password = "Summer2026!" })).StatusCode == HttpStatusCode.TooManyRequests;
        Assert.True(limited, "40 sign-in attempts in a row from one address were not throttled.");
    }

    [SqlServerFact]
    public async Task Session_cookie_is_locked_down_and_dies_at_sign_out()
    {
        await LicenceEverythingAsync();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync("atk.cookie") is null)
            {
                var u = new PasUser { UserName = "atk.cookie", DisplayName = "atk.cookie" };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, DefaultRoles.Nurse);
            }
        }
        // Raw client (no cookie jar) so the Set-Cookie header and its flags can be read and replayed by hand.
        using var raw = factory.Server.CreateClient();
        raw.BaseAddress = new Uri("https://localhost");
        raw.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
        var login = await raw.PostAsJsonAsync("/api/auth/login", new { userName = "atk.cookie", password = Pw });
        var pending = Cookie(login, "__Host-brightpas-pending");
        Assert.NotNull(pending);
        using var r1 = new HttpRequestMessage(HttpMethod.Post, "/api/auth/enrol/begin") { Content = JsonContent.Create(new { }) };
        r1.Headers.Add("Cookie", pending!.Split(';')[0]);
        var begin = await (await raw.SendAsync(r1)).Json();
        using var r2 = new HttpRequestMessage(HttpMethod.Post, "/api/auth/enrol/complete") { Content = JsonContent.Create(new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) }) };
        r2.Headers.Add("Cookie", pending.Split(';')[0]);
        var done = await raw.SendAsync(r2);
        var session = Cookie(done, "__Host-brightpas");
        Assert.NotNull(session);
        var flags = session!.ToLowerInvariant();
        Assert.Contains("secure", flags);
        Assert.Contains("httponly", flags);
        Assert.Contains("samesite=strict", flags);
        Assert.Contains("path=/", flags);
        Assert.DoesNotContain("domain=", flags);

        // The password step alone gives no access.
        using (var half = new HttpRequestMessage(HttpMethod.Get, "/api/me")) { half.Headers.Add("Cookie", pending.Split(';')[0]); Assert.Equal(HttpStatusCode.Unauthorized, (await raw.SendAsync(half)).StatusCode); }
        // The session works, then sign out: a stolen copy of the cookie is dead.
        // Every piece of the session cookie (large cookies are split into chunks).
        var stolen = string.Join("; ", done.Headers.GetValues("Set-Cookie").Select(x => x.Split(';')[0]).Where(x => x.StartsWith("__Host-brightpas", StringComparison.Ordinal) && !x.StartsWith("__Host-brightpas-pending", StringComparison.Ordinal) && !x.EndsWith('=')));
        using (var a = new HttpRequestMessage(HttpMethod.Get, "/api/me")) { a.Headers.Add("Cookie", stolen); Assert.Equal(HttpStatusCode.OK, (await raw.SendAsync(a)).StatusCode); }
        using (var o = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout") { Content = JsonContent.Create(new { }) }) { o.Headers.Add("Cookie", stolen); Assert.Equal(HttpStatusCode.OK, (await raw.SendAsync(o)).StatusCode); }
        using (var b = new HttpRequestMessage(HttpMethod.Get, "/api/me")) { b.Headers.Add("Cookie", stolen); Assert.Equal(HttpStatusCode.Unauthorized, (await raw.SendAsync(b)).StatusCode); }
        // A forged or tampered cookie is refused.
        using (var f = new HttpRequestMessage(HttpMethod.Get, "/api/me")) { f.Headers.Add("Cookie", "__Host-brightpas=" + new string('A', 400)); Assert.Equal(HttpStatusCode.Unauthorized, (await raw.SendAsync(f)).StatusCode); }
    }

    private static string? Cookie(HttpResponseMessage r, string name) =>
        r.Headers.TryGetValues("Set-Cookie", out var all) ? all.LastOrDefault(c => c.StartsWith(name + "=", StringComparison.Ordinal) && !c.StartsWith(name + "=;", StringComparison.Ordinal)) : null;

    [SqlServerFact]
    public async Task Pages_carry_strict_security_headers_and_ignore_tricks()
    {
        using var c = Client();
        foreach (var url in new[] { "/", "/api/setup/status", "/health" })
        {
            var r = await c.GetAsync(url);
            Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
            Assert.Contains("frame-ancestors 'none'", r.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
            Assert.DoesNotContain("unsafe-inline", r.Headers.GetValues("Content-Security-Policy").Single().Split("style-src")[0], StringComparison.Ordinal);
            Assert.StartsWith("max-age=", r.Headers.GetValues("Strict-Transport-Security").Single(), StringComparison.Ordinal);
            Assert.False(r.Headers.Contains("Server") && r.Headers.GetValues("Server").Any(v => v.Contains("Kestrel", StringComparison.Ordinal)));
            Assert.False(r.Headers.Contains("X-Powered-By"));
        }
        // A forged Host header must not end up in links or redirects (password-reset poisoning, cache poisoning).
        using (var h = new HttpRequestMessage(HttpMethod.Get, "/")) { h.Headers.Host = "evil.example"; var r = await c.SendAsync(h); Assert.DoesNotContain("evil.example", (r.Headers.Location?.ToString() ?? "") + await r.Content.ReadAsStringAsync(), StringComparison.Ordinal); }
        // Debug verbs are refused.
        foreach (var verb in new[] { "TRACE", "TRACK", "DEBUG" })
            Assert.NotEqual(HttpStatusCode.OK, (await c.SendAsync(new HttpRequestMessage(new HttpMethod(verb), "/api/me"))).StatusCode);
        // "Method override" headers do not turn a read into a delete.
        using (var o = new HttpRequestMessage(HttpMethod.Get, "/api/me")) { o.Headers.Add("X-HTTP-Method-Override", "DELETE"); Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(o)).StatusCode); }
        // Secrets and source files are never served.
        foreach (var f in new[] { "/appsettings.json", "/appsettings.Production.json", "/web.config", "/BrightPAS.Web.dll", "/.git/config", "/assets/index.js.map", "/../appsettings.json", "/%2e%2e/appsettings.json" })
        {
            var r = await c.GetAsync(f);
            var body = await r.Content.ReadAsStringAsync();
            Assert.False(body.Contains("ConnectionStrings", StringComparison.Ordinal) || body.Contains("\"sources\"", StringComparison.Ordinal) || body.StartsWith("MZ", StringComparison.Ordinal), $"{f} gave away a file");
        }
    }

    [SqlServerFact]
    public async Task A_flood_of_requests_is_slowed_to_a_stop()
    {
        using var flood = factory.WithWebHostBuilder(b => b.UseSetting("Security:ApiRequestsPerMinute", "40"));
        using var c = flood.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 60; i++) codes.Add((await c.GetAsync("/api/setup/status")).StatusCode);
        Assert.Contains(HttpStatusCode.TooManyRequests, codes);
        Assert.True(codes.Take(30).All(x => x != HttpStatusCode.TooManyRequests), "Normal use was throttled too early.");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/health")).StatusCode); // the health check (and the screens) keep working
    }

    [SqlServerFact]
    public async Task One_hospital_cannot_see_another_hospitals_patients()
    {
        await LicenceEverythingAsync();
        using var admin = await SignInAsync("atk.hadmin", DefaultRoles.SystemAdministrator);
        var other = await admin.PostAsJsonAsync("/api/admin/hospitals", new { name = "Attack test hospital", code = "ATK", timeZone = "Pacific/Auckland", currency = "NZD", isActive = true });
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
        var otherId = (await other.Json()).GetProperty("id").GetGuid();
        using var nurse = await SignInAsync("atk.hnurse", DefaultRoles.Nurse);
        Guid mainId, visitMain, visitOther, pMain;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sp = scope.ServiceProvider;
            var core = sp.GetRequiredService<PasDbContext>();
            mainId = (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstAsync(core.Sites, s => s.Id != otherId && s.IsActive)).Id;
            var pats = sp.GetRequiredService<PatientService>();
            pMain = (await pats.RegisterAsync(new PatientRegistration("Atkmain", "Ana", new DateOnly(1980, 1, 2), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
            var pOther = (await pats.RegisterAsync(new PatientRegistration("Atkother", "Ben", new DateOnly(1981, 2, 3), BirthSex.Male, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
            var ed = sp.GetRequiredService<EdService>();
            visitMain = (await ed.ArriveAsync(new ArriveInput(pMain, ArrivalMode.WalkIn, "Sore arm", mainId), "nurse")).Attendance!.Id;
            visitOther = (await ed.ArriveAsync(new ArriveInput(pOther, ArrivalMode.WalkIn, "Sore leg", otherId), "nurse")).Attendance!.Id;
        }
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/hospitals/staff", new { userName = "atk.hnurse", siteIds = new[] { otherId }, homeSiteId = otherId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/hospitals/separate", new { separate = true })).StatusCode);
        try
        {
            var board = await (await nurse.GetAsync("/api/ed/board")).Json();
            Assert.DoesNotContain(board.EnumerateArray(), r => r.GetProperty("patientId").GetGuid() == pMain);
            // Asking for the other hospital by name, or a record by its number, gets nothing.
            var asked = await (await nurse.GetAsync($"/api/ed/board?site={mainId}")).Json();
            Assert.DoesNotContain(asked.EnumerateArray(), r => r.GetProperty("patientId").GetGuid() == pMain);
            Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync($"/api/ed/{visitMain}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync($"/api/ed/{visitOther}")).StatusCode);
            var centre = await (await nurse.GetAsync($"/api/flow/centre?site={mainId}")).Content.ReadAsStringAsync();
            Assert.DoesNotContain(pMain.ToString(), centre, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Atkmain", centre, StringComparison.OrdinalIgnoreCase);
            // The nurse cannot move themselves to the other hospital or switch separation off.
            Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/admin/hospitals/staff", new { userName = "atk.hnurse", siteIds = new[] { mainId, otherId }, homeSiteId = otherId })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/admin/hospitals/separate", new { separate = false })).StatusCode);
        }
        finally
        {
            await admin.PutAsJsonAsync("/api/admin/hospitals/separate", new { separate = false });
        }
    }

    /// <summary>0.78.0: the Galactica Vault is out of the attacker's reach – the website has no address that leads to it and cannot read it.</summary>
    [SqlServerFact]
    public void The_website_has_no_way_into_the_Galactica_Vault()
    {
        var routes = Endpoints().Select(Route).Where(r => r.Contains("vault", StringComparison.OrdinalIgnoreCase) || r.Contains("gvault", StringComparison.OrdinalIgnoreCase) || r.Contains("capsule", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.True(routes.Count == 0, "Web addresses that could reach the vault: " + string.Join(", ", routes));
        // The web application does not even contain the vault code (it lives only in Setup, run by a scheduled task).
        Assert.Null(typeof(Program).Assembly.GetReferencedAssemblies().FirstOrDefault(a => a.Name?.Contains("Setup", StringComparison.OrdinalIgnoreCase) == true));
        Assert.DoesNotContain(AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name?.StartsWith("BrightPAS.Web", StringComparison.Ordinal) == true).SelectMany(a => a.GetTypes()), t => t.Name.Contains("GalacticaVault", StringComparison.Ordinal));
    }
}
