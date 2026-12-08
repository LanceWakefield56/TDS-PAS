using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Radiology;

namespace BrightPAS.Modules.Tests;

/// <summary>0.58.0 Radiology (RIS): rooms and examinations, ordering, vetting, booking rules, pregnancy check, examination, report with a
/// critical result, addenda, reporting worklist and turnaround, figures, settings and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class RadiologyTests
{
    private static readonly DateOnly Today = new(2026, 11, 9);

    private static async Task<(RisRoom Xr, RisRoom Ct, RisExam Cxr, RisExam CtHead)> SetUpAsync(RadiologyService svc)
    {
        var (xr, e1) = await svc.SaveRoomAsync(new(null, "xr1", "X-ray 1", "dx", null, true), "admin");
        var (ct, e2) = await svc.SaveRoomAsync(new(null, "ct1", "CT", "CT", null, true), "admin");
        var (cxr, e3) = await svc.SaveExamAsync(new(null, "cxr", "Chest X-ray", "DX", "chest", 10, false, true), "admin");
        var (head, e4) = await svc.SaveExamAsync(new(null, "cthead", "CT head", "CT", "HEAD", 15, false, true), "admin");
        Assert.Empty(e1.Concat(e2).Concat(e3).Concat(e4));
        return (xr!, ct!, cxr!, head!);
    }

    [Fact]
    public async Task An_order_is_vetted_booked_imaged_and_reported_with_a_critical_result()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<RadiologyService>();
        var (xr, ct, cxr, head) = await SetUpAsync(svc);
        Assert.Equal(("XR1", "DX", "CHEST"), (xr.Code, xr.Modality, cxr.BodyPart));

        Assert.Contains("clinical question", (await svc.OrderAsync(new(p.Id, head.Id, Priority.Stat, OrderSource.Emergency, "?", null), "dr")).Errors.Single());
        var (o, e) = await svc.OrderAsync(new(p.Id, head.Id, Priority.Stat, OrderSource.Emergency, "Fall on warfarin – bleed?", "Dr Reid"), "dr");
        Assert.Empty(e);
        Assert.Equal("RA000001", o!.Number);
        Assert.Contains("already has this examination", (await svc.OrderAsync(new(p.Id, head.Id, Priority.Routine, OrderSource.Inpatient, "Again please", null), "dr")).Errors.Single());

        var at = new BookInput(ct.Id, Today, new(9, 30));
        Assert.Equal("A radiologist must vet this order first.", await svc.BookAsync(o.Id, at, "rad"));
        Assert.Contains("Say why", await svc.VetAsync(o.Id, false, null, "radiologist"));
        Assert.Null(await svc.VetAsync(o.Id, true, "Non-contrast", "radiologist"));
        Assert.Equal("X-ray 1 does DX; this examination needs CT.", await svc.BookAsync(o.Id, at with { RoomId = xr.Id }, "rad"));
        Assert.Equal("Choose a time from now on.", await svc.BookAsync(o.Id, at with { Time = new(8, 0) }, "rad"));
        Assert.Null(await svc.BookAsync(o.Id, at, "rad"));
        Assert.Equal(NzTime.FromLocal(Today, new TimeOnly(9, 30)), (await svc.GetAsync(o.Id))!.BookedFor);

        // A second CT order cannot overlap 09:30–09:45 in the same room.
        var (o2, _) = await svc.OrderAsync(new(p.Id, cxr.Id, Priority.Routine, OrderSource.Outpatient, "Pre-op chest", null), "dr");
        Assert.Null(await svc.VetAsync(o2!.Id, true, null, "radiologist"));
        Assert.Null(await svc.BookAsync(o2.Id, new(xr.Id, Today, new(9, 30)), "rad")); // different room – fine
        var (o3, _) = await svc.OrderAsync(new(await OtherAsync(h), head.Id, Priority.Routine, OrderSource.Outpatient, "Headache with red flags", null), "dr");
        Assert.Null(await svc.VetAsync(o3!.Id, true, null, "radiologist"));
        Assert.Equal("The room is already booked at that time.", await svc.BookAsync(o3.Id, new(ct.Id, Today, new(9, 40)), "rad"));
        Assert.Null(await svc.BookAsync(o3.Id, new(ct.Id, Today, new(9, 45)), "rad"));

        // Female aged 12–55 (test patient) needs the pregnancy check for CT.
        Assert.True((await svc.RowAsync(o.Id))!.NeedsPregnancyCheck);
        Assert.Null(await svc.ArriveAsync(o.Id, "rad"));
        Assert.Contains("pregnancy check", await svc.PerformAsync(o.Id, new(900, "mGy·cm", false, PregnancyCheck.NotNeeded, null), "rad"));
        Assert.Contains("dose unit", await svc.PerformAsync(o.Id, new(900, null, false, PregnancyCheck.NotPregnant, null), "rad"));
        Assert.Contains("Contrast is not usual", await svc.PerformAsync(o.Id, new(900, "mGy·cm", true, PregnancyCheck.NotPregnant, null), "rad"));
        h.Clock.Advance(TimeSpan.FromMinutes(40));
        Assert.Null(await svc.PerformAsync(o.Id, new(900, "mGy·cm", false, PregnancyCheck.NotPregnant, null), "rad"));

        // Reporting worklist: immediate (stat) target 1 hour.
        var due = (await svc.ListAsync("toreport")).Single();
        Assert.Equal((60, false), (due.ReportDueInMinutes, due.Overdue));
        h.Clock.Advance(TimeSpan.FromMinutes(61));
        Assert.True((await svc.ListAsync("toreport")).Single().Overdue);
        Assert.Equal("Write the findings.", await svc.ReportAsync(o.Id, new(" ", "x", false, null), "radiologist"));
        Assert.Contains("say who", await svc.ReportAsync(o.Id, new("Acute subdural", "Acute right subdural haematoma.", true, null), "radiologist"));
        Assert.Null(await svc.ReportAsync(o.Id, new("Acute subdural", "Acute right subdural haematoma.", true, "Dr Reid by phone"), "radiologist"));
        var done = (await svc.RowAsync(o.Id))!;
        Assert.Equal((nameof(OrderStatus.Reported), true, "Dr Reid by phone"), (done.Status, done.Critical, done.CriticalToldTo));
        Assert.NotNull(done.CriticalToldAt);
        Assert.Equal("Only a performed examination can be reported.", await svc.ReportAsync(o.Id, new("a", "b", false, null), "radiologist"));
        Assert.Null(await svc.AddendumAsync(o.Id, "Compared with outside CT: new.", "radiologist"));
        Assert.StartsWith("[09/11/2026 10:41 radiologist] Compared", (await svc.RowAsync(o.Id))!.Addenda);
        Assert.Equal("Only an order not yet imaged can be cancelled.", await svc.CancelAsync(o.Id, "x", "dr"));
        Assert.Null(await svc.CancelAsync(o2.Id, "Patient declined", "dr"));

        var stats = await svc.StatsAsync(Today, Today);
        Assert.Equal((3, 1, 1, 0, 1, 1, 0, 61, 1), (stats.Ordered, stats.Performed, stats.Reported, stats.Rejected, stats.Cancelled, stats.Critical, stats.MedianWaitHours, stats.MedianReportMinutes, stats.ReportedLate));
        Assert.Equal([new KeyValuePair<string, int>("CT", 2), new("DX", 1)], stats.ByModality);
    }

    [Fact]
    public async Task Vetting_can_be_switched_off_and_settings_and_lists_are_checked()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<RadiologyService>();
        var (xr, _, cxr, _) = await SetUpAsync(svc);
        Assert.Contains("already uses the code XR1", (await svc.SaveRoomAsync(new(null, "XR1", "Other", "DX", null, true), "admin")).Errors.Single());
        Assert.Contains("type of imaging", (await svc.SaveExamAsync(new(null, "ZZ", "Odd", "XX", null, 10, false, true), "admin")).Errors.Single());
        Assert.Single(await svc.SaveSettingsAsync(new(true, true, 4, 8, 1), "admin"));
        Assert.Empty(await svc.SaveSettingsAsync(new(false, false, 24, 4, 1), "admin"));

        var (o, _) = await svc.OrderAsync(new(p.Id, cxr.Id, Priority.Urgent, OrderSource.Emergency, "Cough and fever – pneumonia?", null), "dr");
        var (o2, _) = await svc.OrderAsync(new(await OtherAsync(h), cxr.Id, Priority.Routine, OrderSource.Outpatient, "Chronic cough", null), "dr");
        Assert.Equal([o!.Id, o2!.Id], (await svc.ListAsync("tobook")).Select(r => r.Id)); // urgent first
        Assert.Null(await svc.BookAsync(o.Id, new(xr.Id, Today, new(10, 0)), "rad"));
        Assert.Equal([o.Id], (await svc.ListAsync("day", Today)).Select(r => r.Id));
        Assert.False((await svc.RowAsync(o.Id))!.NeedsPregnancyCheck);
        Assert.Null(await svc.PerformAsync(o.Id, new(null, null, false, PregnancyCheck.NotNeeded, null), "rad")); // straight from booked; check off
        Assert.Equal(1, await svc.MergeAsync(p.Id, (await svc.GetAsync(o2.Id))!.PatientId));
        Assert.Equal(2, (await svc.ForPatientAsync(p.Id)).Count);
    }

    private static async Task<Guid> OtherAsync(ModulesHost h)
    {
        await using var scope = h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        var existing = db.Patients.FirstOrDefault(x => x.FamilyName == "Smith");
        return existing?.Id ?? (await h.PatientAsync("Smith", "Jo", "ZVB97XQ", new DateOnly(1950, 1, 1))).Id;
    }
}
