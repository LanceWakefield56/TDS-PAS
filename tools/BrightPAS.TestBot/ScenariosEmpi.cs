using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Master patient index (0.62.0): the privacy officer links a lab identity whose first name is misspelt, then looks for duplicates
/// and asks for the second registration of a patient to be merged (it then waits in Identity checks for a second person).</summary>
public sealed partial class Scenarios
{
    private const string EmpiArea = "Master patient index";

    private async Task EmpiStepsAsync()
    {
        await Step(EmpiArea, "The privacy officer links a lab identity with a misspelt first name", EmpiLinkAsync);
        await Step(EmpiArea, "A duplicate registration is found and sent for a merge with a second-person check", EmpiDuplicateAsync);
    }

    private async Task<(Outcome, string)> EmpiLinkAsync()
    {
        var po = await As("privacy");
        var page = po.Page;
        await page.GotoAsync($"{bot.O.Url}/empi");
        var row = page.Locator("tbody tr", new() { HasText = "Harpret" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The lab identity with the misspelt first name is not on the review list."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Same person – link", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Link not saved: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        await page.GotoAsync($"{bot.O.Url}/empi?tab=identities");
        var linked = page.Locator("tbody tr", new() { HasText = "L-1003" });
        try { await Assertions.Expect(linked).ToContainTextAsync("Linked", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The lab number L-1003 does not show as linked."); }
        return (Outcome.Pass, "The possible match was reviewed and the lab's number L-1003 is now linked to the patient.");
    }

    private async Task<(Outcome, string)> EmpiDuplicateAsync()
    {
        var po = await As("privacy");
        var page = po.Page;
        await page.GotoAsync($"{bot.O.Url}/empi");
        await page.GetByRole(AriaRole.Button, new() { Name = "Look for duplicates", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.GetByText("new possible duplicate(s) found")).ToBeVisibleAsync(new() { Timeout = 30000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The duplicate scan did not finish: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        var row = page.Locator("tbody tr", new() { HasText = "Barbra" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The second registration (Barbra) was not found as a possible duplicate."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Same person – ask to merge", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        var err = dlg.Locator("div.error[role=alert]");
        try { await Assertions.Expect(err).ToContainTextAsync("Give the reason", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A merge request without a reason was accepted."); }
        await dlg.GetByLabel("How you confirmed they are the same person").FillAsync("Same date of birth, mobile and city; spelling of Barbara checked (robot).");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Merge request not saved: " + string.Join(" ", await err.AllInnerTextsAsync())); }
        await page.GotoAsync($"{bot.O.Url}/admin/identity");
        try { await Assertions.Expect(page.GetByText("EMPI duplicate check").First).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The merge request is not waiting in Identity checks."); }
        return (Outcome.Pass, "The scan found the second registration; the merge needs a reason and then waits in Identity checks for a second person.");
    }
}
