using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Loose ends (0.90.0): CIOMS safety report form, smart card "check my card", database failover readiness.</summary>
public sealed partial class Scenarios
{
    private const string LooseEndsArea = "Loose ends";

    private async Task LooseEndsStepsAsync()
    {
        await Step(LooseEndsArea, "The CIOMS form for the demo SUSAR opens with Medsafe CARM as the address and downloads as a protected PDF; a nurse can't", CiomsAsync);
        await Step(LooseEndsArea, "Check my card says plainly that no card was read (no reader in the robot's browser)", CardCheckAsync);
    }

    private async Task<(Outcome, string)> CiomsAsync()
    {
        var s = await As("research");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/trialsafety");
        var row = page.Locator("main tr", new() { HasText = "Low blood pressure needing overnight stay (DEMO)" });
        try { await row.GetByRole(AriaRole.Button, new() { Name = "CIOMS form" }).ClickAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No CIOMS form button on the demo SUSAR."); }
        var dlg = page.Locator("dialog, .modal").Last;
        try
        {
            await Assertions.Expect(dlg).ToContainTextAsync("Suspect medicine", new() { Timeout = 15000 });
            await Assertions.Expect(dlg.GetByLabel("Email to")).ToHaveValueAsync("carmreport@health.govt.nz");
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The CIOMS form dialog did not show the medicine details or the Medsafe address."); }
        R.Gallery("/trialsafety — CIOMS form", await s.ShotAsync("cioms", fullPage: true));
        var events = (await s.GetAsync("/api/trialsafety")).Json!.Value;
        var id = events.EnumerateArray().First(e => e.GetProperty("susar").GetBoolean()).GetProperty("id").GetString();
        var pdf = await s.PostAsync($"/api/trialsafety/{id}/cioms", new { followUp = false, export = new { protect = true, password = "Robot-Cioms-2026!" } });
        if (pdf.Status != 200) return (Outcome.Fail, $"The CIOMS PDF was not made ({pdf.Status}).");
        if ((await (await As("nurse")).PostAsync($"/api/trialsafety/{id}/cioms", new { followUp = false, export = new { protect = true, password = "Robot-Cioms-2026!" } })).Status != 403)
            return (Outcome.Fail, "A nurse could make the CIOMS form.");
        return (Outcome.Pass, "The dialog shows the suspect medicine questions and carmreport@health.govt.nz; the protected PDF downloads; a nurse gets 403.");
    }

    private async Task<(Outcome, string)> CardCheckAsync()
    {
        var s = await As("admin");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/admin/access");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Cards and badges", Exact = true }).ClickAsync();
        try { await page.GetByRole(AriaRole.Button, new() { Name = "Check my card" }).First.ClickAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No Check my card button on Cards and badges."); }
        var dlg = page.Locator("dialog, .modal").Last;
        try { await Assertions.Expect(dlg).ToContainTextAsync("No card was read", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Check my card did not say that no card was read."); }
        R.Gallery("/admin/access — check my card", await s.ShotAsync("card-check"));
        return (Outcome.Pass, "Check my card answers \"No card was read\" with what to do; a real card reader check is for site testing.");
    }
}
