using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Performance;

// Quality and costing (0.77.0, ADR 0094): data quality scores, benchmarking of clinical indicators against peers, patient-level costing,
// and registry submissions. Each is its own licence and schema.

/// <summary>The Data quality module. Checks every dataset for missing, invalid and inconsistent values and scores it, with the records to fix.</summary>
public sealed class DataQualityModule : IPasModule
{
    public const string Id = "dataquality";
    public ModuleManifest Manifest { get; } = new(Id, "Data quality", typeof(DataQualityModule).Assembly.GetName().Version ?? new Version(0, 0), DqDbContext.Schema, [],
        "Checks every dataset for missing, invalid and inconsistent values and scores it, with the records to fix.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<DqDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, DqDbContext.Schema));
        services.AddScoped<DataQualityService>();
    }
}

/// <summary>The Benchmarking module. Compare your clinical indicators with peer and national figures loaded from files.</summary>
public sealed class BenchmarkingModule : IPasModule
{
    public const string Id = "benchmarking";
    public ModuleManifest Manifest { get; } = new(Id, "Benchmarking", typeof(BenchmarkingModule).Assembly.GetName().Version ?? new Version(0, 0), BenchDbContext.Schema, [],
        "Compare your clinical indicators with peer and national figures loaded from files.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<BenchDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, BenchDbContext.Schema));
        services.AddScoped<BenchmarkService>();
    }
}

/// <summary>The Patient-level costing module. Cost each theatre case, ward stay and ED visit from your cost rates, and compare cost with what was charged.</summary>
public sealed class CostingModule : IPasModule
{
    public const string Id = "costing";
    public ModuleManifest Manifest { get; } = new(Id, "Patient-level costing", typeof(CostingModule).Assembly.GetName().Version ?? new Version(0, 0), CostDbContext.Schema, [],
        "Cost each theatre case, ward stay and ED visit from your cost rates, and compare cost with what was charged.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<CostDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, CostDbContext.Schema));
        services.AddScoped<CostingService>();
    }
}

/// <summary>The Registry submissions module. Find cases for clinical registries (joint replacement, hernia, colonoscopy), complete the registry questions and send them as checked files.</summary>
public sealed class RegistriesModule : IPasModule
{
    public const string Id = "registries";
    public ModuleManifest Manifest { get; } = new(Id, "Registry submissions", typeof(RegistriesModule).Assembly.GetName().Version ?? new Version(0, 0), RegDbContext.Schema, [],
        "Find cases for clinical registries (joint replacement, hernia, colonoscopy), complete the registry questions and send them as checked files.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RegDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RegDbContext.Schema));
        services.AddScoped<RegistryService>();
    }
}

// ---------- Data quality (dq) ----------

/// <summary>One run of all the data quality rules.</summary>
public sealed class DqRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly FromDay { get; set; }
    public DateOnly ToDay { get; set; }
    /// <summary>Overall percentage that passed.</summary>
    public decimal Score { get; set; }
    /// <summary>Rows checked.</summary>
    public int Checked { get; set; }
    /// <summary>Rows that failed.</summary>
    public int Failed { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>The result of one data quality rule in one run.</summary>
public sealed class DqResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The run.</summary>
    public Guid RunId { get; set; }
    /// <summary>Data checked.</summary>
    public string Dataset { get; set; } = "";
    /// <summary>Key of the rule.</summary>
    public string Rule { get; set; } = "";
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    /// <summary>Rows checked.</summary>
    public int Checked { get; set; }
    /// <summary>Rows that failed.</summary>
    public int Failed { get; set; }
    /// <summary>Percentage that passed.</summary>
    public decimal Score { get; set; }
    /// <summary>Up to 10 record references (admission, attendance or invoice number, or patient number) to fix.</summary>
    public string Examples { get; set; } = "";
}

