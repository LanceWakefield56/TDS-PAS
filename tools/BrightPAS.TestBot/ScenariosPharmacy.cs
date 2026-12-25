using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Pharmacy (0.57.0): the pharmacist checks and dispenses the urgent theatre request; a nurse asks for a medicine for the test
/// patient; the controlled drug register shows the running balance.</summary>
public sealed partial class Scenarios
{
    private const string PharmArea = "Pharmacy";

    private async Task PharmacyStepsAsync()
    {
        await Step(PharmArea, "The pharmacist checks and dispenses the urgent theatre request", PharmCheckDispenseAsync);
        await Step(PharmArea, "A nurse asks the pharmacy for a medicine for a patient", PharmRequestAsync);
        await Step(PharmArea, "The controlled drug register shows each movement with its running balance", PharmRegisterAsync);
    }

    private async Task<(Outcome, string)> PharmCheckDispenseAsync()
    {
        var ph = await As("pharmacist");
        var page = ph.Page;
        await page.GotoAsync($"{bot.O.Url}/pharmacy");
        var row = page.Locator("tbody tr", new() { HasText = "Cefazolin" });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Check", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Note (optional)").FillAsync("Robot check – dose OK");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Dispense", Exact = true })).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not checked: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Dispense", Exact = true }).ClickAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("Ready to collect", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not dispensed: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "Urgent cefazolin request checked by the pharmacist and dispensed; shown as ready to collect.");
    }

    private async Task<(Outcome, string)> PharmRequestAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync($"{bot.O.Url}/pharmacy");
        await page.GetByRole(AriaRole.Button, new() { Name = "Ask for a medicine" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient.Mrn);
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await dlg.Locator(".picker-results button").First.ClickAsync();
        await dlg.GetByLabel("Medicine").SelectOptionAsync(new SelectOptionValue { Label = "Enoxaparin 40 mg (syringe)" });
        await dlg.GetByLabel("How many").FillAsync("5");
        await dlg.GetByLabel("Directions").FillAsync("Robot test – 40 mg once a day");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Send request" }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "Robot test – 40 mg once a day" });
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not sent: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var text = await row.InnerTextAsync();
        // Tidy up so later runs start clean.
        var mine = await nurse.GetAsync($"/api/pharmacy/patient/{_patient.Id}");
        foreach (var r in mine.Json!.Value.EnumerateArray())
            if (r.GetProperty("status").GetString() is "Requested" or "Checked")
                await nurse.PostAsync($"/api/pharmacy/requests/{r.GetProperty("id").GetString()}/cancel", new { reason = "Robot test" });
        return text.Contains("Waiting for check", StringComparison.Ordinal) ? (Outcome.Pass, "Request sent from the ward and waiting for the pharmacist's check.") : (Outcome.Fail, "Row: " + text);
    }

    private async Task<(Outcome, string)> PharmRegisterAsync()
    {
        var ph = await As("pharmacist");
        var page = ph.Page;
        await page.GotoAsync($"{bot.O.Url}/pharmacy?tab=register");
        await page.GetByLabel("Medicine").SelectOptionAsync(new SelectOptionValue { Label = "Fentanyl 100 microgram/2 mL" });
        await page.GetByLabel("Location").SelectOptionAsync(new SelectOptionValue { Label = "Pharmacy store" });
        var table = page.GetByRole(AriaRole.Region, new() { Name = "Controlled drug register" });
        await Assertions.Expect(table).ToBeVisibleAsync(new() { Timeout = 15000 });
        var rows = table.Locator("tbody tr");
        await Assertions.Expect(rows).ToHaveCountAsync(2, new() { Timeout = 15000 });
        var last = (await rows.Nth(1).Locator("td").Nth(5).InnerTextAsync()).Trim();
        var witness = await rows.Nth(1).InnerTextAsync();
        return last == "10" && witness.Contains("Demo Witness RN", StringComparison.Ordinal)
            ? (Outcome.Pass, "Received 20, moved 10 to theatre – balance 10, each with a witness.") : (Outcome.Fail, $"Balance '{last}', row: {witness}");
    }
}
