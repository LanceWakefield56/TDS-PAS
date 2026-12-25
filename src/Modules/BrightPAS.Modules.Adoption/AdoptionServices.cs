using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Adoption;

/// <summary>Input to Quiz.QuizQuestion.</summary>
public sealed record QuizChoice(int Value, string Text);
/// <summary>Returned by Quiz.ForPerson.</summary>
public sealed record QuizQuestion(string Text, IReadOnlyList<QuizChoice> Choices);
/// <summary>Returned by Quiz.Mark, AwarenessService.SubmitAsync and others.</summary>
public sealed record QuizResult(int Score, int Total, bool Passed, IReadOnlyList<int> Wrong);

/// <summary>Quiz marking shared by lessons and courses: pass = at least 80% (all of three questions).</summary>
public static class Quiz
{
    public static int PassMark(int total) => (int)Math.Ceiling(total * 0.8);

    /// <summary>Choices in a fixed shuffled order per person, so the right answer isn't always in the same place. Answers are never included.</summary>
    public static IReadOnlyList<QuizQuestion> ForPerson(IReadOnlyList<Question> qs, string seed) =>
        qs.Select((q, i) =>
        {
            var rnd = new Random(BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}|{i}")), 0));
            return new QuizQuestion(q.Text, q.Choices.Select((c, n) => new QuizChoice(n, c)).OrderBy(_ => rnd.Next()).ToList());
        }).ToList();

    public static QuizResult Mark(IReadOnlyList<Question> qs, IReadOnlyList<int>? answers)
    {
        var wrong = new List<int>();
        for (var i = 0; i < qs.Count; i++)
            if (answers is null || i >= answers.Count || answers[i] != qs[i].Answer) wrong.Add(i);
        var score = qs.Count - wrong.Count;
        return new(score, qs.Count, score >= PassMark(qs.Count), wrong);
    }

    public static IReadOnlyList<Question> Parse(string json)
    {
        try { return JsonSerializer.Deserialize<List<Question>>(json, JsonSerializerOptions.Web) ?? []; }
        catch (JsonException) { return []; }
    }

    public static string? Check(IReadOnlyList<Question>? qs)
    {
        if (qs is null || qs.Count == 0) return "Add at least one question.";
        if (qs.Count > 20) return "Up to 20 questions.";
        foreach (var q in qs)
        {
            if (string.IsNullOrWhiteSpace(q.Text) || q.Text.Length > 500) return "Every question needs text (up to 500 characters).";
            if (q.Choices is null || q.Choices.Length is < 2 or > 6 || q.Choices.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > 200)) return $"\"{q.Text}\": give 2 to 6 answers.";
            if (q.Answer < 0 || q.Answer >= q.Choices.Length) return $"\"{q.Text}\": choose which answer is right.";
        }
        return null;
    }
}

/// <summary>Returned by AwarenessService.MyLessonsAsync.</summary>
public sealed record LessonStatus(string Key, string Title, int Minutes, string Summary, DateTimeOffset? Passed, DateTimeOffset? Due, bool Overdue);
/// <summary>Returned by AdoptionLinks.StaffAsync, and passed to AwarenessService.ProgressAsync.</summary>
public sealed record StaffMember(string UserName, string DisplayName, string? Email, IReadOnlyList<string> Roles);
/// <summary>Returned by AwarenessService.ProgressAsync.</summary>
public sealed record StaffProgress(string UserName, string DisplayName, int Done, int Total, int Overdue, DateTimeOffset? Last, int PracticeOpened, int PracticeReported);
/// <summary>Request body for PUT /api/awareness/settings.</summary>
public sealed record AwSettingsEdit(int RefreshMonths, bool AlertsOn, int ViewsPerHour, int ExportsPerHour, int FailedSignInsPerHour);
/// <summary>Request body for POST /api/awareness/reports.</summary>
public sealed record ReportEdit(ReportKind Kind, string? Details, string? PracticeCode);
/// <summary>Returned by AwarenessService.Findings, and passed to AwarenessService.AddAlertsAsync.</summary>
public sealed record AlertFinding(string UserName, string Kind, string Detail, int Count);

