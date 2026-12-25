using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Lis;

/// <summary>
/// Laboratory information system (0.59.0, ADR 0076) for a hospital's own laboratory. A test list (department, specimen, container,
/// units, reference and critical limits, turnaround), orders with one or more tests, specimen collection, receipt in the lab (or
/// rejection with a reason), results entered on the bench or imported from an analyser file, high/low and critical flags, daily quality
/// control with Westgard limits, authorisation by a scientist (a critical result must say who was told), amendments with a reason, and
/// figures. When the laboratory results module is licensed, authorised results file into its results inbox for acknowledgement.
/// </summary>
public sealed class LisModule : IPasModule
{
    public const string Id = "lis";
    public ModuleManifest Manifest { get; } = new(Id, "Laboratory (LIS)", typeof(LisModule).Assembly.GetName().Version ?? new Version(0, 0),
        LisDbContext.Schema, [], "In-house laboratory: test orders, specimen collection and receipt, bench and analyser results, quality control, authorisation, critical results and turnaround figures.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<LisDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, LisDbContext.Schema));
        services.AddScoped<LisService>();
    }
}

/// <summary>Choices for LisOrder.Priority and LisOrderInput.Priority.</summary>
public enum LisPriority { Routine = 1, Urgent = 2, Stat = 3 }
/// <summary>Choices for LisOrder.Source and LisOrderInput.Source.</summary>
public enum LisSource { Inpatient = 1, Outpatient = 2, Emergency = 3, Theatre = 4, External = 5 }

/// <summary>Requested → Collected → Received (in the lab) → Resulted (all results in) → Authorised; or Rejected (specimen not usable) / Cancelled.</summary>
public enum LisStatus { Requested = 1, Collected = 2, Received = 3, Resulted = 4, Authorised = 5, Rejected = 6, Cancelled = 7 }

/// <summary>Choices for LisQc.Outcome.</summary>
public enum QcOutcome { Pass = 1, Warn = 2, Fail = 3 }

/// <summary>A test the laboratory does.</summary>
public sealed class LisTest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    /// <summary>Laboratory department.</summary>
    public required string Department { get; set; }
    /// <summary>Specimen needed.</summary>
    public required string Specimen { get; set; }
    /// <summary>Tube or container.</summary>
    public string? Container { get; set; }
    /// <summary>A text result (e.g. a culture) instead of a number.</summary>
    public bool IsText { get; set; }
    public string? Unit { get; set; }
    /// <summary>Decimal places shown.</summary>
    public int Decimals { get; set; } = 1;
    /// <summary>Lower limit of normal.</summary>
    public decimal? RefLow { get; set; }
    /// <summary>Upper limit of normal.</summary>
    public decimal? RefHigh { get; set; }
    /// <summary>Phone at or below this value.</summary>
    public decimal? CriticalLow { get; set; }
    /// <summary>Phone at or above this value.</summary>
    public decimal? CriticalHigh { get; set; }
    /// <summary>Usual hours to a result.</summary>
    public int TurnaroundHours { get; set; } = 24;
    public bool IsActive { get; set; } = true;
    /// <summary>0.80: flag a result that changed by more than this percentage since the patient's last authorised result (delta check); null = no check.</summary>
    public decimal? DeltaPercent { get; set; }
}

/// <summary>0.80: reference range for a sex and age band; the most specific match wins, otherwise the test's own range.</summary>
public sealed class LisRange
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TestId { get; set; }
    /// <summary>"F", "M" or null for both.</summary>
    public string? Sex { get; set; }
    /// <summary>Youngest age.</summary>
    public int AgeFromYears { get; set; }
    /// <summary>Up to but not including this age; 0 = no upper age.</summary>
    public int AgeToYears { get; set; }
    /// <summary>Lower limit of normal.</summary>
    public decimal? Low { get; set; }
    /// <summary>Upper limit of normal.</summary>
    public decimal? High { get; set; }
    /// <summary>Phone at or below this value.</summary>
    public decimal? CriticalLow { get; set; }
    /// <summary>Phone at or above this value.</summary>
    public decimal? CriticalHigh { get; set; }
}

/// <summary>0.80: a test panel (e.g. LFT, FBC + CRP) ordered with one tick.</summary>
public sealed class LisPanel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    /// <summary>Test codes, comma separated.</summary>
    public required string TestCodes { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A laboratory order from request to result.</summary>
public sealed class LisOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Lab number (LB000001…), printed on the specimen label.</summary>
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public LisPriority Priority { get; set; } = LisPriority.Routine;
    public LisSource Source { get; set; }
    public string? ClinicalNotes { get; set; }
    /// <summary>Clinician who asked.</summary>
    public string? Requester { get; set; }
    public LisStatus Status { get; set; } = LisStatus.Requested;
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public DateTimeOffset? CollectedAt { get; set; }
    public string? CollectedBy { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    public string? ReceivedBy { get; set; }
    /// <summary>Why the specimen was rejected.</summary>
    public string? RejectReason { get; set; }
    public DateTimeOffset? AuthorisedAt { get; set; }
    public string? AuthorisedBy { get; set; }
    public string? Comment { get; set; }
    /// <summary>True when a result is dangerous and must be phoned.</summary>
    public bool Critical { get; set; }
    /// <summary>Who was told about the critical result.</summary>
    public string? CriticalToldTo { get; set; }
    /// <summary>When they were told.</summary>
    public DateTimeOffset? CriticalToldAt { get; set; }
    public string? Amendments { get; set; }
    public string? CancelReason { get; set; }
    /// <summary>Filed into the laboratory results inbox (when that module is licensed).</summary>
    public Guid? FiledReportId { get; set; }
    public List<LisResult> Results { get; set; } = [];
}

/// <summary>One result of a laboratory order.</summary>
public sealed class LisResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid TestId { get; set; }
    public decimal? Value { get; set; }
    public string? Text { get; set; }
    /// <summary>N, L, H, LL (critical low), HH (critical high); empty for text results.</summary>
    public string? Flag { get; set; }
    public DateTimeOffset? EnteredAt { get; set; }
    public string? EnteredBy { get; set; }
    /// <summary>"bench" or "analyser".</summary>
    public string? Source { get; set; }
    /// <summary>0.80: delta check, e.g. "+62% since 3 Mar" when the change is larger than the test allows.</summary>
    public string? Delta { get; set; }
}

