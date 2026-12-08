using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Beds;

namespace BrightPAS.Modules.Tests;

/// <summary>0.55.0 Bed management and admissions: wards and beds, bed states, request → admit → move → discharge with the bed rules,
/// one open admission per patient, board counts and flags, figures (stay, wait, before 11 am, midnight occupancy), settings and merge.</summary>
public sealed class BedsTests
{
    private static async Task<(Guid Ward, Guid B1, Guid B2, Guid B3)> WardAsync(BedService svc)
    {
        var (w, e) = await svc.SaveWardAsync(new(null, "surg", "Surgical ward", "General surgery", null, true, 1), "admin");
        Assert.Empty(e);
        Assert.Equal("SURG", w!.Code);
        Guid Bed(string code) => svc.SaveBedAsync(new(null, w.Id, code, null, true, 0), "admin").Result.Bed!.Id;
        return (w.Id, Bed("S1"), Bed("S2"), Bed("S3"));
    }

    [Fact]
    public async Task A_patient_is_admitted_moved_and_discharged_with_the_bed_rules()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<BedService>();
        var (ward, b1, b2, b3) = await WardAsync(svc);
        Assert.Contains("already has a bed S1", (await svc.SaveBedAsync(new(null, ward, "S1", null, true, 0), "admin")).Errors.Single());
        Assert.Contains("already uses the code", (await svc.SaveWardAsync(new(null, "SURG", "Other", null, null, true, 0), "admin")).Errors.Single());

        var (a, errors) = await svc.RequestAsync(new(p.Id, AdmissionSource.Elective, "General surgery", "Dr Hall", "Hernia", null), "rec");
        Assert.Empty(errors);
        Assert.Equal(("AD000001", AdmissionStatus.Requested), (a!.Number, a.Status));
        Assert.Contains("already has a bed request", (await svc.RequestAsync(new(p.Id, AdmissionSource.Direct, "Medicine", null, null, null), "rec")).Errors.Single());

        Assert.Null(await svc.SetBedStateAsync(b1, BedState.Closed, "Repair", "rn"));
        Assert.Equal("S1 is closed.", await svc.AdmitAsync(a.Id, b1, "rn"));
        Assert.NotNull(await svc.SetBedStateAsync(b2, BedState.Closed, null, "rn")); // reason required
        Assert.Null(await svc.AdmitAsync(a.Id, b2, "rn"));
        Assert.Equal("The patient is not waiting for a bed.", await svc.AdmitAsync(a.Id, b3, "rn"));
        Assert.Contains("A patient is in this bed", await svc.SetBedStateAsync(b2, BedState.Cleaning, null, "rn"));
        Assert.Contains("A patient is in this bed", (await svc.SaveBedAsync(new(b2, ward, "S2", null, false, 0), "admin")).Errors.Single());
        Assert.Contains("Move or discharge the patients", (await svc.SaveWardAsync(new(ward, "SURG", "Surgical ward", null, null, false, 1), "admin")).Errors.Single());

        h.Clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal("The patient is already in that bed.", await svc.TransferAsync(a.Id, b2, null, "rn"));
        Assert.Null(await svc.TransferAsync(a.Id, b3, "Needs to be near the nurses' station", "rn"));
        var board = await svc.BoardAsync();
        var row = Assert.Single(board.Wards);
        Assert.Equal(("Cleaning", "Occupied", "Closed"), (row.BedList.Single(b => b.Id == b2).State, row.BedList.Single(b => b.Id == b3).State, row.BedList.Single(b => b.Id == b1).State));
        Assert.Equal((2, 1, 50), (row.Beds - row.Closed, row.Occupied, row.OccupancyPercent));
        Assert.Equal(2, (await svc.MovesAsync(a.Id)).Count);

        var today = new DateOnly(2026, 11, 9);
        Assert.NotNull(await svc.ExpectedDischargeAsync(a.Id, today.AddDays(400), "rn"));
        Assert.Null(await svc.ExpectedDischargeAsync(a.Id, today, "rn"));
        Assert.True((await svc.BoardAsync()).Wards[0].BedList.Single(b => b.Id == b3).Patient!.DueToday);

