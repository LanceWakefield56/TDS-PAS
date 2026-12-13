using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.72.0: specialty packs through the web API, and who may do what.</summary>
public class PacksWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-PACK-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Packs_work_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        Guid pid;
        await using (var scope = factory.Services.CreateAsyncScope())
            pid = (await scope.ServiceProvider.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Packweb", "Ana", new DateOnly(1958, 8, 8), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
        var nurse = await SignInAsync("packnurse", DefaultRoles.Nurse);
        var cat = await (await nurse.GetAsync("/api/packs/catalogue")).Json();
        Assert.Equal(12, cat.GetArrayLength());
        var abpi = await nurse.PostAsJsonAsync("/api/packs/records", new { patientId = pid, pack = "vascular", form = "Abpi", answers = new Dictionary<string, string> { ["brachialRight"] = "142", ["brachialLeft"] = "136", ["rightDp"] = "128", ["rightPt"] = "134", ["leftDp"] = "84", ["leftPt"] = "90" } });
        Assert.Equal(HttpStatusCode.OK, abpi.StatusCode);
        Assert.Contains("Left leg ABPI 0.63", (await abpi.Json()).GetProperty("warnings").GetString(), StringComparison.Ordinal);
        Assert.Single((await (await nurse.GetAsync($"/api/packs/patients/{pid}?pack=vascular")).Json()).EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/packs/recent/vascular")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/packs/records", new { patientId = pid, pack = "vascular", form = "Abpi" })).StatusCode);
        // Turning packs on and off is for managers; finance staff can't see packs at all.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/packs/settings/dental", new { isOn = false })).StatusCode);
        var finance = await SignInAsync("packfin", DefaultRoles.Finance);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync($"/api/packs/patients/{pid}")).StatusCode);
    }
}
