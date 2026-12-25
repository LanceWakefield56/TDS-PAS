using BrightPAS.Core;
using BrightPAS.Core.Audit;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Adoption;

// ---------- Training suite (0.80.0, ADR 0097) ----------
// In-screen tutorials (guided, watch-me demo, practice), learning paths by role, ability tests
// (hands-on tasks done on the real screens + a quiz), certificates and a manager view.
// Tutorials only ever open screens and windows: they never press Save, Send or Book.

/// <summary>One step: the screen to be on, the thing to point at (CSS selector + optional visible text), what to say, and what the trainee does.</summary>
/// <param name="Act">look (press Next), click (click the highlighted thing) or type (type in the highlighted box).</param>
/// <param name="Example">What the watch-me demo types; {practiceNhi} = the practice patient's NHI.</param>
/// <param name="Optional">Skipped when the thing isn't on screen (for example a module that isn't licensed).</param>
public sealed record TutorialStep(string? Route, string Sel, string? Text, string Say, string Act = "look", string? Example = null, bool Optional = false);

/// <summary>One tutorial: its steps, who it is for and its test tasks.</summary>
/// <param name="Module">Licence the tutorial needs; empty = base system.</param>
/// <param name="Roles">Roles it is meant for; empty = everyone.</param>
public sealed record TutorialDef(string Key, string Title, string Summary, string Module, string[] Roles, int Minutes, IReadOnlyList<TutorialStep> Steps);

/// <summary>Hands-on tasks (tutorials done in test mode, with no hints) plus a quiz.</summary>
public sealed record AbilityTestDef(string Key, string Title, string Summary, string[] Roles, int PassPercent, string[] Tasks, IReadOnlyList<Question> Questions);

/// <summary>Returned by TrainingCatalogue.PathFor.</summary>
public sealed record PathItem(string Kind, string Key, string Title);

/// <summary>The built-in tutorials, their steps and the ability tests, by role.</summary>
public static class TrainingCatalogue
{
    public const string Reception = "Reception / Booking", Nurse = "Nurse", Admin = "System Administrator", Anaesthetist = "Anaesthetist", Surgeon = "Surgeon / Endoscopist";
    static readonly string[] Clinical = [Reception, Nurse, Anaesthetist, Surgeon];

