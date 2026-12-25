using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Adoption;

// Security people-proofing, service and adoption (0.79.0, ADR 0096): security awareness (lessons, practice phishing, "report this",
// unusual-activity alerts), staff training, helpdesk, data migration, and finance/HR/payroll system links. Each is its own licence and schema.

/// <summary>The Security awareness module. Short security lessons and quizzes for every staff member, practice phishing emails, a "report this" button, and alerts when an account behaves unusually.</summary>
public sealed class AwarenessModule : IPasModule
{
    public const string Id = "awareness";
    public ModuleManifest Manifest { get; } = new(Id, "Security awareness", typeof(AwarenessModule).Assembly.GetName().Version ?? new Version(0, 0), AwDbContext.Schema, [],
        "Short security lessons and quizzes for every staff member, practice phishing emails, a \"report this\" button, and alerts when an account behaves unusually.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AwDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AwDbContext.Schema));
        services.AddScoped<AwarenessService>();
    }
}

/// <summary>The Staff training module. Courses with quizzes, in-screen tutorials (guided, watch-me and practice), learning paths by role, ability tests with certificates, and a manager view.</summary>
public sealed class TrainingModule : IPasModule
{
    public const string Id = "training";
    public ModuleManifest Manifest { get; } = new(Id, "Staff training", typeof(TrainingModule).Assembly.GetName().Version ?? new Version(0, 0), LmsDbContext.Schema, [],
        "Courses with quizzes, in-screen tutorials (guided, watch-me and practice), learning paths by role, ability tests with certificates, and a manager view.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<LmsDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, LmsDbContext.Schema));
        services.AddScoped<TrainingService>();
        services.AddScoped<TrainingSuiteService>();
    }
}

/// <summary>The Helpdesk module. Staff raise problems and questions from any screen; IT and support track them to resolution with response times.</summary>
public sealed class HelpdeskModule : IPasModule
{
    public const string Id = "helpdesk";
    public ModuleManifest Manifest { get; } = new(Id, "Helpdesk", typeof(HelpdeskModule).Assembly.GetName().Version ?? new Version(0, 0), HdDbContext.Schema, [],
        "Staff raise problems and questions from any screen; IT and support track them to resolution with response times.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<HdDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, HdDbContext.Schema));
        services.AddScoped<HelpdeskService>();
    }
}

/// <summary>The Data migration module. Bring patients across from an old system: check the file first, import, and undo a batch if needed.</summary>
public sealed class MigrationModule : IPasModule
{
    public const string Id = "migration";
    public ModuleManifest Manifest { get; } = new(Id, "Data migration", typeof(MigrationModule).Assembly.GetName().Version ?? new Version(0, 0), MigDbContext.Schema, [],
        "Bring patients across from an old system: check the file first, import, and undo a batch if needed.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<MigDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, MigDbContext.Schema));
        services.AddScoped<MigrationService>();
    }
}

/// <summary>The Finance, HR and payroll links module. Journals and time sheets as import files for Oracle, SAP and Workday (alongside Xero).</summary>
public sealed class ErpModule : IPasModule
{
    public const string Id = "erp";
    public ModuleManifest Manifest { get; } = new(Id, "Finance, HR and payroll links", typeof(ErpModule).Assembly.GetName().Version ?? new Version(0, 0), ErpDbContext.Schema, [],
        "Journals and time sheets as import files for Oracle, SAP and Workday (alongside Xero).");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<ErpDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, ErpDbContext.Schema));
        services.AddScoped<ErpService>();
    }
}

/// <summary>A quiz question: the answer is never sent to the browser.</summary>
public sealed record Question(string Text, string[] Choices, int Answer);

// ---------- Security awareness (aw) ----------

/// <summary>Choices for AwReport.Kind and ReportEdit.Kind.</summary>
public enum ReportKind { Email = 1, Link = 2, Phone = 3, Text = 4, Usb = 5, Person = 6, Other = 7 }
/// <summary>Choices for AwReport.Status.</summary>
public enum ReportStatus { New = 1, Checked = 2, Closed = 3 }
/// <summary>Choices for AwCampaign.Status.</summary>
public enum CampaignStatus { Draft = 1, Sent = 2, Closed = 3 }
/// <summary>Choices for AwAlert.Status.</summary>
public enum AlertStatus { Open = 1, Closed = 2 }

