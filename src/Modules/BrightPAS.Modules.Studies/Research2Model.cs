using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Studies;

// Research 2 (0.89.0, ADR 0106): adverse events to sponsor and regulator, trial medicines (separate stock, blinded kits, returns,
// unblinding), samples and biobank, research finance (budgets, sponsor invoices, grant costing), and research data (sponsor exports,
// monitor access, trusted research environment, OMOP). Five licences, each needing "studies".

public sealed class TrialSafetyModule : IPasModule
{
    public const string Id = "trialsafety";
    public ModuleManifest Manifest { get; } = new(Id, "Trial adverse events", typeof(TrialSafetyModule).Assembly.GetName().Version ?? new Version(0, 0), TsafDbContext.Schema, [StudiesModule.Id],
        "Adverse events in research participants: seriousness, causality and expectedness, sponsor (24 hours) and regulator (7 or 15 days – Medsafe, TGA, MHRA, FDA) clocks, reports and follow-ups.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<TsafDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, TsafDbContext.Schema));
        services.AddScoped<AdverseEventService>();
    }
}

public sealed class TrialMedsModule : IPasModule
{
    public const string Id = "trialmeds";
    public ModuleManifest Manifest { get; } = new(Id, "Trial medicines", typeof(TrialMedsModule).Assembly.GetName().Version ?? new Version(0, 0), TmedDbContext.Schema, [StudiesModule.Id],
        "Trial medicines kept apart from hospital stock: kits received by number, blinded labels, dispensing a kit to a participant, returns and accountability, temperature excursions and emergency unblinding.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<TmedDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, TmedDbContext.Schema));
        services.AddScoped<TrialMedService>();
    }
}

public sealed class BiobankModule : IPasModule
{
    public const string Id = "biobank";
    public ModuleManifest Manifest { get; } = new(Id, "Samples and biobank", typeof(BiobankModule).Assembly.GetName().Version ?? new Version(0, 0), BioDbContext.Schema, [StudiesModule.Id],
        "Research samples from collection to storage to use: freezer, rack, box and position, consent rules for future use, movements, shipping and destruction when consent is withdrawn.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<BioDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, BioDbContext.Schema));
        services.AddScoped<BiobankService>();
    }
}

public sealed class ResearchFinanceModule : IPasModule
{
    public const string Id = "researchfinance";
    public ModuleManifest Manifest { get; } = new(Id, "Research finance", typeof(ResearchFinanceModule).Assembly.GetName().Version ?? new Version(0, 0), RfinDbContext.Schema, [StudiesModule.Id, StudyVisitsModule.Id],
        "Study budgets and grant costing, budget against actual, and sponsor invoices made from the sponsor-paid study visit items done.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RfinDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RfinDbContext.Schema));
        services.AddScoped<ResearchFinanceService>();
    }
}

public sealed class ResearchDataModule : IPasModule
{
    public const string Id = "researchdata";
    public ModuleManifest Manifest { get; } = new(Id, "Research data", typeof(ResearchDataModule).Assembly.GetName().Version ?? new Version(0, 0), RdatDbContext.Schema, [StudiesModule.Id],
        "Sponsor exports (REDCap and CDISC ODM for Medidata), time-limited monitor access to one study, a trusted research environment for counts without patient-level data, and OMOP exports.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RdatDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RdatDbContext.Schema));
        services.AddScoped<ResearchDataService>();
    }
}

// ------------------------------------------------------------------ adverse events
public enum AeSeverity { Mild = 1, Moderate = 2, Severe = 3, LifeThreatening = 4, Death = 5 }
public enum Causality { NotRelated = 1, Unlikely = 2, Possible = 3, Probable = 4, Definite = 5 }
public enum AeOutcome { Ongoing = 1, Recovered = 2, RecoveredWithSequelae = 3, Fatal = 4, Unknown = 5 }
public enum Regulator { Medsafe = 1, Tga = 2, Mhra = 3, Fda = 4, Ema = 5 }
public enum ReportTo { Sponsor = 1, Regulator = 2, Ethics = 3 }
/// <summary>CIOMS I questions 20–21: did the reaction stop when the medicine stopped / come back when it restarted.</summary>
public enum YesNoNa { Unknown = 0, Yes = 1, No = 2, NotApplicable = 3 }

