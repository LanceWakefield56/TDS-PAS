using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.91.0: aged care and rehab through the API, with who may do what.</summary>
public class AgedCareWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-AGE-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Aged_care_and_rehab_work_through_the_api_and_check_who_may_do_what()
    {
        await LicenceAsync();
        var reception = await SignInAsync("agrec", DefaultRoles.Reception);
        var nurse = await SignInAsync("agnurse", DefaultRoles.Nurse);
        var physio = await SignInAsync("agphysio", DefaultRoles.AlliedHealth);
        var quality = await SignInAsync("agquality", DefaultRoles.QualityManager);

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Webresident", givenNames = "Ana", dateOfBirth = "1940-02-29", sex = "Female" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var patientId = (await reg.Json()).GetProperty("id").GetString();
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(13)).AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        var resident = new { patientId, room = "W1", level = "RestHome", funding = "Private", admittedOn = day };
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/agedcare", resident)).StatusCode);
        var made = await nurse.PostAsJsonAsync("/api/agedcare", resident);
        Assert.Equal(HttpStatusCode.OK, made.StatusCode);
        var rid = (await made.Json()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await reception.GetAsync("/api/agedcare")).StatusCode);
        var assessed = await nurse.PostAsJsonAsync("/api/agedcare/assessments", new { residentId = rid, kind = "LongTermCare", reason = "Admission", assessedOn = day, assessor = "RN", results = new[] { new { name = "Falls", score = "2", flagged = true } } });
        Assert.Equal(HttpStatusCode.OK, assessed.StatusCode);
        var plan = await physio.PostAsJsonAsync("/api/agedcare/plans", new { residentId = rid, kind = "LongTerm", items = new[] { new { need = "N", goal = "G", support = "S", fromResult = "Falls" } } });
        Assert.Equal(HttpStatusCode.OK, plan.StatusCode);
        var planId = (await plan.Json()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await physio.PostAsJsonAsync($"/api/agedcare/plans/{planId}/sign", new { })).StatusCode); // nurses sign
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/agedcare/plans/{planId}/sign", new { })).StatusCode);
        var detail = await (await nurse.GetAsync($"/api/agedcare/{rid}")).Json();
        Assert.Equal("Active", detail.GetProperty("plans")[0].GetProperty("plan").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/agedcare/import", new { text = "x", apply = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await quality.PostAsJsonAsync("/api/agedcare/import", new { text = "x", apply = false })).StatusCode);
        Assert.Equal("W1", (await (await nurse.GetAsync($"/api/agedcare/patient/{patientId}")).Json()).GetProperty("resident").GetProperty("room").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/rehab")).StatusCode);
        var ep = await physio.PostAsJsonAsync("/api/rehab", new { patientId, setting = "Inpatient", condition = "Fracture", startedOn = day, leadClinician = "Dr F", funder = "HealthNz", livedBefore = "OwnHome", weeklyMinutes = 0 });
        Assert.Equal(HttpStatusCode.OK, ep.StatusCode);
        var eid = (await ep.Json()).GetProperty("id").GetString();
        var goal = await physio.PostAsJsonAsync("/api/rehab/goals", new { episodeId = eid, area = "Moving", ownWords = "Walk", goal = "Walk 10 m", targetOn = day, lead = "Physiotherapy", importance = 0, difficulty = 0, baseline = -1 });
        Assert.Equal(HttpStatusCode.OK, goal.StatusCode);
        var gid = (await goal.Json()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await physio.PostAsJsonAsync($"/api/rehab/goals/{gid}/score", new { on = day, score = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await physio.PostAsJsonAsync($"/api/rehab/{eid}/end", new { on = day, wentTo = "OwnHome", summary = "Home" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await physio.GetAsync("/api/rehab/outcomes")).StatusCode);
        var report = await (await quality.GetAsync("/api/rehab/outcomes")).Json();
        Assert.Equal(1, report.GetProperty("episodes").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync("/api/rehab/outcomes/download", new { export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
    }
}
