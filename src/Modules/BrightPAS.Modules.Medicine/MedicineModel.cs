using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Medicine;

// Medical specialties 2 (0.71.0, ADR 0088): renal dialysis, blood bank and transfusion, cardiology, and general medicine scores for the
// smaller specialties. Each is its own licence and schema. CSSD is already the Assets module (trays, loads, patient traceability).
// BrightPAS suggests; clinicians decide.

/// <summary>The Renal dialysis module. Dialysis patients, chairs and schedules, sessions with weights, URR and Kt/V, access and complications.</summary>
public sealed class RenalModule : IPasModule
{
    public const string Id = "renal";
    public ModuleManifest Manifest { get; } = new(Id, "Renal dialysis", typeof(RenalModule).Assembly.GetName().Version ?? new Version(0, 0), RenDbContext.Schema, [],
        "Dialysis patients, chairs and schedules, sessions with weights, URR and Kt/V, access and complications.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RenDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RenDbContext.Schema));
        services.AddScoped<RenalService>();
    }
}

/// <summary>The Blood bank and transfusion module. Group and screen, blood stock, compatible issue, two-person bedside check, transfusion observations and reactions.</summary>
public sealed class BloodBankModule : IPasModule
{
    public const string Id = "bloodbank";
    public ModuleManifest Manifest { get; } = new(Id, "Blood bank and transfusion", typeof(BloodBankModule).Assembly.GetName().Version ?? new Version(0, 0), BbDbContext.Schema, [],
        "Group and screen, blood stock, compatible issue, two-person bedside check, transfusion observations and reactions.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<BbDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, BbDbContext.Schema));
        services.AddScoped<BloodBankService>();
    }
}

/// <summary>The Cardiology module. Cardiac tests and procedures (ECG, echo, angiogram, PCI, pacemaker), implanted devices with checks due, stroke and bleeding risk scores.</summary>
public sealed class CardiologyModule : IPasModule
{
    public const string Id = "cardiology";
    public ModuleManifest Manifest { get; } = new(Id, "Cardiology", typeof(CardiologyModule).Assembly.GetName().Version ?? new Version(0, 0), CardDbContext.Schema, [],
        "Cardiac tests and procedures (ECG, echo, angiogram, PCI, pacemaker), implanted devices with checks due, stroke and bleeding risk scores.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<CardDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, CardDbContext.Schema));
        services.AddScoped<CardiologyService>();
    }
}

/// <summary>The General medicine and smaller specialties module. Scores for respiratory, stroke, liver, kidney and clotting care (CURB-65, ABCD², Child-Pugh, eGFR, Wells), kept in the patient's record.</summary>
public sealed class GeneralMedicineModule : IPasModule
{
    public const string Id = "medicine";
    public ModuleManifest Manifest { get; } = new(Id, "General medicine and smaller specialties", typeof(GeneralMedicineModule).Assembly.GetName().Version ?? new Version(0, 0), MedDbContext.Schema, [],
        "Scores for respiratory, stroke, liver, kidney and clotting care (CURB-65, ABCD², Child-Pugh, eGFR, Wells), kept in the patient's record.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<MedDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, MedDbContext.Schema));
        services.AddScoped<MedicineScoreService>();
    }
}

// ---------------- Renal ----------------
/// <summary>Choices for RenPatient.Modality and RenalInput.Modality.</summary>
public enum DialysisModality { Haemodialysis = 1, Haemodiafiltration = 2, Peritoneal = 3 }
/// <summary>Choices for RenPatient.Status and RenalInput.Status.</summary>
public enum RenalStatus { Active = 1, Transplanted = 2, Stopped = 3, Died = 4 }