public sealed class AdverseEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid StudyId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid PatientId { get; set; }
    public required string Term { get; set; }
    public string? Description { get; set; }
    public DateOnly Onset { get; set; }
    public DateTimeOffset AwareAt { get; set; }
    public AeSeverity Severity { get; set; }
    /// <summary>Serious: death, life-threatening, hospital stay, disability, birth defect or important medical event.</summary>
    public bool Serious { get; set; }
    public string? SeriousReason { get; set; }
    public Causality Causality { get; set; }
    public bool Expected { get; set; }
    public AeOutcome Outcome { get; set; } = AeOutcome.Ongoing;
    public DateOnly? ResolvedOn { get; set; }
    public string? ActionTaken { get; set; }
    public Regulator? Regulator { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
    public List<AeReport> Reports { get; set; } = [];
    // CIOMS I details (0.90): the suspect medicine, therapy dates, dechallenge/rechallenge, other medicines and history.
    public string? SuspectDrug { get; set; }
    public string? Dose { get; set; }
    public string? Route { get; set; }
    public string? Indication { get; set; }
    public DateOnly? TherapyFrom { get; set; }
    public DateOnly? TherapyTo { get; set; }
    public YesNoNa Dechallenge { get; set; }
    public YesNoNa Rechallenge { get; set; }
    public string? Concomitant { get; set; }
    public string? History { get; set; }
}

public sealed class AeReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public ReportTo To { get; set; }
    public bool FollowUp { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public string? Reference { get; set; }
    public required string SentBy { get; set; }
    /// <summary>How it went (0.90): Email, Outlook draft, CARM web form, Ethics RM, EFT, sponsor portal, other.</summary>
    public string? Method { get; set; }
    public string? Recipient { get; set; }
}

public sealed class TsafCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class TsafDbContext(DbContextOptions<TsafDbContext> options) : DbContext(options)
{
    public const string Schema = "tsaf";
    public DbSet<AdverseEvent> Events => Set<AdverseEvent>();
    public DbSet<AeReport> Reports => Set<AeReport>();
    public DbSet<TsafCounter> Counter => Set<TsafCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<AdverseEvent>(e =>
        {
            e.ToTable("Events"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.StudyId, x.Onset }); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Description).HasMaxLength(2000); e.Property(x => x.ActionTaken).HasMaxLength(500);
            e.Property(x => x.SuspectDrug).HasMaxLength(200); e.Property(x => x.Dose).HasMaxLength(100); e.Property(x => x.Route).HasMaxLength(60); e.Property(x => x.Indication).HasMaxLength(200);
            e.Property(x => x.Dechallenge).HasConversion<string>().HasMaxLength(14); e.Property(x => x.Rechallenge).HasConversion<string>().HasMaxLength(14);
            e.Property(x => x.Concomitant).HasMaxLength(1000); e.Property(x => x.History).HasMaxLength(1000);
            e.HasMany(x => x.Reports).WithOne().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<AeReport>(e => { e.ToTable("Reports"); e.Property(x => x.Reference).HasMaxLength(100); e.Property(x => x.Method).HasMaxLength(30); e.Property(x => x.Recipient).HasMaxLength(200); });
        b.Entity<TsafCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new TsafCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ trial medicines
public enum KitStatus { InStock = 1, Quarantined = 2, Dispensed = 3, Returned = 4, Destroyed = 5, Expired = 6 }

public sealed class TrialKit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string KitNumber { get; set; }
    /// <summary>What the label says – the same for every arm (for example "BOWEL-PREP study medicine, kit 1042").</summary>
    public required string BlindedLabel { get; set; }
    /// <summary>The real treatment, hidden: shown only through an audited emergency unblinding.</summary>
    public required string Treatment { get; set; }
    public string? Lot { get; set; }
    public DateOnly? Expiry { get; set; }
    public int Units { get; set; }
    public required string Location { get; set; }
    public KitStatus Status { get; set; } = KitStatus.InStock;
    public Guid? ParticipantId { get; set; }
    public Guid? PatientId { get; set; }
    public DateTimeOffset? DispensedAt { get; set; }
    public string? DispensedBy { get; set; }
    public int? UnitsReturned { get; set; }
    public DateTimeOffset? ReturnedAt { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public required string ReceivedBy { get; set; }
}

public sealed class Excursion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string Location { get; set; }
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public decimal MaxTemp { get; set; }
    public int KitsQuarantined { get; set; }
    public string? SponsorDecision { get; set; }
    public required string RecordedBy { get; set; }
}

