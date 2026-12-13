using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.73.0: staff app, kiosk and nurse call through the web API, and who may do what.</summary>
public class AppsWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-APPS-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Apps_work_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        var dob = new DateOnly(1966, 6, 6);
        Guid pid; string mrn;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var p = (await scope.ServiceProvider.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Kioskweb", "Hana Mere", dob, BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!;
            (pid, mrn) = (p.Id, p.Mrn);
        }
        var today = BrightPAS.Core.NzTime.Today(TimeProvider.System);
        var roster = await SignInAsync("appsroster", DefaultRoles.RosterManager);
        var nurse = await SignInAsync("appsnurse", DefaultRoles.Nurse);
        var doc = await SignInAsync("appsdoc", DefaultRoles.Surgeon);
        Assert.Equal(HttpStatusCode.BadRequest, (await roster.PostAsJsonAsync("/api/staffapp/oncall", new { team = "Web team", date = today, userName = "nobody-here" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await roster.PostAsJsonAsync("/api/staffapp/oncall", new { team = "Web team", date = today, userName = "appsdoc", backup = "appsroster" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/staffapp/oncall", new { team = "Web team", date = today, userName = "appsnurse" })).StatusCode);
        var page = await nurse.PostAsJsonAsync("/api/staffapp/pages", new { team = "Web team", priority = "Urgent", message = "Please review", patientId = pid });
        var pj = await page.Json();
        Assert.Equal("appsdoc", pj.GetProperty("to").GetString());
        var pageId = pj.GetProperty("id").GetGuid();
        Assert.Equal(1, (await (await doc.GetAsync("/api/staffapp/summary")).Json()).GetProperty("openPages").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsync($"/api/staffapp/pages/{pageId}/ack", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await doc.PostAsync($"/api/staffapp/pages/{pageId}/ack", null)).StatusCode);
        var conv = await nurse.PostAsJsonAsync("/api/staffapp/conversations", new { subject = "Bed 2", members = new[] { "appsdoc" }, text = "Can you sign the chart?" });
        var convId = (await conv.Json()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await roster.GetAsync($"/api/staffapp/conversations/{convId}")).StatusCode);
        Assert.Single((await (await doc.GetAsync($"/api/staffapp/conversations/{convId}")).Json()).EnumerateArray());

        // The kiosk device checks in by family name and date of birth and can do nothing else.
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/kiosk/places", new { name = "Reception", directions = "Straight ahead.", isActive = true })).StatusCode);
        var kiosk = await SignInAsync("appskiosk", DefaultRoles.KioskDevice);
        var ok = await (await kiosk.PostAsJsonAsync("/api/kiosk/checkin", new { familyName = "KIOSKWEB", dateOfBirth = dob })).Json();
        Assert.True(ok.GetProperty("found").GetBoolean());
        Assert.Equal("Hana", ok.GetProperty("name").GetString());
        Assert.Equal("Reception", ok.GetProperty("place").GetString());
        Assert.False((await (await kiosk.PostAsJsonAsync("/api/kiosk/checkin", new { familyName = "Kioskweb", dateOfBirth = dob.AddDays(1) })).Json()).GetProperty("found").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await kiosk.GetAsync($"/api/patients/{pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await kiosk.GetAsync("/api/kiosk/today")).StatusCode);
        Assert.Contains((await (await nurse.GetAsync("/api/kiosk/today")).Json()).EnumerateArray(), c => c.GetProperty("patientId").GetGuid() == pid);

        // Nurse call: interfaces import events; nurses answer and see warnings but can't import.
        var it = await SignInAsync("appsit", DefaultRoles.IntegrationAdministrator);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/nursecall/import", new { text = "call,Room 1,Call" })).StatusCode);
        var imp = await (await it.PostAsJsonAsync("/api/nursecall/import", new { text = $"call,Web room 9,Emergency\nreading,{mrn},SpO2,88" })).Json();
        Assert.Equal(2, imp.GetProperty("done").GetInt32());
        var call = (await (await nurse.GetAsync("/api/nursecall/open")).Json()).EnumerateArray().Single(c => c.GetProperty("location").GetString() == "Web room 9");
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsync($"/api/nursecall/calls/{call.GetProperty("id").GetGuid()}/answer", null)).StatusCode);
        Assert.Contains((await (await nurse.GetAsync("/api/nursecall/alerts")).Json()).EnumerateArray(), a => a.GetProperty("reading").GetProperty("patientId").GetGuid() == pid);
    }
}
