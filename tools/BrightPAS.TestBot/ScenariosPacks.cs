using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Surgical and clinic packs (0.72.0): the demo ABPI shows on the vascular list, a nurse records a physio review on screen,
/// and a bowel prep score goes in through the API.</summary>
public sealed partial class Scenarios
{
    private const string PacksArea = "Surgical and clinic packs";

    private async Task PacksStepsAsync()
    {
        await Step(PacksArea, "The demo ABPI shows on the vascular pack's recent list, and a nurse records a physio review on screen", PacksScreenAsync);
        await Step(PacksArea, "Pack catalogue, a bowel prep score and the pack settings kept for managers", PacksApiAsync);
    }

    private async Task<(Outcome, string)> PacksScreenAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/packs?tab=recent&pack=vascular");
        try { await Assertions.Expect(page.Locator("tbody tr", new() { HasText = "ABPI right 0.94" }).First).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo ABPI is not on the vascular list."); }
        await page.GotoAsync($"{bot.O.Url}/packs?tab=patient&pack=physio&patient={_patient.Id}");
        await page.GetByRole(AriaRole.Button, new() { Name = "Physiotherapy review" }).ClickAsync();
        await page.GetByLabel("Pain now (0–10)", new() { Exact = true }).FillAsync("3");
        await page.GetByLabel("Timed Up and Go (seconds) (optional)", new() { Exact = true }).FillAsync("16");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.Locator("tbody tr", new() { HasText = "Pain 3/10" }).First).ToContainTextAsync("falls risk", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The physio review did not show: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "Demo ABPI listed; physio review saved on screen with the falls-risk warning.");
    }

    private async Task<(Outcome, string)> PacksApiAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var cat = await n.GetAsync("/api/packs/catalogue");
        if (cat.Status != 200 || cat.Json is not { } c || c.GetArrayLength() < 12) return (Outcome.Fail, $"The pack catalogue is incomplete ({cat.Status}).");
        var bbps = await n.PostAsync("/api/packs/records", new { patientId = _patient.Id, pack = "endoscopy", form = "Bbps", answers = new Dictionary<string, string> { ["right"] = "3", ["transverse"] = "3", ["left"] = "2", ["caecum"] = "true", ["withdrawal"] = "9" } });
        if (bbps.Status != 200 || bbps.Json is not { } b) return (Outcome.Fail, $"Bowel prep score refused ({bbps.Status}): {bbps.Text}");
        var off = await n.PostAsync("/api/packs/settings/dental", new { isOn = false });
        if (off.Status != 403) return (Outcome.Fail, $"A nurse could turn a pack off ({off.Status}).");
        return (Outcome.Pass, $"{c.GetArrayLength()} packs; {b.GetProperty("result").GetString()}; nurses can't turn packs off.");
    }
}