/// <summary>A security lesson finished by a staff member.</summary>
public sealed class AwCompletion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserName { get; set; } = "";
    /// <summary>Which lesson.</summary>
    public string LessonKey { get; set; } = "";
    /// <summary>Quiz score.</summary>
    public int Score { get; set; }
    public int Total { get; set; }
    public bool Passed { get; set; }
    public DateTimeOffset At { get; set; }
}

/// <summary>A practice phishing campaign sent to staff for training.</summary>
public sealed class AwCampaign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>Which practice email was used.</summary>
    public string Template { get; set; } = "";
    /// <summary>Which staff receive it.</summary>
    public string Audience { get; set; } = "";
    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    public List<AwTarget> Targets { get; set; } = [];
}

/// <summary>One staff member in a practice phishing campaign and what they did.</summary>
public sealed class AwTarget
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CampaignId { get; set; }
    public string UserName { get; set; } = "";
    public string? Email { get; set; }
    /// <summary>Random, unguessable: the practice link's key.</summary>
    public string Token { get; set; } = "";
    /// <summary>Short code printed in the practice email, so a report can be matched to it.</summary>
    public string Code { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
    public DateTimeOffset? ReportedAt { get; set; }
}

/// <summary>A suspicious email reported by a staff member.</summary>
public sealed class AwReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ReportKind Kind { get; set; }
    public string Details { get; set; } = "";
    /// <summary>Code of the practice email, when it was one of ours.</summary>
    public string? PracticeCode { get; set; }
    /// <summary>True when the email was a practice one.</summary>
    public bool IsPractice { get; set; }
    public string ReportedBy { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.New;
    public string? Outcome { get; set; }
    public string? CheckedBy { get; set; }
    /// <summary>Helpdesk ticket made from the report.</summary>
    public string? TicketNumber { get; set; }
}

/// <summary>Unusual use of BrightPAS by one user in an hour, for a manager to check.</summary>
public sealed class AwAlert
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserName { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Detail { get; set; } = "";
    /// <summary>How many times it happened in the hour.</summary>
    public int Count { get; set; }
    public DateTimeOffset At { get; set; }
    public AlertStatus Status { get; set; } = AlertStatus.Open;
    public string? ClosedBy { get; set; }
    public string? Note { get; set; }
}

/// <summary>Limits that trigger an unusual-use alert (one row).</summary>
public sealed class AwSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Lessons are due again after this many months.</summary>
    public int RefreshMonths { get; set; } = 12;
    /// <summary>True when unusual use is watched.</summary>
    public bool AlertsOn { get; set; } = true;
    /// <summary>Patient records opened in an hour before an alert.</summary>
    public int ViewsPerHour { get; set; } = 150;
    /// <summary>Exports in an hour before an alert.</summary>
    public int ExportsPerHour { get; set; } = 20;
    /// <summary>Failed sign-ins in an hour before an alert.</summary>
    public int FailedSignInsPerHour { get; set; } = 10;
    /// <summary>When activity was last checked.</summary>
    public DateTimeOffset? LastScan { get; set; }
}

/// <summary>Database tables of the Security awareness module and how they are stored (keys, lengths, indexes).</summary>
public sealed class AwDbContext(DbContextOptions<AwDbContext> options) : DbContext(options)
{
    public const string Schema = "aw";
    public DbSet<AwCompletion> Completions => Set<AwCompletion>();
    public DbSet<AwCampaign> Campaigns => Set<AwCampaign>();
    public DbSet<AwTarget> Targets => Set<AwTarget>();
    public DbSet<AwReport> Reports => Set<AwReport>();
    public DbSet<AwAlert> Alerts => Set<AwAlert>();
    public DbSet<AwSettings> Settings => Set<AwSettings>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AdoptDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<AwCompletion>(e => { e.ToTable("Completions"); e.HasIndex(x => new { x.UserName, x.LessonKey, x.At }); e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.LessonKey).HasMaxLength(40); });
        b.Entity<AwCampaign>(e =>
        {
            e.ToTable("Campaigns"); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.Template).HasMaxLength(40); e.Property(x => x.Audience).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasMany(x => x.Targets).WithOne().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<AwTarget>(e =>
        {
            e.ToTable("Targets"); e.HasIndex(x => x.Token).IsUnique(); e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => new { x.CampaignId, x.UserName }).IsUnique();
            e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.Email).HasMaxLength(256); e.Property(x => x.Token).HasMaxLength(40); e.Property(x => x.Code).HasMaxLength(12);
        });
        b.Entity<AwReport>(e =>
        {
            e.ToTable("Reports"); e.HasIndex(x => x.At); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Details).HasMaxLength(4000); e.Property(x => x.PracticeCode).HasMaxLength(12);
            e.Property(x => x.ReportedBy).HasMaxLength(100); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Outcome).HasMaxLength(1000); e.Property(x => x.CheckedBy).HasMaxLength(100); e.Property(x => x.TicketNumber).HasMaxLength(20);
        });
        b.Entity<AwAlert>(e =>
        {
            e.ToTable("Alerts"); e.HasIndex(x => new { x.Status, x.At }); e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.Kind).HasMaxLength(40); e.Property(x => x.Detail).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.ClosedBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000);
        });
        b.Entity<AwSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); });
    }
}

