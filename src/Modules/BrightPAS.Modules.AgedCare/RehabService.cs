using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.AgedCare;

// Requests from the screens. Id is null for a new row.
/// <summary>What the rehab episode form sends to be saved. Id is empty for a new episode.</summary>
public sealed record EpisodeEdit(Guid? Id, Guid PatientId, RehabSetting Setting, RehabCondition Condition, string? Diagnosis, DateOnly? OnsetOn, DateOnly? ReferredOn, DateOnly StartedOn,
    DateOnly? PlannedEnd, string LeadClinician, RehabFunder Funder, string? FunderReference, LivingPlace LivedBefore, int WeeklyMinutes);
/// <summary>Request body for POST /api/rehab/goals.</summary>
public sealed record GoalEdit(Guid? Id, Guid EpisodeId, GoalArea Area, string OwnWords, string Goal, DateOnly TargetOn, Discipline Lead, int Importance, int Difficulty, int Baseline);
/// <summary>Request body for POST /api/rehab/goals/{id:guid}/score.</summary>
public sealed record ScoreEdit(DateOnly On, int Score, string? Note);
/// <summary>Request body for POST /api/rehab/goals/{id:guid}/stop.</summary>
public sealed record StopEdit(string Reason);
/// <summary>Request body for POST /api/rehab/sessions.</summary>
public sealed record SessionEdit(Guid EpisodeId, DateOnly On, Discipline Discipline, int Minutes, SessionOutcome Outcome, string? Note);
/// <summary>Request body for POST /api/rehab/measures.</summary>
public sealed record MeasureEdit(Guid EpisodeId, MeasureKind Kind, MeasurePoint Point, DateOnly On, decimal Value, string Assessor);
/// <summary>Request body for POST /api/rehab/meetings.</summary>
public sealed record MeetingEdit(Guid EpisodeId, DateOnly On, bool WithFamily, string Present, string Notes, DateOnly? NextOn);
/// <summary>Request body for POST /api/rehab/{id:guid}/end.</summary>
public sealed record EndEdit(DateOnly On, LivingPlace WentTo, string Summary);

// What the screens read. GoalsMet counts goals at 0 (as expected) or better; Attention is the list of reminders.
/// <summary>Returned by RehabService.RowsAsync, RehabService.ListAsync and others.</summary>
public sealed record EpisodeRow(Guid Id, Guid PatientId, string Number, string Mrn, string Name, int Age, string Setting, string Condition, string LeadClinician, string Funder, DateOnly StartedOn,
    DateOnly? PlannedEnd, string Status, DateOnly? EndedOn, int Days, int Goals, int GoalsMet, int WeekMinutes, int WeeklyMinutes, DateOnly? NextMeeting, IReadOnlyList<string> Attention);
/// <summary>First and latest value of one measure. Better is null when there is no change to judge.</summary>
public sealed record MeasureRow(string Kind, string Unit, decimal? Start, decimal? Latest, decimal? Change, bool? Better);
/// <summary>Returned by RehabService.GetAsync.</summary>
public sealed record EpisodeDetail(EpisodeRow Row, RehabEpisode Episode, IReadOnlyList<RehabGoal> Goals, IReadOnlyList<GoalScore> Scores, double? GasStart, double? GasNow,
    IReadOnlyList<MeasureRow> MeasureSummary, IReadOnlyList<RehabMeasure> Measures, IReadOnlyList<TherapySession> Sessions, IReadOnlyList<TeamMeeting> Meetings);
/// <summary>Part of OutcomeReport.Episodes.</summary>
public sealed record OutcomeEpisode(string Number, string Condition, string Setting, string Funder, int Age, DateOnly StartedOn, DateOnly EndedOn, int Days, int Goals, int GoalsMet, double? GasStart,
    double? GasEnd, decimal? FimMotorStart, decimal? FimMotorEnd, decimal? FimCognitiveStart, decimal? FimCognitiveEnd, int TherapyMinutes, string LivedBefore, string WentTo);
/// <summary>Part of OutcomeReport.Groups.</summary>
public sealed record OutcomeGroup(string Condition, int Episodes, double AverageDays, double? AverageGasChange, decimal? AverageFimMotorChange, int WentHome, int GoalsMet, int Goals);
/// <summary>Returned by RehabService.OutcomesAsync.</summary>
public sealed record OutcomeReport(DateOnly From, DateOnly To, IReadOnlyList<OutcomeGroup> Groups, IReadOnlyList<OutcomeEpisode> Episodes);

