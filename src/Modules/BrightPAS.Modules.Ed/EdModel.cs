using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Ed;

/// <summary>
/// Emergency department (0.54.0, ADR 0071). The ED board: patients arriving (walk-in, ambulance…), triage on a five-level scale (Australasian
/// Triage Scale by default – the scale's names and target times are settings, so other countries can use their own), bays and the treating
/// clinician, seen-by times, decisions (discharge, admit, transfer, left without being seen) and departure. Waits over the triage target and
/// stays over the time target (NZ shorter stays in ED: 6 hours) are shown on the board, with monthly figures. BrightPAS shows times; clinicians decide.
/// </summary>
public sealed class EdModule : IPasModule
{
    public const string Id = "ed";
    public ModuleManifest Manifest { get; } = new(Id, "Emergency department", typeof(EdModule).Assembly.GetName().Version ?? new Version(0, 0),
        EdDbContext.Schema, [], "ED board: arrivals, five-level triage with target times, bays, seen-by, admit/discharge decisions, waits and time-in-ED targets.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EdDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EdDbContext.Schema));
        services.AddScoped<EdService>();
    }
}

/// <summary>Choices for EdAttendance.ArrivalMode and ArriveInput.Mode.</summary>
public enum ArrivalMode { WalkIn = 1, Ambulance = 2, Helicopter = 3, Police = 4, Referral = 5, Other = 6 }

/// <summary>Waiting: arrived, not yet seen. InTreatment: seen by a clinician. AwaitingBed: decision to admit, waiting for a bed. Departed: left ED.</summary>
public enum EdStatus { Waiting = 1, InTreatment = 2, AwaitingBed = 3, Departed = 4 }

/// <summary>Choices for EdAttendance.Outcome and DepartInput.Outcome.</summary>
public enum EdOutcome { Discharged = 1, Admitted = 2, Transferred = 3, LeftWithoutBeingSeen = 4, LeftAgainstAdvice = 5, Died = 6 }

/// <summary>One visit to the emergency department.</summary>
public sealed class EdAttendance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    public Guid? SiteId { get; set; }
    public DateTimeOffset ArrivedAt { get; set; }
    public ArrivalMode ArrivalMode { get; set; }
    /// <summary>Why the patient came, in their words.</summary>
    public string PresentingComplaint { get; set; } = "";
    /// <summary>1 (most urgent) to 5.</summary>
    public int? TriageCategory { get; set; }
    public DateTimeOffset? TriagedAt { get; set; }
    public string? TriagedBy { get; set; }
    /// <summary>Note from the triage nurse.</summary>
    public string? TriageNote { get; set; }
    /// <summary>Bay or cubicle.</summary>
    public string? Bay { get; set; }
    public string? Clinician { get; set; }
    public DateTimeOffset? SeenAt { get; set; }
    public string? SeenBy { get; set; }
    public EdStatus Status { get; set; } = EdStatus.Waiting;
    /// <summary>When it was decided to admit, transfer or send home.</summary>
    public DateTimeOffset? DecisionAt { get; set; }
    /// <summary>Specialty or ward the patient is referred or admitted to.</summary>
    public string? ReferredTo { get; set; }
    public EdOutcome? Outcome { get; set; }
    /// <summary>Note about how the visit ended.</summary>
    public string? OutcomeNote { get; set; }
    public DateTimeOffset? DepartedAt { get; set; }
    public string? DepartedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}

/// <summary>ED settings (one row). Defaults: Australasian Triage Scale target times and NZ's 6-hour shorter stays target.</summary>
public sealed class EdSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    public string ScaleName { get; set; } = "Australasian Triage Scale";
    /// <summary>Longest wait to be seen, in minutes, for categories 1–5 (comma separated).</summary>
    public string TargetMinutes { get; set; } = "0,10,30,60,120";
    public int StayTargetHours { get; set; } = 6;
    /// <summary>Bays and areas (comma separated), e.g. "Resus 1, Resus 2, Bed 1…".</summary>
    public string? Bays { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Emergency department module and how they are stored (keys, lengths, indexes).</summary>
public sealed class EdDbContext(DbContextOptions<EdDbContext> options) : DbContext(options)
{
    public const string Schema = "ed";
    public DbSet<EdAttendance> Attendances => Set<EdAttendance>();
    public DbSet<EdSettings> Settings => Set<EdSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<EdAttendance>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.SiteId);
            e.HasIndex(x => new { x.Status, x.ArrivedAt });
            e.HasIndex(x => x.ArrivedAt);
            e.Property(x => x.ArrivalMode).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.PresentingComplaint).HasMaxLength(300);
            e.Property(x => x.TriagedBy).HasMaxLength(100);
            e.Property(x => x.TriageNote).HasMaxLength(1000);
            e.Property(x => x.Bay).HasMaxLength(50);
            e.Property(x => x.Clinician).HasMaxLength(150);
            e.Property(x => x.SeenBy).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ReferredTo).HasMaxLength(150);
            e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.OutcomeNote).HasMaxLength(1000);
            e.Property(x => x.DepartedBy).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<EdSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ScaleName).HasMaxLength(100);
            e.Property(x => x.TargetMinutes).HasMaxLength(50);
            e.Property(x => x.Bays).HasMaxLength(1000);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new EdSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create EdDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EdDbContextFactory : IDesignTimeDbContextFactory<EdDbContext>
{
    public EdDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<EdDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", EdDbContext.Schema)).Options);
}
