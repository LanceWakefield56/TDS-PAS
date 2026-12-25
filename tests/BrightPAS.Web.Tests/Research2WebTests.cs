using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.89.0: adverse events, trial kits, biobank, research finance and research data through the API, with who may do what.</summary>
public class Research2WebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-R2-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Research_two_works_end_to_end_and_checks_who_may_do_what()
    {
        await LicenceAsync();
        var reception = await SignInAsync("r2rec", DefaultRoles.Reception);
        var nurse = await SignInAsync("r2nurse", DefaultRoles.Nurse);
        var research = await SignInAsync("r2res", DefaultRoles.ResearchCoordinator);
        var pharm = await SignInAsync("r2pharm", DefaultRoles.Pharmacist);
        var surgeon = await SignInAsync("r2surg", DefaultRoles.Surgeon);
        var finance = await SignInAsync("r2fin", DefaultRoles.Finance);
        var privacy = await SignInAsync("r2priv", DefaultRoles.PrivacyOfficer);
        var monitor = await SignInAsync("r2mon", DefaultRoles.ResearchMonitor);

        var pid = (await (await reception.PostAsJsonAsync("/api/patients", new { familyName = "Webtrial", givenNames = "Hemi", dateOfBirth = "1960-02-03", sex = "Male" })).Json()).GetProperty("id").GetString();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(13)).AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var study = new { shortTitle = "WEBTRIAL", title = "Web trial", registry = "Anzctr", registryId = "ACTRN12626000888888", kind = "Interventional", sponsor = "Sponsor", principalInvestigator = "Dr P", status = "SettingUp", targetRecruits = 10, consentVersion = "v1", sex = "Any", maoriData = false };
        var sid = (await (await research.PostAsJsonAsync("/api/studies", study)).Json()).GetProperty("id").GetString();
        foreach (var kind in new[] { "Ethics", "Locality" })
            Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/studies/approvals", new { studyId = sid, kind, committee = "C", decidedOn = today, status = "Approved" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/studies", new { id = sid, study.shortTitle, study.title, study.registry, study.registryId, study.kind, study.sponsor, study.principalInvestigator, status = "Recruiting", study.targetRecruits, study.consentVersion, study.sex, study.maoriData })).StatusCode);
        var part = (await (await research.PostAsJsonAsync("/api/studies/enrol", new { studyId = sid, patientId = pid, consentVersion = "v1", consentedOn = today, method = "Written", futureContact = true, samplesForFutureUse = true })).Json()).GetProperty("id").GetString();

        // Adverse events
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/trialsafety")).StatusCode);
        var ae = await nurse.PostAsJsonAsync("/api/trialsafety", new { participantId = part, term = "Rash", onset = today, severity = "Severe", serious = true, seriousReason = "Hospital stay", causality = "Possible", expected = false, regulator = "Medsafe" });
        Assert.Equal(HttpStatusCode.OK, ae.StatusCode);
        var aeId = (await ae.Json()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync($"/api/trialsafety/{aeId}/reports", new { to = "Sponsor" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/reports", new { to = "Sponsor" })).StatusCode);
        Assert.True((await (await research.GetAsync($"/api/trialsafety?studyId={sid}")).Json())[0].GetProperty("susar").GetBoolean());

        // 0.90 CIOMS form: medicine details, PDF (protected by policy), Outlook draft to Medsafe CARM recorded as sent; email needs the mail server
        Assert.Equal(HttpStatusCode.BadRequest, (await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/drug", new { therapyFrom = "2026-01-10", therapyTo = "2026-01-09", dechallenge = "Yes", rechallenge = "Unknown" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/drug", new { suspectDrug = "Drug X", dose = "10 mg", route = "Oral", therapyFrom = "2026-01-10", dechallenge = "Yes", rechallenge = "NotApplicable" })).StatusCode);
        Assert.Equal("Drug X", (await (await research.GetAsync($"/api/trialsafety/{aeId}")).Json()).GetProperty("suspectDrug").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync($"/api/trialsafety/{aeId}/cioms", new { followUp = false, export = new { protect = true, password = "Cioms-Test-2026!" } })).StatusCode);
        var cioms = await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/cioms", new { followUp = false, export = new { protect = true, password = "Cioms-Test-2026!" } });
        Assert.Equal(HttpStatusCode.OK, cioms.StatusCode);
        Assert.Equal("application/pdf", cioms.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.BadRequest, (await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/cioms/email", new { to = "not an address", reportTo = "Regulator", followUp = false, draft = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/cioms/email", new { to = "carmreport@health.govt.nz", reportTo = "Regulator", followUp = false, draft = false })).StatusCode); // email off
        var draft = await research.PostAsJsonAsync($"/api/trialsafety/{aeId}/cioms/email", new { to = "carmreport@health.govt.nz", reportTo = "Regulator", followUp = false, draft = true });
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        var eml = await draft.Content.ReadAsStringAsync();
        Assert.Contains("carmreport@health.govt.nz", eml);
        Assert.Contains("X-Unsent: 1", eml);
        var row = (await (await research.GetAsync($"/api/trialsafety?studyId={sid}")).Json())[0];
        Assert.True(row.GetProperty("regulatorSent").GetBoolean());
        Assert.Contains(row.GetProperty("reports").EnumerateArray(), r => r.GetProperty("method").GetString() == "Outlook draft" && r.GetProperty("recipient").GetString() == "carmreport@health.govt.nz");

        // Trial medicines: nurses can't see kits; only pharmacists and doctors unblind
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync($"/api/trialmeds/kits?studyId={sid}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pharm.PostAsJsonAsync("/api/trialmeds/receive", new { studyId = sid, kitNumbers = new[] { "W1", "W2" }, treatment = "Drug X", units = 1, location = "Fridge" })).StatusCode);
        var kit = (await (await pharm.GetAsync($"/api/trialmeds/kits?studyId={sid}")).Json())[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await pharm.PostAsJsonAsync($"/api/trialmeds/kits/{kit}/dispense", new { participantId = part })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await research.PostAsJsonAsync($"/api/trialmeds/kits/{kit}/unblind", new { reason = "Emergency – need to know" })).StatusCode);
        var unb = await surgeon.PostAsJsonAsync($"/api/trialmeds/kits/{kit}/unblind", new { reason = "Emergency – need to know" });
        Assert.Equal("Drug X", (await unb.Json()).GetProperty("treatment").GetString());

        // Biobank: withdrawal flags samples at once
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/biobank", new { participantId = part, kind = "Serum", futureUse = true, freezer = "F1", position = "A1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/biobank/consent-check", new { })).StatusCode);

        // Finance: finance staff and research only
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync($"/api/researchfinance/summary?studyId={sid}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync("/api/researchfinance/lines", new { studyId = sid, item = "Per participant", kind = "PerParticipant", amount = 500, quantity = 10 })).StatusCode);
        Assert.Equal(5000m, (await (await research.GetAsync($"/api/researchfinance/summary?studyId={sid}")).Json()).GetProperty("budget").GetDecimal());

        // Research data: exports, monitor access to one study only, TRE
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/researchdata/redcap", new { studyId = sid, withVisits = false, export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/researchdata/redcap", new { studyId = sid, withVisits = false, export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await research.PostAsJsonAsync("/api/researchdata/odm", new { studyId = sid, withVisits = true, export = new { protect = true, password = "Correct-Horse-Battery-1" } })).StatusCode);
        var until = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(HttpStatusCode.BadRequest, (await privacy.PostAsJsonAsync("/api/researchdata/monitors", new { studyId = sid, userName = "r2nurse", organisation = "CRO", until })).StatusCode); // not a monitor
        Assert.Equal(HttpStatusCode.Forbidden, (await research.PostAsJsonAsync("/api/researchdata/monitors", new { studyId = sid, userName = "r2mon", organisation = "CRO", until })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.PostAsJsonAsync("/api/researchdata/monitors", new { studyId = sid, userName = "r2mon", organisation = "CRO", until })).StatusCode);
        var views = await (await monitor.GetAsync("/api/researchdata/monitor")).Json();
        Assert.Equal("HW", views[0].GetProperty("participants")[0].GetProperty("initials").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await monitor.GetAsync("/api/studies")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await monitor.GetAsync($"/api/patients/{pid}")).StatusCode);
        var proj = (await (await research.PostAsJsonAsync("/api/researchdata/projects", new { title = "Counts", purpose = "Planning", studyId = sid })).Json()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await privacy.PostAsJsonAsync($"/api/researchdata/projects/{proj}/decide", new { approve = true, until })).StatusCode);
        var counts = await (await research.PostAsJsonAsync($"/api/researchdata/projects/{proj}/query", new { population = "study", groupBy = new[] { "sex" } })).Json();
        Assert.Equal(1, counts.GetProperty("suppressed").GetInt32());

        // Withdrawal with "remove all" flags the sample for destruction straight away.
        var end = await (await research.PostAsJsonAsync($"/api/studies/participants/{part}/end", new { status = "Withdrawn", on = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(13)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), scope = "RemoveAll", reason = "Changed mind" })).Json();
        Assert.True(end.TryGetProperty("samples", out var flagged), end.ToString());
        Assert.Equal(1, flagged.GetInt32());
    }
}
