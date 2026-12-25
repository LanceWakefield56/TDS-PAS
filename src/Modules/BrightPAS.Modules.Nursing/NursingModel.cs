using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Nursing;

/// <summary>
/// Nursing workforce and ward care (0.39.0, ADR 0055). For the nurse in charge of a day-surgery unit: how many nurses each part of the day needs
/// (worked out from the theatre lists) against who is rostered and their current skills; a shift handover sheet; nursing pathways per procedure with
/// variances; patient food and drink orders and the kitchen sheet; expected discharge times, discharge delays and day capacity; staff training,
/// competencies and confidential staff health; and equipment lent to patients. BrightPAS suggests numbers; the nurse in charge decides.
/// </summary>
public sealed class NursingModule : IPasModule
{
    public const string Id = "nursing";
    public ModuleManifest Manifest { get; } = new(Id, "Nursing workforce and ward care", typeof(NursingModule).Assembly.GetName().Version ?? new Version(0, 0),
        NursingDbContext.Schema, [], "Nurse staffing per list, handover sheet, nursing pathways, diet orders, discharge delays, staff training and health, patient equipment loans.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<NursingDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, NursingDbContext.Schema));
        services.AddScoped<StaffingService>();
        services.AddScoped<WardService>();
        services.AddScoped<PathwayService>();
        services.AddScoped<StaffRecordsService>();
        services.AddScoped<LoanService>();
        services.AddScoped<CareTeamService>();
    }
}

/// <summary>Staffing rules and ward settings (one row). Defaults suit a small NZ day-surgery unit; TDS sets its own.</summary>
public sealed class NursingSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Campus these rules are for; blank = the default for every campus without its own (row 1).</summary>
    public Guid? SiteId { get; set; }
    /// <summary>Nurses needed in each running theatre or endoscopy room (scrub + circulating).</summary>
    public int TheatreNurses { get; set; } = 2;
    /// <summary>Anaesthetic technicians needed in each room while an anaesthetist is on the list.</summary>
    public int AnaestheticTechnicians { get; set; } = 1;
    /// <summary>Stage 1 (first-stage recovery) patients one nurse can care for after a general or regional anaesthetic.</summary>
    public decimal Stage1PatientsPerNurse { get; set; } = 1m;
    /// <summary>Stage 1 patients one nurse can care for after sedation.</summary>
    public decimal SedationPatientsPerNurse { get; set; } = 2m;
    /// <summary>Stage 2 (ward, second-stage recovery and admission) patients per nurse.</summary>
    public decimal WardPatientsPerNurse { get; set; } = 4m;
    /// <summary>Minutes before surgery that admission starts.</summary>
    public int AdmitMinutesBefore { get; set; } = 60;
    /// <summary>First-stage recovery after a general anaesthetic, in minutes.</summary>
    public int Stage1MinutesGeneral { get; set; } = 45;
    /// <summary>First-stage recovery after a regional anaesthetic, in minutes.</summary>
    public int Stage1MinutesRegional { get; set; } = 30;
    /// <summary>First-stage recovery after sedation, in minutes.</summary>
    public int Stage1MinutesSedation { get; set; } = 20;
    /// <summary>First-stage recovery after a local anaesthetic, in minutes.</summary>
    public int Stage1MinutesLocal { get; set; }
    /// <summary>Second-stage recovery after a general anaesthetic, in minutes.</summary>
    public int Stage2MinutesGeneral { get; set; } = 90;
    /// <summary>Second-stage recovery after a regional anaesthetic, in minutes.</summary>
    public int Stage2MinutesRegional { get; set; } = 60;
    /// <summary>Second-stage recovery after sedation, in minutes.</summary>
    public int Stage2MinutesSedation { get; set; } = 45;
    /// <summary>Second-stage recovery after a local anaesthetic, in minutes.</summary>
    public int Stage2MinutesLocal { get; set; } = 30;
    /// <summary>Patients this age or older count as needing extra care (workload × <see cref="ExtraCareFactor"/>).</summary>
    public int ExtraCareAge { get; set; } = 80;
    /// <summary>Multiplies the nursing time for patients who need extra care.</summary>
    public decimal ExtraCareFactor { get; set; } = 1.5m;
    /// <summary>Nurses on site whenever a patient is in the unit, whatever the workload.</summary>
    public int MinimumNurses { get; set; } = 2;
    /// <summary>Recliners and beds for admission and stage 2.</summary>
    public int WardPlaces { get; set; } = 10;
    /// <summary>A discharge this many minutes after the expected time counts as late.</summary>
    public int LateDischargeMinutes { get; set; } = 30;
    /// <summary>Show a warning on the day list when a patient has no food and drink order (off by default).</summary>
    public bool DietOrderRequired { get; set; }
    /// <summary>A required item is "due soon" this many days before it expires.</summary>
    public int DueSoonDays { get; set; } = 60;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

