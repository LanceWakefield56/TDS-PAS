using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Laboratory (0.59.0): a nurse collects pre-op bloods; the scientist receives them, enters a critical potassium and authorises only once
/// the person told is recorded; a failed quality control run needs a note.</summary>
public sealed partial class Scenarios
{
    private const string LisArea = "Laboratory";
    private const string LisNotes = "Pre-op bloods – check before theatre";

    private async Task LisStepsAsync()
    {
        await Step(LisArea, "A nurse records the pre-op blood specimen as collected", LisCollectAsync);
        await Step(LisArea, "The scientist receives it, enters a critical potassium and authorises after phoning it through", LisAuthoriseAsync);
        await Step(LisArea, "A failed quality control run needs a note of what was done", LisQcAsync);
    }

    private async Task<(Outcome, string)> LisCollectAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync($"{bot.O.Url}/lis");
        var row = page.Locator("tbody tr", new() { HasText = LisNotes });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Collected", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("To receive", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not collected: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "Specimen collected; the order now waits to be received in the lab.");
    }

    private async Task<(Outcome, string)> LisAuthoriseAsync()
    {
        var sci = await As("scientist");
        var page = sci.Page;
        await page.GotoAsync($"{bot.O.Url}/lis");
        var row = page.Locator("tbody tr", new() { HasText = LisNotes });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Receive", Exact = true }).ClickAsync();
        await Assertions.Expect(row).ToContainTextAsync("In the lab", new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Enter results" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Potassium", new() { Exact = false }).FillAsync("6.9");
        await dlg.GetByLabel("Haemoglobin", new() { Exact = false }).FillAsync("130");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("To authorise", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Results not saved: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await Assertions.Expect(row).ToContainTextAsync("Critical");
        await row.GetByRole(AriaRole.Button, new() { Name = "Authorise", Exact = true }).ClickAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        var refused = dlg.Locator("div.error[role=alert]");
        await Assertions.Expect(refused).ToContainTextAsync("say who was told", new() { Timeout = 15000 });
        await dlg.GetByLabel("Told to (name and role)").FillAsync("Ward 2 charge nurse by phone (robot)");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        var done = dlg.GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true });
        for (var i = 0; i < 30 && await dlg.IsVisibleAsync() && !await done.IsVisibleAsync(); i++) await page.WaitForTimeoutAsync(500);
        if (await dlg.IsVisibleAsync() && !await done.IsVisibleAsync()) return (Outcome.Fail, "Not authorised: " + string.Join(" ", await refused.AllInnerTextsAsync()));
        var filed = await done.IsVisibleAsync();
        if (filed) await done.ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Authorised today", Exact = true }).ClickAsync();
        await Assertions.Expect(row).ToContainTextAsync("Authorised", new() { Timeout = 15000 });
        return (Outcome.Pass, $"A critical result needs the name of who was told; once given it is authorised{(filed ? " and filed to the results inbox" : "")}.");
    }

    private async Task<(Outcome, string)> LisQcAsync()
    {
        var sci = await As("scientist");
        var page = sci.Page;
        await page.GotoAsync($"{bot.O.Url}/lis?tab=qc");
        await page.GetByLabel("Test", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Potassium" });
        await page.GetByLabel("Target", new() { Exact = true }).FillAsync("4.5");
        await page.GetByLabel("SD", new() { Exact = true }).FillAsync("0.1");
        await page.GetByLabel("Control result").FillAsync("4.95");
        await page.GetByRole(AriaRole.Button, new() { Name = "Record control" }).ClickAsync();
        var err = page.Locator("div.error[role=alert]");
        try { await Assertions.Expect(err).ToContainTextAsync("needs a note", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A failed control was accepted without a note."); }
        await page.GetByLabel("Note (needed if it fails)").FillAsync("Recalibrated (robot)");
        await page.GetByRole(AriaRole.Button, new() { Name = "Record control" }).ClickAsync();
        var run = page.Locator("tbody tr", new() { HasText = "Recalibrated (robot)" });
        try { await Assertions.Expect(run).ToContainTextAsync("Fail", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Control run not recorded: " + string.Join(" ", await err.AllInnerTextsAsync())); }
        return (Outcome.Pass, "A control 4.5 SD from target is a fail and needs a note; with the note it is recorded.");
    }
}