/// <summary>
/// Security awareness (0.79.0, ADR 0096): lessons with quizzes refreshed yearly, practice phishing campaigns,
/// "report something suspicious", and unusual-activity alerts. Practice results are for coaching, never blame.
/// </summary>
public sealed class AwarenessService(AwDbContext db, AuditWriter audit, TimeProvider clock)
{
    public async Task<AwSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct) ?? new AwSettings();

    public async Task<string?> SaveSettingsAsync(AwSettingsEdit e, string user, CancellationToken ct = default)
    {
        if (e.RefreshMonths is < 1 or > 36) return "Refresh every 1 to 36 months.";
        if (e.ViewsPerHour is < 10 or > 10000 || e.ExportsPerHour is < 1 or > 1000 || e.FailedSignInsPerHour is < 3 or > 1000) return "Check the alert levels.";
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new AwSettings(); db.Settings.Add(s); }
        (s.RefreshMonths, s.AlertsOn, s.ViewsPerHour, s.ExportsPerHour, s.FailedSignInsPerHour) = (e.RefreshMonths, e.AlertsOn, e.ViewsPerHour, e.ExportsPerHour, e.FailedSignInsPerHour);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "AwarenessSettings", "1", ct: ct);
        return null;
    }

    // ----- Lessons -----

    public async Task<IReadOnlyList<LessonStatus>> MyLessonsAsync(string user, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var passed = await db.Completions.AsNoTracking().Where(c => c.UserName == user && c.Passed)
            .GroupBy(c => c.LessonKey).Select(g => new { g.Key, At = g.Max(x => x.At) }).ToListAsync(ct);
        var now = clock.GetUtcNow();
        return AwarenessContent.Lessons.Select(l =>
        {
            var at = passed.FirstOrDefault(p => p.Key == l.Key)?.At;
            var due = at?.AddMonths(s.RefreshMonths);
            return new LessonStatus(l.Key, l.Title, l.Minutes, l.Summary, at, due, at is null || due <= now);
        }).ToList();
    }

    public async Task<(QuizResult? Result, string? Error)> SubmitAsync(string user, string lessonKey, IReadOnlyList<int>? answers, CancellationToken ct = default)
    {
        if (AwarenessContent.Find(lessonKey) is not { } lesson) return (null, "Lesson not found.");
        var r = Quiz.Mark(lesson.Questions, answers);
        db.Completions.Add(new AwCompletion { UserName = user, LessonKey = lesson.Key, Score = r.Score, Total = r.Total, Passed = r.Passed, At = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        return (r, null);
    }

    public async Task<IReadOnlyList<StaffProgress>> ProgressAsync(IReadOnlyList<StaffMember> staff, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        var cutoff = now.AddMonths(-s.RefreshMonths);
        var done = await db.Completions.AsNoTracking().Where(c => c.Passed && c.At > cutoff)
            .GroupBy(c => new { c.UserName, c.LessonKey }).Select(g => new { g.Key.UserName, At = g.Max(x => x.At) }).ToListAsync(ct);
        var targets = await db.Targets.AsNoTracking().Where(t => t.SentAt != null).Select(t => new { t.UserName, t.OpenedAt, t.ReportedAt }).ToListAsync(ct);
        var total = AwarenessContent.Lessons.Count;
        return staff.Select(p =>
        {
            var mine = done.Where(d => string.Equals(d.UserName, p.UserName, StringComparison.OrdinalIgnoreCase)).ToList();
            var t = targets.Where(x => string.Equals(x.UserName, p.UserName, StringComparison.OrdinalIgnoreCase)).ToList();
            return new StaffProgress(p.UserName, p.DisplayName, mine.Count, total, total - mine.Count, mine.Count == 0 ? null : mine.Max(x => x.At),
                t.Count(x => x.OpenedAt != null), t.Count(x => x.ReportedAt != null));
        }).OrderByDescending(x => x.Overdue).ThenBy(x => x.DisplayName, StringComparer.Ordinal).ToList();
    }

    // ----- Practice phishing -----

    private static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    private static string NewCode() => "PR-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(3));

    public async Task<(AwCampaign? Campaign, string? Error)> CreateCampaignAsync(string? name, string? template, string audience, IReadOnlyList<StaffMember> targets, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 200) return (null, "Give the practice a name.");
        if (AwarenessContent.Template(template ?? "") is null) return (null, "Choose a practice email.");
        if (targets.Count == 0) return (null, "Nobody to send to.");
        if (targets.Count > 5000) return (null, "Up to 5,000 people at a time.");
        var c = new AwCampaign { Name = name.Trim(), Template = template!, Audience = audience.Length > 100 ? audience[..100] : audience, CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        foreach (var t in targets.DistinctBy(x => x.UserName.ToLowerInvariant()))
            c.Targets.Add(new AwTarget { CampaignId = c.Id, UserName = t.UserName, Email = t.Email, Token = Token(), Code = NewCode() });
        db.Campaigns.Add(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PracticePhishing", c.Id.ToString(), reason: $"{c.Targets.Count} people, {c.Template}", ct: ct);
        return (c, null);
    }

    public Task<List<AwCampaign>> CampaignsAsync(CancellationToken ct = default) =>
        db.Campaigns.AsNoTracking().Include(c => c.Targets).OrderByDescending(c => c.CreatedAt).Take(50).ToListAsync(ct);

    public Task<AwCampaign?> CampaignAsync(Guid id, CancellationToken ct = default) =>
        db.Campaigns.Include(c => c.Targets).SingleOrDefaultAsync(c => c.Id == id, ct);

    /// <summary>The email each person receives (the web layer sends it, or it is downloaded for IT's own mail tool).</summary>
    public static (string Subject, string Body) Message(AwCampaign c, AwTarget t, string baseUrl)
    {
        var tpl = AwarenessContent.Template(c.Template)!;
        var link = $"{baseUrl.TrimEnd('/')}/practice/{t.Token}";
        return (tpl.Subject, tpl.Body.Replace("{link}", link, StringComparison.Ordinal).Replace("{code}", t.Code, StringComparison.Ordinal));
    }

    public async Task MarkSentAsync(Guid campaignId, IReadOnlyCollection<Guid> targetIds, string user, CancellationToken ct = default)
    {
        var c = await db.Campaigns.Include(x => x.Targets).SingleAsync(x => x.Id == campaignId, ct);
        var now = clock.GetUtcNow();
        foreach (var t in c.Targets.Where(t => targetIds.Contains(t.Id))) t.SentAt ??= now;
        c.Status = CampaignStatus.Sent;
        c.SentAt ??= now;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Send", "PracticePhishing", c.Id.ToString(), reason: $"{targetIds.Count} sent", ct: ct);
    }

    public async Task<string?> CloseCampaignAsync(Guid id, string user, CancellationToken ct = default)
    {
        var c = await db.Campaigns.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Not found.";
        c.Status = CampaignStatus.Closed;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Close", "PracticePhishing", id.ToString(), ct: ct);
        return null;
    }

    /// <summary>Someone opened a practice link: record it (once) and return what to look out for. Works only while the practice is running.</summary>
    public async Task<PracticeTemplate?> OpenedAsync(string token, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 40) return null;
        var t = await db.Targets.SingleOrDefaultAsync(x => x.Token == token, ct);
        if (t is null) return null;
        var c = await db.Campaigns.AsNoTracking().SingleAsync(x => x.Id == t.CampaignId, ct);
        if (c.Status != CampaignStatus.Sent) return null;
        // Only the person it was sent to counts (a forwarded link teaches but isn't scored).
        if (string.Equals(t.UserName, user, StringComparison.OrdinalIgnoreCase) && t.OpenedAt is null) { t.OpenedAt = clock.GetUtcNow(); await db.SaveChangesAsync(ct); }
        return AwarenessContent.Template(c.Template);
    }

    // ----- Report something suspicious -----

    public async Task<(AwReport? Report, string? Error)> ReportAsync(ReportEdit e, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(e.Kind)) return (null, "Choose what it was.");
        var details = e.Details?.Trim() ?? "";
        var code = e.PracticeCode?.Trim().ToUpperInvariant();
        if (details.Length == 0 && string.IsNullOrEmpty(code)) return (null, "Say briefly what happened.");
        if (details.Length > 4000) return (null, "Keep it under 4,000 characters.");
        var r = new AwReport { Kind = e.Kind, Details = details, PracticeCode = string.IsNullOrEmpty(code) ? null : code[..Math.Min(code.Length, 12)], ReportedBy = user, At = clock.GetUtcNow() };
        if (r.PracticeCode is { } pc && await db.Targets.SingleOrDefaultAsync(t => t.Code == pc, ct) is { } t)
        {
            r.IsPractice = true;
            r.Status = ReportStatus.Closed;
            r.Outcome = "Practice email – well spotted.";
            if (string.Equals(t.UserName, user, StringComparison.OrdinalIgnoreCase)) t.ReportedAt ??= r.At;
        }
        db.Reports.Add(r);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Report", "SuspiciousActivity", r.Id.ToString(), reason: r.Kind.ToString(), ct: ct);
        return (r, null);
    }

    public Task<List<AwReport>> ReportsAsync(bool openOnly, CancellationToken ct = default) =>
        db.Reports.AsNoTracking().Where(r => !openOnly || r.Status != ReportStatus.Closed).OrderByDescending(r => r.At).Take(200).ToListAsync(ct);

    public async Task LinkTicketAsync(Guid id, string ticket, CancellationToken ct = default)
    {
        var r = await db.Reports.SingleAsync(x => x.Id == id, ct);
        r.TicketNumber = ticket;
        await db.SaveChangesAsync(ct);
    }

    public async Task<string?> CheckReportAsync(Guid id, ReportStatus status, string? outcome, string? ticket, string user, CancellationToken ct = default)
    {
        var r = await db.Reports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Not found.";
        if (status == ReportStatus.New) return "Choose checked or closed.";
        if (outcome?.Length > 1000) return "Keep the outcome under 1,000 characters.";
        r.Status = status; r.Outcome = outcome?.Trim(); r.CheckedBy = user;
        if (ticket is not null) r.TicketNumber = ticket;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SuspiciousActivity", id.ToString(), reason: status.ToString(), ct: ct);
        return null;
    }

    // ----- Unusual activity -----

    /// <summary>Adds findings as alerts, unless the same person already has an open alert of that kind from the last 24 hours.</summary>
    public async Task<int> AddAlertsAsync(IReadOnlyList<AlertFinding> findings, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var since = now.AddHours(-24);
        var open = await db.Alerts.Where(a => a.Status == AlertStatus.Open && a.At > since).Select(a => new { a.UserName, a.Kind }).ToListAsync(ct);
        var added = 0;
        foreach (var f in findings.Where(f => !open.Any(o => string.Equals(o.UserName, f.UserName, StringComparison.OrdinalIgnoreCase) && o.Kind == f.Kind)))
        {
            db.Alerts.Add(new AwAlert { UserName = f.UserName, Kind = f.Kind, Detail = f.Detail.Length > 500 ? f.Detail[..500] : f.Detail, Count = f.Count, At = now });
            added++;
        }
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new AwSettings(); db.Settings.Add(s); }
        s.LastScan = now;
        await db.SaveChangesAsync(ct);
        return added;
    }

    public Task<List<AwAlert>> AlertsAsync(bool openOnly, CancellationToken ct = default) =>
        db.Alerts.AsNoTracking().Where(a => !openOnly || a.Status == AlertStatus.Open).OrderByDescending(a => a.At).Take(200).ToListAsync(ct);

    public async Task<string?> CloseAlertAsync(Guid id, string? note, string user, CancellationToken ct = default)
    {
        var a = await db.Alerts.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return "Not found.";
        if (string.IsNullOrWhiteSpace(note) || note.Length > 1000) return "Say what you found (up to 1,000 characters).";
        a.Status = AlertStatus.Closed; a.ClosedBy = user; a.Note = note.Trim();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Close", "UnusualActivityAlert", id.ToString(), ct: ct);
        return null;
    }

    /// <summary>Finds unusual activity from counts per person in the last hour (pure).</summary>
    public static IReadOnlyList<AlertFinding> Findings(AwSettings s, IReadOnlyDictionary<string, int> views, IReadOnlyDictionary<string, int> exports, IReadOnlyDictionary<string, int> failedSignIns)
    {
        var list = new List<AlertFinding>();
        foreach (var (u, n) in views.Where(x => x.Value > s.ViewsPerHour)) list.Add(new(u, "Many records opened", $"{n} patient records opened in an hour (alert level {s.ViewsPerHour}).", n));
        foreach (var (u, n) in exports.Where(x => x.Value > s.ExportsPerHour)) list.Add(new(u, "Many downloads", $"{n} exports or downloads in an hour (alert level {s.ExportsPerHour}).", n));
        foreach (var (u, n) in failedSignIns.Where(x => x.Value > s.FailedSignInsPerHour)) list.Add(new(u, "Many failed sign-ins", $"{n} failed sign-ins in an hour (alert level {s.FailedSignInsPerHour}) – someone may be guessing this password.", n));
        return list;
    }
}

