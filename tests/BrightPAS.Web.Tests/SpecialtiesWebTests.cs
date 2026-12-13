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

/// <summary>0.70.0: maternity, ICU, oncology and mental health through the web API, and who may do what.</summary>
public class SpecialtiesWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-SPEC-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Specialties_work_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        Guid mum, pt;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var ps = scope.ServiceProvider.GetRequiredService<PatientService>();
            mum = (await ps.RegisterAsync(new PatientRegistration("Specweb", "Aroha", new DateOnly(1993, 3, 3), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
            pt = (await ps.RegisterAsync(new PatientRegistration("Specweb", "Hemi", new DateOnly(1961, 7, 7), BirthSex.Male, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
        }
        var nurse = await SignInAsync("specnurse", DefaultRoles.Nurse);
        var today = BrightPAS.Core.NzTime.Today(TimeProvider.System);
        var preg = await nurse.PostAsJsonAsync("/api/maternity/pregnancies", new { patientId = mum, lastPeriod = today.AddDays(-150), gravida = 1, parity = 0 });
        Assert.Equal(HttpStatusCode.OK, preg.StatusCode);
        var pregId = (await preg.Json()).GetProperty("id").GetGuid();
        var visit = await nurse.PostAsJsonAsync($"/api/maternity/pregnancies/{pregId}/visits", new { date = today.AddDays(-1), systolic = 165, diastolic = 112, urineProtein = 0, reducedMovements = false });
        Assert.Contains("Severe high blood pressure", (await visit.Json()).GetProperty("warnings").GetString(), StringComparison.Ordinal);
        Assert.Contains((await (await nurse.GetAsync("/api/maternity/caseload")).Json()).EnumerateArray(), x => x.GetProperty("id").GetGuid() == pregId);

        var stay = await nurse.PostAsJsonAsync("/api/icu/stays", new { patientId = pt, bed = "WEB1", reason = "Post-op ventilation" });
        Assert.Equal(HttpStatusCode.OK, stay.StatusCode);
        var stayId = (await stay.Json()).GetProperty("id").GetGuid();
        var score = await nurse.PostAsJsonAsync($"/api/icu/stays/{stayId}/scores", new { day = today, ventilated = true, paO2FiO2 = 150, vasopressors = 0 });
        Assert.Equal(3, (await score.Json()).GetProperty("total").GetInt32());
        Assert.Contains((await (await nurse.GetAsync("/api/icu/board")).Json()).EnumerateArray(), x => x.GetProperty("id").GetGuid() == stayId);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/icu/stays/{stayId}/discharge", new { died = false, destination = "Ward 2" })).StatusCode);

        // Nurses give chemotherapy but may not prescribe it or change regimens.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/oncology/plans", new { patientId = pt })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/oncology/regimens", new { name = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/oncology/due")).StatusCode);
        var admin = await SignInAsync("specadmin", DefaultRoles.SystemAdministrator);
        var reg = await admin.PostAsJsonAsync("/api/oncology/regimens", new { name = "Web regimen", cycles = 4, intervalDays = 21, isActive = true, drugs = new[] { new { drug = "Carboplatin", dose = 400m, perSquareMetre = true, route = "IV", days = "1" } } });
        Assert.Equal(HttpStatusCode.OK, reg.StatusCode);
        var doc = await SignInAsync("specdoc", DefaultRoles.Surgeon);
        var plan = await doc.PostAsJsonAsync("/api/oncology/plans", new { patientId = pt, regimenId = (await reg.Json()).GetProperty("id").GetGuid(), heightCm = 180, weightKg = 90m, startOn = today });
        Assert.Equal(HttpStatusCode.OK, plan.StatusCode);
        var planId = (await plan.Json()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await doc.PostAsJsonAsync($"/api/oncology/plans/{planId}/approve", new { })).StatusCode); // same clinician
        var doses = (await (await nurse.GetAsync($"/api/oncology/patients/{pt}")).Json()).GetProperty("plans")[0].GetProperty("doses")[0];
        Assert.Equal(848.0m, doses.GetProperty("calculated").GetDecimal()); // BSA 2.12 × 400 mg/m²

        var ep = await nurse.PostAsJsonAsync("/api/mentalhealth/episodes", new { patientId = pt, startedOn = today, team = "Web team", legalStatus = "Voluntary", observation = "General" });
        Assert.Equal(HttpStatusCode.OK, ep.StatusCode);
        var epId = (await ep.Json()).GetProperty("id").GetGuid();
        var row = (await (await nurse.GetAsync("/api/mentalhealth/caseload")).Json()).EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == epId);
        Assert.Contains("No risk assessment", row.GetProperty("due").EnumerateArray().Select(x => x.GetString()));
        var finance = await SignInAsync("specfin", DefaultRoles.Finance);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/mentalhealth/caseload")).StatusCode);
    }
}
