using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Services;

/// <summary>
/// Supply and support services (0.65.0, ADR 0082). Ward stores with par levels, counts and requisitions to the central store; porter and
/// cleaning requests with response times (a bed left for cleaning in bed management becomes a cleaning job, and finishing it frees the bed);
/// diet orders with texture and fluid levels and the kitchen's meal list; patient transport bookings and ambulance handovers. Off unless licensed.
/// </summary>
public sealed class ServicesModule : IPasModule
{
    public const string Id = "services";
    public ModuleManifest Manifest { get; } = new(Id, "Supply and support services", typeof(ServicesModule).Assembly.GetName().Version ?? new Version(0, 0),
        SvcDbContext.Schema, [], "Ward stores and requisitions, porters, cleaning, meals and diets, patient transport and ambulance handover.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<SvcDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, SvcDbContext.Schema));
        services.AddScoped<SupplyService>();
        services.AddScoped<JobService>();
        services.AddScoped<DietService>();
        services.AddScoped<TransportService>();
    }
}

public enum RequisitionStatus { Requested = 1, Picked = 2, Delivered = 3, Cancelled = 4 }
public enum JobKind { Porter = 1, Cleaning = 2 }
public enum JobPriority { Routine = 1, Urgent = 2, Emergency = 3 }
public enum JobStatus { Requested = 1, Assigned = 2, Started = 3, Done = 4, Cancelled = 5 }
public enum TransportMode { Ambulance = 1, PatientTransport = 2, Taxi = 3, Air = 4, Wheelchair = 5 }
public enum TransportStatus { Requested = 1, Booked = 2, Collected = 3, Arrived = 4, Cancelled = 5 }

