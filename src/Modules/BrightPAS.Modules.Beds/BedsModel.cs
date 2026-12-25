using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Beds;

/// <summary>
/// Bed management and admissions (0.55.0, ADR 0072). Wards and beds with their state (free, occupied, being cleaned, closed), bed requests
/// (from ED, theatre, clinics or direct), admission into a bed, moves between beds and wards, expected discharge dates and discharge –
/// the patient administration "ADT" events – with the bed board, waits for a bed and occupancy figures. BrightPAS shows the beds; the bed
/// manager decides who goes where.
/// </summary>
public sealed class BedsModule : IPasModule
{
    public const string Id = "beds";
    public ModuleManifest Manifest { get; } = new(Id, "Bed management and admissions", typeof(BedsModule).Assembly.GetName().Version ?? new Version(0, 0),
        BedsDbContext.Schema, [], "Wards and beds, bed requests, admit / transfer / discharge (ADT), bed board, waits and occupancy.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<BedsDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, BedsDbContext.Schema));
        services.AddScoped<BedService>();
    }
}

/// <summary>Available: free and clean. Occupied: a patient is in it. Cleaning: patient gone, being cleaned. Closed: not to be used (reason given).</summary>
public enum BedState { Available = 1, Occupied = 2, Cleaning = 3, Closed = 4 }

/// <summary>Choices for RequestInput.Source and Admission.Source.</summary>
public enum AdmissionSource { Emergency = 1, Elective = 2, Theatre = 3, Clinic = 4, Transfer = 5, Direct = 6 }

/// <summary>Requested: waiting for a bed. Admitted: in a bed. Discharged: left. Cancelled: request withdrawn.</summary>
public enum AdmissionStatus { Requested = 1, Admitted = 2, Discharged = 3, Cancelled = 4 }

/// <summary>Choices for DischargeInput.Destination and Admission.Destination.</summary>
public enum DischargeDestination { Home = 1, OtherHospital = 2, CareFacility = 3, Hospice = 4, SelfDischarge = 5, Died = 6, Other = 7 }

/// <summary>A ward with its beds.</summary>
public sealed class Ward
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public Guid? SiteId { get; set; }
    public string? Specialty { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

/// <summary>A bed and its state now.</summary>
public sealed class Bed
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WardId { get; set; }
    public required string Code { get; set; }
    /// <summary>e.g. "Single room, Isolation, Bariatric".</summary>
    public string? Features { get; set; }
    public BedState State { get; set; } = BedState.Available;
    /// <summary>Why the bed is closed.</summary>
    public string? ClosedReason { get; set; }
    /// <summary>When it entered this state.</summary>
    public DateTimeOffset? StateSince { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

/// <summary>A patient's stay on a ward, from planned to discharged.</summary>
public sealed class Admission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public AdmissionSource Source { get; set; }
    /// <summary>ED visit the request came from (Emergency department module), if any.</summary>
    public Guid? EdAttendanceId { get; set; }
    public required string Specialty { get; set; }
    /// <summary>Specialist in charge.</summary>
    public string? Consultant { get; set; }
    public string? Reason { get; set; }
    /// <summary>Special needs that affect which bed suits.</summary>
    public string? Needs { get; set; }
    public AdmissionStatus Status { get; set; } = AdmissionStatus.Requested;
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public Guid? WardId { get; set; }
    public Guid? BedId { get; set; }
    public DateTimeOffset? AdmittedAt { get; set; }
    public string? AdmittedBy { get; set; }
    public DateOnly? ExpectedDischarge { get; set; }
    public DateTimeOffset? DischargedAt { get; set; }
    public string? DischargedBy { get; set; }
    public DischargeDestination? Destination { get; set; }
    /// <summary>Note written at discharge.</summary>
    public string? DischargeNote { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>Each time a patient goes into a bed (admission or move) – the ADT history.</summary>
public sealed class BedMove
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AdmissionId { get; set; }
    public Guid? FromBedId { get; set; }
    public Guid ToBedId { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    public string? Reason { get; set; }
}

/// <summary>Settings and next admission number for bed management (one row).</summary>
public sealed class BedsSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>A bed request waiting longer than this is flagged on the board.</summary>
    public int RequestWaitHours { get; set; } = 4;
    /// <summary>Occupancy at or above this percent is shown as a warning (85 % is the usual safe level).</summary>
    public int OccupancyWarnPercent { get; set; } = 85;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Bed management and admissions module and how they are stored (keys, lengths, indexes).</summary>
public sealed class BedsDbContext(DbContextOptions<BedsDbContext> options) : DbContext(options)
{
    public const string Schema = "beds";
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<Bed> Beds => Set<Bed>();
    public DbSet<Admission> Admissions => Set<Admission>();
    public DbSet<BedMove> Moves => Set<BedMove>();
    public DbSet<BedsSettings> Settings => Set<BedsSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Ward>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Specialty).HasMaxLength(100);
            e.HasIndex(x => x.SiteId);
        });
        b.Entity<Bed>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => new { x.WardId, x.Code }).IsUnique();
            e.HasOne<Ward>().WithMany().HasForeignKey(x => x.WardId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Features).HasMaxLength(200);
            e.Property(x => x.State).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ClosedReason).HasMaxLength(200);
        });
        b.Entity<Admission>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.EdAttendanceId);
            e.HasIndex(x => new { x.Status, x.RequestedAt });
            e.HasIndex(x => x.AdmittedAt);
            e.HasIndex(x => x.DischargedAt);
            e.HasOne<Ward>().WithMany().HasForeignKey(x => x.WardId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Bed>().WithMany().HasForeignKey(x => x.BedId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Specialty).HasMaxLength(100);
            e.Property(x => x.Consultant).HasMaxLength(150);
            e.Property(x => x.Reason).HasMaxLength(300);
            e.Property(x => x.Needs).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.RequestedBy).HasMaxLength(100);
            e.Property(x => x.AdmittedBy).HasMaxLength(100);
            e.Property(x => x.DischargedBy).HasMaxLength(100);
            e.Property(x => x.Destination).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DischargeNote).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(300);
        });
        b.Entity<BedMove>(e =>
        {
            e.HasIndex(x => x.AdmissionId);
            e.HasOne<Admission>().WithMany().HasForeignKey(x => x.AdmissionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Bed>().WithMany().HasForeignKey(x => x.ToBedId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Bed>().WithMany().HasForeignKey(x => x.FromBedId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.By).HasMaxLength(100);
            e.Property(x => x.Reason).HasMaxLength(300);
        });
        b.Entity<BedsSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new BedsSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create BedsDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class BedsDbContextFactory : IDesignTimeDbContextFactory<BedsDbContext>
{
    public BedsDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<BedsDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", BedsDbContext.Schema)).Options);
}