/// <summary>Request body for POST /api/training/admin/courses.</summary>
public sealed record CourseEdit(Guid? Id, string? Code, string? Title, string? Summary, string? Body, IReadOnlyList<Question>? Questions, string? Roles, int RefreshMonths, bool Active);
/// <summary>Returned by TrainingService.MineAsync, and passed to TrainingSuiteService.PathAsync.</summary>
public sealed record CourseStatus(Guid Id, string Code, string Title, string Summary, int RefreshMonths, DateTimeOffset? Passed, DateTimeOffset? Due, bool Overdue);

/// <summary>Staff training (0.79.0, ADR 0096): courses with quizzes, required by role and refreshed on a schedule.</summary>
public sealed class TrainingService(LmsDbContext db, AuditWriter audit, TimeProvider clock)
{
    public static bool AppliesTo(Course c, IReadOnlyList<string> roles) =>
        string.IsNullOrWhiteSpace(c.Roles) || c.Roles.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Any(r => roles.Contains(r, StringComparer.OrdinalIgnoreCase));

    public Task<List<Course>> CoursesAsync(bool activeOnly, CancellationToken ct = default) =>
        db.Courses.AsNoTracking().Where(c => !activeOnly || c.Active).OrderBy(c => c.Title).ToListAsync(ct);

