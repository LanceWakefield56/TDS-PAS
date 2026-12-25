using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Interoperability (0.75.0): a nurse shares a summary, received summaries are listed for review, codes are looked up and
/// checked on screen, and an openEHR composition is made.</summary>
public sealed partial class Scenarios
{
    private const string InteropArea = "Interoperability (record exchange, terminology, openEHR)";

    private async Task InteropStepsAsync()
    {
        await Step(InteropArea, "A nurse shares a patient summary; an opted-out patient's summary is refused", ShareSummaryAsync);
        await Step(InteropArea, "Received summaries are listed with what they say, and reviewed", ReceivedSummaryAsync);
        await Step(InteropArea, "A code is checked against a value set and translated to ICD-10 on the terminology screen", TerminologyCheckAsync);
        await Step(InteropArea, "An openEHR allergy list composition is made for a patient", OpenEhrComposeAsync);
    }

    private async Task<(Outcome, string)> ShareSummaryAsync()
    {
        var n = await As("nurse");
        var demo = await n.GetAsync("/api/exchange/shares");
        if (demo.Json is not { } d || d.GetArrayLength() == 0) return (Outcome.Fail, "No demo share.");
        var pid = d[0].GetProperty("patientId").GetGuid();
        var s = await n.PostAsync("/api/exchange/shares", new { patientId = pid, kind = "Summary" });
        if (s.Status != 200) return (Outcome.Fail, $"The summary was refused ({s.Status}): {s.Text}");
        var count = (await n.GetAsync($"/api/exchange/patients/{pid}")).Json?.GetProperty("shares").GetArrayLength() ?? 0;
        var other = (await n.GetAsync("/api/community/active")).Json?.EnumerateArray().Select(x => x.GetProperty("enrolment").GetProperty("patientId").GetGuid()).FirstOrDefault(x => x != pid);
        if (other is not { } o || o == Guid.Empty) return (Outcome.Fail, "No second demo patient.");
        if ((await n.PostAsync($"/api/exchange/patients/{o}/optout", new { optOut = true, reason = "Robot check" })).Status != 200) return (Outcome.Fail, "The opt-out could not be recorded.");
        var refused = await n.PostAsync("/api/exchange/shares", new { patientId = o, kind = "Summary" });
        await n.PostAsync($"/api/exchange/patients/{o}/optout", new { optOut = false });
        if (refused.Status != 400 || !refused.Text.Contains("opted out", StringComparison.Ordinal)) return (Outcome.Fail, $"An opted-out patient's summary was not refused ({refused.Status}).");
        return (Outcome.Pass, $"Summary made ({count} share(s) for the patient, files only while sending is off); opted-out patient refused.");
    }

    private async Task<(Outcome, string)> ReceivedSummaryAsync()
    {
        var n = await As("nurse");
        var inbox = await n.GetAsync("/api/exchange/inbox?all=true");
        if (inbox.Status != 200 || inbox.Json is not { } j || j.GetArrayLength() < 2) return (Outcome.Fail, "The demo received summaries are missing.");
        var gp = j.EnumerateArray().FirstOrDefault(r => r.GetProperty("item").GetProperty("summary").GetString()!.Contains("Metformin", StringComparison.Ordinal));
        if (gp.ValueKind == System.Text.Json.JsonValueKind.Undefined) return (Outcome.Fail, "The GP summary does not list the medicine.");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/exchange?tab=inbox");
        try { await Assertions.Expect(page.Locator("tbody")).ToContainTextAsync("Allergy: Codeine", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The received summaries screen does not show the allergy."); }
        var item = gp.GetProperty("item");
        if (item.GetProperty("status").GetString() == "New" && item.GetProperty("patientId").ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            var rv = await n.PostAsync($"/api/exchange/inbox/{item.GetProperty("id").GetGuid()}/review", new { accept = true, note = "Robot read" });
            if (rv.Status != 200) return (Outcome.Fail, $"Review refused ({rv.Status}): {rv.Text}");
        }
        return (Outcome.Pass, $"{j.GetArrayLength()} summaries listed with allergies, medicines and problems; matched by {item.GetProperty("matchedBy").GetString()}.");
    }

    private async Task<(Outcome, string)> TerminologyCheckAsync()
    {
        var page = (await As("nurse")).Page;
        await page.GotoAsync($"{bot.O.Url}/terminology?tab=check");
        try
        {
            await page.GetByLabel("Code system").SelectOptionAsync("LOCAL");
            await page.GetByLabel("Code", new() { Exact = true }).FillAsync("PROB-ASTH");
            await page.GetByLabel("Value set (optional)").SelectOptionAsync("Respiratory problems");
            await page.GetByLabel("Translate to (optional)").SelectOptionAsync("ICD10");
            await page.GetByRole(AriaRole.Button, new() { Name = "Check", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("main .notice[role=status]")).ToContainTextAsync("J45", new() { Timeout = 15000 });
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The code check did not show the translation: " + string.Join(" ", await page.Locator("main [role=alert], main .notice").AllInnerTextsAsync())); }
        var shown = await page.Locator("main .notice[role=status]").InnerTextAsync();
        if (!shown.StartsWith('✓')) return (Outcome.Fail, "Asthma was not valid in the respiratory value set: " + shown);
        var old = await (await As("nurse")).GetAsync("/api/terminology/validate?system=LOCAL&code=PROB-OLD");
        if (old.Json?.GetProperty("valid").GetBoolean() != false) return (Outcome.Fail, "An inactive code was accepted.");
        return (Outcome.Pass, "Asthma valid in the respiratory value set (under a member code), maps to ICD-10 J45; inactive code refused.");
    }

    private async Task<(Outcome, string)> OpenEhrComposeAsync()
    {
        var dr = await As("hreid");
        var recent = await dr.GetAsync("/api/openehr/compositions");
        if (recent.Json is not { } r || r.GetProperty("compositions").GetArrayLength() == 0) return (Outcome.Fail, "No demo compositions.");
        var pid = r.GetProperty("compositions")[0].GetProperty("patientId").GetGuid();
        var c = await dr.PostAsync("/api/openehr/compositions", new { patientId = pid, template = "BrightPAS Adverse Reaction List.v1" });
        if (c.Status != 200) return (Outcome.Fail, $"The composition was refused ({c.Status}): {c.Text}");
        var after = await dr.GetAsync($"/api/openehr/compositions?patient={pid}");
        var ehr = after.Json?.GetProperty("ehr").GetProperty("ehrId").GetString();
        return ehr is null ? (Outcome.Fail, "The patient has no EHR id.") : (Outcome.Pass, $"Composition made for EHR {ehr[..8]}…; kept as a file while sending is off.");
    }
}
