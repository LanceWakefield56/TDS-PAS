using System.Security.Claims;
using System.Text;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Adoption;
using BrightPAS.Modules.Reminders;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using BrightPAS.Web.Pdf;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>
/// Security people-proofing, service and adoption (0.79.0, ADR 0096): /api/awareness, /api/training, /api/helpdesk, /api/migration and /api/erp.
/// Each is its own licence.
/// </summary>
public static class AdoptionEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static bool Can(ClaimsPrincipal u, string p) => u.HasClaim(Permissions.ClaimType, p);
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/awareness/lessons/{key}, POST /api/training/courses/{id:guid} and others.</summary>
    public sealed record AnswersBody(IReadOnlyList<int>? Answers);
    /// <summary>Request body for POST /api/awareness/campaigns.</summary>
    public sealed record CampaignBody(string? Name, string? Template, string? Role);
    /// <summary>Request body for PUT /api/awareness/reports/{id:guid}.</summary>
    public sealed record ReportCheckBody(ReportStatus Status, string? Outcome);
    /// <summary>Request body for PUT /api/awareness/alerts/{id:guid}.</summary>
    public sealed record NoteBody(string? Note);
    /// <summary>Request body for POST /api/awareness/campaigns/{id:guid}/download and POST /api/training/certificates/{id:guid}/pdf.</summary>
    public sealed record DownloadBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/helpdesk/tickets/{id:guid}/notes.</summary>
    public sealed record TicketNoteBody(string? Text, bool Internal);
    /// <summary>Request body for POST /api/migration/check.</summary>
    public sealed record CheckBody(string? FileName, string? Text);
    /// <summary>Request body for POST /api/erp/journal and POST /api/erp/time.</summary>
    public sealed record PeriodBody(DateOnly From, DateOnly To, ExportOptions? Export);

    private static object LessonView(Lesson l, string user) => new
    {
        l.Key,
        l.Title,
        l.Minutes,
        l.Summary,
        l.Points,
        questions = Quiz.ForPerson(l.Questions, $"{user}|{l.Key}").Select(q => new { q.Text, choices = q.Choices.Select(c => new { value = c.Value, text = c.Text }) }),
        passMark = Quiz.PassMark(l.Questions.Count),
    };

    private static string BaseUrl(HttpContext http) => $"{http.Request.Scheme}://{http.Request.Host}";

    public static void MapAdoptionEndpoints(this IEndpointRouteBuilder app)
    {
        // ---------- Security awareness ----------
        var aw = app.MapGroup("/api/awareness").RequireModule(AwarenessModule.Id);
        aw.MapGet("/lessons", async (ClaimsPrincipal u, AwarenessService svc) =>
        {
            var lessons = await svc.MyLessonsAsync(Me(u));
            return Results.Ok(new { lessons, overdue = lessons.Count(l => l.Overdue) });
        }).RequireAuthorization(Permissions.AwLearn);
        aw.MapGet("/lessons/{key}", (string key, ClaimsPrincipal u) => AwarenessContent.Find(key) is { } l ? Results.Ok(LessonView(l, Me(u))) : Results.NotFound())
            .RequireAuthorization(Permissions.AwLearn);
        aw.MapPost("/lessons/{key}", async (string key, AnswersBody b, ClaimsPrincipal u, AwarenessService svc) =>
        {
            var (r, e) = await svc.SubmitAsync(Me(u), key, b.Answers);
            return r is null ? Results.NotFound(new { errors = new[] { e } }) : Results.Ok(r);
        }).RequireAuthorization(Permissions.AwLearn);
        aw.MapPost("/practice/{token}", async (string token, ClaimsPrincipal u, AwarenessService svc) =>
            await svc.OpenedAsync(token, Me(u)) is { } t ? Results.Ok(new { t.Name, t.Subject, t.Clues }) : Results.NotFound()).RequireAuthorization(Permissions.AwLearn);
        aw.MapPost("/reports", async (ReportEdit b, ClaimsPrincipal u, AwarenessService svc, LicenceCache licence, IServiceProvider sp, HttpContext http) =>
        {
            var (r, e) = await svc.ReportAsync(b, Me(u));
            if (r is null) return Done(e);
            // A real report also becomes an urgent helpdesk ticket when the helpdesk is licensed.
            string? ticket = null;
            if (!r.IsPractice && licence.Status.AccessTo(HelpdeskModule.Id) != ModuleAccess.None)
            {
                var (t, _) = await sp.GetRequiredService<HelpdeskService>().RaiseAsync(new TicketEdit($"Suspicious {r.Kind.ToString().ToLowerInvariant()} reported",
                    r.Details, TicketCategory.Security, TicketPriority.High, $"Reported from BrightPAS {typeof(AdoptionEndpoints).Assembly.GetName().Version?.ToString(3)}"), Me(u));
                if (t is not null) { ticket = t.Number; await svc.LinkTicketAsync(r.Id, ticket); }
            }
            return Results.Ok(new { r.Id, practice = r.IsPractice, ticket });
        }).RequireAuthorization(Permissions.AwLearn);
        aw.MapGet("/reports", async (bool? open, AwarenessService svc) => Results.Ok(await svc.ReportsAsync(open ?? false))).RequireAuthorization(Permissions.AwManage);
        aw.MapPut("/reports/{id:guid}", async (Guid id, ReportCheckBody b, ClaimsPrincipal u, AwarenessService svc) => Done(await svc.CheckReportAsync(id, b.Status, b.Outcome, null, Me(u))))
            .RequireAuthorization(Permissions.AwManage);
        aw.MapGet("/progress", async (AwarenessService svc, AdoptionLinks links) => Results.Ok(await svc.ProgressAsync(await links.StaffAsync()))).RequireAuthorization(Permissions.AwManage);
        aw.MapGet("/templates", () => Results.Ok(AwarenessContent.Templates.Select(t => new { t.Key, t.Name, t.Subject, t.Body, t.Clues }))).RequireAuthorization(Permissions.AwManage);
        aw.MapGet("/campaigns", async (AwarenessService svc) => Results.Ok((await svc.CampaignsAsync()).Select(c => new
        {
            c.Id,
            c.Name,
            c.Template,
            c.Audience,
            status = c.Status.ToString(),
            c.CreatedAt,
            c.CreatedBy,
            c.SentAt,
            people = c.Targets.Count,
            sent = c.Targets.Count(t => t.SentAt != null),
            opened = c.Targets.Count(t => t.OpenedAt != null),
            reported = c.Targets.Count(t => t.ReportedAt != null),
        }))).RequireAuthorization(Permissions.AwManage);
        aw.MapPost("/campaigns", async (CampaignBody b, ClaimsPrincipal u, AwarenessService svc, AdoptionLinks links) =>
        {
            var role = string.IsNullOrWhiteSpace(b.Role) ? null : b.Role.Trim();
            var (c, e) = await svc.CreateCampaignAsync(b.Name, b.Template, role ?? "Everyone", await links.StaffAsync(role), Me(u));
            return c is null ? Done(e) : Results.Ok(new { c.Id, people = c.Targets.Count });
        }).RequireAuthorization(Permissions.AwManage);
        aw.MapPost("/campaigns/{id:guid}/send", async (Guid id, ClaimsPrincipal u, HttpContext http, AwarenessService svc, LicenceCache licence, IServiceProvider sp, CancellationToken ct) =>
        {
            var c = await svc.CampaignAsync(id, ct);
            if (c is null) return Results.NotFound();
            if (c.Status == CampaignStatus.Closed) return Done("This practice is closed.");
            if (licence.Status.AccessTo(RemindersModule.Id) == ModuleAccess.None) return Done("Email is not set up (Reminders module). Download the send list for your own mail tool instead.");
            var rs = await sp.GetRequiredService<ReminderService>().SettingsAsync(ct);
            var gw = sp.GetServices<IEmailGateway>().FirstOrDefault(g => g.Provider == rs.EmailProvider);
            if (gw is null || gw.ConfigurationProblem(rs) is not null) return Done("Email is not set up. Download the send list for your own mail tool instead.");
            var sent = new List<Guid>();
            var noEmail = 0;
            foreach (var t in c.Targets.Where(t => t.SentAt is null))
            {
                if (string.IsNullOrWhiteSpace(t.Email)) { noEmail++; continue; }
                var (subject, body) = AwarenessService.Message(c, t, BaseUrl(http));
                if ((await gw.SendAsync(rs, t.Email, subject, body, ct)).Ok) sent.Add(t.Id);
            }
            await svc.MarkSentAsync(id, sent, Me(u), ct);
            return Results.Ok(new { sent = sent.Count, noEmail });
        }).RequireAuthorization(Permissions.AwManage);
        aw.MapPost("/campaigns/{id:guid}/download", async (Guid id, DownloadBody b, ClaimsPrincipal u, HttpContext http, AwarenessService svc, SecureExportService export, CancellationToken ct) =>
        {
            var c = await svc.CampaignAsync(id, ct);
            if (c is null) return Results.NotFound();
            var sb = new StringBuilder(CsvText.Row("User", "Email", "Subject", "Body")).Append("\r\n");
            foreach (var t in c.Targets) { var (s, body) = AwarenessService.Message(c, t, BaseUrl(http)); sb.Append(CsvText.Row(t.UserName, t.Email, s, body)).Append("\r\n"); }
            await svc.MarkSentAsync(id, c.Targets.Select(t => t.Id).ToList(), Me(u), ct);
            return await export.ExportAsync(b.Export, "BrightPAS-practice-emails", [new("practice-emails.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "PracticePhishing", ct: ct);
        }).RequireAuthorization(Permissions.AwManage);
        aw.MapPost("/campaigns/{id:guid}/close", async (Guid id, ClaimsPrincipal u, AwarenessService svc) => Done(await svc.CloseCampaignAsync(id, Me(u)))).RequireAuthorization(Permissions.AwManage);
        aw.MapGet("/alerts", async (bool? open, AwarenessService svc) => Results.Ok(await svc.AlertsAsync(open ?? false))).RequireAuthorization(Permissions.AwManage);
        aw.MapPost("/alerts/scan", async (TimeProvider clock, IServiceProvider sp) => Results.Ok(new { added = await UnusualActivityWorker.ScanAsync(sp, clock.GetUtcNow()) })).RequireAuthorization(Permissions.AwManage);
        aw.MapPut("/alerts/{id:guid}", async (Guid id, NoteBody b, ClaimsPrincipal u, AwarenessService svc) => Done(await svc.CloseAlertAsync(id, b.Note, Me(u)))).RequireAuthorization(Permissions.AwManage);
        aw.MapGet("/settings", async (AwarenessService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.AwManage);
        aw.MapPut("/settings", async (AwSettingsEdit b, ClaimsPrincipal u, AwarenessService svc) => Done(await svc.SaveSettingsAsync(b, Me(u)))).RequireAuthorization(Permissions.AwManage);

        // ---------- Staff training ----------
        var lms = app.MapGroup("/api/training").RequireModule(TrainingModule.Id);
        lms.MapGet("/courses", async (ClaimsPrincipal u, TrainingService svc, AdoptionLinks links) =>
        {
            var mine = await svc.MineAsync(Me(u), await links.RolesOfAsync(Me(u)));
            return Results.Ok(new { courses = mine, overdue = mine.Count(c => c.Overdue) });
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/courses/{id:guid}", async (Guid id, ClaimsPrincipal u, TrainingService svc) =>
        {
            var c = await svc.CourseAsync(id);
            if (c is not { Active: true }) return Results.NotFound();
            var qs = Quiz.Parse(c.QuestionsJson);
            return Results.Ok(new
            {
                c.Id,
                c.Code,
                c.Title,
                c.Summary,
                paragraphs = c.Body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                questions = Quiz.ForPerson(qs, $"{Me(u)}|{c.Id}").Select(q => new { q.Text, choices = q.Choices.Select(x => new { value = x.Value, text = x.Text }) }),
                passMark = Quiz.PassMark(qs.Count),
            });
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapPost("/courses/{id:guid}", async (Guid id, AnswersBody b, ClaimsPrincipal u, TrainingService svc) =>
        {
            var (r, e) = await svc.SubmitAsync(id, Me(u), b.Answers);
            return r is null ? Results.NotFound(new { errors = new[] { e } }) : Results.Ok(r);
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/admin/courses", async (TrainingService svc) => Results.Ok((await svc.CoursesAsync(false)).Select(c => new
        {
            c.Id,
            c.Code,
            c.Title,
            c.Summary,
            c.Body,
            questions = Quiz.Parse(c.QuestionsJson),
            c.Roles,
            c.RefreshMonths,
            c.Active,
            c.UpdatedAt,
            c.UpdatedBy,
        }))).RequireAuthorization(Permissions.LmsManage);
        lms.MapPost("/admin/courses", async (CourseEdit b, ClaimsPrincipal u, TrainingService svc) => Done(await svc.SaveAsync(b, Me(u)))).RequireAuthorization(Permissions.LmsManage);
        lms.MapPost("/admin/starter", async (ClaimsPrincipal u, TrainingService svc) => Results.Ok(new { added = await svc.StarterAsync(Me(u)) })).RequireAuthorization(Permissions.LmsManage);
        lms.MapGet("/admin/matrix", async (TrainingService svc, AdoptionLinks links) => Results.Ok(await svc.MatrixAsync(await links.StaffAsync()))).RequireAuthorization(Permissions.LmsManage);

        // ---------- Training suite (0.80.0, ADR 0097) ----------
        lms.MapGet("/tutorials", async (ClaimsPrincipal u, AdoptionLinks links) =>
        {
            var roles = await links.RolesOfAsync(Me(u));
            return Results.Ok(TrainingCatalogue.Tutorials.Where(t => t.Module.Length == 0 || links.Licensed(t.Module))
                .Select(t => new { t.Key, t.Title, t.Summary, t.Minutes, steps = t.Steps.Count, forMe = TrainingCatalogue.For(t.Roles, roles) }).OrderByDescending(t => t.forMe));
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/tutorials/{key}", async (string key, AdoptionLinks links) =>
        {
            if (TrainingCatalogue.Tutorial(key) is not { } t || (t.Module.Length > 0 && !links.Licensed(t.Module))) return Results.NotFound();
            var pp = await links.PracticePatientAsync();
            return Results.Ok(new { t.Key, t.Title, t.Summary, t.Steps, practice = pp is { } x ? new { name = x.Name, nhi = x.Nhi } : null });
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapPost("/tutorials/{key}/runs", async (string key, RunEdit b, ClaimsPrincipal u, TrainingSuiteService svc) => Done(await svc.RecordRunAsync(Me(u), key, b))).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/path", async (ClaimsPrincipal u, TrainingService courses, TrainingSuiteService svc, AdoptionLinks links) =>
        {
            var roles = await links.RolesOfAsync(Me(u));
            return Results.Ok(await svc.PathAsync(Me(u), roles, links.Licensed, await courses.MineAsync(Me(u), roles)));
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/tests", async (ClaimsPrincipal u, TrainingSuiteService svc, AdoptionLinks links) =>
        {
            var roles = await links.RolesOfAsync(Me(u));
            var certs = await svc.CertificatesAsync(Me(u));
            return Results.Ok(TrainingCatalogue.Tests.Where(t => TrainingCatalogue.For(t.Roles, roles)).Select(t => new
            {
                t.Key,
                t.Title,
                t.Summary,
                t.PassPercent,
                tasks = TrainingCatalogue.TasksOf(t, links.Licensed).Select(k => TrainingCatalogue.Tutorial(k)!.Title),
                questions = t.Questions.Count,
                passed = certs.FirstOrDefault(c => c.TestKey == t.Key)?.FinishedAt,
            }));
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapPost("/tests/{key}/start", async (string key, ClaimsPrincipal u, TrainingSuiteService svc, AdoptionLinks links) =>
        {
            var (a, tasks, e) = await svc.StartTestAsync(Me(u), u.FindFirst(PasClaimsFactory.DisplayNameClaim)?.Value ?? Me(u), key, await links.RolesOfAsync(Me(u)), links.Licensed);
            if (a is null) return Results.BadRequest(new { errors = new[] { e } });
            var t = TrainingCatalogue.Test(key)!;
            return Results.Ok(new
            {
                attemptId = a.Id,
                t.Title,
                t.PassPercent,
                tasks = tasks.Select(k => new { key = k, title = TrainingCatalogue.Tutorial(k)!.Title, summary = TrainingCatalogue.Tutorial(k)!.Summary }),
                questions = Quiz.ForPerson(t.Questions, $"{Me(u)}|{a.Id}").Select(q => new { q.Text, choices = q.Choices.Select(x => new { value = x.Value, text = x.Text }) }),
            });
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/attempts/{id:guid}/tasks", async (Guid id, ClaimsPrincipal u, TrainingSuiteService svc, LmsDbContext db) =>
        {
            var a = await svc.AttemptAsync(id);
            if (a is null || !string.Equals(a.UserName, Me(u), StringComparison.OrdinalIgnoreCase)) return Results.NotFound();
            return Results.Ok(await db.Runs.AsNoTracking().Where(r => r.AttemptId == id && r.Completed).Select(r => r.TutorialKey).Distinct().ToListAsync());
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapPost("/attempts/{id:guid}/finish", async (Guid id, AnswersBody b, ClaimsPrincipal u, TrainingSuiteService svc, AdoptionLinks links) =>
        {
            var (a, wrong, missed, e) = await svc.FinishTestAsync(id, Me(u), b.Answers, links.Licensed);
            if (a is null) return Results.BadRequest(new { errors = new[] { e } });
            return Results.Ok(new { a.Percent, a.Passed, a.QuizScore, a.QuizTotal, a.TasksDone, a.TasksTotal, a.CertificateNo, certificateId = a.Passed ? a.Id : (Guid?)null, wrong, missed = missed.Select(k => TrainingCatalogue.Tutorial(k)!.Title) });
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/certificates", async (ClaimsPrincipal u, TrainingSuiteService svc) =>
            Results.Ok((await svc.CertificatesAsync(Me(u))).Select(a => new { a.Id, a.TestTitle, a.CertificateNo, a.Percent, a.FinishedAt, a.ValidUntil }))).RequireAuthorization(Permissions.LmsLearn);
        lms.MapPost("/certificates/{id:guid}/pdf", async (Guid id, DownloadBody b, ClaimsPrincipal u, TrainingSuiteService svc, BrightPAS.Core.Organisation.OrganisationService org, SecureExportService export) =>
        {
            var a = await svc.AttemptAsync(id);
            if (a is not { Passed: true } || (!string.Equals(a.UserName, Me(u), StringComparison.OrdinalIgnoreCase) && !Can(u, Permissions.LmsManage))) return Results.NotFound();
            var site = await org.MainSiteAsync();
            return await export.ExportPdfAsync((b.Export ?? new(true, null)) with { Format = "pdf" }, $"BrightPAS-certificate-{a.CertificateNo}", pw => CertificatePdf.Render(a, site?.Org.Name ?? "BrightPAS", pw), Me(u), "TrainingCertificate", a.Id.ToString());
        }).RequireAuthorization(Permissions.LmsLearn);
        lms.MapGet("/admin/team", async (TrainingService courses, TrainingSuiteService svc, AdoptionLinks links) =>
        {
            var staff = await links.StaffAsync();
            var all = new Dictionary<string, IReadOnlyList<CourseStatus>>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in staff) all[p.UserName] = await courses.MineAsync(p.UserName, p.Roles);
            return Results.Ok(new { team = await svc.TeamAsync(staff, links.Licensed, p => all[p.UserName]), recent = await svc.AttemptsAsync(30) });
        }).RequireAuthorization(Permissions.LmsManage);
        lms.MapGet("/admin/suite-settings", async (TrainingSuiteService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.LmsManage);
        lms.MapPut("/admin/suite-settings", async (LmsSettingsEdit b, ClaimsPrincipal u, TrainingSuiteService svc) => Done(await svc.SaveSettingsAsync(b, Me(u)))).RequireAuthorization(Permissions.LmsManage);

        // ---------- Helpdesk ----------
        var hd = app.MapGroup("/api/helpdesk").RequireModule(HelpdeskModule.Id);
        var hdAny = Permissions.AnyOf(Permissions.HdRaise, Permissions.HdWork);
        hd.MapGet("/tickets", async (bool? all, bool? open, ClaimsPrincipal u, HelpdeskService svc) =>
        {
            var everyone = all == true && Can(u, Permissions.HdWork);
            return Results.Ok((await svc.ListAsync(everyone ? null : Me(u), open ?? false)).Select(t => new
            {
                t.Id,
                t.Number,
                t.Subject,
                category = t.Category.ToString(),
                priority = t.Priority.ToString(),
                status = t.Status.ToString(),
                t.RaisedBy,
                t.AssignedTo,
                t.CreatedAt,
                t.DueAt,
                t.ResolvedAt,
            }));
        }).RequireAuthorization(hdAny);
        hd.MapPost("/tickets", async (TicketEdit b, ClaimsPrincipal u, HelpdeskService svc) =>
        {
            var (t, e) = await svc.RaiseAsync(b, Me(u));
            return t is null ? Done(e) : Results.Ok(new { t.Id, t.Number });
        }).RequireAuthorization(hdAny);
        hd.MapGet("/tickets/{id:guid}", async (Guid id, ClaimsPrincipal u, HelpdeskService svc) =>
        {
            var t = await svc.GetAsync(id);
            var work = Can(u, Permissions.HdWork);
            if (t is null || (!work && !string.Equals(t.RaisedBy, Me(u), StringComparison.OrdinalIgnoreCase))) return Results.NotFound();
            return Results.Ok(new
            {
                t.Id,
                t.Number,
                t.Subject,
                t.Details,
                category = t.Category.ToString(),
                priority = t.Priority.ToString(),
                status = t.Status.ToString(),
                t.RaisedBy,
                t.AssignedTo,
                t.CreatedAt,
                t.DueAt,
                t.ResolvedAt,
                t.Resolution,
                supportInfo = work ? t.SupportInfo : null,
                notes = t.Notes.Where(n => work || !n.Internal).Select(n => new { n.By, n.At, n.Text, n.Internal }),
            });
        }).RequireAuthorization(hdAny);
        hd.MapPut("/tickets/{id:guid}", async (Guid id, TicketUpdate b, ClaimsPrincipal u, HelpdeskService svc) => Done(await svc.UpdateAsync(id, b, Me(u)))).RequireAuthorization(Permissions.HdWork);
        hd.MapPost("/tickets/{id:guid}/notes", async (Guid id, TicketNoteBody b, ClaimsPrincipal u, HelpdeskService svc) =>
        {
            var t = await svc.GetAsync(id);
            var work = Can(u, Permissions.HdWork);
            if (t is null || (!work && !string.Equals(t.RaisedBy, Me(u), StringComparison.OrdinalIgnoreCase))) return Results.NotFound();
            return Done(await svc.NoteAsync(id, b.Text, work && b.Internal, Me(u)));
        }).RequireAuthorization(hdAny);
        hd.MapGet("/summary", async (HelpdeskService svc) => Results.Ok(await svc.SummaryAsync())).RequireAuthorization(Permissions.HdWork);
        hd.MapGet("/staff", async (AdoptionLinks links) => Results.Ok((await links.StaffAsync()).Select(s => new { s.UserName, s.DisplayName }))).RequireAuthorization(Permissions.HdWork);

        // ---------- Data migration ----------
        var mig = app.MapGroup("/api/migration").RequireModule(MigrationModule.Id).RequireAuthorization(Permissions.MigRun);
        mig.MapGet("/batches", async (MigrationService svc) => Results.Ok((await svc.BatchesAsync()).Select(b => new
        {
            b.Id,
            b.FileName,
            status = b.Status.ToString(),
            b.Rows,
            b.Ready,
            b.Duplicates,
            b.Errors,
            b.Imported,
            problems = b.Problems.Split('\n', StringSplitOptions.RemoveEmptyEntries),
            b.CreatedAt,
            b.CreatedBy,
            b.ImportedAt,
            b.ImportedBy,
            b.UndoneAt,
            b.UndoneBy,
        })));
        mig.MapGet("/template", () => Results.File(SecureExportService.Utf8Bom(MigrationService.Template), "text/csv", "patients-template.csv"));
        mig.MapPost("/check", async (CheckBody b, ClaimsPrincipal u, MigrationService svc) =>
        {
            var (batch, e) = await svc.CheckAsync(b.FileName, b.Text, Me(u));
            return batch is null ? Done(e) : Results.Ok(new { batch.Id, batch.Rows, batch.Ready, batch.Duplicates, batch.Errors });
        });
        mig.MapPost("/batches/{id:guid}/import", async (Guid id, ClaimsPrincipal u, MigrationService svc) =>
        {
            var (n, e) = await svc.ImportAsync(id, Me(u));
            return e is null ? Results.Ok(new { imported = n }) : Done(e);
        });
        mig.MapPost("/batches/{id:guid}/undo", async (Guid id, ClaimsPrincipal u, MigrationService svc) =>
        {
            var (n, kept, e) = await svc.UndoAsync(id, Me(u));
            return e is null ? Results.Ok(new { removed = n, kept }) : Done(e);
        });

        // ---------- Finance, HR and payroll links ----------
        var erp = app.MapGroup("/api/erp").RequireModule(ErpModule.Id);
        var erpAny = Permissions.AnyOf(Permissions.ErpExport, Permissions.ErpManage);
        erp.MapGet("/settings", async (ErpService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(erpAny);
        erp.MapPut("/settings", async (ErpSettingsEdit b, ClaimsPrincipal u, ErpService svc) => Done(await svc.SaveSettingsAsync(b, Me(u)))).RequireAuthorization(Permissions.ErpManage);
        erp.MapGet("/exports", async (ErpService svc) => Results.Ok(await svc.ExportsAsync())).RequireAuthorization(erpAny);
        erp.MapPost("/journal", async (PeriodBody b, ClaimsPrincipal u, ErpService svc, AdoptionLinks links, SecureExportService export, CancellationToken ct) =>
        {
            if (b.To < b.From || b.To.DayNumber - b.From.DayNumber > 92) return Done("Choose a period of up to three months.");
            var money = await links.MoneyAsync(b.From, b.To, ct);
            if (money is null) return Done("Billing is not licensed – there are no invoices to send.");
            var s = await svc.SettingsAsync(ct);
            var lines = ErpService.Lines(s, money.Value.Invoices, money.Value.Payments);
            if (lines.Count == 0) return Done("No invoices or payments in this period.");
            var (file, name) = ErpService.Journal(s, lines, b.From, b.To);
            await svc.RecordAsync("Journal", s.System, b.From, b.To, lines.Count, lines.Sum(l => l.Debit), name, Me(u), ct);
            return await export.ExportAsync(b.Export, Path.GetFileNameWithoutExtension(name), [new(name, file)], Me(u), "FinanceJournal", ct: ct);
        }).RequireAuthorization(Permissions.ErpExport);
        erp.MapPost("/time", async (PeriodBody b, ClaimsPrincipal u, ErpService svc, AdoptionLinks links, SecureExportService export, CancellationToken ct) =>
        {
            if (b.To < b.From || b.To.DayNumber - b.From.DayNumber > 31) return Done("Choose a pay period of up to 31 days.");
            var time = await links.TimeAsync(b.From, b.To, ct);
            if (time is null) return Done("Rostering is not licensed – there are no hours to send.");
            if (time.Count == 0) return Done("No hours worked in this period.");
            var s = await svc.SettingsAsync(ct);
            var (file, name) = ErpService.Time(s, time, b.From, b.To);
            await svc.RecordAsync("Time", s.System, b.From, b.To, time.Count, time.Sum(t => t.Hours), name, Me(u), ct);
            return await export.ExportAsync(b.Export, Path.GetFileNameWithoutExtension(name), [new(name, file)], Me(u), "Timesheet", ct: ct);
        }).RequireAuthorization(Permissions.ErpExport);
    }
}
