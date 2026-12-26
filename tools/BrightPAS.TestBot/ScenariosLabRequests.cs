using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Blood tests and booking (0.80.0): LIS ranges/panels, lab requests (form, tube labels, sending), results back with copies and release
/// to the portal, standing orders, the short-notice list, rooms booking and patient self-booking.</summary>
public sealed partial class Scenarios
{
    private const string LabReqArea = "Blood tests and booking";

    private async Task LabRequestStepsAsync()
    {
        await Step(LabReqArea, "The laboratory has panels, a range by sex and a delta check", LisRangesAsync);
        await Step(LabReqArea, "A nurse makes a blood test request: form with barcode, tube labels, sent to the lab", LabRequestAsync);
        await Step(LabReqArea, "Results that came back for a request: a GP copy to print, released to the patient", LabResultsBackAsync);
        await Step(LabReqArea, "Standing INR order is on the recall list", StandingOrdersAsync);
        await Step(LabReqArea, "A cancelled clinic time tomorrow is matched to the short-notice list and offered", ShortNoticeAsync);
        await Step(LabReqArea, "A specialist's rooms book a free clinic time by NHI, date of birth and family name", RoomsBookingAsync);
        await Step(LabReqArea, "The patient sees released results and books a follow-up in the portal", PortalResultsAndBookingAsync);
    }

