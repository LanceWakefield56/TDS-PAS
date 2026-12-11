using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>DRG groupers and casemix (0.61.0): the clinical coder groups the episode waiting since before the grouper version was chosen
/// (gastroscopy → G46B) and sees why another cannot be grouped; the casemix figures show the casemix index and the demo-table warning.</summary>
public sealed partial class Scenarios
{
    private const string DrgArea = "DRG and casemix";

    private async Task DrgStepsAsync()
    {
        await Step(DrgArea, "The coder groups the waiting episode and sees why another cannot be grouped", DrgGroupAsync);
        await Step(DrgArea, "Casemix figures show the casemix index; the demo table is flagged as not official", DrgFiguresAsync);
    }

    private async Task<(Outcome, string)> DrgGroupAsync()
    {
        var coder = await As("coder");
        var page = coder.Page;
        await page.GotoAsync($"{bot.O.Url}/drg");
        var show = page.GetByLabel("Show", new() { Exact = true });
        await show.SelectOptionAsync("togroup");
        var waiting = page.Locator("tbody tr", new() { HasText = "To group" });
        try { await Assertions.Expect(waiting).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"Expected one episode waiting to be grouped, found {await waiting.CountAsync()}."); }
        await page.GetByRole(AriaRole.Button, new() { Name = "Group waiting episodes", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.GetByText("1 grouped")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Grouping failed: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        await show.SelectOptionAsync("all");
        var g46 = page.Locator("tbody tr", new() { HasText = "G46B" });
        try { await Assertions.Expect(g46).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The gastroscopy episode did not group to G46B."); }
        await show.SelectOptionAsync("ungroupable");
        var bad = page.Locator("tbody tr", new() { HasText = "R69" });
        await Assertions.Expect(bad).ToHaveCountAsync(1, new() { Timeout = 15000 });
        await bad.GetByRole(AriaRole.Button, new() { Name = "Details", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        var reason = await dlg.GetByText("No rule matches principal diagnosis").CountAsync() > 0;
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();
        return reason ? (Outcome.Pass, "The waiting gastroscopy grouped to G46B; the R69 episode shows why it cannot be grouped.")
            : (Outcome.Fail, "The episode that cannot be grouped does not say why.");
    }

    private async Task<(Outcome, string)> DrgFiguresAsync()
    {
        var admin = await As("admin");
        var page = admin.Page;
        await page.GotoAsync($"{bot.O.Url}/drg?tab=figures");
        try { await Assertions.Expect(page.GetByText("Casemix index")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No casemix figures: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        var top = await page.Locator("tbody tr").CountAsync();
        bool demo;
        try { await Assertions.Expect(page.GetByText("Demo table – not official").First).ToBeVisibleAsync(new() { Timeout = 10000 }); demo = true; }
        catch (PlaywrightException) { demo = false; }
        if (top < 5) return (Outcome.Fail, $"Only {top} DRG(s) in the figures.");
        return demo ? (Outcome.Pass, $"Casemix index and {top} DRGs shown; the demo table is flagged as not official.")
            : (Outcome.Fail, "The demo grouper table is not flagged as not official.");
    }
}