public sealed class Unblinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KitId { get; set; }
    public Guid? ParticipantId { get; set; }
    public required string Reason { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class TmedDbContext(DbContextOptions<TmedDbContext> options) : DbContext(options)
{
    public const string Schema = "tmed";
    public DbSet<TrialKit> Kits => Set<TrialKit>();
    public DbSet<Excursion> Excursions => Set<Excursion>();
    public DbSet<Unblinding> Unblindings => Set<Unblinding>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<TrialKit>(e =>
        {
            e.ToTable("Kits"); e.HasIndex(x => new { x.StudyId, x.KitNumber }).IsUnique(); e.HasIndex(x => x.ParticipantId);
            e.Property(x => x.KitNumber).HasMaxLength(40); e.Property(x => x.Lot).HasMaxLength(40); e.Property(x => x.Location).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(500);
        });
        b.Entity<Excursion>(e => { e.ToTable("Excursions"); e.HasIndex(x => x.StudyId); e.Property(x => x.MaxTemp).HasPrecision(5, 1); e.Property(x => x.SponsorDecision).HasMaxLength(500); });
        b.Entity<Unblinding>(e => { e.ToTable("Unblindings"); e.HasIndex(x => x.KitId); e.Property(x => x.Reason).HasMaxLength(500); });
    }
}

// ------------------------------------------------------------------ biobank
public enum SampleKind { Blood = 1, Serum = 2, Plasma = 3, Tissue = 4, Stool = 5, Urine = 6, Dna = 7, Other = 8 }
public enum SampleStatus { Stored = 1, Out = 2, Used = 3, Shipped = 4, Destroyed = 5, ToDestroy = 6 }

public sealed class Sample
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Barcode { get; set; }
    public Guid StudyId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid PatientId { get; set; }
    public SampleKind Kind { get; set; }
    public decimal? Volume { get; set; }
    public string? Unit { get; set; }
    public DateTimeOffset CollectedAt { get; set; }
    public required string CollectedBy { get; set; }
    /// <summary>Kept for future research (beyond this study) – needs the participant's consent for samples for future use.</summary>
    public bool FutureUse { get; set; }
    public string? Freezer { get; set; }
    public string? Rack { get; set; }
    public string? Box { get; set; }
    public string? Position { get; set; }
    public SampleStatus Status { get; set; } = SampleStatus.Stored;
    public List<SampleMove> Moves { get; set; } = [];
}

