using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Modules.Ed;

namespace BrightPAS.Modules.Tests;

/// <summary>0.54.0 Emergency department: arrival numbers, one visit at a time, triage, bays, seen, decision to admit, departure rules,
/// board waits against the category targets, stay target, figures, settings checks and patient merge.</summary>
public sealed class EdTests
{
    [Fact]
    public async Task A_visit_goes_from_arrival_to_admission_with_the_rules_in_order()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var ed = scope.ServiceProvider.GetRequiredService<EdService>();
        Assert.Empty(await ed.SaveSettingsAsync(new("Australasian Triage Scale", [0, 10, 30, 60, 120], 6, "Resus 1, Bed 1, Bed 1"), "admin"));
        Assert.Equal(["Resus 1", "Bed 1"], EdService.BayList(await ed.SettingsAsync()));

        var (a, errors) = await ed.ArriveAsync(new(p.Id, ArrivalMode.Ambulance, "Chest pain"), "rec");
        Assert.Empty(errors);
        Assert.Equal("ED000001", a!.Number);
        Assert.Contains("already on the ED board", (await ed.ArriveAsync(new(p.Id, ArrivalMode.WalkIn, "Again"), "rec")).Errors.Single());

        Assert.Equal("Triage the patient first.", await ed.SeenAsync(a.Id, null, "dr"));
        Assert.NotNull(await ed.TriageAsync(a.Id, 6, null, "rn"));
        Assert.Null(await ed.TriageAsync(a.Id, 2, "Pale", "rn"));
        Assert.Contains("from the list", await ed.AssignAsync(a.Id, "Bed 9", null, "rn"));
        Assert.Null(await ed.AssignAsync(a.Id, "Resus 1", "Dr Patel", "rn"));
        Assert.Equal("The patient must be seen before a decision to admit.", await ed.DecideAdmitAsync(a.Id, "Cardiology", "dr"));
        Assert.NotNull(await ed.DepartAsync(a.Id, new(EdOutcome.Discharged, null, null), "dr"));

        h.Clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Null(await ed.SeenAsync(a.Id, null, "dr"));
        Assert.NotNull(await ed.DecideAdmitAsync(a.Id, " ", "dr"));
        Assert.Null(await ed.DecideAdmitAsync(a.Id, "Cardiology", "dr"));
        var row = Assert.Single(await ed.BoardAsync());
        Assert.Equal(("AwaitingBed", 15, true), (row.Status, row.MinutesToSee!.Value, row.WaitOverTarget)); // category 2 = 10 min

        h.Clock.Advance(TimeSpan.FromHours(6));
        Assert.True(Assert.Single(await ed.BoardAsync()).StayOverTarget);
        Assert.Null(await ed.DepartAsync(a.Id, new(EdOutcome.Admitted, null, null), "rn"));
        Assert.Empty(await ed.BoardAsync());
        var done = (await ed.GetAsync(a.Id))!;
        Assert.Equal((EdStatus.Departed, "Cardiology", (string?)null), (done.Status, done.ReferredTo, done.Bay));
        Assert.Equal("The patient has already left ED.", await ed.TriageAsync(a.Id, 3, null, "rn"));

