using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Equity;

// Equity, funding and workplace (0.82.0, ADR 0099): funding eligibility and non-resident billing, Māori and Pacific equity
// (whānau, iwi, ethnicity quality, equity reporting), Australian private billing (Prescribed List, HICAPS/Tyro, PBS), ward audits on a
// tablet, visitor sign-in with outbreak limits, and staff health (vaccinations, exposures, mask fit tests). Each is its own licence.

public sealed class EligibilityModule : IPasModule
{
    public const string Id = "eligibility";
    public ModuleManifest Manifest { get; } = new(Id, "Funding eligibility and non-resident billing", typeof(EligibilityModule).Assembly.GetName().Version ?? new Version(0, 0), EligDbContext.Schema, [],
        "Checks whether a patient is eligible for publicly funded care (NZ Eligibility Direction categories), keeps the evidence and expiry, and runs billing for tourists and non-residents: travel insurer, guarantee of payment, deposits.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EligDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EligDbContext.Schema));
        services.AddScoped<EligibilityService>();
    }
}

public sealed class EquityModule : IPasModule
{
    public const string Id = "equity";
    public ModuleManifest Manifest { get; } = new(Id, "Māori and Pacific health equity", typeof(EquityModule).Assembly.GetName().Version ?? new Version(0, 0), EqDbContext.Schema, [],
        "Whānau contacts and their roles, iwi affiliation, ethnicity recorded to HISO 10001 with a data quality check, and equity reports by prioritised ethnicity.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EqDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EqDbContext.Schema));
        services.AddScoped<EquityService>();
    }
}

public sealed class AuBillingModule : IPasModule
{
    public const string Id = "aubilling";
    public ModuleManifest Manifest { get; } = new(Id, "Australian private billing", typeof(AuBillingModule).Assembly.GetName().Version ?? new Version(0, 0), AubDbContext.Schema, [],
        "Prescribed List (prostheses) items used in theatre with benefits, health fund claims on HICAPS or Tyro terminals (results imported from file), and PBS dispensing with co-payments and the safety net.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AubDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AubDbContext.Schema));
        services.AddScoped<AuBillingService>();
    }
}

public sealed class WardAuditsModule : IPasModule
{
    public const string Id = "wardaudits";
    public ModuleManifest Manifest { get; } = new(Id, "Ward audits", typeof(WardAuditsModule).Assembly.GetName().Version ?? new Version(0, 0), WaDbContext.Schema, [],
        "Hand hygiene (5 moments), chart and ward environment audits done on a tablet, with scores by ward and month, actions to follow up, and a hand hygiene export.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<WaDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, WaDbContext.Schema));
        services.AddScoped<WardAuditService>();
    }
}

public sealed class VisitorsModule : IPasModule
{
    public const string Id = "visitors";
    public ModuleManifest Manifest { get; } = new(Id, "Visitor sign-in", typeof(VisitorsModule).Assembly.GetName().Version ?? new Version(0, 0), VisDbContext.Schema, [],
        "Visitors sign in and out at the desk, with visiting hours, limits per patient and per ward, stricter limits during an outbreak, health screening questions and a visitor list for contact tracing.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<VisDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, VisDbContext.Schema));
        services.AddScoped<VisitorService>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<IActiveOutbreaks, NoOutbreaks>(services);
    }
}

public sealed class StaffHealthModule : IPasModule
{
    public const string Id = "staffhealth";
    public ModuleManifest Manifest { get; } = new(Id, "Staff health", typeof(StaffHealthModule).Assembly.GetName().Version ?? new Version(0, 0), ShDbContext.Schema, [],
        "Occupational health: staff vaccinations and immunity with due dates, needlestick and blood or body fluid exposures with follow-up blood tests, and mask fit testing. Seen only by occupational health; staff see their own.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<ShDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, ShDbContext.Schema));
        services.AddScoped<StaffHealthService>();
    }
}

