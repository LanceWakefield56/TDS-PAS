using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Specialties;

// Medical specialties 1 (0.70.0, ADR 0087): maternity, intensive care, oncology and mental health. Each is its own licence and schema,
// built in one project so they share helpers (scores, dose maths). BrightPAS suggests; clinicians decide.

/// <summary>The Maternity module. Pregnancies, due dates, antenatal visits with warning signs, births and babies, postnatal checks.</summary>
public sealed class MaternityModule : IPasModule
{
    public const string Id = "maternity";
    public ModuleManifest Manifest { get; } = new(Id, "Maternity", typeof(MaternityModule).Assembly.GetName().Version ?? new Version(0, 0), MatDbContext.Schema, [],
        "Pregnancies, due dates, antenatal visits with warning signs, births and babies, postnatal checks.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<MatDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, MatDbContext.Schema));
        services.AddScoped<MaternityService>();
    }
}

/// <summary>The Intensive care module. ICU stays, daily SOFA scores, ventilation and fluid balance.</summary>
public sealed class IcuModule : IPasModule
{
    public const string Id = "icu";
    public ModuleManifest Manifest { get; } = new(Id, "Intensive care", typeof(IcuModule).Assembly.GetName().Version ?? new Version(0, 0), IcuDbContext.Schema, [],
        "ICU stays, daily SOFA scores, ventilation and fluid balance.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<IcuDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, IcuDbContext.Schema));
        services.AddScoped<IcuService>();
    }
}

/// <summary>The Oncology module. Chemotherapy regimens, treatment plans with body-surface-area doses, cycles with toxicity grades, MDT meetings.</summary>
public sealed class OncologyModule : IPasModule
{
    public const string Id = "oncology";
    public ModuleManifest Manifest { get; } = new(Id, "Oncology", typeof(OncologyModule).Assembly.GetName().Version ?? new Version(0, 0), OncDbContext.Schema, [],
        "Chemotherapy regimens, treatment plans with body-surface-area doses, cycles with toxicity grades, MDT meetings.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<OncDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, OncDbContext.Schema));
        services.AddScoped<OncologyService>();
    }
}

/// <summary>The Mental health module. Episodes with legal status and review dates, risk assessments, HoNOS scores, observation levels and leave.</summary>
public sealed class MentalHealthModule : IPasModule
{
    public const string Id = "mentalhealth";
    public ModuleManifest Manifest { get; } = new(Id, "Mental health", typeof(MentalHealthModule).Assembly.GetName().Version ?? new Version(0, 0), MhDbContext.Schema, [],
        "Episodes with legal status and review dates, risk assessments, HoNOS scores, observation levels and leave.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<MhDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, MhDbContext.Schema));
        services.AddScoped<MentalHealthService>();
    }
}

// ---------------- Maternity ----------------
/// <summary>Choices for MatPregnancy.Status.</summary>
public enum PregnancyStatus { Antenatal = 1, Delivered = 2, Ended = 3 }
/// <summary>Choices for MatBirth.Mode and BirthInput.Mode.</summary>
public enum BirthMode { Vaginal = 1, Assisted = 2, Caesarean = 3 }

/// <summary>A pregnancy, from booking to birth.</summary>
public sealed class MatPregnancy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>First day of the last period.</summary>
    public DateOnly? LastPeriod { get; set; }
    /// <summary>Estimated due date (from the last period, or set from a dating scan).</summary>
    public DateOnly DueDate { get; set; }
    /// <summary>True when a scan set the due date.</summary>
    public bool DatedByScan { get; set; }
    /// <summary>Number of pregnancies.</summary>
    public int Gravida { get; set; }
    /// <summary>Number of births.</summary>
    public int Parity { get; set; }
    /// <summary>Lead maternity carer (midwife, GP or obstetrician).</summary>
    public string? Carer { get; set; }
    /// <summary>Risk factors.</summary>
    public string? RiskFactors { get; set; }
    public PregnancyStatus Status { get; set; } = PregnancyStatus.Antenatal;
    public string? EndReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<MatVisit> Visits { get; set; } = [];
    public List<MatBirth> Births { get; set; } = [];
}