        Assert.Equal("Add a note.", await svc.DischargeAsync(a.Id, new(DischargeDestination.SelfDischarge, null), "rn"));
        Assert.Null(await svc.DischargeAsync(a.Id, new(DischargeDestination.Home, null), "rn"));
        Assert.Equal("The patient is not in a bed.", await svc.DischargeAsync(a.Id, new(DischargeDestination.Home, null), "rn"));
        Assert.Equal(BedState.Cleaning, (await svc.BedsAsync(ward)).Single(b => b.Id == b3).State);
        Assert.Contains("being cleaned", (await svc.RequestAsync(new(p.Id, AdmissionSource.Direct, "Medicine", null, null, null), "rec", b3)).Errors.Single());
    }

    [Fact]
    public async Task Board_flags_long_waits_and_figures_count_stays_and_midnights()
    {
        await using var h = new ModulesHost(); // clock: Mon 9 Nov 2026 09:00 NZ
        var p1 = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        var p3 = await h.PatientAsync("Brown", "Sam", null);
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<BedService>();
        var (_, b1, b2, _) = await WardAsync(svc);
        var a1 = (await svc.RequestAsync(new(p1.Id, AdmissionSource.Emergency, "Medicine", null, null, null, Guid.NewGuid()), "ed", b1)).Admission!;
        var a2 = (await svc.RequestAsync(new(p2.Id, AdmissionSource.Clinic, "Medicine", null, null, "Low bed"), "dr")).Admission!;
        h.Clock.Advance(TimeSpan.FromHours(5));
        var board = await svc.BoardAsync();
        var waiting = Assert.Single(board.Requests);
        Assert.Equal((a2.Id, 300, true), (waiting.Id, waiting.WaitMinutes, waiting.Overdue)); // default 4 hours
        Assert.Null(await svc.AdmitAsync(a2.Id, b2, "rn"));                              // 14:00 Monday
        var a3 = (await svc.RequestAsync(new(p3.Id, AdmissionSource.Direct, "Medicine", null, null, null), "dr")).Admission!;
        Assert.Null(await svc.CancelRequestAsync(a3.Id, "Went to another hospital", "rn"));
        Assert.NotNull(await svc.CancelRequestAsync(a1.Id, "x", "rn"));

        h.Clock.Advance(TimeSpan.FromHours(20));                                         // Tue 10:00 – before 11 am
        Assert.Null(await svc.DischargeAsync(a1.Id, new(DischargeDestination.Home, null), "rn"));
        h.Clock.Advance(TimeSpan.FromHours(24 + 5));                                     // Wed 15:00
        Assert.Null(await svc.DischargeAsync(a2.Id, new(DischargeDestination.CareFacility, null), "rn"));

        var s = await svc.StatsAsync(new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 11));
        Assert.Equal((2, 2, 1), (s.Admissions, s.Discharges, s.DischargedBeforeEleven));
        Assert.Equal(300, s.MedianWaitMinutes); // waits 0 and 300 minutes → the upper middle value
        Assert.Equal(1.5, s.AverageStayDays);             // 25 h and 49 h = 37 h average
        // Midnights: Mon night both in (2), Tue night a2 only (1); Wed night is still to come. 3 usable beds × 2 nights.
        Assert.Equal((3, 6, 50), (s.BedDaysUsed, s.BedDaysAvailable, s.OccupancyPercent));
        Assert.Equal(["CareFacility", "Home"], s.ByDestination.Select(d => d.Key));
    }

    [Fact]
    public async Task Settings_are_checked_and_merge_moves_admissions()
    {
        await using var h = new ModulesHost();
        var keep = await h.PatientAsync();
        var dup = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<BedService>();
        Assert.Equal(2, (await svc.SaveSettingsAsync(new(0, 40), "admin")).Count);
        Assert.Empty(await svc.SaveSettingsAsync(new(6, 90), "admin"));
        Assert.Equal((6, 90), ((await svc.SettingsAsync()).RequestWaitHours, (await svc.SettingsAsync()).OccupancyWarnPercent));
        await svc.RequestAsync(new(dup.Id, AdmissionSource.Direct, "Medicine", null, null, null), "rec");
        Assert.Equal(1, await svc.MergeAsync(keep.Id, dup.Id));
        Assert.Single(await svc.ForPatientAsync(keep.Id));
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<BedsDbContext>().Admissions.CountAsync(a => a.PatientId == dup.Id));
    }
}