// ------------------------------------------------------------------ eligibility
/// <summary>The NZ Health and Disability Services Eligibility Direction 2011 categories (plus the reciprocal and not-eligible cases).</summary>
public enum EligibilityBasis
{
    Citizen = 1, ResidentVisa = 2, AustralianResident = 3, WorkVisaTwoYears = 4, InterimVisa = 5, RefugeeOrProtected = 6, TraffickingVictim = 7,
    ChildOfEligible = 8, ScholarshipStudent = 9, ReciprocalUk = 10, ReciprocalAustralia = 11, NotEligible = 12, Unknown = 13,
}
public enum EligibilityOutcome { Eligible = 1, ImmediatelyNecessaryOnly = 2, NotEligible = 3, NeedsEvidence = 4 }
public enum NonResidentStatus { Quote = 1, AwaitingGuarantee = 2, Guaranteed = 3, DepositPaid = 4, Invoiced = 5, Paid = 6, Cancelled = 7 }

public sealed class EligibilityCheck
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public EligibilityBasis Basis { get; set; }
    public EligibilityOutcome Outcome { get; set; }
    public required string Evidence { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly? VisaExpires { get; set; }
    public DateOnly CheckedOn { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public string? Notes { get; set; }
    public required string CheckedBy { get; set; }
    public DateTimeOffset At { get; set; }
}

public sealed class NonResidentAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public required string Treatment { get; set; }
    public string? Country { get; set; }
    public string? Insurer { get; set; }
    public string? PolicyNumber { get; set; }
    public string? InsurerContact { get; set; }
    public string? GuaranteeRef { get; set; }
    public decimal Estimate { get; set; }
    public decimal Deposit { get; set; }
    public decimal DepositPaid { get; set; }
    public decimal Invoiced { get; set; }
    public decimal Paid { get; set; }
    public NonResidentStatus Status { get; set; }
    public bool AccCovered { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class EligCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class EligDbContext(DbContextOptions<EligDbContext> options) : DbContext(options)
{
    public const string Schema = "elig";
    public DbSet<EligibilityCheck> Checks => Set<EligibilityCheck>();
    public DbSet<NonResidentAccount> Accounts => Set<NonResidentAccount>();
    public DbSet<EligCounter> Counter => Set<EligCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EqtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<EligibilityCheck>(e => { e.ToTable("Checks"); e.HasIndex(x => new { x.PatientId, x.CheckedOn }); e.Property(x => x.Notes).HasMaxLength(1000); });
        b.Entity<NonResidentAccount>(e =>
        {
            e.ToTable("Accounts"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.Property(x => x.Notes).HasMaxLength(1000);
            foreach (var p in new[] { nameof(NonResidentAccount.Estimate), nameof(NonResidentAccount.Deposit), nameof(NonResidentAccount.DepositPaid), nameof(NonResidentAccount.Invoiced), nameof(NonResidentAccount.Paid) }) e.Property(p).HasPrecision(12, 2);
        });
        b.Entity<EligCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new EligCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ equity
public enum WhanauRole { SupportPerson = 1, DecisionMaker = 2, Kaumatua = 3, Interpreter = 4, Emergency = 5, Other = 6 }

public sealed class WhanauContact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Name { get; set; }
    public required string Relationship { get; set; }
    public WhanauRole Role { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Iwi { get; set; }
    public bool IsPrimary { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

public sealed class IwiAffiliation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Iwi { get; set; }
    public string? Hapu { get; set; }
    public string? Marae { get; set; }
    public int Order { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>When and how a patient's ethnicity was last confirmed with them (HISO 10001: the person identifies their own ethnicity).</summary>
public sealed class EthnicityReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public bool SelfIdentified { get; set; }
    public required string Method { get; set; }
    public DateOnly ReviewedOn { get; set; }
    public required string By { get; set; }
}

public sealed class EqDbContext(DbContextOptions<EqDbContext> options) : DbContext(options)
{
    public const string Schema = "eq";
    public DbSet<WhanauContact> Whanau => Set<WhanauContact>();
    public DbSet<IwiAffiliation> Iwi => Set<IwiAffiliation>();
    public DbSet<EthnicityReview> Reviews => Set<EthnicityReview>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EqtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<WhanauContact>(e => { e.ToTable("Whanau"); e.HasIndex(x => x.PatientId); e.Property(x => x.Notes).HasMaxLength(1000); });
        b.Entity<IwiAffiliation>(e => { e.ToTable("Iwi"); e.HasIndex(x => x.PatientId); });
        b.Entity<EthnicityReview>(e => { e.ToTable("EthnicityReviews"); e.HasIndex(x => new { x.PatientId, x.ReviewedOn }); });
    }
}

// ------------------------------------------------------------------ Australian private billing
public enum FundTerminal { Hicaps = 1, Tyro = 2, MedicareEasyclaim = 3 }
public enum TerminalStatus { Pending = 1, Approved = 2, Declined = 3, Cancelled = 4 }

/// <summary>An item on the Prescribed List of Medical Devices and Human Tissue Products (the old Prostheses List).</summary>
public sealed class PlItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string BillingCode { get; set; }
    public required string Name { get; set; }
    public required string Sponsor { get; set; }
    public required string Group { get; set; }
    public decimal Benefit { get; set; }
    public bool IsDemo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PlUse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid ItemId { get; set; }
    public required string BillingCode { get; set; }
    public DateOnly UsedOn { get; set; }
    public int Quantity { get; set; } = 1;
    public string? Serial { get; set; }
    public string? Surgeon { get; set; }
    public decimal Benefit { get; set; }
    public string? ClaimRef { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class TerminalClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public FundTerminal Terminal { get; set; }
    public required string Fund { get; set; }
    public required string MemberNumber { get; set; }
    public string? MemberRef { get; set; }
    public required string Items { get; set; }
    public decimal Fee { get; set; }
    public decimal Benefit { get; set; }
    public decimal Gap { get; set; }
    public TerminalStatus Status { get; set; }
    public string? ResponseCode { get; set; }
    public string? ResponseText { get; set; }
    public string? TerminalRef { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    public DateTimeOffset? AnsweredAt { get; set; }
}

public sealed class PbsDispense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string PbsCode { get; set; }
    public required string Medicine { get; set; }
    public int Quantity { get; set; }
    public int Repeats { get; set; }
    public bool Concessional { get; set; }
    public bool SafetyNet { get; set; }
    public decimal Dpmq { get; set; }
    public decimal PatientCharge { get; set; }
    public decimal Government { get; set; }
    public DateOnly DispensedOn { get; set; }
    public required string By { get; set; }
}

public sealed class AubSetting { public required string Key { get; set; } public required string Value { get; set; } }
public sealed class AubCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class AubDbContext(DbContextOptions<AubDbContext> options) : DbContext(options)
{
    public const string Schema = "aub";
    public DbSet<PlItem> Items => Set<PlItem>();
    public DbSet<PlUse> Uses => Set<PlUse>();
    public DbSet<TerminalClaim> Claims => Set<TerminalClaim>();
    public DbSet<PbsDispense> Pbs => Set<PbsDispense>();
    public DbSet<AubSetting> Settings => Set<AubSetting>();
    public DbSet<AubCounter> Counter => Set<AubCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EqtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<PlItem>(e => { e.ToTable("PlItems"); e.HasIndex(x => x.BillingCode).IsUnique(); e.Property(x => x.Benefit).HasPrecision(12, 2); e.Property(x => x.BillingCode).HasMaxLength(20); });
        b.Entity<PlUse>(e => { e.ToTable("PlUses"); e.HasIndex(x => x.PatientId); e.Property(x => x.Benefit).HasPrecision(12, 2); e.HasOne<PlItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<TerminalClaim>(e =>
        {
            e.ToTable("TerminalClaims"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Fee).HasPrecision(12, 2); e.Property(x => x.Benefit).HasPrecision(12, 2); e.Property(x => x.Gap).HasPrecision(12, 2); e.Property(x => x.Items).HasMaxLength(1000);
        });
        b.Entity<PbsDispense>(e =>
        {
            e.ToTable("PbsDispenses"); e.HasIndex(x => new { x.PatientId, x.DispensedOn });
            e.Property(x => x.Dpmq).HasPrecision(12, 2); e.Property(x => x.PatientCharge).HasPrecision(12, 2); e.Property(x => x.Government).HasPrecision(12, 2);
        });
        b.Entity<AubSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); });
        b.Entity<AubCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new AubCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ ward audits
public enum AuditAnswer { Yes = 1, No = 2, NotApplicable = 3 }
public enum HhAction { Rub = 1, Wash = 2, Missed = 3 }
public enum HhRole { Nurse = 1, Doctor = 2, AlliedHealth = 3, HealthcareAssistant = 4, Other = 5 }

public sealed class AuditRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public required string TemplateKey { get; set; }
    public required string Ward { get; set; }
    public required string Auditor { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public int Score { get; set; }
    public int Possible { get; set; }
    public string? Notes { get; set; }
}

public sealed class AuditResponse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public required string QuestionKey { get; set; }
    public AuditAnswer Answer { get; set; }
    public string? Comment { get; set; }
}

public sealed class HhObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public int Moment { get; set; }
    public HhRole Role { get; set; }
    public HhAction Action { get; set; }
    public bool Gloves { get; set; }
}

public sealed class AuditAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public required string Text { get; set; }
    public required string Owner { get; set; }
    public DateOnly DueOn { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? DoneBy { get; set; }
}

public sealed class WaCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class WaDbContext(DbContextOptions<WaDbContext> options) : DbContext(options)
{
    public const string Schema = "wa";
    public DbSet<AuditRun> Runs => Set<AuditRun>();
    public DbSet<AuditResponse> Responses => Set<AuditResponse>();
    public DbSet<HhObservation> Observations => Set<HhObservation>();
    public DbSet<AuditAction> Actions => Set<AuditAction>();
    public DbSet<WaCounter> Counter => Set<WaCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EqtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<AuditRun>(e => { e.ToTable("Runs"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Ward, x.StartedAt }); e.Property(x => x.Notes).HasMaxLength(1000); });
        b.Entity<AuditResponse>(e => { e.ToTable("Responses"); e.HasIndex(x => x.RunId); e.HasOne<AuditRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<HhObservation>(e => { e.ToTable("HandHygiene"); e.HasIndex(x => x.RunId); e.HasOne<AuditRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<AuditAction>(e => { e.ToTable("Actions"); e.HasIndex(x => x.RunId); e.HasIndex(x => x.DueOn); e.HasOne<AuditRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<WaCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new WaCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ visitors
public sealed class VisitRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Ward { get; set; }
    public TimeOnly OpenFrom { get; set; } = new(8, 0);
    public TimeOnly OpenTo { get; set; } = new(20, 0);
    public int MaxPerPatient { get; set; } = 2;
    public int MaxOnWard { get; set; } = 30;
    public int OutbreakMaxPerPatient { get; set; } = 1;
    public bool OutbreakOn { get; set; }
    public bool Screening { get; set; } = true;
    public string? Note { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

public sealed class Visit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Ward { get; set; }
    public Guid? PatientId { get; set; }
    public required string VisitorName { get; set; }
    public string? Phone { get; set; }
    public string? Relationship { get; set; }
    public DateTimeOffset In { get; set; }
    public DateTimeOffset? Out { get; set; }
    public bool Screened { get; set; }
    public bool Allowed { get; set; }
    public string? RefusedReason { get; set; }
    public bool OutsideHours { get; set; }
    public required string By { get; set; }
}

public sealed class VisDbContext(DbContextOptions<VisDbContext> options) : DbContext(options)
{
    public const string Schema = "vis";
    public DbSet<VisitRule> Rules => Set<VisitRule>();
    public DbSet<Visit> Visits => Set<Visit>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EqtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<VisitRule>(e => { e.ToTable("Rules"); e.HasIndex(x => x.Ward).IsUnique(); e.Property(x => x.Ward).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(500); });
        b.Entity<Visit>(e => { e.ToTable("Visits"); e.HasIndex(x => new { x.Ward, x.In }); e.HasIndex(x => x.PatientId); e.Property(x => x.Ward).HasMaxLength(100); });
    }
}

// ------------------------------------------------------------------ staff health
public enum Vaccine { Influenza = 1, Mmr = 2, HepatitisB = 3, Pertussis = 4, Varicella = 5, Covid19 = 6, Other = 7 }
public enum ExposureKind { Needlestick = 1, Sharps = 2, Splash = 3, Bite = 4, Scratch = 5, Other = 6 }
public enum FitResult { Pass = 1, Fail = 2 }

public sealed class StaffVaccination
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string StaffKey { get; set; }
    public required string StaffName { get; set; }
    public Vaccine Vaccine { get; set; }
    public string? Dose { get; set; }
    public DateOnly? GivenOn { get; set; }
    public bool Immune { get; set; }
    public bool Declined { get; set; }
    public string? DeclineReason { get; set; }
    public string? Evidence { get; set; }
    public DateOnly? NextDueOn { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class Exposure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public required string StaffKey { get; set; }
    public required string StaffName { get; set; }
    public DateTimeOffset HappenedAt { get; set; }
    public ExposureKind Kind { get; set; }
    public required string Location { get; set; }
    public required string Description { get; set; }
    public Guid? SourcePatientId { get; set; }
    public bool SourceKnown { get; set; }
    public bool FirstAidDone { get; set; }
    public string? AccClaim { get; set; }
    public bool Closed { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class ExposureFollowUp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExposureId { get; set; }
    public required string Step { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? DoneOn { get; set; }
    public string? Result { get; set; }
}

public sealed class FitTest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string StaffKey { get; set; }
    public required string StaffName { get; set; }
    public required string Mask { get; set; }
    public string? Size { get; set; }
    public required string Method { get; set; }
    public FitResult Result { get; set; }
    public int? FitFactor { get; set; }
    public DateOnly TestedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public required string Tester { get; set; }
}

public sealed class ShCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class ShDbContext(DbContextOptions<ShDbContext> options) : DbContext(options)
{
    public const string Schema = "sh";
    public DbSet<StaffVaccination> Vaccinations => Set<StaffVaccination>();
    public DbSet<Exposure> Exposures => Set<Exposure>();
    public DbSet<ExposureFollowUp> FollowUps => Set<ExposureFollowUp>();
    public DbSet<FitTest> FitTests => Set<FitTest>();
    public DbSet<ShCounter> Counter => Set<ShCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EqtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<StaffVaccination>(e => { e.ToTable("Vaccinations"); e.HasIndex(x => new { x.StaffKey, x.Vaccine }); e.HasIndex(x => x.NextDueOn); });
        b.Entity<Exposure>(e => { e.ToTable("Exposures"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.StaffKey); e.Property(x => x.Description).HasMaxLength(2000); });
        b.Entity<ExposureFollowUp>(e => { e.ToTable("ExposureFollowUps"); e.HasIndex(x => x.ExposureId); e.HasIndex(x => x.DueOn); e.HasOne<Exposure>().WithMany().HasForeignKey(x => x.ExposureId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<FitTest>(e => { e.ToTable("FitTests"); e.HasIndex(x => x.StaffKey); e.HasIndex(x => x.DueOn); });
        b.Entity<ShCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new ShCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ shared
internal static class EqtDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(200);
        foreach (var t in new[] { typeof(EligibilityBasis), typeof(EligibilityOutcome), typeof(NonResidentStatus), typeof(WhanauRole), typeof(FundTerminal), typeof(TerminalStatus),
            typeof(AuditAnswer), typeof(HhAction), typeof(HhRole), typeof(Vaccine), typeof(ExposureKind), typeof(FitResult) })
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

public sealed class EligDbContextFactory : IDesignTimeDbContextFactory<EligDbContext> { public EligDbContext CreateDbContext(string[] args) => new(EqtDb.Design<EligDbContext>(EligDbContext.Schema)); }
public sealed class EqDbContextFactory : IDesignTimeDbContextFactory<EqDbContext> { public EqDbContext CreateDbContext(string[] args) => new(EqtDb.Design<EqDbContext>(EqDbContext.Schema)); }
public sealed class AubDbContextFactory : IDesignTimeDbContextFactory<AubDbContext> { public AubDbContext CreateDbContext(string[] args) => new(EqtDb.Design<AubDbContext>(AubDbContext.Schema)); }
public sealed class WaDbContextFactory : IDesignTimeDbContextFactory<WaDbContext> { public WaDbContext CreateDbContext(string[] args) => new(EqtDb.Design<WaDbContext>(WaDbContext.Schema)); }
public sealed class VisDbContextFactory : IDesignTimeDbContextFactory<VisDbContext> { public VisDbContext CreateDbContext(string[] args) => new(EqtDb.Design<VisDbContext>(VisDbContext.Schema)); }
public sealed class ShDbContextFactory : IDesignTimeDbContextFactory<ShDbContext> { public ShDbContext CreateDbContext(string[] args) => new(EqtDb.Design<ShDbContext>(ShDbContext.Schema)); }
