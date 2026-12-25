using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Equity;

// Equity, funding and workplace (0.82.0, ADR 0099): funding eligibility and non-resident billing, Māori and Pacific equity
// (whānau, iwi, ethnicity quality, equity reporting), Australian private billing (Prescribed List, HICAPS/Tyro, PBS), ward audits on a
// tablet, visitor sign-in with outbreak limits, and staff health (vaccinations, exposures, mask fit tests). Each is its own licence.

/// <summary>The Funding eligibility and non-resident billing module. Checks whether a patient is eligible for publicly funded care (NZ Eligibility Direction categories), keeps the evidence and expiry, and runs billing for tourists and non-residents: travel insurer, guarantee of payment, deposits.</summary>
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

/// <summary>The Māori and Pacific health equity module. Whānau contacts and their roles, iwi affiliation, ethnicity recorded to HISO 10001 with a data quality check, and equity reports by prioritised ethnicity.</summary>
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

/// <summary>The Australian private billing module. Prescribed List (prostheses) items used in theatre with benefits, health fund claims on HICAPS or Tyro terminals (results imported from file), and PBS dispensing with co-payments and the safety net.</summary>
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

/// <summary>The Ward audits module. Hand hygiene (5 moments), chart and ward environment audits done on a tablet, with scores by ward and month, actions to follow up, and a hand hygiene export.</summary>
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

/// <summary>The Visitor sign-in module. Visitors sign in and out at the desk, with visiting hours, limits per patient and per ward, stricter limits during an outbreak, health screening questions and a visitor list for contact tracing.</summary>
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

/// <summary>The Staff health module. Occupational health: staff vaccinations and immunity with due dates, needlestick and blood or body fluid exposures with follow-up blood tests, and mask fit testing. Seen only by occupational health; staff see their own.</summary>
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
/// <summary>Choices for EligibilityCheck.Outcome.</summary>
public enum EligibilityOutcome { Eligible = 1, ImmediatelyNecessaryOnly = 2, NotEligible = 3, NeedsEvidence = 4 }
/// <summary>Choices for NonResidentAccount.Status.</summary>
public enum NonResidentStatus { Quote = 1, AwaitingGuarantee = 2, Guaranteed = 3, DepositPaid = 4, Invoiced = 5, Paid = 6, Cancelled = 7 }

/// <summary>A check of whether a patient can have publicly funded care.</summary>
public sealed class EligibilityCheck
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Reason they are eligible, or not.</summary>
    public EligibilityBasis Basis { get; set; }
    public EligibilityOutcome Outcome { get; set; }
    /// <summary>Document seen.</summary>
    public required string Evidence { get; set; }
    /// <summary>Number on the document.</summary>
    public string? DocumentNumber { get; set; }
    /// <summary>Date the visa ends.</summary>
    public DateOnly? VisaExpires { get; set; }
    public DateOnly CheckedOn { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public string? Notes { get; set; }
    public required string CheckedBy { get; set; }
    public DateTimeOffset At { get; set; }
}