/// <summary>A store: the central store or a ward's imprest cupboard.</summary>
public sealed class SvcStore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool IsCentral { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class SvcItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Unit { get; set; }
    /// <summary>GS1 GTIN (8–14 digits) for barcode scanning.</summary>
    public string? Gtin { get; set; }
    public decimal UnitCost { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>How many of an item a store should hold (par) and how many it held at the last count.</summary>
public sealed class SvcPar
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Guid ItemId { get; set; }
    public int Par { get; set; }
    public int OnHand { get; set; }
    public DateTimeOffset? CountedAt { get; set; }
    public string? CountedBy { get; set; }
}

public sealed class SvcRequisition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid StoreId { get; set; }
    public RequisitionStatus Status { get; set; } = RequisitionStatus.Requested;
    /// <summary>True when made from a count (top-up to par).</summary>
    public bool TopUp { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public DateTimeOffset? PickedAt { get; set; }
    public string? PickedBy { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? DeliveredBy { get; set; }
    public string? Note { get; set; }
}

public sealed class SvcRequisitionLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequisitionId { get; set; }
    public Guid ItemId { get; set; }
    public int Quantity { get; set; }
    public int? Supplied { get; set; }
}

/// <summary>A porter or cleaning job.</summary>
public sealed class SvcJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public JobKind Kind { get; set; }
    public Guid? PatientId { get; set; }
    /// <summary>Bed management bed (cleaning jobs made from a bed left for cleaning).</summary>
    public Guid? BedId { get; set; }
    public required string From { get; set; }
    public string? To { get; set; }
    /// <summary>Porter: Bed, Wheelchair, Walking, Specimen, Equipment. Cleaning: Discharge clean, Isolation (terminal) clean, Spill, Routine.</summary>
    public required string Task { get; set; }
    public string? Detail { get; set; }
    public JobPriority Priority { get; set; } = JobPriority.Routine;
    public JobStatus Status { get; set; } = JobStatus.Requested;
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public string? AssignedTo { get; set; }
    public DateTimeOffset? AssignedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>A patient's diet order (current until ended).</summary>
public sealed class SvcDiet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Diet { get; set; }
    /// <summary>IDDSI food level 3–7 (null = regular).</summary>
    public int? FoodLevel { get; set; }
    /// <summary>IDDSI drink level 0–4 (null = thin).</summary>
    public int? DrinkLevel { get; set; }
    public string? Allergies { get; set; }
    public string? Notes { get; set; }
    public required string Ward { get; set; }
    public string? Bed { get; set; }
    public DateTimeOffset OrderedAt { get; set; }
    public required string OrderedBy { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
}

public sealed class SvcTransport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public required string From { get; set; }
    public required string To { get; set; }
    public TransportMode Mode { get; set; }
    /// <summary>Stretcher, Oxygen, Escort, Wheelchair, Bariatric, Infection precautions (comma separated).</summary>
    public string? Needs { get; set; }
    public DateTimeOffset PickupAt { get; set; }
    public TransportStatus Status { get; set; } = TransportStatus.Requested;
    public string? Provider { get; set; }
    public string? ProviderReference { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public DateTimeOffset? BookedAt { get; set; }
    public DateTimeOffset? CollectedAt { get; set; }
    public DateTimeOffset? ArrivedAt { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>An ambulance crew handing a patient over (ISBAR), with the time from arrival to handover.</summary>
public sealed class SvcHandover
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? PatientId { get; set; }
    /// <summary>Name as the crew gave it when the patient is not yet registered.</summary>
    public string? PatientName { get; set; }
    public required string Service { get; set; }
    public string? Incident { get; set; }
    public DateTimeOffset ArrivedAt { get; set; }
    public DateTimeOffset? HandedOverAt { get; set; }
    public required string Summary { get; set; }
    public string? ReceivedBy { get; set; }
    public required string RecordedBy { get; set; }
}

public sealed class SvcSettings
{
    public int Id { get; set; } = 1;
    public int PorterTargetMinutes { get; set; } = 30;
    public int CleaningTargetMinutes { get; set; } = 60;
    public int HandoverTargetMinutes { get; set; } = 30;
    public int LastRequisition { get; set; }
    public int LastJob { get; set; }
    public int LastTransport { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class SvcDbContext(DbContextOptions<SvcDbContext> options) : DbContext(options)
{
    public const string Schema = "svc";
    public DbSet<SvcStore> Stores => Set<SvcStore>();
    public DbSet<SvcItem> Items => Set<SvcItem>();
    public DbSet<SvcPar> Pars => Set<SvcPar>();
    public DbSet<SvcRequisition> Requisitions => Set<SvcRequisition>();
    public DbSet<SvcRequisitionLine> RequisitionLines => Set<SvcRequisitionLine>();
    public DbSet<SvcJob> Jobs => Set<SvcJob>();
    public DbSet<SvcDiet> Diets => Set<SvcDiet>();
    public DbSet<SvcTransport> Transports => Set<SvcTransport>();
    public DbSet<SvcHandover> Handovers => Set<SvcHandover>();
    public DbSet<SvcSettings> Settings => Set<SvcSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<SvcStore>(e => { e.Property(x => x.Code).HasMaxLength(20); e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Name).HasMaxLength(100); });
        b.Entity<SvcItem>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30); e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Unit).HasMaxLength(20); e.Property(x => x.Gtin).HasMaxLength(14); e.HasIndex(x => x.Gtin);
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
        });
        b.Entity<SvcPar>(e =>
        {
            e.HasIndex(x => new { x.StoreId, x.ItemId }).IsUnique();
            e.HasOne<SvcStore>().WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<SvcItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CountedBy).HasMaxLength(100);
        });
        b.Entity<SvcRequisition>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.Status);
            e.HasOne<SvcStore>().WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.RequestedBy).HasMaxLength(100); e.Property(x => x.PickedBy).HasMaxLength(100); e.Property(x => x.DeliveredBy).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(300);
        });
        b.Entity<SvcRequisitionLine>(e =>
        {
            e.HasIndex(x => x.RequisitionId);
            e.HasOne<SvcRequisition>().WithMany().HasForeignKey(x => x.RequisitionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<SvcItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<SvcJob>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => new { x.Kind, x.Status }); e.HasIndex(x => x.BedId); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.From).HasMaxLength(100); e.Property(x => x.To).HasMaxLength(100); e.Property(x => x.Task).HasMaxLength(40);
            e.Property(x => x.Detail).HasMaxLength(300); e.Property(x => x.RequestedBy).HasMaxLength(100); e.Property(x => x.AssignedTo).HasMaxLength(100);
            e.Property(x => x.CancelReason).HasMaxLength(300);
        });
        b.Entity<SvcDiet>(e =>
        {
            e.HasIndex(x => x.PatientId); e.HasIndex(x => x.Ward);
            e.Property(x => x.Diet).HasMaxLength(40); e.Property(x => x.Allergies).HasMaxLength(300); e.Property(x => x.Notes).HasMaxLength(300);
            e.Property(x => x.Ward).HasMaxLength(100); e.Property(x => x.Bed).HasMaxLength(20); e.Property(x => x.OrderedBy).HasMaxLength(100); e.Property(x => x.EndedBy).HasMaxLength(100);
        });
        b.Entity<SvcTransport>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.Status);
            e.Property(x => x.From).HasMaxLength(150); e.Property(x => x.To).HasMaxLength(150);
            e.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Needs).HasMaxLength(200); e.Property(x => x.Provider).HasMaxLength(100); e.Property(x => x.ProviderReference).HasMaxLength(60);
            e.Property(x => x.Notes).HasMaxLength(500); e.Property(x => x.RequestedBy).HasMaxLength(100); e.Property(x => x.CancelReason).HasMaxLength(300);
        });
        b.Entity<SvcHandover>(e =>
        {
            e.HasIndex(x => x.PatientId); e.HasIndex(x => x.ArrivedAt);
            e.Property(x => x.PatientName).HasMaxLength(150); e.Property(x => x.Service).HasMaxLength(100); e.Property(x => x.Incident).HasMaxLength(40);
            e.Property(x => x.Summary).HasMaxLength(2000); e.Property(x => x.ReceivedBy).HasMaxLength(100); e.Property(x => x.RecordedBy).HasMaxLength(100);
        });
        b.Entity<SvcSettings>(e => { e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.UpdatedBy).HasMaxLength(100); e.HasData(new SvcSettings { Id = 1 }); });
    }
}

public sealed class SvcDbContextFactory : IDesignTimeDbContextFactory<SvcDbContext>
{
    public SvcDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SvcDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", SvcDbContext.Schema)).Options);
}