// ---------- Staff training (lms) ----------

/// <summary>A training course with its quiz.</summary>
public sealed class Course
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>What the course covers.</summary>
    public string Summary { get; set; } = "";
    /// <summary>Plain text; a blank line starts a new paragraph.</summary>
    public string Body { get; set; } = "";
    /// <summary>The quiz questions (JSON).</summary>
    public string QuestionsJson { get; set; } = "[]";
    /// <summary>Roles that must do it (comma-separated); empty = everyone.</summary>
    public string Roles { get; set; } = "";
    /// <summary>0 = once; otherwise due again after this many months.</summary>
    public int RefreshMonths { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A course finished by a staff member.</summary>
public sealed class CourseCompletion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The course.</summary>
    public Guid CourseId { get; set; }
    public string UserName { get; set; } = "";
    /// <summary>Quiz score.</summary>
    public int Score { get; set; }
    public int Total { get; set; }
    public bool Passed { get; set; }
    public DateTimeOffset At { get; set; }
}

/// <summary>Database tables of the Staff training module and how they are stored (keys, lengths, indexes).</summary>
public sealed class LmsDbContext(DbContextOptions<LmsDbContext> options) : DbContext(options)
{
    public const string Schema = "lms";
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseCompletion> Completions => Set<CourseCompletion>();
    public DbSet<TutorialRun> Runs => Set<TutorialRun>();
    public DbSet<AbilityAttempt> Attempts => Set<AbilityAttempt>();
    public DbSet<LmsSettings> SuiteSettings => Set<LmsSettings>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AdoptDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Course>(e =>
        {
            e.ToTable("Courses"); e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.Summary).HasMaxLength(500);
            e.Property(x => x.Roles).HasMaxLength(1000); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<CourseCompletion>(e => { e.ToTable("Completions"); e.HasIndex(x => new { x.UserName, x.CourseId, x.At }); e.Property(x => x.UserName).HasMaxLength(100); });
        b.Entity<TutorialRun>(e =>
        {
            e.ToTable("TutorialRuns"); e.HasIndex(x => new { x.UserName, x.TutorialKey }); e.HasIndex(x => x.AttemptId);
            e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.TutorialKey).HasMaxLength(40); e.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<AbilityAttempt>(e =>
        {
            e.ToTable("AbilityAttempts"); e.HasIndex(x => new { x.UserName, x.TestKey }); e.HasIndex(x => x.CertificateNo).IsUnique().HasFilter("[CertificateNo] IS NOT NULL");
            e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.DisplayName).HasMaxLength(200); e.Property(x => x.TestKey).HasMaxLength(40); e.Property(x => x.TestTitle).HasMaxLength(200); e.Property(x => x.CertificateNo).HasMaxLength(20);
        });
        b.Entity<LmsSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.UpdatedBy).HasMaxLength(100); });
    }
}

// ---------- Helpdesk (hd) ----------

/// <summary>Choices for Ticket.Category and TicketEdit.Category.</summary>
public enum TicketCategory { Access = 1, Fault = 2, Question = 3, Request = 4, Security = 5 }
/// <summary>Choices for Ticket.Priority, TicketEdit.Priority, TicketUpdate.Priority.</summary>
public enum TicketPriority { Low = 1, Normal = 2, High = 3, Urgent = 4 }
/// <summary>Choices for Ticket.Status and TicketUpdate.Status.</summary>
public enum TicketStatus { New = 1, InProgress = 2, Waiting = 3, Resolved = 4, Closed = 5 }