/// <summary>A quality control measurement on a laboratory test.</summary>
public sealed class LisQc
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TestId { get; set; }
    /// <summary>Control level.</summary>
    public required string Level { get; set; }
    /// <summary>Expected value.</summary>
    public decimal Target { get; set; }
    /// <summary>Standard deviation.</summary>
    public decimal Sd { get; set; }
    public decimal Value { get; set; }
    public QcOutcome Outcome { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
}

/// <summary>Settings and next numbers for the laboratory (one row).</summary>
public sealed class LisSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>Results for a test can only be authorised after a passing QC run for that test today (off by default).</summary>
    public bool RequireQc { get; set; }
    /// <summary>Target hours for urgent orders.</summary>
    public int UrgentHours { get; set; } = 2;
    /// <summary>Target hours for stat orders.</summary>
    public int StatHours { get; set; } = 1;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Laboratory (LIS) module and how they are stored (keys, lengths, indexes).</summary>
public sealed class LisDbContext(DbContextOptions<LisDbContext> options) : DbContext(options)
{
    public const string Schema = "lis";
    public DbSet<LisTest> Tests => Set<LisTest>();
    public DbSet<LisOrder> Orders => Set<LisOrder>();
    public DbSet<LisResult> Results => Set<LisResult>();
    public DbSet<LisQc> Qc => Set<LisQc>();
    public DbSet<LisSettings> Settings => Set<LisSettings>();
    public DbSet<LisRange> Ranges => Set<LisRange>();
    public DbSet<LisPanel> Panels => Set<LisPanel>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<LisTest>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Department).HasMaxLength(40);
            e.Property(x => x.Specimen).HasMaxLength(40);
            e.Property(x => x.Container).HasMaxLength(60);
            e.Property(x => x.Unit).HasMaxLength(30);
            e.Property(x => x.RefLow).HasPrecision(14, 4);
            e.Property(x => x.RefHigh).HasPrecision(14, 4);
            e.Property(x => x.CriticalLow).HasPrecision(14, 4);
            e.Property(x => x.CriticalHigh).HasPrecision(14, 4);
            e.Property(x => x.DeltaPercent).HasPrecision(7, 2);
        });
        b.Entity<LisRange>(e =>
        {
            e.ToTable("Ranges");
            e.HasIndex(x => x.TestId);
            e.HasOne<LisTest>().WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Sex).HasMaxLength(1);
            foreach (var n in new[] { nameof(LisRange.Low), nameof(LisRange.High), nameof(LisRange.CriticalLow), nameof(LisRange.CriticalHigh) }) e.Property(n).HasPrecision(14, 4);
        });
        b.Entity<LisPanel>(e =>
        {
            e.ToTable("Panels");
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.TestCodes).HasMaxLength(1000);
        });
        b.Entity<LisOrder>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => new { x.Status, x.RequestedAt });
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ClinicalNotes).HasMaxLength(1000);
            e.Property(x => x.Requester).HasMaxLength(150);
            e.Property(x => x.RequestedBy).HasMaxLength(100);
            e.Property(x => x.CollectedBy).HasMaxLength(100);
            e.Property(x => x.ReceivedBy).HasMaxLength(100);
            e.Property(x => x.RejectReason).HasMaxLength(300);
            e.Property(x => x.AuthorisedBy).HasMaxLength(100);
            e.Property(x => x.Comment).HasMaxLength(2000);
            e.Property(x => x.CriticalToldTo).HasMaxLength(150);
            e.Property(x => x.Amendments).HasMaxLength(8000);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.HasMany(x => x.Results).WithOne().HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<LisResult>(e =>
        {
            e.HasIndex(x => new { x.OrderId, x.TestId }).IsUnique();
            e.HasIndex(x => x.TestId);
            e.HasOne<LisTest>().WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Value).HasPrecision(14, 4);
            e.Property(x => x.Text).HasMaxLength(2000);
            e.Property(x => x.Flag).HasMaxLength(4);
            e.Property(x => x.EnteredBy).HasMaxLength(100);
            e.Property(x => x.Source).HasMaxLength(20);
            e.Property(x => x.Delta).HasMaxLength(80);
        });
        b.Entity<LisQc>(e =>
        {
            e.HasIndex(x => new { x.TestId, x.At });
            e.HasOne<LisTest>().WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Level).HasMaxLength(20);
            e.Property(x => x.Target).HasPrecision(14, 4);
            e.Property(x => x.Sd).HasPrecision(14, 4);
            e.Property(x => x.Value).HasPrecision(14, 4);
            e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<LisSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new LisSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create LisDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class LisDbContextFactory : IDesignTimeDbContextFactory<LisDbContext>
{
    public LisDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<LisDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", LisDbContext.Schema)).Options);
}