    private async Task<(Outcome, string)> LisRangesAsync()
    {
        var s = await As("scientist");
        var panels = await s.GetAsync("/api/lis/panels");
        if (panels.Status != 200 || !panels.Text.Contains("\"UE\"", StringComparison.Ordinal)) return (Outcome.Fail, $"No UE panel ({panels.Status}).");
        var tests = await (await As("admin")).GetAsync("/api/lis/meta");
        var hb = (await s.GetAsync("/api/lis/meta")).Json?.GetProperty("tests").EnumerateArray().FirstOrDefault(t => t.GetProperty("code").GetString() == "HB");
        if (hb is not { } h) return (Outcome.Fail, "No haemoglobin test.");
        var ranges = await s.GetAsync($"/api/lis/tests/{h.GetProperty("id").GetString()}/ranges");
        if (ranges.Json is not { } r || r.GetArrayLength() < 2) return (Outcome.Fail, $"Haemoglobin has no ranges by sex ({ranges.Status}).");
        var page = (await As("admin")).Page;
        await page.GotoAsync($"{bot.O.Url}/lis?tab=setup");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Electrolytes and renal", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The panels are not on the laboratory set-up screen."); }
        return (Outcome.Pass, $"{panels.Json?.GetArrayLength()} panels; haemoglobin has {r.GetArrayLength()} ranges (admin meta {tests.Status}).");
    }

    private string? _lrPatient;

    private async Task<(Outcome, string)> LabRequestAsync()
    {
        var n = await As("nurse");
        var meta = await n.GetAsync("/api/labrequests/meta");
        if (meta.Status != 200 || meta.Json is not { } m) return (Outcome.Fail, $"Lab requests refused ({meta.Status}).");
        var lab = m.GetProperty("destinations").EnumerateArray().First(d => d.GetProperty("kind").GetString() == "Print").GetProperty("id").GetString();
        var found = await (await As("reception")).GetAsync("/api/patients?q=a");
        _lrPatient = found.Json?.EnumerateArray().Select(x => x.GetProperty("id").GetString()).FirstOrDefault();
        if (_lrPatient is null) return (Outcome.Fail, "No patient to test with.");
        var made = await n.PostAsync("/api/labrequests/requests", new
        {
            patientId = _lrPatient,
            destinationId = lab,
            codes = new[] { "CBC", "ELEC", "HBA1C" },
            priority = "Routine",
            fasting = false,
            funding = "Public",
            clinicalNotes = "Robot test request",
            requesterName = "Dr Robot",
            requesterHpi = "12ABC",
            copies = new[] { new { name = "Dr GP Robot", hpi = (string?)null, practice = (string?)null, edi = (string?)null } }
        });
        if (made.Status != 200 || made.Json is not { } mj) return (Outcome.Fail, $"Request refused ({made.Status}): {made.Text}");
        var id = mj.GetProperty("id").GetString();
        var number = mj.GetProperty("number").GetString();
        var labels = await n.PostAsync($"/api/labrequests/requests/{id}/labels", new { printerId = (string?)null });
        var tubes = labels.Json?.GetProperty("tubes").GetArrayLength() ?? 0;
        if (tubes != 2) return (Outcome.Fail, $"Expected 2 tube labels (purple + gold), got {tubes}: {labels.Text}");
        var pdf = await n.PostAsync($"/api/labrequests/requests/{id}/form", new { export = new { protect = true, password = "Robot-Passphrase-2026", format = "pdf" } });
        if (pdf.Status != 200) return (Outcome.Fail, $"Request form PDF refused ({pdf.Status}): {pdf.Text}");
        var send = await n.PostAsync($"/api/labrequests/requests/{id}/send", new { });
        if (send.Status != 200) return (Outcome.Fail, $"Send refused ({send.Status}): {send.Text}");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/labrequests");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync(number!, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"{number} is not in the lab requests list."); }
        var fin = await (await As("finance")).PostAsync("/api/labrequests/requests", new { patientId = _lrPatient, codes = new[] { "CBC" }, priority = "Routine", funding = "Public", requesterName = "x" });
        if (fin.Status != 403) return (Outcome.Fail, $"Finance could make a lab request ({fin.Status}).");
        return (Outcome.Pass, $"{number}: 2 tube labels, protected PDF form, marked printed; finance refused.");
    }

    private async Task<(Outcome, string)> LabResultsBackAsync()
    {
        var dr = await As("hreid");
        var copies = await dr.GetAsync("/api/labrequests/copies?status=Print");
        if (copies.Status != 200 || !copies.Text.Contains("Dr Mere Tipene", StringComparison.Ordinal)) return (Outcome.Fail, $"No GP copy to print ({copies.Status}): {copies.Text}");
        var resulted = await dr.GetAsync("/api/labrequests/requests?status=Resulted&days=30");
        var row = resulted.Json?.EnumerateArray().FirstOrDefault();
        if (row is not { } r) return (Outcome.Fail, "No request with results back.");
        var results = await dr.GetAsync($"/api/labrequests/patients/{r.GetProperty("patientId").GetString()}/results");
        if (results.Json?.EnumerateArray().Any(x => x.GetProperty("released").GetBoolean()) != true) return (Outcome.Fail, "The result is not released to the patient.");
        var nurse = await (await As("nurse")).GetAsync("/api/labrequests/copies");
        if (nurse.Status != 403) return (Outcome.Fail, $"A nurse could see result copies ({nurse.Status}).");
        var page = dr.Page;
        await page.GotoAsync($"{bot.O.Url}/labrequests?tab=copies");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync("Dr Mere Tipene", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The copies screen does not list the GP copy."); }
        return (Outcome.Pass, $"{r.GetProperty("number").GetString()} resulted; GP copy waiting to print; released to the patient.");
    }

    private async Task<(Outcome, string)> StandingOrdersAsync()
    {
        var n = await As("nurse");
        var list = await n.GetAsync("/api/labrequests/standing");
        var inr = list.Json?.EnumerateArray().FirstOrDefault(x => x.GetProperty("title").GetString()!.Contains("INR", StringComparison.Ordinal));
        if (inr is not { } i) return (Outcome.Fail, $"No INR standing order ({list.Status}).");
        // Once the background job has run, the request is already made and the order has moved on to its next date: that is right too.
        var made = i.TryGetProperty("lastMade", out var last) && last.ValueKind == System.Text.Json.JsonValueKind.String;
        if (!i.GetProperty("due").GetBoolean() && made) return (Outcome.Pass, $"The INR request was made automatically; next due {i.GetProperty("nextDue").GetString()}.");
        if (!i.GetProperty("due").GetBoolean()) return (Outcome.Fail, "The INR standing order is due in 2 days but not on the recall list.");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/labrequests?tab=standing");
        try { await Assertions.Expect(page.Locator("main table tbody")).ToContainTextAsync("Due soon", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The standing orders screen shows nothing due soon."); }
        return (Outcome.Pass, $"{list.Json?.GetArrayLength()} standing orders; INR due {i.GetProperty("nextDue").GetString()}.");
    }

    private async Task<(Outcome, string)> ShortNoticeAsync()
    {
        var rec = await As("reception");
        var freed = await rec.GetAsync("/api/selfbook/freed?days=7");
        var slot = freed.Json?.EnumerateArray().FirstOrDefault(x => x.GetProperty("candidates").GetInt32() > 0);
        if (slot is not { } s) return (Outcome.Fail, $"No cancelled time with someone who could come ({freed.Status}): {freed.Text}");
        var who = await rec.GetAsync($"/api/selfbook/candidates?sessionId={s.GetProperty("sessionId").GetString()}&time={s.GetProperty("time").GetString()}&minutes={s.GetProperty("minutes").GetInt32()}");
        var entry = who.Json?.EnumerateArray().FirstOrDefault();
        if (entry is not { } e) return (Outcome.Fail, "Nobody matched the cancelled time.");
        var offer = await rec.PostAsync($"/api/selfbook/shortnotice/{e.GetProperty("id").GetString()}/offer", new { slot = "Robot offer", sessionId = s.GetProperty("sessionId").GetString(), time = s.GetProperty("time").GetString() });
        if (offer.Status != 200 || offer.Json is not { } o) return (Outcome.Fail, $"Offer refused ({offer.Status}): {offer.Text}");
        var answer = await rec.PostAsync($"/api/selfbook/offers/{o.GetProperty("id").GetString()}/answer", new { outcome = "Accepted" });
        if (answer.Status != 200) return (Outcome.Fail, $"Booking the accepted offer failed ({answer.Status}): {answer.Text}");
        var page = rec.Page;
        await page.GotoAsync($"{bot.O.Url}/booking");
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Patients who can come at short notice", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The short-notice screen did not open."); }
        return (Outcome.Pass, $"{s.GetProperty("clinic").GetString()} {s.GetProperty("time").GetString()} offered to {e.GetProperty("patient").GetString()} and booked.");
    }

    private async Task<(Outcome, string)> RoomsBookingAsync()
    {
        var rooms = await As("loconnor");
        var slots = await rooms.GetAsync("/api/selfbook/rooms/slots?kind=FollowUp");
        var slot = slots.Json?.EnumerateArray().FirstOrDefault();
        if (slot is not { } s) return (Outcome.Fail, $"No free times for rooms ({slots.Status}): {slots.Text}");
        var found = await (await As("reception")).GetAsync("/api/patients?q=e");
        var p = found.Json?.EnumerateArray().FirstOrDefault(x => x.TryGetProperty("nhi", out var n) && n.ValueKind == JsonValueKind.String);
        if (p is not { } pt) return (Outcome.Skip, "No demo patient with an NHI.");
        var body = new { nhi = pt.GetProperty("nhi").GetString(), dateOfBirth = pt.GetProperty("dateOfBirth").GetString()![..10], familyName = "Wrong-name", sessionId = s.GetProperty("sessionId").GetString(), time = s.GetProperty("time").GetString(), kind = "FollowUp" };
        var wrong = await rooms.PostAsync("/api/selfbook/rooms/book", body);
        if (wrong.Status != 400) return (Outcome.Fail, $"Rooms booked with the wrong family name ({wrong.Status}).");
        var ok = await rooms.PostAsync("/api/selfbook/rooms/book", body with { familyName = pt.GetProperty("familyName").GetString() ?? "" });
        if (ok.Status != 200) return (Outcome.Fail, $"Rooms booking refused ({ok.Status}): {ok.Text}");
        var search = await rooms.GetAsync("/api/patients?q=a");
        if (search.Status != 403) return (Outcome.Fail, $"The rooms account could search patients ({search.Status}).");
        return (Outcome.Pass, $"Booked {ok.Json?.GetProperty("number").GetString()}; wrong family name refused; no patient search for rooms.");
    }

    private async Task<(Outcome, string)> PortalResultsAndBookingAsync()
    {
        var dr = await As("hreid");
        var resulted = (await dr.GetAsync("/api/labrequests/requests?status=Resulted&days=30")).Json?.EnumerateArray().FirstOrDefault();
        if (resulted is not { } r) return (Outcome.Fail, "No request with results back.");
        var pid = r.GetProperty("patientId").GetString();
        var dob = r.GetProperty("dateOfBirth").GetString()!;
        var staff = await WhoCanAsync($"/api/portal/patients/{pid}/link");
        if (staff is null) return (Outcome.Skip, "No demo account manages portal links.");
        var link = await staff.PostAsync($"/api/portal/patients/{pid}/link", new { sendSms = false, sendEmail = false });
        if (link.Status != 200 || link.Json is not { } l) return (Outcome.Fail, $"Could not make a portal link ({link.Status}): {link.Text}");
        await using var phone = await bot.NewContextAsync("patient", new ViewportSize { Width = 390, Height = 844 }, mobile: true);
        var p = phone.Page;
        await p.GotoAsync(bot.O.Url + l.GetProperty("path").GetString());
        await p.Locator("input[type=date]").FillAsync(dob[..10]);
        await p.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();
        try { await Assertions.Expect(p.Locator("main, body").First).ToContainTextAsync("Your test results", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The released result is not in the patient's portal."); }
        await p.GetByRole(AriaRole.Button, new() { Name = "Show free times" }).ClickAsync();
        var book = p.GetByRole(AriaRole.Button, new() { Name = "Book this time" }).First;
        try { await book.WaitForAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "No free times shown in the portal."); }
        await book.ClickAsync();
        try { await Assertions.Expect(p.Locator("body")).ToContainTextAsync("Booked – OP", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The patient could not book a free time."); }
        R.Gallery("/my/:token — results and booking", await phone.ShotAsync("portal-results", fullPage: true));
        return (Outcome.Pass, "Released result shown in the portal; the patient booked a follow-up online.");
    }
}