/// <summary>A patient on dialysis.</summary>
public sealed class RenPatient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DialysisModality Modality { get; set; }
    /// <summary>Fistula, graft, tunnelled line or PD catheter, with side.</summary>
    public string Access { get; set; } = "";
    /// <summary>Target weight after dialysis, in kg.</summary>
    public decimal DryWeightKg { get; set; }
    /// <summary>Days as Mon,Wed,Fri.</summary>
    public string Days { get; set; } = "";
    /// <summary>Usual shift.</summary>
    public string? Shift { get; set; }
    /// <summary>Usual chair.</summary>
    public string? Chair { get; set; }
    public string? Notes { get; set; }
    public RenalStatus Status { get; set; } = RenalStatus.Active;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public List<RenSession> Sessions { get; set; } = [];
}

/// <summary>One dialysis session.</summary>
public sealed class RenSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RenalPatientId { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>Chair used.</summary>
    public string? Chair { get; set; }
    /// <summary>Weight before, in kg.</summary>
    public decimal PreWeightKg { get; set; }
    /// <summary>Weight after, in kg.</summary>
    public decimal PostWeightKg { get; set; }
    public int Minutes { get; set; }
    /// <summary>Systolic blood pressure before, in mmHg.</summary>
    public int? PreSystolic { get; set; }
    /// <summary>Systolic blood pressure after, in mmHg.</summary>
    public int? PostSystolic { get; set; }
    /// <summary>Urea before, in mmol/L.</summary>
    public decimal? PreUrea { get; set; }
    /// <summary>Urea after, in mmol/L.</summary>
    public decimal? PostUrea { get; set; }
    /// <summary>Urea reduction ratio, percent.</summary>
    public decimal? Urr { get; set; }
    /// <summary>Single-pool Kt/V (Daugirdas second generation).</summary>
    public decimal? KtV { get; set; }
    /// <summary>Problems during the session.</summary>
    public string? Complications { get; set; }
    /// <summary>Findings that need attention.</summary>
    public string? Warnings { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Database tables of the Renal dialysis module and how they are stored (keys, lengths, indexes).</summary>
public sealed class RenDbContext(DbContextOptions<RenDbContext> options) : DbContext(options)
{
    public const string Schema = "ren";
    public DbSet<RenPatient> Patients => Set<RenPatient>();
    public DbSet<RenSession> Sessions => Set<RenSession>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => MedDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RenPatient>(e =>
        {
            e.ToTable("Patients"); e.HasIndex(x => x.PatientId).IsUnique(); e.HasIndex(x => x.Status);
            e.Property(x => x.Modality).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Access).HasMaxLength(100); e.Property(x => x.DryWeightKg).HasPrecision(5, 1); e.Property(x => x.Days).HasMaxLength(30);
            e.Property(x => x.Shift).HasMaxLength(20); e.Property(x => x.Chair).HasMaxLength(20); e.Property(x => x.Notes).HasMaxLength(1000); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasMany(x => x.Sessions).WithOne().HasForeignKey(x => x.RenalPatientId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<RenSession>(e =>
        {
            e.ToTable("Sessions"); e.HasIndex(x => new { x.RenalPatientId, x.Date }).IsUnique(); e.HasIndex(x => x.Date);
            e.Property(x => x.Chair).HasMaxLength(20); e.Property(x => x.PreWeightKg).HasPrecision(5, 1); e.Property(x => x.PostWeightKg).HasPrecision(5, 1);
            e.Property(x => x.PreUrea).HasPrecision(5, 1); e.Property(x => x.PostUrea).HasPrecision(5, 1); e.Property(x => x.Urr).HasPrecision(4, 1); e.Property(x => x.KtV).HasPrecision(4, 2);
            e.Property(x => x.Complications).HasMaxLength(500); e.Property(x => x.Warnings).HasMaxLength(500); e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

// ---------------- Blood bank ----------------
/// <summary>Choices for BbUnit.Product, BbTransfusion.Product, UnitInput.Product.</summary>
public enum BloodProduct { RedCells = 1, Plasma = 2, Platelets = 3, Cryoprecipitate = 4 }
/// <summary>Choices for BbUnit.Status.</summary>
public enum UnitStatus { Available = 1, Reserved = 2, Issued = 3, Transfused = 4, Returned = 5, Discarded = 6 }
/// <summary>Choices for BbTransfusion.Status.</summary>
public enum TransfusionStatus { Issued = 1, Started = 2, Completed = 3, Stopped = 4, Returned = 5 }

/// <summary>A group and screen sample result (valid 72 hours by default).</summary>
public sealed class BbGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>ABO and RhD, e.g. O Pos, AB Neg.</summary>
    public string BloodGroup { get; set; } = "";
    /// <summary>True when the antibody screen was positive.</summary>
    public bool AntibodiesFound { get; set; }
    /// <summary>Antibodies found.</summary>
    public string? Antibodies { get; set; }
    /// <summary>When the sample was taken.</summary>
    public DateTimeOffset SampleAt { get; set; }
    public DateTimeOffset ValidUntil { get; set; }
    /// <summary>For example irradiated or CMV negative.</summary>
    public string? SpecialRequirements { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A unit of blood held in the blood fridge.</summary>
public sealed class BbUnit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Donation number from the blood service label (ISBT 128 or local).</summary>
    public string UnitNumber { get; set; } = "";
    public BloodProduct Product { get; set; }
    /// <summary>ABO and RhD group on the bag.</summary>
    public string BloodGroup { get; set; } = "";
    /// <summary>When it can no longer be given.</summary>
    public DateOnly Expires { get; set; }
    public UnitStatus Status { get; set; } = UnitStatus.Available;
    public Guid? PatientId { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public string ReceivedBy { get; set; } = "";
}

/// <summary>One unit of blood given to a patient, with the two-person check.</summary>
public sealed class BbTransfusion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>The blood unit.</summary>
    public Guid UnitId { get; set; }
    /// <summary>Donation number on the bag.</summary>
    public string UnitNumber { get; set; } = "";
    /// <summary>Blood product, for example red cells.</summary>
    public BloodProduct Product { get; set; }
    public string Indication { get; set; } = "";
    public TransfusionStatus Status { get; set; } = TransfusionStatus.Issued;
    public DateTimeOffset IssuedAt { get; set; }
    public string IssuedBy { get; set; } = "";
    /// <summary>Bedside check: two different staff confirm patient identity against the unit.</summary>
    public string? CheckedBy { get; set; }
    /// <summary>Second person who checked patient and unit.</summary>
    public string? SecondCheckBy { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    /// <summary>Volume given in mL.</summary>
    public int? VolumeMl { get; set; }
    /// <summary>Reaction, if any; see the values.</summary>
    public string? Reaction { get; set; }
    public string? Note { get; set; }
    public List<BbObservation> Observations { get; set; } = [];
}

/// <summary>Observations taken during a transfusion.</summary>
public sealed class BbObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TransfusionId { get; set; }
    public DateTimeOffset At { get; set; }
    /// <summary>Before, 15 minutes, end.</summary>
    public string Stage { get; set; } = "";
    /// <summary>Temperature in °C.</summary>
    public decimal? Temperature { get; set; }
    /// <summary>Heart rate per minute.</summary>
    public int? Pulse { get; set; }
    /// <summary>Systolic blood pressure in mmHg.</summary>
    public int? Systolic { get; set; }
    /// <summary>Breaths per minute.</summary>
    public int? RespRate { get; set; }
    /// <summary>Changes that may mean a reaction.</summary>
    public string? Warnings { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Database tables of the Blood bank and transfusion module and how they are stored (keys, lengths, indexes).</summary>
public sealed class BbDbContext(DbContextOptions<BbDbContext> options) : DbContext(options)
{
    public const string Schema = "bb";
    public DbSet<BbGroup> Groups => Set<BbGroup>();
    public DbSet<BbUnit> Units => Set<BbUnit>();
    public DbSet<BbTransfusion> Transfusions => Set<BbTransfusion>();
    public DbSet<BbObservation> Observations => Set<BbObservation>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => MedDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<BbGroup>(e =>
        {
            e.ToTable("Groups"); e.HasIndex(x => new { x.PatientId, x.SampleAt }); e.Property(x => x.BloodGroup).HasMaxLength(8); e.Property(x => x.Antibodies).HasMaxLength(200);
            e.Property(x => x.SpecialRequirements).HasMaxLength(200); e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<BbUnit>(e =>
        {
            e.ToTable("Units"); e.HasIndex(x => x.UnitNumber).IsUnique(); e.HasIndex(x => new { x.Status, x.Product }); e.HasIndex(x => x.PatientId);
            e.Property(x => x.UnitNumber).HasMaxLength(30); e.Property(x => x.Product).HasConversion<string>().HasMaxLength(16); e.Property(x => x.BloodGroup).HasMaxLength(8);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Note).HasMaxLength(300); e.Property(x => x.ReceivedBy).HasMaxLength(100);
        });
        b.Entity<BbTransfusion>(e =>
        {
            e.ToTable("Transfusions"); e.HasIndex(x => new { x.PatientId, x.IssuedAt }); e.HasIndex(x => x.UnitId); e.HasIndex(x => x.Status);
            e.Property(x => x.UnitNumber).HasMaxLength(30); e.Property(x => x.Product).HasConversion<string>().HasMaxLength(16); e.Property(x => x.Indication).HasMaxLength(300);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.IssuedBy).HasMaxLength(100); e.Property(x => x.CheckedBy).HasMaxLength(100);
            e.Property(x => x.SecondCheckBy).HasMaxLength(100); e.Property(x => x.Reaction).HasMaxLength(500); e.Property(x => x.Note).HasMaxLength(500);
            e.HasMany(x => x.Observations).WithOne().HasForeignKey(x => x.TransfusionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<BbObservation>(e =>
        {
            e.ToTable("Observations"); e.Property(x => x.Stage).HasMaxLength(12); e.Property(x => x.Temperature).HasPrecision(4, 1); e.Property(x => x.Warnings).HasMaxLength(300);
            e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

// ---------------- Cardiology ----------------
/// <summary>Choices for CardProcedure.Kind and ProcedureInput.Kind.</summary>
public enum CardTestKind { Ecg = 1, Echo = 2, ExerciseTest = 3, Holter = 4, Angiogram = 5, Pci = 6, Pacemaker = 7, Icd = 8, Cardioversion = 9, Ablation = 10 }

/// <summary>A cardiology test or procedure, such as an ECG, echo or angiogram.</summary>
public sealed class CardProcedure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public CardTestKind Kind { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>Heart rhythm seen.</summary>
    public string? Rhythm { get; set; }
    /// <summary>Left ventricular ejection fraction, percent (echo, angiogram).</summary>
    public int? Lvef { get; set; }
    /// <summary>What was found.</summary>
    public string Findings { get; set; } = "";
    /// <summary>Person who did it.</summary>
    public string? Operator { get; set; }
    /// <summary>Findings that need attention.</summary>
    public string? Warnings { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A pacemaker or other cardiac device implanted in a patient.</summary>
public sealed class CardDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Pacemaker, ICD, CRT, loop recorder.</summary>
    public string Kind { get; set; } = "";
    /// <summary>Maker.</summary>
    public string Maker { get; set; } = "";
    /// <summary>Model name.</summary>
    public string Model { get; set; } = "";
    public string Serial { get; set; } = "";
    /// <summary>Date it was implanted.</summary>
    public DateOnly Implanted { get; set; }
    /// <summary>True when MRI is allowed under conditions.</summary>
    public bool MriConditional { get; set; }
    /// <summary>Months between checks.</summary>
    public int CheckMonths { get; set; } = 12;
    /// <summary>Date of the last check.</summary>
    public DateOnly? LastCheck { get; set; }
    /// <summary>Date the next check is due.</summary>
    public DateOnly NextCheck { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Note { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A cardiology risk score worked out for a patient.</summary>
public sealed class CardScore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Cha2ds2Vasc, HasBled or Heart.</summary>
    public string Kind { get; set; } = "";
    /// <summary>The answers used, so the score can be checked.</summary>
    public string Answers { get; set; } = "";
    /// <summary>The score.</summary>
    public int Score { get; set; }
    /// <summary>Suggested action; the clinician decides.</summary>
    public string Advice { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Database tables of the Cardiology module and how they are stored (keys, lengths, indexes).</summary>
public sealed class CardDbContext(DbContextOptions<CardDbContext> options) : DbContext(options)
{
    public const string Schema = "card";
    public DbSet<CardProcedure> Procedures => Set<CardProcedure>();
    public DbSet<CardDevice> Devices => Set<CardDevice>();
    public DbSet<CardScore> Scores => Set<CardScore>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => MedDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<CardProcedure>(e =>
        {
            e.ToTable("Procedures"); e.HasIndex(x => new { x.PatientId, x.Date }); e.HasIndex(x => x.Date); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Rhythm).HasMaxLength(60); e.Property(x => x.Findings).HasMaxLength(2000); e.Property(x => x.Operator).HasMaxLength(100);
            e.Property(x => x.Warnings).HasMaxLength(300); e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<CardDevice>(e =>
        {
            e.ToTable("Devices"); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.IsActive, x.NextCheck }); e.HasIndex(x => x.Serial);
            e.Property(x => x.Kind).HasMaxLength(30); e.Property(x => x.Maker).HasMaxLength(60); e.Property(x => x.Model).HasMaxLength(60); e.Property(x => x.Serial).HasMaxLength(40);
            e.Property(x => x.Note).HasMaxLength(500); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<CardScore>(e =>
        {
            e.ToTable("Scores"); e.HasIndex(x => new { x.PatientId, x.At }); e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.Answers).HasMaxLength(1000);
            e.Property(x => x.Advice).HasMaxLength(300); e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

// ---------------- General medicine ----------------
/// <summary>A score kept in the patient's record (CURB-65, ABCD², Child-Pugh, eGFR, Wells PE).</summary>
public sealed class MedScore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Kind { get; set; } = "";
    /// <summary>The answers used, so the score can be checked.</summary>
    public string Answers { get; set; } = "";
    public decimal Value { get; set; }
    /// <summary>The score or class.</summary>
    public string Result { get; set; } = "";
    /// <summary>Suggested action; the clinician decides.</summary>
    public string Advice { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>Database tables of the General medicine and smaller specialties module and how they are stored (keys, lengths, indexes).</summary>
public sealed class MedDbContext(DbContextOptions<MedDbContext> options) : DbContext(options)
{
    public const string Schema = "med";
    public DbSet<MedScore> Scores => Set<MedScore>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => MedDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<MedScore>(e =>
        {
            e.ToTable("Scores"); e.HasIndex(x => new { x.PatientId, x.At }); e.HasIndex(x => x.Kind); e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.Answers).HasMaxLength(1000);
            e.Property(x => x.Value).HasPrecision(7, 2); e.Property(x => x.Result).HasMaxLength(60); e.Property(x => x.Advice).HasMaxLength(300); e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class MedDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create RenDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RenDbContextFactory : IDesignTimeDbContextFactory<RenDbContext> { public RenDbContext CreateDbContext(string[] args) => new(MedDb.Design<RenDbContext>(RenDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create BbDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class BbDbContextFactory : IDesignTimeDbContextFactory<BbDbContext> { public BbDbContext CreateDbContext(string[] args) => new(MedDb.Design<BbDbContext>(BbDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create CardDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class CardDbContextFactory : IDesignTimeDbContextFactory<CardDbContext> { public CardDbContext CreateDbContext(string[] args) => new(MedDb.Design<CardDbContext>(CardDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create MedDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class MedDbContextFactory : IDesignTimeDbContextFactory<MedDbContext> { public MedDbContext CreateDbContext(string[] args) => new(MedDb.Design<MedDbContext>(MedDbContext.Schema)); }
