using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Specialties;

// Medical specialties 1 (0.70.0, ADR 0087): maternity, intensive care, oncology and mental health. Each is its own licence and schema,
// built in one project so they share helpers (scores, dose maths). BrightPAS suggests; clinicians decide.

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
public enum PregnancyStatus { Antenatal = 1, Delivered = 2, Ended = 3 }
public enum BirthMode { Vaginal = 1, Assisted = 2, Caesarean = 3 }

public sealed class MatPregnancy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateOnly? LastPeriod { get; set; }
    /// <summary>Estimated due date (from the last period, or set from a dating scan).</summary>
    public DateOnly DueDate { get; set; }
    public bool DatedByScan { get; set; }
    public int Gravida { get; set; }
    public int Parity { get; set; }
    /// <summary>Lead maternity carer (midwife, GP or obstetrician).</summary>
    public string? Carer { get; set; }
    public string? RiskFactors { get; set; }
    public PregnancyStatus Status { get; set; } = PregnancyStatus.Antenatal;
    public string? EndReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<MatVisit> Visits { get; set; } = [];
    public List<MatBirth> Births { get; set; } = [];
}

public sealed class MatVisit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PregnancyId { get; set; }
    public DateOnly Date { get; set; }
    public int GestationDays { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? FundalHeightCm { get; set; }
    public int? FetalHeartRate { get; set; }
    /// <summary>Urine protein: 0 (none) to 4 (++++).</summary>
    public int? UrineProtein { get; set; }
    public bool ReducedMovements { get; set; }
    public string? Note { get; set; }
    /// <summary>Warning signs found (pre-eclampsia, fetal heart, size), for the clinician.</summary>
    public string? Warnings { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

public sealed class MatBirth
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PregnancyId { get; set; }
    public DateTimeOffset BornAt { get; set; }
    public int GestationDays { get; set; }
    public BirthMode Mode { get; set; }
    public string BabySex { get; set; } = "";
    public int WeightGrams { get; set; }
    public int Apgar1 { get; set; }
    public int Apgar5 { get; set; }
    public int BloodLossMl { get; set; }
    public string? Note { get; set; }
    /// <summary>The baby registered as a patient, if done.</summary>
    public Guid? BabyPatientId { get; set; }
    public string? Warnings { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string RecordedBy { get; set; } = "";
}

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
public enum IcuStatus { Admitted = 1, Discharged = 2, Died = 3 }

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
    public int? PaO2FiO2 { get; set; }
    public bool Ventilated { get; set; }
    public int? Platelets { get; set; }
    public int? Bilirubin { get; set; }
    public int? MeanArterialPressure { get; set; }
    /// <summary>0 none, 1 dopamine ≤5 or dobutamine, 2 dopamine >5 or (nor)adrenaline ≤0.1, 3 dopamine >15 or (nor)adrenaline >0.1.</summary>
    public int Vasopressors { get; set; }
    public int? Gcs { get; set; }
    public int? Creatinine { get; set; }
    public int? UrineMlPerDay { get; set; }
    public int Respiration { get; set; }
    public int Coagulation { get; set; }
    public int Liver { get; set; }
    public int Cardiovascular { get; set; }
    public int Neurological { get; set; }
    public int Renal { get; set; }
    public int Total { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

public sealed class IcuFluid
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StayId { get; set; }
    public DateTimeOffset At { get; set; }
    /// <summary>Positive = in (IV, oral, feed); negative = out (urine, drains, losses).</summary>
    public int Ml { get; set; }
    public string What { get; set; } = "";
    public string By { get; set; } = "";
}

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
public enum PlanStatus { Active = 1, Completed = 2, Stopped = 3 }
public enum CycleStatus { Given = 1, Delayed = 2, Reduced = 3, Omitted = 4 }

public sealed class OncRegimen
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string? Tumour { get; set; }
    public int Cycles { get; set; }
    public int IntervalDays { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public List<OncRegimenDrug> Drugs { get; set; } = [];
}

public sealed class OncRegimenDrug
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RegimenId { get; set; }
    public required string Drug { get; set; }
    /// <summary>Dose per m² of body surface area (mg/m²), or a flat dose when PerSquareMetre is false.</summary>
    public decimal Dose { get; set; }
    public bool PerSquareMetre { get; set; } = true;
    public string Route { get; set; } = "IV";
    /// <summary>Days in the cycle it is given, e.g. "1" or "1,8".</summary>
    public string Days { get; set; } = "1";
    public int Sort { get; set; }
}

public sealed class OncPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid RegimenId { get; set; }
    public string RegimenName { get; set; } = "";
    public string? Intent { get; set; }
    public int HeightCm { get; set; }
    public decimal WeightKg { get; set; }
    public decimal BodySurfaceArea { get; set; }
    public DateOnly StartOn { get; set; }
    public int Cycles { get; set; }
    public int IntervalDays { get; set; }
    public PlanStatus Status { get; set; } = PlanStatus.Active;
    public string? EndReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public List<OncCycle> Given { get; set; } = [];
}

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
    public string? Toxicity { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

public sealed class OncMdt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateOnly Date { get; set; }
    public string Tumour { get; set; } = "";
    public string Question { get; set; } = "";
    public string? Outcome { get; set; }
    public string? Attendees { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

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
public enum MhStatus { Open = 1, Closed = 2 }
public enum ObservationLevel { General = 1, Intermittent = 2, Continuous = 3 }

public sealed class MhEpisode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateOnly StartedOn { get; set; }
    public string Team { get; set; } = "";
    /// <summary>"Voluntary", or the section of the local mental health act, e.g. "Section 30 (CTO)".</summary>
    public string LegalStatus { get; set; } = "Voluntary";
    /// <summary>When the legal status must next be reviewed (null when voluntary).</summary>
    public DateOnly? LegalReviewDue { get; set; }
    public ObservationLevel Observation { get; set; } = ObservationLevel.General;
    public string? KeyWorker { get; set; }
    public MhStatus Status { get; set; } = MhStatus.Open;
    public DateTimeOffset? ClosedAt { get; set; }
    public string? CloseReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<MhRisk> Risks { get; set; } = [];
    public List<MhHonos> Honos { get; set; } = [];
    public List<MhLeave> Leave { get; set; } = [];
}

public sealed class MhRisk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    /// <summary>Low/Medium/High for self-harm, harm to others and vulnerability.</summary>
    public string SelfHarm { get; set; } = "Low";
    public string Others { get; set; } = "Low";
    public string Vulnerability { get; set; } = "Low";
    public string? Plan { get; set; }
    public DateOnly ReviewBy { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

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

public sealed class MhLeave
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    public DateTimeOffset From { get; set; }
    public DateTimeOffset Until { get; set; }
    public string Conditions { get; set; } = "";
    public string ApprovedBy { get; set; } = "";
    public DateTimeOffset? ReturnedAt { get; set; }
    public string? ReturnNote { get; set; }
}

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

public sealed class MatDbContextFactory : IDesignTimeDbContextFactory<MatDbContext> { public MatDbContext CreateDbContext(string[] args) => new(SpecDb.Design<MatDbContext>(MatDbContext.Schema)); }
public sealed class IcuDbContextFactory : IDesignTimeDbContextFactory<IcuDbContext> { public IcuDbContext CreateDbContext(string[] args) => new(SpecDb.Design<IcuDbContext>(IcuDbContext.Schema)); }
public sealed class OncDbContextFactory : IDesignTimeDbContextFactory<OncDbContext> { public OncDbContext CreateDbContext(string[] args) => new(SpecDb.Design<OncDbContext>(OncDbContext.Schema)); }
public sealed class MhDbContextFactory : IDesignTimeDbContextFactory<MhDbContext> { public MhDbContext CreateDbContext(string[] args) => new(SpecDb.Design<MhDbContext>(MhDbContext.Schema)); }
