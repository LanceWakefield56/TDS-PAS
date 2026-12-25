using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Research 2 (0.89.0): trial adverse events, trial medicines, biobank, research finance, research data and the outside monitor.</summary>
public sealed partial class Scenarios
{
    private const string Research2Area = "Research 2";

    private async Task Research2StepsAsync()
    {
        await Step(Research2Area, "Trial adverse events show the demo SUSAR with its regulator clock; reception is kept out", TrialSafetyPageAsync);
        await Step(Research2Area, "Trial medicines show blinded kits and accountability; a nurse can't see kits; a pharmacist unblinds with a reason and it is logged", TrialMedsPageAsync);
        await Step(Research2Area, "The biobank lists stored samples by freezer position and storing a sample in a taken position is refused", BiobankPageAsync);
        await Step(Research2Area, "Research finance shows the budget, the grant line and the demo sponsor invoice; a nurse is kept out", ResearchFinancePageAsync);
        await Step(Research2Area, "The outside monitor sees only the granted study by initials and year of birth, and nothing else", MonitorPageAsync);
        await Step(Research2Area, "A research project counts by age band with small groups hidden; the privacy officer sees the monitor grant", ResearchDataPageAsync);
    }

    private async Task<(Outcome, string)> ShowsAsync(Session s, string path, string what, params string[] texts)
    {
        await s.Page.GotoAsync(bot.O.Url + path);
        foreach (var text in texts)
        {
            try { await Assertions.Expect(s.Page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"{what}: \"{text}\" not shown."); }
        }
        return (Outcome.Pass, "");
    }

    private async Task<(Outcome, string)> TrialSafetyPageAsync()
    {
        var s = await As("research");
        var (o, m) = await ShowsAsync(s, "/trialsafety", "Trial adverse events", "Low blood pressure needing overnight stay (DEMO)", "SUSAR", "Medsafe", "Nausea after bowel preparation (DEMO)");
        if (o != Outcome.Pass) return (o, m);
        R.Gallery("/trialsafety — trial adverse events", await s.ShotAsync("trialsafety", fullPage: true));
        if ((await (await As("reception")).GetAsync("/api/trialsafety")).Status != 403) return (Outcome.Fail, "Reception could read adverse events.");
        return (Outcome.Pass, "The demo SUSAR (sponsor report sent, Medsafe clock running) and the mild expected event show; reception gets 403.");
    }

    private async Task<(Outcome, string)> TrialMedsPageAsync()
    {
        var s = await As("pharmacist");
        var (o, m) = await ShowsAsync(s, "/trialmeds", "Trial medicines", "BP-1001", "BP-1006", "Dispensed");
        if (o != Outcome.Pass) return (o, m);
        if (await s.Page.Locator("main").GetByText("Low-volume preparation (DEMO)").CountAsync() > 0) return (Outcome.Fail, "The real treatment shows on the kit list (should be blinded).");
        R.Gallery("/trialmeds — trial medicines", await s.ShotAsync("trialmeds", fullPage: true));
        var studies = (await s.GetAsync("/api/trialmeds/studies")).Json!.Value;
        var sid = studies.EnumerateArray().First(x => x.GetProperty("number").GetString()!.Length > 0 && x.GetProperty("title").GetString()!.Contains("BOWEL", StringComparison.Ordinal)).GetProperty("id").GetString();
        if ((await (await As("nurse")).GetAsync($"/api/trialmeds/kits?studyId={sid}")).Status != 403) return (Outcome.Fail, "A nurse could see trial kits.");
        var kits = (await s.GetAsync($"/api/trialmeds/kits?studyId={sid}")).Json!.Value;
        var kit = kits.EnumerateArray().First(k => k.GetProperty("kitNumber").GetString() == "BP-1006").GetProperty("id").GetString();
        var before = (await s.GetAsync($"/api/trialmeds/unblindings?studyId={sid}")).Json!.Value.GetArrayLength();
        var r = await s.PostAsync($"/api/trialmeds/kits/{kit}/unblind", new { reason = "Robot check: severe reaction, need to know the treatment" });
        if (r.Status != 200 || r.Json?.GetProperty("treatment").GetString() != "Standard preparation (DEMO)") return (Outcome.Fail, $"Unblinding did not give the treatment ({r.Status}).");
        var after = (await s.GetAsync($"/api/trialmeds/unblindings?studyId={sid}")).Json!.Value.GetArrayLength();
        if (after != before + 1) return (Outcome.Fail, "The unblinding was not logged.");
        return (Outcome.Pass, "Six kits with blinded labels, two dispensed; a nurse gets 403; the pharmacist's unblinding showed the treatment and was logged.");
    }

