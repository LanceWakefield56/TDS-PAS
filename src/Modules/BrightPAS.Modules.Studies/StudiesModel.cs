using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Studies;

// Research 1 (0.88.0, ADR 0105): a study register linked to the trial registries, ethics and governance approvals with expiry reminders,
// research consent (re-consent and withdrawal), finding patients who may be eligible, a participant banner on the record, study visits
// from the protocol with a sponsor or hospital "who pays" split, Māori data sovereignty (CARE) and publications. Two licences.

/// <summary>The Research studies module. A register of research studies (ANZCTR, ClinicalTrials.gov, EU), ethics and locality approvals with expiry reminders, research consent, re-consent and withdrawal, </summary>
public sealed class StudiesModule : IPasModule
{
    public const string Id = "studies";
    public ModuleManifest Manifest { get; } = new(Id, "Research studies", typeof(StudiesModule).Assembly.GetName().Version ?? new Version(0, 0), StdDbContext.Schema, [],
        "A register of research studies (ANZCTR, ClinicalTrials.gov, EU), ethics and locality approvals with expiry reminders, research consent, re-consent and withdrawal, " +
        "patients who may be eligible, a participant banner on the record, Māori data sovereignty and publications.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<StdDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, StdDbContext.Schema));
        services.AddScoped<StudyService>();
    }
}

/// <summary>The Study visits module. Study visits made from the protocol schedule with their windows, each test or procedure marked paid by the sponsor or by the hospital, and a billing split so trial work is not charged to the patient.</summary>
public sealed class StudyVisitsModule : IPasModule
{
    public const string Id = "studyvisits";
    public ModuleManifest Manifest { get; } = new(Id, "Study visits", typeof(StudyVisitsModule).Assembly.GetName().Version ?? new Version(0, 0), StvDbContext.Schema, [StudiesModule.Id],
        "Study visits made from the protocol schedule with their windows, each test or procedure marked paid by the sponsor or by the hospital, and a billing split so trial work is not charged to the patient.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<StvDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, StvDbContext.Schema));
        services.AddScoped<StudyVisitService>();
    }
}

// ------------------------------------------------------------------ studies
/// <summary>Choices for Study.Registry and StudyEdit.Registry.</summary>
public enum TrialRegistry { None = 0, Anzctr = 1, ClinicalTrialsGov = 2, EuCtr = 3, Isrctn = 4, Other = 5 }
/// <summary>Choices for Study.Kind and StudyEdit.Kind.</summary>
public enum StudyKind { Interventional = 1, Observational = 2, Registry = 3, Tissue = 4, Other = 5 }
/// <summary>Choices for Study.Status and StudyEdit.Status.</summary>
public enum StudyStatus { SettingUp = 1, Recruiting = 2, Paused = 3, ClosedToRecruitment = 4, FollowUp = 5, Completed = 6, Stopped = 7 }
/// <summary>Choices for Study.Sex and StudyEdit.Sex.</summary>
public enum StudySex { Any = 0, Female = 1, Male = 2 }
/// <summary>Choices for Approval.Kind and ApprovalEdit.Kind.</summary>
public enum ApprovalKind { Ethics = 1, Locality = 2, MaoriConsultation = 3, Amendment = 4, ProgressReport = 5, Other = 6 }
/// <summary>Choices for Approval.Status and ApprovalEdit.Status.</summary>
public enum ApprovalStatus { Pending = 1, Approved = 2, Declined = 3, Withdrawn = 4 }
/// <summary>Choices for Participant.Status and EndSubmit.Status.</summary>
public enum ParticipantStatus { Screening = 1, Enrolled = 2, ScreenFailed = 3, Withdrawn = 4, Completed = 5 }
/// <summary>Choices for Participant.Method, EnrolSubmit.Method, ReconsentSubmit.Method.</summary>
public enum ConsentMethod { Written = 1, Electronic = 2, VerbalWitnessed = 3, Proxy = 4 }
/// <summary>Choices for Participant.Scope and EndSubmit.Scope.</summary>
public enum WithdrawScope { NoMoreVisits = 1, NoMoreData = 2, RemoveAll = 3 }

