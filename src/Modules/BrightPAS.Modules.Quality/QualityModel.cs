using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Quality;

/// <summary>
/// Quality management (0.19.0, ADR 0031; spec 7.12 and 7.14): incidents with HQSC SAC rating, investigation, open disclosure and external
/// notifications; complaints to Right 10 of the Code of Rights timeframes; compliments; risk and hazard registers; corrective actions with
/// closure sign-off; a policy register with read-and-acknowledge; and a configurable quality indicator library with SPC charts and an equity view.
/// </summary>
public sealed class QualityModule : IPasModule
{
    public const string Id = "quality";
    public ModuleManifest Manifest { get; } = new(Id, "Quality management", typeof(QualityModule).Assembly.GetName().Version ?? new Version(0, 0),
        QualityDbContext.Schema, [], "Incidents, complaints, risks, corrective actions, policies and quality indicators.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<QualityDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, QualityDbContext.Schema));
        services.AddScoped<QualityService>();
        services.AddScoped<PolicyFileService>(); // 0.92.0: uploaded policy files, approval, reviews and search
        services.AddScoped<IndicatorService>();
    }
}

// ------------------------------------------------------------------ incidents (7.14.5)
/// <summary>Choices for Incident.Category and IncidentReport.Category.</summary>
public enum IncidentCategory { Fall = 1, Medication = 2, ClinicalCare = 3, SurgicalProcedural = 4, Anaesthetic = 5, Infection = 6, EquipmentDevice = 7, InformationPrivacy = 8, StaffInjury = 9, Security = 10, PressureInjury = 11, Other = 12 }
/// <summary>Choices for Incident.Harm, IncidentReport.Harm, IncidentTriage.Harm.</summary>
public enum Harm { None = 0, Minor = 1, Moderate = 2, Severe = 3, Death = 4 }
/// <summary>Choices for Incident.Status.</summary>
public enum IncidentStatus { Reported = 1, Triaged = 2, Investigating = 3, Actions = 4, Closed = 5 }
/// <summary>Choices for Notification.Agency and IncidentTriage.Notify.</summary>
public enum Agency { Hqsc = 1, AccTreatmentInjury = 2, Medsafe = 3, Hdc = 4, HealthNz = 5, WorkSafe = 6, PrivacyCommissioner = 7, Coroner = 8 }

