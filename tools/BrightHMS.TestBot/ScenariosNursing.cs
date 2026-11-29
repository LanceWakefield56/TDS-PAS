using System.Globalization;
using Microsoft.Playwright;

namespace BrightHMS.TestBot;

/// <summary>
/// Ward and nursing (0.39.0): the staffing screen shows the day's half hours against the roster; a shift note on the handover sheet is
/// acknowledged by a second nurse (not the writer); pathways and the variance report show; an item is lent to a patient and taken back;
/// reception cannot see the ward screens and a nurse cannot read confidential staff health.
/// </summary>
public sealed partial class Scenarios
{
    private const string NursingArea = "Ward & nursing";

    private async Task NursingStepsAsync()
    {
        await Step(NursingArea, "Staffing screen shows nurses needed against the roster", NursingStaffingAsync);
        await Step(NursingArea, "A handover note is acknowledged by a second nurse, not the writer", NursingHandoverAsync);
        await Step(NursingArea, "Pathways and the variance report show; kitchen sheet opens", NursingPathwaysAsync);
        await Step(NursingArea, "An item is lent to a patient and taken back", NursingLoanAsync);
        await Step(NursingArea, "Physiotherapist records a contact on a referral; workload report counts it", NursingCareTeamAsync);
        await Step(NursingArea, "Reception cannot see ward screens; a nurse cannot read staff health", NursingGuardAsync);
    }

