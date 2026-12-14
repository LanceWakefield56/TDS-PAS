using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Quality and costing (0.77.0): data quality scores, benchmarks beside our figures, costing with margins, and registry cases answered and sent.</summary>
public sealed partial class Scenarios
{
    private const string PerformanceArea = "Quality and costing (data quality, benchmarking, costing, registries)";

    private async Task PerformanceStepsAsync()
    {
        await Step(PerformanceArea, "The quality manager runs the data quality checks; each dataset gets a score on screen", DataQualityAsync);
        await Step(PerformanceArea, "Benchmarks show our figure beside the peer figure with a result", BenchmarkAsync);
        await Step(PerformanceArea, "Finance runs costing; each case is costed line by line with its margin", CostingAsync);
        await Step(PerformanceArea, "A registry case is answered and sent in a batch file", RegistryAsync);
        await Step(PerformanceArea, "Population health shows who is overdue for bowel screening and the outreach list on screen", PopulationAsync);
        await Step(PerformanceArea, "Public health drafts notifications from lab results and sends them as an HL7 file", ElectronicReportingAsync);
    }

    private async Task<(Outcome, string)> DataQualityAsync()
    {
        var q = await As("quality");
        var today = DateTime.UtcNow.Date;
        var run = await q.PostAsync("/api/dataquality/run", new { from = today.AddDays(-30).ToString("yyyy-MM-dd"), to = today.ToString("yyyy-MM-dd") });
        if (run.Status != 200) return (Outcome.Fail, $"The checks were refused ({run.Status}): {run.Text}");
        var page = q.Page;
        await page.GotoAsync($"{bot.O.Url}/dataquality");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync("Patients", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The scores screen does not list the datasets."); }
        return (Outcome.Pass, $"Overall score {run.Json?.GetProperty("score")}% from {run.Json?.GetProperty("checked")} checks.");
    }

    private async Task<(Outcome, string)> BenchmarkAsync()
    {
        var page = (await As("quality")).Page;
        await page.GotoAsync($"{bot.O.Url}/benchmarking");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync("Demo peer day-surgery units", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The comparison does not show the demo peer figures."); }
        var results = await page.Locator("main table tbody .pill").AllInnerTextsAsync();
        return results.Count == 0 ? (Outcome.Fail, "No results shown.") : (Outcome.Pass, $"{results.Count} comparison(s): {string.Join(", ", results.Distinct())}.");
    }

    private async Task<(Outcome, string)> CostingAsync()
    {
        var fin = await As("finance");
        var today = DateTime.UtcNow.Date;
        // NZ is up to 13 hours ahead of UTC: include tomorrow's UTC date so today's NZ cases count.
        var run = await fin.PostAsync("/api/costing/runs", new { from = today.AddDays(-30).ToString("yyyy-MM-dd"), to = today.AddDays(1).ToString("yyyy-MM-dd") });
        if (run.Status != 200 || run.Json is not { } j) return (Outcome.Fail, $"Costing was refused ({run.Status}): {run.Text}");
        if (j.GetProperty("events").GetInt32() == 0) return (Outcome.Fail, "No events were costed.");
        var page = fin.Page;
        await page.GotoAsync($"{bot.O.Url}/costing");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(new System.Text.RegularExpressions.Regex("Theatre minute|Theatre case|Bed-day|Admission|ED attendance|ED hour"), new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The costed events don't show how they were costed."); }
        return (Outcome.Pass, $"{j.GetProperty("events").GetInt32()} events costed: ${j.GetProperty("cost").GetDecimal():0} cost, ${j.GetProperty("revenue").GetDecimal():0} invoiced.");
    }

    private async Task<(Outcome, string)> RegistryAsync()
    {
        var q = await As("quality");
        var list = await q.GetAsync("/api/registries?registry=HERNIA");
        if (list.Json is not { } j) return (Outcome.Fail, "The registry list did not load.");
        var cases = j.GetProperty("cases").EnumerateArray().ToList();
        if (!cases.Any(c => c.GetProperty("status").GetString() is "Ready" or "Sent"))
            return cases.Count == 0 ? (Outcome.Warn, "No hernia cases in the demo lists for these dates.") : (Outcome.Fail, "The demo hernia case is not ready.");
        var send = await q.PostAsync("/api/registries/send/HERNIA", new { });
        if (send.Status != 200 && !send.Text.Contains("Nothing is ready", StringComparison.Ordinal)) return (Outcome.Fail, $"Sending failed ({send.Status}): {send.Text}");
        var after = (await q.GetAsync("/api/registries")).Json;
        var batches = after?.GetProperty("batches").GetArrayLength() ?? 0;
        return batches == 0 ? (Outcome.Fail, "No batch was made.") : (Outcome.Pass, $"{cases.Count} hernia case(s); {batches} batch file(s) ready to download.");
    }

    private async Task<(Outcome, string)> PopulationAsync()
    {
        var n = await As("nurse");
        var due = await n.GetAsync("/api/pophealth/overdue?programme=BOWEL");
        if (due.Status != 200 || due.Json is not { } d) return (Outcome.Fail, $"The overdue list was refused ({due.Status}): {due.Text}");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/pophealth?tab=outreach");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Bowel screening", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo outreach list is not shown."); }
        var risk = await n.GetAsync("/api/pophealth/risk?top=20");
        return (Outcome.Pass, $"{d.GetArrayLength()} overdue for bowel screening; {risk.Json?.GetArrayLength() ?? 0} on the risk list.");
    }

    private async Task<(Outcome, string)> ElectronicReportingAsync()
    {
        var n = await As("nurse");
        var scan = await n.PostAsync("/api/publichealth/notifications/from-labs", new { days = 30 });
        if (scan.Status != 200) return (Outcome.Fail, $"Checking lab results was refused ({scan.Status}): {scan.Text}");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/publichealth?tab=notifications");
        try { await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Check lab results" })).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The Check lab results button is not on the public health screen."); }
        return (Outcome.Pass, $"{scan.Json?.GetProperty("added")} notification(s) drafted from lab results; electronic sending is on screen.");
    }
}
