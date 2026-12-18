using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Safety;

// Clinical safety (0.84.0, ADR 0101): home medicines reconciliation on admission and discharge, family violence and child protection
// screening with a restraint and seclusion register, wound and clinical photos from a phone, and theatre utilisation with a suggested
// list order. Each is its own licence.

public sealed class MedRecModule : IPasModule
{
    public const string Id = "medrec";
    public ModuleManifest Manifest { get; } = new(Id, "Medicines reconciliation", typeof(MedRecModule).Assembly.GetName().Version ?? new Version(0, 0), MrecDbContext.Schema, [],
        "The patient's home medicines (from the patient, whānau, GP or pharmacy), a decision for each on admission and on discharge, gaps against the medicines charted, and a discharge medicines list.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<MrecDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, MrecDbContext.Schema));
        services.AddScoped<MedRecService>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<IChartedMedicines, NoChartedMedicines>(services);
    }
}

public sealed class SafeguardingModule : IPasModule
{
    public const string Id = "safeguarding";
    public ModuleManifest Manifest { get; } = new(Id, "Safeguarding", typeof(SafeguardingModule).Assembly.GetName().Version ?? new Version(0, 0), SgDbContext.Schema, [],
        "Family violence and child protection screening (asked, disclosed, risk and actions, kept private), and a restraint and seclusion register with timed checks, debriefs and reports.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<SgDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, SgDbContext.Schema));
        services.AddScoped<SafeguardingService>();
        services.AddScoped<RestraintService>();
    }
}

public sealed class ClinicalPhotosModule : IPasModule
{
    public const string Id = "clinicalphotos";
    public ModuleManifest Manifest { get; } = new(Id, "Clinical photos", typeof(ClinicalPhotosModule).Assembly.GetName().Version ?? new Version(0, 0), CphDbContext.Schema, [],
        "Wound and clinical photos taken on a phone straight into the record: encrypted, location data removed, consent recorded, wound sizes tracked over time. Nothing is kept on the phone.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<CphDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, CphDbContext.Schema));
        services.AddScoped<ClinicalPhotoService>();
    }
}

public sealed class TheatreUtilModule : IPasModule
{
    public const string Id = "theatreutil";
    public ModuleManifest Manifest { get; } = new(Id, "Theatre utilisation", typeof(TheatreUtilModule).Assembly.GetName().Version ?? new Version(0, 0), TuDbContext.Schema, [],
        "Theatre use by list, surgeon and theatre: late starts, overruns, unused time, turnaround and on-the-day cancellations, with delay reasons and a suggested order for each list.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<TuDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, TuDbContext.Schema));
        services.AddScoped<TheatreUtilService>();
    }
}

// ------------------------------------------------------------------ medicines reconciliation
public enum MedSource { Patient = 1, Whanau = 2, GeneralPractice = 3, Pharmacy = 4, NationalRecord = 5, Other = 6 }
public enum RecStage { Admission = 1, Discharge = 2 }
public enum RecDecision { Continue = 1, Change = 2, Withhold = 3, Stop = 4, New = 5 }

public sealed class HomeMed
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Medicine { get; set; }
    public string? Dose { get; set; }
    public string? Route { get; set; }
    public string? Frequency { get; set; }
    public MedSource Source { get; set; }
    public DateOnly? LastTaken { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

public sealed class Reconciliation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public RecStage Stage { get; set; }
    /// <summary>Sources checked, comma separated (at least two is best practice).</summary>
    public required string SourcesChecked { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
    public required string CompletedBy { get; set; }
    public List<RecItem> Items { get; set; } = [];
}

public sealed class RecItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReconciliationId { get; set; }
    public Guid? HomeMedId { get; set; }
    public required string Medicine { get; set; }
    public string? Dose { get; set; }
    public RecDecision Decision { get; set; }
    public string? Reason { get; set; }
}

