using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.71.0: renal, blood bank, cardiology and medicine scores through the web API, and who may do what.</summary>
public class MedicineWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-MED-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Medicine_modules_work_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        Guid pid; string mrn;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var p = (await scope.ServiceProvider.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Medweb", "Ana", new DateOnly(1958, 8, 8), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!;
            (pid, mrn) = (p.Id, p.Mrn);
        }
        var today = BrightPAS.Core.NzTime.Today(TimeProvider.System);
        var nurse = await SignInAsync("mednurse", DefaultRoles.Nurse);
        var ren = await nurse.PostAsJsonAsync("/api/renal/patients", new { patientId = pid, modality = "Haemodialysis", access = "Fistula", dryWeightKg = 70m, days = "Mon,Wed,Fri", status = "Active" });
        Assert.Equal(HttpStatusCode.OK, ren.StatusCode);
        var renId = (await ren.Json()).GetProperty("id").GetGuid();
        var s = await nurse.PostAsJsonAsync($"/api/renal/patients/{renId}/sessions", new { date = today, preWeightKg = 72m, postWeightKg = 70m, minutes = 240, preUrea = 25m, postUrea = 8m });
        Assert.Equal(68.0m, (await s.Json()).GetProperty("urr").GetDecimal());
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/renal/day")).StatusCode);

        // Nurses give blood but the laboratory receives, groups and issues it.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/bloodbank/units", new { unitNumber = "X12345" })).StatusCode);
        var lab = await SignInAsync("medlab", DefaultRoles.Scientist);
        var unit = await lab.PostAsJsonAsync("/api/bloodbank/units", new { unitNumber = "WEB-0001", product = "RedCells", bloodGroup = "O Neg", expires = today.AddDays(10) });
        Assert.Equal(HttpStatusCode.OK, unit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await lab.PostAsJsonAsync("/api/bloodbank/groups", new { patientId = pid, bloodGroup = "B Pos", antibodiesFound = false, sampleAt = DateTimeOffset.UtcNow.AddMinutes(-30) })).StatusCode);
        var offer = await (await lab.GetAsync($"/api/bloodbank/patients/{pid}/compatible?product=RedCells")).Json();
        var unitId = offer.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitNumber").GetString() == "WEB-0001").GetProperty("id").GetGuid();
        var issue = await lab.PostAsJsonAsync("/api/bloodbank/issue", new { patientId = pid, unitId, indication = "Bleeding" });
        Assert.Equal(HttpStatusCode.OK, issue.StatusCode);
        var tId = (await issue.Json()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync($"/api/bloodbank/transfusions/{tId}/start", new { secondChecker = "mednurse", patientNumberRead = mrn, unitNumberRead = "WEB-0001" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/bloodbank/transfusions/{tId}/start", new { secondChecker = "othernurse", patientNumberRead = mrn, unitNumberRead = "WEB-0001" })).StatusCode);
        Assert.Contains((await (await nurse.GetAsync("/api/bloodbank/active")).Json()).EnumerateArray(), x => x.GetProperty("transfusion").GetProperty("id").GetGuid() == tId);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/bloodbank/transfusions/{tId}/finish", new { completed = true, volumeMl = 280 })).StatusCode);

        // Cardiology: doctors record; nurses read. Medicine scores: nurses may score.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/cardiology/procedures", new { patientId = pid })).StatusCode);
        var doc = await SignInAsync("meddoc", DefaultRoles.Surgeon);
        var echo = await doc.PostAsJsonAsync("/api/cardiology/procedures", new { patientId = pid, kind = "Echo", date = today, lvef = 30, findings = "Poor LV function" });
        Assert.Contains("LVEF under 35%", (await echo.Json()).GetProperty("warnings").GetString(), StringComparison.Ordinal);
        var score = await nurse.PostAsJsonAsync("/api/medscores/scores", new { patientId = pid, kind = "WellsPe", answers = new Dictionary<string, string> { ["dvtSigns"] = "true", ["hr100"] = "true" } });
        Assert.Equal("PE likely", (await score.Json()).GetProperty("result").GetString());
        var finance = await SignInAsync("medfin", DefaultRoles.Finance);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync($"/api/medscores/patients/{pid}")).StatusCode);
    }
}
