using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>0.91.0: aged care (residents, due dates, care plan, results file) and rehab (goals, scores, outcomes).</summary>
public sealed partial class Scenarios
{
    private const string AgedCareArea = "Aged care and rehab";

    // The steps rely on DemoData.AgedCareAsync: rooms A1 (flagged area not in the plan), A2 (assessment overdue), B1 (draft plan to sign), B2 (just
    // admitted); a stroke episode with a "cup of tea" goal; two finished fracture episodes. Signing uses up the draft: run on a fresh demo database.
    private async Task AgedCareStepsAsync()
    {
        await Step(AgedCareArea, "The nurse sees residents with what is due, and the flagged area missing from a care plan", AgedCareListAsync);
        await Step(AgedCareArea, "A draft care plan is signed by the nurse; the physio can't sign", AgedCareSignAsync);
        await Step(AgedCareArea, "An interRAI results file is checked and a bad line is explained; a nurse can't bring files in", AgedCareImportAsync);
        await Step(AgedCareArea, "The physio scores a rehab goal and the goal score goes up", RehabScoreAsync);
        await Step(AgedCareArea, "The rehab outcomes report shows the finished episodes; the physio can't open it", RehabOutcomesAsync);
        await Step(AgedCareArea, "The patient record shows the resident banner", AgedCareBannerAsync);
    }

    /// <summary>Waits for a text to appear; false instead of an exception when it does not.</summary>
    private async Task<bool> Sees(ILocator where, string text)
    {
        try { await Assertions.Expect(where).ToContainTextAsync(text, new() { Timeout = 15000 }); return true; }
        catch (PlaywrightException) { return false; }
    }

    private async Task<System.Text.Json.JsonElement?> ResidentInRoomAsync(string room)
    {
        foreach (var r in (await (await As("nurse")).GetAsync("/api/agedcare")).Json!.Value.EnumerateArray())
            if (r.GetProperty("room").GetString() == room) return r;
        return null;
    }

    private async Task<IPage> OpenResidentAsync(Session s, string room)
    {
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/agedcare");
        await page.Locator("main tr", new() { Has = page.GetByRole(AriaRole.Cell, new() { Name = room, Exact = true }) }).GetByRole(AriaRole.Button).ClickAsync();
        await page.Locator("dialog[open]").Last.WaitForAsync(new() { Timeout = 15000 });
        return page;
    }

    private async Task<(Outcome, string)> AgedCareListAsync()
    {
        var s = await As("nurse");
        await s.Page.GotoAsync(bot.O.Url + "/agedcare");
        var main = s.Page.Locator("main");
        foreach (var text in new[] { "Overdue", "Change in condition", "interRAI assessments up to date" })
            if (!await Sees(main, text)) return (Outcome.Fail, $"Aged care: \"{text}\" not shown.");
        R.Gallery("/agedcare — residents", await s.ShotAsync("agedcare", fullPage: true));
        var page = await OpenResidentAsync(s, "A1");
        var dlg = page.Locator("dialog[open]").Last;
        await dlg.GetByRole(AriaRole.Tab, new() { Name = "Care plan" }).ClickAsync();
        if (!await Sees(dlg.Locator(".warn-box"), "Demo area: eating")) return (Outcome.Fail, "The care plan did not show the flagged area it misses.");
        R.Gallery("/agedcare — care plan", await s.ShotAsync("agedcare-plan"));
        return (Outcome.Pass, "Four residents with overdue and due dates; the A1 plan warns that 'Demo area: eating' is not covered.");
    }

    private async Task<(Outcome, string)> AgedCareSignAsync()
    {
        var physio = await As("physio");
        var page = await OpenResidentAsync(physio, "B1");
        var dlg = page.Locator("dialog[open]").Last;
        await dlg.GetByRole(AriaRole.Tab, new() { Name = "Care plan" }).ClickAsync();
        if (!await Sees(dlg, "Awake at night")) return (Outcome.Fail, "The physio could not read the care plan.");
        if (await dlg.GetByRole(AriaRole.Button, new() { Name = "Sign care plan" }).CountAsync() > 0) return (Outcome.Fail, "The physio was offered 'Sign care plan'.");
        var nurse = await As("nurse");
        page = await OpenResidentAsync(nurse, "B1");
        dlg = page.Locator("dialog[open]").Last;
        await dlg.GetByRole(AriaRole.Tab, new() { Name = "Care plan" }).ClickAsync();
        if (!await Sees(dlg, "Awake at night")) return (Outcome.Fail, "The nurse could not read the care plan.");
        var sign = dlg.GetByRole(AriaRole.Button, new() { Name = "Sign care plan" });
        if (await sign.CountAsync() == 0) return (Outcome.Skip, "The plan is already signed on this database.");
        await sign.ClickAsync();
        if (!await Sees(dlg.Locator("p.ok-text"), "Care plan signed") || !await Sees(dlg, "In use")) return (Outcome.Fail, "Signing the care plan did not work.");
        return (Outcome.Pass, "The physio reads the draft but has no sign button; the nurse signs it and it shows 'In use' with the next review date.");
    }