/// <summary>An antenatal visit.</summary>
public sealed class MatVisit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PregnancyId { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>Length of the pregnancy in days.</summary>
    public int GestationDays { get; set; }
    /// <summary>Systolic blood pressure in mmHg.</summary>
    public int? Systolic { get; set; }
    /// <summary>Diastolic blood pressure in mmHg.</summary>
    public int? Diastolic { get; set; }
    /// <summary>Fundal height in cm.</summary>
    public int? FundalHeightCm { get; set; }
    /// <summary>Baby's heart rate per minute.</summary>
    public int? FetalHeartRate { get; set; }
    /// <summary>Urine protein: 0 (none) to 4 (++++).</summary>
    public int? UrineProtein { get; set; }
    /// <summary>True when the baby is moving less.</summary>
    public bool ReducedMovements { get; set; }
    public string? Note { get; set; }
    /// <summary>Warning signs found (pre-eclampsia, fetal heart, size), for the clinician.</summary>
    public string? Warnings { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A birth and the baby's details.</summary>
public sealed class MatBirth
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PregnancyId { get; set; }
    /// <summary>Date and time of birth.</summary>
    public DateTimeOffset BornAt { get; set; }
    /// <summary>Length of the pregnancy in days.</summary>
    public int GestationDays { get; set; }
    public BirthMode Mode { get; set; }
    /// <summary>Sex of the baby.</summary>
    public string BabySex { get; set; } = "";
    /// <summary>Birth weight in grams.</summary>
    public int WeightGrams { get; set; }
    /// <summary>Apgar score at 1 minute.</summary>
    public int Apgar1 { get; set; }
    /// <summary>Apgar score at 5 minutes.</summary>
    public int Apgar5 { get; set; }
    /// <summary>Mother's blood loss in mL.</summary>
    public int BloodLossMl { get; set; }
    public string? Note { get; set; }
    /// <summary>The baby registered as a patient, if done.</summary>
    public Guid? BabyPatientId { get; set; }
    /// <summary>Findings that need attention.</summary>
    public string? Warnings { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string RecordedBy { get; set; } = "";
}

/// <summary>Database tables of the Maternity module and how they are stored (keys, lengths, indexes).</summary>
public sealed class MatDbContext(DbContextOptions<MatDbContext> options) : DbContext(options)
{
    public const string Schema = "mat";
    public DbSet<MatPregnancy> Pregnancies => Set<MatPregnancy>();
    public DbSet<MatVisit> Visits => Set<MatVisit>();
    public DbSet<MatBirth> Births => Set<MatBirth>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SpecDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<MatPregnancy>(e =>
        {
            e.ToTable("Pregnancies"); e.HasIndex(x => new { x.PatientId, x.Status }); e.HasIndex(x => x.DueDate);
            e.Property(x => x.Carer).HasMaxLength(150); e.Property(x => x.RiskFactors).HasMaxLength(1000); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.EndReason).HasMaxLength(300); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasMany(x => x.Visits).WithOne().HasForeignKey(x => x.PregnancyId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Births).WithOne().HasForeignKey(x => x.PregnancyId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<MatVisit>(e => { e.ToTable("Visits"); e.HasIndex(x => x.Date); e.Property(x => x.Note).HasMaxLength(1000); e.Property(x => x.Warnings).HasMaxLength(500); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<MatBirth>(e =>
        {
            e.ToTable("Births"); e.HasIndex(x => x.BornAt); e.HasIndex(x => x.BabyPatientId); e.Property(x => x.Mode).HasConversion<string>().HasMaxLength(10); e.Property(x => x.BabySex).HasMaxLength(10);
            e.Property(x => x.Note).HasMaxLength(1000); e.Property(x => x.Warnings).HasMaxLength(500); e.Property(x => x.RecordedBy).HasMaxLength(100);
        });
    }
}

// ---------------- ICU ----------------
/// <summary>Choices for IcuStay.Status.</summary>
public enum IcuStatus { Admitted = 1, Discharged = 2, Died = 3 }

/// <summary>A patient's stay in intensive care.</summary>
public sealed class IcuStay
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Bed { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTimeOffset AdmittedAt { get; set; }
    public string AdmittedBy { get; set; } = "";
    public IcuStatus Status { get; set; } = IcuStatus.Admitted;
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
    /// <summary>Where the patient went afterwards.</summary>
    public string? Destination { get; set; }
    public List<IcuScore> Scores { get; set; } = [];
    public List<IcuFluid> Fluids { get; set; } = [];
}

/// <summary>A SOFA score from the worst values of the day.</summary>
public sealed class IcuScore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StayId { get; set; }
    public DateOnly Day { get; set; }
    /// <summary>Ratio of blood oxygen to inspired oxygen.</summary>
    public int? PaO2FiO2 { get; set; }
    /// <summary>True when on a ventilator.</summary>
    public bool Ventilated { get; set; }
    /// <summary>Platelet count, ×10⁹/L.</summary>
    public int? Platelets { get; set; }
    /// <summary>Bilirubin in µmol/L.</summary>
    public int? Bilirubin { get; set; }
    /// <summary>Mean arterial pressure in mmHg.</summary>
    public int? MeanArterialPressure { get; set; }
    /// <summary>0 none, 1 dopamine ≤5 or dobutamine, 2 dopamine >5 or (nor)adrenaline ≤0.1, 3 dopamine >15 or (nor)adrenaline >0.1.</summary>
    public int Vasopressors { get; set; }
    /// <summary>Glasgow Coma Scale, 3 to 15.</summary>
    public int? Gcs { get; set; }
    /// <summary>Creatinine in µmol/L.</summary>
    public int? Creatinine { get; set; }
    /// <summary>Urine in mL per day.</summary>
    public int? UrineMlPerDay { get; set; }
    /// <summary>Lung score, 0 to 4.</summary>
    public int Respiration { get; set; }
    /// <summary>Clotting score, 0 to 4.</summary>
    public int Coagulation { get; set; }
    /// <summary>Liver score, 0 to 4.</summary>
    public int Liver { get; set; }
    /// <summary>Heart and circulation score, 0 to 4.</summary>
    public int Cardiovascular { get; set; }
    /// <summary>Nervous system score, 0 to 4.</summary>
    public int Neurological { get; set; }
    /// <summary>Kidney score, 0 to 4.</summary>
    public int Renal { get; set; }
    public int Total { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Fluid given to or lost by an intensive care patient.</summary>
public sealed class IcuFluid
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StayId { get; set; }
    public DateTimeOffset At { get; set; }
    /// <summary>Positive = in (IV, oral, feed); negative = out (urine, drains, losses).</summary>
    public int Ml { get; set; }
    /// <summary>Name of the fluid.</summary>
    public string What { get; set; } = "";
    public string By { get; set; } = "";
}

/// <summary>Database tables of the Intensive care module and how they are stored (keys, lengths, indexes).</summary>
public sealed class IcuDbContext(DbContextOptions<IcuDbContext> options) : DbContext(options)
{
    public const string Schema = "icu";
    public DbSet<IcuStay> Stays => Set<IcuStay>();
    public DbSet<IcuScore> Scores => Set<IcuScore>();
    public DbSet<IcuFluid> Fluids => Set<IcuFluid>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SpecDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<IcuStay>(e =>
        {
            e.ToTable("Stays"); e.HasIndex(x => new { x.PatientId, x.Status }); e.HasIndex(x => x.Status);
            e.Property(x => x.Bed).HasMaxLength(20); e.Property(x => x.Reason).HasMaxLength(300); e.Property(x => x.AdmittedBy).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.EndedBy).HasMaxLength(100); e.Property(x => x.Destination).HasMaxLength(150);
            e.HasMany(x => x.Scores).WithOne().HasForeignKey(x => x.StayId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Fluids).WithOne().HasForeignKey(x => x.StayId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<IcuScore>(e => { e.ToTable("Scores"); e.HasIndex(x => new { x.StayId, x.Day }).IsUnique(); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<IcuFluid>(e => { e.ToTable("Fluids"); e.HasIndex(x => new { x.StayId, x.At }); e.Property(x => x.What).HasMaxLength(100); e.Property(x => x.By).HasMaxLength(100); });
    }
}

// ---------------- Oncology ----------------
/// <summary>Choices for OncPlan.Status.</summary>
public enum PlanStatus { Active = 1, Completed = 2, Stopped = 3 }
/// <summary>Choices for OncCycle.Status and CycleInput.Status.</summary>
public enum CycleStatus { Given = 1, Delayed = 2, Reduced = 3, Omitted = 4 }

/// <summary>A standard chemotherapy regimen.</summary>
public sealed class OncRegimen
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    /// <summary>Tumour type.</summary>
    public string? Tumour { get; set; }
    /// <summary>Usual number of cycles.</summary>
    public int Cycles { get; set; }
    /// <summary>Days between cycles.</summary>
    public int IntervalDays { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public List<OncRegimenDrug> Drugs { get; set; } = [];
}

/// <summary>One medicine in a chemotherapy regimen.</summary>
public sealed class OncRegimenDrug
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RegimenId { get; set; }
    /// <summary>Medicine name.</summary>
    public required string Drug { get; set; }
    /// <summary>Dose per m² of body surface area (mg/m²), or a flat dose when PerSquareMetre is false.</summary>
    public decimal Dose { get; set; }
    /// <summary>True when the dose is per m² of body surface.</summary>
    public bool PerSquareMetre { get; set; } = true;
    public string Route { get; set; } = "IV";
    /// <summary>Days in the cycle it is given, e.g. "1" or "1,8".</summary>
    public string Days { get; set; } = "1";
    public int Sort { get; set; }
}

/// <summary>A patient's chemotherapy plan.</summary>
public sealed class OncPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid RegimenId { get; set; }
    /// <summary>Regimen.</summary>
    public string RegimenName { get; set; } = "";
    /// <summary>Aim of treatment, for example curative.</summary>
    public string? Intent { get; set; }
    /// <summary>Height in cm.</summary>
    public int HeightCm { get; set; }
    /// <summary>Weight in kg.</summary>
    public decimal WeightKg { get; set; }
    /// <summary>Body surface area in m², used for doses.</summary>
    public decimal BodySurfaceArea { get; set; }
    /// <summary>Planned start date.</summary>
    public DateOnly StartOn { get; set; }
    /// <summary>Number of cycles.</summary>
    public int Cycles { get; set; }
    /// <summary>Days between cycles.</summary>
    public int IntervalDays { get; set; }
    public PlanStatus Status { get; set; } = PlanStatus.Active;
    public string? EndReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public List<OncCycle> Given { get; set; } = [];
}

/// <summary>One cycle of chemotherapy.</summary>
public sealed class OncCycle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlanId { get; set; }
    public int Number { get; set; }
    public DateOnly Date { get; set; }
    public CycleStatus Status { get; set; }
    /// <summary>Percentage of the planned dose given (100 normally).</summary>
    public int DosePercent { get; set; } = 100;
    /// <summary>Worst toxicity grade since the last cycle (CTCAE 0–5).</summary>
    public int ToxicityGrade { get; set; }
    /// <summary>Side effects, with their grade.</summary>
    public string? Toxicity { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A cancer team meeting about a patient.</summary>
public sealed class OncMdt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>Tumour type.</summary>
    public string Tumour { get; set; } = "";
    /// <summary>Question for the meeting.</summary>
    public string Question { get; set; } = "";
    public string? Outcome { get; set; }
    /// <summary>Who was there.</summary>
    public string? Attendees { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Database tables of the Oncology module and how they are stored (keys, lengths, indexes).</summary>
public sealed class OncDbContext(DbContextOptions<OncDbContext> options) : DbContext(options)
{
    public const string Schema = "onc";
    public DbSet<OncRegimen> Regimens => Set<OncRegimen>();
    public DbSet<OncRegimenDrug> RegimenDrugs => Set<OncRegimenDrug>();
    public DbSet<OncPlan> Plans => Set<OncPlan>();
    public DbSet<OncCycle> Cycles => Set<OncCycle>();
    public DbSet<OncMdt> Mdts => Set<OncMdt>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SpecDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<OncRegimen>(e =>
        {
            e.ToTable("Regimens"); e.HasIndex(x => x.Name).IsUnique(); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Tumour).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasMany(x => x.Drugs).WithOne().HasForeignKey(x => x.RegimenId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OncRegimenDrug>(e => { e.ToTable("RegimenDrugs"); e.Property(x => x.Drug).HasMaxLength(100); e.Property(x => x.Dose).HasPrecision(9, 2); e.Property(x => x.Route).HasMaxLength(20); e.Property(x => x.Days).HasMaxLength(50); });
        b.Entity<OncPlan>(e =>
        {
            e.ToTable("Plans"); e.HasIndex(x => new { x.PatientId, x.Status }); e.Property(x => x.RegimenName).HasMaxLength(100); e.Property(x => x.Intent).HasMaxLength(50);
            e.Property(x => x.WeightKg).HasPrecision(5, 1); e.Property(x => x.BodySurfaceArea).HasPrecision(4, 2); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.EndReason).HasMaxLength(300); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.ApprovedBy).HasMaxLength(100);
            e.HasOne<OncRegimen>().WithMany().HasForeignKey(x => x.RegimenId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Given).WithOne().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OncCycle>(e =>
        {
            e.ToTable("Cycles"); e.HasIndex(x => new { x.PlanId, x.Number }).IsUnique(); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Toxicity).HasMaxLength(300); e.Property(x => x.Note).HasMaxLength(500); e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<OncMdt>(e =>
        {
            e.ToTable("Mdts"); e.HasIndex(x => new { x.PatientId, x.Date }); e.Property(x => x.Tumour).HasMaxLength(100); e.Property(x => x.Question).HasMaxLength(500);
            e.Property(x => x.Outcome).HasMaxLength(1000); e.Property(x => x.Attendees).HasMaxLength(500); e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

// ---------------- Mental health ----------------
/// <summary>Choices for MhEpisode.Status.</summary>
public enum MhStatus { Open = 1, Closed = 2 }
/// <summary>Choices for MhEpisode.Observation, EpisodeInput.Observation, EpisodeUpdate.Observation.</summary>
public enum ObservationLevel { General = 1, Intermittent = 2, Continuous = 3 }

/// <summary>An episode of mental health care.</summary>
public sealed class MhEpisode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateOnly StartedOn { get; set; }
    /// <summary>Team caring for the patient.</summary>
    public string Team { get; set; } = "";
    /// <summary>"Voluntary", or the section of the local mental health act, e.g. "Section 30 (CTO)".</summary>
    public string LegalStatus { get; set; } = "Voluntary";
    /// <summary>When the legal status must next be reviewed (null when voluntary).</summary>
    public DateOnly? LegalReviewDue { get; set; }
    public ObservationLevel Observation { get; set; } = ObservationLevel.General;
    /// <summary>Key worker.</summary>
    public string? KeyWorker { get; set; }
    public MhStatus Status { get; set; } = MhStatus.Open;
    public DateTimeOffset? ClosedAt { get; set; }
    /// <summary>Why it was closed.</summary>
    public string? CloseReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<MhRisk> Risks { get; set; } = [];
    public List<MhHonos> Honos { get; set; } = [];
    public List<MhLeave> Leave { get; set; } = [];
}

/// <summary>A mental health risk assessment.</summary>
public sealed class MhRisk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    /// <summary>Low/Medium/High for self-harm, harm to others and vulnerability.</summary>
    public string SelfHarm { get; set; } = "Low";
    /// <summary>Risk to other people.</summary>
    public string Others { get; set; } = "Low";
    public string Vulnerability { get; set; } = "Low";
    /// <summary>Plan to keep people safe.</summary>
    public string? Plan { get; set; }
    /// <summary>When it must be reviewed.</summary>
    public DateOnly ReviewBy { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A HoNOS outcome score at one point in a mental health episode.</summary>
public sealed class MhHonos
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    /// <summary>12 item scores 0–4, comma separated (9 = not known).</summary>
    public string Items { get; set; } = "";
    public int Total { get; set; }
    public string Stage { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Leave from a mental health ward.</summary>
public sealed class MhLeave
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    public DateTimeOffset From { get; set; }
    /// <summary>When the patient is due back.</summary>
    public DateTimeOffset Until { get; set; }
    /// <summary>Conditions of the leave.</summary>
    public string Conditions { get; set; } = "";
    public string ApprovedBy { get; set; } = "";
    public DateTimeOffset? ReturnedAt { get; set; }
    /// <summary>Note on return.</summary>
    public string? ReturnNote { get; set; }
}

/// <summary>Database tables of the Mental health module and how they are stored (keys, lengths, indexes).</summary>
public sealed class MhDbContext(DbContextOptions<MhDbContext> options) : DbContext(options)
{
    public const string Schema = "mh";
    public DbSet<MhEpisode> Episodes => Set<MhEpisode>();
    public DbSet<MhRisk> Risks => Set<MhRisk>();
    public DbSet<MhHonos> Honos => Set<MhHonos>();
    public DbSet<MhLeave> Leave => Set<MhLeave>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SpecDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<MhEpisode>(e =>
        {
            e.ToTable("Episodes"); e.HasIndex(x => new { x.PatientId, x.Status }); e.HasIndex(x => x.LegalReviewDue);
            e.Property(x => x.Team).HasMaxLength(100); e.Property(x => x.LegalStatus).HasMaxLength(100); e.Property(x => x.Observation).HasConversion<string>().HasMaxLength(14);
            e.Property(x => x.KeyWorker).HasMaxLength(100); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(8); e.Property(x => x.CloseReason).HasMaxLength(300); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasMany(x => x.Risks).WithOne().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Honos).WithOne().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Leave).WithOne().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<MhRisk>(e =>
        {
            e.ToTable("Risks"); e.Property(x => x.SelfHarm).HasMaxLength(6); e.Property(x => x.Others).HasMaxLength(6); e.Property(x => x.Vulnerability).HasMaxLength(6);
            e.Property(x => x.Plan).HasMaxLength(1000); e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<MhHonos>(e => { e.ToTable("Honos"); e.Property(x => x.Items).HasMaxLength(40); e.Property(x => x.Stage).HasMaxLength(20); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<MhLeave>(e => { e.ToTable("Leave"); e.Property(x => x.Conditions).HasMaxLength(500); e.Property(x => x.ApprovedBy).HasMaxLength(100); e.Property(x => x.ReturnNote).HasMaxLength(300); });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class SpecDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create MatDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class MatDbContextFactory : IDesignTimeDbContextFactory<MatDbContext> { public MatDbContext CreateDbContext(string[] args) => new(SpecDb.Design<MatDbContext>(MatDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create IcuDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class IcuDbContextFactory : IDesignTimeDbContextFactory<IcuDbContext> { public IcuDbContext CreateDbContext(string[] args) => new(SpecDb.Design<IcuDbContext>(IcuDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create OncDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class OncDbContextFactory : IDesignTimeDbContextFactory<OncDbContext> { public OncDbContext CreateDbContext(string[] args) => new(SpecDb.Design<OncDbContext>(OncDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create MhDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class MhDbContextFactory : IDesignTimeDbContextFactory<MhDbContext> { public MhDbContext CreateDbContext(string[] args) => new(SpecDb.Design<MhDbContext>(MhDbContext.Schema)); }