public sealed class MrecDbContext(DbContextOptions<MrecDbContext> options) : DbContext(options)
{
    public const string Schema = "mrec";
    public DbSet<HomeMed> HomeMeds => Set<HomeMed>();
    public DbSet<Reconciliation> Reconciliations => Set<Reconciliation>();
    public DbSet<RecItem> Items => Set<RecItem>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SftDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<HomeMed>(e => { e.ToTable("HomeMeds"); e.HasIndex(x => x.PatientId); e.Property(x => x.Notes).HasMaxLength(1000); });
        b.Entity<Reconciliation>(e =>
        {
            e.ToTable("Reconciliations"); e.HasIndex(x => new { x.PatientId, x.CompletedAt }); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ReconciliationId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<RecItem>(e => { e.ToTable("Items"); e.Property(x => x.Reason).HasMaxLength(500); });
    }
}

// ------------------------------------------------------------------ safeguarding
public enum ScreenKind { FamilyViolence = 1, ChildProtection = 2 }
public enum NotAskedReason { NotAlone = 1, Declined = 2, TooUnwell = 3, NeedsInterpreter = 4, Other = 5 }
public enum RiskLevel { None = 0, Low = 1, Medium = 2, High = 3 }
public enum RestraintKind { Physical = 1, Mechanical = 2, Environmental = 3, Seclusion = 4 }

public sealed class Screening
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public ScreenKind Kind { get; set; }
    public bool Asked { get; set; }
    public NotAskedReason? NotAsked { get; set; }
    public bool Disclosed { get; set; }
    public RiskLevel Risk { get; set; }
    /// <summary>Actions taken, comma separated (safety plan, social work, police, Oranga Tamariki, specialist service, information given).</summary>
    public string? Actions { get; set; }
    /// <summary>Private notes, encrypted.</summary>
    public byte[]? NotesCipher { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class RestraintEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public RestraintKind Kind { get; set; }
    public required string Ward { get; set; }
    public required string Reason { get; set; }
    public required string LessRestrictiveTried { get; set; }
    public required string AuthorisedBy { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndNote { get; set; }
    public DateTimeOffset? DebriefAt { get; set; }
    public string? Debrief { get; set; }
    public string? DebriefBy { get; set; }
    public bool Injury { get; set; }
    public required string StartedBy { get; set; }
    public List<RestraintCheck> Checks { get; set; } = [];
}

public sealed class RestraintCheck
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    public bool Breathing { get; set; }
    public bool Circulation { get; set; }
    public bool Comfort { get; set; }
    public string? Note { get; set; }
}

public sealed class SgSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }
public sealed class SgCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class SgDbContext(DbContextOptions<SgDbContext> options) : DbContext(options)
{
    public const string Schema = "sg";
    public DbSet<Screening> Screenings => Set<Screening>();
    public DbSet<RestraintEvent> Restraints => Set<RestraintEvent>();
    public DbSet<RestraintCheck> Checks => Set<RestraintCheck>();
    public DbSet<SgSetting> Settings => Set<SgSetting>();
    public DbSet<SgCounter> Counter => Set<SgCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SftDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Screening>(e => { e.ToTable("Screenings"); e.HasIndex(x => new { x.PatientId, x.At }); e.Property(x => x.Actions).HasMaxLength(500); e.Property(x => x.NotesCipher).HasMaxLength(-1); });
        b.Entity<RestraintEvent>(e =>
        {
            e.ToTable("Restraints"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.StartedAt);
            e.Property(x => x.Reason).HasMaxLength(1000); e.Property(x => x.LessRestrictiveTried).HasMaxLength(1000);
            e.Property(x => x.EndNote).HasMaxLength(1000); e.Property(x => x.Debrief).HasMaxLength(2000);
            e.HasMany(x => x.Checks).WithOne().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<RestraintCheck>(e => { e.ToTable("Checks"); e.Property(x => x.Note).HasMaxLength(500); });
        b.Entity<SgSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); e.Property(x => x.Value).HasMaxLength(500); });
        b.Entity<SgCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new SgCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ clinical photos
public enum PhotoKind { Wound = 1, PressureInjury = 2, SurgicalSite = 3, Skin = 4, Burn = 5, Other = 6 }
public enum PhotoConsent { Verbal = 1, Written = 2, BestInterests = 3 }

