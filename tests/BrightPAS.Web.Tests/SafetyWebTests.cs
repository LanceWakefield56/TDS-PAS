using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.84.0: medicines reconciliation, safeguarding, clinical photos and theatre utilisation through the API, with who may do what.</summary>
public class SafetyWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-SFT-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Clinical_safety_works_end_to_end_and_checks_who_may_do_what()
    {
        await LicenceAsync();
        var admin = await SignInAsync("sfadmin", DefaultRoles.SystemAdministrator);
        var reception = await SignInAsync("sfrec", DefaultRoles.Reception);
        var nurse = await SignInAsync("sfnurse", DefaultRoles.Nurse);
        var quality = await SignInAsync("sfqual", DefaultRoles.QualityManager);
        var pharmacist = await SignInAsync("sfpharm", DefaultRoles.Pharmacist);

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Websafety", givenNames = "Mere", dateOfBirth = "1970-04-05", sex = "Female" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();

        // Medicines reconciliation: reception can't see it; the nurse records and reconciles; only pharmacy sees the report.
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync($"/api/medrec/patients/{pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/medrec/homemeds", new { patientId = pid, medicine = "Metformin", dose = "500 mg", source = "Patient", isActive = true })).StatusCode);
        var v = await (await nurse.GetAsync($"/api/medrec/patients/{pid}")).Json();
        var hm = v.GetProperty("homeMeds").EnumerateArray().Single().GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/medrec/reconcile", new { patientId = pid, stage = "Admission", sourcesChecked = new[] { "Patient" }, items = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/medrec/reconcile", new { patientId = pid, stage = "Admission", sourcesChecked = new[] { "Patient", "GP practice" }, items = new[] { new { homeMedId = hm, medicine = "Metformin", decision = "Withhold", reason = "Fasting" } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/medrec/report")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pharmacist.GetAsync("/api/medrec/report")).StatusCode);

        // Safeguarding: the nurse screens but can't read the private notes; the quality manager (safeguarding lead) can.
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/safeguarding/screens", new { patientId = pid, kind = "FamilyViolence", asked = true, disclosed = false, risk = "None" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/safeguarding/screens", new { patientId = pid, kind = "FamilyViolence", asked = true, disclosed = true, risk = "Medium", actions = new[] { "Safety plan" }, notes = "Private words" })).StatusCode);
        var seen = (await (await nurse.GetAsync($"/api/safeguarding/patients/{pid}")).Json()).EnumerateArray().Single();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, seen.GetProperty("notes").ValueKind);
        var lead = (await (await quality.GetAsync($"/api/safeguarding/patients/{pid}")).Json()).EnumerateArray().Single();
        Assert.Equal("Private words", lead.GetProperty("notes").GetString());
        var start = await (await nurse.PostAsJsonAsync("/api/safeguarding/restraints", new { patientId = pid, kind = "Physical", ward = "Ward 1", reason = "Pulling lines", lessRestrictiveTried = "Reassurance", authorisedBy = "Dr Hall" })).Json();
        var rid = start.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/safeguarding/restraints/{rid}/end", new { note = "Settled", injury = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/safeguarding/restraints/report")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync("/api/safeguarding/restraints/download", new { export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);

        // Clinical photos: a PNG goes in, its text chunk is stripped, and only a manager can withdraw it.
        byte[] png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        var withText = png[..33].Concat(new byte[] { 0, 0, 0, 7, (byte)'t', (byte)'E', (byte)'X', (byte)'t', (byte)'G', (byte)'P', (byte)'S', 0, (byte)'x', (byte)'y', (byte)'z', 1, 2, 3, 4 }).Concat(png[33..]).ToArray();
        var up = await nurse.PostAsJsonAsync("/api/photos/photos", new { patientId = pid, kind = "Wound", bodySite = "Left shin", consent = "Verbal", lengthMm = 10, widthMm = 5, contentBase64 = Convert.ToBase64String(withText) });
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        var photo = (await up.Json()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync($"/api/photos/photos/{photo}/image")).StatusCode);
        var img = await (await nurse.GetAsync($"/api/photos/photos/{photo}/image")).Content.ReadAsByteArrayAsync();
        Assert.Equal(png, img);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync($"/api/photos/photos/{photo}/withdraw", new { text = "Wrong patient" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/photos/photos/{photo}/withdraw", new { text = "Wrong patient" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync($"/api/photos/photos/{photo}/image")).StatusCode);

        // Theatre utilisation: clinicians see it; reception can't; only managers change targets.
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/theatreutil/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/theatreutil/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/theatreutil/settings", new { targetPercent = 80, turnaroundMinutes = 15, lateStartGraceMinutes = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/theatreutil/settings", new { targetPercent = 85, turnaroundMinutes = 15, lateStartGraceMinutes = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/theatreutil/download", new { export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
    }
}
