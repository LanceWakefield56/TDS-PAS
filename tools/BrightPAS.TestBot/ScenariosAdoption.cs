using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>People-proofing and adoption (0.79.0): security lessons, reporting something suspicious, practice emails, training, helpdesk, data migration and finance files.</summary>
public sealed partial class Scenarios
{
    private const string AdoptionArea = "Security awareness, training, helpdesk, migration and finance links";

    private async Task AdoptionStepsAsync()
    {
        await Step(AdoptionArea, "A nurse sees their security lessons; a wrong quiz is not a pass", LessonsAsync);
        await Step(AdoptionArea, "Reception reports a suspicious phone call from the top bar; it becomes an IT ticket", ReportSuspiciousAsync);
        await Step(AdoptionArea, "The privacy officer sets up a practice phishing email and sees everyone's progress", PracticeCampaignAsync);
        await Step(AdoptionArea, "Staff see their required training courses", TrainingAsync);
        await Step(AdoptionArea, "An administrator checks an old-system patient file before importing", MigrationCheckAsync);
        await Step(AdoptionArea, "Finance sees the Oracle/SAP/Workday file screen", ErpAsync);
    }

    private async Task<(Outcome, string)> LessonsAsync()
    {
        var n = await As("nurse");
        var list = await n.GetAsync("/api/awareness/lessons");
        if (list.Status != 200 || list.Json is not { } j) return (Outcome.Fail, $"Lessons refused ({list.Status}).");
        var lesson = await n.GetAsync("/api/awareness/lessons/phishing");
        var count = lesson.Json?.GetProperty("questions").GetArrayLength() ?? 0;
        var wrong = await n.PostAsync("/api/awareness/lessons/phishing", new { answers = Enumerable.Repeat(-1, count).ToArray() });
        if (wrong.Status != 200 || wrong.Json?.GetProperty("passed").GetBoolean() != false) return (Outcome.Fail, $"Blank answers were not marked as a fail ({wrong.Status}): {wrong.Text}");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/awareness");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync("Spotting fake emails", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The lessons screen does not list the fake-email lesson."); }
        return (Outcome.Pass, $"{j.GetProperty("lessons").GetArrayLength()} lessons, {j.GetProperty("overdue").GetInt32()} due.");
    }

    private async Task<(Outcome, string)> ReportSuspiciousAsync()
    {
        var page = (await As("reception")).Page;
        await page.GotoAsync($"{bot.O.Url}/");
        await page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Report something suspicious" }).ClickAsync();
        var dlg = page.Locator("dialog[open]");
        await dlg.Locator("select").SelectOptionAsync("Phone");
        await dlg.Locator("textarea").FillAsync("Robot test: caller said they were IT and asked for my authenticator code.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Send report" }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("[role=status]")).ToContainTextAsync("HD-", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No ticket number shown after reporting."); }
        var text = await dlg.Locator("[role=status]").InnerTextAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        var all = await (await As("admin")).GetAsync("/api/helpdesk/tickets?all=true&open=true");
        return all.Text.Contains("Suspicious phone reported", StringComparison.Ordinal) ? (Outcome.Pass, text.Trim()) : (Outcome.Fail, "IT cannot see the security ticket.");
    }

    private async Task<(Outcome, string)> PracticeCampaignAsync()
    {
        var p = await As("privacy");
        var c = await p.PostAsync("/api/awareness/campaigns", new { name = "Robot practice", template = "mailbox", role = (string?)null });
        if (c.Status != 200) return (Outcome.Fail, $"Practice email refused ({c.Status}): {c.Text}");
        var page = p.Page;
        await page.GotoAsync($"{bot.O.Url}/awareness?tab=progress");
        try { await Assertions.Expect(page.Locator("main table tbody tr").First).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The staff progress table is empty."); }
        var nurse = await (await As("nurse")).GetAsync("/api/awareness/progress");
        if (nurse.Status != 403) return (Outcome.Fail, $"A nurse could see everyone's progress ({nurse.Status}).");
        return (Outcome.Pass, $"Practice email for {c.Json?.GetProperty("people")} people; staff can't see others' progress.");
    }

    private async Task<(Outcome, string)> TrainingAsync()
    {
        var n = await As("nurse");
        var mine = await n.GetAsync("/api/training/courses");
        if (mine.Status != 200 || mine.Json is not { } j) return (Outcome.Fail, $"Courses refused ({mine.Status}).");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/training");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("BrightPAS", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The training screen shows no courses."); }
        return (Outcome.Pass, $"{j.GetProperty("courses").GetArrayLength()} courses, {j.GetProperty("overdue").GetInt32()} to do.");
    }

    private async Task<(Outcome, string)> MigrationCheckAsync()
    {
        var a = await As("admin");
        var r = await a.PostAsync("/api/migration/check", new { fileName = "robot-old-system.csv", text = "surname,first_name,dob,sex,legacy_id\nRobot,Test,1960-05-06,F,R1\nRobot,Bad,not a date,M,R2\n" });
        if (r.Status != 200 || r.Json is not { } j) return (Outcome.Fail, $"Check refused ({r.Status}): {r.Text}");
        if (j.GetProperty("ready").GetInt32() != 1 || j.GetProperty("errors").GetInt32() != 1) return (Outcome.Fail, $"Wrong counts: {r.Text}");
        var page = a.Page;
        await page.GotoAsync($"{bot.O.Url}/migration");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync("robot-old-system.csv", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The checked file is not listed."); }
        var nurse = await (await As("nurse")).GetAsync("/api/migration/batches");
        return nurse.Status == 403 ? (Outcome.Pass, "1 ready, 1 problem found before anything was imported; nurses can't import.") : (Outcome.Fail, $"A nurse reached migration ({nurse.Status}).");
    }

    private async Task<(Outcome, string)> ErpAsync()
    {
        var page = (await As("finance")).Page;
        await page.GotoAsync($"{bot.O.Url}/erp");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Files are made for", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The finance links screen did not load."); }
        return (Outcome.Pass, "Journal and worked-hours downloads offered.");
    }
}