    private async Task<(Outcome, string)> NursingStaffingAsync()
    {
        var nurse = await As("nurse");
        var day = await nurse.GetAsync("/api/nursing/day");
        if (day.Status != 200) return (Outcome.Skip, $"Ward and nursing is not available (HTTP {day.Status}).");
        await nurse.Page.GotoAsync($"{bot.O.Url}/nursing?tab=today");
        await nurse.Page.GetByRole(AriaRole.Heading, new() { Name = "Staffing for" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/nursing — staffing for the day", await nurse.ShotAsync("nursing-staffing", true));
        var slots = day.Json is { } j && j.TryGetProperty("slots", out var s) ? s.GetArrayLength() : 0;
        return (Outcome.Pass, $"Staffing screen shown; {slots} half hours worked out for today.");
    }

    private async Task<(Outcome, string)> NursingHandoverAsync()
    {
        var nurse = await As("nurse");
        if ((await nurse.GetAsync("/api/nursing/meta")).Status != 200) return (Outcome.Skip, "Ward and nursing is not available.");
        var today = NzNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var added = await nurse.PostAsync("/api/nursing/handover", new
        {
            patientId = (string?)null,
            bookingId = (string?)null,
            date = today,
            area = "Shift",
            priority = "Urgent",
            situation = "Robot: oxygen cylinder in bay 3 is low",
            background = (string?)null,
            assessment = (string?)null,
            recommendation = "Swap before the afternoon list",
            ongoing = false,
        });
        if (added.Status != 200) return (Outcome.Fail, $"Adding a handover note gave HTTP {added.Status}.");
        var id = Str(added.Json!.Value, "id");
        var own = await nurse.PostAsync($"/api/nursing/handover/{id}/acknowledge", new { });
        if (own.Status != 400) return (Outcome.Fail, $"The writer could acknowledge their own note (HTTP {own.Status}).");
        var other = await As("roster");
        var ack = await other.PostAsync($"/api/nursing/handover/{id}/acknowledge", new { });
        if (ack.Status != 200) return (Outcome.Fail, $"A second nurse acknowledging gave HTTP {ack.Status}.");
        await nurse.Page.GotoAsync($"{bot.O.Url}/nursing?tab=handover");
        await nurse.Page.GetByText("Robot: oxygen cylinder").First.WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/nursing?tab=handover — handover sheet", await nurse.ShotAsync("nursing-handover", true));
        return (Outcome.Pass, "Urgent shift note shown on the sheet; the writer could not acknowledge it, a second nurse did.");
    }

    private async Task<(Outcome, string)> NursingPathwaysAsync()
    {
        var nurse = await As("nurse");
        var list = await nurse.GetAsync("/api/nursing/pathway-templates");
        if (list.Status != 200) return (Outcome.Skip, $"Ward and nursing is not available (HTTP {list.Status}).");
        var approved = Find(list.Json, x => Str(x, "status") == "Approved");
        await nurse.Page.GotoAsync($"{bot.O.Url}/nursing?tab=pathways");
        await nurse.Page.GetByRole(AriaRole.Region, new() { Name = "Pathways" }).WaitForAsync(new() { Timeout = 15000 });
        await nurse.Page.GetByRole(AriaRole.Heading, new() { Name = "Pathway variances" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/nursing?tab=pathways — pathways and variances", await nurse.ShotAsync("nursing-pathways", true));
        await nurse.Page.GotoAsync($"{bot.O.Url}/nursing?tab=kitchen");
        await nurse.Page.GetByRole(AriaRole.Heading, new() { Name = "Kitchen sheet" }).WaitForAsync(new() { Timeout = 15000 });
        return approved is null ? (Outcome.Fail, "No approved pathway in the demo data.") : (Outcome.Pass, $"Pathways shown (e.g. {Str(approved.Value, "name")}); variance report and kitchen sheet open.");
    }

    private async Task<(Outcome, string)> NursingLoanAsync()
    {
        var nurse = await As("nurse");
        if ((await nurse.GetAsync("/api/nursing/meta")).Status != 200) return (Outcome.Skip, "Ward and nursing is not available.");
        if (_patient is null) return (Outcome.Skip, "No robot patient to lend to.");
        var tag = "ROBOT-" + DateTime.UtcNow.ToString("HHmmss", CultureInfo.InvariantCulture);
        var item = await nurse.PostAsync("/api/nursing/loan-items", new { id = (string?)null, name = "Robot crutches", category = "Mobility", assetTag = tag, notes = (string?)null });
        if (item.Status != 200) return (Outcome.Fail, $"Adding a loan item gave HTTP {item.Status}.");
        var itemId = Str(item.Json!.Value, "id");
        var due = NzNow.AddDays(30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var lent = await nurse.PostAsync("/api/nursing/loans", new { itemId, patientId = _patient.Id, bookingId = (string?)null, dueBack = due, notes = (string?)null });
        if (lent.Status != 200) return (Outcome.Fail, $"Lending gave HTTP {lent.Status}.");
        var again = await nurse.PostAsync("/api/nursing/loans", new { itemId, patientId = _patient.Id, bookingId = (string?)null, dueBack = due, notes = (string?)null });
        if (again.Status != 400) return (Outcome.Fail, $"The same item could be lent twice (HTTP {again.Status}).");
        var row = Find((await nurse.GetAsync("/api/nursing/loan-items?view=onloan")).Json, x => Str(x, "assetTag") == tag);
        if (row is null) return (Outcome.Fail, "The lent item is not in the on-loan list.");
        await nurse.Page.GotoAsync($"{bot.O.Url}/nursing?tab=loans");
        await nurse.Page.GetByText(tag).First.WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/nursing?tab=loans — equipment lent to patients", await nurse.ShotAsync("nursing-loans", true));
        var back = await nurse.PostAsync($"/api/nursing/loans/{Str(row.Value, "loanId")}/return", new { condition = "Good", withdraw = false, withdrawReason = (string?)null });
        return back.Status == 200 ? (Outcome.Pass, $"{tag} lent to the robot patient, could not be lent twice, then taken back.") : (Outcome.Fail, $"Taking it back gave HTTP {back.Status}.");
    }

    private async Task<(Outcome, string)> NursingGuardAsync()
    {
        var nurse = await As("nurse");
        if ((await nurse.GetAsync("/api/nursing/meta")).Status != 200) return (Outcome.Skip, "Ward and nursing is not available.");
        var health = await nurse.GetAsync("/api/nursing/staff-health");
        var reception = await As("reception");
        var day = await reception.GetAsync("/api/nursing/handover");
        return health.Status == 403 && day.Status == 403 ? (Outcome.Pass, "Staff health refused to the nurse and the handover sheet refused to reception (403).")
            : (Outcome.Fail, $"Expected 403s: nurse staff health {health.Status}, reception handover {day.Status}.");
    }

    private async Task<(Outcome, string)> NursingCareTeamAsync()
    {
        var physio = await As("physio");
        var list = await physio.GetAsync("/api/nursing/care/worklist?discipline=AlliedHealth");
        if (list.Status != 200) return (Outcome.Skip, $"Allied health register is not available (HTTP {list.Status}).");
        var referral = Find(list.Json, x => Str(x, "service") == "Physiotherapy");
        if (referral is null) return (Outcome.Fail, "No open physiotherapy referral in the demo data.");
        var before = await physio.GetAsync("/api/nursing/care/workload?discipline=AlliedHealth");
        var minutesBefore = Minutes(before.Json);
        var r = await physio.PostAsync("/api/nursing/care/contacts", new
        {
            serviceId = Str(referral.Value, "serviceId"),
            referralId = Str(referral.Value, "id"),
            patientId = (string?)null,
            bookingId = (string?)null,
            siteId = (string?)null,
            date = NzNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            activity = "Treatment",
            minutes = 25,
            groupSize = 1,
            completed = true,
            notDoneReason = (string?)null,
            consumables = (string?)null,
            consumablesCost = (decimal?)null,
            notes = "Robot contact",
        });
        if (r.Status != 200) return (Outcome.Fail, $"Recording the contact gave HTTP {r.Status}: {Report.Trim(r.Text, 200)}");
        var after = Minutes((await physio.GetAsync("/api/nursing/care/workload?discipline=AlliedHealth")).Json);
        await physio.Page.GotoAsync($"{bot.O.Url}/nursing?tab=care");
        await physio.Page.GetByRole(AriaRole.Region, new() { Name = "Open referrals" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/nursing?tab=care — allied health and specialist nurse referrals", await physio.ShotAsync("nursing-careteam", true));
        return after - minutesBefore == 25 ? (Outcome.Pass, "25-minute physiotherapy contact recorded on the demo referral and counted in the workload report.")
            : (Outcome.Fail, $"Workload minutes went from {minutesBefore} to {after}, expected +25.");
    }

    private static int Minutes(System.Text.Json.JsonElement? report) =>
        report is { } j && j.TryGetProperty("byService", out var rows) ? rows.EnumerateArray().Sum(x => x.GetProperty("minutes").GetInt32()) : 0;
}