/// <summary>
/// Rehabilitation (0.91.0, ADR 0108). An episode has the patient's own goals, each scored from −2 to +2 against the expected level (0), and the
/// goals together give one goal attainment T-score (Kiresuk and Sherman 1968): 50 means goals were met as expected. The FIM is a licensed
/// instrument: only the totals from an accredited assessor's own score sheet are kept. BrightPAS shows progress; the team decides.
/// </summary>
public sealed class RehabService(RehDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    /// <summary>A team meeting is expected at least this often when no next date is set.</summary>
    public const int MeetingDays = 14;

    // ------------------------------------------------------------ scoring
    /// <summary>Importance × difficulty; 1 when either is not used.</summary>
    static int Weight(RehabGoal g) => g.Importance > 0 && g.Difficulty > 0 ? g.Importance * g.Difficulty : 1;

    /// <summary>T = 50 + 10 Σwx ÷ √(0.7 Σw² + 0.3 (Σw)²). Null when there are no goals to score.</summary>
    public static double? GasT(IEnumerable<(int Weight, int Score)> goals)
    {
        var list = goals.ToList();
        if (list.Count == 0) return null;
        double wx = list.Sum(g => g.Weight * g.Score), w2 = list.Sum(g => g.Weight * g.Weight), w = list.Sum(g => g.Weight);
        return Math.Round(50 + 10 * wx / Math.Sqrt(0.7 * w2 + 0.3 * w * w), 1, MidpointRounding.AwayFromZero);
    }

    // Stopped goals count in neither score. A goal not scored yet counts at its starting level.
    static double? Start(IEnumerable<RehabGoal> goals) => GasT(goals.Where(g => !g.Stopped).Select(g => (Weight(g), g.Baseline)));
    static double? Now(IEnumerable<RehabGoal> goals) => GasT(goals.Where(g => !g.Stopped).Select(g => (Weight(g), g.Current ?? g.Baseline)));

    /// <summary>Allowed range, unit and direction for each measure. A new MeasureKind needs a line here and a label in AgedCarePages.tsx.</summary>
    static (decimal Min, decimal Max, string Unit, bool HigherIsBetter) Range(MeasureKind k) => k switch
    {
        MeasureKind.FimMotorTotal => (13, 91, "points", true),
        MeasureKind.FimCognitiveTotal => (5, 35, "points", true),
        MeasureKind.TimedUpAndGo => (1, 600, "seconds", false),
        MeasureKind.TenMetreWalk => (1, 600, "seconds", false),
        MeasureKind.SixMinuteWalk => (0, 1200, "metres", true),
        MeasureKind.GripStrength => (0, 100, "kg", true),
        _ => (0, 10, "out of 10", false),
    };

    /// <summary>Compares the Start value with the newest later value.</summary>
    static MeasureRow Summary(MeasureKind k, IEnumerable<RehabMeasure> all)
    {
        var list = all.Where(m => m.Kind == k).OrderBy(m => m.On).ThenBy(m => m.RecordedAt).ToList();
        var start = list.FirstOrDefault(m => m.Point == MeasurePoint.Start)?.Value;
        var latest = list.LastOrDefault(m => m.Point != MeasurePoint.Start)?.Value;
        var change = latest - start;
        return new(k.ToString(), Range(k).Unit, start, latest, change, change is null or 0 ? null : change > 0 == Range(k).HigherIsBetter);
    }

    // ------------------------------------------------------------ episodes
    /// <summary>Builds list rows with one query per table and works out the reminders.</summary>
    async Task<IReadOnlyList<EpisodeRow>> RowsAsync(IReadOnlyList<RehabEpisode> episodes, CancellationToken ct)
    {
        var today = NzTime.Today(clock);
        var ids = episodes.Select(e => e.Id).ToList();
        var pids = episodes.Select(e => e.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var goals = (await db.Goals.AsNoTracking().Where(g => ids.Contains(g.EpisodeId)).ToListAsync(ct)).ToLookup(g => g.EpisodeId);
        // The last seven days including today.
        var week = today.AddDays(-6);
        var minutes = await db.Sessions.AsNoTracking().Where(s => ids.Contains(s.EpisodeId) && s.On >= week && s.On <= today && s.Outcome == SessionOutcome.Done)
            .GroupBy(s => s.EpisodeId).Select(g => new { g.Key, Sum = g.Sum(s => s.Minutes) }).ToDictionaryAsync(g => g.Key, g => g.Sum, ct);
        var meetings = (await db.Meetings.AsNoTracking().Where(m => ids.Contains(m.EpisodeId)).Select(m => new { m.EpisodeId, m.On, m.NextOn }).ToListAsync(ct)).ToLookup(m => m.EpisodeId);
        return episodes.Select(e =>
        {
            var who = people.GetValueOrDefault(e.PatientId);
            var mine = goals[e.Id].Where(g => !g.Stopped).ToList();
            var last = meetings[e.Id].MaxBy(m => m.On);
            DateOnly? next = e.Status == EpisodeStatus.Ended ? null : last?.NextOn ?? (last?.On ?? e.StartedOn).AddDays(MeetingDays);
            var done = minutes.GetValueOrDefault(e.Id);
            var attention = new List<string>();
            if (e.Status == EpisodeStatus.Active)
            {
                if (mine.Count == 0) attention.Add("No goals yet.");
                if (mine.Count(g => g.TargetOn < today && (g.Current ?? g.Baseline) < 0) is > 0 and var late) attention.Add(late == 1 ? "1 goal is past its date." : $"{late} goals are past their date.");
                if (next < today) attention.Add($"Team meeting was due {Ac.Day(next!.Value)}.");
                if (e.PlannedEnd < today) attention.Add($"Planned end was {Ac.Day(e.PlannedEnd!.Value)}.");
                if (e.WeeklyMinutes > 0 && done < e.WeeklyMinutes && e.StartedOn <= week) attention.Add($"Therapy in the last 7 days: {done} of {e.WeeklyMinutes} minutes.");
            }
            return new EpisodeRow(e.Id, e.PatientId, e.Number, who?.Mrn ?? "?", who is null ? "(merged or removed)" : Ac.Name(who), who is null ? 0 : NzTime.Age(who.DateOfBirth, today), e.Setting.ToString(),
                e.Condition.ToString(), e.LeadClinician, e.Funder.ToString(), e.StartedOn, e.PlannedEnd, e.Status.ToString(), e.EndedOn, (e.EndedOn ?? today).DayNumber - e.StartedOn.DayNumber,
                mine.Count, mine.Count(g => g.Current >= 0), done, e.WeeklyMinutes, next, attention);
        }).ToList();
    }

    public async Task<IReadOnlyList<EpisodeRow>> ListAsync(bool includeEnded = false, CancellationToken ct = default) =>
        await RowsAsync(await db.Episodes.AsNoTracking().Where(e => includeEnded || e.Status == EpisodeStatus.Active).OrderBy(e => e.Number).ToListAsync(ct), ct);

    /// <summary>The active episode for the banner on the patient record, or null.</summary>
    public async Task<EpisodeRow?> ForPatientAsync(Guid patientId, CancellationToken ct = default)
    {
        var rows = await RowsAsync(await db.Episodes.AsNoTracking().Where(e => e.PatientId == patientId && e.Status == EpisodeStatus.Active).ToListAsync(ct), ct);
        return rows.Count == 0 ? null : rows[0];
    }

    /// <summary>Everything about one episode (the newest 200 sessions). Opening it is written to the audit log.</summary>
    public async Task<EpisodeDetail?> GetAsync(Guid id, string user, CancellationToken ct = default)
    {
        var e = await db.Episodes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return null;
        var goals = await db.Goals.AsNoTracking().Where(g => g.EpisodeId == id).OrderBy(g => g.Stopped).ThenBy(g => g.TargetOn).ToListAsync(ct);
        var gids = goals.Select(g => g.Id).ToList();
        var scores = await db.Scores.AsNoTracking().Where(s => gids.Contains(s.GoalId)).OrderBy(s => s.On).ToListAsync(ct);
        var measures = await db.Measures.AsNoTracking().Where(m => m.EpisodeId == id).OrderByDescending(m => m.On).ToListAsync(ct);
        var sessions = await db.Sessions.AsNoTracking().Where(s => s.EpisodeId == id).OrderByDescending(s => s.On).Take(200).ToListAsync(ct);
        var meetings = await db.Meetings.AsNoTracking().Where(m => m.EpisodeId == id).OrderByDescending(m => m.On).ToListAsync(ct);
        await audit.WriteAsync(user, "View", "RehabEpisode", e.Id.ToString(), e.PatientId.ToString(), e.Number, ct: ct);
        return new((await RowsAsync([e], ct))[0], e, goals, scores, Start(goals), Now(goals), measures.Select(m => m.Kind).Distinct().Order().Select(k => Summary(k, measures)).ToList(), measures, sessions, meetings);
    }

    /// <summary>Start or change an episode. Returns messages for the screen instead of throwing.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveAsync(EpisodeEdit e, string user, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.LeadClinician)) errors.Add("Give the lead clinician.");
        if (e.StartedOn > today) errors.Add("The start date can't be in the future.");
        if (e.OnsetOn > e.StartedOn) errors.Add("The injury or illness date is after the start of rehab.");
        if (e.ReferredOn > e.StartedOn) errors.Add("The referral date is after the start of rehab.");
        if (e.PlannedEnd < e.StartedOn) errors.Add("The planned end is before the start.");
        if (e.WeeklyMinutes is < 0 or > 3000) errors.Add("Weekly therapy minutes must be between 0 and 3000.");
        if (e.Funder == RehabFunder.Acc && string.IsNullOrWhiteSpace(e.FunderReference)) errors.Add("Give the ACC claim number.");
        var x = e.Id is { } id ? await db.Episodes.FirstOrDefaultAsync(z => z.Id == id, ct) : null;
        if (e.Id is not null && x is null) return (null, ["That rehab episode no longer exists."]);
        if (x is { Status: EpisodeStatus.Ended }) return (null, ["This rehab episode has ended."]);
        if (x is null)
        {
            if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId && p.MergedIntoId == null, ct)) errors.Add("Choose a patient.");
            if (await db.Episodes.AnyAsync(z => z.PatientId == e.PatientId && z.Status == EpisodeStatus.Active, ct)) errors.Add("This patient already has an open rehab episode.");
        }
        if (errors.Count > 0) return (null, errors);
        if (x is null)
        {
            var counter = await db.Counter.SingleAsync(ct);
            db.Episodes.Add(x = new RehabEpisode { Number = "RH" + counter.Next.ToString("D5", CultureInfo.InvariantCulture), PatientId = e.PatientId, LeadClinician = "", UpdatedBy = user });
            counter.Next++;
        }
        x.Setting = e.Setting; x.Condition = e.Condition; x.Diagnosis = Ac.Trim(e.Diagnosis, 200); x.OnsetOn = e.OnsetOn; x.ReferredOn = e.ReferredOn; x.StartedOn = e.StartedOn; x.PlannedEnd = e.PlannedEnd;
        x.LeadClinician = Ac.Trim(e.LeadClinician, 200)!; x.Funder = e.Funder; x.FunderReference = Ac.Trim(e.FunderReference, 60); x.LivedBefore = e.LivedBefore; x.WeeklyMinutes = e.WeeklyMinutes;
        x.UpdatedAt = clock.GetUtcNow(); x.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "RehabEpisode", x.Id.ToString(), x.PatientId.ToString(), x.Number, ct: ct);
        return (x.Id, []);
    }

    /// <summary>Loads an active episode for a change and checks the date falls inside it.</summary>
    async Task<(RehabEpisode? Episode, string? Error)> OpenAsync(Guid id, DateOnly? on, CancellationToken ct)
    {
        var e = await db.Episodes.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return (null, "That rehab episode no longer exists.");
        if (e.Status == EpisodeStatus.Ended) return (null, "This rehab episode has ended.");
        if (on > NzTime.Today(clock)) return (null, "The date can't be in the future.");
        return on < e.StartedOn ? (null, "The date is before the rehab episode started.") : (e, null);
    }

    // ------------------------------------------------------------ goals
    /// <summary>Add or change a goal. Weights and starting score are fixed once scored, or the T-score would shift afterwards.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveGoalAsync(GoalEdit e, string user, CancellationToken ct = default)
    {
        var (ep, error) = await OpenAsync(e.EpisodeId, null, ct);
        if (ep is null) return (null, [error!]);
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.OwnWords)) errors.Add("Write what matters in the patient's own words.");
        if (string.IsNullOrWhiteSpace(e.Goal)) errors.Add("Write the agreed goal.");
        if (e.TargetOn < ep.StartedOn) errors.Add("The target date is before the rehab episode started.");
        if (e.Importance is < 0 or > 3 || e.Difficulty is < 0 or > 3) errors.Add("Importance and difficulty go from 0 to 3.");
        if (e.Baseline is not (-1 or -2)) errors.Add("The starting score is -1, or -2 if it could not get worse.");
        var g = e.Id is { } id ? await db.Goals.FirstOrDefaultAsync(x => x.Id == id && x.EpisodeId == ep.Id, ct) : null;
        if (e.Id is not null && g is null) return (null, ["That goal no longer exists."]);
        if (g is not null && (g.Stopped || g.Current is not null) && (g.Baseline != e.Baseline || g.Importance != e.Importance || g.Difficulty != e.Difficulty)) errors.Add("The starting score and weights can't change once the goal has been scored.");
        if (errors.Count > 0) return (null, errors);
        if (g is null) db.Goals.Add(g = new RehabGoal { EpisodeId = ep.Id, OwnWords = "", Goal = "", UpdatedBy = user });
        g.Area = e.Area; g.OwnWords = Ac.Trim(e.OwnWords, 500)!; g.Goal = Ac.Trim(e.Goal, 500)!; g.TargetOn = e.TargetOn; g.Lead = e.Lead; g.Importance = e.Importance; g.Difficulty = e.Difficulty;
        g.Baseline = e.Baseline; g.UpdatedAt = clock.GetUtcNow(); g.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "RehabGoal", g.Id.ToString(), ep.PatientId.ToString(), ep.Number, ct: ct);
        return (g.Id, []);
    }

    /// <summary>Score a goal. A late entry with an older date joins the history but does not replace the newest score.</summary>
    public async Task<IReadOnlyList<string>> ScoreGoalAsync(Guid goalId, ScoreEdit e, string user, CancellationToken ct = default)
    {
        var g = await db.Goals.FirstOrDefaultAsync(x => x.Id == goalId, ct);
        if (g is null) return ["That goal no longer exists."];
        var (ep, error) = await OpenAsync(g.EpisodeId, e.On, ct);
        if (ep is null) return [error!];
        if (g.Stopped) return ["This goal was stopped."];
        if (e.Score is < -2 or > 2) return ["Scores go from -2 to +2."];
        db.Scores.Add(new GoalScore { GoalId = g.Id, On = e.On, Score = e.Score, Note = Ac.Trim(e.Note, 500), ScoredBy = user });
        if (g.ScoredOn is null || e.On >= g.ScoredOn) { g.Current = e.Score; g.ScoredOn = e.On; }
        g.UpdatedAt = clock.GetUtcNow(); g.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Score", "RehabGoal", g.Id.ToString(), ep.PatientId.ToString(), $"{ep.Number} {e.Score:+0;-0;0}", ct: ct);
        return [];
    }

    /// <summary>Stop a goal that no longer fits, with a reason. It leaves the T-score and the report.</summary>
    public async Task<IReadOnlyList<string>> StopGoalAsync(Guid goalId, StopEdit e, string user, CancellationToken ct = default)
    {
        var g = await db.Goals.FirstOrDefaultAsync(x => x.Id == goalId, ct);
        if (g is null) return ["That goal no longer exists."];
        var (ep, error) = await OpenAsync(g.EpisodeId, null, ct);
        if (ep is null) return [error!];
        if (g.Stopped) return ["This goal was already stopped."];
        if (string.IsNullOrWhiteSpace(e.Reason)) return ["Give the reason."];
        g.Stopped = true; g.StopReason = Ac.Trim(e.Reason, 500); g.UpdatedAt = clock.GetUtcNow(); g.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Stop", "RehabGoal", g.Id.ToString(), ep.PatientId.ToString(), ep.Number, ct: ct);
        return [];
    }

    // ------------------------------------------------------------ therapy, measures, meetings
    /// <summary>Record a session. Minutes count only when therapy took place.</summary>
    public async Task<IReadOnlyList<string>> RecordSessionAsync(SessionEdit e, string user, CancellationToken ct = default)
    {
        var (ep, error) = await OpenAsync(e.EpisodeId, e.On, ct);
        if (ep is null) return [error!];
        if (e.Outcome == SessionOutcome.Done && e.Minutes is < 1 or > 480) return ["Minutes must be between 1 and 480."];
        var s = new TherapySession { EpisodeId = ep.Id, On = e.On, Discipline = e.Discipline, Minutes = e.Outcome == SessionOutcome.Done ? e.Minutes : 0, Outcome = e.Outcome, Note = Ac.Trim(e.Note, 1000), RecordedAt = clock.GetUtcNow(), RecordedBy = user };
        db.Sessions.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "TherapySession", s.Id.ToString(), ep.PatientId.ToString(), $"{ep.Number} {s.Discipline} {s.Outcome}", ct: ct);
        return [];
    }

    /// <summary>Record a measure. Start and End are kept once for each measure; Progress any number of times.</summary>
    public async Task<IReadOnlyList<string>> RecordMeasureAsync(MeasureEdit e, string user, CancellationToken ct = default)
    {
        var (ep, error) = await OpenAsync(e.EpisodeId, e.On, ct);
        if (ep is null) return [error!];
        if (string.IsNullOrWhiteSpace(e.Assessor)) return ["Give the assessor's name."];
        var r = Range(e.Kind);
        if (e.Value < r.Min || e.Value > r.Max) return [string.Create(CultureInfo.InvariantCulture, $"This measure goes from {r.Min} to {r.Max} {r.Unit}.")];
        if (e.Point != MeasurePoint.Progress && await db.Measures.AnyAsync(m => m.EpisodeId == ep.Id && m.Kind == e.Kind && m.Point == e.Point, ct)) return ["The start or end value is already recorded for this measure."];
        var x = new RehabMeasure { EpisodeId = ep.Id, Kind = e.Kind, Point = e.Point, On = e.On, Value = e.Value, Assessor = Ac.Trim(e.Assessor, 200)!, RecordedAt = clock.GetUtcNow(), RecordedBy = user };
        db.Measures.Add(x);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "RehabMeasure", x.Id.ToString(), ep.PatientId.ToString(), $"{ep.Number} {x.Kind} {x.Point}", ct: ct);
        return [];
    }

    /// <summary>Record a team or family meeting.</summary>
    public async Task<IReadOnlyList<string>> RecordMeetingAsync(MeetingEdit e, string user, CancellationToken ct = default)
    {
        var (ep, error) = await OpenAsync(e.EpisodeId, e.On, ct);
        if (ep is null) return [error!];
        if (string.IsNullOrWhiteSpace(e.Present)) return ["Say who was there."];
        if (string.IsNullOrWhiteSpace(e.Notes)) return ["Write what was decided."];
        if (e.NextOn <= e.On) return ["The next meeting must be after this one."];
        var m = new TeamMeeting { EpisodeId = ep.Id, On = e.On, WithFamily = e.WithFamily, Present = Ac.Trim(e.Present, 500)!, Notes = Ac.Trim(e.Notes, 4000)!, NextOn = e.NextOn, RecordedAt = clock.GetUtcNow(), RecordedBy = user };
        db.Meetings.Add(m);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "RehabMeeting", m.Id.ToString(), ep.PatientId.ToString(), ep.Number, ct: ct);
        return [];
    }

    /// <summary>End the episode. Every goal still open must have been scored, so the outcome is known.</summary>
    public async Task<IReadOnlyList<string>> EndAsync(Guid id, EndEdit e, string user, CancellationToken ct = default)
    {
        var (ep, error) = await OpenAsync(id, e.On, ct);
        if (ep is null) return [error!];
        if (string.IsNullOrWhiteSpace(e.Summary)) return ["Write a short summary."];
        var unscored = await db.Goals.CountAsync(g => g.EpisodeId == id && !g.Stopped && g.Current == null, ct);
        // Nobody scores goals after a death.
        if (unscored > 0 && e.WentTo != LivingPlace.Died) return [unscored == 1 ? "Score or stop 1 goal first." : $"Score or stop {unscored} goals first."];
        ep.Status = EpisodeStatus.Ended; ep.EndedOn = e.On; ep.WentTo = e.WentTo; ep.EndSummary = Ac.Trim(e.Summary, 2000); ep.UpdatedAt = clock.GetUtcNow(); ep.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "End", "RehabEpisode", ep.Id.ToString(), ep.PatientId.ToString(), $"{ep.Number} {e.WentTo}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------ outcomes
    /// <summary>Episodes that ended between two dates, each on a line and grouped by condition. No names: the CSV uses the same rows.</summary>
    public async Task<OutcomeReport> OutcomesAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var episodes = await db.Episodes.AsNoTracking().Where(e => e.Status == EpisodeStatus.Ended && e.EndedOn >= from && e.EndedOn <= to).OrderBy(e => e.EndedOn).ToListAsync(ct);
        var ids = episodes.Select(e => e.Id).ToList();
        var pids = episodes.Select(e => e.PatientId).ToList();
        var born = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.DateOfBirth, ct);
        var goals = (await db.Goals.AsNoTracking().Where(g => ids.Contains(g.EpisodeId) && !g.Stopped).ToListAsync(ct)).ToLookup(g => g.EpisodeId);
        var measures = (await db.Measures.AsNoTracking().Where(m => ids.Contains(m.EpisodeId)).ToListAsync(ct)).ToLookup(m => m.EpisodeId);
        var minutes = await db.Sessions.AsNoTracking().Where(s => ids.Contains(s.EpisodeId)).GroupBy(s => s.EpisodeId).Select(g => new { g.Key, Sum = g.Sum(s => s.Minutes) }).ToDictionaryAsync(g => g.Key, g => g.Sum, ct);
        var rows = episodes.Select(e =>
        {
            var g = goals[e.Id].ToList();
            var motor = Summary(MeasureKind.FimMotorTotal, measures[e.Id]);
            var cognitive = Summary(MeasureKind.FimCognitiveTotal, measures[e.Id]);
            return new OutcomeEpisode(e.Number, e.Condition.ToString(), e.Setting.ToString(), e.Funder.ToString(), born.TryGetValue(e.PatientId, out var d) ? NzTime.Age(d, e.StartedOn) : 0, e.StartedOn, e.EndedOn!.Value,
                e.EndedOn.Value.DayNumber - e.StartedOn.DayNumber, g.Count, g.Count(x => x.Current >= 0), Start(g), Now(g), motor.Start, motor.Latest, cognitive.Start, cognitive.Latest,
                minutes.GetValueOrDefault(e.Id), e.LivedBefore.ToString(), e.WentTo?.ToString() ?? "");
        }).ToList();
        // "Went home" means a private home, including a retirement village.
        var home = new[] { nameof(LivingPlace.OwnHome), nameof(LivingPlace.WithFamily), nameof(LivingPlace.RetirementVillage) };
        var groups = rows.GroupBy(r => r.Condition, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var gas = g.Where(r => r.GasEnd is not null && r.GasStart is not null).Select(r => r.GasEnd!.Value - r.GasStart!.Value).ToList();
            var fim = g.Where(r => r.FimMotorEnd is not null && r.FimMotorStart is not null).Select(r => r.FimMotorEnd!.Value - r.FimMotorStart!.Value).ToList();
            return new OutcomeGroup(g.Key, g.Count(), Math.Round(g.Average(r => r.Days), 1), gas.Count == 0 ? null : Math.Round(gas.Average(), 1), fim.Count == 0 ? null : Math.Round(fim.Average(), 1),
                g.Count(r => home.Contains(r.WentTo, StringComparer.Ordinal)), g.Sum(r => r.GoalsMet), g.Sum(r => r.Goals));
        }).ToList();
        return new(from, to, groups, rows);
    }

    /// <summary>Patient merge: called by RehabMerge (Web/Integration/SafetyLinks.cs). Returns the number of rows moved.</summary>
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct)
    {
        var rows = await db.Episodes.Where(e => e.PatientId == from).ToListAsync(ct);
        foreach (var e in rows) e.PatientId = to;
        await db.SaveChangesAsync(ct);
        return rows.Count;
    }
}
