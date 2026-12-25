using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Orders;

/// <summary>Request body for POST /api/orders/assess.</summary>
public sealed record AssessInput(Guid PatientId, AssessmentKind Kind, Dictionary<string, string> Answers);

/// <summary>Scored assessments and the alerts they raise (0.69.0, ADR 0086). Suggestions only: a clinician acknowledges each alert.</summary>
public sealed class DecisionService(OrdDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Answers BrightPAS can fill in itself: age bands from the date of birth.</summary>
    public async Task<Dictionary<string, string>> PrefillAsync(Guid patientId, AssessmentKind kind, CancellationToken ct = default)
    {
        var a = new Dictionary<string, string>(StringComparer.Ordinal);
        var dob = await patients.Patients.AsNoTracking().Where(p => p.Id == patientId).Select(p => (DateOnly?)p.DateOfBirth).SingleOrDefaultAsync(ct);
        if (dob is { } d)
        {
            var age = NzTime.Age(d, NzTime.Today(clock));
            if (kind == AssessmentKind.Vte && age >= 60) a["age60"] = "true";
            if (kind == AssessmentKind.Falls && age >= 65) a["age65"] = "true";
        }
        return a;
    }

    /// <summary>Scores and stores a risk assessment, and raises an alert when the score is high.</summary>
    public async Task<(OrdAssessment? Assessment, OrdAlert? Alert, IReadOnlyList<string> Errors)> AssessAsync(AssessInput r, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(r.Kind)) return (null, null, ["Choose an assessment."]);
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) return (null, null, ["Patient not found."]);
        var answers = r.Answers ?? [];
        if (DecisionRules.Problems(r.Kind, answers) is { Count: > 0 } e) return (null, null, e);
        var result = DecisionRules.Score(r.Kind, answers);
        var now = clock.GetUtcNow();
        var a = new OrdAssessment
        {
            PatientId = r.PatientId,
            Kind = r.Kind,
            At = now,
            By = user,
            Answers = JsonSerializer.Serialize(answers, JsonSerializerOptions.Web),
            Score = result.Score,
            Level = result.Level,
            Advice = result.Advice,
        };
        db.Assessments.Add(a);
        OrdAlert? alert = null;
        var s = await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct) ?? new OrdSettings();
        if (result.Alert && s.AlertsOn)
        {
            alert = new OrdAlert { PatientId = r.PatientId, Kind = r.Kind, Level = result.Level, Message = result.Advice, AssessmentId = a.Id, RaisedAt = now };
            db.Alerts.Add(alert);
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RiskAssessed", "OrdAssessment", a.Id.ToString(), patientId: r.PatientId.ToString(), reason: $"{r.Kind} {result.Level} ({result.Score})", ct: ct);
        return (a, alert, []);
    }

    public async Task<IReadOnlyList<OrdAssessment>> AssessmentsAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Assessments.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.At).Take(100).ToListAsync(ct);

    /// <summary>Alerts not yet acknowledged (one patient, or everyone), highest level and oldest first.</summary>
    public async Task<IReadOnlyList<OrdAlert>> OpenAlertsAsync(Guid? patientId, CancellationToken ct = default) =>
        await db.Alerts.AsNoTracking().Where(a => a.AckAt == null && (patientId == null || a.PatientId == patientId))
            .OrderByDescending(a => a.Level).ThenBy(a => a.RaisedAt).Take(500).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> AcknowledgeAsync(Guid id, string? note, string user, CancellationToken ct = default)
    {
        var a = await db.Alerts.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return ["Alert not found."];
        if (a.AckAt is not null) return ["This alert is already acknowledged."];
        if (string.IsNullOrWhiteSpace(note)) return ["Say what was done (or why not)."];
        a.AckAt = clock.GetUtcNow(); a.AckBy = user; a.AckNote = note.Trim().Length > 300 ? note.Trim()[..300] : note.Trim();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "AlertAcknowledged", "OrdAlert", a.Id.ToString(), patientId: a.PatientId.ToString(), reason: a.AckNote, ct: ct);
        return [];
    }

    /// <summary>For each patient, when each kind was last assessed (for the "due" list).</summary>
    public async Task<Dictionary<Guid, Dictionary<AssessmentKind, (DateTimeOffset At, RiskLevel Level)>>> LatestAsync(IReadOnlyCollection<Guid> patientIds, CancellationToken ct = default)
    {
        var rows = await db.Assessments.AsNoTracking().Where(a => patientIds.Contains(a.PatientId))
            .GroupBy(a => new { a.PatientId, a.Kind }).Select(g => g.OrderByDescending(a => a.At).First()).ToListAsync(ct);
        return rows.GroupBy(a => a.PatientId).ToDictionary(g => g.Key, g => g.ToDictionary(a => a.Kind, a => (a.At, a.Level)));
    }
}