/// <summary>The account of a patient who must pay because they are not eligible for public funding.</summary>
public sealed class NonResidentAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Treatment planned.</summary>
    public required string Treatment { get; set; }
    public string? Country { get; set; }
    /// <summary>Travel insurer.</summary>
    public string? Insurer { get; set; }
    /// <summary>Insurance policy number.</summary>
    public string? PolicyNumber { get; set; }
    /// <summary>Contact at the insurer.</summary>
    public string? InsurerContact { get; set; }
    /// <summary>Reference of the insurer's guarantee of payment.</summary>
    public string? GuaranteeRef { get; set; }
    /// <summary>Estimated cost.</summary>
    public decimal Estimate { get; set; }
    /// <summary>Deposit asked for.</summary>
    public decimal Deposit { get; set; }
    /// <summary>Deposit received.</summary>
    public decimal DepositPaid { get; set; }
    /// <summary>Amount invoiced.</summary>
    public decimal Invoiced { get; set; }
    /// <summary>Amount paid.</summary>
    public decimal Paid { get; set; }
    public NonResidentStatus Status { get; set; }
    /// <summary>True when ACC covers the injury.</summary>
    public bool AccCovered { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>The next reference number of the Funding eligibility and non-resident billing module (one row).</summary>
public sealed class EligCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Funding eligibility and non-resident billing module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for WhanauContact.Role and WhanauEdit.Role.</summary>
public enum WhanauRole { SupportPerson = 1, DecisionMaker = 2, Kaumatua = 3, Interpreter = 4, Emergency = 5, Other = 6 }

/// <summary>A whānau contact who supports the patient.</summary>
public sealed class WhanauContact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Name { get; set; }
    /// <summary>Relationship to the patient.</summary>
    public required string Relationship { get; set; }
    public WhanauRole Role { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    /// <summary>Iwi of the contact.</summary>
    public string? Iwi { get; set; }
    public bool IsPrimary { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>An iwi, hapū or marae the patient belongs to, given by the patient.</summary>
public sealed class IwiAffiliation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Iwi.</summary>
    public required string Iwi { get; set; }
    /// <summary>Hapū.</summary>
    public string? Hapu { get; set; }
    /// <summary>Marae.</summary>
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
    /// <summary>True when the patient gave their own ethnicity.</summary>
    public bool SelfIdentified { get; set; }
    /// <summary>How the patient was asked.</summary>
    public required string Method { get; set; }
    public DateOnly ReviewedOn { get; set; }
    public required string By { get; set; }
}

/// <summary>Database tables of the Māori and Pacific health equity module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for TerminalClaim.Terminal and TerminalClaimEdit.Terminal.</summary>
public enum FundTerminal { Hicaps = 1, Tyro = 2, MedicareEasyclaim = 3 }
/// <summary>Choices for TerminalClaim.Status.</summary>
public enum TerminalStatus { Pending = 1, Approved = 2, Declined = 3, Cancelled = 4 }

/// <summary>An item on the Prescribed List of Medical Devices and Human Tissue Products (the old Prostheses List).</summary>
public sealed class PlItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Prescribed List billing code.</summary>
    public required string BillingCode { get; set; }
    public required string Name { get; set; }
    /// <summary>Company that sponsors the item.</summary>
    public required string Sponsor { get; set; }
    /// <summary>Prescribed List group.</summary>
    public required string Group { get; set; }
    /// <summary>Amount the health fund must pay.</summary>
    public decimal Benefit { get; set; }
    /// <summary>True for example data, never the real list.</summary>
    public bool IsDemo { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A Prescribed List item (prosthesis) used for a patient, to be claimed from the health fund.</summary>
public sealed class PlUse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid ItemId { get; set; }
    /// <summary>Prescribed List billing code.</summary>
    public required string BillingCode { get; set; }
    public DateOnly UsedOn { get; set; }
    public int Quantity { get; set; } = 1;
    public string? Serial { get; set; }
    public string? Surgeon { get; set; }
    /// <summary>Amount the health fund must pay.</summary>
    public decimal Benefit { get; set; }
    /// <summary>Reference of the claim it went on.</summary>
    public string? ClaimRef { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

/// <summary>A claim sent through a health fund terminal at the desk, and its answer.</summary>
public sealed class TerminalClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Which terminal network; see the values.</summary>
    public FundTerminal Terminal { get; set; }
    /// <summary>Health fund name.</summary>
    public required string Fund { get; set; }
    /// <summary>The patient's fund member number.</summary>
    public required string MemberNumber { get; set; }
    /// <summary>The patient's position on the family card.</summary>
    public string? MemberRef { get; set; }
    /// <summary>Item codes claimed.</summary>
    public required string Items { get; set; }
    /// <summary>Total fee.</summary>
    public decimal Fee { get; set; }
    /// <summary>What the fund paid.</summary>
    public decimal Benefit { get; set; }
    /// <summary>What the patient pays.</summary>
    public decimal Gap { get; set; }
    public TerminalStatus Status { get; set; }
    /// <summary>Answer code from the terminal.</summary>
    public string? ResponseCode { get; set; }
    /// <summary>Answer text from the terminal.</summary>
    public string? ResponseText { get; set; }
    /// <summary>The terminal's own reference.</summary>
    public string? TerminalRef { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    public DateTimeOffset? AnsweredAt { get; set; }
}

/// <summary>An item dispensed under the Australian Pharmaceutical Benefits Scheme, with the price split.</summary>
public sealed class PbsDispense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>PBS item code.</summary>
    public required string PbsCode { get; set; }
    public required string Medicine { get; set; }
    public int Quantity { get; set; }
    /// <summary>Number of repeats allowed.</summary>
    public int Repeats { get; set; }
    /// <summary>True when the patient holds a concession card.</summary>
    public bool Concessional { get; set; }
    /// <summary>True when the patient has reached the PBS safety net.</summary>
    public bool SafetyNet { get; set; }
    /// <summary>Dispensed price for the maximum quantity (DPMQ).</summary>
    public decimal Dpmq { get; set; }
    /// <summary>What the patient pays.</summary>
    public decimal PatientCharge { get; set; }
    /// <summary>What the government pays.</summary>
    public decimal Government { get; set; }
    public DateOnly DispensedOn { get; set; }
    public required string By { get; set; }
}

/// <summary>One setting of the Australian private billing module: a name and its value.</summary>
public sealed class AubSetting { public required string Key { get; set; } public required string Value { get; set; } }
/// <summary>The next reference number of the Australian private billing module (one row).</summary>
public sealed class AubCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Australian private billing module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for AuditResponse.Answer and ResponseEdit.Answer.</summary>
public enum AuditAnswer { Yes = 1, No = 2, NotApplicable = 3 }
/// <summary>Choices for HhObservation.Action and ObservationEdit.Action.</summary>
public enum HhAction { Rub = 1, Wash = 2, Missed = 3 }
/// <summary>Choices for HhObservation.Role and ObservationEdit.Role.</summary>
public enum HhRole { Nurse = 1, Doctor = 2, AlliedHealth = 3, HealthcareAssistant = 4, Other = 5 }

/// <summary>One ward audit done with a template.</summary>
public sealed class AuditRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    /// <summary>Which audit.</summary>
    public required string TemplateKey { get; set; }
    public required string Ward { get; set; }
    /// <summary>Person who did it.</summary>
    public required string Auditor { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    /// <summary>Points scored.</summary>
    public int Score { get; set; }
    /// <summary>Points possible.</summary>
    public int Possible { get; set; }
    public string? Notes { get; set; }
}

/// <summary>One answer in a ward audit.</summary>
public sealed class AuditResponse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    /// <summary>Which question.</summary>
    public required string QuestionKey { get; set; }
    /// <summary>Yes, no or not applicable.</summary>
    public AuditAnswer Answer { get; set; }
    public string? Comment { get; set; }
}

/// <summary>One hand hygiene moment seen in an audit.</summary>
public sealed class HhObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    /// <summary>Which of the 5 moments.</summary>
    public int Moment { get; set; }
    public HhRole Role { get; set; }
    /// <summary>Rub, wash or missed.</summary>
    public HhAction Action { get; set; }
    /// <summary>True when gloves were worn.</summary>
    public bool Gloves { get; set; }
}

/// <summary>Something to fix after a ward audit.</summary>
public sealed class AuditAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public required string Text { get; set; }
    /// <summary>Person responsible.</summary>
    public required string Owner { get; set; }
    public DateOnly DueOn { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? DoneBy { get; set; }
}

/// <summary>The next reference number of the Ward audits module (one row).</summary>
public sealed class WaCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Ward audits module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Visiting hours and limits for a ward.</summary>
public sealed class VisitRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Ward { get; set; }
    /// <summary>Visiting starts.</summary>
    public TimeOnly OpenFrom { get; set; } = new(8, 0);
    /// <summary>Visiting ends.</summary>
    public TimeOnly OpenTo { get; set; } = new(20, 0);
    /// <summary>Most visitors for one patient at a time.</summary>
    public int MaxPerPatient { get; set; } = 2;
    /// <summary>Most visitors on the ward at a time.</summary>
    public int MaxOnWard { get; set; } = 30;
    /// <summary>Most visitors for one patient during an outbreak.</summary>
    public int OutbreakMaxPerPatient { get; set; } = 1;
    /// <summary>True when the outbreak limits apply.</summary>
    public bool OutbreakOn { get; set; }
    /// <summary>True when visitors answer health questions.</summary>
    public bool Screening { get; set; } = true;
    public string? Note { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A visitor signed in to see a patient.</summary>
public sealed class Visit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Ward { get; set; }
    public Guid? PatientId { get; set; }
    /// <summary>Name of the visitor.</summary>
    public required string VisitorName { get; set; }
    public string? Phone { get; set; }
    /// <summary>Relationship to the patient.</summary>
    public string? Relationship { get; set; }
    /// <summary>When they came in.</summary>
    public DateTimeOffset In { get; set; }
    /// <summary>When they left.</summary>
    public DateTimeOffset? Out { get; set; }
    /// <summary>True when the health questions were answered.</summary>
    public bool Screened { get; set; }
    /// <summary>True when they were let in.</summary>
    public bool Allowed { get; set; }
    /// <summary>Why they were not let in.</summary>
    public string? RefusedReason { get; set; }
    /// <summary>True when outside visiting hours.</summary>
    public bool OutsideHours { get; set; }
    public required string By { get; set; }
}

/// <summary>Database tables of the Visitor sign-in module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for StaffVaccination.Vaccine and VaccinationEdit.Vaccine.</summary>
public enum Vaccine { Influenza = 1, Mmr = 2, HepatitisB = 3, Pertussis = 4, Varicella = 5, Covid19 = 6, Other = 7 }
/// <summary>Choices for Exposure.Kind and ExposureEdit.Kind.</summary>
public enum ExposureKind { Needlestick = 1, Sharps = 2, Splash = 3, Bite = 4, Scratch = 5, Other = 6 }
/// <summary>Choices for FitTest.Result and FitTestEdit.Result.</summary>
public enum FitResult { Pass = 1, Fail = 2 }

/// <summary>A vaccination, immunity or refusal of a staff member.</summary>
public sealed class StaffVaccination
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Staff member's roster or sign-in id.</summary>
    public required string StaffKey { get; set; }
    /// <summary>Name of the staff member.</summary>
    public required string StaffName { get; set; }
    /// <summary>Which vaccine; see the values.</summary>
    public Vaccine Vaccine { get; set; }
    public string? Dose { get; set; }
    public DateOnly? GivenOn { get; set; }
    /// <summary>True when immunity was proven.</summary>
    public bool Immune { get; set; }
    /// <summary>True when the staff member refused.</summary>
    public bool Declined { get; set; }
    public string? DeclineReason { get; set; }
    /// <summary>Proof seen.</summary>
    public string? Evidence { get; set; }
    /// <summary>Date the next dose is due.</summary>
    public DateOnly? NextDueOn { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

/// <summary>A needlestick or other exposure of a staff member.</summary>
public sealed class Exposure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    /// <summary>Staff member's roster or sign-in id.</summary>
    public required string StaffKey { get; set; }
    /// <summary>Name of the staff member.</summary>
    public required string StaffName { get; set; }
    public DateTimeOffset HappenedAt { get; set; }
    public ExposureKind Kind { get; set; }
    public required string Location { get; set; }
    public required string Description { get; set; }
    /// <summary>The patient whose blood or fluid it was.</summary>
    public Guid? SourcePatientId { get; set; }
    /// <summary>True when the source patient is known.</summary>
    public bool SourceKnown { get; set; }
    /// <summary>True when first aid was given.</summary>
    public bool FirstAidDone { get; set; }
    /// <summary>ACC claim number.</summary>
    public string? AccClaim { get; set; }
    /// <summary>True when all follow-up is finished.</summary>
    public bool Closed { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

/// <summary>A blood test or other step after an exposure.</summary>
public sealed class ExposureFollowUp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExposureId { get; set; }
    /// <summary>What must be done.</summary>
    public required string Step { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? DoneOn { get; set; }
    /// <summary>Result of the step.</summary>
    public string? Result { get; set; }
}

/// <summary>A mask fit test of a staff member.</summary>
public sealed class FitTest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Staff member's roster or sign-in id.</summary>
    public required string StaffKey { get; set; }
    /// <summary>Name of the staff member.</summary>
    public required string StaffName { get; set; }
    /// <summary>Make and model of the mask.</summary>
    public required string Mask { get; set; }
    /// <summary>Size of the mask.</summary>
    public string? Size { get; set; }
    /// <summary>How it was tested.</summary>
    public required string Method { get; set; }
    /// <summary>Pass or fail.</summary>
    public FitResult Result { get; set; }
    /// <summary>Measured fit factor.</summary>
    public int? FitFactor { get; set; }
    public DateOnly TestedOn { get; set; }
    public DateOnly DueOn { get; set; }
    /// <summary>Person who tested.</summary>
    public required string Tester { get; set; }
}

/// <summary>The next reference number of the Staff health module (one row).</summary>
public sealed class ShCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Staff health module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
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

/// <summary>Lets the dotnet ef tool create EligDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EligDbContextFactory : IDesignTimeDbContextFactory<EligDbContext> { public EligDbContext CreateDbContext(string[] args) => new(EqtDb.Design<EligDbContext>(EligDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create EqDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EqDbContextFactory : IDesignTimeDbContextFactory<EqDbContext> { public EqDbContext CreateDbContext(string[] args) => new(EqtDb.Design<EqDbContext>(EqDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create AubDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class AubDbContextFactory : IDesignTimeDbContextFactory<AubDbContext> { public AubDbContext CreateDbContext(string[] args) => new(EqtDb.Design<AubDbContext>(AubDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create WaDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class WaDbContextFactory : IDesignTimeDbContextFactory<WaDbContext> { public WaDbContext CreateDbContext(string[] args) => new(EqtDb.Design<WaDbContext>(WaDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create VisDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class VisDbContextFactory : IDesignTimeDbContextFactory<VisDbContext> { public VisDbContext CreateDbContext(string[] args) => new(EqtDb.Design<VisDbContext>(VisDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create ShDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class ShDbContextFactory : IDesignTimeDbContextFactory<ShDbContext> { public ShDbContext CreateDbContext(string[] args) => new(EqtDb.Design<ShDbContext>(ShDbContext.Schema)); }