public sealed class Wound
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public PhotoKind Kind { get; set; }
    public required string Site { get; set; }
    public string? Stage { get; set; }
    public DateOnly FoundOn { get; set; }
    public DateOnly? HealedOn { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

public sealed class ClinicalPhoto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid? WoundId { get; set; }
    public PhotoKind Kind { get; set; }
    public required string BodySite { get; set; }
    public required string ContentType { get; set; }
    public byte[] Cipher { get; set; } = [];
    public required string Sha256 { get; set; }
    public int Bytes { get; set; }
    public PhotoConsent Consent { get; set; }
    public decimal? LengthMm { get; set; }
    public decimal? WidthMm { get; set; }
    public decimal? DepthMm { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset TakenAt { get; set; }
    public required string TakenBy { get; set; }
    public bool Withdrawn { get; set; }
    public string? WithdrawnReason { get; set; }
    public string? WithdrawnBy { get; set; }
}

public sealed class CphDbContext(DbContextOptions<CphDbContext> options) : DbContext(options)
{
    public const string Schema = "cph";
    public DbSet<Wound> Wounds => Set<Wound>();
    public DbSet<ClinicalPhoto> Photos => Set<ClinicalPhoto>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SftDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Wound>(e => { e.ToTable("Wounds"); e.HasIndex(x => x.PatientId); });
        b.Entity<ClinicalPhoto>(e =>
        {
            e.ToTable("Photos"); e.HasIndex(x => new { x.PatientId, x.TakenAt }); e.HasIndex(x => x.WoundId);
            e.Property(x => x.Cipher).HasMaxLength(-1); e.Property(x => x.Sha256).HasMaxLength(64); e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.LengthMm).HasPrecision(7, 1); e.Property(x => x.WidthMm).HasPrecision(7, 1); e.Property(x => x.DepthMm).HasPrecision(7, 1);
        });
    }
}

// ------------------------------------------------------------------ theatre utilisation
public enum DelayReason { PatientNotReady = 1, SurgeonLate = 2, AnaesthetistLate = 3, EquipmentOrTrays = 4, BedOrWard = 5, Staffing = 6, PreviousCaseOverran = 7, Other = 8 }

public sealed class TheatreDelay
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid? BookingId { get; set; }
    public int Minutes { get; set; }
    public DelayReason Reason { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

public sealed class TuSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }

public sealed class TuDbContext(DbContextOptions<TuDbContext> options) : DbContext(options)
{
    public const string Schema = "tu";
    public DbSet<TheatreDelay> Delays => Set<TheatreDelay>();
    public DbSet<TuSetting> Settings => Set<TuSetting>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SftDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<TheatreDelay>(e => { e.ToTable("Delays"); e.HasIndex(x => x.SessionId); e.Property(x => x.Note).HasMaxLength(500); });
        b.Entity<TuSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); e.Property(x => x.Value).HasMaxLength(500); });
    }
}

internal static class SftDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(200);
        foreach (var t in new[] { typeof(MedSource), typeof(RecStage), typeof(RecDecision), typeof(ScreenKind), typeof(NotAskedReason), typeof(RiskLevel),
            typeof(RestraintKind), typeof(PhotoKind), typeof(PhotoConsent), typeof(DelayReason) })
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

public sealed class MrecDbContextFactory : IDesignTimeDbContextFactory<MrecDbContext> { public MrecDbContext CreateDbContext(string[] args) => new(SftDb.Design<MrecDbContext>(MrecDbContext.Schema)); }
public sealed class SgDbContextFactory : IDesignTimeDbContextFactory<SgDbContext> { public SgDbContext CreateDbContext(string[] args) => new(SftDb.Design<SgDbContext>(SgDbContext.Schema)); }
public sealed class CphDbContextFactory : IDesignTimeDbContextFactory<CphDbContext> { public CphDbContext CreateDbContext(string[] args) => new(SftDb.Design<CphDbContext>(CphDbContext.Schema)); }
public sealed class TuDbContextFactory : IDesignTimeDbContextFactory<TuDbContext> { public TuDbContext CreateDbContext(string[] args) => new(SftDb.Design<TuDbContext>(TuDbContext.Schema)); }
