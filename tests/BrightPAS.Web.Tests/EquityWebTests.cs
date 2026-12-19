using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.82.0: eligibility and non-resident accounts, whānau and equity, Australian billing, ward audits, visitors and staff health
/// through the API, with who may do what (staff health is kept from everyone but occupational health).</summary>
public class EquityWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-EQT-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Equity_funding_and_workplace_work_end_to_end_and_check_who_may_do_what()
    {
        await LicenceAsync();
        var reception = await SignInAsync("eqrec", DefaultRoles.Reception);
        var nurse = await SignInAsync("eqnurse", DefaultRoles.Nurse);
        var finance = await SignInAsync("eqfin", DefaultRoles.Finance);
        var quality = await SignInAsync("eqqm", DefaultRoles.QualityManager);
        var pharmacist = await SignInAsync("eqpharm", DefaultRoles.Pharmacist);
        var occ = await SignInAsync("eqocc", DefaultRoles.OccupationalHealth);

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Webequity", givenNames = "Tama", dateOfBirth = "1975-06-02", sex = "Male", ethnicityCodes = new[] { "21111" } });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();

        // Eligibility: reception checks; only finance opens non-resident accounts.
        Assert.Equal(HttpStatusCode.OK, (await reception.PostAsJsonAsync("/api/eligibility/checks", new { patientId = pid, basis = "Citizen", evidence = "Passport", twoYears = false, previouslyEligible = false })).StatusCode);
        Assert.Equal("Eligible", (await (await reception.GetAsync($"/api/eligibility/patients/{pid}")).Json()).GetProperty("current").GetProperty("outcome").GetString());
        var account = new { patientId = pid, treatment = "Scope", estimate = 1000, deposit = 500, accCovered = false };
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/eligibility/accounts", account)).StatusCode);
        var acc = await finance.PostAsJsonAsync("/api/eligibility/accounts", account);
        Assert.Equal(HttpStatusCode.OK, acc.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync($"/api/eligibility/accounts/{(await acc.Json()).GetProperty("id").GetString()}/step", new { step = "deposit", amount = 500 })).StatusCode);

        // Equity: whānau by reception, reports only for the quality manager.
        Assert.Equal(HttpStatusCode.OK, (await reception.PostAsJsonAsync("/api/equity/whanau", new { patientId = pid, name = "Aroha", relationship = "Sister", role = "SupportPerson", phone = "021 1", isPrimary = true })).StatusCode);
        var eq = await (await nurse.GetAsync($"/api/equity/patients/{pid}")).Json();
        Assert.Equal("Māori", eq.GetProperty("prioritised").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/equity/report")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.GetAsync("/api/equity/report")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.GetAsync("/api/equity/quality")).StatusCode);

        // Australian billing: PBS only by the pharmacist; a fund claim by reception.
        var pbs = new { patientId = pid, pbsCode = "1234X", medicine = "Test", quantity = 10, repeats = 0, concessional = true, safetyNet = false, dpmq = 30 };
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/aubilling/pbs", pbs)).StatusCode);
        var d = await pharmacist.PostAsJsonAsync("/api/aubilling/pbs", pbs);
        Assert.Equal(HttpStatusCode.OK, d.StatusCode);
        Assert.Equal(7.7m, (await d.Json()).GetProperty("patientCharge").GetDecimal());
        Assert.Equal(HttpStatusCode.OK, (await reception.PostAsJsonAsync("/api/aubilling/claims", new { patientId = pid, terminal = "Tyro", fund = "Bupa", memberNumber = "1", items = "104", fee = 90 })).StatusCode);

        // Ward audits: a nurse audits; results only for the quality manager.
        var run = await (await nurse.PostAsJsonAsync("/api/wardaudits/runs", new { template = "handhygiene", ward = "Test ward" })).Json();
        var runId = run.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/wardaudits/runs/{runId}/finish", new { observations = new[] { new { moment = 1, role = "Nurse", action = "Rub", gloves = false } } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await quality.PostAsJsonAsync($"/api/wardaudits/runs/{runId}/finish", new { })).StatusCode); // only the auditor finishes
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/wardaudits/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.GetAsync("/api/wardaudits/summary")).StatusCode);

        // Visitors: rules by the quality manager, sign-in by reception; screening refuses an unwell visitor.
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PutAsJsonAsync("/api/visitors/rules", new { ward = "Test ward", openFrom = "00:00", openTo = "23:59", maxPerPatient = 2, maxOnWard = 10, outbreakMaxPerPatient = 1, outbreakOn = false, screening = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.PutAsJsonAsync("/api/visitors/rules", new { ward = "Test ward", openFrom = "00:00", openTo = "23:59", maxPerPatient = 2, maxOnWard = 10, outbreakMaxPerPatient = 1, outbreakOn = false, screening = true })).StatusCode);
        var v = await (await reception.PostAsJsonAsync("/api/visitors/visits", new { ward = "Test ward", patientId = pid, visitorName = "Sick", phone = "021", unwell = true, closeContact = false })).Json();
        Assert.Contains("Unwell", v.GetProperty("refused").GetString(), StringComparison.Ordinal);

        // Staff health: everyone sees their own record and can report an exposure; only occupational health sees others.
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/staffhealth/me/exposure", new { kind = "Needlestick", location = "Ward", description = "Test", sourceKnown = false, firstAidDone = true })).StatusCode);
        Assert.Single((await (await nurse.GetAsync("/api/staffhealth/me")).Json()).GetProperty("exposures").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await quality.GetAsync("/api/staffhealth/staff")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/staffhealth/staff/eqrec")).StatusCode);
        var staff = await (await occ.GetAsync("/api/staffhealth/staff")).Json();
        Assert.Contains(staff.EnumerateArray(), s => s.GetProperty("staffKey").GetString() == "eqnurse");
        Assert.Equal(HttpStatusCode.OK, (await occ.PostAsJsonAsync("/api/staffhealth/fittests", new { staffKey = "eqnurse", staffName = "eqnurse", mask = "Test mask", method = "Qualitative", result = "Pass" })).StatusCode);
    }
}
