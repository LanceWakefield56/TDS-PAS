using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>AI and devices (0.83.0): an AI summary asked and accepted on screen, a pump order with limits sent to a pump and checked
/// against the pump's events, an alarm that escalates and is acknowledged on screen, and a cabinet refill on screen with an override reviewed.</summary>
public sealed partial class Scenarios
{
    private const string SmartArea = "AI and devices";

    private async Task SmartStepsAsync()
    {
        await Step(SmartArea, "Staff screens: AI assistant, smart pumps, alarms, dispensing cabinets", SmartScreensAsync);
        await Step(SmartArea, "An anaesthetist asks the AI assistant for a summary on screen, sees the sources and accepts the draft", AiAssistFlowAsync);
        await Step(SmartArea, "A pump order past the soft limit needs a second check; the pump's different rate raises an alarm for the nurse", PumpFlowAsync);
        await Step(SmartArea, "An unanswered alarm moves to the anaesthetist, who acknowledges it on screen", AlarmFlowAsync);
        await Step(SmartArea, "A nurse refills a cabinet pocket on screen; an override goes to pharmacy for review; controlled waste needs a witness", CabinetFlowAsync);
    }

    private async Task<(Outcome, string)> SmartScreensAsync()
    {
        var checks = new (string Who, string Path, string Text)[]
        {
            ("bkowalski", "/aiassist", "AI assistant"), ("admin", "/aiassist", "Usage"), ("nurse", "/pumps", "PO000001"), ("pharmacist", "/pumps", "Noradrenaline"),
            ("nurse", "/alarms", "My alarms"), ("admin", "/alarms", "Bed 6"), ("pharmacist", "/cabinets", "SURG-1"), ("nurse", "/cabinets", "PHARM-ROBOT"),
        };
        foreach (var (who, path, text) in checks)
        {
            var page = (await As(who)).Page;
            await page.GotoAsync(bot.O.Url + path);
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"{path} as {who}: \"{text}\" not shown."); }
        }
        R.Gallery("/pumps — infusions", await (await As("nurse")).ShotAsync("pumps", fullPage: true));
        return (Outcome.Pass, $"{checks.Length} screens open with their demo rows.");
    }

    private async Task<(Outcome, string)> AiAssistFlowAsync()
    {
        var doc = await As("bkowalski");
        var page = doc.Page;
        await page.GotoAsync(bot.O.Url + "/aiassist");
        await page.GetByPlaceholder("e.g. ZSC21TN or Smith, John").FillAsync(_patient!.Mrn);
        await page.GetByRole(AriaRole.Button, new() { Name = "Find" }).ClickAsync();
        await page.Locator(".picker-results button").First.ClickAsync();
        await page.Locator("label:has-text(\"What do you want?\") select").First.SelectOptionAsync("Summary");
        await page.GetByRole(AriaRole.Button, new() { Name = "Ask", Exact = true }).ClickAsync();
        var draft = page.Locator("section[aria-label='AI draft']");
        try { await Assertions.Expect(draft).ToContainTextAsync("AI draft – check before use", new() { Timeout = 20000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No AI draft shown: " + await page.Locator("main").InnerTextAsync()); }
        var number = (await draft.Locator("h2").InnerTextAsync()).Split(' ').FirstOrDefault(w => w.StartsWith("AI0", StringComparison.Ordinal));
        await draft.GetByRole(AriaRole.Button, new() { Name = "Accept draft" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main table").Last).ToContainTextAsync("Accepted", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The draft was not accepted."); }
        if ((await (await As("reception")).PostAsync("/api/aiassist/ask", new { patientId = _patient.Id, kind = "Summary" })).Status != 403) return (Outcome.Fail, "Reception could use the AI assistant.");
        var other = await (await As("nurse")).PostAsync("/api/aiassist/ask", new { patientId = _patient.Id, kind = "Question", question = "Any allergies?" });
        if (other.Status != 200 || other.Json is not { } q) return (Outcome.Fail, $"Nurse question failed ({other.Status}): {other.Text}");
        if ((await doc.PostAsync($"/api/aiassist/requests/{Str(q, "id")}/decide", new { accept = true })).Status != 400) return (Outcome.Fail, "Someone other than the asker could accept a draft.");
        R.Gallery("/aiassist — AI assistant", await doc.ShotAsync("ai-assistant", fullPage: true));
        return (Outcome.Pass, $"{number}: summary drafted (built-in engine), accepted on screen; reception can't ask; only the asker decides.");
    }

    private async Task<(Outcome, string)> PumpFlowAsync()
    {
        var anaes = await As("bkowalski");
        var nurse = await As("nurse");
        var pharm = await As("pharmacist");
        var lib = (await nurse.GetAsync("/api/pumps/library")).Json;
        var hep = lib?.EnumerateArray().FirstOrDefault(d => (Str(d, "drug") ?? "").StartsWith("Heparin", StringComparison.Ordinal));
        if (hep is not { ValueKind: JsonValueKind.Object } h) return (Outcome.Fail, "The demo heparin library entry is missing.");
        var tp = _patient!;
        // 2500 units/h is over the soft maximum (2000): refused without a reason and a second person.
        var over = new { patientId = tp.Id, drugId = Str(h, "id"), dose = 2200, volumeMl = 50, ward = "Surgical ward" };
        var r1 = await anaes.PostAsync("/api/pumps/orders", over);
        if (r1.Status != 400 || !r1.Text.Contains("soft limit", StringComparison.Ordinal)) return (Outcome.Fail, $"Past the soft limit was not stopped ({r1.Status}): {r1.Text}");
        if ((await anaes.PostAsync("/api/pumps/orders", new { patientId = tp.Id, drugId = Str(h, "id"), dose = 3000, volumeMl = 50, ward = "Surgical ward" })).Status != 400) return (Outcome.Fail, "Past the hard limit was allowed.");
        var r2 = await anaes.PostAsync("/api/pumps/orders", new { patientId = tp.Id, drugId = Str(h, "id"), dose = 1000, volumeMl = 50, ward = "Surgical ward" });
        if (r2.Status != 200 || r2.Json is not { } o) return (Outcome.Fail, $"Order not made ({r2.Status}): {r2.Text}");
        if (o.GetProperty("rateMlPerHour").GetDecimal() != 2m) return (Outcome.Fail, $"Rate should be 2 mL/h (1000 units/h at 500 units/mL), got {o.GetProperty("rateMlPerHour")}.");
        if ((await nurse.PostAsync("/api/pumps/orders", new { patientId = tp.Id, drugId = Str(h, "id"), dose = 1000, volumeMl = 50, ward = "Surgical ward" })).Status != 403) return (Outcome.Fail, "A nurse could order an infusion.");
        var send = await nurse.PostAsync($"/api/pumps/orders/{Str(o, "id")}/send", new { serial = "PUMP-003" });
        if (send.Status != 200 || send.Json is not { } s || !(Str(s, "message") ?? "").Contains("RGV^O15", StringComparison.Ordinal)) return (Outcome.Fail, $"Send failed ({send.Status}): {send.Text}");
        var at = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
        var ev = await pharm.PostAsync("/api/pumps/events/import", new { csv = $"PUMP-003,{at},start,20,0,Robot: typed 20 instead of 2" });
        if (ev.Status != 200 || ev.Json is not { } e || e.GetProperty("mismatches").GetInt32() != 1) return (Outcome.Fail, $"The rate difference was not flagged: {ev.Text}");
        var mine = (await nurse.GetAsync("/api/alarms/mine")).Json;
        var alarm = mine?.EnumerateArray().FirstOrDefault(a => (Str(a, "message") ?? "").Contains(Str(o, "number")!, StringComparison.Ordinal));
        if (alarm is not { ValueKind: JsonValueKind.Object } al) return (Outcome.Fail, "The rate difference did not reach the nurse's alarms.");
        if ((await nurse.PostAsync($"/api/alarms/{Str(al, "id")}/ack", new { })).Status != 200) return (Outcome.Fail, "The nurse could not acknowledge the pump alarm.");
        if ((await nurse.PostAsync($"/api/pumps/orders/{Str(o, "id")}/end", new { status = "Stopped" })).Status != 200) return (Outcome.Fail, "The infusion could not be stopped.");
        return (Outcome.Pass, $"{Str(o, "number")}: soft limit needs a reason and second check, hard limit refused; 2 mL/h sent to PUMP-003; pump ran 20 mL/h → {Str(al, "number")} to the nurse, acknowledged.");
    }

    private async Task<(Outcome, string)> AlarmFlowAsync()
    {
        var admin = await As("admin");
        var rule = await admin.PostAsync("/api/alarms/rules", new { name = "Robot ward monitors", source = "Monitor", ward = "Robot ward", priority = "High", first = "user:nurse3", second = "Anaesthetist", escalateAfterSeconds = 15, isActive = true });
        if (rule.Status != 200) return (Outcome.Fail, $"Rule not saved ({rule.Status}): {rule.Text}");
        var raised = await admin.PostAsync("/api/alarms/raise", new { source = "Monitor", type = "Heart rate high", ward = "Robot ward", bed = "Bed R1", device = "MON-R1", message = "HR 150" });
        if (raised.Status != 200 || raised.Json is not { } a || Str(a, "sentTo") != "user:nurse3") return (Outcome.Fail, $"Alarm not routed to nurse3 ({raised.Status}): {raised.Text}");
        await Task.Delay(TimeSpan.FromSeconds(17));
        await admin.PostAsync("/api/alarms/escalate", new { });
        var doc = await As("bkowalski");
        var page = doc.Page;
        await page.GotoAsync(bot.O.Url + "/alarms");
        var row = page.Locator("tr", new() { HasText = Str(a, "number")! });
        try { await row.WaitForAsync(new() { Timeout = 20000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"{Str(a, "number")} did not move to the anaesthetist."); }
        await row.GetByRole(AriaRole.Button, new() { Name = "Acknowledge" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("tr", new() { HasText = Str(a, "number")! })).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The alarm stayed in the anaesthetist's list after acknowledging."); }
        var board = (await admin.GetAsync("/api/alarms/board?ward=Robot%20ward&all=true")).Json;
        var done = board?.EnumerateArray().FirstOrDefault(x => Str(x, "number") == Str(a, "number"));
        if (done is not { ValueKind: JsonValueKind.Object } d || Str(d, "status") != "Acknowledged" || d.GetProperty("level").GetInt32() != 2) return (Outcome.Fail, "The board doesn't show the alarm acknowledged at level 2.");
        if ((await (await As("reception")).GetAsync("/api/alarms/board")).Status != 403) return (Outcome.Fail, "Reception could see the alarm board.");
        return (Outcome.Pass, $"{Str(a, "number")}: to nurse3, unanswered for 15 s, moved to the anaesthetist, acknowledged on screen.");
    }

    private async Task<(Outcome, string)> CabinetFlowAsync()
    {
        var nurse = await As("nurse");
        var pharm = await As("pharmacist");
        var cabs = (await nurse.GetAsync("/api/cabinets")).Json;
        var surg = cabs?.EnumerateArray().FirstOrDefault(c => Str(c, "name") == "SURG-1");
        if (surg is not { ValueKind: JsonValueKind.Object } sc) return (Outcome.Fail, "Demo cabinet SURG-1 missing.");
        var pockets = (await nurse.GetAsync($"/api/cabinets/{Str(sc, "id")}/pockets")).Json!.Value.EnumerateArray().ToList();
        var b2 = pockets.First(p => Str(p, "pocket") == "B2");
        var need = b2.GetProperty("par").GetInt32() - b2.GetProperty("stock").GetInt32();
        var page = nurse.Page;
        await page.GotoAsync(bot.O.Url + "/cabinets");
        await page.Locator("tr", new() { HasText = "SURG-1" }).GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync();
        var dlg = page.Locator("dialog.modal[open]");
        await dlg.Locator("tr", new() { HasText = "Ondansetron" }).GetByRole(AriaRole.Button, new() { Name = "Use pocket" }).ClickAsync();
        var form = dlg.Locator("[aria-label='Use pocket']");
        await form.Locator("label:has-text(\"Action\") select").First.SelectOptionAsync("Refill");
        if (need > 0) await form.GetByLabel("Quantity").FillAsync(need.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await form.GetByRole(AriaRole.Button, new() { Name = "Record", Exact = true }).ClickAsync();
        try { await Assertions.Expect(dlg.Locator("table").Last).ToContainTextAsync("Refill", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The refill did not show in the cabinet history."); }
        var refill = (await nurse.GetAsync($"/api/cabinets/refill?cabinetId={Str(sc, "id")}")).Json;
        if (need > 0 && refill?.EnumerateArray().Any(p => Str(p, "pocket") == "B2") == true) return (Outcome.Fail, "Ondansetron is still on the refill list.");

        var a1 = pockets.First(p => Str(p, "pocket") == "A1");
        var waste = await nurse.PostAsync("/api/cabinets/use", new { pocketId = Str(a1, "id"), action = "Waste", quantity = 1, patientId = _patient!.Id });
        if (waste.Status != 400 || !waste.Text.Contains("witness", StringComparison.Ordinal)) return (Outcome.Fail, $"Controlled waste without a witness was allowed ({waste.Status}).");
        var ov = await nurse.PostAsync("/api/cabinets/use", new { pocketId = Str(a1, "id"), action = "Remove", quantity = 1, patientId = _patient.Id, @override = true, overrideReason = "Robot override" });
        if (ov.Status != 200 || ov.Json is not { } o) return (Outcome.Fail, $"Override refused ({ov.Status}): {ov.Text}");
        if ((await nurse.GetAsync("/api/cabinets/exceptions")).Status != 403) return (Outcome.Fail, "A nurse could see pharmacy's review list.");
        var rv = await pharm.PostAsync($"/api/cabinets/transactions/{Str(o, "id")}/review", new { note = "Robot: order checked afterwards" });
        if (rv.Status != 200) return (Outcome.Fail, $"Pharmacy could not review the override ({rv.Status}): {rv.Text}");
        R.Gallery("/cabinets — cabinet", await nurse.ShotAsync("cabinets", fullPage: true));
        return (Outcome.Pass, $"Ondansetron refilled by {need} on screen; morphine waste needs a witness; an override was reviewed by pharmacy.");
    }
}