    public static readonly IReadOnlyList<TutorialDef> Tutorials =
    [
        new("getting-around", "Getting around BrightPAS", "The menu, Go to… (Ctrl+K), screen headings and signing out.", "", [], 3,
        [
            new("/", "#mainnav", null, "This is the main menu. You only see what your role allows – anything else is hidden."),
            new(null, ".top-tools button", "Go to", "Click Go to… (or press Ctrl+K) to jump to any screen by typing its name.", "click"),
            new(null, ".palette-input", null, "Type the word training.", "type", "training"),
            new(null, "#goto-list li", null, "Click the screen you want (or press Enter).", "click"),
            new(null, ".page-head h1, main h1", null, "Every screen starts with its name and a short line on what it is for."),
            new(null, ".report-btn", null, "Something odd – a strange email, link or phone call? Press this to report it. Reporting is always the right thing to do.", Optional: true),
            new(null, ".user button", "Sign out", "When you leave, sign out or lock the screen (Windows key + L). Everything you do is recorded under your name."),
        ]),
        new("find-patient", "Find a patient", "Search by NHI, record number or name, and check two identifiers.", "", Clinical, 3,
        [
            new("/patients", "main h1", null, "This is Find a patient. Search before you register anyone, so nobody gets two records."),
            new(null, "main form input", null, "Type the patient's NHI (or record number, or Family, Given name).", "type", "{practiceNhi}"),
            new(null, "main form button", "Search", "Press Search.", "click"),
            new(null, "table.results tbody tr", null, "Click the patient in the results to open their record.", "click"),
            new(null, "main h1", null, "Before you record anything, check two identifiers – name and date of birth, or NHI – with the patient."),
        ]),
        new("lab-request", "Ask for blood tests", "Start a lab request: patient, laboratory, tests, urgent or fasting.", "labrequests", Clinical, 3,
        [
            new("/labrequests", "main h1", null, "Lab requests: blood tests and other samples to any laboratory, with a barcoded form and tube labels."),
            new(null, "main button", "New lab request", "Press New lab request.", "click"),
            new(null, "dialog[open]", null, "Choose the patient, the laboratory and the tests. Tick urgent or fasting if needed. Copies of results can go to the GP."),
            new(null, "dialog[open] .modal-close", null, "In real work you would press Save, then print the form and tube labels. For now, close the window.", "click"),
        ]),
        new("clinic-day", "Clinic day and follow-ups", "See today's clinics and who is due a follow-up.", "outpatients", [Reception, Nurse], 2,
        [
            new("/outpatients", "main [role=tab]", "Clinic day", "Clinic day shows each clinic and its appointments.", "click"),
            new(null, "main [role=tab]", "Follow-ups due", "Follow-ups due lists patients who need another appointment.", "click"),
            new(null, "main h1", null, "Book follow-ups from here, or offer short-notice times from the Booking screen."),
        ]),
        new("short-notice", "Fill cancelled times", "Use the short-notice list to offer cancelled clinic and theatre times.", "selfbook", [Reception], 3,
        [
            new("/booking", "main [role=tab]", "Short-notice list", "The short-notice list: patients who can come at short notice.", "click"),
            new(null, "main h2", "Cancelled times", "Cancelled times in the next 7 days show here, with the patients who fit them."),
            new(null, "main button", "Add to short-notice list", "Press Add to short-notice list.", "click"),
            new(null, "dialog[open] .modal-close", null, "In real work you would choose the patient and how much notice they need, then Add. For now, close the window.", "click"),
        ]),
        new("bed-board", "The bed board", "See every ward and bed, and ask for a bed.", "beds", [Nurse], 2,
        [
            new("/beds", "main [role=tab]", "Bed board", "The bed board shows every ward and bed and who is in it.", "click"),
            new(null, "main button", "Ask for a bed", "Press Ask for a bed.", "click"),
            new(null, "dialog[open] .modal-close", null, "In real work you would choose the patient, ward type and urgency, then save. For now, close the window.", "click"),
        ]),
        new("ed-board", "The emergency department board", "Book in a patient and see triage and waiting times.", "ed", [Nurse], 2,
        [
            new("/ed", "main [role=tab]", "Board", "The board lists everyone in the department with triage category and waiting time.", "click"),
            new(null, "main button", "Book in a patient", "Press Book in a patient.", "click"),
            new(null, "dialog[open] .modal-close", null, "In real work you would find or register the patient and record why they came. For now, close the window.", "click"),
        ]),
        new("report-suspicious", "Report something suspicious", "How to report an odd email, link, phone call or screen.", "awareness", [], 2,
        [
            new("/training", ".report-btn", null, "This button is at the top of every screen. Press it.", "click"),
            new(null, "dialog[open]", null, "Say what happened – an email, a link, a phone call, a USB stick or something on screen. Don't forward the suspicious email."),
            new(null, "dialog[open] .modal-close", null, "In real life you would press Send. For now, close the window.", "click"),
        ]),
        new("my-training", "Your training", "Your learning path, tutorials, ability tests and certificates.", "training", [], 2,
        [
            new("/training", "main [role=tab]", "My learning path", "Your learning path lists what your role needs, in order.", "click"),
            new(null, "main [role=tab]", "Tutorials", "Tutorials: Show me (a demo), Guide me (you do it with hints) or Practice.", "click"),
            new(null, "main [role=tab]", "Ability tests", "Ability tests: do tasks on the real screens, then a short quiz. Pass to earn a certificate.", "click"),
        ]),
        new("admin-users", "Staff accounts", "Add a user, set roles, help someone who is locked out.", "", [Admin], 3,
        [
            new("/admin/users", "main h1", null, "User accounts: one per person, never shared. Leavers are deactivated, not deleted."),
            new(null, "main button", "Add a user", "Press Add a user.", "click"),
            new(null, "main form", null, "Give the name, sign-in and roles. In real work you would press Create account. Press Cancel now.", "look"),
            new(null, "main form button", "Cancel", "Press Cancel.", "click"),
        ]),
    ];