    public Task<Course?> CourseAsync(Guid id, CancellationToken ct = default) => db.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<string>> SaveAsync(CourseEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = e.Code?.Trim().ToUpperInvariant() ?? "";
        if (code.Length is 0 or > 20 || !code.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '-')) errors.Add("Code: up to 20 letters, digits or dashes.");
        if (string.IsNullOrWhiteSpace(e.Title) || e.Title.Length > 200) errors.Add("Give the course a title (up to 200 characters).");
        if ((e.Summary?.Length ?? 0) > 500) errors.Add("Summary: up to 500 characters.");
        if (string.IsNullOrWhiteSpace(e.Body) || e.Body.Length > 20000) errors.Add("Write the course text (up to 20,000 characters).");
        if (Quiz.Check(e.Questions) is { } q) errors.Add(q);
        if (e.RefreshMonths is < 0 or > 60) errors.Add("Refresh: 0 (once) to 60 months.");
        if ((e.Roles?.Length ?? 0) > 1000) errors.Add("Too many roles.");
        if (errors.Count > 0) return errors;
        if (await db.Courses.AnyAsync(c => c.Code == code && c.Id != (e.Id ?? Guid.Empty), ct)) return [$"Code {code} is already used."];
        var c = e.Id is { } id ? await db.Courses.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (e.Id is not null && c is null) return ["Course not found."];
        if (c is null) { c = new Course(); db.Courses.Add(c); }
        c.Code = code; c.Title = e.Title!.Trim(); c.Summary = e.Summary?.Trim() ?? ""; c.Body = e.Body!.Trim(); c.QuestionsJson = JsonSerializer.Serialize(e.Questions, JsonSerializerOptions.Web);
        c.Roles = string.Join(", ", (e.Roles ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)); c.RefreshMonths = e.RefreshMonths; c.Active = e.Active;
        c.UpdatedAt = clock.GetUtcNow(); c.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "Course", c.Id.ToString(), ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<CourseStatus>> MineAsync(string user, IReadOnlyList<string> roles, CancellationToken ct = default)
    {
        var courses = (await CoursesAsync(true, ct)).Where(c => AppliesTo(c, roles)).ToList();
        var passed = await db.Completions.AsNoTracking().Where(x => x.UserName == user && x.Passed).GroupBy(x => x.CourseId).Select(g => new { g.Key, At = g.Max(x => x.At) }).ToListAsync(ct);
        var now = clock.GetUtcNow();
        return courses.Select(c =>
        {
            var at = passed.FirstOrDefault(p => p.Key == c.Id)?.At;
            DateTimeOffset? due = at is null ? null : c.RefreshMonths == 0 ? null : at.Value.AddMonths(c.RefreshMonths);
            return new CourseStatus(c.Id, c.Code, c.Title, c.Summary, c.RefreshMonths, at, due, at is null || due <= now);
        }).ToList();
    }

