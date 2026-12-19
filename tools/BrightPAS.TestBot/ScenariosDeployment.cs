using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Deployment (0.87.0): print locations for Citrix / shared desktops – the admin screen and picking a location in the top bar.</summary>
public sealed partial class Scenarios
{
    private const string DeploymentArea = "Deployment";

    private async Task DeploymentStepsAsync()
    {
        await Step(DeploymentArea, "Print locations show the demo areas and an administrator adds one in a pop-up; a nurse is kept out", PrintLocationsAdminAsync);
        await Step(DeploymentArea, "Picking the nurses' station in the top bar sends labels to its DYMO printer; automatic goes back to the default", PrintLocationPickAsync);
    }

    private async Task<(Outcome, string)> PrintLocationsAdminAsync()
    {
        var admin = await As("admin");
        var page = admin.Page;
        await page.GotoAsync(bot.O.Url + "/admin/security");
        var section = page.Locator("section", new() { Has = page.GetByRole(AriaRole.Heading, new() { Name = "Print locations", Exact = true }) });
        foreach (var text in new[] { "Admissions desk", "Nurses' station", "192.168.1.0/25", "NURSES-LASER" })
        {
            try { await Assertions.Expect(section).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"Print locations: \"{text}\" not shown."); }
        }
        var code = "ROBOT" + DateTime.UtcNow.ToString("HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        await section.GetByRole(AriaRole.Button, new() { Name = "Add print location" }).ClickAsync();
        var dlg = page.Locator("dialog, .modal").Last;
        await dlg.Locator("label:has-text('Code') input").FillAsync(code);
        await dlg.Locator("label:has-text('Name') input").First.FillAsync("Robot room " + code);
        await dlg.Locator("label:has-text('Network addresses') input").FillAsync("10.99.0.0/99");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("[role=alert]")).ToContainTextAsync("is not an address", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "A wrong address range was not refused in the pop-up."); }
        await dlg.Locator("label:has-text('Network addresses') input").FillAsync("10.99.0.0/16");
        await dlg.Locator("label:has-text('Label printer') select").SelectOptionAsync(new SelectOptionValue { Label = "Nurses' station labels (DYMO)" });
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        try { await Assertions.Expect(section.Locator("tr", new() { HasText = code })).ToContainTextAsync("Nurses' station labels (DYMO)", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The new print location did not show in the list."); }
        R.Gallery("/admin/security — print locations", await admin.ShotAsync("print-locations", fullPage: true));
        var nurse = await As("nurse");
        if ((await nurse.GetAsync("/api/admin/print-locations")).Status != 403) return (Outcome.Fail, "A nurse could see the print location settings.");
        return (Outcome.Pass, $"Admissions desk and Nurses' station show; a wrong range is refused; {code} added with the DYMO label printer; the nurse is kept out.");
    }

    private async Task<(Outcome, string)> PrintLocationPickAsync()
    {
        var s = await PatientPageAsync();
        var page = s.Page;
        var pick = page.Locator("header select[aria-label='Print location']");
        try { await Assertions.Expect(pick).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No print location picker in the top bar."); }
        try
        {
            await pick.SelectOptionAsync(new SelectOptionValue { Label = "Nurses' station" });
            await page.ReloadAsync();
            try { await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Print labels (DYMO)" })).ToBeVisibleAsync(new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "After picking the nurses' station, labels did not go to its DYMO printer."); }
            R.Gallery("Patient record — print location picked", await s.ShotAsync("print-location-picked"));
        }
        finally
        {
            // Back to automatic so later steps print to the default printers.
            await pick.SelectOptionAsync(new SelectOptionValue { Value = "" });
            await page.ReloadAsync();
        }
        if (await page.GetByRole(AriaRole.Link, new() { Name = "Print labels (DYMO)" }).CountAsync() > 0)
            return (Outcome.Fail, "Back on automatic, labels still went to the nurses' station printer.");
        return (Outcome.Pass, "Picked Nurses' station: the patient record offers DYMO labels (that area's printer); automatic goes back to the default Zebra.");
    }
}
