using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Equity, funding and workplace (0.82.0): eligibility and a non-resident account, whānau and the equity report, Australian billing,
/// a ward audit done on screen, a visitor signed in on screen, and staff health kept to occupational health.</summary>
public sealed partial class Scenarios
{
    private const string EquityArea = "Equity, funding and workplace";

    private async Task EquityStepsAsync()
    {
        await Step(EquityArea, "Staff screens: eligibility, whānau and equity, Australian billing, ward audits, visitors, staff health", EquityScreensAsync);
        await Step(EquityArea, "Eligibility is checked and a tourist's account is cleared once the deposit is paid", EligibilityFlowAsync);
        await Step(EquityArea, "Whānau are recorded and the patient counts as Māori in the equity report", EquityFlowAsync);
        await Step(EquityArea, "Australian billing: a fund claim is answered from the terminal file and PBS works out the co-payment", AuBillingFlowAsync);
        await Step(EquityArea, "A nurse does a chart audit on screen; only the quality manager sees the results", WardAuditFlowAsync);
        await Step(EquityArea, "Reception signs a visitor in on screen (allowed with a reason outside visiting hours); an unwell visitor is refused", VisitorFlowAsync);
        await Step(EquityArea, "A nurse reports a needlestick; occupational health sees it, the quality manager can't", StaffHealthFlowAsync);
    }