    public async Task<(QuizResult? Result, string? Error)> SubmitAsync(Guid courseId, string user, IReadOnlyList<int>? answers, CancellationToken ct = default)
    {
        var c = await CourseAsync(courseId, ct);
        if (c is not { Active: true }) return (null, "Course not found.");
        var r = Quiz.Mark(Quiz.Parse(c.QuestionsJson), answers);
        db.Completions.Add(new CourseCompletion { CourseId = c.Id, UserName = user, Score = r.Score, Total = r.Total, Passed = r.Passed, At = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        return (r, null);
    }

    /// <summary>Who has done what: one row per person, with how many required courses are overdue.</summary>
    public async Task<IReadOnlyList<object>> MatrixAsync(IReadOnlyList<StaffMember> staff, CancellationToken ct = default)
    {
        var courses = await CoursesAsync(true, ct);
        var passed = await db.Completions.AsNoTracking().Where(x => x.Passed).GroupBy(x => new { x.UserName, x.CourseId }).Select(g => new { g.Key.UserName, g.Key.CourseId, At = g.Max(x => x.At) }).ToListAsync(ct);
        var now = clock.GetUtcNow();
        return staff.Select(p =>
        {
            var mine = courses.Where(c => AppliesTo(c, p.Roles)).Select(c =>
            {
                var at = passed.FirstOrDefault(x => string.Equals(x.UserName, p.UserName, StringComparison.OrdinalIgnoreCase) && x.CourseId == c.Id)?.At;
                var overdue = at is null || (c.RefreshMonths > 0 && at.Value.AddMonths(c.RefreshMonths) <= now);
                return new { c.Code, at, overdue };
            }).ToList();
            return (object)new { p.UserName, p.DisplayName, required = mine.Count, done = mine.Count(x => !x.overdue), overdue = mine.Where(x => x.overdue).Select(x => x.Code).ToList() };
        }).ToList();
    }

    /// <summary>Starter courses – check and adapt them to the hospital's own policies.</summary>
    public async Task<int> StarterAsync(string user, CancellationToken ct = default)
    {
        var added = 0;
        foreach (var e in Starter)
        {
            if (await db.Courses.AnyAsync(c => c.Code == e.Code, ct)) continue;
            if ((await SaveAsync(e, user, ct)).Count == 0) added++;
        }
        return added;
    }

    public static readonly IReadOnlyList<CourseEdit> Starter =
    [
        new(null, "BP-BASICS", "Using BrightPAS safely", "Signing in, finding patients and the rules every user follows.",
            "Sign in only as yourself. Your password and six-digit code are yours alone; everything you do is recorded against your name.\n\nOpen only the records you need for your work. Every record you open is logged and checked, and looking up friends, family, colleagues or yourself is a privacy breach.\n\nUse the search by name and date of birth, or NHI, and check you have the right patient (two identifiers) before you record anything.\n\nWhen you step away, lock the screen (Windows key + L). BrightPAS also signs you out after a quiet period.\n\nIf something looks wrong – a strange screen, an error, or someone else's name in the corner – stop and raise it with the helpdesk.",
            [new("Before recording anything, how many things do you check to be sure it's the right patient?", ["One", "Two identifiers (for example name and date of birth)", "None – the screen is always right"], 1),
             new("May you look at a friend's record if they ask you to?", ["Yes, if they ask", "No – only records you need for your work"], 1),
             new("Your colleague's sign-in is locked. Can they use yours?", ["Yes", "No"], 1)], "", 0, true),
        new(null, "PRIVACY", "Patient privacy", "Health information privacy in everyday work.",
            "Health information is collected for a purpose: to care for the patient and run the service. Use it only for that purpose.\n\nTell only the people who need to know, and check who is asking before giving out information by phone.\n\nNever discuss patients in public places, on social media or with people who are not involved in their care.\n\nPrinted lists and labels go in the secure shredding bin. Exports from BrightPAS are password-protected; send the password separately.\n\nIf information goes to the wrong person or place, tell your manager and the privacy officer straight away – early action limits the harm.",
            [new("A caller says they're a patient's daughter and asks when the operation is. What do you do?", ["Tell her – family can know", "Follow the check-the-caller process before saying anything"], 1),
             new("You emailed a patient letter to the wrong address. What now?", ["Nothing – it's done", "Tell your manager and the privacy officer straight away"], 1),
             new("Where do printed patient lists go after use?", ["Recycling", "Secure shredding"], 1)], "", 24, true),
        new(null, "DOWNTIME", "When BrightPAS is down", "What to do during a planned or unplanned outage.",
            "During planned maintenance BrightPAS may be read-only; you can see lists but not change them. A banner tells you.\n\nFor an unplanned outage, use the printed downtime pack for your area: today's lists, patient labels and paper forms.\n\nWrite clearly on paper forms, with the time and your name. Keep them together for entering into BrightPAS afterwards.\n\nWhen BrightPAS is back, enter the paper records in time order and tick each one as entered. Your manager checks nothing was missed.\n\nIf screens show a ransom message or files look scrambled: unplug the network cable, leave the computer on, and call IT.",
            [new("BrightPAS is down unexpectedly. What do you use?", ["Wait until it comes back", "The printed downtime pack for your area"], 1),
             new("After downtime, how are paper records entered?", ["In any order", "In time order, ticked as entered"], 1),
             new("A computer shows a ransom message. First step?", ["Restart it", "Unplug the network cable, leave it on, call IT"], 1)], "", 12, true),
    ];
}

/// <summary>Request body for POST /api/helpdesk/tickets.</summary>
public sealed record TicketEdit(string? Subject, string? Details, TicketCategory Category, TicketPriority Priority, string? SupportInfo);
/// <summary>Request body for PUT /api/helpdesk/tickets/{id:guid}.</summary>
public sealed record TicketUpdate(TicketStatus Status, TicketPriority Priority, string? AssignedTo, string? Resolution);

/// <summary>Helpdesk (0.79.0, ADR 0096): tickets with response times by priority; staff see their own, support sees all.</summary>
public sealed class HelpdeskService(HdDbContext db, AuditWriter audit, TimeProvider clock)
{
    public static TimeSpan Target(TicketPriority p) => p switch
    {
        TicketPriority.Urgent => TimeSpan.FromHours(2),
        TicketPriority.High => TimeSpan.FromHours(8),
        TicketPriority.Normal => TimeSpan.FromHours(24),
        _ => TimeSpan.FromHours(72),
    };

    public async Task<(Ticket? Ticket, string? Error)> RaiseAsync(TicketEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Subject) || e.Subject.Length > 200) return (null, "Give a short subject (up to 200 characters).");
        if ((e.Details?.Length ?? 0) > 4000) return (null, "Details: up to 4,000 characters.");
        if (!Enum.IsDefined(e.Category) || !Enum.IsDefined(e.Priority)) return (null, "Choose a category and priority.");
        var now = clock.GetUtcNow();
        var priority = e.Category == TicketCategory.Security && e.Priority < TicketPriority.High ? TicketPriority.High : e.Priority;
        var t = new Ticket
        {
            Subject = e.Subject.Trim(),
            Details = e.Details?.Trim() ?? "",
            Category = e.Category,
            Priority = priority,
            RaisedBy = user,
            CreatedAt = now,
            DueAt = now + Target(priority),
            SupportInfo = e.SupportInfo is { Length: > 0 } si ? si[..Math.Min(si.Length, 500)] : null,
        };
        for (var attempt = 1; ; attempt++)
        {
            t.Number = $"HD-{await db.Tickets.CountAsync(ct) + attempt:000000}";
            db.Tickets.Add(t);
            try { await db.SaveChangesAsync(ct); break; }
            catch (DbUpdateException) when (attempt < 5) { db.Entry(t).State = EntityState.Detached; }
        }
        await audit.WriteAsync(user, "Create", "Ticket", t.Number, ct: ct);
        return (t, null);
    }

