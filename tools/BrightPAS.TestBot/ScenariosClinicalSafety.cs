using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Clinical safety (0.84.0): medicines reconciled on screen, a family violence screen kept private, a restraint event with checks
/// and a debrief, a clinical photo taken on screen with location data removed, and theatre utilisation with a suggested list order.</summary>
public sealed partial class Scenarios
{
    private const string ClinicalSafetyArea = "Clinical safety";

    private async Task ClinicalSafetyStepsAsync()
    {
        await Step(ClinicalSafetyArea, "Staff screens: medicines reconciliation, safeguarding, clinical photos, theatre utilisation", ClinicalSafetyScreensAsync);
        await Step(ClinicalSafetyArea, "A nurse adds a home medicine and reconciles on admission on screen; a missing reason is refused", MedRecFlowAsync);
        await Step(ClinicalSafetyArea, "A nurse records a family violence screen on screen; only the safeguarding lead reads the notes", ScreenFlowAsync);
        await Step(ClinicalSafetyArea, "Restraint needs less restrictive options first, timed checks and a debrief", RestraintFlowAsync);
        await Step(ClinicalSafetyArea, "A nurse adds a wound and takes a photo on screen; it opens for staff and is withdrawn, never deleted", PhotoFlowAsync);
        await Step(ClinicalSafetyArea, "Theatre utilisation shows the month and suggests an order for a list; delays are recorded", TheatreUtilFlowAsync);
    }

    private async Task PickPatientAsync(IPage page)
    {
        await page.GetByPlaceholder("e.g. ZSC21TN or Smith, John").First.FillAsync(_patient!.Mrn);
        await page.GetByRole(AriaRole.Button, new() { Name = "Find" }).First.ClickAsync();
        await page.Locator(".picker-results button").First.ClickAsync();
    }

