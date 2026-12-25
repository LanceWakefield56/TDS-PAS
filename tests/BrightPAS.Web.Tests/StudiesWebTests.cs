using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.88.0: research studies and study visits through the API, with who may do what.</summary>
public class StudiesWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-STD-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Research_studies_work_end_to_end_and_check_who_may_do_what()
    {
        await LicenceAsync();
        var admin = await SignInAsync("stadmin", DefaultRoles.SystemAdministrator);
        var reception = await SignInAsync("strec", DefaultRoles.Reception);
        var nurse = await SignInAsync("stnurse", DefaultRoles.Nurse);
        var research = await SignInAsync("stres", DefaultRoles.ResearchCoordinator);
        var finance = await SignInAsync("stfin", DefaultRoles.Finance);

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Webstudy", givenNames = "Mere", dateOfBirth = "1965-04-05", sex = "Female" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/studies")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/studies")).StatusCode);
        var study = new
        {
            shortTitle = "WEBSTUDY",
            title = "Web study",
            registry = "Anzctr",
            registryId = "ACTRN12626000999999",
            kind = "Interventional",
            sponsor = "Sponsor",
            principalInvestigator = "Dr P",
            status = "SettingUp",
            targetRecruits = 10,
            consentVersion = "v1",
            sex = "Any",
            maoriData = false,
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/studies", study)).StatusCode);
        var made = await research.PostAsJsonAsync("/api/studies", study);
        Assert.Equal(HttpStatusCode.OK, made.StatusCode);
        var sid = (await made.Json()).GetProperty("id").GetString();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(13)).AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var kind in new[] { "Ethics", "Locality" })
            Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/studies/approvals", new { studyId = sid, kind, committee = "C", decidedOn = today, status = "Approved" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/studies", study with { })).StatusCode); // admin manages too
        var open = await research.PostAsJsonAsync("/api/studies", new { id = sid, study.shortTitle, study.title, study.registry, study.registryId, study.kind, study.sponsor, study.principalInvestigator, status = "Recruiting", study.targetRecruits, study.consentVersion, study.sex, study.maoriData });
        Assert.Equal(HttpStatusCode.OK, open.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/studyvisits/schedule", new { studyId = sid, name = "Baseline", day = 0, windowBefore = 0, windowAfter = 2, items = new[] { new { item = "Questionnaire", paidBy = "Sponsor", price = 50 } } })).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/studies/enrol", new { studyId = sid, patientId = pid, consentVersion = "v1", consentedOn = today, method = "Written" })).StatusCode);
        var enrol = await research.PostAsJsonAsync("/api/studies/enrol", new { studyId = sid, patientId = pid, consentVersion = "v1", consentedOn = today, method = "Written", futureContact = true });
        Assert.Equal(HttpStatusCode.OK, enrol.StatusCode);
        Assert.Equal(1, (await enrol.Json()).GetProperty("visits").GetInt32());

        var banner = await (await nurse.GetAsync($"/api/studies/banner/{pid}")).Json();
        Assert.Equal("WEBSTUDY", banner.GetProperty("studies")[0].GetProperty("study").GetString());
        Assert.Equal(HttpStatusCode.OK, (await reception.GetAsync($"/api/studies/banner/{pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync($"/api/studies/{sid}/candidates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.GetAsync($"/api/studies/{sid}/candidates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/studyvisits/whopays/{pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/studyvisits/split")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.GetAsync("/api/studyvisits/split")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/studyvisits/split/download", new { export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/studies/sovereignty")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.GetAsync("/api/studies/sovereignty")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await research.PostAsJsonAsync("/api/studies/publications", new { studyId = sid, title = "X", year = 2026, doi = "nope" })).StatusCode);
    }
}
