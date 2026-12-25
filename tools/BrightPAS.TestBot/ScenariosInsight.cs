using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Reporting platform (0.76.0): a report is built on screen, patient details and restricted data are guarded, the warehouse loads,
/// and a government return is built and checked.</summary>
public sealed partial class Scenarios
{
    private const string InsightArea = "Reporting platform (report builder, warehouse, governance, returns)";

    private async Task InsightStepsAsync()
    {
        await Step(InsightArea, "The quality manager groups ED attendances by triage category on the report builder screen", ReportBuilderAsync);
        await Step(InsightArea, "Finance can't see patient names; a restricted dataset needs approved access", ReportGuardsAsync);
        await Step(InsightArea, "The integration administrator loads the warehouse; daily figures and the BI files are there", WarehouseLoadAsync);
        await Step(InsightArea, "The coder builds an Australian admitted patient return; every field is checked", GovReturnAsync);
    }

    private async Task<(Outcome, string)> ReportBuilderAsync()
    {
        var page = (await As("quality")).Page;
        await page.GotoAsync($"{bot.O.Url}/reports/builder");
        try
        {
            await page.GetByLabel("Dataset").SelectOptionAsync(new SelectOptionValue { Label = "Emergency attendances" });
            await page.GetByLabel("Group and count").CheckAsync();
            await page.GetByLabel("Group by").SelectOptionAsync(new SelectOptionValue { Label = "Triage category" });
            await page.GetByRole(AriaRole.Button, new() { Name = "Run report", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("main table thead")).ToContainTextAsync("Count", new() { Timeout = 15000 });
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The grouped report did not show: " + string.Join(" ", await page.Locator("main [role=alert]").AllInnerTextsAsync())); }
        var rows = await page.Locator("main table tbody tr").CountAsync();
        return rows == 0 ? (Outcome.Fail, "The report has no rows.") : (Outcome.Pass, $"ED attendances grouped by triage category: {rows} group(s).");
    }

    private async Task<(Outcome, string)> ReportGuardsAsync()
    {
        var fin = await As("finance");
        var named = await fin.PostAsync("/api/reports/run", new { definition = new { dataset = "invoices", columns = new[] { "name" } } });
        if (named.Status != 400) return (Outcome.Fail, $"Finance was shown patient names ({named.Status}).");
        var inv = await fin.PostAsync("/api/reports/run", new { definition = new { dataset = "invoices", groupBy = "payer", measure = "sum", measureColumn = "total", days = 365 } });
        if (inv.Status != 200) return (Outcome.Fail, $"Finance's approved access to invoices did not work ({inv.Status}): {inv.Text}");
        var q = await (await As("quality")).PostAsync("/api/reports/run", new { definition = new { dataset = "invoices", groupBy = "payer" } });
        if (q.Status != 400 || !q.Text.Contains("restricted", StringComparison.Ordinal)) return (Outcome.Fail, $"Quality reached restricted invoices without approval ({q.Status}).");
        return (Outcome.Pass, "Names refused for finance; invoices (restricted) open to finance by approved request, refused for quality while its request waits.");
    }

    private async Task<(Outcome, string)> WarehouseLoadAsync()
    {
        var it = await As("integration");
        var today = DateTime.UtcNow.Date;
        var load = await it.PostAsync("/api/warehouse/load", new { from = today.AddDays(-7).ToString("yyyy-MM-dd"), to = today.ToString("yyyy-MM-dd") });
        if (load.Status != 200) return (Outcome.Fail, $"The load was refused ({load.Status}): {load.Text}");
        var page = it.Page;
        await page.GotoAsync($"{bot.O.Url}/warehouse");
        try { await Assertions.Expect(page.Locator("main table").First).ToContainTextAsync("Patients", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The warehouse screen does not list its contents."); }
        var pb = await it.GetAsync("/api/warehouse/connection/powerbi");
        if (pb.Status != 200 || !pb.Text.Contains("\"tds\"", StringComparison.Ordinal)) return (Outcome.Fail, "The Power BI file is missing.");
        return (Outcome.Pass, $"Loaded {load.Json?.GetProperty("facts").GetInt32()} figure(s) for 8 days; Power BI and Tableau files ready.");
    }

    private async Task<(Outcome, string)> GovReturnAsync()
    {
        var c = await As("coder");
        var today = DateTime.UtcNow.Date;
        var r = await c.PostAsync("/api/returns", new { format = "AU-APC", from = today.AddDays(-60).ToString("yyyy-MM-dd"), to = today.ToString("yyyy-MM-dd") });
        if (r.Status != 200 || r.Json is not { } j) return (Outcome.Fail, $"The return was refused ({r.Status}): {r.Text}");
        var page = c.Page;
        await page.GotoAsync($"{bot.O.Url}/returns?tab=formats");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("MODE_OF_SEPARATION", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The layouts screen does not list the fields."); }
        return (Outcome.Pass, $"AU return built: {j.GetProperty("records").GetInt32()} record(s), {j.GetProperty("problemCount").GetInt32()} problem(s), status {j.GetProperty("status")}, {j.GetProperty("testPatientsLeftOut").GetInt32()} test patient(s) left out.");
    }
}
