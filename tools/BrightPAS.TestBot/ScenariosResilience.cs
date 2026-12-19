using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Resilience (0.85.0): the recovery order on screen, a recovery rehearsal in recovery mode (areas say "coming back soon" until
/// restored, in order), a drill, and the monitoring numbers read with a token.</summary>
public sealed partial class Scenarios
{
    private const string ResilienceArea = "Resilience";

    private async Task ResilienceStepsAsync()
    {
        await Step(ResilienceArea, "The recovery order shows the demo list; quality can look; a nurse is kept out", ResilienceScreensAsync);
        await Step(ResilienceArea, "A rehearsal holds BrightPAS areas back until each is marked restored, then is measured against the targets", RecoveryRehearsalAsync);
        await Step(ResilienceArea, "A drill is recorded on screen; monitoring tools read /metrics only with the token", DrillAndMetricsAsync);
    }

    private async Task<(Outcome, string)> ResilienceScreensAsync()
    {
        foreach (var (who, tab, text) in new[] { ("admin", "Recovery order", "Patients (search, details, alerts)"), ("quality", "Recovery order", "Theatre and procedure lists"), ("admin", "Drills", "Backup restore"), ("admin", "Monitoring", "brightpas_backup_age_hours"), ("admin", "Recovery", "RC000001") })
        {
            var page = (await As(who)).Page;
            await page.GotoAsync(bot.O.Url + "/admin/resilience");
            await page.GetByRole(AriaRole.Tab, new() { Name = tab, Exact = true }).ClickAsync();
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"Resilience › {tab} as {who}: \"{text}\" not shown."); }
        }
        R.Gallery("/admin/resilience — recovery order", await (await As("admin")).ShotAsync("resilience-order", fullPage: true));
        var q = (await As("quality")).Page;
        await q.GotoAsync(bot.O.Url + "/admin/resilience");
        if (await q.GetByRole(AriaRole.Button, new() { Name = "Load the suggested list" }).CountAsync() > 0) return (Outcome.Fail, "Quality can change the recovery order.");
        if ((await (await As("nurse")).GetAsync("/api/resilience/systems")).Status != 403) return (Outcome.Fail, "A nurse could see the recovery order.");
        return (Outcome.Pass, "Recovery order, drills, monitoring and the demo rehearsal RC000001 show; quality reads only; the nurse is kept out.");
    }

    private async Task<(Outcome, string)> RecoveryRehearsalAsync()
    {
        var admin = await As("admin");
        var nurse = await As("nurse");
        try
        {
            var page = admin.Page;
            await page.GotoAsync(bot.O.Url + "/admin/resilience");
            await page.GetByRole(AriaRole.Tab, new() { Name = "Recovery", Exact = true }).ClickAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Start recovery" }).ClickAsync();
            var dlg = page.Locator("dialog, .modal").Last;
            await dlg.Locator("label:has-text('What happened') input").FillAsync("Robot rehearsal: ransomware on the file server");
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Start recovery" }).ClickAsync();
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Recovery mode is on", new() { Timeout = 15000 }); }
            catch (PlaywrightException) { var body = await page.Locator("main").InnerTextAsync(); return (Outcome.Fail, "The recovery did not start on screen: " + body[..Math.Min(600, body.Length)].ReplaceLineEndings(" | ")); }
            await Task.Delay(11000); // every web server reads the recovery state at most every 10 seconds
            var held = await nurse.GetAsync("/api/patients/?q=Smith");
            if (held.Status != 503 || !held.Text.Contains("coming back soon", StringComparison.Ordinal)) return (Outcome.Fail, $"Patients were not held back during recovery ({held.Status}).");
            await nurse.Page.GotoAsync(bot.O.Url + "/");
            try { await Assertions.Expect(nurse.Page.Locator("body")).ToContainTextAsync("Recovery in progress", new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "Staff do not see the recovery banner."); }
            R.Gallery("/admin/resilience — recovery in progress", await admin.ShotAsync("resilience-recovery", fullPage: true));
            var row = page.Locator("main tr", new() { HasText = "Patients (search, details, alerts)" });
            await row.GetByRole(AriaRole.Button, new() { Name = "Restored" }).ClickAsync();
            try { await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Restored" })).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "Marking Patients restored did not show."); }
            var back = await nurse.GetAsync("/api/patients/?q=Smith");
            if (back.Status != 200) return (Outcome.Fail, $"Patients still held after being marked restored ({back.Status}).");
            var still = await nurse.GetAsync("/api/theatre/sessions");
            if (still.Status != 503) return (Outcome.Fail, $"Theatre lists were not held while still down ({still.Status}).");
            await page.GetByRole(AriaRole.Button, new() { Name = "End recovery" }).ClickAsync();
            var end = page.Locator("dialog, .modal").Last;
            await end.Locator("textarea").FillAsync("Robot rehearsal finished.");
            await end.GetByRole(AriaRole.Button, new() { Name = "End recovery" }).ClickAsync();
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("No recovery running", new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "The recovery did not end on screen."); }
            var list = (await admin.GetAsync("/api/resilience/recoveries")).Json;
            if (list is not { ValueKind: JsonValueKind.Array } a || a.GetArrayLength() < 2) return (Outcome.Fail, "The rehearsal is not in the list of recoveries.");
            var id = a[0].GetProperty("id").GetString();
            var report = (await admin.GetAsync($"/api/resilience/recoveries/{id}")).Json;
            var patients = report?.GetProperty("report").EnumerateArray().FirstOrDefault(r => Str(r, "name")?.StartsWith("Patients", StringComparison.Ordinal) == true);
            if (patients is not { ValueKind: JsonValueKind.Object } p || p.GetProperty("metRto").ValueKind != JsonValueKind.True) return (Outcome.Fail, "The report does not show Patients back within its target.");
            return (Outcome.Pass, "Recovery started on screen; patients said \"coming back soon\" with the banner shown; after \"Restored\" patients worked while theatre was still held; ended and measured against the target.");
        }
        finally
        {
            await admin.PostAsync("/api/resilience/recoveries/end", new { text = "Robot clean-up" });
        }
    }

    private async Task<(Outcome, string)> DrillAndMetricsAsync()
    {
        var admin = await As("admin");
        var page = admin.Page;
        await page.GotoAsync(bot.O.Url + "/admin/resilience");
        await page.GetByRole(AriaRole.Tab, new() { Name = "Drills" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Record a drill" }).ClickAsync();
        var dlg = page.Locator("dialog, .modal").Last;
        await dlg.Locator("label:has-text('Minutes until it was working again') input").FillAsync("37");
        await dlg.Locator("label:has-text('Notes') textarea").FillAsync("Robot drill: restored last night's backup");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main table").First).ToContainTextAsync("Robot drill", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { var body = await page.Locator("main").InnerTextAsync(); return (Outcome.Fail, "The drill did not show after saving: " + body[..Math.Min(600, body.Length)].ReplaceLineEndings(" | ")); }

        var token = (await admin.PostAsync("/api/resilience/monitoring/token", new { })).Json is { ValueKind: JsonValueKind.Object } t ? Str(t, "token") : null;
        if (token is null) return (Outcome.Fail, "No monitoring token was made.");
        using var h = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true });
        var none = await h.GetAsync(bot.O.Url + "/metrics");
        if ((int)none.StatusCode != 401) return (Outcome.Fail, $"/metrics without a token answered {(int)none.StatusCode}.");
        using var req = new HttpRequestMessage(HttpMethod.Get, bot.O.Url + "/metrics");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ok = await h.SendAsync(req);
        var text = await ok.Content.ReadAsStringAsync();
        if (!ok.IsSuccessStatusCode || !text.Contains("brightpas_up 1", StringComparison.Ordinal)) return (Outcome.Fail, $"/metrics with the token answered {(int)ok.StatusCode}.");
        var ready = await h.GetAsync(bot.O.Url + "/health/ready");
        if (!ready.IsSuccessStatusCode) return (Outcome.Fail, $"/health/ready answered {(int)ready.StatusCode}.");
        return (Outcome.Pass, $"Drill recorded on screen; /metrics refused without the token and gave {text.Split('\n').Count(l => l.StartsWith("brightpas_", StringComparison.Ordinal))} numbers with it; /health/ready is ready.");
    }
}
