using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Security and access (0.86.0): the admin screens, badge tap-and-go on the sign-in screen, passkey screen, an access review
/// decision on screen, and user sync (SCIM) with a token.</summary>
public sealed partial class Scenarios
{
    private const string AccessArea = "Security and access";

    private async Task AccessStepsAsync()
    {
        await Step(AccessArea, "Security and access screens show the demo set-up; quality can look and review; a nurse is kept out", AccessScreensAsync);
        await Step(AccessArea, "After a full sign-in, the nurse gets back in by tapping a badge and typing a PIN; a wrong PIN is refused", BadgeTapAsync);
        await Step(AccessArea, "An access review decision is made on screen; user sync creates and switches off an account with its token", ReviewAndSyncAsync);
    }

    private async Task<(Outcome, string)> AccessScreensAsync()
    {
        foreach (var (who, tab, text) in new[] { ("admin", "Sign-in options", "Badge tap-and-go"), ("admin", "Cards and badges", "Demo ward badge"), ("admin", "Privileged accounts", "Sam Carter"),
            ("admin", "Access reviews", "Quarterly access check"), ("admin", "User sync", "/scim/v2"), ("admin", "Encryption keys", "In use"), ("quality", "Access reviews", "Quarterly access check") })
        {
            var page = (await As(who)).Page;
            await page.GotoAsync(bot.O.Url + "/admin/access");
            await page.GetByRole(AriaRole.Tab, new() { Name = tab, Exact = true }).ClickAsync();
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"Security and access › {tab} as {who}: \"{text}\" not shown."); }
        }
        R.Gallery("/admin/access — privileged accounts", await (await As("admin")).ShotAsync("access-privileged", fullPage: true));
        var q = (await As("quality")).Page;
        await q.GotoAsync(bot.O.Url + "/admin/access");
        if (await q.GetByRole(AriaRole.Button, new() { Name = "Save sign-in options" }).CountAsync() > 0) return (Outcome.Fail, "Quality can change sign-in options.");
        var nurse = await As("nurse");
        if ((await nurse.GetAsync("/api/access/settings")).Status != 403) return (Outcome.Fail, "A nurse could see security settings.");
        await nurse.Page.GotoAsync(bot.O.Url + "/my-sign-in");
        try { await Assertions.Expect(nurse.Page.Locator("main")).ToContainTextAsync("My passkeys", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "My sign-in (passkeys) did not show for the nurse."); }
        return (Outcome.Pass, "Sign-in options, badges, privileged accounts, the demo review, user sync and keys show; quality reads only; the nurse sees only My sign-in.");
    }

    private async Task<(Outcome, string)> BadgeTapAsync()
    {
        await As("nurse"); // a full sign-in (password + code) starts the nurse's shift
        await using var s = await bot.NewContextAsync("(badge)");
        var p = s.Page;
        await p.GotoAsync(bot.O.Url + "/signin");
        try { await p.GetByRole(AriaRole.Button, new() { Name = "Tap your badge" }).ClickAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The sign-in screen has no \"Tap your badge\" button."); }
        await p.Locator("label:has-text('Badge') input").FillAsync("DEMO-BADGE-0001");
        await p.Locator("label:has-text('PIN') input").FillAsync("9999");
        await p.Locator("button.btn-primary").ClickAsync();
        try { await Assertions.Expect(p.Locator("[role=alert]")).ToContainTextAsync("Wrong PIN", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A wrong badge PIN was not refused on screen."); }
        await p.Locator("label:has-text('PIN') input").FillAsync("2468");
        await p.Locator("button.btn-primary").ClickAsync();
        try { await Assertions.Expect(p.Locator(".user-name")).ToContainTextAsync("Hana Ruawai", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Badge tap with the right PIN did not sign the nurse in."); }
        return (Outcome.Pass, "Wrong PIN refused; badge DEMO-BADGE-0001 with PIN 2468 signed Hana Ruawai in after her full sign-in this shift.");
    }

    private async Task<(Outcome, string)> ReviewAndSyncAsync()
    {
        var quality = await As("quality");
        var page = quality.Page;
        await page.GotoAsync(bot.O.Url + "/admin/access");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Access reviews", Exact = true }).ClickAsync();
        await page.Locator("main tr", new() { HasText = "Quarterly access check" }).GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync();
        var row = page.Locator("main tr", new() { HasText = "Claire Bishop RN" });
        try { await row.GetByRole(AriaRole.Button, new() { Name = "Decide" }).ClickAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Claire Bishop is not in the review, or quality cannot decide."); }
        var dlg = page.Locator("dialog, .modal").Last;
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save decision" }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("Keep", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The review decision did not show."); }

        var admin = await As("admin");
        await admin.PutAsync("/api/access/sync", new { on = true, startRole = "Nurse" });
        var token = (await admin.PostAsync("/api/access/sync/token", new { })).Json is { ValueKind: JsonValueKind.Object } t ? Str(t, "token") : null;
        if (token is null) return (Outcome.Fail, "No user sync token was made.");
        var api = await bot.Pw.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true, ExtraHTTPHeaders = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token } });
        try
        {
            var bad = await (await bot.Pw.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true })).GetAsync(bot.O.Url + "/scim/v2/Users");
            if (bad.Status != 401) return (Outcome.Fail, $"User sync answered without a token ({bad.Status}).");
            var name = $"robot.sync.{DateTime.UtcNow:HHmmss}@tds.example";
            var made = await api.PostAsync(bot.O.Url + "/scim/v2/Users", new() { DataObject = new { userName = name, displayName = "Robot Synced", active = true } });
            if (made.Status != 201) return (Outcome.Fail, $"User sync could not create an account ({made.Status}): {await made.TextAsync()}");
            var id = (await made.JsonAsync())?.GetProperty("id").GetString();
            var off = await api.DeleteAsync(bot.O.Url + $"/scim/v2/Users/{id}");
            var after = await (await api.GetAsync(bot.O.Url + $"/scim/v2/Users/{id}")).JsonAsync();
            if (off.Status != 204 || after?.GetProperty("active").GetBoolean() != false) return (Outcome.Fail, "User sync DELETE did not switch the account off.");
            return (Outcome.Pass, $"Quality kept Claire Bishop on screen; user sync refused no token, created {name} as Nurse and switched it off (not deleted).");
        }
        finally
        {
            await admin.PutAsync("/api/access/sync", new { on = false, startRole = "Nurse" });
            await api.DisposeAsync();
        }
    }
}
