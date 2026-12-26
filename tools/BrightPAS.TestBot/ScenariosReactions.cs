using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Reaction reports to Medsafe (0.93.0): started from the patient's page, saved, checked, recorded as sent, and never emailed for a test patient.</summary>
public sealed partial class Scenarios
{
    private const string ReactionsArea = "Reaction reports";

    private async Task ReactionStepsAsync()
    {
        await Step(ReactionsArea, "A nurse starts a report from the patient's page; mistakes are explained and nothing is lost", ReactionReportAsync);
        await Step(ReactionsArea, "A test patient's report can't be emailed; the PDF downloads; reception has no access", ReactionSendAsync);
    }

    private async Task<(Outcome, string)> ReactionReportAsync()
    {
        var s = await As("nurse");
        var page = s.Page;
        var demo = (await s.GetAsync("/api/medicines/reactions?toDo=true")).Json!.Value.EnumerateArray().First(r => r.GetProperty("reaction").GetString()!.Contains("Fainted", StringComparison.Ordinal));
        await page.GotoAsync($"{bot.O.Url}/patients/{demo.GetProperty("patientId").GetString()}");
        try { await page.Locator("main section", new() { HasText = "Medicine reactions" }).GetByRole(AriaRole.Link, new() { Name = "Report a reaction" }).ClickAsync(new() { Timeout = 20000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No Report a reaction button on the patient's page."); }
        var dlg = page.Locator("dialog[open]").Last;
        try
        {
            await Assertions.Expect(dlg.GetByLabel("Reporter", new() { Exact = true })).Not.ToHaveValueAsync("", new() { Timeout = 15000 });
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Save reaction report" }).ClickAsync();
            await Assertions.Expect(dlg.GetByRole(AriaRole.Alert)).ToContainTextAsync("suspect medicine", new() { Timeout = 15000 });
            await dlg.GetByLabel("Reaction", new() { Exact = true }).FillAsync("Swollen lips (ROBOT)");
            await dlg.GetByLabel("Name (with brand)").First.FillAsync("Ibuprofen 400 mg tablet");
            R.Gallery("/reactions — report form", await s.ShotAsync("reaction-form", fullPage: true));
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Save reaction report" }).ClickAsync();
            await Assertions.Expect(page.Locator("dialog[open]").Last).ToContainTextAsync("Send to Medsafe", new() { Timeout = 15000 });
        }
        catch (PlaywrightException ex) { return (Outcome.Fail, "The report could not be written: " + ex.Message.Split('\n')[0]); }
        dlg = page.Locator("dialog[open]").Last;
        if (!await dlg.GetByRole(AriaRole.Button, new() { Name = "Email the report" }).IsDisabledAsync()) return (Outcome.Fail, "Email was possible for a test patient.");
        R.Gallery("/reactions — ready to send", await s.ShotAsync("reaction-detail", fullPage: true));
        // The reporter's contact details come from the account; add a phone when the demo account has none, as a nurse would.
        if (await dlg.GetByText("Needed before sending").CountAsync() > 0)
        {
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Change report" }).ClickAsync();
            await page.Locator("dialog[open]").Last.GetByLabel("Reporter phone").FillAsync("03 555 0100");
            await page.Locator("dialog[open]").Last.GetByRole(AriaRole.Button, new() { Name = "Save reaction report" }).ClickAsync();
        }
        try
        {
            await page.Locator("dialog[open]").Last.GetByRole(AriaRole.Button, new() { Name = "Record as sent" }).ClickAsync(new() { Timeout = 15000 });
            await Assertions.Expect(page.Locator("dialog[open]").Last).ToContainTextAsync("First report", new() { Timeout = 15000 });
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The report could not be recorded as sent."); }
        return (Outcome.Pass, "Started from the patient's page with the reporter filled in, missing answers explained, saved, and recorded as sent on Medsafe's web form.");
    }

    private async Task<(Outcome, string)> ReactionSendAsync()
    {
        var s = await As("nurse");
        var rows = (await s.GetAsync("/api/medicines/reactions")).Json!.Value;
        var id = rows.EnumerateArray().First(r => r.GetProperty("reaction").GetString()!.Contains("(DEMO)", StringComparison.Ordinal)).GetProperty("id").GetString();
        if ((await s.PostAsync($"/api/medicines/reactions/{id}/email", new { draft = false })).Status != 400) return (Outcome.Fail, "The server accepted an email to Medsafe about a test patient.");
        var pdf = await s.PostAsync($"/api/medicines/reactions/{id}/pdf", new { export = new { protect = true, password = "Robot-Reaction-2026!" } });
        if (pdf.Status != 200) return (Outcome.Fail, $"The PDF was not made ({pdf.Status}).");
        if ((await (await As("reception")).GetAsync("/api/medicines/reactions")).Status != 403) return (Outcome.Fail, "Reception could read reaction reports.");
        return (Outcome.Pass, "Email refused for a test patient, protected PDF downloads, reception gets 403.");
    }
}
