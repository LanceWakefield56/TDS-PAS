using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Outpatients (0.56.0): a nurse sees today's arrived patient and records a follow-up; reception books the test patient into
/// tomorrow's pre-anaesthetic clinic by video.</summary>
public sealed partial class Scenarios
{
    private const string OpdArea = "Outpatient clinics";

    private async Task OutpatientStepsAsync()
    {
        await Step(OpdArea, "A clinician starts the visit for an arrived patient and records a follow-up in 6 weeks", OpdVisitAsync);
        await Step(OpdArea, "Reception books a video appointment in tomorrow's clinic", OpdBookAsync);
    }

    private async Task<(Outcome, string)> OpdVisitAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync($"{bot.O.Url}/outpatients");
        var row = page.Locator("tbody tr", new() { HasText = "Gallstones" });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Start visit" }).ClickAsync();
        await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Outcome" })).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Outcome" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Outcome").SelectOptionAsync("FollowUp");
        await dlg.GetByLabel("Follow up in (weeks)").FillAsync("6");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("Done", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not done: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var text = await row.InnerTextAsync();
        return text.Contains("6 weeks", StringComparison.Ordinal) ? (Outcome.Pass, "Visit started, follow-up in 6 weeks recorded, shown as Done.") : (Outcome.Fail, "Row: " + text);
    }

    private async Task<(Outcome, string)> OpdBookAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var rec = await As("reception");
        var page = rec.Page;
        await page.GotoAsync($"{bot.O.Url}/outpatients");
        await page.GetByRole(AriaRole.Button, new() { Name = "Next day" }).ClickAsync();
        var card = page.Locator("section.card", new() { HasText = "Pre-anaesthetic clinic" });
        await Assertions.Expect(card).ToBeVisibleAsync(new() { Timeout = 15000 });
        await card.GetByRole(AriaRole.Button, new() { Name = "Book appointment" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient.Mrn);
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await dlg.Locator(".picker-results button").First.ClickAsync();
        await dlg.GetByLabel("How").SelectOptionAsync("Video");
        await dlg.GetByLabel("Reason").FillAsync("Robot test – pre-anaesthetic video visit");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Book", Exact = true }).ClickAsync();
        var row = card.Locator("tbody tr", new() { HasText = "Robot test – pre-anaesthetic video visit" });
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not booked: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var hasLink = await row.GetByRole(AriaRole.Button, new() { Name = "Video link" }).CountAsync() == 1;
        // Tidy up so later runs start clean.
        var day = await rec.GetAsync($"/api/outpatients/patient/{_patient.Id}");
        foreach (var a in day.Json!.Value.EnumerateArray())
            if (a.GetProperty("status").GetString() == "Booked")
                await rec.PostAsync($"/api/outpatients/appointments/{a.GetProperty("id").GetString()}/cancel", new { reason = "Robot test" });
        return hasLink ? (Outcome.Pass, "Booked by video in tomorrow's clinic, with a video link.") : (Outcome.Fail, "Booked, but no video link button.");
    }
}