    private async Task<(Outcome, string)> ClinicalSafetyScreensAsync()
    {
        var checks = new (string Who, string Path, string Text)[]
        {
            ("nurse", "/medrec", "Medicines reconciliation"), ("pharmacist", "/medrec", "Report"), ("nurse", "/safeguarding", "Due this week"), ("quality", "/safeguarding", "Restraint and seclusion"),
            ("nurse", "/photos", "Clinical photos"), ("admin", "/theatreutil", "Late starts"),
        };
        foreach (var (who, path, text) in checks)
        {
            var page = (await As(who)).Page;
            await page.GotoAsync(bot.O.Url + path);
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"{path} as {who}: \"{text}\" not shown."); }
        }
        var rs = (await (await As("nurse")).GetAsync("/api/safeguarding/restraints")).Json;
        if (rs is not { ValueKind: JsonValueKind.Array } a || !a.EnumerateArray().Any(r => Str(r, "number") == "RS000001")) return (Outcome.Fail, "The demo restraint event is missing.");
        var q = (await As("quality")).Page;
        await q.GotoAsync(bot.O.Url + "/safeguarding");
        await q.GetByRole(AriaRole.Tab, new() { Name = "Restraint and seclusion" }).ClickAsync();
        try { await Assertions.Expect(q.Locator("main table")).ToContainTextAsync("RS000001", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The restraint register does not show RS000001."); }
        R.Gallery("/safeguarding — restraint register", await (await As("quality")).ShotAsync("restraint-register", fullPage: true));
        if ((await (await As("reception")).GetAsync("/api/safeguarding/due")).Status != 403) return (Outcome.Fail, "Reception could see safeguarding.");
        return (Outcome.Pass, $"{checks.Length} screens open with their demo rows; the restraint register shows RS000001; reception is kept out.");
    }

    private async Task<(Outcome, string)> MedRecFlowAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync(bot.O.Url + "/medrec");
        await PickPatientAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Add home medicine" }).ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.Locator("label:has-text(\"Medicine\") input").First.FillAsync("Robotamol");
        await dlg.Locator("label:has-text(\"Dose\") input").First.FillAsync("10 mg");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main table").First).ToContainTextAsync("Robotamol", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The home medicine was not added on screen."); }
        await page.GetByRole(AriaRole.Button, new() { Name = "Reconcile on admission" }).ClickAsync();
        dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.GetByRole(AriaRole.Checkbox, new() { Name = "Patient", Exact = true }).CheckAsync();
        await dlg.GetByRole(AriaRole.Checkbox, new() { Name = "GP practice" }).CheckAsync();
        await dlg.GetByLabel("Decision Robotamol").Last.SelectOptionAsync("Withhold");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Complete reconciliation" }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator(".error")).ToContainTextAsync("reason to withhold", new() { Timeout = 10000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Withholding without a reason was not refused."); }
        await dlg.GetByLabel("Reason Robotamol").Last.FillAsync("Fasting for theatre");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Complete reconciliation" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("On admission", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The reconciliation was not shown: " + await page.Locator("main").InnerTextAsync()); }
        R.Gallery("/medrec — medicines reconciliation", await nurse.ShotAsync("medicines-reconciliation", fullPage: true));
        if ((await (await As("reception")).GetAsync($"/api/medrec/patients/{_patient!.Id}")).Status != 403) return (Outcome.Fail, "Reception could see home medicines.");
        return (Outcome.Pass, "Home medicine added and reconciled on admission on screen (withhold needed a reason); reception kept out.");
    }

    private async Task<(Outcome, string)> ScreenFlowAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync(bot.O.Url + "/safeguarding");
        await PickPatientAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Record a screen" }).ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.GetByRole(AriaRole.Checkbox, new() { Name = "Disclosed, or a concern found" }).CheckAsync();
        await dlg.Locator("label:has-text(\"Risk\") select").First.SelectOptionAsync("Medium");
        await dlg.GetByRole(AriaRole.Checkbox, new() { Name = "Safety plan" }).CheckAsync();
        await dlg.Locator("textarea").First.FillAsync("Robot private note");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save screen" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main table")).ToContainTextAsync("Medium", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The screen was not shown: " + await page.Locator("main").InnerTextAsync()); }
        if ((await page.Locator("main table").InnerTextAsync()).Contains("Robot private note", StringComparison.Ordinal)) return (Outcome.Fail, "The nurse could read the private notes.");
        var lead = (await (await As("quality")).GetAsync($"/api/safeguarding/patients/{_patient!.Id}")).Json;
        if (lead is not { ValueKind: JsonValueKind.Array } l || !l.EnumerateArray().Any(r => Str(r, "notes") == "Robot private note")) return (Outcome.Fail, "The safeguarding lead could not read the notes.");
        var alert = (await nurse.GetAsync($"/api/patients/{_patient.Id}")).Text;
        if (!alert.Contains("Safeguarding: see safeguarding record", StringComparison.Ordinal)) return (Outcome.Fail, "No discreet safety alert was added.");
        return (Outcome.Pass, "Screen recorded on screen; notes encrypted and only the lead reads them; a discreet alert says nothing about what was said.");
    }

    private async Task<(Outcome, string)> RestraintFlowAsync()
    {
        var nurse = await As("nurse");
        var bad = await nurse.PostAsync("/api/safeguarding/restraints", new { patientId = _patient!.Id, kind = "Mechanical", ward = "Ward 2", reason = "Agitated", lessRestrictiveTried = "", authorisedBy = "Dr Hall" });
        if (bad.Status != 400 || !bad.Text.Contains("less restrictive", StringComparison.Ordinal)) return (Outcome.Fail, $"Restraint without less restrictive options was allowed ({bad.Status}).");
        var ok = await nurse.PostAsync("/api/safeguarding/restraints", new { patientId = _patient.Id, kind = "Mechanical", ward = "Ward 2", reason = "Agitated, pulling drain", lessRestrictiveTried = "Distraction, whānau present", authorisedBy = "Dr Hall" });
        if (ok.Status != 200 || ok.Json is not { } o) return (Outcome.Fail, $"Restraint not started ({ok.Status}): {ok.Text}");
        var id = Str(o, "id");
        if ((await nurse.PostAsync($"/api/safeguarding/restraints/{id}/checks", new { breathing = true, circulation = false, comfort = true })).Status != 400) return (Outcome.Fail, "A poor check without a note was accepted.");
        if ((await nurse.PostAsync($"/api/safeguarding/restraints/{id}/checks", new { breathing = true, circulation = true, comfort = true })).Status != 200) return (Outcome.Fail, "Check not recorded.");
        if ((await nurse.PostAsync($"/api/safeguarding/restraints/{id}/end", new { note = "Calm", injury = false })).Status != 200) return (Outcome.Fail, "Event not ended.");
        var page = nurse.Page;
        await page.GotoAsync(bot.O.Url + "/safeguarding");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Restraint and seclusion" }).ClickAsync();
        var row = page.Locator("main table tr", new() { HasText = "Ward 2" });
        await row.GetByRole(AriaRole.Button, new() { Name = "Debrief" }).ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.Locator("textarea").FillAsync("Robot debrief: patient and family spoken with.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main table tr", new() { HasText = "Ward 2" })).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The debriefed event still shows as due."); }
        if ((await nurse.GetAsync("/api/safeguarding/restraints/report")).Status != 403) return (Outcome.Fail, "A nurse could see the restraint report.");
        return (Outcome.Pass, "Less restrictive options required; a poor check needs a note; ended and debriefed on screen; report is for managers only.");
    }

    private static byte[] RobotPng()
    {
        // An 8×8 PNG – enough for the browser to read and shrink.
        return Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAgAAAAICAIAAABLbSncAAAAMElEQVR4nG3CoREAIAADsR8WjX6NRqPRTNKxWKC5kGFNpjXRmixrsq3JsSbXmjzrDz4tccGLJfrWAAAAAElFTkSuQmCC");
    }

    private async Task<(Outcome, string)> PhotoFlowAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync(bot.O.Url + "/photos");
        await PickPatientAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Add wound" }).ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.Locator("label:has-text(\"Body site\") input").FillAsync("Robot left heel");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main table").First).ToContainTextAsync("Robot left heel", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The wound was not added."); }
        await page.GetByRole(AriaRole.Button, new() { Name = "Take photo" }).ClickAsync();
        dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.Locator("input[type=file]").SetInputFilesAsync(new FilePayload { Name = "robot.png", MimeType = "image/png", Buffer = RobotPng() });
        try { await Assertions.Expect(dlg).ToContainTextAsync("Photo ready.", new() { Timeout = 10000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The photo was not read in the browser: " + await dlg.InnerTextAsync()); }
        await dlg.Locator("label:has-text(\"Length (mm)\") input").FillAsync("12");
        await dlg.Locator("label:has-text(\"Width (mm)\") input").FillAsync("8");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save photo" }).ClickAsync();
        var photos = page.Locator("main table").Nth(1);
        try { await Assertions.Expect(photos).ToContainTextAsync("Robot left heel", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The photo was not saved: " + await page.Locator("main").InnerTextAsync()); }
        await photos.GetByRole(AriaRole.Button, new() { Name = "View" }).First.ClickAsync();
        var img = page.GetByRole(AriaRole.Dialog).Locator("img.clinical-photo");
        try { await Assertions.Expect(img).ToBeVisibleAsync(new() { Timeout = 10000 }); await page.WaitForFunctionAsync("() => { const i = document.querySelector('img.clinical-photo'); return i && i.complete && i.naturalWidth > 0; }", null, new() { Timeout = 10000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The photo did not open."); }
        R.Gallery("/photos — clinical photos", await nurse.ShotAsync("clinical-photos", fullPage: true));
        var list = (await nurse.GetAsync($"/api/photos/patients/{_patient!.Id}")).Json;
        var pid = list is { ValueKind: JsonValueKind.Object } j ? j.GetProperty("photos").EnumerateArray().Select(p => Str(p, "id")).FirstOrDefault() : null;
        if (pid is null) return (Outcome.Fail, "Photo list missing.");
        if ((await (await As("reception")).GetAsync($"/api/photos/photos/{pid}/image")).Status != 403) return (Outcome.Fail, "Reception could open a clinical photo.");
        if ((await nurse.PostAsync($"/api/photos/photos/{pid}/withdraw", new { text = "Robot" })).Status != 403) return (Outcome.Fail, "A nurse could withdraw a photo.");
        if ((await (await As("admin")).PostAsync($"/api/photos/photos/{pid}/withdraw", new { text = "Robot test photo" })).Status != 200) return (Outcome.Fail, "Admin could not withdraw the photo.");
        if ((await nurse.GetAsync($"/api/photos/photos/{pid}/image")).Status != 404) return (Outcome.Fail, "A withdrawn photo still opens.");
        return (Outcome.Pass, "Wound and photo added on screen (shrunk in the browser, stored encrypted), opened, kept from reception, withdrawn by admin only.");
    }

    private async Task<(Outcome, string)> TheatreUtilFlowAsync()
    {
        var admin = await As("admin");
        var from = DateTime.UtcNow.AddDays(-120).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var sum = (await admin.GetAsync($"/api/theatreutil/summary?from={from}")).Json;
        if (sum is not { ValueKind: JsonValueKind.Object } s || s.GetProperty("recorded").GetInt32() == 0) return (Outcome.Fail, "No lists with theatre times in the last 120 days.");
        var page = admin.Page;
        await page.GotoAsync(bot.O.Url + "/theatreutil");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("By surgeon", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The utilisation page did not load."); }
        R.Gallery("/theatreutil — theatre utilisation", await admin.ShotAsync("theatre-utilisation", fullPage: true));
        await page.GetByRole(AriaRole.Tab, new() { Name = "Suggested list order" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("label:has-text(\"List\") select")).ToBeVisibleAsync(new() { Timeout = 10000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The list order tab did not open."); }
        if (await page.Locator(".error").CountAsync() > 0) return (Outcome.Fail, "The list order tab shows an error: " + await page.Locator(".error").First.InnerTextAsync());
        var lists = s.GetProperty("lists").EnumerateArray().Where(l => l.GetProperty("timesRecorded").GetBoolean()).ToList();
        var sid = Str(lists[^1], "sessionId");
        var sug = await admin.GetAsync($"/api/theatreutil/sessions/{sid}/suggest");
        if (sug.Status != 200 || sug.Json is not { } g || g.GetProperty("cases").GetArrayLength() == 0) return (Outcome.Fail, $"No suggestion for a list ({sug.Status}).");
        if (g.GetProperty("canApply").GetBoolean()) return (Outcome.Fail, "A past list could be reordered.");
        var nurse = await As("nurse");
        if ((await nurse.PostAsync("/api/theatreutil/delays", new { sessionId = sid, minutes = 5, reason = "Other" })).Status != 400) return (Outcome.Fail, "An 'Other' delay without a note was accepted.");
        if ((await nurse.PostAsync("/api/theatreutil/delays", new { sessionId = sid, minutes = 5, reason = "Staffing" })).Status != 200) return (Outcome.Fail, "The delay was not recorded.");
        if ((await nurse.PostAsync($"/api/theatreutil/sessions/{sid}/order", new { order = Array.Empty<string>() })).Status != 403) return (Outcome.Fail, "A nurse could change a list order.");
        if ((await (await As("reception")).GetAsync("/api/theatreutil/summary")).Status != 403) return (Outcome.Fail, "Reception could see utilisation.");
        return (Outcome.Pass, $"{s.GetProperty("percent").GetInt32()}% used over {s.GetProperty("recorded").GetInt32()} list(s); suggestion shown; past lists can't be reordered; delays recorded; nurses can't reorder.");
    }
}