/// <summary>A request to the IT helpdesk.</summary>
public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Details { get; set; } = "";
    public TicketCategory Category { get; set; } = TicketCategory.Question;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public string RaisedBy { get; set; } = "";
    public string? AssignedTo { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? Resolution { get; set; }
    /// <summary>Version, screen and browser at the time (no patient details).</summary>
    public string? SupportInfo { get; set; }
    public List<TicketNote> Notes { get; set; } = [];
}

/// <summary>A note on a helpdesk ticket.</summary>
public sealed class TicketNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TicketId { get; set; }
    public string By { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string Text { get; set; } = "";
    /// <summary>Only the support team sees internal notes.</summary>
    public bool Internal { get; set; }
}

/// <summary>Database tables of the Helpdesk module and how they are stored (keys, lengths, indexes).</summary>
public sealed class HdDbContext(DbContextOptions<HdDbContext> options) : DbContext(options)
{
    public const string Schema = "hd";
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketNote> Notes => Set<TicketNote>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AdoptDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Ticket>(e =>
        {
            e.ToTable("Tickets"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Status, x.DueAt }); e.HasIndex(x => x.RaisedBy);
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Subject).HasMaxLength(200); e.Property(x => x.Details).HasMaxLength(4000);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.RaisedBy).HasMaxLength(100); e.Property(x => x.AssignedTo).HasMaxLength(100); e.Property(x => x.Resolution).HasMaxLength(2000); e.Property(x => x.SupportInfo).HasMaxLength(500);
            e.HasMany(x => x.Notes).WithOne().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<TicketNote>(e => { e.ToTable("Notes"); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Text).HasMaxLength(4000); });
    }
}

// ---------- Data migration (mig) ----------

/// <summary>Choices for MigBatch.Status.</summary>
public enum BatchStatus { Checked = 1, Imported = 2, Undone = 3 }

/// <summary>One file of old records checked and brought in.</summary>
public sealed class MigBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Kind { get; set; } = "Patients";
    public string FileName { get; set; } = "";
    public BatchStatus Status { get; set; } = BatchStatus.Checked;
    /// <summary>Rows in the file.</summary>
    public int Rows { get; set; }
    /// <summary>Rows ready to import.</summary>
    public int Ready { get; set; }
    /// <summary>Rows that match a patient already here.</summary>
    public int Duplicates { get; set; }
    /// <summary>Rows with errors.</summary>
    public int Errors { get; set; }
    /// <summary>Rows imported.</summary>
    public int Imported { get; set; }
    /// <summary>Up to 200 problems: "row 12: date of birth not a date".</summary>
    public string Problems { get; set; } = "";
    /// <summary>The checked file, kept only until it is imported or abandoned (then cleared).</summary>
    public string? Content { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? ImportedAt { get; set; }
    public string? ImportedBy { get; set; }
    /// <summary>When the import was undone.</summary>
    public DateTimeOffset? UndoneAt { get; set; }
    /// <summary>User who undid the import.</summary>
    public string? UndoneBy { get; set; }
}

/// <summary>A patient created by an import, so it can be undone.</summary>
public sealed class MigRow
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The import.</summary>
    public Guid BatchId { get; set; }
    /// <summary>Row in the file.</summary>
    public int RowNumber { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Hospital number given.</summary>
    public string Mrn { get; set; } = "";
    /// <summary>Number in the old system.</summary>
    public string? OldId { get; set; }
}

/// <summary>Database tables of the Data migration module and how they are stored (keys, lengths, indexes).</summary>
public sealed class MigDbContext(DbContextOptions<MigDbContext> options) : DbContext(options)
{
    public const string Schema = "mig";
    public DbSet<MigBatch> Batches => Set<MigBatch>();
    public DbSet<MigRow> Rows => Set<MigRow>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AdoptDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<MigBatch>(e =>
        {
            e.ToTable("Batches"); e.HasIndex(x => x.CreatedAt); e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.FileName).HasMaxLength(260); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.ImportedBy).HasMaxLength(100); e.Property(x => x.UndoneBy).HasMaxLength(100);
        });
        b.Entity<MigRow>(e => { e.ToTable("Rows"); e.HasIndex(x => x.BatchId); e.HasIndex(x => x.PatientId); e.Property(x => x.Mrn).HasMaxLength(20); e.Property(x => x.OldId).HasMaxLength(50); });
    }
}

