using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Flow, community and care (0.74.0): the duty manager sets the escalation level on screen, a home reading warns,
/// a porter updates the mortuary register but can't see care plans, and a compliment is recorded.</summary>
public sealed partial class Scenarios
{
    private const string CareArea = "Flow, community and care (command centre, home care, end of life, chaplaincy)";

    private async Task CareStepsAsync()
    {
        await Step(CareArea, "The duty nurse manager sets the hospital escalation level on the command centre screen", FlowLevelAsync);
        await Step(CareArea, "A virtual ward patient's low oxygen reading shows as a warning", HomeReadingAsync);
        await Step(CareArea, "A porter books a death into the mortuary but can't open the patient's end-of-life record", MortuaryAsync);
        await Step(CareArea, "Reception records a compliment and asks for a chaplain", PastoralAsync);
    }

    private async Task<(Outcome, string)> FlowLevelAsync()
    {
        var page = (await As("nurse")).Page;
        await page.GotoAsync($"{bot.O.Url}/flow");
        var reason = $"Robot check {Guid.NewGuid().ToString("N")[..6]}";
        try
        {
            await Assertions.Expect(page.GetByText("Suggested from today’s figures:")).ToBeVisibleAsync(new() { Timeout = 15000 });
            await page.GetByRole(AriaRole.Button, new() { Name = "Set the escalation level" }).ClickAsync();
            var dlg = page.GetByRole(AriaRole.Dialog);
            await dlg.GetByLabel("Level").SelectOptionAsync("Pressure");
            await dlg.GetByLabel("Reason").FillAsync(reason);
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Set level" }).ClickAsync();
            await Assertions.Expect(dlg).ToBeHiddenAsync(new() { Timeout = 15000 });
            await Assertions.Expect(page.Locator("main section").First).ToContainTextAsync(reason, new() { Timeout = 15000 });
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The level could not be set on screen: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        var desk = await As("reception");
        var cc = await desk.GetAsync("/api/flow/centre");
        string? level = null;
        for (var i = 0; i < 10; i++)
        {
            cc = await desk.GetAsync("/api/flow/centre");
            var cur = cc.Json?.GetProperty("current");
            level = cur?.ValueKind == System.Text.Json.JsonValueKind.Object ? cur.Value.GetProperty("level").GetString() : null;
            if (level == "Pressure") break;
            await Task.Delay(1000);
        }
        return level == "Pressure" ? (Outcome.Pass, $"Level set to Pressure on screen; suggested {cc.Json?.GetProperty("suggested").GetString()}.") : (Outcome.Fail, $"The command centre shows {level}.");
    }

    private async Task<(Outcome, string)> HomeReadingAsync()
    {
        var n = await As("nurse");
        var act = await n.GetAsync("/api/community/active");
        if (act.Json is not { } a || a.GetArrayLength() == 0) return (Outcome.Fail, "No demo patients at home.");
        var en = a.EnumerateArray().First(x => x.GetProperty("enrolment").GetProperty("kind").GetString() == "VirtualWard").GetProperty("enrolment").GetProperty("id").GetGuid();
        var r = await n.PostAsync($"/api/community/enrolments/{en}/readings", new { kind = "SpO2", value = 88 });
        if (r.Status != 200 || r.Json?.GetProperty("warnings").GetString() is not { } w) return (Outcome.Fail, $"The reading was not saved with a warning ({r.Status}): {r.Text}");
        var bad = await n.PostAsync($"/api/community/enrolments/{en}/readings", new { kind = "SpO2", value = 140 });
        if (bad.Status != 400) return (Outcome.Fail, "An impossible oxygen reading was accepted.");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/community?tab=warnings");
        try { await Assertions.Expect(page.Locator("tbody")).ToContainTextAsync("under 92%", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The warning readings list does not show the low oxygen reading."); }
        return (Outcome.Pass, $"Warning: {w}; impossible value refused; shown on the warnings list.");
    }

    private async Task<(Outcome, string)> MortuaryAsync()
    {
        var porter = await As("support");
        var reg = await porter.GetAsync("/api/endoflife/mortuary");
        if (reg.Status != 200 || reg.Json is not { } r || r.GetArrayLength() == 0) return (Outcome.Fail, $"The mortuary register did not load for the porter ({reg.Status}).");
        var d = r[0].GetProperty("death");
        var id = d.GetProperty("id").GetGuid();
        var upd = await porter.PostAsync($"/api/endoflife/mortuary/{id}", new { place = "Bay 3" });
        if (upd.Status != 200) return (Outcome.Fail, $"The porter could not update the register ({upd.Status}): {upd.Text}");
        var rec = await porter.GetAsync($"/api/endoflife/patients/{d.GetProperty("patientId").GetGuid()}");
        if (rec.Status != 403) return (Outcome.Fail, $"The porter could open the end-of-life record ({rec.Status}).");
        var page = porter.Page;
        await page.GotoAsync($"{bot.O.Url}/endoflife");
        try { await Assertions.Expect(page.Locator("tbody")).ToContainTextAsync("Bay 3", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The mortuary register screen did not show the update."); }
        return (Outcome.Pass, "Porter updated the mortuary place on the register; the clinical record stayed closed to them.");
    }

    private async Task<(Outcome, string)> PastoralAsync()
    {
        var rec = await As("reception");
        var f = await rec.PostAsync("/api/pastoral/responses", new { kind = "Compliment", area = "Day surgery", comment = "Robot says thank you", rating = 5 });
        if (f.Status != 200) return (Outcome.Fail, $"The compliment was refused ({f.Status}): {f.Text}");
        var empty = await rec.PostAsync("/api/pastoral/responses", new { kind = "Compliment", area = "Day surgery" });
        if (empty.Status != 400) return (Outcome.Fail, "An empty compliment was accepted.");
        var reqs = await rec.GetAsync("/api/pastoral/requests");
        if (reqs.Json is not { } q || q.GetArrayLength() == 0) return (Outcome.Fail, "No demo chaplaincy requests.");
        var visit = await rec.PostAsync($"/api/pastoral/requests/{q[0].GetProperty("request").GetProperty("id").GetGuid()}/visited", new { close = true });
        if (visit.Status != 403) return (Outcome.Fail, $"Reception could record a chaplain's visit ({visit.Status}).");
        var stats = await rec.GetAsync("/api/pastoral/responses?days=90");
        return (Outcome.Pass, $"Compliment saved ({stats.Json?.GetProperty("stats").GetProperty("compliments").GetInt32()} in 90 days); empty one refused; reception can't record visits.");
    }
}