    public static readonly IReadOnlyList<AbilityTestDef> Tests =
    [
        new("BASICS", "BrightPAS basics", "Get around, report something suspicious and use your training page.", [], 80, ["getting-around", "report-suspicious", "my-training"],
        [
            new("How do you jump straight to a screen?", ["Go to… (Ctrl+K) and type its name", "Restart the computer", "Ask a colleague to sign in"], 0),
            new("You get an odd email asking you to sign in again. What do you do?", ["Sign in from the link", "Press Report something suspicious", "Forward it to everyone"], 1),
            new("You are leaving your desk. What do you do?", ["Nothing", "Sign out or lock the screen (Windows key + L)"], 1),
            new("Where do you see the training your role needs?", ["My learning path on the Training screen", "Nowhere"], 0),
        ]),
        new("FRONT-DESK", "Front desk", "Find patients, clinics, short-notice times and lab requests.", [Reception], 80, ["find-patient", "clinic-day", "short-notice", "lab-request"],
        [
            new("Before registering a new patient you…", ["Search first, so nobody gets two records", "Register straight away"], 0),
            new("How many identifiers do you check before recording anything?", ["One", "Two (for example name and date of birth)"], 1),
            new("A clinic time is cancelled tomorrow. Where do you find someone to fill it?", ["The short-notice list", "The bed board"], 0),
            new("Who decides which tests a patient needs?", ["The clinician", "BrightPAS"], 0),
        ]),
        new("WARD-NURSE", "Ward and ED nursing", "Find patients, lab requests, the bed board and the ED board.", [Nurse], 80, ["find-patient", "lab-request", "bed-board", "ed-board"],
        [
            new("How many identifiers do you check before giving care or recording?", ["One", "Two (for example name and date of birth)"], 1),
            new("Bloods are needed before 9 am fasting. What do you tick on the lab request?", ["Fasting (and urgent if needed)", "Nothing"], 0),
            new("Who decides who gets the bed?", ["BrightPAS", "The bed manager – BrightPAS shows the beds"], 1),
            new("Where do you see ED triage categories and waiting times?", ["The ED board", "The invoices screen"], 0),
        ]),
        new("ADMIN", "System administration basics", "Staff accounts and getting around.", [Admin], 80, ["admin-users", "getting-around"],
        [
            new("A staff member leaves. What do you do with their account?", ["Delete it", "Deactivate it, so the audit log keeps their name"], 1),
            new("Can two people share one account?", ["Yes", "No – one account per person"], 1),
            new("Someone has lost their phone with the authenticator app. You…", ["Give them your code", "Follow the reset steps on User accounts after checking who they are"], 1),
        ]),
    ];

    /// <summary>Learning path for a set of roles: everyone's items first, then each role's, no repeats.</summary>
    public static IReadOnlyList<PathItem> PathFor(IReadOnlyList<string> roles, Func<string, bool> licensed)
    {
        var items = new List<PathItem>
        {
            new("demo", "getting-around", "Watch: getting around BrightPAS"),
            new("tutorial", "getting-around", "Do it yourself: getting around"),
            new("tutorial", "my-training", "Your training"),
            new("tutorial", "report-suspicious", "Report something suspicious"),
            new("course", "BP-BASICS", "Course: using BrightPAS safely"),
            new("course", "PRIVACY", "Course: patient privacy"),
            new("test", "BASICS", "Ability test: BrightPAS basics"),
        };
        foreach (var t in Tutorials.Where(t => t.Roles.Length > 0 && t.Roles.Any(r => roles.Contains(r, StringComparer.OrdinalIgnoreCase))))
            items.Add(new("tutorial", t.Key, t.Title));
        foreach (var t in Tests.Where(t => t.Roles.Length > 0 && t.Roles.Any(r => roles.Contains(r, StringComparer.OrdinalIgnoreCase))))
            items.Add(new("test", t.Key, "Ability test: " + t.Title));
        return items.Where(i => i.Kind is "course" or "test" || Tutorial(i.Key) is { } t && (t.Module.Length == 0 || licensed(t.Module)))
            .DistinctBy(i => (i.Kind, i.Key)).ToList();
    }

    public static TutorialDef? Tutorial(string key) => Tutorials.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.Ordinal));
    public static AbilityTestDef? Test(string key) => Tests.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.Ordinal));
    public static bool For(string[] wanted, IReadOnlyList<string> roles) => wanted.Length == 0 || wanted.Any(r => roles.Contains(r, StringComparer.OrdinalIgnoreCase));
    public static IReadOnlyList<string> TasksOf(AbilityTestDef t, Func<string, bool> licensed) =>
        t.Tasks.Where(k => Tutorial(k) is { } d && (d.Module.Length == 0 || licensed(d.Module))).ToList();
}

