using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Drg;

/// <summary>
/// DRG groupers and casemix (0.61.0, ADR 0078). Grouper versions per country (AR-DRG for Australia, MS-DRG for the United States, HRG for
/// England, WIESNZ for New Zealand) with their groups (cost weight, average stay, trim points) and grouping rules loaded from the hospital's
/// licensed tables (CSV). Episodes come from Coding (when licensed), are added by hand or are read from a file; each is grouped to a DRG,
/// its weight adjusted for same-day, short-stay and long-stay outliers and priced at the version's base price. Hospitals that use an official
/// grouper program export the episodes to it and read its results back. Off unless licensed.
/// </summary>
public sealed class DrgModule : IPasModule
{
    public const string Id = "drg";
    public ModuleManifest Manifest { get; } = new(Id, "DRG groupers and casemix", typeof(DrgModule).Assembly.GetName().Version ?? new Version(0, 0),
        DrgDbContext.Schema, [], "DRG grouper versions per country, grouping of coded episodes, cost weights with outlier adjustment, funding and casemix figures.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<DrgDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, DrgDbContext.Schema));
        services.AddScoped<DrgService>();
    }
}

/// <summary>Where the weight of an episode sits against the DRG's trim points.</summary>
public enum StayBand { SameDay = 1, ShortStay = 2, Inlier = 3, LongStay = 4 }
/// <summary>Choices for DrgEpisode.State.</summary>
public enum EpisodeState { ToGroup = 1, Grouped = 2, Ungroupable = 3 }

/// <summary>One grouper version, e.g. AR-DRG 11.0 (AU), MS-DRG v43 (US), HRG4+ (GB), WIESNZ25 (NZ).</summary>
public sealed class DrgVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Country { get; set; }
    public required string Currency { get; set; }
    /// <summary>Price for one cost weight (national efficient price, base rate or case-weighted price).</summary>
    public decimal BasePrice { get; set; }
    /// <summary>Illustrative demo table – not an official grouper.</summary>
    public bool IsDemo { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

/// <summary>One DRG in a grouper version.</summary>
public sealed class DrgGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VersionId { get; set; }
    public required string Code { get; set; }
    public required string Title { get; set; }
    /// <summary>Major diagnostic category.</summary>
    public string? Mdc { get; set; }
    /// <summary>Cost weight.</summary>
    public decimal Weight { get; set; }
    /// <summary>Weight for a same-day episode, when the version has one.</summary>
    public decimal? SameDayWeight { get; set; }
    /// <summary>Average length of stay in days.</summary>
    public decimal Alos { get; set; }
    /// <summary>Stays shorter than this (days) are short-stay outliers.</summary>
    public int LowTrim { get; set; }
    /// <summary>Stays longer than this (days) are long-stay outliers.</summary>
    public int HighTrim { get; set; }
    /// <summary>Weight added for each day past the high trim point.</summary>
    public decimal PerDiem { get; set; }
}

/// <summary>Grouping rule: the first rule (by sequence) that matches an episode gives its DRG.</summary>
public sealed class DrgRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VersionId { get; set; }
    public int Sequence { get; set; }
    /// <summary>DRG given when the rule matches.</summary>
    public required string DrgCode { get; set; }
    /// <summary>Principal diagnosis code starts (comma separated); blank = any.</summary>
    public string? Diagnoses { get; set; }
    /// <summary>Any procedure starting with one of these (comma separated); blank = none needed.</summary>
    public string? Procedures { get; set; }
    /// <summary>Additional diagnoses that count as complications (comma separated code starts).</summary>
    public string? Complications { get; set; }
    /// <summary>At least this many complication codes among the other diagnoses.</summary>
    public int MinComplications { get; set; }
    /// <summary>Youngest age the rule matches.</summary>
    public int? AgeFrom { get; set; }
    /// <summary>Oldest age the rule matches.</summary>
    public int? AgeTo { get; set; }
}