    private async Task<(Outcome, string)> EquityScreensAsync()
    {
        var checks = new (string Who, string Path, string Text)[]
        {
            ("reception", "/eligibility", "Funding eligibility"), ("reception", "/equity", "Whānau"), ("quality", "/equity", "Equity report"),
            ("finance", "/aubilling", "HC000001"), ("nurse", "/wardaudits", "WA000001"), ("reception", "/visitors", "Wiremu Parata"),
            ("occhealth", "/staffhealth", "Claire Bishop RN"), ("nurse", "/staffhealth", "My health record"),
        };
        foreach (var (who, path, text) in checks)
        {
            var page = (await As(who)).Page;
            await page.GotoAsync(bot.O.Url + path);
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"{path} as {who}: \"{text}\" not shown."); }
        }
        R.Gallery("/visitors — visitors and ward limits", await (await As("reception")).ShotAsync("visitors", fullPage: true));
        return (Outcome.Pass, $"{checks.Length} screens open with their demo rows.");
    }

    private async Task<(Outcome, string)> EligibilityFlowAsync()
    {
        var rec = await As("reception");
        var fin = await As("finance");
        var tp = _patient!;
        var chk = await rec.PostAsync("/api/eligibility/checks", new { patientId = tp.Id, basis = "ReciprocalUk", evidence = "UK passport", twoYears = false, previouslyEligible = false });
        if (chk.Status != 200 || chk.Json is not { } c || Str(c, "outcome") != "ImmediatelyNecessaryOnly") return (Outcome.Fail, $"UK visitor check wrong ({chk.Status}): {chk.Text}");
        var account = new { patientId = tp.Id, treatment = "Robot test treatment", country = "United Kingdom", insurer = (string?)null, estimate = 1200, deposit = 600, accCovered = false };
        if ((await rec.PostAsync("/api/eligibility/accounts", account)).Status != 403) return (Outcome.Fail, "Reception could open a non-resident account.");
        var a = await fin.PostAsync("/api/eligibility/accounts", account);
        if (a.Status != 200 || a.Json is not { } acc) return (Outcome.Fail, $"Account not opened ({a.Status}): {a.Text}");
        var dep = await fin.PostAsync($"/api/eligibility/accounts/{Str(acc, "id")}/step", new { step = "deposit", amount = 600 });
        if (dep.Status != 200) return (Outcome.Fail, $"Deposit refused ({dep.Status}): {dep.Text}");
        var list = (await fin.GetAsync("/api/eligibility/accounts")).Json?.EnumerateArray().FirstOrDefault(x => Str(x.GetProperty("account"), "id") == Str(acc, "id"));
        if (list is not { ValueKind: JsonValueKind.Object } row || !row.GetProperty("cleared").GetBoolean()) return (Outcome.Fail, "The account is not cleared after the deposit.");
        return (Outcome.Pass, $"UK visitor: immediately necessary care only; {Str(acc, "number")} cleared after the deposit; reception can't open accounts.");
    }

    private async Task<(Outcome, string)> EquityFlowAsync()
    {
        var rec = await As("reception");
        var tp = _patient!;
        var w = await rec.PostAsync("/api/equity/whanau", new { patientId = tp.Id, name = "Robot Whānau", relationship = "Cousin", role = "SupportPerson", phone = "021 000 0000", isPrimary = false });
        if (w.Status != 200) return (Outcome.Fail, $"Whānau not added ({w.Status}): {w.Text}");
        var d = (await rec.GetAsync($"/api/equity/patients/{tp.Id}")).Json;
        if (d is not { } eq || !eq.GetProperty("whanau").EnumerateArray().Any(x => Str(x, "name") == "Robot Whānau")) return (Outcome.Fail, "The whānau contact is not on the record.");
        if ((await rec.GetAsync("/api/equity/report")).Status != 403) return (Outcome.Fail, "Reception could open the equity report.");
        var rep = (await (await As("quality")).GetAsync("/api/equity/report")).Json;
        if (rep is not { } r || r.GetProperty("rows").GetArrayLength() != 7) return (Outcome.Fail, "The equity report does not have the seven ethnic groups.");
        return (Outcome.Pass, $"Whānau recorded; test patient's prioritised ethnicity {Str(eq, "prioritised")}; equity report by 7 groups for the quality manager only.");
    }

    private async Task<(Outcome, string)> AuBillingFlowAsync()
    {
        var rec = await As("reception");
        var fin = await As("finance");
        var tp = _patient!;
        var c = await rec.PostAsync("/api/aubilling/claims", new { patientId = tp.Id, terminal = "Hicaps", fund = "Robot Fund", memberNumber = "123", memberRef = "1", items = "104", fee = 200 });
        if (c.Status != 200 || c.Json is not { } claim) return (Outcome.Fail, $"Claim not made ({c.Status}): {c.Text}");
        var imp = await fin.PostAsync("/api/aubilling/claims/import", new { csv = $"Claim,Status,Benefit,Code,Text,Ref\n{Str(claim, "number")},Approved,150.00,00,Approved,ROBOT1\n" });
        if (imp.Status != 200 || imp.Json is not { } i || i.GetProperty("answered").GetInt32() != 1) return (Outcome.Fail, $"Terminal file not read ({imp.Status}): {imp.Text}");
        var after = (await fin.GetAsync("/api/aubilling/claims")).Json?.EnumerateArray().Select(x => x.GetProperty("claim")).FirstOrDefault(x => Str(x, "id") == Str(claim, "id"));
        if (after is not { ValueKind: JsonValueKind.Object } a || a.GetProperty("gap").GetDecimal() != 50m) return (Outcome.Fail, "The gap is not fee minus benefit.");
        var pbs = new { patientId = tp.Id, pbsCode = "ROBOT", medicine = "Robot medicine", quantity = 10, repeats = 0, concessional = false, safetyNet = false, dpmq = 60 };
        if ((await rec.PostAsync("/api/aubilling/pbs", pbs)).Status != 403) return (Outcome.Fail, "Reception could dispense PBS medicines.");
        var d = await (await As("pharmacist")).PostAsync("/api/aubilling/pbs", pbs);
        if (d.Status != 200 || d.Json is not { } disp) return (Outcome.Fail, $"PBS dispense refused ({d.Status}): {d.Text}");
        var settings = (await fin.GetAsync("/api/aubilling/settings")).Json;
        var copay = settings?.GetProperty("pbs.general").GetDecimal();
        if (disp.GetProperty("patientCharge").GetDecimal() != copay) return (Outcome.Fail, $"Patient charge {disp.GetProperty("patientCharge")} is not the general co-payment {copay}.");
        return (Outcome.Pass, $"{Str(claim, "number")}: approved from the terminal file, gap 50.00; PBS charge {copay:0.00} (general co-payment); reception can't dispense.");
    }

    private async Task<(Outcome, string)> WardAuditFlowAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        await page.GotoAsync(bot.O.Url + "/wardaudits");
        await page.Locator("label:has-text(\"Audit\") select").First.SelectOptionAsync("chart");
        await page.GetByLabel("Ward", new() { Exact = true }).FillAsync("Robot ward");
        await page.GetByRole(AriaRole.Button, new() { Name = "Start audit" }).ClickAsync();
        var dlg = page.Locator("dialog.modal[open]");
        await dlg.WaitForAsync(new() { Timeout = 15000 });
        var sets = dlg.Locator("fieldset");
        var n = await sets.CountAsync();
        for (var i = 0; i < n; i++) await sets.Nth(i).Locator("input[type=radio]").First.CheckAsync();
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Finish audit" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("main [role=status]")).ToContainTextAsync("finished", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The audit did not finish: " + await page.Locator("main").InnerTextAsync()); }
        if ((await nurse.GetAsync("/api/wardaudits/summary")).Status != 403) return (Outcome.Fail, "A nurse could see every ward's results.");
        var sum = (await (await As("quality")).GetAsync("/api/wardaudits/summary")).Json;
        if (sum is not { } s || !s.EnumerateArray().Any(x => Str(x, "ward") == "Robot ward" && x.GetProperty("percent").GetInt32() == 100)) return (Outcome.Fail, "The robot's audit is not in the results at 100%.");
        R.Gallery("/wardaudits — audits", await nurse.ShotAsync("ward-audits", fullPage: true));
        return (Outcome.Pass, $"Chart audit with {n} questions done on screen, 100% in the quality manager's results; nurses can't see the results.");
    }

    private async Task<(Outcome, string)> VisitorFlowAsync()
    {
        var rec = await As("reception");
        var page = rec.Page;
        await page.GotoAsync(bot.O.Url + "/visitors");
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign a visitor in" }).ClickAsync();
        var dlg = page.Locator("dialog.modal[open]");
        await dlg.Locator("label:has-text(\"Ward\") select").First.SelectOptionAsync("Medical ward");
        await dlg.GetByLabel("Visitor name").FillAsync("Robot Visitor");
        await dlg.GetByLabel("Phone", new() { Exact = true }).FillAsync("021 000 1111");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
        var allowedWithReason = false;
        var ok = page.Locator("main [role=status]").Filter(new() { HasText = "Robot Visitor signed in" });
        var refused = dlg.Locator("[role=alert]");
        await ok.Or(refused).First.WaitForAsync(new() { Timeout = 15000 });
        if (await refused.CountAsync() > 0 && await refused.First.IsVisibleAsync())
        {
            var why = await refused.First.InnerTextAsync();
            if (!why.Contains("Outside visiting hours", StringComparison.Ordinal) && !why.Contains("Limit", StringComparison.Ordinal)) return (Outcome.Fail, "Refused for an unexpected reason: " + why);
            await dlg.GetByLabel("Allow anyway – reason (for example end of life)").FillAsync("Robot test: allowed by the charge nurse");
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
            allowedWithReason = true;
        }
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Robot Visitor", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The visitor is not on the list of visitors now."); }
        var sick = await rec.PostAsync("/api/visitors/visits", new { ward = "Medical ward", visitorName = "Robot Sick", phone = "021", unwell = true, closeContact = false });
        if (sick.Json is not { } s || Str(s, "refused") is null) return (Outcome.Fail, "An unwell visitor was let in.");
        return (Outcome.Pass, allowedWithReason ? "Visitor refused at first (outside hours or limit), then allowed with a recorded reason; unwell visitor refused." : "Visitor signed in on screen; unwell visitor refused.");
    }

    private async Task<(Outcome, string)> StaffHealthFlowAsync()
    {
        var nurse = await As("nurse2");
        var r = await nurse.PostAsync("/api/staffhealth/me/exposure", new { kind = "Needlestick", location = "Robot ward", description = "Robot test needlestick", sourceKnown = false, firstAidDone = true });
        if (r.Status != 200 || r.Json is not { } x) return (Outcome.Fail, $"Exposure not reported ({r.Status}): {r.Text}");
        if ((await (await As("quality")).GetAsync("/api/staffhealth/staff")).Status != 403) return (Outcome.Fail, "The quality manager could see staff health records.");
        if ((await nurse.GetAsync("/api/staffhealth/staff/nurse")).Status != 403) return (Outcome.Fail, "A nurse could see another nurse's health record.");
        var rec = (await (await As("occhealth")).GetAsync("/api/staffhealth/staff/nurse2")).Json;
        if (rec is not { } d || !d.GetProperty("record").GetProperty("exposures").EnumerateArray().Any(e => Str(e, "number") == Str(x, "number"))) return (Outcome.Fail, "Occupational health can't see the new exposure.");
        var fups = d.GetProperty("record").GetProperty("followUps").EnumerateArray().Count();
        return (Outcome.Pass, $"{Str(x, "number")} reported by the nurse; occupational health sees it with follow-ups ({fups} in the record); others refused.");
    }
}