/// <summary>Database tables of the Data quality module and how they are stored (keys, lengths, indexes).</summary>
public sealed class DqDbContext(DbContextOptions<DqDbContext> options) : DbContext(options)
{
    public const string Schema = "dq";
    public DbSet<DqRun> Runs => Set<DqRun>();
    public DbSet<DqResult> Results => Set<DqResult>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => PerfDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<DqRun>(e => { e.ToTable("Runs"); e.HasIndex(x => x.At); e.Property(x => x.Score).HasPrecision(5, 1); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<DqResult>(e =>
        {
            e.ToTable("Results"); e.HasIndex(x => new { x.RunId, x.Dataset }); e.Property(x => x.Dataset).HasMaxLength(40); e.Property(x => x.Rule).HasMaxLength(40); e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.Score).HasPrecision(5, 1); e.Property(x => x.Examples).HasMaxLength(1000);
        });
    }
}

// ---------- Benchmarking (bench) ----------

/// <summary>Choices for Benchmark.Better.</summary>
public enum Better { Lower = 1, Higher = 2 }

/// <summary>A peer or national figure for one indicator over a period (loaded from a file).</summary>
public sealed class Benchmark
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The measure compared.</summary>
    public string Indicator { get; set; } = "";
    /// <summary>Hospitals it is compared with.</summary>
    public string PeerGroup { get; set; } = "";
    public DateOnly FromDay { get; set; }
    public DateOnly ToDay { get; set; }
    /// <summary>Per 100 (a percentage) unless the indicator says otherwise.</summary>
    public decimal Value { get; set; }
    public Better Better { get; set; } = Better.Lower;
    public string Source { get; set; } = "";
    /// <summary>True for example figures, not real peers.</summary>
    public bool IsDemo { get; set; }
    public DateTimeOffset ImportedAt { get; set; }
    public string ImportedBy { get; set; } = "";
}

/// <summary>Database tables of the Benchmarking module and how they are stored (keys, lengths, indexes).</summary>
public sealed class BenchDbContext(DbContextOptions<BenchDbContext> options) : DbContext(options)
{
    public const string Schema = "bench";
    public DbSet<Benchmark> Benchmarks => Set<Benchmark>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => PerfDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Benchmark>(e =>
        {
            e.ToTable("Benchmarks"); e.HasIndex(x => new { x.Indicator, x.PeerGroup, x.FromDay }).IsUnique(); e.Property(x => x.Indicator).HasMaxLength(40); e.Property(x => x.PeerGroup).HasMaxLength(100);
            e.Property(x => x.Value).HasPrecision(12, 3); e.Property(x => x.Better).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Source).HasMaxLength(200); e.Property(x => x.ImportedBy).HasMaxLength(100);
        });
    }
}

// ---------- Patient-level costing (cost) ----------

/// <summary>Choices for CostRate.Driver, RateInput.Driver, CostEvent.Use.</summary>
public enum CostDriver { TheatreMinute = 1, TheatreCase = 2, BedDay = 3, Admission = 4, EdAttendance = 5, EdHour = 6 }
/// <summary>Choices for CostResult.Kind and CostEvent.Kind.</summary>
public enum CostKind { Theatre = 1, Admission = 2, Emergency = 3 }

