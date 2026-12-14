using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.77.0: data quality, benchmarking, costing, registries, population health and electronic public health reporting through the web API, and who may do what.</summary>
public class PerformanceWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-PERF-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Quality_and_costing_work_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        var quality = await SignInAsync("pfqual", DefaultRoles.QualityManager);
        var finance = await SignInAsync("pffin", DefaultRoles.Finance);
        var nurse = await SignInAsync("pfnurse", DefaultRoles.Nurse);
        var desk = await SignInAsync("pfdesk", DefaultRoles.Reception);
        var today = BrightPAS.Core.NzTime.Today(TimeProvider.System);

        // Data quality: quality managers run; finance sees scores but not the records to fix; reception has no access.
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync("/api/dataquality")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync("/api/dataquality/run", new { from = today.AddDays(-30), to = today })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync("/api/dataquality/run", new { from = today.AddDays(-30), to = today })).StatusCode);
        var dq = await (await finance.GetAsync("/api/dataquality")).Json();
        Assert.True(dq.GetProperty("results").GetArrayLength() > 0);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, dq.GetProperty("results")[0].GetProperty("examples").ValueKind);

        // Benchmarking: quality managers load figures; bad files are refused whole.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/benchmarking/import", new { text = "dosc,Peers,2026-01-01,2026-03-31,2,lower" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await quality.PostAsJsonAsync("/api/benchmarking/import", new { text = "dosc,Peers,2026-01-01,2026-03-31,2,sideways" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync("/api/benchmarking/import", new { text = $"dosc,Web peers,{today.AddDays(-30):yyyy-MM-dd},{today:yyyy-MM-dd},2,lower,Test" })).StatusCode);
        var bench = await (await quality.GetAsync("/api/benchmarking")).Json();
        Assert.Contains(bench.GetProperty("rows").EnumerateArray(), r => r.GetProperty("peerGroup").GetString() == "Web peers");

        // Costing: finance sets rates and runs; nurses can't.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/costing/rates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync("/api/costing/rates", new { code = "WEBMIN", name = "Theatre minute", driver = "TheatreMinute", rate = 20, pool = "Theatre", active = true })).StatusCode);
        var run = await (await finance.PostAsJsonAsync("/api/costing/runs", new { from = today.AddDays(-30), to = today })).Json();
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/costing/runs/{run.GetProperty("id").GetGuid()}")).StatusCode);

        // Registries: nurses find and answer; only quality sends.
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/registries/find", new { from = today.AddDays(-60), to = today })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/registries/send/HERNIA", new { })).StatusCode);
        var reg = await (await nurse.GetAsync("/api/registries")).Json();
        Assert.Equal(3, reg.GetProperty("registries").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await quality.PostAsJsonAsync("/api/registries/send/NOPE", new { })).StatusCode);

        // Population health: quality managers set programmes; nurses see lists and record contact; reception has no access.
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync("/api/pophealth/programmes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/pophealth/programmes/starter", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync("/api/pophealth/programmes/starter", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.GetAsync("/api/pophealth/overdue")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/pophealth/overdue?programme=CERVICAL")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/pophealth/risk")).StatusCode);
        var made = await nurse.PostAsJsonAsync("/api/pophealth/outreach", new { name = "Web cervical", programme = "CERVICAL" });
        Assert.True(made.StatusCode is HttpStatusCode.OK or HttpStatusCode.BadRequest); // BadRequest only when nobody is due
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/pophealth/outreach")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync("/api/pophealth/outreach", new { name = "x", from = "risk" })).StatusCode);

        // Electronic public health reporting: nurses check lab results and send; nothing waiting = refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/publichealth/notifications/from-labs", new { days = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/publichealth/notifications/from-labs", new { days = 7 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.PostAsJsonAsync("/api/publichealth/notifications/electronic", new { format = "FHIR" })).StatusCode);
    }
}
