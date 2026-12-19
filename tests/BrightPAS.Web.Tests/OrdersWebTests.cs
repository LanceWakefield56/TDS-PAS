using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Lis;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.69.0: orders sent on to the laboratory, sepsis alerts, acknowledgement and who may do what.</summary>
public class OrdersWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";
    private const int Port = 11197;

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
            LicenceId = "BP-ORD-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Orders_reach_the_lab_and_alerts_are_acknowledged()
    {
        await LicenceAsync();
        Guid pid;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sp = scope.ServiceProvider;
            pid = (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Ordweb", "Tama", new DateOnly(1949, 4, 4), BirthSex.Male, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
            Assert.Empty((await sp.GetRequiredService<LisService>().SaveTestAsync(new(null, "CRPX", "C-reactive protein", "Biochemistry", "Blood", null, false, "mg/L", 0, 0, 5, null, null, 4, true), "admin")).Errors);
        }
        var nurse = await SignInAsync("ordnurse", DefaultRoles.Nurse);
        var place = await nurse.PostAsJsonAsync("/api/orders/place", new
        {
            patientId = pid,
            lines = new object[]
        {
            new { kind = "Lab", code = "crpx", text = "CRP", priority = "Urgent" },
            new { kind = "Lab", code = "NOPE", text = "Unknown test", priority = "Routine" },
            new { kind = "Nursing", text = "Fluid balance chart", priority = "Routine" },
        }
        });
        Assert.Equal(HttpStatusCode.OK, place.StatusCode);
        var rows = (await place.Json()).EnumerateArray().ToList();
        var crp = rows.Single(r => r.GetProperty("code").GetString() == "CRPX");
        Assert.Equal("lis", crp.GetProperty("sentTo").GetString());
        Assert.StartsWith("LB", crp.GetProperty("sentNumber").GetString(), StringComparison.Ordinal);
        Assert.Contains("No laboratory test with code NOPE.", rows.Single(r => r.GetProperty("code").GetString() == "NOPE").GetProperty("sendNote").GetString(), StringComparison.Ordinal);
        var open = (await (await nurse.GetAsync("/api/orders/open")).Json()).EnumerateArray().Select(o => o.GetProperty("text").GetString()).ToList();
        Assert.Contains("Fluid balance chart", open);
        Assert.DoesNotContain("CRP", open);

        var screen = await nurse.PostAsJsonAsync("/api/orders/assess", new { patientId = pid, kind = "Sepsis", answers = new Dictionary<string, string> { ["infection"] = "true", ["systolic"] = "85" } });
        var s = await screen.Json();
        Assert.Equal("High", s.GetProperty("level").GetString());
        var alertId = s.GetProperty("alert").GetProperty("id").GetGuid();
        Assert.Contains((await (await nurse.GetAsync("/api/orders/alerts")).Json()).EnumerateArray(), a => a.GetProperty("id").GetGuid() == alertId);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync($"/api/orders/alerts/{alertId}/ack", new { note = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/orders/alerts/{alertId}/ack", new { note = "Sepsis Six started 10:05" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/orders/due")).StatusCode);
        var patient = await (await nurse.GetAsync($"/api/orders/patients/{pid}")).Json();
        Assert.Equal(3, patient.GetProperty("orders").GetArrayLength());
        Assert.Empty(patient.GetProperty("alerts").EnumerateArray());

        // Nurses may not change order sets or settings.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/orders/sets", new { name = "X", isActive = true, items = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/orders/settings", new { alertsOn = false, assessmentHours = 24, sendToModules = true })).StatusCode);
    }
}
