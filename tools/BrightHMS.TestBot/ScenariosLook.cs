using Microsoft.Playwright;

namespace BrightHMS.TestBot;

/// <summary>
/// Look, tips and moving the database (0.38.0): a nurse switches to the dark look and larger text and it is kept after reloading;
/// tips can be switched off; Ctrl+K jumps to a screen; only the system administrator can open "Move the database", and a
/// connection to a server that does not exist is explained on the screen.
/// </summary>
public sealed partial class Scenarios
{
    private const string LookArea = "Look, tips & database";

    private async Task LookStepsAsync()
    {
        await Step(LookArea, "A nurse chooses the dark look and larger text; it is kept after reloading", LookDarkAsync);
        await Step(LookArea, "Tips switch off and on again (Display & help)", LookTipsAsync);
        await Step(LookArea, "Ctrl+K: typing part of a screen name opens it", LookGoToAsync);
        await Step(LookArea, "Move the database: administrator only; a wrong server is explained", LookDatabaseAsync);
    }

    private async Task<(Outcome, string)> LookDarkAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        try
        {
            await page.GotoAsync($"{bot.O.Url}/");
            await page.GetByRole(AriaRole.Button, new() { Name = "Display & help" }).ClickAsync();
            await page.Locator(".theme-choice", new() { HasText = "Dark" }).ClickAsync();
            await page.Locator(".seg label", new() { HasText = "Larger" }).ClickAsync();
            await Assertions.Expect(page.GetByText("Saved for your account")).ToBeVisibleAsync(new() { Timeout = 15000 });
            await page.ReloadAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            var theme = await page.Locator("html").GetAttributeAsync("data-theme");
            var text = await page.Locator("html").GetAttributeAsync("data-text");
            var me = await nurse.GetAsync("/api/me");
            var ui = me.Json?.GetProperty("ui");
            return theme == "dark" && text == "larger" && ui is { } u && u.GetProperty("theme").GetString() == "dark"
                ? (Outcome.Pass, "Dark look and larger text applied at once and kept for the account after reloading.")
                : (Outcome.Fail, $"After reload: theme {theme}, text {text}, saved {me.Text[..Math.Min(200, me.Text.Length)]}");
        }
        finally { await nurse.PutAsync("/api/me/preferences", new { theme = "auto", textSize = "normal", tips = true }); }
    }

    private async Task<(Outcome, string)> LookTipsAsync()
    {
        var rec = await As("reception");
        var page = rec.Page;
        try
        {
            await page.GotoAsync($"{bot.O.Url}/patients");
            await page.Locator(".tip-btn").First.WaitForAsync(new() { Timeout = 15000 });
            var before = await page.Locator(".tip-btn").CountAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Display & help" }).ClickAsync();
            await page.GetByRole(AriaRole.Switch).UncheckAsync();
            await Assertions.Expect(page.Locator(".tip-btn").First).ToBeHiddenAsync(new() { Timeout = 15000 });
            await page.GetByRole(AriaRole.Switch).CheckAsync();
            await Assertions.Expect(page.Locator(".tip-btn").First).ToBeVisibleAsync(new() { Timeout = 15000 });
            await page.Keyboard.PressAsync("Escape");
            await page.Locator(".tip-btn").First.ClickAsync();
            var bubble = await page.GetByRole(AriaRole.Tooltip).InnerTextAsync();
            return before > 0 && bubble.Length > 20
                ? (Outcome.Pass, $"Tips hidden when switched off and back when on; bubble: \"{bubble[..Math.Min(60, bubble.Length)]}…\"")
                : (Outcome.Fail, $"Tips before: {before}, bubble text: {bubble}");
        }
        finally { await rec.PutAsync("/api/me/preferences", new { theme = "auto", textSize = "normal", tips = true }); }
    }

    private async Task<(Outcome, string)> LookGoToAsync()
    {
        var rec = await As("reception");
        var page = rec.Page;
        await page.GotoAsync($"{bot.O.Url}/");
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Go to…" })).ToBeVisibleAsync(new() { Timeout = 15000 });
        await page.Keyboard.PressAsync("Control+k");
        await page.GetByRole(AriaRole.Combobox, new() { Name = "Screen name" }).FillAsync("waitl");
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForURLAsync("**/waitlist", new() { Timeout = 15000 });
        return (Outcome.Pass, "Ctrl+K, \"waitl\", Enter opened the Waitlist.");
    }

    private async Task<(Outcome, string)> LookDatabaseAsync()
    {
        var rec = await As("reception");
        var refused = await rec.GetAsync("/api/admin/database");
        if (refused.Status != 403) return (Outcome.Fail, $"Reception could read the database move status (HTTP {refused.Status}).");
        var admin = await As("admin");
        var page = admin.Page;
        await page.GotoAsync($"{bot.O.Url}/admin/database");
        await page.GetByLabel("Server", new() { Exact = true }).FillAsync("no-such-server.invalid");
        await page.GetByLabel("Database name").FillAsync("BrightHMSNew");
        await page.GetByRole(AriaRole.Button, new() { Name = "Test the connection" }).ClickAsync();
        var err = page.Locator("[role=alert]").First;
        await Assertions.Expect(err).ToContainTextAsync("Could not connect", new() { Timeout = 60000 });
        var copyDisabled = await page.GetByRole(AriaRole.Button, new() { Name = "Copy now" }).IsDisabledAsync();
        return copyDisabled
            ? (Outcome.Pass, "Reception refused (403); for the administrator a server that does not exist is explained and Copy stays off.")
            : (Outcome.Fail, "Copy now was available after a failed connection test.");
    }
}
