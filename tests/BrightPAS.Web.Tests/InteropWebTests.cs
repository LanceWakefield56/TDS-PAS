using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.75.0: record exchange, terminology and openEHR through the web API, and who may do what.</summary>
public class InteropWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new PasUser { UserName = userName, DisplayName = userName };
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

    private async Task LicenceAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<LicensingService>();
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        var text = LicenceCodec.Sign(new LicenceDocument
        {
            LicenceId = "BP-INTEROP-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = new DateOnly(2030, 1, 1),
            InstallationCode = svc.InstallationCode(await svc.StateAsync()),
            Modules = ["*"],
            GraceDays = 0,
        }, key);
        Assert.True((await svc.InstallAsync(text, "admin", null)).Ok);
    }

    [SqlServerFact]
    public async Task Interop_works_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        Guid pid;
        await using (var scope = factory.Services.CreateAsyncScope())
            pid = (await scope.ServiceProvider.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Interopweb", "Rangi", new DateOnly(1971, 7, 7), BirthSex.Male, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
        var nurse = await SignInAsync("ionurse", DefaultRoles.Nurse);
        var desk = await SignInAsync("iodesk", DefaultRoles.Reception);
        var it = await SignInAsync("ioit", DefaultRoles.IntegrationAdministrator);

        // Exchange: nurses share; reception can't; settings are integration admin only.
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.PostAsJsonAsync("/api/exchange/shares", new { patientId = pid, kind = "Summary" })).StatusCode);
        var share = await (await nurse.PostAsJsonAsync("/api/exchange/shares", new { patientId = pid, kind = "Summary" })).Json();
        var shareId = share.GetProperty("id").GetGuid();
        var dl = await nurse.PostAsJsonAsync($"/api/exchange/shares/{shareId}/download", new { export = new { protect = true, password = "Interop-test-pass-2026" } });
        Assert.Equal(HttpStatusCode.OK, dl.StatusCode);
        Assert.Equal("application/zip", dl.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/exchange/settings", new { network = "NzHie", enabled = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await it.PutAsJsonAsync("/api/exchange/settings", new { network = "NzHie", endpoint = "http://insecure", enabled = true })).StatusCode);
        var rcv = await (await desk.PostAsJsonAsync("/api/exchange/inbox", new { source = "GP", json = "{\"resourceType\":\"Bundle\",\"entry\":[{\"resource\":{\"resourceType\":\"Condition\",\"code\":{\"text\":\"Gout\"}}}]}", patientId = pid })).Json();
        Assert.Equal("Manual", rcv.GetProperty("matchedBy").GetString());
        Assert.Contains((await (await nurse.GetAsync("/api/exchange/inbox")).Json()).EnumerateArray(), r => r.GetProperty("item").GetProperty("summary").GetString() == "Problem: Gout");

        // Terminology: managers load codes; clinicians look up.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/terminology/systems", new { code = "WEB", name = "Web" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await it.PostAsJsonAsync("/api/terminology/systems", new { code = "WEBT", name = "Web test", isDemo = true })).StatusCode);
        var imp = await (await it.PostAsJsonAsync("/api/terminology/systems/WEBT/import", new { text = "W1,Web one\nW2,Web two,W1" })).Json();
        Assert.Equal(2, imp.GetProperty("added").GetInt32());
        var v = await (await nurse.GetAsync("/api/terminology/validate?system=WEBT&code=W2")).Json();
        Assert.True(v.GetProperty("valid").GetBoolean());
        Assert.Equal("W1", (await (await nurse.GetAsync("/api/terminology/lookup?system=WEBT&code=W2")).Json()).GetProperty("ancestors")[0].GetProperty("code").GetString());

        // openEHR: compose and download; nurses can't compose.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/openehr/compositions", new { patientId = pid, template = "BrightPAS Adverse Reaction List.v1" })).StatusCode);
        var c = await (await it.PostAsJsonAsync("/api/openehr/compositions", new { patientId = pid, template = "BrightPAS Adverse Reaction List.v1" })).Json();
        var cdl = await it.PostAsJsonAsync($"/api/openehr/compositions/{c.GetProperty("id").GetGuid()}/download", new { export = new { protect = true, password = "Interop-test-pass-2026" } });
        Assert.Equal("application/zip", cdl.Content.Headers.ContentType?.MediaType);
    }
}
