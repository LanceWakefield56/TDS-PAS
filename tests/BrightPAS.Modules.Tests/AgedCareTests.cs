using BrightPAS.Modules.AgedCare;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Tests;

/// <summary>0.91.0 Aged care and rehab. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class AgedCareTests
{
    static readonly DateOnly Today = new(2026, 11, 9);

    static ResidentEdit New(Guid patient, DateOnly admitted, string? room = null, CareLevel level = CareLevel.RestHome) =>
        new(null, patient, room, level, ResidentFunding.Subsidised, "N1", admitted, admitted, "Dr A", null, false);

    static AssessmentEdit Ltcf(Guid r, DateOnly on, AssessmentReason why = AssessmentReason.Routine, params ResultEdit[] results) =>
        new(r, InterRaiKind.LongTermCare, why, on, "RN Hohepa", "X1", null, results);

    static async Task<DueItem> InterRaiDue(AgedCareService svc, Guid id) => (await svc.GetAsync(id, "nurse"))!.Row.Due.Single(d => d.What.StartsWith("interRAI", StringComparison.Ordinal));

    [Fact]
    public async Task Assessment_is_due_21_days_after_admission_then_every_six_months_and_sooner_after_a_change()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AgedCareService>();
        var (id, e) = await svc.SaveAsync(New((await h.PatientAsync()).Id, new(2026, 8, 31)), "nurse");
        Assert.Empty(e);
        var due = await InterRaiDue(svc, id!.Value);
        Assert.Equal(new DateOnly(2026, 9, 21), due.Due);
        Assert.Equal("Overdue", due.State);

        // Six months from 31 August is the last day of February.
        Assert.Empty((await svc.RecordAssessmentAsync(Ltcf(id.Value, new(2026, 8, 31), AssessmentReason.Admission), "nurse")).Errors);
        due = await InterRaiDue(svc, id.Value);
        Assert.Equal(new DateOnly(2027, 2, 28), due.Due);
        Assert.Equal("Later", due.State);

        Assert.Empty(await svc.RecordChangeAsync(id.Value, new(Today.AddDays(-2), "Fell twice"), "nurse"));
        due = await InterRaiDue(svc, id.Value);
        Assert.Equal(Today.AddDays(8), due.Due);
        Assert.Equal("Soon", due.State);

        // An assessment from before the change does not answer it; one after does.
        Assert.Empty((await svc.RecordAssessmentAsync(Ltcf(id.Value, Today.AddDays(-5)), "nurse")).Errors);
        Assert.Equal(Today.AddDays(8), (await InterRaiDue(svc, id.Value)).Due);
        Assert.Empty((await svc.RecordAssessmentAsync(Ltcf(id.Value, Today, AssessmentReason.ChangeInCondition), "nurse")).Errors);
        Assert.Equal(Today.AddMonths(6), (await InterRaiDue(svc, id.Value)).Due);
        Assert.Contains("already recorded", (await svc.RecordAssessmentAsync(Ltcf(id.Value, Today), "nurse")).Errors[0], StringComparison.Ordinal);

        // The periods are settings.
        Assert.NotEmpty(await svc.SaveSettingsAsync(AgedCareService.Defaults with { RoutineMonths = 0 }, "quality"));
        Assert.Empty(await svc.SaveSettingsAsync(AgedCareService.Defaults with { RoutineMonths = 3 }, "quality"));
        Assert.Equal(Today.AddMonths(3), (await InterRaiDue(svc, id.Value)).Due);
    }

    [Fact]
    public async Task Residents_rooms_and_levels_are_checked_and_a_person_can_come_back()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AgedCareService>();
        var a = await h.PatientAsync(); var b = await h.PatientAsync(nhi: null);
        var (id, _) = await svc.SaveAsync(New(a.Id, Today.AddDays(-10), "A1"), "nurse");
        Assert.Contains("already a resident", (await svc.SaveAsync(New(a.Id, Today), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Contains("Room A1", (await svc.SaveAsync(New(b.Id, Today, "A1"), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Contains("future", (await svc.SaveAsync(New(b.Id, Today.AddDays(1)), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Contains("Change level", (await svc.SaveAsync(New(a.Id, Today.AddDays(-10), "A1", CareLevel.Hospital) with { Id = id }, "nurse")).Errors[0], StringComparison.Ordinal);

        Assert.NotEmpty(await svc.ChangeLevelAsync(id!.Value, new(CareLevel.Hospital, Today, null, ""), "nurse"));
        Assert.Empty(await svc.ChangeLevelAsync(id.Value, new(CareLevel.Hospital, Today, "N2", "Needs two people"), "nurse"));
        var d = (await svc.GetAsync(id.Value, "nurse"))!;
        Assert.Equal((CareLevel.RestHome, CareLevel.Hospital, "N2"), (d.Levels[0].From, d.Levels[0].To, d.Resident.NascReference));

        Assert.Empty(await svc.LeaveAsync(id.Value, new(Today, LeftReason.Home), "nurse"));
        Assert.Contains("has left", (await svc.RecordAssessmentAsync(Ltcf(id.Value, Today), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Empty((await svc.SaveAsync(New(a.Id, Today, "A1"), "nurse")).Errors);
        Assert.Single(await svc.ListAsync());
        Assert.Equal(2, (await svc.ListAsync(true)).Count);
    }

    [Fact]
    public async Task Care_plan_is_signed_replaced_and_reviewed_and_shows_flagged_areas_it_misses()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AgedCareService>();
        var (id, _) = await svc.SaveAsync(New((await h.PatientAsync()).Id, Today.AddDays(-20)), "nurse");
        await svc.RecordAssessmentAsync(Ltcf(id!.Value, Today.AddDays(-3), AssessmentReason.Admission, new("Falls", "2", true), new("Eating", "1", true), new("Mood", "0", false)), "nurse");
        PlanItemEdit falls = new("Unsteady", "Walk safely", "Frame in reach", "Falls");
        Assert.NotEmpty((await svc.SavePlanAsync(new(null, id.Value, PlanKind.LongTerm, null, null, [falls with { Goal = " " }]), "nurse")).Errors);
        var (empty, _) = await svc.SavePlanAsync(new(null, id.Value, PlanKind.LongTerm, null, null, []), "nurse");
        Assert.Contains("at least one line", (await svc.SignPlanAsync(empty!.Value, "nurse"))[0], StringComparison.Ordinal);
        Assert.Contains("already a draft", (await svc.SavePlanAsync(new(null, id.Value, PlanKind.LongTerm, null, null, [falls]), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Empty((await svc.SavePlanAsync(new(empty, id.Value, PlanKind.LongTerm, null, null, [falls]), "nurse")).Errors);
        Assert.Equal(["Eating"], (await svc.GetAsync(id.Value, "nurse"))!.Plans[0].NotCovered);
        Assert.Empty(await svc.SignPlanAsync(empty.Value, "nurse"));
        Assert.Contains("can't be changed", (await svc.SavePlanAsync(new(empty, id.Value, PlanKind.LongTerm, null, null, [falls]), "nurse")).Errors[0], StringComparison.Ordinal);

        Assert.Empty(await svc.ReviewPlanAsync(empty.Value, new(Today, "Going well", "Daughter"), "nurse"));
        var plan = (await svc.GetAsync(id.Value, "nurse"))!.Plans[0];
        Assert.Equal(Today.AddMonths(6), plan.Plan.ReviewDue);
        Assert.Single(plan.Reviews);

        var (second, _) = await svc.SavePlanAsync(new(null, id.Value, PlanKind.LongTerm, null, null, [falls, new("Losing weight", "Keep weight", "Snacks", "Eating")]), "nurse");
        Assert.Empty(await svc.SignPlanAsync(second!.Value, "nurse"));
        var d = (await svc.GetAsync(id.Value, "nurse"))!;
        Assert.Equal([PlanStatus.Active, PlanStatus.Replaced], d.Plans.Select(p => p.Plan.Status));
        Assert.Empty(d.Plans[0].NotCovered);
        Assert.Contains("in use", (await svc.ReviewPlanAsync(empty.Value, new(Today, "x", null), "nurse"))[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Results_file_is_checked_first_then_saves_only_the_good_ones_once()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AgedCareService>();
        var patients = scope.ServiceProvider.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>();
        var row = await patients.Patients.SingleAsync(x => x.Id == p.Id);
        row.Nhi = "ZZZ0016"; await patients.SaveChangesAsync();
        var (id, _) = await svc.SaveAsync(New(p.Id, Today.AddDays(-30)), "nurse");
        var text = AgedCareService.ImportHeader + "\r\n" +
            "ZZZ0016,LTCF,admission,2026-10-20,\"Hohepa, M\",R1,Falls,2,yes\r\nzzz0016,LTCF,admission,2026-10-20,\"Hohepa, M\",R1,Mood,0,no\r\n" +
            "AAA1111,LTCF,routine,2026-10-20,X,,Falls,1,no\r\nZZZ0016,ABC,routine,2026-10-21,X,,Falls,1,no\r\nZZZ0016,LTCF,routine,21/10/2026,X,,Falls,1,no\r\nZZZ0016,LTCF,routine,2027-01-01,X,,Falls,1,no\r\n";
        var check = await svc.ImportAsync(text, false, "quality");
        Assert.Equal((1, 0), (check.Ready, check.Saved));
        Assert.Equal(5, check.Lines.Count);
        Assert.Empty((await svc.GetAsync(id!.Value, "nurse"))!.Assessments);
        Assert.Equal(1, (await svc.ImportAsync(text, true, "quality")).Saved);
        var a = Assert.Single((await svc.GetAsync(id.Value, "nurse"))!.Assessments);
        Assert.True(a.Imported); Assert.Equal("Hohepa, M", a.Assessor); Assert.Equal(2, a.Results.Count);
        Assert.Equal(0, (await svc.ImportAsync(text, true, "quality")).Saved);
        Assert.NotEmpty((await svc.ImportAsync("nhi,date\r\n", false, "quality")).Errors);
    }

    // ------------------------------------------------------------ rehab
    static EpisodeEdit Ep(Guid patient, DateOnly start) => new(null, patient, RehabSetting.Inpatient, RehabCondition.Stroke, null, null, null, start, null, "Dr F", RehabFunder.HealthNz, null, LivingPlace.OwnHome, 200);

    [Fact]
    public void Goal_attainment_score_matches_the_published_formula()
    {
        Assert.Null(RehabService.GasT([]));
        Assert.Equal(50, RehabService.GasT([(1, 0), (4, 0)]));
        Assert.Equal(40, RehabService.GasT([(1, -1)]));              // one goal: 10 a step
        Assert.Equal(60, RehabService.GasT([(9, 1)]));               // the weight cancels for one goal
        // Three equal goals at -1: 50 - 30 / sqrt(0.7*3 + 0.3*9) = 50 - 30/2.1909 = 36.3
        Assert.Equal(36.3, RehabService.GasT([(1, -1), (1, -1), (1, -1)]));
        // Weights 2 and 1, scores +1 and -1: 50 + 10 / sqrt(0.7*5 + 0.3*9) = 54.0
        Assert.Equal(54.0, RehabService.GasT([(2, 1), (1, -1)]));
    }

    [Fact]
    public async Task Rehab_goals_are_scored_and_an_episode_ends_only_when_every_goal_is_scored_or_stopped()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<RehabService>();
        var p = await h.PatientAsync();
        var start = Today.AddDays(-20);
        Assert.Contains("ACC", (await svc.SaveAsync(Ep(p.Id, start) with { Funder = RehabFunder.Acc }, "physio")).Errors[0], StringComparison.Ordinal);
        var (id, e) = await svc.SaveAsync(Ep(p.Id, start), "physio");
        Assert.Empty(e);
        Assert.Contains("already has", (await svc.SaveAsync(Ep(p.Id, start), "physio")).Errors[0], StringComparison.Ordinal);
        var row = (await svc.GetAsync(id!.Value, "physio"))!.Row;
        Assert.Contains(row.Attention, a => a.StartsWith("No goals", StringComparison.Ordinal));
        Assert.Contains(row.Attention, a => a.StartsWith("Team meeting", StringComparison.Ordinal)); // 14 days after the start
        Assert.Contains(row.Attention, a => a.Contains("0 of 200", StringComparison.Ordinal));

        GoalEdit g = new(null, id.Value, GoalArea.Moving, "Walk to the letterbox", "Walk 50 m with a stick", Today, Discipline.Physiotherapy, 2, 2, -1);
        Assert.NotEmpty((await svc.SaveGoalAsync(g with { Baseline = 0 }, "physio")).Errors);
        var (g1, _) = await svc.SaveGoalAsync(g, "physio");
        var (g2, _) = await svc.SaveGoalAsync(g with { OwnWords = "Make tea" }, "physio");
        EndEdit end = new(Today, LivingPlace.OwnHome, "Home");
        Assert.Contains("2 goals", (await svc.EndAsync(id.Value, end, "physio"))[0], StringComparison.Ordinal);
        Assert.NotEmpty(await svc.ScoreGoalAsync(g1!.Value, new(Today, 3, null), "physio"));
        Assert.Empty(await svc.ScoreGoalAsync(g1.Value, new(Today, 1, null), "physio"));
        Assert.Empty(await svc.ScoreGoalAsync(g1.Value, new(Today.AddDays(-5), -1, "late entry"), "physio")); // an older score doesn't replace the latest
        Assert.Contains("can't change", (await svc.SaveGoalAsync(g with { Id = g1, Importance = 3 }, "physio")).Errors[0], StringComparison.Ordinal);
        Assert.Empty(await svc.StopGoalAsync(g2!.Value, new("Changed their mind"), "physio"));
        var d = (await svc.GetAsync(id.Value, "physio"))!;
        Assert.Equal((40d, 60d), (d.GasStart, d.GasNow));

        Assert.Empty(await svc.RecordSessionAsync(new(id.Value, Today, Discipline.Physiotherapy, 45, SessionOutcome.Done, null), "physio"));
        Assert.Empty(await svc.RecordSessionAsync(new(id.Value, Today, Discipline.Physiotherapy, 45, SessionOutcome.PatientUnwell, null), "physio"));
        Assert.Contains("13 to 91", (await svc.RecordMeasureAsync(new(id.Value, MeasureKind.FimMotorTotal, MeasurePoint.Start, start, 12, "RN"), "physio"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.RecordMeasureAsync(new(id.Value, MeasureKind.TimedUpAndGo, MeasurePoint.Start, start, 30, "PT"), "physio"));
        Assert.Empty(await svc.RecordMeasureAsync(new(id.Value, MeasureKind.TimedUpAndGo, MeasurePoint.End, Today, 18.5m, "PT"), "physio"));
        d = (await svc.GetAsync(id.Value, "physio"))!;
        Assert.Equal(45, d.Row.WeekMinutes);
        Assert.Equal((-11.5m, true), (d.MeasureSummary[0].Change, d.MeasureSummary[0].Better)); // faster is better

        Assert.Empty(await svc.EndAsync(id.Value, end, "physio"));
        Assert.Contains("has ended", (await svc.RecordSessionAsync(new(id.Value, Today, Discipline.Nursing, 10, SessionOutcome.Done, null), "physio"))[0], StringComparison.Ordinal);
        var report = await svc.OutcomesAsync(Today.AddDays(-30), Today);
        var grp = Assert.Single(report.Groups);
        Assert.Equal((1, 20d, 20d, 1, 1, 1), (grp.Episodes, grp.AverageDays, grp.AverageGasChange, grp.WentHome, grp.GoalsMet, grp.Goals));
        Assert.Empty((await svc.OutcomesAsync(Today.AddDays(-60), Today.AddDays(-1))).Episodes);
        Assert.Empty((await svc.SaveAsync(Ep(p.Id, Today), "physio")).Errors); // a new episode is fine once the last has ended
    }

    [Fact]
    public async Task Merging_patients_moves_residents_and_rehab()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var ac = scope.ServiceProvider.GetRequiredService<AgedCareService>(); var rh = scope.ServiceProvider.GetRequiredService<RehabService>();
        var a = await h.PatientAsync(); var b = await h.PatientAsync(nhi: null);
        await ac.SaveAsync(New(a.Id, Today), "nurse"); await rh.SaveAsync(Ep(a.Id, Today), "physio");
        Assert.Equal(1, await ac.MoveAsync(a.Id, b.Id, default)); Assert.Equal(1, await rh.MoveAsync(a.Id, b.Id, default));
        Assert.NotNull(await ac.ForPatientAsync(b.Id)); Assert.NotNull(await rh.ForPatientAsync(b.Id));
        Assert.Null(await ac.ForPatientAsync(a.Id));
    }
}