public sealed class SampleMove
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SampleId { get; set; }
    public SampleStatus To { get; set; }
    public string? Where { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class BioDbContext(DbContextOptions<BioDbContext> options) : DbContext(options)
{
    public const string Schema = "bio";
    public DbSet<Sample> Samples => Set<Sample>();
    public DbSet<SampleMove> Moves => Set<SampleMove>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Sample>(e =>
        {
            e.ToTable("Samples"); e.HasIndex(x => x.Barcode).IsUnique(); e.HasIndex(x => x.ParticipantId); e.HasIndex(x => x.PatientId);
            e.HasIndex(x => new { x.Freezer, x.Rack, x.Box, x.Position });
            e.Property(x => x.Barcode).HasMaxLength(40); e.Property(x => x.Volume).HasPrecision(9, 2); e.Property(x => x.Unit).HasMaxLength(10);
            e.Property(x => x.Freezer).HasMaxLength(40); e.Property(x => x.Rack).HasMaxLength(20); e.Property(x => x.Box).HasMaxLength(20); e.Property(x => x.Position).HasMaxLength(10);
            e.HasMany(x => x.Moves).WithOne().HasForeignKey(x => x.SampleId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<SampleMove>(e => { e.ToTable("Moves"); e.Property(x => x.Where).HasMaxLength(200); e.Property(x => x.Note).HasMaxLength(500); });
    }
}

// ------------------------------------------------------------------ research finance
public enum BudgetKind { PerParticipant = 1, PerVisit = 2, Fixed = 3, Overhead = 4 }
public enum InvoiceStatus { Draft = 1, Sent = 2, Paid = 3, Cancelled = 4 }

public sealed class BudgetLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string Item { get; set; }
    public BudgetKind Kind { get; set; }
    public decimal Amount { get; set; }
    public int Quantity { get; set; } = 1;
    /// <summary>Grant or funder this line is charged to (blank = the sponsor).</summary>
    public string? Funder { get; set; }
}

public sealed class SponsorInvoice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid StudyId { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public decimal Total { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateOnly? PaidOn { get; set; }
    public List<SponsorInvoiceLine> Lines { get; set; } = [];
}

public sealed class SponsorInvoiceLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }
    /// <summary>The study visit item billed (stv.VisitItems) – each is billed once.</summary>
    public Guid VisitItemId { get; set; }
    public required string StudyNumber { get; set; }
    public required string Visit { get; set; }
    public required string Item { get; set; }
    public DateOnly DoneOn { get; set; }
    public decimal Amount { get; set; }
}

public sealed class RfinCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class RfinDbContext(DbContextOptions<RfinDbContext> options) : DbContext(options)
{
    public const string Schema = "rfin";
    public DbSet<BudgetLine> Budget => Set<BudgetLine>();
    public DbSet<SponsorInvoice> Invoices => Set<SponsorInvoice>();
    public DbSet<SponsorInvoiceLine> Lines => Set<SponsorInvoiceLine>();
    public DbSet<RfinCounter> Counter => Set<RfinCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<BudgetLine>(e => { e.ToTable("Budget"); e.HasIndex(x => x.StudyId); e.Property(x => x.Amount).HasPrecision(12, 2); });
        b.Entity<SponsorInvoice>(e =>
        {
            e.ToTable("Invoices"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.StudyId); e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Total).HasPrecision(12, 2);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<SponsorInvoiceLine>(e => { e.ToTable("InvoiceLines"); e.HasIndex(x => x.VisitItemId); e.Property(x => x.Amount).HasPrecision(12, 2); e.Property(x => x.StudyNumber).HasMaxLength(30); e.Property(x => x.Visit).HasMaxLength(100); });
        b.Entity<RfinCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new RfinCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ research data
public enum TreStatus { Requested = 1, Approved = 2, Declined = 3, Closed = 4 }

/// <summary>A sponsor's monitor (a BrightPAS user) allowed to see one study's participants, visits and adverse events until a date.</summary>
public sealed class MonitorGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public required string UserName { get; set; }
    public required string Organisation { get; set; }
    public DateOnly Until { get; set; }
    public bool Revoked { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
    public required string GrantedBy { get; set; }
}

/// <summary>An analysis project in the trusted research environment: counts only, small numbers hidden, nothing patient-level leaves.</summary>
public sealed class TreProject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Title { get; set; }
    public required string Purpose { get; set; }
    public string? EthicsReference { get; set; }
    public Guid? StudyId { get; set; }
    public required string Researcher { get; set; }
    public TreStatus Status { get; set; } = TreStatus.Requested;
    public DateOnly? Until { get; set; }
    public string? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public int Queries { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
}

public sealed class RdatDbContext(DbContextOptions<RdatDbContext> options) : DbContext(options)
{
    public const string Schema = "rdat";
    public DbSet<MonitorGrant> Monitors => Set<MonitorGrant>();
    public DbSet<TreProject> Projects => Set<TreProject>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => StdDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<MonitorGrant>(e => { e.ToTable("Monitors"); e.HasIndex(x => new { x.UserName, x.StudyId }); e.Property(x => x.UserName).HasMaxLength(100); });
        b.Entity<TreProject>(e => { e.ToTable("Projects"); e.HasIndex(x => x.Researcher); e.Property(x => x.Purpose).HasMaxLength(2000); e.Property(x => x.EthicsReference).HasMaxLength(100); e.Property(x => x.Researcher).HasMaxLength(100); });
    }
}

public sealed class TsafDbContextFactory : IDesignTimeDbContextFactory<TsafDbContext> { public TsafDbContext CreateDbContext(string[] args) => new(StdDb.Design<TsafDbContext>(TsafDbContext.Schema)); }
public sealed class TmedDbContextFactory : IDesignTimeDbContextFactory<TmedDbContext> { public TmedDbContext CreateDbContext(string[] args) => new(StdDb.Design<TmedDbContext>(TmedDbContext.Schema)); }
public sealed class BioDbContextFactory : IDesignTimeDbContextFactory<BioDbContext> { public BioDbContext CreateDbContext(string[] args) => new(StdDb.Design<BioDbContext>(BioDbContext.Schema)); }
public sealed class RfinDbContextFactory : IDesignTimeDbContextFactory<RfinDbContext> { public RfinDbContext CreateDbContext(string[] args) => new(StdDb.Design<RfinDbContext>(RfinDbContext.Schema)); }
public sealed class RdatDbContextFactory : IDesignTimeDbContextFactory<RdatDbContext> { public RdatDbContext CreateDbContext(string[] args) => new(StdDb.Design<RdatDbContext>(RdatDbContext.Schema)); }
