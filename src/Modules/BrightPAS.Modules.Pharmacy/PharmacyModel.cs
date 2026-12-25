using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Pharmacy;

/// <summary>
/// Pharmacy (0.57.0, ADR 0074). The pharmacy's own stock list (items with form, strength, unit, controlled flag and reorder level),
/// stock locations (pharmacy store, ward and theatre cupboards), batches with expiry dates and stock on hand per location and batch.
/// Every stock change is a movement (received, moved, dispensed, wasted, count adjusted); controlled drugs need a second person and keep
/// a running register. Dispensing requests from wards, discharge, clinics and ED go through a pharmacist check, are dispensed
/// first-expiry-first-out and collected. Stock alerts: below reorder level, expiring soon, expired.
/// </summary>
public sealed class PharmacyModule : IPasModule
{
    public const string Id = "pharmacy";
    public ModuleManifest Manifest { get; } = new(Id, "Pharmacy", typeof(PharmacyModule).Assembly.GetName().Version ?? new Version(0, 0),
        PharmDbContext.Schema, [], "Pharmacy stock by location and batch, expiry, receiving, moving and wasting stock, controlled drug register, dispensing requests with pharmacist check, and figures.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PharmDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PharmDbContext.Schema));
        services.AddScoped<PharmacyService>();
    }
}

/// <summary>Choices for PharmLocation.Kind and LocationInput.Kind.</summary>
public enum LocationKind { Pharmacy = 1, Ward = 2, Theatre = 3, Clinic = 4, Other = 5 }

/// <summary>Stock in (Receive, AdjustUp), out (Dispense, Waste, AdjustDown) or between locations (Transfer).</summary>
public enum MovementKind { Receive = 1, Transfer = 2, Dispense = 3, Waste = 4, AdjustUp = 5, AdjustDown = 6 }

/// <summary>Choices for DispenseRequest.Source and RequestInput.Source.</summary>
public enum RequestSource { Ward = 1, Discharge = 2, Outpatient = 3, Emergency = 4, Theatre = 5, Other = 6 }

/// <summary>Requested → Checked (pharmacist) → Dispensed → Collected; or Rejected (at the check) / Cancelled.</summary>
public enum RequestStatus { Requested = 1, Checked = 2, Dispensed = 3, Collected = 4, Rejected = 5, Cancelled = 6 }

/// <summary>A medicine or product stocked by the pharmacy.</summary>
public sealed class PharmItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    /// <summary>Tablet, injection and so on.</summary>
    public string? Form { get; set; }
    /// <summary>Strength, with its unit.</summary>
    public string? Strength { get; set; }
    /// <summary>What one unit is, e.g. tablet, ampoule, mL, patch.</summary>
    public required string Unit { get; set; }
    /// <summary>Units in a pack.</summary>
    public int PackSize { get; set; } = 1;
    /// <summary>True for a controlled drug, which needs a witness.</summary>
    public bool IsControlled { get; set; }
    /// <summary>Flag when the pharmacy store total falls to or below this many units (0 = no flag).</summary>
    public int ReorderLevel { get; set; }
    /// <summary>Optional link to the medicines catalogue (meds.Medicines) for safety checks; no database link so the module stands alone.</summary>
    public Guid? MedicineId { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A place that holds pharmacy stock.</summary>
public sealed class PharmLocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public LocationKind Kind { get; set; } = LocationKind.Ward;
    public Guid? SiteId { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A batch of a pharmacy item with its expiry date.</summary>
public sealed class PharmBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ItemId { get; set; }
    public required string BatchNumber { get; set; }
    public DateOnly Expiry { get; set; }
}

/// <summary>The quantity of a batch held in one place.</summary>
public sealed class PharmStock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LocationId { get; set; }
    public Guid ItemId { get; set; }
    public Guid BatchId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>One movement of pharmacy stock. Lines are never changed.</summary>
public sealed class PharmMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    /// <summary>Second person (controlled drugs).</summary>
    public string? Witness { get; set; }
    public MovementKind Kind { get; set; }
    public Guid ItemId { get; set; }
    public Guid BatchId { get; set; }
    public Guid? FromLocationId { get; set; }
    public Guid? ToLocationId { get; set; }
    /// <summary>Always positive; direction comes from From/To.</summary>
    public int Quantity { get; set; }
    /// <summary>Item total at the From location after this movement (controlled drug register).</summary>
    public int? FromBalance { get; set; }
    /// <summary>Item total at the To location after this movement.</summary>
    public int? ToBalance { get; set; }
    public Guid? PatientId { get; set; }
    /// <summary>The dispensing request.</summary>
    public Guid? RequestId { get; set; }
    public string? Reference { get; set; }
    public string? Note { get; set; }
}