/// <summary>An incident or near miss, its investigation and result.</summary>
public sealed class Incident
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>INC-yyyy-nnnn.</summary>
    public string Number { get; set; } = "";
    public DateTimeOffset ReportedAt { get; set; }
    /// <summary>Null when reported anonymously – the reporter is not stored anywhere (the audit records "anonymous").</summary>
    public string? ReportedBy { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Location { get; set; } = "";
    public IncidentCategory Category { get; set; }
    public string Description { get; set; } = "";
    /// <summary>What was done straight away.</summary>
    public string? ImmediateAction { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? EquipmentId { get; set; }
    /// <summary>Staff involved.</summary>
    public string? StaffInvolved { get; set; }
    /// <summary>Harm as the reporter saw it; confirmed at triage.</summary>
    public Harm Harm { get; set; }
    /// <summary>HQSC Severity Assessment Code 1 (most severe) – 4, set at triage.</summary>
    public int? Sac { get; set; }
    /// <summary>On the HQSC "Always Report and Review" list.</summary>
    public bool AlwaysReport { get; set; }
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;
    /// <summary>Person investigating.</summary>
    public string? Investigator { get; set; }
    public string? TriagedBy { get; set; }
    public DateTimeOffset? TriagedAt { get; set; }
    /// <summary>Set when SAC 1–2 or Always Report and Review – the GM and Clinical Governance were alerted.</summary>
    public DateTimeOffset? EscalatedAt { get; set; }
    /// <summary>What the investigation found.</summary>
    public string? Findings { get; set; }
    /// <summary>What contributed.</summary>
    public string? ContributingFactors { get; set; }
    /// <summary>Shared with staff – no names or identifying details.</summary>
    public string? LearningSummary { get; set; }
    public string? ClosedBy { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public List<Disclosure> Disclosures { get; set; } = [];
    public List<Notification> Notifications { get; set; } = [];
}

/// <summary>Open disclosure: who was told, when, by whom, how, and the follow-up.</summary>
public sealed class Disclosure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IncidentId { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
    /// <summary>Who was told.</summary>
    public string PersonTold { get; set; } = "";
    /// <summary>How they were told.</summary>
    public string Method { get; set; } = "";
    public string? Notes { get; set; }
}

/// <summary>An external notification the incident needs (or has had).</summary>
public sealed class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IncidentId { get; set; }
    public Agency Agency { get; set; }
    public DateTimeOffset? NotifiedAt { get; set; }
    public string? NotifiedBy { get; set; }
    public string? Reference { get; set; }
}

// ------------------------------------------------------------------ complaints and compliments (7.14.6)
/// <summary>Choices for Complaint.Status.</summary>
public enum ComplaintStatus { Received = 1, Acknowledged = 2, Investigating = 3, Responded = 4, Closed = 5 }
/// <summary>Choices for Complaint.Outcome and ComplaintStep.Outcome.</summary>
public enum ComplaintOutcome { Upheld = 1, PartlyUpheld = 2, NotUpheld = 3, Withdrawn = 4 }

/// <summary>A complaint and how it was answered.</summary>
public sealed class Complaint
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public DateOnly ReceivedOn { get; set; }
    /// <summary>How it was received.</summary>
    public string ReceivedVia { get; set; } = "";
    /// <summary>Person who complained.</summary>
    public string Complainant { get; set; } = "";
    /// <summary>How to reach them.</summary>
    public string? Contact { get; set; }
    public Guid? PatientId { get; set; }
    /// <summary>What it is about.</summary>
    public string Summary { get; set; } = "";
    public string Category { get; set; } = "";
    public ComplaintStatus Status { get; set; } = ComplaintStatus.Received;
    /// <summary>Right 10(6): written acknowledgement within 5 working days.</summary>
    public DateOnly AcknowledgeBy { get; set; }
    public DateOnly? AcknowledgedOn { get; set; }
    /// <summary>Right 10(7): decide within 10 working days of acknowledging (or tell the complainant more time is needed, and why).</summary>
    public DateOnly? DecideBy { get; set; }
    /// <summary>Date they were told more time is needed.</summary>
    public DateOnly? ExtensionNotifiedOn { get; set; }
    /// <summary>Why more time is needed.</summary>
    public string? ExtensionReason { get; set; }
    public DateOnly? RespondedOn { get; set; }
    public ComplaintOutcome? Outcome { get; set; }
    /// <summary>The answer given.</summary>
    public string? Response { get; set; }
    /// <summary>True when it went to the Health and Disability Commissioner.</summary>
    public bool HdcReferral { get; set; }
    /// <summary>True when an advocate is helping.</summary>
    public bool AdvocacyInvolved { get; set; }
    public Guid? IncidentId { get; set; }
    /// <summary>Person responsible.</summary>
    public string Owner { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}

/// <summary>A compliment from a patient or family.</summary>
public sealed class Compliment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly ReceivedOn { get; set; }
    public string From { get; set; } = "";
    /// <summary>Staff they mentioned.</summary>
    public string? StaffNamed { get; set; }
    public string Text { get; set; } = "";
    public DateTimeOffset? SharedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}

// ------------------------------------------------------------------ risks and hazards (7.14.7)
/// <summary>Choices for Risk.Category and RiskEdit.Category.</summary>
public enum RiskCategory { Clinical = 1, Operational = 2, Financial = 3, InformationTechnology = 4, People = 5, Compliance = 6, HealthAndSafety = 7 }
/// <summary>Choices for Risk.Status and RiskEdit.Status.</summary>
public enum RiskStatus { Open = 1, Monitoring = 2, Closed = 3 }

/// <summary>A risk on the risk register.</summary>
public sealed class Risk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    /// <summary>Hazard register entry (Health and Safety at Work Act 2015) rather than an organisational risk.</summary>
    public bool IsHazard { get; set; }
    public string Title { get; set; } = "";
    public RiskCategory Category { get; set; }
    public string Description { get; set; } = "";
    /// <summary>Person responsible.</summary>
    public string Owner { get; set; } = "";
    /// <summary>1 rare – 5 almost certain.</summary>
    public int Likelihood { get; set; }
    /// <summary>1 minimal – 5 catastrophic.</summary>
    public int Consequence { get; set; }
    /// <summary>What is in place to reduce it.</summary>
    public string? Controls { get; set; }
    /// <summary>Likelihood with the controls in place.</summary>
    public int? ResidualLikelihood { get; set; }
    /// <summary>Consequence with the controls in place.</summary>
    public int? ResidualConsequence { get; set; }
    public string? Location { get; set; }
    public Guid? EquipmentId { get; set; }
    /// <summary>Date it must be reviewed by.</summary>
    public DateOnly ReviewBy { get; set; }
    public RiskStatus Status { get; set; } = RiskStatus.Open;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