    private async Task<(Outcome, string)> BiobankPageAsync()
    {
        var s = await As("research");
        var (o, m) = await ShowsAsync(s, "/biobank", "Biobank", "Freezer A (-80) R1/B1/A1", "Freezer A (-80) R1/B1/A2");
        if (o != Outcome.Pass) return (o, m);
        R.Gallery("/biobank — samples and biobank", await s.ShotAsync("biobank", fullPage: true));
        var samples = (await s.GetAsync("/api/biobank")).Json!.Value;
        var any = samples.EnumerateArray().First();
        var parts = (await s.GetAsync($"/api/biobank/participants?studyId={any.GetProperty("studyId").GetString()}")).Json!.Value;
        var enrolled = parts.EnumerateArray().First(p => p.GetProperty("status").GetString() == "Enrolled").GetProperty("id").GetString();
        var r = await s.PostAsync("/api/biobank", new { participantId = enrolled, kind = "Serum", futureUse = false, freezer = "Freezer A (-80)", rack = "R1", box = "B1", position = "A1" });
        if (r.Status != 400 || !r.Text.Contains("already holds", StringComparison.Ordinal)) return (Outcome.Fail, $"A second sample in a taken position was not refused ({r.Status}).");
        return (Outcome.Pass, "Stored samples show by freezer/rack/box/position; a second sample in a taken position is refused.");
    }

    private async Task<(Outcome, string)> ResearchFinancePageAsync()
    {
        var s = await As("finance");
        var (o, m) = await ShowsAsync(s, "/researchfinance", "Research finance", "Research nurse time", "HRC project grant (DEMO)", "RI00001");
        if (o != Outcome.Pass) return (o, m);
        R.Gallery("/researchfinance — research finance", await s.ShotAsync("researchfinance", fullPage: true));
        if ((await (await As("nurse")).GetAsync("/api/researchfinance/invoices")).Status != 403) return (Outcome.Fail, "A nurse could read sponsor invoices.");
        return (Outcome.Pass, "Budget lines, the grant line and sponsor invoice RI00001 show for finance; a nurse gets 403.");
    }

    private async Task<(Outcome, string)> MonitorPageAsync()
    {
        var s = await As("monitor");
        var (o, m) = await ShowsAsync(s, "/monitor", "Study monitoring", "BOWEL-PREP (DEMO)", "Year of birth");
        if (o != Outcome.Pass) return (o, m);
        R.Gallery("/monitor — outside study monitor", await s.ShotAsync("monitor", fullPage: true));
        foreach (var path in new[] { "/api/studies", "/api/patients?q=a", "/api/trialsafety", "/api/biobank" })
        {
            var st = (await s.GetAsync(path)).Status;
            if (st != 403 && st != 404) return (Outcome.Fail, $"The monitor could open {path} ({st}).");
        }
        return (Outcome.Pass, "The monitor sees BOWEL-PREP participants by initials and year of birth, and gets 403 on studies, patients, adverse events and samples.");
    }

    private async Task<(Outcome, string)> ResearchDataPageAsync()
    {
        var s = await As("research");
        await s.Page.GotoAsync(bot.O.Url + "/researchdata");
        await s.Page.GetByRole(AriaRole.Tab, new() { Name = "Research projects" }).ClickAsync();
        var row = s.Page.Locator("tr", new() { HasText = "Colonoscopy numbers by age and region (DEMO)" });
        try { await Assertions.Expect(row).ToHaveCountAsync(1, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo research project is not listed."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Count" }).ClickAsync();
        var dlg = s.Page.Locator("dialog[open]").Last;
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Run count" }).ClickAsync();
        try { await Assertions.Expect(dlg).ToContainTextAsync("Groups hidden (under 5)", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The count did not run."); }
        R.Gallery("/researchdata — trusted research environment count", await s.ShotAsync("researchdata", fullPage: true));
        var p = await As("privacy");
        var (o, m) = await ShowsAsync(p, "/researchdata", "Research data", "Research projects");
        if (o != Outcome.Pass) return (o, m);
        var grants = (await p.GetAsync("/api/researchdata/monitors")).Json!.Value;
        if (!grants.EnumerateArray().Any(g => g.GetProperty("userName").GetString() == "monitor")) return (Outcome.Fail, "The demo monitor grant is missing.");
        if ((await s.GetAsync("/api/researchdata/monitors")).Status != 403) return (Outcome.Fail, "The research coordinator could manage monitor access.");
        return (Outcome.Pass, "The approved demo project counts by age band (small groups hidden); only the privacy officer manages monitor access.");
    }
}
