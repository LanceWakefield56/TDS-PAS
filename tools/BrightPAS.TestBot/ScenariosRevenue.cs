using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Revenue cycle (0.60.0): finance makes claims from waiting charges and a US 837P claim file (a claim missing its diagnosis is held
/// back); a denied claim (CO-50) is appealed only with a reason.</summary>
public sealed partial class Scenarios
{
    private const string RcmArea = "Revenue cycle";

    private async Task RevenueStepsAsync()
    {
        await Step(RcmArea, "Finance makes claims and a US claim file; a claim missing its diagnosis is held back", RcmFileAsync);
        await Step(RcmArea, "A denied claim is appealed only with a reason", RcmAppealAsync);
    }

    private async Task<(Outcome, string)> RcmFileAsync()
    {
        var fin = await As("finance");
        var page = fin.Page;
        await page.GotoAsync($"{bot.O.Url}/revenue?tab=claims");
        await page.GetByRole(AriaRole.Button, new() { Name = "Make claims", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.GetByText("claim(s) made from the waiting charges")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Claims not made: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        var select = page.GetByLabel("Send drafts to", new() { Exact = true });
        var option = await select.Locator("option", new() { HasText = "Medicare Part B" }).GetAttributeAsync("value");
        await select.SelectOptionAsync(option!);
        await page.GetByRole(AriaRole.Button, new() { Name = "Make claim file", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.GetByText("Claim file B0")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No claim file: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        var held = await page.Locator("div.error[role=alert]", new() { HasText = "held back" }).CountAsync() > 0;
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Download claim file" })).ToBeVisibleAsync();
        return held ? (Outcome.Pass, "Claim file made for the ready claim; the draft without a diagnosis was held back with the reason.")
            : (Outcome.Fail, "The claim file was made but the draft without a diagnosis was not reported as held back.");
    }

    private async Task<(Outcome, string)> RcmAppealAsync()
    {
        var fin = await As("finance");
        var page = fin.Page;
        await page.GotoAsync($"{bot.O.Url}/revenue?tab=claims");
        await page.GetByRole(AriaRole.Button, new() { Name = "Denied", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "CO-50" });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Appeal", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        var err = dlg.Locator("div.error[role=alert]");
        try { await Assertions.Expect(err).ToContainTextAsync("Say why", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "An appeal without a reason was accepted."); }
        await dlg.GetByLabel("Why the decision is wrong").FillAsync("Bleeding and pain documented; endoscopy was indicated (robot).");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Appeal not saved: " + string.Join(" ", await err.AllInnerTextsAsync())); }
        return (Outcome.Pass, "An appeal needs a reason; with it the claim moves out of the denied list to waiting for payment.");
    }
}