// ------------------------------------------------------------------ corrective actions (7.12)
/// <summary>Choices for CorrectiveAction.Source and ActionEdit.Source.</summary>
public enum ActionSource { Incident = 1, Complaint = 2, InternalAudit = 3, DaaAudit = 4, Risk = 5, Feedback = 6, Other = 7 }
/// <summary>Choices for CorrectiveAction.Status.</summary>
public enum ActionStatus { Open = 1, Done = 2, Verified = 3 }

/// <summary>An action to put a problem right.</summary>
public sealed class CorrectiveAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public ActionSource Source { get; set; }
    /// <summary>The incident, complaint or risk it came from (when from one of those).</summary>
    public Guid? SourceId { get; set; }
    /// <summary>Number of the incident, complaint, audit or risk it came from.</summary>
    public string? SourceRef { get; set; }
    public string Title { get; set; } = "";
    public string? Detail { get; set; }
    /// <summary>Person responsible.</summary>
    public string Owner { get; set; } = "";
    public DateOnly DueOn { get; set; }
    public ActionStatus Status { get; set; } = ActionStatus.Open;
    /// <summary>Proof that it was done.</summary>
    public string? Evidence { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? DoneBy { get; set; }
    /// <summary>Closure sign-off by a second person (not the one who did it).</summary>
    public DateTimeOffset? VerifiedAt { get; set; }
    public string? VerifiedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}

// ------------------------------------------------------------------ policy register (7.14.7)
/// <summary>Choices for PolicyDocument.Kind and PolicyEdit.Kind.</summary>
public enum PolicyKind { Policy = 1, Procedure = 2, Guideline = 3, WorkInstruction = 4, Form = 5, Manual = 6, Plan = 7, Other = 8 }
/// <summary>Choices for PolicyVersion.Status. Waiting → Current (approved) → Superseded; or Waiting → Returned / Withdrawn. Only one version of a document is Current.</summary>
public enum PolicyVersionStatus { Waiting = 1, Current = 2, Superseded = 3, Returned = 4, Withdrawn = 5 }
/// <summary>Choices for PolicyVersion.TextStatus: whether the words in the file can be searched yet.</summary>
public enum PolicyTextStatus { Pending = 1, Done = 2, NoText = 3, Failed = 4 }

/// <summary>A policy or procedure document in the register. The file itself is in PolicyVersion (0.92.0), or stays elsewhere and is linked.</summary>
public sealed class PolicyDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Version { get; set; } = "";
    /// <summary>Person responsible.</summary>
    public string Owner { get; set; } = "";
    /// <summary>What sort of document it is.</summary>
    public PolicyKind Kind { get; set; } = PolicyKind.Policy;
    /// <summary>Part of the hospital or subject it belongs to, e.g. "Infection prevention" (free text, used to filter the list).</summary>
    public string? Area { get; set; }
    /// <summary>Months between reviews; the next review date is worked out from this when a version is approved or reviewed.</summary>
    public int ReviewMonths { get; set; } = 24;
    /// <summary>True when only quality managers, governance and approvers may see it (e.g. an audit report). Hidden from every staff list and from search.</summary>
    public bool ManagersOnly { get; set; }
    /// <summary>The approved PolicyVersion staff read; null when the document is only a link. Also the concurrency check, so two people can't approve at once.</summary>
    public Guid? CurrentVersionId { get; set; }
    /// <summary>Where the document lives when it is not uploaded (e.g. SharePoint).</summary>
    public string? Link { get; set; }
    /// <summary>Date it must be reviewed by.</summary>
    public DateOnly ReviewBy { get; set; }
    /// <summary>Staff must read and acknowledge the current version (training evidence).</summary>
    public bool RequiresAcknowledgement { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>One uploaded file of a policy document. Rows are never deleted, so an auditor can see every version and who approved it.</summary>
public sealed class PolicyVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    /// <summary>Version label, e.g. "2.1"; unique within the document except for returned and withdrawn files.</summary>
    public string Version { get; set; } = "";
    public PolicyVersionStatus Status { get; set; } = PolicyVersionStatus.Waiting;
    public string FileName { get; set; } = "";
    /// <summary>File type found from the contents, not from the name.</summary>
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    /// <summary>SHA-256 of the original file, hex. Checked each time the file is opened.</summary>
    public string Sha256 { get; set; } = "";
    /// <summary>Encrypted file contents (IDocumentCipher).</summary>
    public byte[] Content { get; set; } = [];
    /// <summary>Encrypted words of the file, for searching.</summary>
    public byte[]? SearchText { get; set; }
    /// <summary>Whether the words have been read from the file.</summary>
    public PolicyTextStatus TextStatus { get; set; } = PolicyTextStatus.Pending;
    /// <summary>Times the background worker tried to read the words (stops at 3).</summary>
    public int TextAttempts { get; set; }
    /// <summary>What changed since the last version.</summary>
    public string? ChangeNote { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
    public string UploadedBy { get; set; } = "";
    /// <summary>Who approved it: a BrightPAS user, or the name typed in when it was approved before BrightPAS.</summary>
    public string? ApprovedBy { get; set; }
    /// <summary>NZ date it was approved.</summary>
    public DateOnly? ApprovedOn { get; set; }
    /// <summary>True when it was already approved before it was brought into BrightPAS (no second person checked it here).</summary>
    public bool ApprovedBefore { get; set; }
    /// <summary>User who approved, returned or withdrew it here.</summary>
    public string? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    /// <summary>Approval comment, or why it was returned.</summary>
    public string? DecisionNote { get; set; }
}

/// <summary>A review that found the current version still right, or in need of a new version.</summary>
public sealed class PolicyReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    /// <summary>Version that was reviewed.</summary>
    public string Version { get; set; } = "";
    /// <summary>NZ date of the review.</summary>
    public DateOnly On { get; set; }
    public string By { get; set; } = "";
    /// <summary>True when it needs a new version; the review date then stays as it is until one is approved.</summary>
    public bool NeedsChange { get; set; }
    public string? Note { get; set; }
    /// <summary>Next review date set by this review.</summary>
    public DateOnly NextReviewBy { get; set; }
}