/// <summary>The cost of one unit of an activity, for example a theatre minute.</summary>
public sealed class CostRate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public CostDriver Driver { get; set; }
    /// <summary>Cost of one unit.</summary>
    public decimal Rate { get; set; }
    /// <summary>Cost pool the rate comes from (e.g. "Theatre staff", "Theatre overheads").</summary>
    public string Pool { get; set; } = "";
    public bool Active { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>One costing calculation over a period.</summary>
public sealed class CostRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly FromDay { get; set; }
    public DateOnly ToDay { get; set; }
    /// <summary>Number of patient events costed.</summary>
    public int Events { get; set; }
    /// <summary>Total cost.</summary>
    public decimal Cost { get; set; }
    /// <summary>Total income.</summary>
    public decimal Revenue { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>One costed patient event: what it cost (line by line) and, for theatre cases, what was invoiced.</summary>
public sealed class CostResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The costing run.</summary>
    public Guid RunId { get; set; }
    public Guid PatientId { get; set; }
    public CostKind Kind { get; set; }
    public string Reference { get; set; } = "";
    public DateOnly Day { get; set; }
    /// <summary>Procedure, specialty or "ED triage 3".</summary>
    public string Label { get; set; } = "";
    /// <summary>How the cost is made up (JSON).</summary>
    public string Lines { get; set; } = "";
    /// <summary>Total cost.</summary>
    public decimal Cost { get; set; }
    /// <summary>Total income.</summary>
    public decimal? Revenue { get; set; }
}

/// <summary>Database tables of the Patient-level costing module and how they are stored (keys, lengths, indexes).</summary>
public sealed class CostDbContext(DbContextOptions<CostDbContext> options) : DbContext(options)
{
    public const string Schema = "cost";
    public DbSet<CostRate> Rates => Set<CostRate>();
    public DbSet<CostRun> Runs => Set<CostRun>();
    public DbSet<CostResult> Results => Set<CostResult>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => PerfDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<CostRate>(e =>
        {
            e.ToTable("Rates"); e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Driver).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Rate).HasPrecision(12, 2); e.Property(x => x.Pool).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<CostRun>(e => { e.ToTable("Runs"); e.HasIndex(x => x.At); e.Property(x => x.Cost).HasPrecision(14, 2); e.Property(x => x.Revenue).HasPrecision(14, 2); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<CostResult>(e =>
        {
            e.ToTable("Results"); e.HasIndex(x => new { x.RunId, x.Kind }); e.HasIndex(x => x.PatientId); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Reference).HasMaxLength(40);
            e.Property(x => x.Label).HasMaxLength(200); e.Property(x => x.Lines).HasMaxLength(1000); e.Property(x => x.Cost).HasPrecision(12, 2); e.Property(x => x.Revenue).HasPrecision(12, 2);
        });
    }
}

// ---------- Registry submissions (reg) ----------

/// <summary>Choices for RegistrySubmission.Status.</summary>
public enum SubmissionStatus { Draft = 1, Ready = 2, Sent = 3, Excluded = 4 }

/// <summary>A case reported to a clinical registry.</summary>
public sealed class RegistrySubmission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Registry { get; set; } = "";
    public Guid PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public string Procedure { get; set; } = "";
    /// <summary>Date of the operation.</summary>
    public DateOnly OperationDate { get; set; }
    /// <summary>The registry questions' answers as JSON (key → value).</summary>
    public string Answers { get; set; } = "{}";
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Draft;
    /// <summary>Missing or wrong data.</summary>
    public string? Problems { get; set; }
    /// <summary>Why the case is not reported.</summary>
    public string? ExcludedReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? SentBy { get; set; }
    /// <summary>File it was sent in.</summary>
    public string? Batch { get; set; }
}

/// <summary>Database tables of the Registry submissions module and how they are stored (keys, lengths, indexes).</summary>
public sealed class RegDbContext(DbContextOptions<RegDbContext> options) : DbContext(options)
{
    public const string Schema = "reg";
    public DbSet<RegistrySubmission> Submissions => Set<RegistrySubmission>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => PerfDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RegistrySubmission>(e =>
        {
            e.ToTable("Submissions"); e.HasIndex(x => new { x.Registry, x.Status }); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Registry, x.BookingId });
            e.Property(x => x.Registry).HasMaxLength(20); e.Property(x => x.Procedure).HasMaxLength(200); e.Property(x => x.Answers).HasMaxLength(2000); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Problems).HasMaxLength(1000); e.Property(x => x.ExcludedReason).HasMaxLength(300); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.Property(x => x.SentBy).HasMaxLength(100); e.Property(x => x.Batch).HasMaxLength(40);
        });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class PerfDb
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

/// <summary>Lets the dotnet ef tool create DqDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class DqDbContextFactory : IDesignTimeDbContextFactory<DqDbContext> { public DqDbContext CreateDbContext(string[] args) => new(PerfDb.Design<DqDbContext>(DqDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create BenchDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class BenchDbContextFactory : IDesignTimeDbContextFactory<BenchDbContext> { public BenchDbContext CreateDbContext(string[] args) => new(PerfDb.Design<BenchDbContext>(BenchDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create CostDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class CostDbContextFactory : IDesignTimeDbContextFactory<CostDbContext> { public CostDbContext CreateDbContext(string[] args) => new(PerfDb.Design<CostDbContext>(CostDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create RegDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RegDbContextFactory : IDesignTimeDbContextFactory<RegDbContext> { public RegDbContext CreateDbContext(string[] args) => new(PerfDb.Design<RegDbContext>(RegDbContext.Schema)); }
