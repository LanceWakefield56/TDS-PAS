using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Bed management (0.55.0): the bed board shows the demo wards; a nurse places the ED chest-pain patient into a free bed and the
/// ED visit closes as admitted; the patient is then discharged and the bed goes to cleaning.</summary>
public sealed partial class Scenarios
{
    private const string BedsArea = "Beds & admissions";

    private async Task BedsStepsAsync()
    {
        await Step(BedsArea, "Bed board shows each ward's beds, who is in them and who is waiting", BedsBoardAsync);
        await Step(BedsArea, "A nurse places the ED patient into a free bed; the ED visit closes as admitted", BedsAdmitFromEdAsync);
    }

    private async Task<(Outcome, string)> BedsBoardAsync()
    {
        var nurse = await As("nurse");
        await nurse.Page.GotoAsync($"{bot.O.Url}/beds");
        var surg = nurse.Page.GetByRole(AriaRole.Region, new() { Name = "Beds on Surgical ward" });
        var waiting = nurse.Page.GetByRole(AriaRole.Region, new() { Name = "Patients waiting for a bed" });
        await Assertions.Expect(surg).ToBeVisibleAsync(new() { Timeout = 15000 });
        var beds = await surg.Locator("tbody tr").CountAsync();
        var queue = await waiting.Locator("tbody tr").CountAsync();
        return beds == 8 && queue >= 2 ? (Outcome.Pass, $"Surgical ward shows 8 beds; {queue} patients waiting for a bed.") : (Outcome.Fail, $"{beds} beds on the surgical ward, {queue} waiting.");
    }

    private async Task<(Outcome, string)> BedsAdmitFromEdAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync($"{bot.O.Url}/beds");
        var row = page.GetByRole(AriaRole.Region, new() { Name = "Patients waiting for a bed" }).Locator("tbody tr", new() { HasText = "Emergency department" });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        var name = (await row.Locator("td strong").First.InnerTextAsync()).Trim();
        await row.GetByRole(AriaRole.Button, new() { Name = "Place in bed" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Bed").SelectOptionAsync(new SelectOptionValue { Label = "Medical ward – M4" });
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg).ToBeHiddenAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Refused: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var med = page.GetByRole(AriaRole.Region, new() { Name = "Beds on Medical ward" });
        try { await Assertions.Expect(med.Locator("tbody tr", new() { HasText = name })).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { /* reported below */ }
        var inBed = await med.Locator("tbody tr", new() { HasText = name }).CountAsync();
        var edBoard = await nurse.GetAsync("/api/ed/board");
        var stillInEd = edBoard.Json!.Value.EnumerateArray().Any(r => r.GetProperty("patient").GetString() == name);
        return inBed == 1 && !stillInEd ? (Outcome.Pass, $"{name} is in M4 and no longer on the ED board.") : (Outcome.Fail, $"In M4: {inBed == 1}; still on ED board: {stillInEd}.");
    }
}