// ---------- Finance, HR and payroll links (erp) ----------

/// <summary>Choices for ErpSettings.System, ErpExport.System, ErpSettingsEdit.System.</summary>
public enum ErpSystem { Oracle = 1, Sap = 2, Workday = 3, Generic = 4 }

/// <summary>Link to the finance, HR or payroll system (one row).</summary>
public sealed class ErpSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Which system; see the values.</summary>
    public ErpSystem System { get; set; } = ErpSystem.Generic;
    /// <summary>Oracle ledger name, SAP company code or Workday company reference.</summary>
    public string Company { get; set; } = "";
    public string Currency { get; set; } = "NZD";
    /// <summary>Account for money owed to us.</summary>
    public string ReceivablesAccount { get; set; } = "1200";
    /// <summary>Account for sales.</summary>
    public string SalesAccount { get; set; } = "4000";
    /// <summary>Account for GST.</summary>
    public string TaxAccount { get; set; } = "2200";
    /// <summary>Bank account code.</summary>
    public string BankAccount { get; set; } = "1000";
    /// <summary>Default cost centre.</summary>
    public string CostCentre { get; set; } = "";
    /// <summary>Source name put on journals.</summary>
    public string JournalSource { get; set; } = "BrightPAS";
    /// <summary>Pay code for worked time.</summary>
    public string TimeCode { get; set; } = "Regular";
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>A file of journals or time made for the finance or payroll system.</summary>
public sealed class ErpExport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Kind { get; set; } = "";
    /// <summary>System the file is for.</summary>
    public ErpSystem System { get; set; }
    public DateOnly FromDay { get; set; }
    public DateOnly ToDay { get; set; }
    /// <summary>Number of lines.</summary>
    public int Lines { get; set; }
    public decimal Total { get; set; }
    public string FileName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}

/// <summary>Database tables of the Finance, HR and payroll links module and how they are stored (keys, lengths, indexes).</summary>
public sealed class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    public const string Schema = "erp";
    public DbSet<ErpSettings> Settings => Set<ErpSettings>();
    public DbSet<ErpExport> Exports => Set<ErpExport>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AdoptDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<ErpSettings>(e =>
        {
            e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.System).HasConversion<string>().HasMaxLength(10);
            foreach (var p in new[] { nameof(ErpSettings.Company), nameof(ErpSettings.ReceivablesAccount), nameof(ErpSettings.SalesAccount), nameof(ErpSettings.TaxAccount), nameof(ErpSettings.BankAccount), nameof(ErpSettings.CostCentre), nameof(ErpSettings.JournalSource), nameof(ErpSettings.TimeCode) })
                e.Property(p).HasMaxLength(60);
            e.Property(x => x.Currency).HasMaxLength(3); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<ErpExport>(e =>
        {
            e.ToTable("Exports"); e.HasIndex(x => x.CreatedAt); e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.System).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Total).HasPrecision(14, 2); e.Property(x => x.FileName).HasMaxLength(200); e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class AdoptDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create AwDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class AwDbContextFactory : IDesignTimeDbContextFactory<AwDbContext> { public AwDbContext CreateDbContext(string[] args) => new(AdoptDb.Design<AwDbContext>(AwDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create LmsDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class LmsDbContextFactory : IDesignTimeDbContextFactory<LmsDbContext> { public LmsDbContext CreateDbContext(string[] args) => new(AdoptDb.Design<LmsDbContext>(LmsDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create HdDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class HdDbContextFactory : IDesignTimeDbContextFactory<HdDbContext> { public HdDbContext CreateDbContext(string[] args) => new(AdoptDb.Design<HdDbContext>(HdDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create MigDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class MigDbContextFactory : IDesignTimeDbContextFactory<MigDbContext> { public MigDbContext CreateDbContext(string[] args) => new(AdoptDb.Design<MigDbContext>(MigDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create ErpDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class ErpDbContextFactory : IDesignTimeDbContextFactory<ErpDbContext> { public ErpDbContext CreateDbContext(string[] args) => new(AdoptDb.Design<ErpDbContext>(ErpDbContext.Schema)); }
