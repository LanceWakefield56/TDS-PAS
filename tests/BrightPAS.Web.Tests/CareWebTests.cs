using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.74.0: command centre, home care, end of life and pastoral care through the web API, and who may do what.</summary>
public class CareWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-CARE-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Care_works_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        Guid pid;
        await using (var scope = factory.Services.CreateAsyncScope())
            pid = (await scope.ServiceProvider.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Careweb", "Aroha", new DateOnly(1940, 2, 29), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
        var now = DateTimeOffset.UtcNow;
        var nurse = await SignInAsync("carenurse", DefaultRoles.Nurse);
        var doc = await SignInAsync("caredoc", DefaultRoles.Surgeon);
        var porter = await SignInAsync("careporter", DefaultRoles.SupportServices);
        var desk = await SignInAsync("caredesk", DefaultRoles.Reception);

        // Command centre: everyone with flow.view sees it; only flow.manage sets the level.
        var cc = await (await doc.GetAsync("/api/flow/centre")).Json();
        Assert.True(cc.GetProperty("hasBeds").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await doc.PostAsJsonAsync("/api/flow/level", new { level = "Busy", reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/flow/level", new { level = "Busy", reason = "Web test" })).StatusCode);
        Assert.Equal("Busy", (await (await desk.GetAsync("/api/flow/centre")).Json()).GetProperty("current").GetProperty("level").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await porter.GetAsync("/api/flow/centre")).StatusCode);

        // Home care.
        var en = await (await nurse.PostAsJsonAsync("/api/community/enrolments", new { patientId = pid, kind = "VirtualWard", programme = "Web ward", startedOn = BrightPAS.Core.NzTime.Today(TimeProvider.System), plan = "Sats daily" })).Json();
        var enId = en.GetProperty("id").GetGuid();
        var rd = await (await nurse.PostAsJsonAsync($"/api/community/enrolments/{enId}/readings", new { kind = "SpO2", value = 89 })).Json();
        Assert.Equal("Oxygen saturation under 92%", rd.GetProperty("warnings").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync("/api/community/active")).StatusCode);

        // End of life: porters see and update only the mortuary register.
        Assert.Equal(HttpStatusCode.OK, (await doc.PostAsJsonAsync("/api/endoflife/resus", new { patientId = pid, decision = "NotForCpr", reason = "Frail", discussedWith = "Patient" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await doc.PostAsJsonAsync("/api/endoflife/resus", new { patientId = pid, decision = "NotForCpr", reason = " ", discussedWith = "Patient" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await porter.GetAsync($"/api/endoflife/patients/{pid}")).StatusCode);
        var death = await (await nurse.PostAsJsonAsync("/api/endoflife/deaths", new { patientId = pid, diedAt = now.AddMinutes(-40), place = "Ward 9", expected = true, verifiedAt = now.AddMinutes(-20), coronerReferred = false })).Json();
        var deathId = death.GetProperty("id").GetGuid();
        var sum = await (await doc.GetAsync($"/api/endoflife/patients/{pid}")).Json();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, sum.GetProperty("resus").ValueKind);
        Assert.Equal(HttpStatusCode.OK, (await porter.PostAsJsonAsync($"/api/endoflife/mortuary/{deathId}", new { @in = now.AddMinutes(-5), place = "Bay 1" })).StatusCode);
        Assert.Contains((await (await porter.GetAsync("/api/endoflife/mortuary")).Json()).EnumerateArray(), d => d.GetProperty("death").GetProperty("id").GetGuid() == deathId);
        Assert.Equal(HttpStatusCode.Forbidden, (await porter.PostAsJsonAsync("/api/endoflife/donations", new { patientId = pid, kind = "Eye", outcome = "Pending" })).StatusCode);

        // Pastoral: staff ask; chaplains (pastoral.manage) record visits.
        Assert.Equal(HttpStatusCode.OK, (await desk.PostAsJsonAsync("/api/pastoral/requests", new { patientId = pid, request = "Visit please", urgent = false })).StatusCode);
        var req = (await (await desk.GetAsync("/api/pastoral/requests")).Json()).EnumerateArray().First(r => r.GetProperty("request").GetProperty("patientId").GetGuid() == pid);
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.PostAsJsonAsync($"/api/pastoral/requests/{req.GetProperty("request").GetProperty("id").GetGuid()}/visited", new { close = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await desk.PostAsJsonAsync("/api/pastoral/responses", new { kind = "Compliment", area = "Web ward", comment = "Lovely staff" })).StatusCode);
        var fb = await (await desk.GetAsync("/api/pastoral/responses")).Json();
        Assert.True(fb.GetProperty("stats").GetProperty("compliments").GetInt32() >= 1);
    }
}
