using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Analytics (0.63.0): the administrator opens the shared "Hospital overview" board and a tile's daily figures, sets a target and
/// works the last week out again, and keeps a dashboard of their own.</summary>
public sealed partial class Scenarios
{
    private const string AnalyticsArea = "Analytics";

    private async Task AnalyticsStepsAsync()
    {
        await Step(AnalyticsArea, "The shared hospital overview shows the last fortnight's figures", AnalyticsBoardAsync);
        await Step(AnalyticsArea, "A target is set and the last week is worked out again", AnalyticsTargetAsync);
        await Step(AnalyticsArea, "A manager keeps a dashboard of their own", AnalyticsDashboardAsync);
    }

    private async Task<(Outcome, string)> AnalyticsBoardAsync()
    {
        var a = await As("admin");
        var page = a.Page;
        await page.GotoAsync($"{bot.O.Url}/analytics");
        try { await Assertions.Expect(page.GetByLabel("Dashboard")).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^[0-9a-f-]{36}$"), new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The shared Hospital overview dashboard is not chosen."); }
        try { await Assertions.Expect(page.GetByText("14 day(s) with figures in this period.")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The board does not show the demo fortnight of figures: " + string.Join(" ", await page.Locator(".card .small.muted").AllInnerTextsAsync())); }
        var tile = page.GetByRole(AriaRole.Button, new() { Name = "New patients registered: daily figures", Exact = true });
        try { await Assertions.Expect(tile).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The New patients registered tile is missing."); }
        await tile.ClickAsync();
        var dlg = page.Locator("dialog.modal");
        try { await Assertions.Expect(dlg.Locator("tbody tr")).ToHaveCountAsync(14, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"The tile's daily figures show {await dlg.Locator("tbody tr").CountAsync()} day(s), not 14."); }
        await page.Keyboard.PressAsync("Escape");
        return (Outcome.Pass, "The Hospital overview shows 14 days of figures; a tile opens its day-by-day values.");
    }

    private async Task<(Outcome, string)> AnalyticsTargetAsync()
    {
        var a = await As("admin");
        var page = a.Page;
        await page.GotoAsync($"{bot.O.Url}/analytics?tab=setup");
        await page.GetByRole(AriaRole.Button, new() { Name = "Set a target", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Measure").SelectOptionAsync(new SelectOptionValue { Label = "Theatre list use" });
        await dlg.GetByLabel("Goal").FillAsync("85");
        await dlg.GetByLabel("Warning level (optional)").FillAsync("90");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save target", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("div.error[role=alert]")).ToContainTextAsync("warning level must be below the goal", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A warning level above the goal was accepted for a higher-is-better measure."); }
        await dlg.GetByLabel("Warning level (optional)").FillAsync("70");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save target", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "Theatre list use" });
        try { await Assertions.Expect(row).ToContainTextAsync("70%", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Target not saved: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await page.GetByRole(AriaRole.Button, new() { Name = "Work out figures", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.GetByText("figures worked out for 7 day(s).", new() { Exact = false })).ToBeVisibleAsync(new() { Timeout = 60000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Working out the last week failed: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "A warning level on the wrong side of the goal is refused; the target saves and the last 7 days are worked out again.");
    }

    private async Task<(Outcome, string)> AnalyticsDashboardAsync()
    {
        var a = await As("admin");
        var page = a.Page;
        await page.GotoAsync($"{bot.O.Url}/analytics?tab=dashboards");
        await page.GetByRole(AriaRole.Button, new() { Name = "New dashboard", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save dashboard", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("div.error[role=alert]")).ToContainTextAsync("Give the dashboard a name", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A dashboard without a name was accepted."); }
        await dlg.GetByLabel("Name").FillAsync("Robot board");
        await dlg.GetByLabel("New patients registered").CheckAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save dashboard", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "Robot board" });
        try { await Assertions.Expect(row).ToContainTextAsync("Only admin", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The dashboard was not saved as the manager's own: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await row.GetByRole(AriaRole.Link, new() { Name = "Robot board" }).ClickAsync();
        try { await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "New patients registered: daily figures", Exact = true })).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Opening the dashboard did not show its measure."); }
        try { await Assertions.Expect(page.Locator(".tile")).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"The dashboard shows {await page.Locator(".tile").CountAsync()} tiles, not 1."); }
        return (Outcome.Pass, "A dashboard needs a name; the saved one is private to the manager and opens with just its measure.");
    }
}