// ------------------------------------------------------------------ handover
/// <summary>Choices for HandoverNote.Area and HandoverInput.Area.</summary>
public enum HandoverArea { Admission = 1, Theatre = 2, Recovery = 3, Ward = 4, Discharge = 5, Shift = 6 }
/// <summary>Choices for HandoverNote.Priority and HandoverInput.Priority.</summary>
public enum HandoverPriority { Routine = 1, Watch = 2, Urgent = 3 }

/// <summary>
/// One handover entry in ISBAR form. Patient entries belong to a patient (and usually the day's booking); shift entries (no patient) are for the
/// whole unit. "Ongoing" entries show on every later sheet until ended. Entries are never edited or deleted – a correction is a new entry.
/// </summary>
public sealed class HandoverNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Campus of a note about the whole unit (patient notes follow the patient's list).</summary>
    public Guid? SiteId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>Ward or area.</summary>
    public HandoverArea Area { get; set; }
    public HandoverPriority Priority { get; set; } = HandoverPriority.Routine;
    /// <summary>ISBAR: situation.</summary>
    public string Situation { get; set; } = "";
    /// <summary>ISBAR: background.</summary>
    public string? Background { get; set; }
    /// <summary>ISBAR: assessment.</summary>
    public string? Assessment { get; set; }
    /// <summary>ISBAR: recommendation.</summary>
    public string? Recommendation { get; set; }
    /// <summary>True when it stays for the next shift.</summary>
    public bool Ongoing { get; set; }
    /// <summary>When it was written.</summary>
    public DateTimeOffset WrittenAt { get; set; }
    /// <summary>User who wrote it.</summary>
    public string WrittenBy { get; set; } = "";
    public DateTimeOffset? AcknowledgedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
}

// ------------------------------------------------------------------ diet and discharge (one row per booking each)
/// <summary>Food and drink after the procedure, for the kitchen sheet. Allergies come from the patient's alerts, never typed here.</summary>
public sealed class DietOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookingId { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Kind of diet.</summary>
    public string Diet { get; set; } = "Normal";
    /// <summary>Extra needs, comma separated (e.g. "Gluten free,Dairy free").</summary>
    public string? Extras { get; set; }
    /// <summary>Kind of fluids.</summary>
    public string? Drink { get; set; }
    /// <summary>Nothing by mouth until told (overrides the order until cleared).</summary>
    public bool NilByMouth { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset OrderedAt { get; set; }
    public string OrderedBy { get; set; } = "";
    public DateTimeOffset? ServedAt { get; set; }
    public string? ServedBy { get; set; }
}

/// <summary>Expected discharge time set by the nurse (otherwise worked out from the list) and, if late, why.</summary>
public sealed class DischargePlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookingId { get; set; }
    public Guid PatientId { get; set; }
    public DateTimeOffset? ExpectedAt { get; set; }
    /// <summary>Nurse marks the patient as needing extra care (counts more in the staffing numbers).</summary>
    public bool ExtraCare { get; set; }
    /// <summary>Why the discharge is delayed; see the values.</summary>
    public string? DelayReason { get; set; }
    /// <summary>More about the delay.</summary>
    public string? DelayNote { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

// ------------------------------------------------------------------ pathways
/// <summary>Choices for PathwayStep.Phase and StepInput.Phase.</summary>
public enum PathwayPhase { PreAdmission = 1, Admission = 2, Theatre = 3, Recovery = 4, Ward = 5, Discharge = 6, FollowUp = 7 }
/// <summary>Choices for PathwayTemplate.Status.</summary>
public enum TemplateStatus { Draft = 1, Approved = 2, Retired = 3 }
/// <summary>Choices for PatientPathway.Status.</summary>
public enum PatientPathwayStatus { Active = 1, Completed = 2, Stopped = 3 }
/// <summary>Choices for PathwayEntry.Outcome and MarkInput.Outcome.</summary>
public enum StepOutcome { Done = 1, NotDone = 2, NotApplicable = 3 }

/// <summary>A nursing pathway (care plan) for a procedure or group of procedures. Only drafts can be changed; approving retires the previous version.</summary>
public sealed class PathwayTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>Words that suggest this pathway for a booking's procedure, comma separated (e.g. "colonoscopy,gastroscopy").</summary>
    public string? Match { get; set; }
    public int Version { get; set; } = 1;
    public TemplateStatus Status { get; set; } = TemplateStatus.Draft;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public List<PathwayStep> Steps { get; set; } = [];
}

/// <summary>One step of a care pathway template.</summary>
public sealed class PathwayStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TemplateId { get; set; }
    /// <summary>Part of the stay it belongs to.</summary>
    public PathwayPhase Phase { get; set; }
    public int Order { get; set; }
    public string Text { get; set; } = "";
    /// <summary>True when leaving it out needs a reason.</summary>
    public bool Required { get; set; } = true;
    /// <summary>Plain words for the patient's copy (blank = not shown to the patient).</summary>
    public string? PatientText { get; set; }
    /// <summary>Link to the policy or procedure in TDS's document system.</summary>
    public string? PolicyLink { get; set; }
}

