using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Apps and devices (0.73.0): a page acknowledged on screen, a patient checking in on the kiosk screen, and nurse call through the API.</summary>
public sealed partial class Scenarios
{
    private const string AppsArea = "Apps and devices (staff app, kiosk, nurse call)";

    private async Task AppsStepsAsync()
    {
        await Step(AppsArea, "A nurse pages the on-call surgical registrar, who acknowledges it in the staff app", PageAckAsync);
        await Step(AppsArea, "A booked outpatient checks in on the kiosk screen and is told where to go", KioskCheckInAsync);
        await Step(AppsArea, "Nurse call: calls waiting, the bladder scanner's location, a wearable warning and a nurse refused the import", NurseCallApiAsync);
    }

    private async Task<(Outcome, string)> PageAckAsync()
    {
        var text = $"Robot page {Guid.NewGuid().ToString("N")[..6]}";
        var sent = await (await As("nurse")).PostAsync("/api/staffapp/pages", new { team = "General surgery registrar", priority = "Urgent", message = text, callBack = "ext 4400" });
        if (sent.Status != 200 || sent.Json is not { } s) return (Outcome.Fail, $"The page was refused ({sent.Status}): {sent.Text}");
        var who = s.GetProperty("to").GetString();
        if (who != "hreid") return (Outcome.Fail, $"The page went to {who}, not the on-call registrar.");
        var page = (await As("hreid")).Page;
        await page.GotoAsync($"{bot.O.Url}/staffapp?tab=pages");
        var row = page.Locator("tbody tr", new() { HasText = text }).First;
        try
        {
            await row.GetByRole(AriaRole.Button, new() { Name = "Acknowledge" }).ClickAsync(new() { Timeout = 15000 });
            await Assertions.Expect(page.Locator("tbody tr", new() { HasText = text }).First).ToContainTextAsync("Acknowledged", new() { Timeout = 15000 });
        }
        catch (PlaywrightException) { return (Outcome.Fail, "The page could not be acknowledged on screen: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, "Page reached the on-call registrar and was acknowledged on screen.");
    }

    private async Task<(Outcome, string)> KioskCheckInAsync()
    {
        var rec = await As("reception");
        var day = await rec.GetAsync("/api/outpatients/day");
        if (day.Status != 200 || day.Json is not { } d) return (Outcome.Fail, $"Today's clinics did not load ({day.Status}).");
        var booked = d.EnumerateArray().SelectMany(s => s.GetProperty("appointments").EnumerateArray()).FirstOrDefault(a => a.GetProperty("status").GetString() == "Booked");
        if (booked.ValueKind == System.Text.Json.JsonValueKind.Undefined) return (Outcome.Skip, "No booked outpatient left today to check in.");
        var pat = await rec.GetAsync($"/api/patients/{booked.GetProperty("patientId").GetGuid()}");
        if (pat.Json is not { } p) return (Outcome.Fail, "The patient did not load.");
        var page = (await As("kiosk")).Page;
        await page.GotoAsync($"{bot.O.Url}/kiosk/screen");
        await page.GetByLabel("Family name (surname)").FillAsync(p.GetProperty("familyName").GetString()!.ToLowerInvariant());
        await page.GetByLabel("Date of birth").FillAsync(p.GetProperty("dateOfBirth").GetString()!);
        await page.GetByRole(AriaRole.Button, new() { Name = "Check in", Exact = true }).ClickAsync();
        try { await Assertions.Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Please go to:", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The kiosk did not check the patient in: " + await page.Locator("main").InnerTextAsync()); }
        var shown = await page.GetByRole(AriaRole.Status).InnerTextAsync();
        if (!shown.Contains("checked in", StringComparison.Ordinal)) return (Outcome.Fail, "The kiosk found the patient but did not check the appointment in: " + shown);
        var after = await rec.GetAsync("/api/outpatients/day");
        var arrived = after.Json is { } a && a.EnumerateArray().SelectMany(s => s.GetProperty("appointments").EnumerateArray()).Any(x => x.GetProperty("id").GetGuid() == booked.GetProperty("id").GetGuid() && x.GetProperty("status").GetString() == "Arrived");
        if (shown.Contains(p.GetProperty("familyName").GetString()!, StringComparison.OrdinalIgnoreCase)) return (Outcome.Fail, "The kiosk screen showed the patient's family name.");
        return arrived ? (Outcome.Pass, "Checked in on the kiosk; the clinic list shows the patient as arrived; only the first name was shown.") : (Outcome.Fail, "The clinic list does not show the patient as arrived.");
    }

    private async Task<(Outcome, string)> NurseCallApiAsync()
    {
        var n = await As("nurse");
        var open = await n.GetAsync("/api/nursecall/open");
        if (open.Status != 200 || open.Json is not { } o || o.GetArrayLength() == 0) return (Outcome.Fail, "No demo nurse call is waiting.");
        var tags = await n.GetAsync("/api/nursecall/tags?find=scanner");
        if (tags.Json is not { } t || t.GetArrayLength() == 0 || t[0].GetProperty("tag").GetProperty("zone").GetString() is not { } zone) return (Outcome.Fail, "The bladder scanner has no location.");
        var alerts = await n.GetAsync("/api/nursecall/alerts?hours=72");
        if (alerts.Json is not { } al || al.GetArrayLength() == 0) return (Outcome.Fail, "No wearable warning in the demo data.");
        var imp = await n.PostAsync("/api/nursecall/import", new { text = "call,Room 1,Call" });
        if (imp.Status != 403) return (Outcome.Fail, $"A nurse could import nurse call events ({imp.Status}).");
        return (Outcome.Pass, $"{o.GetArrayLength()} call(s) waiting; bladder scanner last seen in {zone}; {al.GetArrayLength()} wearable warning(s); nurses can't import.");
    }
}
