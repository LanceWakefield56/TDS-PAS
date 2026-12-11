using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Emergency department (0.54.0): the board shows the demo patients; a nurse books in the test patient and triages them on screen.</summary>
public sealed partial class Scenarios
{
    private const string EdArea = "Emergency department";

    private async Task EdStepsAsync()
    {
        await Step(EdArea, "ED board shows the patients in the department with their category and bay", EdBoardAsync);
        await Step(EdArea, "A nurse books in a patient and triages them (category 3)", EdArriveAsync);
    }

    private async Task<(Outcome, string)> EdBoardAsync()
    {
        var nurse = await As("nurse");
        await nurse.Page.GotoAsync($"{bot.O.Url}/ed");
        var board = nurse.Page.GetByRole(AriaRole.Region, new() { Name = "Emergency department board" });
        await Assertions.Expect(board).ToBeVisibleAsync(new() { Timeout = 15000 });
        var resus = await board.GetByText("Resus 1", new() { Exact = true }).CountAsync();
        var rows = await board.Locator("tbody tr").CountAsync();
        return resus == 1 && rows >= 4 ? (Outcome.Pass, $"{rows} patients on the board, one in Resus 1.") : (Outcome.Fail, $"{rows} rows, Resus 1 shown {resus} time(s).");
    }

    private async Task<(Outcome, string)> EdArriveAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync($"{bot.O.Url}/ed");
        await page.GetByRole(AriaRole.Button, new() { Name = "Book in a patient" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient.Mrn);
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await dlg.Locator(".picker-results button").First.ClickAsync();
        await dlg.GetByLabel("Arrived by").SelectOptionAsync("Ambulance");
        await dlg.GetByLabel("Presenting complaint").FillAsync("Robot test – abdominal pain");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Book in", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "Robot test – abdominal pain" });
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Booked-in patient not on the board: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Triage", Exact = true }).ClickAsync();
        await dlg.Locator("select").SelectOptionAsync("3");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(dlg).ToBeHiddenAsync(new() { Timeout = 15000 });
        try { await Assertions.Expect(row.Locator("td").First).ToHaveTextAsync("3", new() { Timeout = 10000 }); } catch (PlaywrightException) { }
        var cat = (await row.Locator("td").First.InnerTextAsync()).Trim();
        // Tidy up: the patient leaves without being seen so later steps start clean.
        var board = await nurse.GetAsync("/api/ed/board");
        foreach (var r in board.Json!.Value.EnumerateArray())
            if (r.GetProperty("patientId").GetString() == _patient.Id)
                await nurse.PostAsync($"/api/ed/{r.GetProperty("id").GetString()}/depart", new { outcome = "LeftWithoutBeingSeen", note = "Robot test" });
        return cat == "3" ? (Outcome.Pass, "Booked in by ambulance, triaged category 3, shown on the board.") : (Outcome.Fail, $"Category cell shows '{cat}'.");
    }
}
