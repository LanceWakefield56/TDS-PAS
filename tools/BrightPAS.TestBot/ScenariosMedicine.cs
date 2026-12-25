using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Medical specialties 2 (0.71.0): a nurse records transfusion observations on screen; dialysis, blood compatibility, cardiology
/// and medicine scores through the API.</summary>
public sealed partial class Scenarios
{
    private const string MedicineArea = "Medical specialties (renal, blood bank, cardiology, medicine scores)";

    private async Task MedicineStepsAsync()
    {
        await Step(MedicineArea, "A nurse records 1-hour observations for the demo transfusion", TransfusionObsAsync);
        await Step(MedicineArea, "Dialysis day list, blood stock, device checks due and a CURB-65 score", MedicineApiAsync);
    }

    private async Task<(Outcome, string)> TransfusionObsAsync()
    {
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/bloodbank");
        var row = page.Locator("tbody tr", new() { HasText = "G0601 26 100001" }).First;
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo transfusion is not in progress."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Observations" }).ClickAsync();
        await page.GetByLabel("When").SelectOptionAsync("Hourly");
        await page.GetByLabel("Temperature (°C)").FillAsync("37.1");
        await page.GetByLabel("Pulse").FillAsync("84");
        await page.GetByLabel("Systolic BP").FillAsync("120");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save observations" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("tbody tr", new() { HasText = "G0601 26 100001" }).First).ToContainTextAsync("Hourly", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The observations did not show: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "Hourly transfusion observations recorded on screen.");
    }

    private async Task<(Outcome, string)> MedicineApiAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var notes = new List<string>();
        var day = await n.GetAsync("/api/renal/day");
        if (day.Status != 200 || day.Json is not { } d || d.GetProperty("patients").GetArrayLength() == 0) return (Outcome.Fail, $"No dialysis patients due today ({day.Status}).");
        notes.Add($"{d.GetProperty("patients").GetArrayLength()} on today's dialysis list");
        var stock = await n.GetAsync("/api/bloodbank/stock");
        if (stock.Status != 200 || stock.Json is not { } s || s.GetArrayLength() == 0) return (Outcome.Fail, "No blood in stock in the demo data.");
        var unit = await n.PostAsync("/api/bloodbank/units", new { unitNumber = "ROBOT-1", product = "RedCells", bloodGroup = "O Neg", expires = "2099-01-01" });
        if (unit.Status != 403) return (Outcome.Fail, $"A nurse could receive blood into stock ({unit.Status}).");
        notes.Add($"{s.GetArrayLength()} units in stock; nurses can't receive stock");
        var due = await n.GetAsync("/api/cardiology/devices/due");
        if (due.Status != 200 || due.Json is not { } dd || dd.GetArrayLength() == 0) return (Outcome.Fail, "The demo pacemaker check is not due.");
        notes.Add("pacemaker check due");
        var curb = await n.PostAsync("/api/medscores/scores", new { patientId = _patient.Id, kind = "Curb65", answers = new Dictionary<string, string> { ["confusion"] = "true", ["urea"] = "9", ["resp"] = "31", ["systolic"] = "120", ["diastolic"] = "70" } });
        if (curb.Status != 200 || curb.Json is not { } c) return (Outcome.Fail, $"CURB-65 refused ({curb.Status}): {curb.Text}");
        notes.Add($"CURB-65 {c.GetProperty("value").GetDecimal():0} – {c.GetProperty("result").GetString()}");
        return (Outcome.Pass, string.Join("; ", notes) + ".");
    }
}
