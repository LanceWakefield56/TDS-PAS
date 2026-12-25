using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Analytics;

/// <summary>
/// Hospital analytics (0.63.0, ADR 0080). Daily figures across the licensed modules (patients, theatre, ED, beds, outpatients, radiology,
/// laboratory, pharmacy, revenue, casemix) are worked out from live data once a night and kept as one number per measure per day, so trends
/// load fast and stay the same after records change. Measures come from the host (<see cref="IMeasureSource"/>); a measure whose module is not
/// licensed is simply not offered. Targets give each tile a green, amber or red mark; dashboards are saved per person or shared. Off unless licensed.
/// </summary>
public sealed class AnalyticsModule : IPasModule
{
    public const string Id = "analytics";
    public ModuleManifest Manifest { get; } = new(Id, "Analytics and dashboards", typeof(AnalyticsModule).Assembly.GetName().Version ?? new Version(0, 0),
        AnalyticsDbContext.Schema, [], "Daily figures across modules, trends, targets, saved dashboards and CSV export.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AnalyticsDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AnalyticsDbContext.Schema));
        services.AddScoped<AnalyticsService>();
    }
}

/// <summary>One figure the host can work out for a day.</summary>
/// <param name="Unit">count, percent, minutes, hours or money.</param>
public sealed record MeasureInfo(string Key, string Name, string Group, string Unit, bool HigherIsBetter, string Help);

/// <summary>Supplied by the host: the measures available now (licensed modules only) and how to work one out for a day.</summary>
public interface IMeasureSource
{
    IReadOnlyList<MeasureInfo> Measures { get; }
    /// <summary>The value for one NZ calendar day, or null when there is nothing to measure (for example no beds set up).</summary>
    Task<decimal?> ValueAsync(string key, DateOnly day, CancellationToken ct);
}

/// <summary>One measure's value for one day.</summary>
public sealed class AnalyticsSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Key of the measure in the measure catalogue.</summary>
    public required string MeasureKey { get; set; }
    public DateOnly Day { get; set; }
    public decimal Value { get; set; }
    public DateTimeOffset TakenAt { get; set; }
}

/// <summary>Goal for a measure. With a warning level, values between the two are amber.</summary>
public sealed class AnalyticsTarget
{
    public required string MeasureKey { get; set; }
    /// <summary>The value to reach.</summary>
    public decimal Goal { get; set; }
    public decimal? Warn { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>A dashboard built by a user.</summary>
public sealed class AnalyticsDashboard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    /// <summary>Measure keys in display order, comma separated.</summary>
    public required string Measures { get; set; }
    /// <summary>User who built it.</summary>
    public required string Owner { get; set; }
    /// <summary>True when others can open it.</summary>
    public bool IsShared { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

/// <summary>Settings for analytics (one row).</summary>
public sealed class AnalyticsSettings
{
    public int Id { get; set; } = 1;
    /// <summary>NZ hour (0–23) after which last night's figures are taken.</summary>
    public int SnapshotHour { get; set; } = 2;
    /// <summary>Days of daily figures kept.</summary>
    public int KeepDays { get; set; } = 1095;
    public DateTimeOffset? LastRunAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Analytics and dashboards module and how they are stored (keys, lengths, indexes).</summary>
public sealed class AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : DbContext(options)
{
    public const string Schema = "analytics";
    public DbSet<AnalyticsSnapshot> Snapshots => Set<AnalyticsSnapshot>();
    public DbSet<AnalyticsTarget> Targets => Set<AnalyticsTarget>();
    public DbSet<AnalyticsDashboard> Dashboards => Set<AnalyticsDashboard>();
    public DbSet<AnalyticsSettings> Settings => Set<AnalyticsSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<AnalyticsSnapshot>(e =>
        {
            e.Property(x => x.MeasureKey).HasMaxLength(40);
            e.HasIndex(x => new { x.MeasureKey, x.Day }).IsUnique();
            e.HasIndex(x => x.Day);
            e.Property(x => x.Value).HasPrecision(18, 2);
        });
        b.Entity<AnalyticsTarget>(e =>
        {
            e.HasKey(x => x.MeasureKey);
            e.Property(x => x.MeasureKey).HasMaxLength(40);
            e.Property(x => x.Goal).HasPrecision(18, 2);
            e.Property(x => x.Warn).HasPrecision(18, 2);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<AnalyticsDashboard>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Measures).HasMaxLength(1000);
            e.Property(x => x.Owner).HasMaxLength(100);
            e.HasIndex(x => x.Owner);
        });
        b.Entity<AnalyticsSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new AnalyticsSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create AnalyticsDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class AnalyticsDbContextFactory : IDesignTimeDbContextFactory<AnalyticsDbContext>
{
    public AnalyticsDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AnalyticsDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", AnalyticsDbContext.Schema)).Options);
}