/// <summary>Choices for TutorialRun.Mode and RunEdit.Mode.</summary>
public enum TutorialMode { Watch = 1, Guided = 2, Practice = 3, Test = 4 }

/// <summary>One run of a guided tutorial by a staff member.</summary>
public sealed class TutorialRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserName { get; set; } = "";
    /// <summary>Which tutorial.</summary>
    public string TutorialKey { get; set; } = "";
    /// <summary>Guided, practice or test; see the values.</summary>
    public TutorialMode Mode { get; set; }
    /// <summary>Steps finished.</summary>
    public int StepsDone { get; set; }
    /// <summary>Steps in the tutorial.</summary>
    public int StepsTotal { get; set; }
    /// <summary>True when all steps were finished.</summary>
    public bool Completed { get; set; }
    /// <summary>The ability test it was part of.</summary>
    public Guid? AttemptId { get; set; }
    public DateTimeOffset At { get; set; }
}

/// <summary>One try at an ability test on the training copy.</summary>
public sealed class AbilityAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserName { get; set; } = "";
    /// <summary>Name of the staff member.</summary>
    public string DisplayName { get; set; } = "";
    /// <summary>Which test.</summary>
    public string TestKey { get; set; } = "";
    /// <summary>Title of the test.</summary>
    public string TestTitle { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    /// <summary>Quiz questions right.</summary>
    public int QuizScore { get; set; }
    /// <summary>Quiz questions asked.</summary>
    public int QuizTotal { get; set; }
    /// <summary>Tasks finished on the screens.</summary>
    public int TasksDone { get; set; }
    /// <summary>Tasks set.</summary>
    public int TasksTotal { get; set; }
    /// <summary>Overall mark, in percent.</summary>
    public int Percent { get; set; }
    public bool Passed { get; set; }
    /// <summary>CERT-000001 when passed.</summary>
    public string? CertificateNo { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
}

/// <summary>Settings for training (one row).</summary>
public sealed class LmsSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Hours to wait before a failed ability test can be taken again (0 = straight away).</summary>
    public int RetakeWaitHours { get; set; }
    /// <summary>How long a certificate lasts; 0 = no expiry.</summary>
    public int CertificateMonths { get; set; } = 24;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Request body for POST /api/training/tutorials/{key}/runs.</summary>
public sealed record RunEdit(TutorialMode Mode, int StepsDone, Guid? AttemptId);
/// <summary>Request body for PUT /api/training/admin/suite-settings.</summary>
public sealed record LmsSettingsEdit(int RetakeWaitHours, int CertificateMonths);

/// <summary>Training suite service: tutorial runs, learning paths, ability tests and certificates.</summary>
public sealed class TrainingSuiteService(LmsDbContext db, AuditWriter audit, TimeProvider clock)
{
    public async Task<LmsSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.SuiteSettings.AsNoTracking().SingleOrDefaultAsync(ct) ?? new LmsSettings();

    public async Task<string?> SaveSettingsAsync(LmsSettingsEdit e, string user, CancellationToken ct = default)
    {
        if (e.RetakeWaitHours is < 0 or > 720) return "Wait before a retake: 0 to 720 hours.";
        if (e.CertificateMonths is < 0 or > 120) return "Certificates last 0 (no expiry) to 120 months.";
        var s = await db.SuiteSettings.SingleOrDefaultAsync(ct);
        if (s is null) { s = new LmsSettings(); db.SuiteSettings.Add(s); }
        s.RetakeWaitHours = e.RetakeWaitHours; s.CertificateMonths = e.CertificateMonths; s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "TrainingSettings", "1", ct: ct);
        return null;
    }

    public async Task<string?> RecordRunAsync(string user, string key, RunEdit e, CancellationToken ct = default)
    {
        if (TrainingCatalogue.Tutorial(key) is not { } t) return "Tutorial not found.";
        if (!Enum.IsDefined(e.Mode)) return "Unknown mode.";
        if (e.StepsDone < 0 || e.StepsDone > t.Steps.Count) return "Steps done is out of range.";
        if (e.AttemptId is { } aid)
        {
            var a = await db.Attempts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == aid, ct);
            if (a is null || !string.Equals(a.UserName, user, StringComparison.OrdinalIgnoreCase) || a.FinishedAt is not null) return "That ability test is not open.";
            if (e.Mode != TutorialMode.Test) return "Tasks in an ability test are done in test mode.";
        }
        else if (e.Mode == TutorialMode.Test) return "Test mode is only for ability tests.";
        db.Runs.Add(new TutorialRun { UserName = user, TutorialKey = key, Mode = e.Mode, StepsDone = e.StepsDone, StepsTotal = t.Steps.Count, Completed = e.StepsDone == t.Steps.Count, AttemptId = e.AttemptId, At = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Learning path with a done flag per item. Tutorials count when finished in guided, practice or test mode; demos when watched to the end.</summary>
    public async Task<IReadOnlyList<object>> PathAsync(string user, IReadOnlyList<string> roles, Func<string, bool> licensed, IReadOnlyList<CourseStatus> courses, CancellationToken ct = default)
    {
        var runs = await db.Runs.AsNoTracking().Where(r => r.UserName == user && r.Completed).Select(r => new { r.TutorialKey, r.Mode }).Distinct().ToListAsync(ct);
        var certs = await CertificatesAsync(user, ct);
        var now = clock.GetUtcNow();
        var items = TrainingCatalogue.PathFor(roles, licensed).Where(i => i.Kind != "course" || courses.Any(c => c.Code == i.Key));
        return items.Select(i =>
        {
            var course = i.Kind == "course" ? courses.First(c => c.Code == i.Key) : null;
            var done = i.Kind switch
            {
                "demo" => runs.Any(r => r.TutorialKey == i.Key && r.Mode == TutorialMode.Watch),
                "tutorial" => runs.Any(r => r.TutorialKey == i.Key && r.Mode != TutorialMode.Watch),
                "course" => !course!.Overdue,
                _ => certs.Any(c => c.TestKey == i.Key && (c.ValidUntil is null || c.ValidUntil > now)),
            };
            return (object)new { i.Kind, i.Key, i.Title, done, courseId = course?.Id };
        }).ToList();
    }

    public Task<List<AbilityAttempt>> CertificatesAsync(string user, CancellationToken ct = default) =>
        db.Attempts.AsNoTracking().Where(a => a.UserName == user && a.Passed).OrderByDescending(a => a.FinishedAt).ToListAsync(ct);

    public Task<AbilityAttempt?> AttemptAsync(Guid id, CancellationToken ct = default) => db.Attempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, ct);

    public async Task<(AbilityAttempt? Attempt, IReadOnlyList<string> Tasks, string? Error)> StartTestAsync(string user, string displayName, string key, IReadOnlyList<string> roles, Func<string, bool> licensed, CancellationToken ct = default)
    {
        if (TrainingCatalogue.Test(key) is not { } t || !TrainingCatalogue.For(t.Roles, roles)) return (null, [], "Ability test not found.");
        var tasks = TrainingCatalogue.TasksOf(t, licensed);
        var s = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        var last = await db.Attempts.Where(a => a.UserName == user && a.TestKey == key).OrderByDescending(a => a.StartedAt).FirstOrDefaultAsync(ct);
        if (last is { FinishedAt: null }) return (last, tasks, null);
        if (last is { Passed: false, FinishedAt: { } f } && s.RetakeWaitHours > 0 && f.AddHours(s.RetakeWaitHours) > now)
            return (null, [], $"You can take this test again after {f.AddHours(s.RetakeWaitHours).ToNz():d MMM HH:mm}.");
        var a = new AbilityAttempt { UserName = user, DisplayName = displayName, TestKey = key, TestTitle = t.Title, StartedAt = now, TasksTotal = tasks.Count, QuizTotal = t.Questions.Count };
        db.Attempts.Add(a);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Start", "AbilityTest", a.Id.ToString(), reason: key, ct: ct);
        return (a, tasks, null);
    }

    /// <summary>Marks the quiz and counts the hands-on tasks finished in test mode during this attempt. Pass = at least the test's pass mark, with every task done.</summary>
    public async Task<(AbilityAttempt? Attempt, IReadOnlyList<int> Wrong, IReadOnlyList<string> Missed, string? Error)> FinishTestAsync(Guid id, string user, IReadOnlyList<int>? answers, Func<string, bool> licensed, CancellationToken ct = default)
    {
        var a = await db.Attempts.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (a is null || !string.Equals(a.UserName, user, StringComparison.OrdinalIgnoreCase)) return (null, [], [], "Ability test not found.");
        if (a.FinishedAt is not null) return (null, [], [], "This test is already finished.");
        var t = TrainingCatalogue.Test(a.TestKey)!;
        var tasks = TrainingCatalogue.TasksOf(t, licensed);
        var done = await db.Runs.AsNoTracking().Where(r => r.AttemptId == id && r.Completed).Select(r => r.TutorialKey).Distinct().ToListAsync(ct);
        var missed = tasks.Where(k => !done.Contains(k)).ToList();
        var quiz = Quiz.Mark(t.Questions, answers);
        var s = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        a.FinishedAt = now; a.QuizScore = quiz.Score; a.QuizTotal = quiz.Total; a.TasksTotal = tasks.Count; a.TasksDone = tasks.Count - missed.Count;
        var total = a.QuizTotal + a.TasksTotal;
        a.Percent = total == 0 ? 0 : (int)Math.Floor(100.0 * (a.QuizScore + a.TasksDone) / total);
        a.Passed = a.Percent >= t.PassPercent && missed.Count == 0;
        if (a.Passed)
        {
            var n = await db.Attempts.CountAsync(x => x.CertificateNo != null, ct) + 1;
            a.CertificateNo = $"CERT-{n:000000}";
            a.ValidUntil = s.CertificateMonths == 0 ? null : now.AddMonths(s.CertificateMonths);
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Finish", "AbilityTest", a.Id.ToString(), reason: $"{a.TestKey} {a.Percent}% {(a.Passed ? "passed" : "not passed")}", ct: ct);
        return (a, quiz.Wrong, missed, null);
    }

    /// <summary>Manager view: per person, path progress, tests passed, last activity.</summary>
    public async Task<IReadOnlyList<object>> TeamAsync(IReadOnlyList<StaffMember> staff, Func<string, bool> licensed, Func<StaffMember, IReadOnlyList<CourseStatus>> courses, CancellationToken ct = default)
    {
        var runs = await db.Runs.AsNoTracking().Where(r => r.Completed).GroupBy(r => new { r.UserName, r.TutorialKey, r.Mode }).Select(g => new { g.Key.UserName, g.Key.TutorialKey, g.Key.Mode, At = g.Max(x => x.At) }).ToListAsync(ct);
        var attempts = await db.Attempts.AsNoTracking().Where(a => a.FinishedAt != null).ToListAsync(ct);
        var now = clock.GetUtcNow();
        return staff.Select(p =>
        {
            var mine = runs.Where(r => string.Equals(r.UserName, p.UserName, StringComparison.OrdinalIgnoreCase)).ToList();
            var tries = attempts.Where(a => string.Equals(a.UserName, p.UserName, StringComparison.OrdinalIgnoreCase)).ToList();
            var cs = courses(p);
            var path = TrainingCatalogue.PathFor(p.Roles, licensed);
            var done = path.Count(i => i.Kind switch
            {
                "demo" => mine.Any(r => r.TutorialKey == i.Key && r.Mode == TutorialMode.Watch),
                "tutorial" => mine.Any(r => r.TutorialKey == i.Key && r.Mode != TutorialMode.Watch),
                "course" => cs.FirstOrDefault(c => c.Code == i.Key) is { Overdue: false },
                _ => tries.Any(a => a.TestKey == i.Key && a.Passed && (a.ValidUntil is null || a.ValidUntil > now)),
            });
            var total = path.Count(i => i.Kind != "course" || cs.Any(c => c.Code == i.Key));
            var last = mine.Select(r => (DateTimeOffset?)r.At).Concat(tries.Select(a => a.FinishedAt)).Max();
            return (object)new
            {
                p.UserName,
                p.DisplayName,
                roles = string.Join(", ", p.Roles),
                done,
                total,
                passed = tries.Where(a => a.Passed).Select(a => new { a.TestTitle, a.CertificateNo, a.Percent, a.ValidUntil }).ToList(),
                failed = tries.Count(a => !a.Passed),
                last,
            };
        }).ToList();
    }

    public Task<List<AbilityAttempt>> AttemptsAsync(int take, CancellationToken ct = default) =>
        db.Attempts.AsNoTracking().Where(a => a.FinishedAt != null).OrderByDescending(a => a.FinishedAt).Take(take).ToListAsync(ct);
}