    public Task<List<Ticket>> ListAsync(string? mine, bool openOnly, CancellationToken ct = default) =>
        db.Tickets.AsNoTracking().Where(t => mine == null || t.RaisedBy == mine).Where(t => !openOnly || (t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed))
            .OrderBy(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed).ThenBy(t => t.DueAt).Take(300).ToListAsync(ct);

    public Task<Ticket?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Tickets.AsNoTracking().Include(t => t.Notes.OrderBy(n => n.At)).SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<string?> UpdateAsync(Guid id, TicketUpdate u, string user, CancellationToken ct = default)
    {
        var t = await db.Tickets.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "Ticket not found.";
        if (!Enum.IsDefined(u.Status) || !Enum.IsDefined(u.Priority)) return "Choose a status and priority.";
        if (u.Status is TicketStatus.Resolved && string.IsNullOrWhiteSpace(u.Resolution ?? t.Resolution)) return "Say how it was resolved.";
        if ((u.Resolution?.Length ?? 0) > 2000 || (u.AssignedTo?.Length ?? 0) > 100) return "Too long.";
        if (u.Priority != t.Priority) t.DueAt = t.CreatedAt + Target(u.Priority);
        t.Priority = u.Priority;
        t.AssignedTo = string.IsNullOrWhiteSpace(u.AssignedTo) ? null : u.AssignedTo.Trim();
        if (u.Resolution is not null) t.Resolution = u.Resolution.Trim();
        if (u.Status is TicketStatus.Resolved or TicketStatus.Closed) t.ResolvedAt ??= clock.GetUtcNow(); else t.ResolvedAt = null;
        t.Status = u.Status;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "Ticket", t.Number, reason: t.Status.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> NoteAsync(Guid id, string? text, bool @internal, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 4000) return "Write a note (up to 4,000 characters).";
        var t = await db.Tickets.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "Ticket not found.";
        db.Notes.Add(new TicketNote { TicketId = id, By = user, At = clock.GetUtcNow(), Text = text.Trim(), Internal = @internal });
        // A reply from the person who raised it re-opens a ticket waiting on them.
        if (string.Equals(t.RaisedBy, user, StringComparison.OrdinalIgnoreCase) && t.Status == TicketStatus.Waiting) t.Status = TicketStatus.InProgress;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<object> SummaryAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var open = await db.Tickets.AsNoTracking().Where(t => t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed).Select(t => new { t.Priority, t.DueAt, t.Category }).ToListAsync(ct);
        var since = now.AddDays(-30);
        var done = await db.Tickets.AsNoTracking().Where(t => t.ResolvedAt != null && t.ResolvedAt > since).Select(t => new { t.ResolvedAt, t.DueAt }).ToListAsync(ct);
        return new
        {
            open = open.Count,
            late = open.Count(t => t.DueAt < now),
            urgent = open.Count(t => t.Priority >= TicketPriority.High),
            security = open.Count(t => t.Category == TicketCategory.Security),
            resolved30 = done.Count,
            onTime30 = done.Count == 0 ? 100 : (int)Math.Round(100.0 * done.Count(d => d.ResolvedAt <= d.DueAt) / done.Count),
        };
    }
}
