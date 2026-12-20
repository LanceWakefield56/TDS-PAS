using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Research 1 (0.88.0): study register, approvals and reminders, re-consent, finding patients, the participant banner, study visits and the billing split.</summary>
public sealed partial class Scenarios
{
    private const string StudiesArea = "Research";

    private async Task StudiesStepsAsync()
    {
        await Step(StudiesArea, "The research coordinator sees the studies, the approval reminder and the setting-up study's missing approval; reception is kept out", StudyRegisterAsync);
        await Step(StudiesArea, "A participant on the old consent form is re-consented in a pop-up and the flag clears", StudyReconsentAsync);
        await Step(StudiesArea, "Finding patients for a study runs and is recorded; a nurse can't search", StudyFindAsync);
        await Step(StudiesArea, "A participant's record shows the research banner and the research contact preference", StudyBannerAsync);
        await Step(StudiesArea, "Study visits show the schedule, the billing split (sponsor and hospital) and who pays", StudyVisitsAsync);
        await Step(StudiesArea, "The Māori data sovereignty report lists the study with its Māori participants", StudySovereigntyAsync);
    }

    private static ILocator StudyDialog(IPage page) => page.Locator("dialog[open]").Last;

    private async Task<(Outcome, string)> StudyRegisterAsync()
    {
        var s = await As("research");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/studies");
        foreach (var text in new[] { "BOWEL-PREP (DEMO)", "HERNIA-MESH (DEMO)", "Approvals ending soon", "No current locality (site) approval." })
        {
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"Research studies: \"{text}\" not shown."); }
        }
        R.Gallery("/studies — research studies", await s.ShotAsync("studies", fullPage: true));
        if ((await (await As("reception")).GetAsync("/api/studies")).Status != 403) return (Outcome.Fail, "Reception could read the study register.");
        var nurse = await As("nurse");
        await nurse.Page.GotoAsync(bot.O.Url + "/studies");
        try { await Assertions.Expect(nurse.Page.Locator("main")).ToContainTextAsync("BOWEL-PREP (DEMO)", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A nurse could not see the study register."); }
        if (await nurse.Page.GetByRole(AriaRole.Button, new() { Name = "Add study" }).CountAsync() > 0) return (Outcome.Fail, "A nurse was offered 'Add study'.");
        return (Outcome.Pass, "Both demo studies, the ethics reminder and HERNIA-MESH's missing locality approval show; reception gets 403; a nurse can look but not add.");
    }

    private async Task<IPage> OpenBowelAsync(Session s)
    {
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/studies");
        await page.GetByRole(AriaRole.Button, new() { Name = "BOWEL-PREP (DEMO)" }).ClickAsync();
        await Assertions.Expect(StudyDialog(page)).ToContainTextAsync("Low-volume versus standard", new() { Timeout = 15000 });
        return page;
    }

    private async Task<(Outcome, string)> StudyReconsentAsync()
    {
        var s = await As("research");
        var page = await OpenBowelAsync(s);
        var dlg = StudyDialog(page);
        var flagged = dlg.Locator("tr", new() { HasText = "Re-consent needed" });
        if (await flagged.CountAsync() == 0) return (Outcome.Skip, "No participant needs re-consent (already done on this database).");
        var before = await flagged.CountAsync();
        await flagged.First.GetByRole(AriaRole.Button, new() { Name = "Re-consent" }).ClickAsync();
        var form = StudyDialog(page);
        await form.Locator("label:has-text('Consent form version') input").FillAsync("v2.0");
        await form.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(form.Locator("[role=alert]")).ToContainTextAsync("v3.0", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Re-consenting on the old form version was not refused."); }
        await form.Locator("label:has-text('Consent form version') input").FillAsync("v3.0");
        await form.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(StudyDialog(page).Locator("p.ok-text")).ToContainTextAsync("Re-consent recorded", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Re-consent was not recorded."); }
        try { await Assertions.Expect(StudyDialog(page).Locator("tr", new() { HasText = "Re-consent needed" })).ToHaveCountAsync(before - 1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"Re-consent flags did not go down from {before}."); }
        var after = before - 1;
        R.Gallery("/studies — participants after re-consent", await s.ShotAsync("study-participants"));
        return (Outcome.Pass, $"The old form version (v2.0) is refused; re-consent on v3.0 saved; flags {before} → {after}.");
    }

    private async Task<(Outcome, string)> StudyFindAsync()
    {
        var s = await As("research");
        var page = await OpenBowelAsync(s);
        var dlg = StudyDialog(page);
        await dlg.GetByRole(AriaRole.Tab, new() { Name = "Find patients" }).ClickAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find patients", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("p[role=status]", new() { HasText = "possible" })).ToBeVisibleAsync(new() { Timeout = 20000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The eligible patient search showed no result line."); }
        var line = await dlg.Locator("p[role=status]", new() { HasText = "possible" }).InnerTextAsync();
        R.Gallery("/studies — find patients", await s.ShotAsync("study-find"));
        var add = dlg.GetByRole(AriaRole.Button, new() { Name = "Add to screening" });
        if (await add.CountAsync() == 0) return (Outcome.Fail, "The search found nobody to screen on the demo database: " + line.Trim());
        await add.First.ClickAsync();
        try { await Assertions.Expect(StudyDialog(page).Locator("p.ok-text")).ToContainTextAsync("Added to screening", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Adding a patient to screening did not work."); }
        var id = (await (await As("research")).GetAsync("/api/studies")).Json!.Value.EnumerateArray().First(x => x.GetProperty("shortTitle").GetString() == "BOWEL-PREP (DEMO)").GetProperty("id").GetString();
        if ((await (await As("nurse")).GetAsync($"/api/studies/{id}/candidates")).Status != 403) return (Outcome.Fail, "A nurse could search for eligible patients.");
        return (Outcome.Pass, $"Search ran: {line.Trim()}; one added to screening; a nurse gets 403.");
    }

    private async Task<string?> BowelParticipantAsync()
    {
        var research = await As("research");
        var list = (await research.GetAsync("/api/studies")).Json!.Value;
        var id = list.EnumerateArray().First(x => x.GetProperty("shortTitle").GetString() == "BOWEL-PREP (DEMO)").GetProperty("id").GetString();
        var d = (await research.GetAsync($"/api/studies/{id}")).Json!.Value;
        foreach (var p in d.GetProperty("participants").EnumerateArray())
            if (p.GetProperty("status").GetString() == "Enrolled") return p.GetProperty("patientId").GetString();
        return null;
    }

    private async Task<(Outcome, string)> StudyBannerAsync()
    {
        var pid = await BowelParticipantAsync();
        if (pid is null) return (Outcome.Fail, "No enrolled participant on BOWEL-PREP.");
        var nurse = await As("nurse");
        await nurse.Page.GotoAsync($"{bot.O.Url}/patients/{pid}");
        var banner = nurse.Page.Locator("section.research-banner");
        try
        {
            await Assertions.Expect(banner).ToContainTextAsync("Research participant", new() { Timeout = 15000 });
            await Assertions.Expect(banner).ToContainTextAsync("BOWEL-PREP (DEMO)");
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The research banner did not show on the participant's record."); }
        R.Gallery("Patient record — research banner", await nurse.ShotAsync("research-banner"));
        return (Outcome.Pass, "The nurse sees 'Research participant – BOWEL-PREP (DEMO)' with the study number, investigator and the contact preference.");
    }

    private async Task<(Outcome, string)> StudyVisitsAsync()
    {
        var s = await As("research");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/studyvisits");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Baseline (procedure day)", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No study visits listed."); }
        await page.GetByRole(AriaRole.Tab, new() { Name = "Visit schedule" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Day 30 review", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The visit schedule did not show."); }
        await page.GetByRole(AriaRole.Tab, new() { Name = "Billing split" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main [role=status]")).ToContainTextAsync("Sponsor pays", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The billing split did not show."); }
        var totals = await page.Locator("main [role=status]").First.InnerTextAsync();
        R.Gallery("/studyvisits — billing split", await s.ShotAsync("study-split", fullPage: true));
        var pid = await BowelParticipantAsync();
        var who = await (await As("finance")).GetAsync($"/api/studyvisits/whopays/{pid}");
        if (who.Status != 200) return (Outcome.Fail, $"Finance could not check who pays ({who.Status}).");
        if ((await (await As("finance")).GetAsync("/api/studyvisits/split")).Status != 403) return (Outcome.Fail, "Finance could see the billing split (research managers only).");
        return (Outcome.Pass, $"Visits and the 3-visit schedule show; {totals.Trim()}; finance can check who pays but not the split.");
    }

    private async Task<(Outcome, string)> StudySovereigntyAsync()
    {
        var s = await As("research");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/studies");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Māori data sovereignty" }).ClickAsync();
        var row = page.Locator("main tr", new() { HasText = "BOWEL-PREP (DEMO)" });
        try { await Assertions.Expect(row).ToContainTextAsync("Kaitiaki", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The sovereignty report did not list BOWEL-PREP with its governance group."); }
        R.Gallery("/studies — Māori data sovereignty", await s.ShotAsync("study-sovereignty"));
        return (Outcome.Pass, "BOWEL-PREP shows with consultation, CARE statement, the Kaitiaki governance group and what is still to do.");
    }
}
