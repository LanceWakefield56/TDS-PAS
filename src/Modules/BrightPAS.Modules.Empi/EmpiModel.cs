using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Empi;

/// <summary>
/// Enterprise master patient index (0.62.0, ADR 0079). Patient identities held by other systems (another hospital's PAS, a community lab,
/// a GP system, a regional repository) are kept with the system's own number and linked to one BrightPAS patient. Incoming identities are
/// scored against the register (identifier, date of birth, names, sex, postcode, phone); high scores can be linked automatically (off by
/// default), middle scores go to a review list, the rest stay unlinked. A scan finds likely duplicates inside the register and sends them to
/// the merge request with second-person check. Cross-reference look-up answers "who is patient X in system Y". Off unless licensed.
/// </summary>
public sealed class EmpiModule : IPasModule
{
    public const string Id = "empi";
    public ModuleManifest Manifest { get; } = new(Id, "Master patient index (EMPI)", typeof(EmpiModule).Assembly.GetName().Version ?? new Version(0, 0),
        EmpiDbContext.Schema, [], "Identities from other systems linked to one patient, match scoring, review list, duplicate scan and cross-reference look-up.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EmpiDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EmpiDbContext.Schema));
        services.AddScoped<EmpiService>();
    }
}

/// <summary>Choices for EmpiIdentity.State.</summary>
public enum LinkState { Unlinked = 1, Review = 2, AutoLinked = 3, Linked = 4 }
/// <summary>Choices for EmpiCandidate.Status.</summary>
public enum CandidateStatus { Open = 1, Linked = 2, NotSame = 3, MergeRequested = 4 }

/// <summary>A system that holds patient identities (assigning authority).</summary>
public sealed class EmpiSource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    /// <summary>Assigning authority (OID or URI) used in HL7 PID-3 and FHIR identifiers.</summary>
    public string? Authority { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A patient as another system knows them.</summary>
public sealed class EmpiIdentity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public required string LocalId { get; set; }
    public required string FamilyName { get; set; }
    public required string GivenNames { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    /// <summary>F, M or U.</summary>
    public required string Sex { get; set; }
    /// <summary>NHI or national health number as sent.</summary>
    public string? HealthId { get; set; }
    public string? Postcode { get; set; }
    public string? Phone { get; set; }
    public Guid? PatientId { get; set; }
    public LinkState State { get; set; } = LinkState.Unlinked;
    /// <summary>How alike it was to the person it was linked to.</summary>
    public int? Score { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset? LinkedAt { get; set; }
    public string? LinkedBy { get; set; }
}

/// <summary>A possible match waiting for a person: an outside identity against a patient, or two patients in the register.</summary>
public sealed class EmpiCandidate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Set for identity–patient pairs.</summary>
    public Guid? IdentityId { get; set; }
    /// <summary>Second patient for register duplicates (PatientId is the other).</summary>
    public Guid? OtherPatientId { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>How alike the two records are; higher is more alike.</summary>
    public int Score { get; set; }
    /// <summary>How the score was made, e.g. "NHI same +10; birth date same +5; family name sounds alike +2".</summary>
    public required string Reasons { get; set; }
    public CandidateStatus Status { get; set; } = CandidateStatus.Open;
    public DateTimeOffset FoundAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecidedBy { get; set; }
    public string? Note { get; set; }
}

/// <summary>Settings for the master patient index (one row).</summary>
public sealed class EmpiSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Link without a person at or above AutoLinkScore (default off).</summary>
    public bool AutoLink { get; set; }
    public int AutoLinkScore { get; set; } = 18;
    /// <summary>Score from which a person must check the match.</summary>
    public int ReviewScore { get; set; } = 8;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Master patient index (EMPI) module and how they are stored (keys, lengths, indexes).</summary>
public sealed class EmpiDbContext(DbContextOptions<EmpiDbContext> options) : DbContext(options)
{
    public const string Schema = "empi";
    public DbSet<EmpiSource> Sources => Set<EmpiSource>();
    public DbSet<EmpiIdentity> Identities => Set<EmpiIdentity>();
    public DbSet<EmpiCandidate> Candidates => Set<EmpiCandidate>();
    public DbSet<EmpiSettings> Settings => Set<EmpiSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<EmpiSource>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Authority).HasMaxLength(200);
        });
        b.Entity<EmpiIdentity>(e =>
        {
            e.HasIndex(x => new { x.SourceId, x.LocalId }).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.State);
            e.HasOne<EmpiSource>().WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.LocalId).HasMaxLength(60);
            e.Property(x => x.FamilyName).HasMaxLength(100);
            e.Property(x => x.GivenNames).HasMaxLength(150);
            e.Property(x => x.Sex).HasMaxLength(1);
            e.Property(x => x.HealthId).HasMaxLength(20);
            e.Property(x => x.Postcode).HasMaxLength(10);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.State).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.LinkedBy).HasMaxLength(100);
        });
        b.Entity<EmpiCandidate>(e =>
        {
            e.HasIndex(x => new { x.Status, x.Score });
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.IdentityId);
            e.HasOne<EmpiIdentity>().WithMany().HasForeignKey(x => x.IdentityId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Reasons).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.DecidedBy).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(500);
        });
        b.Entity<EmpiSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new EmpiSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create EmpiDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EmpiDbContextFactory : IDesignTimeDbContextFactory<EmpiDbContext>
{
    public EmpiDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<EmpiDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", EmpiDbContext.Schema)).Options);
}
