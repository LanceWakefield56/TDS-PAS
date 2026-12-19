using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Medical specialties 1 (0.70.0): a nurse records ICU fluids on screen; maternity warning signs, the oncology second check and
/// the mental health caseload through the API.</summary>
public sealed partial class Scenarios
{
    private const string SpecialtiesArea = "Medical specialties (maternity, ICU, oncology, mental health)";

    private async Task SpecialtiesStepsAsync()
    {
        await Step(SpecialtiesArea, "A nurse records fluid for the demo ICU patient from the ICU board", IcuFluidAsync);
        await Step(SpecialtiesArea, "Antenatal warning signs, chemotherapy second check and mental health reviews", SpecialtiesApiAsync);
    }

    private async Task<(Outcome, string)> IcuFluidAsync()
    {
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/icu");
        var row = page.Locator("tbody tr", new() { HasText = "ICU 1" }).First;
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo ICU patient is not on the ICU board."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Open patient" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Add fluid" }).ClickAsync();
        await page.GetByLabel("Amount (ml)").FillAsync("250");
        await page.GetByLabel("What (e.g. IV saline, urine)").FillAsync("Robot oral fluids");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save fluid" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("tbody tr", new() { HasText = "Robot oral fluids" }).First).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The fluid did not appear: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "250 ml recorded on the ICU fluid chart.");
    }

    private async Task<(Outcome, string)> SpecialtiesApiAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var notes = new List<string>();

        var matR = await n.GetAsync("/api/maternity/caseload");
        if (matR.Status != 200 || matR.Json is not { } mat) return (Outcome.Fail, $"/api/maternity/caseload failed ({matR.Status}).");
        var flagged = mat.EnumerateArray().Any(x => x.GetProperty("warnings").ValueKind == JsonValueKind.String);
        if (!flagged) return (Outcome.Fail, "No demo pregnancy shows warning signs on the caseload.");
        notes.Add("antenatal warning signs shown");

        var dueR = await n.GetAsync("/api/oncology/due");
        if (dueR.Status != 200 || dueR.Json is not { } due) return (Outcome.Fail, $"/api/oncology/due failed ({dueR.Status}).");
        if (due.GetArrayLength() == 0) return (Outcome.Fail, "No chemotherapy cycles due in the demo data.");
        var chemo = await n.PostAsync("/api/oncology/plans", new { patientId = _patient.Id });
        if (chemo.Status != 403) return (Outcome.Fail, $"A nurse could start a chemotherapy plan ({chemo.Status}).");
        notes.Add("nurse can't prescribe chemotherapy");

        var mhR = await n.GetAsync("/api/mentalhealth/caseload");
        if (mhR.Status != 200 || mhR.Json is not { } mh) return (Outcome.Fail, $"/api/mentalhealth/caseload failed ({mhR.Status}).");
        var reviews = mh.EnumerateArray().SelectMany(x => x.GetProperty("due").EnumerateArray().Select(d => d.GetString())).ToList();
        if (!reviews.Any(d => d!.StartsWith("Legal status review", StringComparison.Ordinal))) return (Outcome.Fail, "The demo legal status review is not flagged as due.");
        notes.Add($"{reviews.Count} mental health review(s) flagged");
        return (Outcome.Pass, string.Join("; ", notes) + ".");
    }
}
