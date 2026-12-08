using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Radiology (0.58.0): the radiologist vets the urgent ED chest X-ray; the radiographer books it, marks arrival and records the
/// examination; the radiologist reports a critical result and records who was told.</summary>
public sealed partial class Scenarios
{
    private const string RisArea = "Radiology";
    private const string RisQuestion = "Fever and cough – pneumonia?";

    private async Task RadiologyStepsAsync()
    {
        await Step(RisArea, "A radiologist vets the urgent ED chest X-ray", RisVetAsync);
        await Step(RisArea, "A radiographer books it, the patient arrives and the examination is recorded", RisPerformAsync);
        await Step(RisArea, "The radiologist reports a critical result and records who was told", RisReportAsync);
    }

    private async Task<(Outcome, string)> RisVetAsync()
    {
        var rad = await As("radiologist");
        var page = rad.Page;
        await page.GotoAsync($"{bot.O.Url}/radiology");
        var row = page.Locator("tbody tr", new() { HasText = RisQuestion });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Vet", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Protocol (optional)").FillAsync("PA and lateral");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("To book", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not vetted: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "Accepted with a protocol; the order moved to To book.");
    }

    private async Task<(Outcome, string)> RisPerformAsync()
    {
        var rg = await As("radiographer");
        var page = rg.Page;
        await page.GotoAsync($"{bot.O.Url}/radiology");
        var row = page.Locator("tbody tr", new() { HasText = RisQuestion });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Book", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Date").FillAsync(NzNow.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        await dlg.GetByLabel("Time").FillAsync("08:00");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        var close = dlg.GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true });
        try { await Assertions.Expect(row).ToContainTextAsync("Booked", new() { Timeout = 15000 }); }
        catch (PlaywrightException)
        {
            if (await dlg.GetByText("Imaging worklist accession").CountAsync() == 0) return (Outcome.Fail, "Not booked: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync()));
        }
        var accession = await dlg.GetByText("Imaging worklist accession").CountAsync() > 0;
        if (await dlg.IsVisibleAsync()) await close.ClickAsync();
        await Assertions.Expect(row).ToContainTextAsync("Booked", new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Arrived", Exact = true }).ClickAsync();
        await Assertions.Expect(row).ToContainTextAsync("Arrived", new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Examination done" }).ClickAsync();
        var preg = dlg.GetByLabel("Pregnancy check");
        if (await preg.CountAsync() > 0) await preg.SelectOptionAsync("NotPregnant");
        await dlg.GetByLabel("Dose").FillAsync("0.1");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("To report", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Examination not recorded: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, $"Booked{(accession ? " (imaging worklist entry made)" : "")}, arrived, examination recorded with dose – now to report.");
    }

    private async Task<(Outcome, string)> RisReportAsync()
    {
        var rad = await As("radiologist");
        var page = rad.Page;
        await page.GotoAsync($"{bot.O.Url}/radiology");
        await page.GetByRole(AriaRole.Button, new() { Name = "To report", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = RisQuestion });
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 });
        await row.GetByRole(AriaRole.Button, new() { Name = "Write report" }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Findings").FillAsync("Right lower lobe consolidation with a moderate effusion. Robot test.");
        await dlg.GetByLabel("Conclusion").FillAsync("Right lower lobe pneumonia with effusion.");
        await dlg.GetByLabel("Critical result – needs action now").CheckAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        var refused = dlg.Locator("[role=alert]");
        await Assertions.Expect(refused).ToContainTextAsync("say who", new() { Timeout = 15000 });
        await dlg.GetByLabel("Told to (name and role)").FillAsync("ED registrar by phone (robot)");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not reported: " + string.Join(" ", await refused.AllInnerTextsAsync())); }
        return (Outcome.Pass, "A critical report needs the name of who was told; once given, the report is saved and leaves the reporting list.");
    }
}
