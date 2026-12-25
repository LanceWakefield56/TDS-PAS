using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Insight;

// Reporting platform (0.76.0, ADR 0093): a report builder over a catalogue of datasets, a data warehouse of daily facts with
// Power BI / Tableau connection files, data governance (catalogue, classification, access requests) and government returns
// for other countries (AU, UK, US layouts). Each is its own licence and schema. The datasets themselves are supplied by the
// web host (IReportData), so a dataset is offered only while its module is licensed.

public sealed class ReportsModule : IPasModule
{
    public const string Id = "reports";
    public ModuleManifest Manifest { get; } = new(Id, "Report builder", typeof(ReportsModule).Assembly.GetName().Version ?? new Version(0, 0), RptDbContext.Schema, [],
        "Build your own reports from BrightPAS data: pick a dataset, columns, filters and totals; save, share and export them.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RptDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RptDbContext.Schema));
        services.AddScoped<ReportService>();
    }
}

public sealed class WarehouseModule : IPasModule
{
    public const string Id = "warehouse";
    public ModuleManifest Manifest { get; } = new(Id, "Data warehouse and BI", typeof(WarehouseModule).Assembly.GetName().Version ?? new Version(0, 0), DwDbContext.Schema, [],
        "Daily facts loaded from every licensed module into one place, ready for Power BI, Tableau or Excel.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<DwDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, DwDbContext.Schema));
        services.AddScoped<WarehouseService>();
    }
}

public sealed class GovernanceModule : IPasModule
{
    public const string Id = "governance";
    public ModuleManifest Manifest { get; } = new(Id, "Data governance", typeof(GovernanceModule).Assembly.GetName().Version ?? new Version(0, 0), GovDbContext.Schema, [],
        "A catalogue of your data: owner, classification and how long it is kept, with access requests for restricted data.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<GovDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, GovDbContext.Schema));
        services.AddScoped<GovernanceService>();
    }
}

public sealed class ReturnsModule : IPasModule
{
    public const string Id = "returns";
    public ModuleManifest Manifest { get; } = new(Id, "Government returns (other countries)", typeof(ReturnsModule).Assembly.GetName().Version ?? new Version(0, 0), RetDbContext.Schema, [],
        "Admitted patient returns in Australian, UK and US layouts: build, check, download and record when they were sent.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RetDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RetDbContext.Schema));
        services.AddScoped<ReturnsService>();
    }
}

// ---------- Report builder (rpt) ----------

public sealed class SavedReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Dataset { get; set; } = "";
    /// <summary>The <see cref="ReportDefinition"/> as JSON.</summary>
    public string Definition { get; set; } = "";
    public string Owner { get; set; } = "";
    /// <summary>Everyone who can use the report builder can see and run it.</summary>
    public bool Shared { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ReportRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ReportId { get; set; }
    public string Dataset { get; set; } = "";
    public int Rows { get; set; }
    public bool Exported { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

public sealed class RptDbContext(DbContextOptions<RptDbContext> options) : DbContext(options)
{
    public const string Schema = "rpt";
    public DbSet<SavedReport> Reports => Set<SavedReport>();
    public DbSet<ReportRun> Runs => Set<ReportRun>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InsightDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<SavedReport>(e =>
        {
            e.ToTable("Reports"); e.HasIndex(x => new { x.Owner, x.Name }); e.Property(x => x.Name).HasMaxLength(120); e.Property(x => x.Dataset).HasMaxLength(40);
            e.Property(x => x.Definition).HasMaxLength(4000); e.Property(x => x.Owner).HasMaxLength(100);
        });
        b.Entity<ReportRun>(e => { e.ToTable("Runs"); e.HasIndex(x => x.At); e.Property(x => x.Dataset).HasMaxLength(40); e.Property(x => x.By).HasMaxLength(100); });
    }
}

// ---------- Data warehouse (dw) ----------

/// <summary>One row (Id 1). The nightly load is off by default; "Load now" works either way.</summary>
public sealed class WarehouseSettings
{
    public int Id { get; set; } = 1;
    public bool NightlyLoad { get; set; }
    /// <summary>Days reloaded each night (late changes are picked up).</summary>
    public int DaysBack { get; set; } = 7;
    /// <summary>NZ hour the nightly load runs from.</summary>
    public int LoadHour { get; set; } = 2;
    public DateOnly? LastLoadedFor { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A daily fact: how many rows of a dataset fell on a day for one member of a dimension (e.g. ED arrivals, triage category 3).</summary>
public sealed class Fact
{
    public long Id { get; set; }
    public DateOnly Day { get; set; }
    public string Dataset { get; set; } = "";
    public string Dimension { get; set; } = "";
    public string Member { get; set; } = "";
    public int Count { get; set; }
    public decimal? Amount { get; set; }
}

public sealed class WarehouseLoad
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly FromDay { get; set; }
    public DateOnly ToDay { get; set; }
    public int Facts { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset FinishedAt { get; set; }
    public string By { get; set; } = "";
    public string? Problems { get; set; }
}

public sealed class DwDbContext(DbContextOptions<DwDbContext> options) : DbContext(options)
{
    public const string Schema = "dw";
    public DbSet<WarehouseSettings> Settings => Set<WarehouseSettings>();
    public DbSet<Fact> Facts => Set<Fact>();
    public DbSet<WarehouseLoad> Loads => Set<WarehouseLoad>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InsightDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<WarehouseSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.UpdatedBy).HasMaxLength(100); });
        b.Entity<Fact>(e =>
        {
            e.ToTable("Facts"); e.HasIndex(x => new { x.Dataset, x.Dimension, x.Day, x.Member }).IsUnique(); e.HasIndex(x => x.Day);
            e.Property(x => x.Dataset).HasMaxLength(40); e.Property(x => x.Dimension).HasMaxLength(40); e.Property(x => x.Member).HasMaxLength(100); e.Property(x => x.Amount).HasPrecision(14, 2);
        });
        b.Entity<WarehouseLoad>(e => { e.ToTable("Loads"); e.HasIndex(x => x.StartedAt); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Problems).HasMaxLength(2000); });
    }
}

