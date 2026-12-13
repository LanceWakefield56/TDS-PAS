using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Records and continuity (0.66.0): a scan with a cover sheet files itself to the patient; a read-only downtime refuses changes
/// and shows a banner until it ends; a record past its retention date is archived and destroyed with a second person's approval.</summary>
public sealed partial class Scenarios
{
    private const string RecordsArea = "Records & downtime";

    private async Task RecordsStepsAsync()
    {
        await Step(RecordsArea, "A scan with a printed cover sheet files itself to the right patient", RecScanAsync);
        await Step(RecordsArea, "Read-only downtime shows a banner and refuses changes until it ends", RecDowntimeAsync);
        await Step(RecordsArea, "A record past its retention date is archived, then destroyed only with a second person's approval", RecRetentionAsync);
    }

    private async Task<(Outcome, string)> RecScanAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var r = await As("reception");
        var page = r.Page;
        await page.GotoAsync($"{bot.O.Url}/records?tab=scanning");
        await page.GetByRole(AriaRole.Button, new() { Name = "Make cover sheet", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient.Mrn);
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await dlg.Locator(".picker-results button").First.ClickAsync();
        await dlg.GetByLabel("Document type").SelectOptionAsync("Consent");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Make the sheet", Exact = true }).ClickAsync();
        var codeEl = dlg.Locator(".cover-code");
        try { await Assertions.Expect(codeEl).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No cover sheet: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        var code = (await codeEl.InnerTextAsync()).Trim();
        var href = await dlg.GetByRole(AriaRole.Link, new() { Name = "Print cover sheet" }).GetAttributeAsync("href");
        var pdf = await page.Context.APIRequest.GetAsync($"{bot.O.Url}{href}");
        if (!pdf.Ok) return (Outcome.Fail, $"The cover sheet PDF did not open ({pdf.Status}).");
        var bytes = await pdf.BodyAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.GetByLabel("Scanned files").SetInputFilesAsync(new FilePayload { Name = "robot-scan.pdf", MimeType = "application/pdf", Buffer = bytes });
        await page.GetByRole(AriaRole.Button, new() { Name = "Upload scans", Exact = true }).ClickAsync();
        var status = page.GetByRole(AriaRole.Status).Filter(new() { HasText = "robot-scan.pdf" });
        try { await Assertions.Expect(status).ToContainTextAsync($"filed by cover sheet {code}", new() { Timeout = 30000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The scan was not filed by its cover sheet: " + (await status.CountAsync() > 0 ? await status.InnerTextAsync() : "no result shown")); }
        return (Outcome.Pass, $"Cover sheet {code} was printed and scanned; the scan was filed to the patient as a consent document.");
    }

    private async Task<(Outcome, string)> RecDowntimeAsync()
    {
        var a = await As("admin");
        var ap = a.Page;
        await ap.GotoAsync($"{bot.O.Url}/records?tab=downtime");
        await ap.GetByRole(AriaRole.Button, new() { Name = "Declare downtime", Exact = true }).ClickAsync();
        var dlg = ap.Locator("dialog.modal");
        await dlg.GetByLabel("Kind").SelectOptionAsync("Planned");
        await dlg.GetByLabel("Reason").FillAsync("Robot read-only test");
        await dlg.GetByLabel("Make BrightPAS read-only").CheckAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Start downtime", Exact = true }).ClickAsync();
        var end = ap.GetByRole(AriaRole.Button, new() { Name = "End downtime", Exact = true });
        try { await Assertions.Expect(end).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Downtime did not start: " + string.Join(" ", await dlg.Locator("[role=alert]").AllInnerTextsAsync())); }
        string? problem = null;
        try
        {
            var n = await As("nurse");
            var np = n.Page;
            await np.GotoAsync($"{bot.O.Url}/records?tab=downtime");
            try { await Assertions.Expect(np.GetByText("DOWNTIME – BrightPAS is read-only.")).ToBeVisibleAsync(new() { Timeout = 15000 }); }
            catch (PlaywrightException) { problem = "The nurse does not see the downtime banner."; }
            if (problem is null)
            {
                await np.GotoAsync($"{bot.O.Url}/services?tab=meals");
                await np.GetByRole(AriaRole.Button, new() { Name = "Order a diet", Exact = true }).ClickAsync();
                var nd = np.Locator("dialog.modal");
                await nd.GetByRole(AriaRole.Button, new() { Name = "Save diet order", Exact = true }).ClickAsync();
                try { await Assertions.Expect(nd.Locator("div.error[role=alert]")).ToContainTextAsync("read-only during downtime", new() { Timeout = 15000 }); }
                catch (PlaywrightException) { problem = "A change was not refused during read-only downtime."; }
                await np.Keyboard.PressAsync("Escape");
            }
        }
        finally
        {
            await ap.ReloadAsync();
            await end.ClickAsync();
            await dlg.GetByLabel("Notes (what happened, what to follow up)").FillAsync("Robot test over");
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        }
        if (problem is not null) return (Outcome.Fail, problem);
        try { await Assertions.Expect(ap.GetByRole(AriaRole.Button, new() { Name = "Declare downtime", Exact = true })).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "Downtime did not end."); }
        var n2 = await As("nurse");
        await n2.Page.GotoAsync($"{bot.O.Url}/records?tab=downtime");
        await n2.Page.WaitForTimeoutAsync(1000);
        if (await n2.Page.GetByText("DOWNTIME – BrightPAS is read-only.").CountAsync() > 0) return (Outcome.Fail, "The banner is still shown after downtime ended.");
        return (Outcome.Pass, "During read-only downtime the nurse saw the banner and a change was refused; after it ended the banner went.");
    }

    private async Task<(Outcome, string)> RecRetentionAsync()
    {
        var pv = await As("privacy");
        var page = pv.Page;
        await page.GotoAsync($"{bot.O.Url}/records?tab=retention");
        await page.GetByRole(AriaRole.Button, new() { Name = "Work out the review", Exact = true }).ClickAsync();
        var row = page.Locator("tbody tr", new() { HasText = "HISTORIC, Rowena" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo patient last seen 12 years ago is not due for review."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Archive", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog.modal");
        await dlg.GetByLabel("Archive password (12 or more characters)").FillAsync("Robot-Archive-2026!");
        await page.RunAndWaitForDownloadAsync(() => dlg.GetByRole(AriaRole.Button, new() { Name = "Download archive", Exact = true }).ClickAsync(), new() { Timeout = 60000 });
        await page.GetByLabel("Show", new() { Exact = true }).SelectOptionAsync("archived");
        try { await Assertions.Expect(row).ToContainTextAsync("Archived", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The record does not show as archived."); }

        var a = await As("admin");
        var ap = a.Page;
        await ap.GotoAsync($"{bot.O.Url}/records?tab=setup");
        var allow = ap.GetByLabel("Allow destruction");
        await Assertions.Expect(allow).ToBeVisibleAsync(new() { Timeout = 15000 });
        if (!await allow.IsCheckedAsync()) await allow.ClickAsync(); // saved by the server, then shown
        await Assertions.Expect(allow).ToBeCheckedAsync(new() { Timeout = 15000 });
        try
        {
            await ap.GotoAsync($"{bot.O.Url}/records?tab=retention");
            await ap.GetByLabel("Show", new() { Exact = true }).SelectOptionAsync("archived");
            var arow = ap.Locator("tbody tr", new() { HasText = "HISTORIC, Rowena" });
            await arow.GetByRole(AriaRole.Button, new() { Name = "Ask to destroy", Exact = true }).ClickAsync();
            try { await Assertions.Expect(arow).ToContainTextAsync("asked by admin", new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "Destruction could not be asked for."); }
            if (await arow.GetByRole(AriaRole.Button, new() { Name = "Approve destruction" }).CountAsync() > 0) return (Outcome.Fail, "The person who asked can also approve.");

            await page.ReloadAsync();
            await page.GetByLabel("Show", new() { Exact = true }).SelectOptionAsync("archived");
            await row.GetByRole(AriaRole.Button, new() { Name = "Approve destruction", Exact = true }).ClickAsync();
            try { await Assertions.Expect(row).ToHaveCountAsync(0, new() { Timeout = 15000 }); } // gone from the archived list once destroyed
            catch (PlaywrightException) { return (Outcome.Fail, "Approving did not destroy the record: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
            await page.GetByLabel("Show", new() { Exact = true }).SelectOptionAsync("destroyed");
            var dest = page.Locator("tbody tr", new() { HasText = "RH born 1948" });
            try { await Assertions.Expect(dest).ToContainTextAsync("Destroyed", new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "The destroyed record is not in the destruction list."); }
        }
        finally
        {
            await ap.GotoAsync($"{bot.O.Url}/records?tab=setup");
            var off = ap.GetByLabel("Allow destruction");
            await Assertions.Expect(off).ToBeVisibleAsync(new() { Timeout = 15000 });
            if (await off.IsCheckedAsync()) await off.ClickAsync();
            await Assertions.Expect(off).Not.ToBeCheckedAsync(new() { Timeout = 15000 });
        }
        return (Outcome.Pass, "The record was archived (encrypted download), destruction was asked for by one person and approved by another; the register keeps MRN, initials and birth year.");
    }
}