/// <summary>A research study in the register.</summary>
public sealed class Study
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    /// <summary>Short title.</summary>
    public required string ShortTitle { get; set; }
    public required string Title { get; set; }
    /// <summary>Trial registry.</summary>
    public TrialRegistry Registry { get; set; }
    /// <summary>Number in the trial registry.</summary>
    public string? RegistryId { get; set; }
    public StudyKind Kind { get; set; }
    /// <summary>Trial phase.</summary>
    public string? Phase { get; set; }
    /// <summary>Sponsor.</summary>
    public required string Sponsor { get; set; }
    /// <summary>Principal investigator.</summary>
    public required string PrincipalInvestigator { get; set; }
    /// <summary>How to reach the coordinator.</summary>
    public string? CoordinatorContact { get; set; }
    public StudyStatus Status { get; set; } = StudyStatus.SettingUp;
    /// <summary>Number of participants wanted.</summary>
    public int TargetRecruits { get; set; }
    /// <summary>Current version of the consent form.</summary>
    public required string ConsentVersion { get; set; }
    /// <summary>Youngest age.</summary>
    public int? MinAge { get; set; }
    /// <summary>Oldest age.</summary>
    public int? MaxAge { get; set; }
    /// <summary>Sex that can take part.</summary>
    public StudySex Sex { get; set; }
    /// <summary>Booked procedure text that makes a patient worth a look (comma separated, any match), e.g. "colonoscopy, polypectomy".</summary>
    public string? ProcedureContains { get; set; }
    /// <summary>Who cannot take part.</summary>
    public string? Exclusions { get; set; }
    /// <summary>The study collects or uses Māori data: Māori consultation approval is needed before recruiting, and the CARE statement is shown.</summary>
    public bool MaoriData { get; set; }
    /// <summary>What clinical staff need to know about care during the study.</summary>
    public string? CareStatement { get; set; }
    /// <summary>Group that governs the data.</summary>
    public string? DataGovernanceGroup { get; set; }
    /// <summary>What staff should know when they open the record of a participant (shown on the banner).</summary>
    public string? BannerNote { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>An ethics or other approval of a study.</summary>
public sealed class Approval
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public ApprovalKind Kind { get; set; }
    /// <summary>Committee that gave it.</summary>
    public required string Committee { get; set; }
    public string? Reference { get; set; }
    public string? Version { get; set; }
    public DateOnly? SubmittedOn { get; set; }
    public DateOnly? DecidedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public string? Notes { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>A patient taking part in a study.</summary>
public sealed class Participant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>The participant's number in the study.</summary>
    public required string StudyNumber { get; set; }
    public ParticipantStatus Status { get; set; } = ParticipantStatus.Screening;
    /// <summary>Study arm, if it may be known.</summary>
    public string? Arm { get; set; }
    /// <summary>Version of the consent form signed.</summary>
    public string? ConsentVersion { get; set; }
    public DateOnly? ConsentedOn { get; set; }
    /// <summary>How consent was given.</summary>
    public ConsentMethod? Method { get; set; }
    /// <summary>Person who took the consent.</summary>
    public string? ConsentTakenBy { get; set; }
    /// <summary>True when they may be asked about later studies.</summary>
    public bool FutureContact { get; set; }
    /// <summary>True when samples may be used in later studies.</summary>
    public bool SamplesForFutureUse { get; set; }
    public DateOnly? EnrolledOn { get; set; }
    public DateOnly? EndedOn { get; set; }
    /// <summary>What they agreed to.</summary>
    public WithdrawScope? Scope { get; set; }
    public string? EndReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A patient's answer to "Are you happy to be contacted about research?" – a "No" keeps them out of every eligible-patient search.</summary>
public sealed class ContactPreference
{
    public Guid PatientId { get; set; }
    /// <summary>True when the patient is happy to be asked about research.</summary>
    public bool Happy { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>A publication from a study.</summary>
public sealed class Publication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string Title { get; set; }
    /// <summary>Journal.</summary>
    public string? Journal { get; set; }
    /// <summary>Year published.</summary>
    public int Year { get; set; }
    /// <summary>DOI of the paper.</summary>
    public string? Doi { get; set; }
    /// <summary>True when Māori contributors were acknowledged.</summary>
    public bool MaoriAcknowledged { get; set; }
    /// <summary>True when participants were told the results.</summary>
    public bool SharedWithParticipants { get; set; }
    /// <summary>True when the community was told the results.</summary>
    public bool SharedWithCommunity { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>One setting of the Research studies module: a name and its value.</summary>
public sealed class StdSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }
/// <summary>The next reference number of the Research studies module (one row).</summary>
public sealed class StdCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Research studies module and how they are stored (keys, lengths, indexes).</summary>
public sealed class StdDbContext(DbContextOptions<StdDbContext> options) : DbContext(options)
{
    public const string Schema = "std";
    public DbSet<Study> Studies => Set<Study>();
    public DbSet<Approval> Approvals => Set<Approval>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<ContactPreference> ContactPreferences => Set<ContactPreference>();
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<StdSetting> Settings => Set<StdSetting>();
    public DbSet<StdCounter> Counter => Set<StdCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Study>(e =>
        {
            e.ToTable("Studies"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.Status);
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.ShortTitle).HasMaxLength(60); e.Property(x => x.Title).HasMaxLength(400);
            e.Property(x => x.RegistryId).HasMaxLength(40); e.Property(x => x.Phase).HasMaxLength(20); e.Property(x => x.ConsentVersion).HasMaxLength(40);
            e.Property(x => x.ProcedureContains).HasMaxLength(400); e.Property(x => x.Exclusions).HasMaxLength(1000);
            e.Property(x => x.CareStatement).HasMaxLength(2000); e.Property(x => x.BannerNote).HasMaxLength(300);
        });
        b.Entity<Approval>(e =>
        {
            e.ToTable("Approvals"); e.HasIndex(x => new { x.StudyId, x.Kind }); e.HasIndex(x => x.ExpiresOn);
            e.Property(x => x.Reference).HasMaxLength(60); e.Property(x => x.Version).HasMaxLength(40); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne<Study>().WithMany().HasForeignKey(x => x.StudyId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Participant>(e =>
        {
            e.ToTable("Participants"); e.HasIndex(x => new { x.StudyId, x.PatientId }).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.StudyNumber).IsUnique();
            e.Property(x => x.StudyNumber).HasMaxLength(30); e.Property(x => x.Arm).HasMaxLength(60); e.Property(x => x.ConsentVersion).HasMaxLength(40);
            e.Property(x => x.EndReason).HasMaxLength(500);
            e.HasOne<Study>().WithMany().HasForeignKey(x => x.StudyId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ContactPreference>(e => { e.ToTable("ContactPreferences"); e.HasKey(x => x.PatientId); e.Property(x => x.Note).HasMaxLength(300); });
        b.Entity<Publication>(e =>
        {
            e.ToTable("Publications"); e.HasIndex(x => x.StudyId);
            e.Property(x => x.Title).HasMaxLength(400); e.Property(x => x.Doi).HasMaxLength(100); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne<Study>().WithMany().HasForeignKey(x => x.StudyId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<StdSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); e.Property(x => x.Value).HasMaxLength(500); });
        b.Entity<StdCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new StdCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ study visits
/// <summary>Choices for ScheduleItem.PaidBy, StudyVisitItem.PaidBy, ScheduleItemEdit.PaidBy.</summary>
public enum PaidBy { Sponsor = 1, Hospital = 2 }
/// <summary>Choices for StudyVisit.Status and VisitRecord.Status.</summary>
public enum VisitStatus { Due = 1, Done = 2, Missed = 3, Cancelled = 4 }

/// <summary>One visit in a study's protocol schedule: day N after enrolment, with a window either side.</summary>
public sealed class ScheduleVisit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The study.</summary>
    public Guid StudyId { get; set; }
    public required string Name { get; set; }
    public int Day { get; set; }
    /// <summary>Days early that are allowed.</summary>
    public int WindowBefore { get; set; }
    /// <summary>Days late that are allowed.</summary>
    public int WindowAfter { get; set; }
    public List<ScheduleItem> Items { get; set; } = [];
}

/// <summary>One thing done at a study visit and who pays.</summary>
public sealed class ScheduleItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ScheduleVisitId { get; set; }
    /// <summary>What is done.</summary>
    public required string Item { get; set; }
    public PaidBy PaidBy { get; set; }
    /// <summary>Price to the sponsor.</summary>
    public decimal Price { get; set; }
}

/// <summary>A participant's visit under the study schedule.</summary>
public sealed class StudyVisit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The study.</summary>
    public Guid StudyId { get; set; }
    /// <summary>The participant.</summary>
    public Guid ParticipantId { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>The visit in the schedule.</summary>
    public Guid? ScheduleVisitId { get; set; }
    public required string Name { get; set; }
    /// <summary>Date it is due.</summary>
    public DateOnly Due { get; set; }
    /// <summary>Earliest date allowed.</summary>
    public DateOnly WindowFrom { get; set; }
    /// <summary>Latest date allowed.</summary>
    public DateOnly WindowTo { get; set; }
    public VisitStatus Status { get; set; } = VisitStatus.Due;
    public DateOnly? DoneOn { get; set; }
    public string? DoneBy { get; set; }
    public string? Notes { get; set; }
    public List<StudyVisitItem> Items { get; set; } = [];
}

/// <summary>The tests and procedures of a visit, copied from the schedule so later protocol changes don't rewrite history.</summary>
public sealed class StudyVisitItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VisitId { get; set; }
    /// <summary>What is done.</summary>
    public required string Item { get; set; }
    public PaidBy PaidBy { get; set; }
    /// <summary>Price to the sponsor.</summary>
    public decimal Price { get; set; }
    public bool Done { get; set; }
}

/// <summary>Database tables of the Study visits module and how they are stored (keys, lengths, indexes).</summary>
public sealed class StvDbContext(DbContextOptions<StvDbContext> options) : DbContext(options)
{
    public const string Schema = "stv";
    public DbSet<ScheduleVisit> Schedule => Set<ScheduleVisit>();
    public DbSet<ScheduleItem> ScheduleItems => Set<ScheduleItem>();
    public DbSet<StudyVisit> Visits => Set<StudyVisit>();
    public DbSet<StudyVisitItem> VisitItems => Set<StudyVisitItem>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<ScheduleVisit>(e =>
        {
            e.ToTable("Schedule"); e.HasIndex(x => new { x.StudyId, x.Day }); e.Property(x => x.Name).HasMaxLength(100);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ScheduleVisitId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ScheduleItem>(e => { e.ToTable("ScheduleItems"); e.Property(x => x.Price).HasPrecision(12, 2); });
        b.Entity<StudyVisit>(e =>
        {
            e.ToTable("Visits"); e.HasIndex(x => new { x.PatientId, x.Due }); e.HasIndex(x => new { x.StudyId, x.Due }); e.HasIndex(x => x.ParticipantId);
            e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<StudyVisitItem>(e => { e.ToTable("VisitItems"); e.Property(x => x.Price).HasPrecision(12, 2); });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class StdDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(200);
        foreach (var t in new[] { typeof(TrialRegistry), typeof(StudyKind), typeof(StudyStatus), typeof(StudySex), typeof(ApprovalKind), typeof(ApprovalStatus),
            typeof(ParticipantStatus), typeof(ConsentMethod), typeof(WithdrawScope), typeof(PaidBy), typeof(VisitStatus), typeof(AeSeverity), typeof(Causality), typeof(AeOutcome),
            typeof(Regulator), typeof(ReportTo), typeof(KitStatus), typeof(SampleKind), typeof(SampleStatus), typeof(BudgetKind), typeof(InvoiceStatus), typeof(TreStatus) })
            c.Properties(t).HaveConversion<string>().HaveMaxLength(30);
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create StdDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class StdDbContextFactory : IDesignTimeDbContextFactory<StdDbContext> { public StdDbContext CreateDbContext(string[] args) => new(StdDb.Design<StdDbContext>(StdDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create StvDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class StvDbContextFactory : IDesignTimeDbContextFactory<StvDbContext> { public StvDbContext CreateDbContext(string[] args) => new(StdDb.Design<StvDbContext>(StvDbContext.Schema)); }