/// <summary>An episode grouped into a DRG for funding.</summary>
public sealed class DrgEpisode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>coding, manual or file.</summary>
    public required string Source { get; set; }
    /// <summary>Coded episode id when it came from Coding.</summary>
    public Guid? SourceId { get; set; }
    public Guid PatientId { get; set; }
    public required string Reference { get; set; }
    /// <summary>Date of admission.</summary>
    public DateOnly AdmissionDate { get; set; }
    /// <summary>Date of discharge.</summary>
    public DateOnly DischargeDate { get; set; }
    /// <summary>M, F or U.</summary>
    public required string Sex { get; set; }
    /// <summary>Age in years on admission.</summary>
    public int AgeYears { get; set; }
    /// <summary>Home, Transfer, Died, Other.</summary>
    public required string Separation { get; set; }
    /// <summary>Main diagnosis code.</summary>
    public required string PrincipalDiagnosis { get; set; }
    /// <summary>Other diagnosis codes.</summary>
    public string? OtherDiagnoses { get; set; }
    public string? Procedures { get; set; }
    public EpisodeState State { get; set; } = EpisodeState.ToGroup;
    /// <summary>Grouper version used.</summary>
    public Guid? VersionId { get; set; }
    /// <summary>The DRG given.</summary>
    public string? DrgCode { get; set; }
    /// <summary>Name of the DRG.</summary>
    public string? DrgTitle { get; set; }
    /// <summary>Major diagnostic category.</summary>
    public string? Mdc { get; set; }
    /// <summary>Length of stay in days.</summary>
    public int Los { get; set; }
    public StayBand? Band { get; set; }
    /// <summary>Cost weight.</summary>
    public decimal? Weight { get; set; }
    /// <summary>Funding worked out from the weight.</summary>
    public decimal? Funding { get; set; }
    /// <summary>How the DRG was reached (rule, complications, outlier sums).</summary>
    public string? Trace { get; set; }
    /// <summary>"external" when the result came from an official grouper's file.</summary>
    public string? GroupedBy { get; set; }
    public DateTimeOffset? GroupedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

/// <summary>Settings for DRG grouping (one row).</summary>
public sealed class DrgSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Grouper version used for new episodes.</summary>
    public Guid? ActiveVersionId { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the DRG groupers and casemix module and how they are stored (keys, lengths, indexes).</summary>
public sealed class DrgDbContext(DbContextOptions<DrgDbContext> options) : DbContext(options)
{
    public const string Schema = "drg";
    public DbSet<DrgVersion> Versions => Set<DrgVersion>();
    public DbSet<DrgGroup> Groups => Set<DrgGroup>();
    public DbSet<DrgRule> Rules => Set<DrgRule>();
    public DbSet<DrgEpisode> Episodes => Set<DrgEpisode>();
    public DbSet<DrgSettings> Settings => Set<DrgSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<DrgVersion>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Country).HasMaxLength(2);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.BasePrice).HasPrecision(12, 2);
            e.Property(x => x.Notes).HasMaxLength(1000);
        });
        b.Entity<DrgGroup>(e =>
        {
            e.HasIndex(x => new { x.VersionId, x.Code }).IsUnique();
            e.HasOne<DrgVersion>().WithMany().HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Code).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Mdc).HasMaxLength(10);
            e.Property(x => x.Weight).HasPrecision(8, 4);
            e.Property(x => x.SameDayWeight).HasPrecision(8, 4);
            e.Property(x => x.Alos).HasPrecision(6, 2);
            e.Property(x => x.PerDiem).HasPrecision(8, 4);
        });
        b.Entity<DrgRule>(e =>
        {
            e.HasIndex(x => new { x.VersionId, x.Sequence });
            e.HasOne<DrgVersion>().WithMany().HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.DrgCode).HasMaxLength(10);
            e.Property(x => x.Diagnoses).HasMaxLength(1000);
            e.Property(x => x.Procedures).HasMaxLength(1000);
            e.Property(x => x.Complications).HasMaxLength(1000);
        });
        b.Entity<DrgEpisode>(e =>
        {
            e.HasIndex(x => x.SourceId).IsUnique().HasFilter("[SourceId] IS NOT NULL");
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => new { x.State, x.DischargeDate });
            e.Property(x => x.Source).HasMaxLength(10);
            e.Property(x => x.Reference).HasMaxLength(40);
            e.Property(x => x.Sex).HasMaxLength(1);
            e.Property(x => x.Separation).HasMaxLength(10);
            e.Property(x => x.PrincipalDiagnosis).HasMaxLength(10);
            e.Property(x => x.OtherDiagnoses).HasMaxLength(400);
            e.Property(x => x.Procedures).HasMaxLength(400);
            e.Property(x => x.State).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.DrgCode).HasMaxLength(10);
            e.Property(x => x.DrgTitle).HasMaxLength(200);
            e.Property(x => x.Mdc).HasMaxLength(10);
            e.Property(x => x.Band).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Weight).HasPrecision(8, 4);
            e.Property(x => x.Funding).HasPrecision(12, 2);
            e.Property(x => x.Trace).HasMaxLength(1000);
            e.Property(x => x.GroupedBy).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<DrgSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new DrgSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create DrgDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class DrgDbContextFactory : IDesignTimeDbContextFactory<DrgDbContext>
{
    public DrgDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<DrgDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", DrgDbContext.Schema)).Options);
}