/// <summary>A request to the pharmacy to dispense an item.</summary>
public sealed class DispenseRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public Guid ItemId { get; set; }
    public int Quantity { get; set; }
    /// <summary>How the patient takes it.</summary>
    public string? Directions { get; set; }
    public RequestSource Source { get; set; }
    /// <summary>True when urgent.</summary>
    public bool Urgent { get; set; }
    /// <summary>Location the stock comes from (usually the pharmacy store).</summary>
    public Guid LocationId { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Requested;
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public DateTimeOffset? CheckedAt { get; set; }
    public string? CheckedBy { get; set; }
    /// <summary>Note from the pharmacist's check.</summary>
    public string? CheckNote { get; set; }
    public DateTimeOffset? DispensedAt { get; set; }
    public string? DispensedBy { get; set; }
    public string? Witness { get; set; }
    public DateTimeOffset? CollectedAt { get; set; }
    public string? CollectedBy { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>Settings and next number for the pharmacy (one row).</summary>
public sealed class PharmSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>Batches expiring within this many days are flagged.</summary>
    public int ExpiryWarnDays { get; set; } = 90;
    /// <summary>A pharmacist must check a request before it is dispensed.</summary>
    public bool RequireCheck { get; set; } = true;
    /// <summary>Requests not dispensed within this many minutes are flagged (urgent ones after a quarter of it).</summary>
    public int TurnaroundMinutes { get; set; } = 120;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Pharmacy module and how they are stored (keys, lengths, indexes).</summary>
public sealed class PharmDbContext(DbContextOptions<PharmDbContext> options) : DbContext(options)
{
    public const string Schema = "pharm";
    public DbSet<PharmItem> Items => Set<PharmItem>();
    public DbSet<PharmLocation> Locations => Set<PharmLocation>();
    public DbSet<PharmBatch> Batches => Set<PharmBatch>();
    public DbSet<PharmStock> Stock => Set<PharmStock>();
    public DbSet<PharmMovement> Movements => Set<PharmMovement>();
    public DbSet<DispenseRequest> Requests => Set<DispenseRequest>();
    public DbSet<PharmSettings> Settings => Set<PharmSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<PharmItem>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Form).HasMaxLength(50);
            e.Property(x => x.Strength).HasMaxLength(50);
            e.Property(x => x.Unit).HasMaxLength(30);
            e.HasIndex(x => x.MedicineId);
        });
        b.Entity<PharmLocation>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.SiteId);
        });
        b.Entity<PharmBatch>(e =>
        {
            e.Property(x => x.BatchNumber).HasMaxLength(50);
            e.HasIndex(x => new { x.ItemId, x.BatchNumber }).IsUnique();
            e.HasIndex(x => x.Expiry);
            e.HasOne<PharmItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<PharmStock>(e =>
        {
            e.HasIndex(x => new { x.LocationId, x.BatchId }).IsUnique();
            e.HasIndex(x => x.ItemId);
            e.HasIndex(x => x.BatchId);
            e.HasOne<PharmLocation>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PharmItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PharmBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<PharmMovement>(e =>
        {
            e.HasIndex(x => x.At);
            e.HasIndex(x => new { x.ItemId, x.At });
            e.HasIndex(x => x.BatchId);
            e.HasIndex(x => x.FromLocationId);
            e.HasIndex(x => x.ToLocationId);
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.RequestId);
            e.HasOne<PharmItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PharmBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PharmLocation>().WithMany().HasForeignKey(x => x.FromLocationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PharmLocation>().WithMany().HasForeignKey(x => x.ToLocationId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.By).HasMaxLength(100);
            e.Property(x => x.Witness).HasMaxLength(100);
            e.Property(x => x.Reference).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(300);
        });
        b.Entity<DispenseRequest>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.ItemId);
            e.HasIndex(x => x.LocationId);
            e.HasIndex(x => new { x.Status, x.RequestedAt });
            e.HasOne<PharmItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PharmLocation>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Directions).HasMaxLength(300);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.RequestedBy).HasMaxLength(100);
            e.Property(x => x.CheckedBy).HasMaxLength(100);
            e.Property(x => x.CheckNote).HasMaxLength(300);
            e.Property(x => x.DispensedBy).HasMaxLength(100);
            e.Property(x => x.Witness).HasMaxLength(100);
            e.Property(x => x.CollectedBy).HasMaxLength(100);
            e.Property(x => x.CancelReason).HasMaxLength(300);
        });
        b.Entity<PharmSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new PharmSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create PharmDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class PharmDbContextFactory : IDesignTimeDbContextFactory<PharmDbContext>
{
    public PharmDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PharmDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", PharmDbContext.Schema)).Options);
}
