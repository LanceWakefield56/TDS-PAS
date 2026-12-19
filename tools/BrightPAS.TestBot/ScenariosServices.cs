using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Supply and support services (0.65.0): a ward count tops up to par and the store picks and delivers it; a cleaner finishes a bed
/// left for cleaning and the bed becomes free; a nurse orders a texture-modified diet; an ambulance arrival is recorded and handed over.</summary>
public sealed partial class Scenarios
{
    private const string ServicesArea = "Support services";

    private async Task ServicesStepsAsync()
    {
        await Step(ServicesArea, "A ward counts its supply cupboard, a top-up goes to the central store and the store picks and delivers it", SvcSupplyAsync);
        await Step(ServicesArea, "A cleaner finishes a bed left for cleaning on the bed board and the bed becomes free", SvcCleanBedAsync);
        await Step(ServicesArea, "A nurse orders a minced diet with thickened drinks for the kitchen", SvcDietAsync);
        await Step(ServicesArea, "An ambulance arrival is recorded with the crew's handover and handed over", SvcHandoverAsync);
    }

    private async Task<(Outcome, string)> SvcSupplyAsync()
    {
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/services?tab=supplies");
        await page.GetByLabel("Store", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Medical ward cupboard" });
        try { await Assertions.Expect(page.GetByRole(AriaRole.Region, new() { Name = "Par levels" }).Locator("tbody tr").First).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The medical ward cupboard shows no par levels."); }
        await page.GetByRole(AriaRole.Button, new() { Name = "Count and top up", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save count", Exact = true }).ClickAsync();
        var note = page.GetByText("Top-up requisition");
        try { await Assertions.Expect(note).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No top-up was made: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var number = Regex.Match(await note.InnerTextAsync(), @"RQ-\d{6}").Value;
        if (number.Length == 0) return (Outcome.Fail, "The top-up requisition number is not shown.");

        var s = await As("support");
        var sp = s.Page;
        await sp.GotoAsync($"{bot.O.Url}/services?tab=supplies");
        var row = sp.Locator("tbody tr", new() { HasText = number });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"The store does not see {number}."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Picked", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Delivered", Exact = true })).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"{number} could not be picked."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Delivered", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"{number} is still open after delivery."); }
        return (Outcome.Pass, $"The count made {number} for everything below par; the store picked and delivered it.");
    }

    private async Task<(Outcome, string)> SvcCleanBedAsync()
    {
        var s = await As("support");
        var page = s.Page;
        await page.GotoAsync($"{bot.O.Url}/services?tab=jobs");
        var row = page.Locator("tbody tr", new() { HasText = "From the bed board." }).First;
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No cleaning job was made for a bed left for cleaning on the bed board."); }
        var m = Regex.Match(await row.InnerTextAsync(), @"(\w[\w ]*ward) bed (\w+)");
        if (!m.Success) return (Outcome.Fail, "The cleaning job does not say which bed.");
        var (ward, bed) = (m.Groups[1].Value, m.Groups[2].Value);
        var number = Regex.Match(await row.InnerTextAsync(), @"CL-\d{6}").Value;
        await row.GetByRole(AriaRole.Button, new() { Name = "Finish job", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.Locator("tbody tr", new() { HasText = number })).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"{number} is still open."); }

        var n = await As("nurse");
        await n.Page.GotoAsync($"{bot.O.Url}/beds");
        var bedRow = n.Page.GetByRole(AriaRole.Region, new() { Name = $"Beds on {ward}" }).Locator("tbody tr").Filter(new() { Has = n.Page.Locator("td:first-child strong", new() { HasTextRegex = new Regex($"^{bed}$") }) });
        try { await Assertions.Expect(bedRow).ToContainTextAsync("Free", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"{ward} {bed} is not free after the clean."); }
        return (Outcome.Pass, $"{number} for {ward} {bed} was finished and the bed shows as free on the bed board.");
    }

    private async Task<(Outcome, string)> SvcDietAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/services?tab=meals");
        await page.GetByRole(AriaRole.Button, new() { Name = "Order a diet", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient.Mrn);
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await dlg.Locator(".picker-results button").First.ClickAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save diet order", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("div.error[role=alert]")).ToContainTextAsync("Choose the diet", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A diet order without a diet was accepted."); }
        await dlg.GetByLabel("Ward", new() { Exact = true }).FillAsync("Robot ward");
        await dlg.GetByLabel("Bed", new() { Exact = true }).FillAsync("R1");
        await dlg.GetByLabel("Diet", new() { Exact = true }).SelectOptionAsync("Soft");
        await dlg.GetByLabel("Food texture").SelectOptionAsync(new SelectOptionValue { Label = "Minced and moist (5)" });
        await dlg.GetByLabel("Drinks").SelectOptionAsync(new SelectOptionValue { Label = "Moderately thick (3)" });
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save diet order", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "Robot ward" });
        try { await Assertions.Expect(row).ToContainTextAsync("Minced and moist (5)", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not saved: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        if (!(await row.InnerTextAsync()).Contains("Moderately thick (3)", StringComparison.Ordinal)) return (Outcome.Fail, "The drink level is not on the meal list.");
        return (Outcome.Pass, "A diet needs a diet chosen; the soft diet with minced food and moderately thick drinks is on the meal list.");
    }

    private async Task<(Outcome, string)> SvcHandoverAsync()
    {
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/services?tab=handover");
        await page.GetByRole(AriaRole.Button, new() { Name = "Record ambulance arrival", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Name given by the crew").FillAsync("Robot Unknown");
        await dlg.GetByLabel("Ambulance service").FillAsync("Robot ambulance");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save arrival", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("div.error[role=alert]")).ToContainTextAsync("Give the crew's handover", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "An arrival without the crew's handover was accepted."); }
        await dlg.GetByLabel("Crew handover (ISBAR)").FillAsync("I: fall at home. S: left hip pain. B: on warfarin. A: obs stable. R: X-ray and INR.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save arrival", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "Robot ambulance" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not saved: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Handed over", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The arrival is still waiting after handover."); }
        return (Outcome.Pass, "An arrival needs the crew's handover; it was recorded and handed over.");
    }
}