/// <summary>A staff member's confirmation that they read a version of a policy.</summary>
public sealed class PolicyAcknowledgement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    public string Version { get; set; } = "";
    public string UserName { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

// ------------------------------------------------------------------ indicators (7.14.1)
/// <summary>Choices for IndicatorEdit.Direction and Indicator.Direction.</summary>
public enum IndicatorDirection { LowerIsBetter = 1, HigherIsBetter = 2 }

/// <summary>A quality indicator: definition, target and where its numbers come from (a built-in calculation or monthly manual entry).</summary>
public sealed class Indicator
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>What it measures.</summary>
    public string Definition { get; set; } = "";
    /// <summary>What the top number counts.</summary>
    public string Numerator { get; set; } = "";
    /// <summary>What the bottom number counts.</summary>
    public string Denominator { get; set; } = "";
    /// <summary>Key of the built-in calculation (see IndicatorCalculators), or null for monthly manual entry.</summary>
    public string? Calculator { get; set; }
    /// <summary>Rate shown per this many (100 = %, 1000 = per 1,000 episodes; 1 = a count).</summary>
    public int Scale { get; set; } = 100;
    /// <summary>Whether higher or lower is better.</summary>
    public IndicatorDirection Direction { get; set; } = IndicatorDirection.LowerIsBetter;
    /// <summary>Value to reach.</summary>
    public decimal? Target { get; set; }
    /// <summary>Amber band: between the target and this value; beyond it is red.</summary>
    public decimal? AlertAt { get; set; }
    /// <summary>Person responsible.</summary>
    public string Owner { get; set; } = "";
    public string? Source { get; set; }
    public bool IsActive { get; set; } = true;
    public int Sort { get; set; }
}

/// <summary>Monthly figures for a manually entered indicator (e.g. patient satisfaction from an external survey).</summary>
public sealed class IndicatorValue
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IndicatorId { get; set; }
    /// <summary>First day of the month.</summary>
    public DateOnly Month { get; set; }
    /// <summary>Top number.</summary>
    public decimal NumeratorValue { get; set; }
    /// <summary>Bottom number.</summary>
    public decimal? DenominatorValue { get; set; }
    public string EnteredBy { get; set; } = "";
    public DateTimeOffset EnteredAt { get; set; }
}