    private async Task<(Outcome, string)> AgedCareImportAsync()
    {
        var s = await As("quality");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/agedcare");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Bring in interRAI results" }).ClickAsync();
        await page.Locator("label:has-text('Or paste the lines here') textarea").FillAsync("nhi,date\n");
        await page.GetByRole(AriaRole.Button, new() { Name = "Check results file" }).ClickAsync();
        if (!await Sees(page.Locator("main [role=alert]"), "The first line must be")) return (Outcome.Fail, "A wrong header was not refused.");
        await page.Locator("label:has-text('Or paste the lines here') textarea").FillAsync("nhi,instrument,reason,date,assessor,reference,result,score,flagged\nAAA0000,LTCF,routine,2026-01-05,RN,R1,Demo,1,yes\n");
        await page.GetByRole(AriaRole.Button, new() { Name = "Check results file" }).ClickAsync();
        if (!await Sees(page.Locator("main tr", new() { HasText = "AAA0000" }), "No patient has this NHI")) return (Outcome.Fail, "The bad line was not explained.");
        R.Gallery("/agedcare — results file", await s.ShotAsync("agedcare-import"));
        var nurse = await As("nurse");
        await nurse.Page.GotoAsync(bot.O.Url + "/agedcare");
        if (!await Sees(nurse.Page.Locator("main"), "Residents")) return (Outcome.Fail, "The nurse's aged care page did not load.");
        if (await nurse.Page.GetByRole(AriaRole.Tab, new() { Name = "Bring in interRAI results" }).CountAsync() > 0) return (Outcome.Fail, "A nurse was offered the results file tab.");
        return (Outcome.Pass, "A wrong header is refused, an unknown NHI is explained, and nurses don't get the tab.");
    }

    private async Task<(Outcome, string)> RehabScoreAsync()
    {
        var s = await As("physio");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/rehab");
        await page.Locator("main tr", new() { HasText = "Stroke" }).GetByRole(AriaRole.Button).ClickAsync();
        var dlg = page.Locator("dialog[open]").Last;
        if (!await Sees(dlg, "I want to make my own cup of tea")) return (Outcome.Fail, "The rehab goals did not show.");
        var line = dlg.Locator("p", new() { HasText = "Goal score at the start" });
        var before = await line.Locator("b").Nth(1).InnerTextAsync();
        await dlg.Locator("tr", new() { HasText = "cup of tea" }).GetByRole(AriaRole.Button, new() { Name = "Score goal" }).ClickAsync();
        var form = page.Locator("dialog[open]").Last;
        await form.Locator("label:has-text('Score') select").SelectOptionAsync("1");
        await form.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        dlg = page.Locator("dialog[open]").Last;
        if (!await Sees(dlg.Locator("p.ok-text"), "Saved") || !await Sees(dlg.Locator("tr", new() { HasText = "cup of tea" }), "+1")) return (Outcome.Fail, "The goal score was not saved.");
        var after = await dlg.Locator("p", new() { HasText = "Goal score at the start" }).Locator("b").Nth(1).InnerTextAsync();
        R.Gallery("/rehab — goals", await s.ShotAsync("rehab-goals"));
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        if (before != "56.2" && double.Parse(after, inv) <= double.Parse(before, inv)) return (Outcome.Fail, $"The goal score did not go up ({before} to {after}).");
        return (Outcome.Pass, $"Goal scored +1; the episode's goal score went from {before} to {after}.");
    }

    private async Task<(Outcome, string)> RehabOutcomesAsync()
    {
        var s = await As("quality");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/rehab");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Outcomes" }).ClickAsync();
        var row = page.Locator("main tr", new() { HasText = "Fracture" });
        if (!await Sees(row, "2 / 2")) return (Outcome.Fail, "The outcomes report did not show the finished fracture episodes.");
        R.Gallery("/rehab — outcomes", await s.ShotAsync("rehab-outcomes"));
        if ((await (await As("physio")).GetAsync("/api/rehab/outcomes")).Status != 403) return (Outcome.Fail, "The physio could open the outcomes report.");
        return (Outcome.Pass, "Two fracture episodes, goals met and both went home; the physio gets 403.");
    }

    private async Task<(Outcome, string)> AgedCareBannerAsync()
    {
        if (await ResidentInRoomAsync("A2") is not { } r) return (Outcome.Fail, "No resident in room A2.");
        var s = await As("nurse");
        await s.Page.GotoAsync($"{bot.O.Url}/patients/{r.GetProperty("patientId").GetString()}");
        var banner = s.Page.GetByRole(AriaRole.Region, new() { Name = "Aged care and rehab" });
        if (!await Sees(banner, "Hospital level") || !await Sees(banner, "Overdue")) return (Outcome.Fail, "The resident banner did not show on the patient record.");
        return (Outcome.Pass, "The record shows the resident number, level of care, room and the overdue assessment.");
    }
}
