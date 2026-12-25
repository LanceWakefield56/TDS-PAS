using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Studies;

// Research 1 (0.88.0, ADR 0105): a study register linked to the trial registries, ethics and governance approvals with expiry reminders,
// research consent (re-consent and withdrawal), finding patients who may be eligible, a participant banner on the record, study visits
// from the protocol with a sponsor or hospital "who pays" split, Māori data sovereignty (CARE) and publications. Two licences.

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
public enum TrialRegistry { None = 0, Anzctr = 1, ClinicalTrialsGov = 2, EuCtr = 3, Isrctn = 4, Other = 5 }
public enum StudyKind { Interventional = 1, Observational = 2, Registry = 3, Tissue = 4, Other = 5 }
public enum StudyStatus { SettingUp = 1, Recruiting = 2, Paused = 3, ClosedToRecruitment = 4, FollowUp = 5, Completed = 6, Stopped = 7 }
public enum StudySex { Any = 0, Female = 1, Male = 2 }
public enum ApprovalKind { Ethics = 1, Locality = 2, MaoriConsultation = 3, Amendment = 4, ProgressReport = 5, Other = 6 }
public enum ApprovalStatus { Pending = 1, Approved = 2, Declined = 3, Withdrawn = 4 }
public enum ParticipantStatus { Screening = 1, Enrolled = 2, ScreenFailed = 3, Withdrawn = 4, Completed = 5 }
public enum ConsentMethod { Written = 1, Electronic = 2, VerbalWitnessed = 3, Proxy = 4 }
public enum WithdrawScope { NoMoreVisits = 1, NoMoreData = 2, RemoveAll = 3 }

public sealed class Study
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public required string ShortTitle { get; set; }
    public required string Title { get; set; }
    public TrialRegistry Registry { get; set; }
    public string? RegistryId { get; set; }
    public StudyKind Kind { get; set; }
    public string? Phase { get; set; }
    public required string Sponsor { get; set; }
    public required string PrincipalInvestigator { get; set; }
    public string? CoordinatorContact { get; set; }
    public StudyStatus Status { get; set; } = StudyStatus.SettingUp;
    public int TargetRecruits { get; set; }
    public required string ConsentVersion { get; set; }
    public int? MinAge { get; set; }
    public int? MaxAge { get; set; }
    public StudySex Sex { get; set; }
    /// <summary>Booked procedure text that makes a patient worth a look (comma separated, any match), e.g. "colonoscopy, polypectomy".</summary>
    public string? ProcedureContains { get; set; }
    public string? Exclusions { get; set; }
    /// <summary>The study collects or uses Māori data: Māori consultation approval is needed before recruiting, and the CARE statement is shown.</summary>
    public bool MaoriData { get; set; }
    public string? CareStatement { get; set; }
    public string? DataGovernanceGroup { get; set; }
    /// <summary>What staff should know when they open the record of a participant (shown on the banner).</summary>
    public string? BannerNote { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

public sealed class Approval
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public ApprovalKind Kind { get; set; }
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

public sealed class Participant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public Guid PatientId { get; set; }
    public required string StudyNumber { get; set; }
    public ParticipantStatus Status { get; set; } = ParticipantStatus.Screening;
    public string? Arm { get; set; }
    public string? ConsentVersion { get; set; }
    public DateOnly? ConsentedOn { get; set; }
    public ConsentMethod? Method { get; set; }
    public string? ConsentTakenBy { get; set; }
    public bool FutureContact { get; set; }
    public bool SamplesForFutureUse { get; set; }
    public DateOnly? EnrolledOn { get; set; }
    public DateOnly? EndedOn { get; set; }
    public WithdrawScope? Scope { get; set; }
    public string? EndReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A patient's answer to "Are you happy to be contacted about research?" – a "No" keeps them out of every eligible-patient search.</summary>
public sealed class ContactPreference
{
    public Guid PatientId { get; set; }
    public bool Happy { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

public sealed class Publication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string Title { get; set; }
    public string? Journal { get; set; }
    public int Year { get; set; }
    public string? Doi { get; set; }
    public bool MaoriAcknowledged { get; set; }
    public bool SharedWithParticipants { get; set; }
    public bool SharedWithCommunity { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

public sealed class StdSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }
public sealed class StdCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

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
public enum PaidBy { Sponsor = 1, Hospital = 2 }
public enum VisitStatus { Due = 1, Done = 2, Missed = 3, Cancelled = 4 }

/// <summary>One visit in a study's protocol schedule: day N after enrolment, with a window either side.</summary>
public sealed class ScheduleVisit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string Name { get; set; }
    public int Day { get; set; }
    public int WindowBefore { get; set; }
    public int WindowAfter { get; set; }
    public List<ScheduleItem> Items { get; set; } = [];
}

public sealed class ScheduleItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ScheduleVisitId { get; set; }
    public required string Item { get; set; }
    public PaidBy PaidBy { get; set; }
    public decimal Price { get; set; }
}

public sealed class StudyVisit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? ScheduleVisitId { get; set; }
    public required string Name { get; set; }
    public DateOnly Due { get; set; }
    public DateOnly WindowFrom { get; set; }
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
    public required string Item { get; set; }
    public PaidBy PaidBy { get; set; }
    public decimal Price { get; set; }
    public bool Done { get; set; }
}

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

public sealed class StdDbContextFactory : IDesignTimeDbContextFactory<StdDbContext> { public StdDbContext CreateDbContext(string[] args) => new(StdDb.Design<StdDbContext>(StdDbContext.Schema)); }
public sealed class StvDbContextFactory : IDesignTimeDbContextFactory<StvDbContext> { public StvDbContext CreateDbContext(string[] args) => new(StdDb.Design<StvDbContext>(StvDbContext.Schema)); }