        // The bay is free again and the next number follows on.
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        var (b, _) = await ed.ArriveAsync(new(p2.Id, ArrivalMode.WalkIn, "Cut hand"), "rec");
        Assert.Equal("ED000002", b!.Number);
        Assert.Null(await ed.AssignAsync(b.Id, "Resus 1", null, "rn"));
        var p3 = await h.PatientAsync("Brown", "Sam", null);
        var (c, _) = await ed.ArriveAsync(new(p3.Id, ArrivalMode.WalkIn, "Burn"), "rec");
        Assert.Equal("Resus 1 already has a patient.", await ed.AssignAsync(c!.Id, "Resus 1", null, "rn"));
    }

    [Fact]
    public async Task Board_flags_untriaged_patients_and_figures_count_targets()
    {
        await using var h = new ModulesHost();
        var p1 = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        var p3 = await h.PatientAsync("Brown", "Sam", null);
        await using var scope = h.Scope();
        var ed = scope.ServiceProvider.GetRequiredService<EdService>();
        var a1 = (await ed.ArriveAsync(new(p1.Id, ArrivalMode.WalkIn, "Sprain"), "rec")).Attendance!;
        var a2 = (await ed.ArriveAsync(new(p2.Id, ArrivalMode.WalkIn, "Rash"), "rec")).Attendance!;
        var a3 = (await ed.ArriveAsync(new(p3.Id, ArrivalMode.Police, "Head injury"), "rec")).Attendance!;
        Assert.Null(await ed.TriageAsync(a3.Id, 1, null, "rn"));
        h.Clock.Advance(TimeSpan.FromMinutes(11));
        var board = await ed.BoardAsync();
        Assert.Equal(a3.Id, board[0].Id); // category 1 first, then untriaged patients
        Assert.True(board.Single(r => r.Id == a1.Id).TriageOverdue);

        Assert.Null(await ed.TriageAsync(a1.Id, 4, null, "rn"));
        Assert.Null(await ed.SeenAsync(a1.Id, null, "dr"));       // seen after 11 min, target 60 → in time
        Assert.Null(await ed.SeenAsync(a3.Id, null, "dr"));       // category 1 target 0 → late
        Assert.Contains("seen by a clinician first", await ed.DepartAsync(a2.Id, new(EdOutcome.Discharged, null, null), "rn"));
        Assert.Null(await ed.DepartAsync(a2.Id, new(EdOutcome.LeftWithoutBeingSeen, null, null), "rn"));
        Assert.Equal("Add a note.", await ed.DepartAsync(a1.Id, new(EdOutcome.LeftAgainstAdvice, null, null), "rn"));
        Assert.Null(await ed.DepartAsync(a1.Id, new(EdOutcome.Discharged, "Strapping", null), "rn"));
        Assert.Contains("Say where", await ed.DepartAsync(a3.Id, new(EdOutcome.Transferred, null, null), "rn"));
        Assert.Null(await ed.DepartAsync(a3.Id, new(EdOutcome.Transferred, null, "Wellington Hospital"), "rn"));

        var day = new DateOnly(2026, 11, 9);
        var s = await ed.StatsAsync(day, day);
        Assert.Equal((3, 3, 3, 100, 1, 0, 11), (s.Attendances, s.Departed, s.WithinStayTarget, s.StayPercent, s.LeftWithoutBeingSeen, s.Admitted, s.MedianMinutes!.Value));
        Assert.Equal((1, 0), (s.Categories[0].Patients, s.Categories[0].SeenInTime));
        Assert.Equal((1, 1, 100), (s.Categories[3].Patients, s.Categories[3].SeenInTime, s.Categories[3].Percent));
        Assert.Equal(0, (await ed.StatsAsync(day.AddDays(1), day.AddDays(1))).Attendances);
    }

    [Fact]
    public async Task Settings_are_checked_and_merge_moves_visits()
    {
        await using var h = new ModulesHost();
        var keep = await h.PatientAsync();
        var dup = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        await using var scope = h.Scope();
        var ed = scope.ServiceProvider.GetRequiredService<EdService>();
        Assert.Contains(await ed.SaveSettingsAsync(new("ATS", [0, 10, 30], 6, null), "admin"), e => e.Contains("five target times", StringComparison.Ordinal));
        Assert.Contains(await ed.SaveSettingsAsync(new("ATS", [0, 30, 10, 60, 120], 6, null), "admin"), e => e.Contains("longer than the one before", StringComparison.Ordinal));
        Assert.Contains(await ed.SaveSettingsAsync(new("ATS", [0, 10, 30, 60, 120], 0, null), "admin"), e => e.Contains("1 to 48 hours", StringComparison.Ordinal));
        Assert.Equal([0, 10, 30, 60, 120], EdService.Targets(await ed.SettingsAsync()));
        Assert.Null(await ed.AssignAsync((await ed.ArriveAsync(new(dup.Id, ArrivalMode.WalkIn, "Burn"), "rec")).Attendance!.Id, "Anywhere", null, "rn")); // no bay list = free text

        Assert.Equal(1, await ed.MergeAsync(keep.Id, dup.Id));
        Assert.Single(await ed.ForPatientAsync(keep.Id));
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<EdDbContext>().Attendances.CountAsync(a => a.PatientId == keep.Id));
        Assert.Contains(await scope.ServiceProvider.GetRequiredService<PasDbContext>().AuditEvents.Select(e => e.Action).ToListAsync(), x => x == "EdArrive");
    }
}