/// <summary>A pathway in use for one patient's episode (booking). Keeps the template version it started on.</summary>
public sealed class PatientPathway
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookingId { get; set; }
    public Guid PatientId { get; set; }
    public Guid TemplateId { get; set; }
    /// <summary>Pathway followed.</summary>
    public string TemplateName { get; set; } = "";
    public int Version { get; set; }
    public PatientPathwayStatus Status { get; set; } = PatientPathwayStatus.Active;
    /// <summary>Why it was stopped.</summary>
    public string? StopReason { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public string StartedBy { get; set; } = "";
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
}

/// <summary>One mark against a step (or an added action when <see cref="StepId"/> is empty). Append-only: the latest mark for a step counts.</summary>
public sealed class PathwayEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientPathwayId { get; set; }
    /// <summary>The pathway step.</summary>
    public Guid? StepId { get; set; }
    /// <summary>Wording of a step added for this patient.</summary>
    public string? AddedText { get; set; }
    public StepOutcome Outcome { get; set; }
    /// <summary>Why the step was not met.</summary>
    public string? VarianceCause { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

// ------------------------------------------------------------------ staff training, competencies and health
/// <summary>Choices for StaffItemType.Category and ItemTypeInput.Category.</summary>
public enum StaffItemCategory { Registration = 1, Training = 2, Competency = 3, Review = 4, Indemnity = 5, Other = 6 }

/// <summary>A kind of staff record kept: APC, BLS, ALS, sedation competency, annual review… <see cref="RequiredFor"/> lists the roster roles that must hold it.</summary>
public sealed class StaffItemType
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public StaffItemCategory Category { get; set; }
    /// <summary>Months until it must be renewed (blank = does not expire).</summary>
    public int? RenewMonths { get; set; }
    /// <summary>Roster roles that must hold it, comma separated (e.g. "Nurse,AnaestheticTechnician").</summary>
    public string? RequiredFor { get; set; }
    /// <summary>A skill this shows (e.g. "Recovery", "Sedation", "Endoscopy") – used for "who on shift can do it".</summary>
    public string? Skill { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A record that a staff member achieved or holds an item (certificate number, course, review…).</summary>
public sealed class StaffItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StaffId { get; set; }
    public Guid TypeId { get; set; }
    public DateOnly AchievedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public string? Reference { get; set; }
    /// <summary>Hours claimed or used.</summary>
    public decimal? Hours { get; set; }
    /// <summary>Cost.</summary>
    public decimal? Cost { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset RecordedAt { get; set; }
    public string RecordedBy { get; set; } = "";
}

/// <summary>Choices for StaffHealthEntry.Kind and HealthInput.Kind.</summary>
public enum StaffHealthKind { Immunisation = 1, Allergy = 2, Condition = 3, Injury = 4, Exposure = 5, ReturnToWork = 6, Screening = 7, Note = 8 }

/// <summary>Confidential staff health record (separate permission; every read is audited).</summary>
public sealed class StaffHealthEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StaffId { get; set; }
    public StaffHealthKind Kind { get; set; }
    public DateOnly Date { get; set; }
    public string Details { get; set; } = "";
    /// <summary>Date to follow up.</summary>
    public DateOnly? FollowUpOn { get; set; }
    public DateOnly? ClosedOn { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string RecordedBy { get; set; } = "";
}

// ------------------------------------------------------------------ equipment lent to patients
/// <summary>Choices for LoanItem.Status.</summary>
public enum LoanItemStatus { Available = 1, OnLoan = 2, Withdrawn = 3 }

/// <summary>Equipment TDS lends to patients to take home (crutches, cold therapy unit, sling, shower chair…).</summary>
public sealed class LoanItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? Category { get; set; }
    /// <summary>Number on the item.</summary>
    public string AssetTag { get; set; } = "";
    public LoanItemStatus Status { get; set; } = LoanItemStatus.Available;
    /// <summary>Campus that holds the item (blank = not set).</summary>
    public Guid? SiteId { get; set; }
    public string? Notes { get; set; }
    public string? WithdrawnReason { get; set; }
    public DateTimeOffset? WithdrawnAt { get; set; }
    public string? WithdrawnBy { get; set; }
}

/// <summary>An item lent to a patient to take home.</summary>
public sealed class PatientLoan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ItemId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public DateTimeOffset LoanedAt { get; set; }
    public string LoanedBy { get; set; } = "";
    /// <summary>Date it is due back.</summary>
    public DateOnly? DueBack { get; set; }
    public DateTimeOffset? ReturnedAt { get; set; }
    public string? ReturnedBy { get; set; }
    /// <summary>Condition when it came back.</summary>
    public string? ReturnCondition { get; set; }
    public string? Notes { get; set; }
}

