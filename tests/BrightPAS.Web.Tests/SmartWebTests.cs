using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.83.0: AI assistant, smart pumps, alarm routing and dispensing cabinets through the API, with who may do what.</summary>
public class SmartWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-SMT-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Ai_pumps_alarms_and_cabinets_work_end_to_end_and_check_who_may_do_what()
    {
        await LicenceAsync();
        var admin = await SignInAsync("smadmin", DefaultRoles.SystemAdministrator);
        var reception = await SignInAsync("smrec", DefaultRoles.Reception);
        var nurse = await SignInAsync("smnurse", DefaultRoles.Nurse);
        var anaes = await SignInAsync("smanaes", DefaultRoles.Anaesthetist);
        var pharmacist = await SignInAsync("smpharm", DefaultRoles.Pharmacist);

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Websmart", givenNames = "Ana", dateOfBirth = "1960-01-02", sex = "Female" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();

        // AI assistant: clinicians ask (built-in engine), reception can't; only the asker decides; settings are admin only.
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/aiassist/ask", new { patientId = pid, kind = "Summary" })).StatusCode);
        var ask = await nurse.PostAsJsonAsync("/api/aiassist/ask", new { patientId = pid, kind = "Question", question = "Any allergies?" });
        Assert.Equal(HttpStatusCode.OK, ask.StatusCode);
        var r = await ask.Json();
        Assert.Equal("Built-in (no AI)", r.GetProperty("engine").GetString());
        var rid = r.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.BadRequest, (await anaes.PostAsJsonAsync($"/api/aiassist/requests/{rid}/decide", new { accept = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/aiassist/requests/{rid}/decide", new { accept = false, feedback = "Not useful" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/aiassist/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/aiassist/usage")).StatusCode);

        // Pumps: pharmacy keeps the library; the anaesthetist orders; the nurse sends; a different rate from the pump is flagged.
        var drug = new { drug = "Webdrug", careArea = "ICU", concentration = 80, concentrationText = "4 mg in 50 mL", unit = "McgPerKgPerMin", softMin = 0.02, softMax = 0.5, hardMin = 0.01, hardMax = 1, isActive = true };
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/pumps/library", drug)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.PostAsJsonAsync("/api/pumps/library", drug)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.PostAsJsonAsync("/api/pumps/devices", new { serial = "WEB-PUMP-1", model = "Test", ward = "ICU", isActive = true })).StatusCode);
        var lib = await (await nurse.GetAsync("/api/pumps/library")).Json();
        var drugId = lib.EnumerateArray().First(d => d.GetProperty("drug").GetString() == "Webdrug").GetProperty("id").GetString();
        var order = new { patientId = pid, drugId, dose = 0.1, weightKg = 70, volumeMl = 50, ward = "ICU" };
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/pumps/orders", order)).StatusCode);
        var o = await (await anaes.PostAsJsonAsync("/api/pumps/orders", order)).Json();
        Assert.Equal(5.25m, o.GetProperty("rateMlPerHour").GetDecimal());
        var oid = o.GetProperty("id").GetString();
        var sent = await (await nurse.PostAsJsonAsync($"/api/pumps/orders/{oid}/send", new { serial = "WEB-PUMP-1" })).Json();
        Assert.Contains("RGV^O15", sent.GetProperty("message").GetString(), StringComparison.Ordinal);

        // Alarms: admin sets a rule; a pump rate difference reaches the nurse's "My alarms"; the nurse acknowledges.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/alarms/rules", new { name = "x", source = "Pump", priority = "High", first = "Nurse", escalateAfterSeconds = 60, isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/alarms/rules", new { name = "Web pumps", source = "Pump", ward = "ICU", priority = "High", first = "Nurse", second = "Anaesthetist", escalateAfterSeconds = 60, isActive = true })).StatusCode);
        var ev = await (await pharmacist.PostAsJsonAsync("/api/pumps/events/import", new { csv = $"WEB-PUMP-1,{DateTimeOffset.UtcNow:yyyy-MM-ddTHH:mm:ssZ},start,9,0," })).Json();
        Assert.Equal(1, ev.GetProperty("mismatches").GetInt32());
        var mine = await (await nurse.GetAsync("/api/alarms/mine")).Json();
        var alarm = mine.EnumerateArray().First(a => a.GetProperty("type").GetString() == "Rate differs from order");
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/alarms/mine")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/alarms/{alarm.GetProperty("id").GetString()}/ack", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/pumps/orders/{oid}/end", new { status = "Stopped" })).StatusCode);

        // Cabinets: pharmacy sets up; a nurse's override goes to pharmacy for review; the nurse can't review.
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.PostAsJsonAsync("/api/cabinets", new { name = "WEB-CAB", ward = "ICU", vendor = "Pyxis", isRobot = false, isActive = true })).StatusCode);
        var cab = (await (await nurse.GetAsync("/api/cabinets")).Json()).EnumerateArray().First(c => c.GetProperty("name").GetString() == "WEB-CAB").GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/cabinets/pockets", new { cabinetId = cab, pocket = "A1", medicine = "Morphine", controlled = true, par = 5, stock = 5 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.PostAsJsonAsync("/api/cabinets/pockets", new { cabinetId = cab, pocket = "A1", medicine = "Morphine", controlled = true, par = 5, stock = 5 })).StatusCode);
        var pocket = (await (await nurse.GetAsync($"/api/cabinets/{cab}/pockets")).Json()).EnumerateArray().Single().GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/cabinets/use", new { pocketId = pocket, action = "Remove", quantity = 1, patientId = pid, @override = true, overrideReason = "Urgent" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/cabinets/exceptions")).StatusCode);
        var ex = await (await pharmacist.GetAsync("/api/cabinets/exceptions")).Json();
        var txId = ex.EnumerateArray().First(x => x.GetProperty("medicine").GetString() == "Morphine" && x.GetProperty("kind").GetString() == "Override").GetProperty("tx").GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.PostAsJsonAsync($"/api/cabinets/transactions/{txId}/review", new { note = "Order checked afterwards" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.PostAsJsonAsync("/api/cabinets/profile", new { export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
    }
}