/// <summary>Settings and next numbers for quality (one row).</summary>
public sealed class QualitySettings
{
    public int Id { get; set; } = 1;
    /// <summary>Who is alerted about SAC 1–2 and Always Report and Review events (names or roles; shown on the incident).</summary>
    public string EscalateTo { get; set; } = "General Manager; Clinical Governance chair";
    /// <summary>Extra non-working days for complaint timeframes (e.g. Nelson Anniversary, TDS closure days), ISO dates separated by commas.</summary>
    public string? ExtraNonWorkingDays { get; set; }
    /// <summary>Days before a policy's review date that it shows as due (0.92.0).</summary>
    public int PolicyReminderDays { get; set; } = 60;
    /// <summary>Email address that gets the weekly list of policies due for review or waiting for approval; empty = no email.</summary>
    public string? PolicyReminderEmail { get; set; }
    /// <summary>NZ date the last list was emailed.</summary>
    public DateOnly? PolicyReminderSentOn { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Running numbers per register and year (INC-2026-0001 …).</summary>
public sealed class Sequence
{
    public string Key { get; set; } = "";
    public int Next { get; set; }
}

/// <summary>Database tables of the Quality management module and how they are stored (keys, lengths, indexes).</summary>
public sealed class QualityDbContext(DbContextOptions<QualityDbContext> options) : DbContext(options)
{
    public const string Schema = "quality";
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<Disclosure> Disclosures => Set<Disclosure>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Compliment> Compliments => Set<Compliment>();
    public DbSet<Risk> Risks => Set<Risk>();
    public DbSet<CorrectiveAction> Actions => Set<CorrectiveAction>();
    public DbSet<PolicyDocument> Policies => Set<PolicyDocument>();
    public DbSet<PolicyVersion> PolicyVersions => Set<PolicyVersion>();
    public DbSet<PolicyReview> PolicyReviews => Set<PolicyReview>();
    public DbSet<PolicyAcknowledgement> Acknowledgements => Set<PolicyAcknowledgement>();
    public DbSet<Indicator> Indicators => Set<Indicator>();
    public DbSet<IndicatorValue> IndicatorValues => Set<IndicatorValue>();
    public DbSet<QualitySettings> Settings => Set<QualitySettings>();
    public DbSet<Sequence> Sequences => Set<Sequence>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Incident>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.ReportedBy).HasMaxLength(100); e.Property(x => x.Location).HasMaxLength(100);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(30); e.Property(x => x.Harm).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Description).HasMaxLength(4000); e.Property(x => x.ImmediateAction).HasMaxLength(2000); e.Property(x => x.StaffInvolved).HasMaxLength(300);
            e.Property(x => x.Investigator).HasMaxLength(100); e.Property(x => x.TriagedBy).HasMaxLength(100); e.Property(x => x.ClosedBy).HasMaxLength(100);
            e.Property(x => x.Findings).HasMaxLength(8000); e.Property(x => x.ContributingFactors).HasMaxLength(4000); e.Property(x => x.LearningSummary).HasMaxLength(4000);
            e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Status, x.ReportedAt }); e.HasIndex(x => x.OccurredAt); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.BookingId); e.HasIndex(x => x.EquipmentId);
            e.HasMany(x => x.Disclosures).WithOne().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Notifications).WithOne().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Disclosure>(e =>
        {
            e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.PersonTold).HasMaxLength(150); e.Property(x => x.Method).HasMaxLength(60); e.Property(x => x.Notes).HasMaxLength(2000);
            e.HasIndex(x => new { x.IncidentId, x.At });
        });
        b.Entity<Notification>(e =>
        {
            e.Property(x => x.Agency).HasConversion<string>().HasMaxLength(25); e.Property(x => x.NotifiedBy).HasMaxLength(100); e.Property(x => x.Reference).HasMaxLength(100);
            e.HasIndex(x => new { x.IncidentId, x.Agency }).IsUnique();
        });
        b.Entity<Complaint>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.ReceivedVia).HasMaxLength(40); e.Property(x => x.Complainant).HasMaxLength(150); e.Property(x => x.Contact).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(4000); e.Property(x => x.Category).HasMaxLength(60); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.ExtensionReason).HasMaxLength(500); e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(15); e.Property(x => x.Response).HasMaxLength(4000);
            e.Property(x => x.Owner).HasMaxLength(100); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Status, x.AcknowledgeBy }); e.HasIndex(x => x.ReceivedOn); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.IncidentId);
            e.HasOne<Incident>().WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.SetNull);
        });
        b.Entity<Compliment>(e =>
        {
            e.Property(x => x.From).HasMaxLength(150); e.Property(x => x.StaffNamed).HasMaxLength(300); e.Property(x => x.Text).HasMaxLength(2000); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasIndex(x => x.ReceivedOn);
        });
        b.Entity<Risk>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.Category).HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Description).HasMaxLength(4000); e.Property(x => x.Owner).HasMaxLength(100); e.Property(x => x.Controls).HasMaxLength(4000); e.Property(x => x.Location).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.IsHazard, x.Status }); e.HasIndex(x => x.ReviewBy); e.HasIndex(x => x.EquipmentId);
        });
        b.Entity<CorrectiveAction>(e =>
        {
            e.ToTable("CorrectiveActions");
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Source).HasConversion<string>().HasMaxLength(15); e.Property(x => x.SourceRef).HasMaxLength(40);
            e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.Detail).HasMaxLength(4000); e.Property(x => x.Owner).HasMaxLength(100); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Evidence).HasMaxLength(4000); e.Property(x => x.DoneBy).HasMaxLength(100); e.Property(x => x.VerifiedBy).HasMaxLength(100); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Status, x.DueOn }); e.HasIndex(x => new { x.Source, x.SourceId });
        });
        b.Entity<PolicyDocument>(e =>
        {
            e.ToTable("Policies");
            e.Property(x => x.Code).HasMaxLength(30); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.Version).HasMaxLength(20); e.Property(x => x.Owner).HasMaxLength(100);
            e.Property(x => x.Link).HasMaxLength(500); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).HasDefaultValue(PolicyKind.Policy).HasSentinel((PolicyKind)0); e.Property(x => x.Area).HasMaxLength(100);
            e.Property(x => x.ReviewMonths).HasDefaultValue(24).HasSentinel(0); e.Property(x => x.CurrentVersionId).IsConcurrencyToken();
            e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => x.ReviewBy);
        });
        b.Entity<PolicyVersion>(e =>
        {
            e.Property(x => x.Version).HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.FileName).HasMaxLength(150);
            e.Property(x => x.ContentType).HasMaxLength(100); e.Property(x => x.Sha256).HasMaxLength(64); e.Property(x => x.TextStatus).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.ChangeNote).HasMaxLength(1000); e.Property(x => x.UploadedBy).HasMaxLength(100); e.Property(x => x.ApprovedBy).HasMaxLength(100);
            e.Property(x => x.DecidedBy).HasMaxLength(100); e.Property(x => x.DecisionNote).HasMaxLength(1000);
            e.HasIndex(x => new { x.DocumentId, x.Status }); e.HasIndex(x => x.TextStatus);
            e.HasOne<PolicyDocument>().WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<PolicyReview>(e =>
        {
            e.Property(x => x.Version).HasMaxLength(20); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.DocumentId, x.On });
            e.HasOne<PolicyDocument>().WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<PolicyAcknowledgement>(e =>
        {
            e.ToTable("PolicyAcknowledgements");
            e.Property(x => x.Version).HasMaxLength(20); e.Property(x => x.UserName).HasMaxLength(100);
            e.HasIndex(x => new { x.DocumentId, x.Version, x.UserName }).IsUnique();
            e.HasOne<PolicyDocument>().WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Indicator>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Definition).HasMaxLength(2000);
            e.Property(x => x.Numerator).HasMaxLength(500); e.Property(x => x.Denominator).HasMaxLength(500); e.Property(x => x.Calculator).HasMaxLength(30);
            e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(15); e.Property(x => x.Target).HasPrecision(9, 2); e.Property(x => x.AlertAt).HasPrecision(9, 2);
            e.Property(x => x.Owner).HasMaxLength(100); e.Property(x => x.Source).HasMaxLength(200);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<IndicatorValue>(e =>
        {
            e.Property(x => x.NumeratorValue).HasPrecision(12, 2); e.Property(x => x.DenominatorValue).HasPrecision(12, 2); e.Property(x => x.EnteredBy).HasMaxLength(100);
            e.HasIndex(x => new { x.IndicatorId, x.Month }).IsUnique();
            e.HasOne<Indicator>().WithMany().HasForeignKey(x => x.IndicatorId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<QualitySettings>(e =>
        {
            e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.EscalateTo).HasMaxLength(300); e.Property(x => x.ExtraNonWorkingDays).HasMaxLength(1000); e.Property(x => x.PolicyReminderEmail).HasMaxLength(200); e.Property(x => x.PolicyReminderDays).HasDefaultValue(60).HasSentinel(0); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<Sequence>(e => { e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(20); });
    }
}

/// <summary>Lets the dotnet ef tool create QualityDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class QualityDbContextFactory : IDesignTimeDbContextFactory<QualityDbContext>
{
    public QualityDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<QualityDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", QualityDbContext.Schema)).Options);
}