/// <summary>Database tables of the Nursing workforce and ward care module and how they are stored (keys, lengths, indexes).</summary>
public sealed class NursingDbContext(DbContextOptions<NursingDbContext> options) : DbContext(options)
{
    public const string Schema = "nursing";
    public DbSet<NursingSettings> Settings => Set<NursingSettings>();
    public DbSet<HandoverNote> Handover => Set<HandoverNote>();
    public DbSet<DietOrder> Diets => Set<DietOrder>();
    public DbSet<DischargePlan> Discharges => Set<DischargePlan>();
    public DbSet<PathwayTemplate> Templates => Set<PathwayTemplate>();
    public DbSet<PathwayStep> Steps => Set<PathwayStep>();
    public DbSet<PatientPathway> Pathways => Set<PatientPathway>();
    public DbSet<PathwayEntry> Entries => Set<PathwayEntry>();
    public DbSet<StaffItemType> ItemTypes => Set<StaffItemType>();
    public DbSet<StaffItem> StaffItems => Set<StaffItem>();
    public DbSet<StaffHealthEntry> StaffHealth => Set<StaffHealthEntry>();
    public DbSet<LoanItem> LoanItems => Set<LoanItem>();
    public DbSet<PatientLoan> Loans => Set<PatientLoan>();
    public DbSet<CareService> CareServices => Set<CareService>();
    public DbSet<CareReferral> CareReferrals => Set<CareReferral>();
    public DbSet<CareIntervention> CareInterventions => Set<CareIntervention>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
        c.Properties<decimal>().HavePrecision(10, 2);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<NursingSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasIndex(x => x.SiteId).IsUnique().HasFilter("[SiteId] IS NOT NULL");
        });
        b.Entity<HandoverNote>(e =>
        {
            e.Property(x => x.Area).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Situation).HasMaxLength(2000);
            e.Property(x => x.Background).HasMaxLength(2000);
            e.Property(x => x.Assessment).HasMaxLength(2000);
            e.Property(x => x.Recommendation).HasMaxLength(2000);
            e.Property(x => x.WrittenBy).HasMaxLength(100);
            e.Property(x => x.AcknowledgedBy).HasMaxLength(100);
            e.Property(x => x.EndedBy).HasMaxLength(100);
            e.HasIndex(x => x.Date);
            e.HasIndex(x => x.SiteId);
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.BookingId);
        });
        b.Entity<DietOrder>(e =>
        {
            e.HasIndex(x => x.BookingId).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.Property(x => x.Diet).HasMaxLength(60);
            e.Property(x => x.Extras).HasMaxLength(300);
            e.Property(x => x.Drink).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.OrderedBy).HasMaxLength(100);
            e.Property(x => x.ServedBy).HasMaxLength(100);
        });
        b.Entity<DischargePlan>(e =>
        {
            e.HasIndex(x => x.BookingId).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.Property(x => x.DelayReason).HasMaxLength(60);
            e.Property(x => x.DelayNote).HasMaxLength(500);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<PathwayTemplate>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Match).HasMaxLength(300);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.Property(x => x.ApprovedBy).HasMaxLength(100);
            e.HasIndex(x => new { x.Name, x.Version }).IsUnique();
            e.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<PathwayStep>(e =>
        {
            e.Property(x => x.Phase).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Text).HasMaxLength(500);
            e.Property(x => x.PatientText).HasMaxLength(500);
            e.Property(x => x.PolicyLink).HasMaxLength(500);
        });
        b.Entity<PatientPathway>(e =>
        {
            e.Property(x => x.TemplateName).HasMaxLength(120);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.StopReason).HasMaxLength(500);
            e.Property(x => x.StartedBy).HasMaxLength(100);
            e.Property(x => x.EndedBy).HasMaxLength(100);
            e.HasIndex(x => x.BookingId);
            e.HasIndex(x => x.PatientId);
            e.HasOne<PathwayTemplate>().WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<PathwayEntry>(e =>
        {
            e.Property(x => x.AddedText).HasMaxLength(500);
            e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.VarianceCause).HasMaxLength(60);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.By).HasMaxLength(100);
            e.HasIndex(x => x.PatientPathwayId);
            e.HasOne<PatientPathway>().WithMany().HasForeignKey(x => x.PatientPathwayId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<StaffItemType>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.RequiredFor).HasMaxLength(200);
            e.Property(x => x.Skill).HasMaxLength(60);
        });
        b.Entity<StaffItem>(e =>
        {
            e.Property(x => x.Reference).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.RecordedBy).HasMaxLength(100);
            e.HasIndex(x => x.StaffId);
            e.HasOne<StaffItemType>().WithMany().HasForeignKey(x => x.TypeId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<StaffHealthEntry>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Details).HasMaxLength(2000);
            e.Property(x => x.RecordedBy).HasMaxLength(100);
            e.HasIndex(x => x.StaffId);
        });
        b.Entity<LoanItem>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Category).HasMaxLength(60);
            e.Property(x => x.AssetTag).HasMaxLength(40);
            e.HasIndex(x => x.AssetTag).IsUnique();
            e.HasIndex(x => x.SiteId);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.WithdrawnReason).HasMaxLength(300);
            e.Property(x => x.WithdrawnBy).HasMaxLength(100);
        });
        b.Entity<PatientLoan>(e =>
        {
            e.Property(x => x.LoanedBy).HasMaxLength(100);
            e.Property(x => x.ReturnedBy).HasMaxLength(100);
            e.Property(x => x.ReturnCondition).HasMaxLength(300);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => x.ItemId);
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.BookingId);
            e.HasOne<LoanItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<CareService>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Discipline).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Activities).HasMaxLength(500);
            e.HasIndex(x => x.SiteId);
        });
        b.Entity<CareReferral>(e =>
        {
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Reason).HasMaxLength(1000);
            e.Property(x => x.ReferredBy).HasMaxLength(100);
            e.Property(x => x.AssignedTo).HasMaxLength(100);
            e.Property(x => x.ClosedBy).HasMaxLength(100);
            e.Property(x => x.Outcome).HasMaxLength(500);
            e.HasIndex(x => new { x.ServiceId, x.Status });
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.BookingId);
            e.HasOne<CareService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<CareIntervention>(e =>
        {
            e.Property(x => x.Activity).HasMaxLength(80);
            e.Property(x => x.NotDoneReason).HasMaxLength(200);
            e.Property(x => x.Consumables).HasMaxLength(300);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Clinician).HasMaxLength(100);
            e.HasIndex(x => new { x.ServiceId, x.Date });
            e.HasIndex(x => x.ReferralId);
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.BookingId);
            e.HasIndex(x => x.SiteId);
            e.HasIndex(x => x.Date);
            e.HasIndex(x => x.SiteId);
            e.HasOne<CareService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CareReferral>().WithMany().HasForeignKey(x => x.ReferralId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

/// <summary>Lets the dotnet ef tool create NursingDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class NursingDbContextFactory : IDesignTimeDbContextFactory<NursingDbContext>
{
    public NursingDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<NursingDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", NursingDbContext.Schema)).Options);
}
