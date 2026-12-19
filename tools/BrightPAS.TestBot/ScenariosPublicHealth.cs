using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Public health and infection control (0.64.0): a nurse records a whooping cough notification as phoned through; the infection
/// control lead traces the contacts of a patient with influenza from the bed history; a nurse records a flu vaccine (batch required).</summary>
public sealed partial class Scenarios
{
    private const string PublicHealthArea = "Public health & infection";

    private async Task PublicHealthStepsAsync()
    {
        await Step(PublicHealthArea, "A nurse records a notifiable disease as phoned through to the Medical Officer of Health", PhNotifyAsync);
        await Step(PublicHealthArea, "Infection control finds the contacts of a patient with influenza from the bed history", PhContactsAsync);
        await Step(PublicHealthArea, "A nurse records a flu vaccine with its batch number", PhImmuniseAsync);
    }

    private async Task<(Outcome, string)> PhNotifyAsync()
    {
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/publichealth");
        var row = page.Locator("tbody tr", new() { HasText = "Pertussis" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo whooping cough notification is not listed."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Record as notified", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("How").SelectOptionAsync("Phone");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("div.error[role=alert]")).ToContainTextAsync("Give the name of the person you spoke to", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A phone notification without the person spoken to was accepted."); }
        await dlg.GetByLabel("Person spoken to or reference").FillAsync("Public health nurse on call (robot)");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToContainTextAsync("Sent (Phone)", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not recorded: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "A phone notification needs the person spoken to; the whooping cough notification now shows as sent by phone.");
    }

    private async Task<(Outcome, string)> PhContactsAsync()
    {
        var q = await As("quality");
        var page = q.Page;
        await page.GotoAsync($"{bot.O.Url}/publichealth?tab=infections");
        var row = page.Locator("tbody tr", new() { HasText = "Influenza" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo influenza case is not listed."); }
        if (!(await row.InnerTextAsync()).Contains("Droplet precautions", StringComparison.Ordinal)) return (Outcome.Fail, "The influenza patient does not show as isolated with droplet precautions.");
        await row.GetByRole(AriaRole.Button, new() { Name = "Open record", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find contacts from the bed history", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.GetByText("new contact(s) found")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Tracing failed: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var contacts = dlg.Locator("tbody tr");
        try { await Assertions.Expect(contacts.First).ToContainTextAsync("Medical ward", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No contacts on the medical ward were found."); }
        var count = await contacts.CountAsync();
        if (count < 2) return (Outcome.Fail, $"{count} contact(s) found; the medical ward demo has two other patients who overlapped.");
        await contacts.First.GetByLabel("Screening").SelectOptionAsync("Negative");
        try { await Assertions.Expect(dlg.GetByText("Saved.")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The screening result was not saved."); }
        return (Outcome.Pass, $"{count} patients who shared the medical ward were listed as contacts; a screening result was saved.");
    }

    private async Task<(Outcome, string)> PhImmuniseAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/publichealth?tab=immunisations");
        await page.GetByRole(AriaRole.Button, new() { Name = "Record an immunisation", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient.Mrn);
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await dlg.Locator(".picker-results button").First.ClickAsync();
        await dlg.GetByLabel("Vaccine").SelectOptionAsync(new SelectOptionValue { Label = "Influenza (seasonal)" });
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save immunisation", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("div.error[role=alert]")).ToContainTextAsync("Give the batch number", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A vaccine given here was accepted without a batch number."); }
        await dlg.GetByLabel("Batch").FillAsync("ROBOT-FLU-1");
        await dlg.GetByLabel("Where given").SelectOptionAsync("Left arm");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save immunisation", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "ROBOT-FLU-1" });
        try { await Assertions.Expect(row.First).ToContainTextAsync("Not for the register", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Not saved: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "A dose given here needs its batch; the robot's test patient is kept out of the national register file.");
    }
}