// ---------- Data governance (gov) ----------

public enum Classification { Public = 1, Internal = 2, Confidential = 3, Restricted = 4 }
public enum AccessStatus { Pending = 1, Approved = 2, Declined = 3, Withdrawn = 4 }

/// <summary>What the organisation records about one dataset. Without an entry a dataset is Confidential if it shows patient details, Internal otherwise.</summary>
public sealed class CatalogueEntry
{
    public string Dataset { get; set; } = "";
    public Classification Classification { get; set; }
    public string Owner { get; set; } = "";
    public string? Steward { get; set; }
    public int RetentionYears { get; set; }
    public string? LawfulBasis { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class AccessRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Dataset { get; set; } = "";
    public string RequestedBy { get; set; } = "";
    public string Purpose { get; set; } = "";
    public AccessStatus Status { get; set; } = AccessStatus.Pending;
    public DateTimeOffset RequestedAt { get; set; }
    public string? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public string? Note { get; set; }
}

public sealed class GovDbContext(DbContextOptions<GovDbContext> options) : DbContext(options)
{
    public const string Schema = "gov";
    public DbSet<CatalogueEntry> Catalogue => Set<CatalogueEntry>();
    public DbSet<AccessRequest> Requests => Set<AccessRequest>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InsightDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<CatalogueEntry>(e =>
        {
            e.ToTable("Catalogue"); e.HasKey(x => x.Dataset); e.Property(x => x.Dataset).HasMaxLength(40); e.Property(x => x.Classification).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Owner).HasMaxLength(100); e.Property(x => x.Steward).HasMaxLength(100); e.Property(x => x.LawfulBasis).HasMaxLength(300); e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<AccessRequest>(e =>
        {
            e.ToTable("Requests"); e.HasIndex(x => new { x.Dataset, x.RequestedBy, x.Status }); e.HasIndex(x => new { x.Status, x.RequestedAt });
            e.Property(x => x.Dataset).HasMaxLength(40); e.Property(x => x.RequestedBy).HasMaxLength(100); e.Property(x => x.Purpose).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.DecidedBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(500);
        });
    }
}

// ---------- Government returns (ret) ----------

public enum ReturnStatus { Draft = 1, Ready = 2, Submitted = 3, Withdrawn = 4 }

public sealed class GovReturn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Format { get; set; } = "";
    public DateOnly FromDay { get; set; }
    public DateOnly ToDay { get; set; }
    /// <summary>Draft = has problems to fix; Ready = passed every check.</summary>
    public ReturnStatus Status { get; set; } = ReturnStatus.Draft;
    public int Records { get; set; }
    public int ProblemCount { get; set; }
    /// <summary>One problem per line ("Record 3, SEX: …").</summary>
    public string Problems { get; set; } = "";
    public string FileText { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SubmittedAt { get; set; }
    public string? SubmittedBy { get; set; }
    public string? Reference { get; set; }
}

public sealed class RetDbContext(DbContextOptions<RetDbContext> options) : DbContext(options)
{
    public const string Schema = "ret";
    public DbSet<GovReturn> Returns => Set<GovReturn>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InsightDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<GovReturn>(e =>
        {
            e.ToTable("Returns"); e.HasIndex(x => new { x.Format, x.CreatedAt }); e.Property(x => x.Format).HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Problems).HasMaxLength(4000); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.SubmittedBy).HasMaxLength(100); e.Property(x => x.Reference).HasMaxLength(100);
        });
    }
}

internal static class InsightDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

public sealed class RptDbContextFactory : IDesignTimeDbContextFactory<RptDbContext> { public RptDbContext CreateDbContext(string[] args) => new(InsightDb.Design<RptDbContext>(RptDbContext.Schema)); }
public sealed class DwDbContextFactory : IDesignTimeDbContextFactory<DwDbContext> { public DwDbContext CreateDbContext(string[] args) => new(InsightDb.Design<DwDbContext>(DwDbContext.Schema)); }
public sealed class GovDbContextFactory : IDesignTimeDbContextFactory<GovDbContext> { public GovDbContext CreateDbContext(string[] args) => new(InsightDb.Design<GovDbContext>(GovDbContext.Schema)); }
public sealed class RetDbContextFactory : IDesignTimeDbContextFactory<RetDbContext> { public RetDbContext CreateDbContext(string[] args) => new(InsightDb.Design<RetDbContext>(RetDbContext.Schema)); }
