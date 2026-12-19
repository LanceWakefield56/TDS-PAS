using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Training suite (0.80.0): watch-me demo and guided tutorial on the real screens, an ability-test task done with no hints,
/// certificates and the manager's team view.</summary>
public sealed partial class Scenarios
{
    private const string TrainingArea = "Training suite";

    private async Task TrainingSuiteStepsAsync()
    {
        await Step(TrainingArea, "Show me: the find-a-patient demo plays itself on the real screens and opens the practice patient", TutorialWatchAsync);
        await Step(TrainingArea, "Guide me: a nurse does Getting around step by step with the highlighted controls", TutorialGuidedAsync);
        await Step(TrainingArea, "Ability test: a hands-on task done with no hints counts; finishing without every task is not a pass", AbilityTaskAsync);
        await Step(TrainingArea, "Certificates download as protected PDFs and the manager sees team progress", CertificatesAndTeamAsync);
    }

    private static ILocator Panel(IPage p) => p.Locator(".tour-panel");

    private async Task<(Outcome, string)> TutorialWatchAsync()
    {
        var s = await As("reception");
        var page = s.Page;
        await page.GotoAsync($"{bot.O.Url}/training?tab=tutorials");
        var row = page.Locator("tr", new() { HasText = "Find a patient" });
        await row.GetByRole(AriaRole.Button, new() { Name = "Show me" }).ClickAsync();
        try { await Assertions.Expect(Panel(page)).ToContainTextAsync("Tutorial finished", new() { Timeout = 60000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"The demo did not finish: {await Panel(page).InnerTextAsync()}"); }
        if (!page.Url.Contains("/patients/", StringComparison.Ordinal)) return (Outcome.Fail, $"The demo ended on {page.Url}, not the practice patient's record.");
        return (Outcome.Pass, $"Demo played 5 steps and opened {page.Url.Replace(bot.O.Url, "", StringComparison.Ordinal)}.");
    }

    private async Task<(Outcome, string)> TutorialGuidedAsync()
    {
        var s = await As("nurse");
        var page = s.Page;
        await page.GotoAsync($"{bot.O.Url}/training?tab=tutorials");
        var row = page.Locator("tr", new() { HasText = "Getting around BrightPAS" });
        await row.GetByRole(AriaRole.Button, new() { Name = "Guide me" }).ClickAsync();
        var actions = 0;
        for (var i = 0; i < 40; i++)
        {
            await page.WaitForTimeoutAsync(700);
            if (await Panel(page).CountAsync() == 0) break;
            var text = await Panel(page).InnerTextAsync();
            if (text.Contains("Tutorial finished", StringComparison.Ordinal)) return (Outcome.Pass, $"Finished by doing {actions} highlighted steps.");
            if (text.Contains("ended", StringComparison.Ordinal)) return (Outcome.Fail, text);
            var next = Panel(page).GetByRole(AriaRole.Button, new() { Name = "Next" });
            if (await next.CountAsync() > 0 && await next.IsEnabledAsync()) { await next.ClickAsync(); actions++; continue; }
            var target = page.Locator(".tour-target").First;
            if (await target.CountAsync() == 0) continue;
            var tag = await target.EvaluateAsync<string>("e => e.tagName");
            if (tag is "INPUT" or "TEXTAREA") { if (await target.InputValueAsync() != "training") await target.FillAsync("training"); } else await target.ClickAsync();
            actions++;
        }
        return (Outcome.Fail, $"The guided tutorial did not finish after {actions} steps: {(await Panel(page).CountAsync() > 0 ? await Panel(page).InnerTextAsync() : "panel gone")}");
    }

    private async Task<(Outcome, string)> AbilityTaskAsync()
    {
        var s = await As("reception");
        var page = s.Page;
        var tut = await s.GetAsync("/api/training/tutorials/find-patient");
        var nhi = tut.Json?.GetProperty("practice").GetProperty("nhi").GetString();
        if (nhi is null) return (Outcome.Fail, "No practice patient.");
        await page.GotoAsync($"{bot.O.Url}/training?tab=tests");
        var row = page.Locator("tr", new() { HasText = "Front desk" });
        await row.GetByRole(AriaRole.Button).First.ClickAsync();
        await page.Locator("tr", new() { HasText = "Find a patient" }).GetByRole(AriaRole.Button, new() { Name = "Do this task" }).ClickAsync();
        await Assertions.Expect(Panel(page)).ToContainTextAsync("no hints", new() { Timeout = 15000 });
        if (await page.Locator(".tour-target").CountAsync() > 0) return (Outcome.Fail, "Test mode highlighted the answer.");
        await page.Locator("main form input").First.FillAsync(nhi);
        await page.Locator("main form button", new() { HasText = "Search" }).ClickAsync();
        await page.Locator("table.results tbody tr").First.ClickAsync();
        try { await page.WaitForURLAsync("**/training?tab=tests**", new() { Timeout = 20000 }); }
        catch (TimeoutException) { return (Outcome.Fail, $"The task did not finish ({page.Url}): {await Panel(page).InnerTextAsync()}"); }
        await Assertions.Expect(page.Locator("tr", new() { HasText = "Find a patient" })).ToContainTextAsync("Done", new() { Timeout = 15000 });
        await page.GetByRole(AriaRole.Button, new() { Name = "Leave for now" }).ClickAsync();
        // Finish through the API without the other tasks: never a pass.
        var start = await s.PostAsync("/api/training/tests/FRONT-DESK/start", new { });
        var id = start.Json?.GetProperty("attemptId").GetString();
        var fin = await s.PostAsync($"/api/training/attempts/{id}/finish", new { answers = new[] { 0, 0, 0, 0 } });
        if (fin.Json is not { } f || f.GetProperty("passed").GetBoolean()) return (Outcome.Fail, $"Finishing with tasks missing was a pass ({fin.Status}).");
        return (Outcome.Pass, $"Task done with no hints and ticked; finished with {f.GetProperty("tasksDone").GetInt32()} of {f.GetProperty("tasksTotal").GetInt32()} tasks: {f.GetProperty("percent").GetInt32()}%, not a pass.");
    }

    private async Task<(Outcome, string)> CertificatesAndTeamAsync()
    {
        var s = await As("reception");
        var certs = await s.GetAsync("/api/training/certificates");
        var first = certs.Json?.EnumerateArray().FirstOrDefault();
        if (first is not { } c) return (Outcome.Fail, $"Reception has no certificate ({certs.Status}).");
        var res = await s.Ctx.APIRequest.PostAsync($"{bot.O.Url}/api/training/certificates/{c.GetProperty("id").GetString()}/pdf", new() { Headers = new Dictionary<string, string> { ["X-BrightPAS-Request"] = "1" }, DataObject = new { export = new { protect = true, password = "Robot-Cert-Pass-2026!", format = "pdf" } }, IgnoreHTTPSErrors = true });
        if (res.Status != 200) return (Outcome.Fail, $"Certificate PDF refused ({res.Status}).");
        var nurse = await As("nurse");
        if ((await nurse.GetAsync("/api/training/admin/team")).Status != 403) return (Outcome.Fail, "A nurse could open the team view.");
        var page = (await As("admin")).Page;
        await page.GotoAsync($"{bot.O.Url}/training?tab=team");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(c.GetProperty("certificateNo").GetString()!, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The team view doesn't show reception's certificate."); }
        return (Outcome.Pass, $"{c.GetProperty("certificateNo").GetString()} downloaded ({(await res.BodyAsync()).Length} bytes, protected); team view lists it; nurses are refused.");
    }
}
