using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Records;

/// <summary>
/// Records and continuity (0.66.0, ADR 0083). A scanning inbox with printed cover sheets (a cover code read from the scan files it to the
/// right patient); downtime: declared outages, optional read-only mode, regular encrypted downtime packs written to a folder, and the list
/// of paper records to enter afterwards; retention: rules by country, the review list of records past their retention date, keep, archive
/// and (only when switched on, and with a second person's approval) destruction with a destruction register. Off unless licensed.
/// </summary>
public sealed class RecordsModule : IPasModule
{
    public const string Id = "records";
    public ModuleManifest Manifest { get; } = new(Id, "Records and continuity", typeof(RecordsModule).Assembly.GetName().Version ?? new Version(0, 0),
        RecDbContext.Schema, [], "Scanning inbox and cover sheets, downtime packs and read-only mode, retention review, archive and destruction.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RecDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RecDbContext.Schema));
        services.AddScoped<ScanService>();
        services.AddScoped<DowntimeService>();
        services.AddScoped<RetentionService>();
    }
}

/// <summary>Choices for RecScanItem.Status.</summary>
public enum ScanStatus { Waiting = 1, Filed = 2, Rejected = 3 }
/// <summary>Choices for DeclareInput.Kind and RecDowntime.Kind.</summary>
public enum DowntimeKind { Planned = 1, Unplanned = 2 }
/// <summary>Choices for RecRetentionRule.Basis and RuleInput.Basis.</summary>
public enum RetentionBasis { LastContact = 1, UntilAge = 2 }
/// <summary>Choices for RecReview.Status.</summary>
public enum ReviewStatus { Due = 1, Keep = 2, Archived = 3, DestroyRequested = 4, Destroyed = 5 }

/// <summary>A printed cover sheet: put on top of the paper before scanning; its code files the scan.</summary>
public sealed class RecCoverSheet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>"BP-" and 8 letters/digits without look-alikes, e.g. BP-7K3QX9MD.</summary>
    public required string Code { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Patients.DocumentCategory name.</summary>
    public required string Category { get; set; }
    public required string Title { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    /// <summary>The scanned item it was used for.</summary>
    public Guid? UsedByItemId { get; set; }
}

/// <summary>A scanned file waiting in the inbox (from upload or the scan folder), until filed to a patient or rejected.</summary>
public sealed class RecScanItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public required string Sha256 { get; set; }
    /// <summary>Encrypted contents (IDocumentCipher); cleared once filed or rejected.</summary>
    public byte[] Content { get; set; } = [];
    public required string Source { get; set; }
    public ScanStatus Status { get; set; } = ScanStatus.Waiting;
    /// <summary>Code of the cover sheet found on the scan.</summary>
    public string? CoverCode { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? DocumentId { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public required string ReceivedBy { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? DoneBy { get; set; }
}

/// <summary>A period when BrightPAS was not available and paper was used.</summary>
public sealed class RecDowntime
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DowntimeKind Kind { get; set; }
    public required string Reason { get; set; }
    /// <summary>While on, BrightPAS refuses changes (except signing in and downtime itself).</summary>
    public bool ReadOnly { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public required string StartedBy { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
    public string? Notes { get; set; }
}

/// <summary>Something done on paper during downtime that must be entered into BrightPAS afterwards.</summary>
public sealed class RecRecoveryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DowntimeId { get; set; }
    public Guid? PatientId { get; set; }
    /// <summary>Kind of paper record to enter.</summary>
    public required string What { get; set; }
    public DateTimeOffset AddedAt { get; set; }
    public required string AddedBy { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? DoneBy { get; set; }
}

/// <summary>How long a kind of record must be kept.</summary>
public sealed class RecRetentionRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Country { get; set; }
    public required string Name { get; set; }
    /// <summary>Law or standard it comes from.</summary>
    public RetentionBasis Basis { get; set; }
    /// <summary>Years after the last contact (LastContact) or the age the person must reach (UntilAge).</summary>
    public int Years { get; set; }
    public string? Source { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>One patient's retention review: when the record may go, and what was decided.</summary>
public sealed class RecReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Date of the patient's last contact.</summary>
    public DateOnly LastContact { get; set; }
    public DateOnly DueOn { get; set; }
    /// <summary>Retention rule that applies.</summary>
    public required string Rule { get; set; }
    public ReviewStatus Status { get; set; } = ReviewStatus.Due;
    public string? Reason { get; set; }
    /// <summary>Date the record must be kept until.</summary>
    public DateOnly? KeepUntil { get; set; }
    /// <summary>SHA-256 of the archive file.</summary>
    public string? ArchiveSha256 { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public string? ArchivedBy { get; set; }
    public DateTimeOffset? RequestedAt { get; set; }
    public string? RequestedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? DestroyedAt { get; set; }
    /// <summary>MRN and initials kept for the destruction register after the record is de-identified.</summary>
    public string? Register { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>Settings and next numbers for records (one row).</summary>
public sealed class RecSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Folder the scanner saves to (read every minute; files moved to "done" or "rejected" subfolders). Empty = upload only.</summary>
    public string? ScanFolder { get; set; }
    /// <summary>Minutes between downtime packs (0 = off).</summary>
    public int PackMinutes { get; set; }
    /// <summary>Folder for the downtime pack.</summary>
    public string? PackFolder { get; set; }
    /// <summary>How many downtime packs to keep.</summary>
    public int PackKeep { get; set; } = 24;
    /// <summary>Downtime pack password, encrypted with IDocumentCipher.</summary>
    public byte[]? PackPassword { get; set; }
    /// <summary>When the last downtime pack was made.</summary>
    public DateTimeOffset? LastPackAt { get; set; }
    /// <summary>Name of the last downtime pack.</summary>
    public string? LastPackFile { get; set; }
    /// <summary>Error from the last downtime pack.</summary>
    public string? LastPackError { get; set; }
    /// <summary>Gate (default off): records past retention may be destroyed after archive and a second person's approval.</summary>
    public bool DestructionAllowed { get; set; }
    /// <summary>When retention was last reviewed.</summary>
    public DateTimeOffset? LastReviewAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Records and continuity module and how they are stored (keys, lengths, indexes).</summary>
public sealed class RecDbContext(DbContextOptions<RecDbContext> options) : DbContext(options)
{
    public const string Schema = "rec";
    public DbSet<RecCoverSheet> CoverSheets => Set<RecCoverSheet>();
    public DbSet<RecScanItem> ScanItems => Set<RecScanItem>();
    public DbSet<RecDowntime> Downtimes => Set<RecDowntime>();
    public DbSet<RecRecoveryItem> RecoveryItems => Set<RecRecoveryItem>();
    public DbSet<RecRetentionRule> Rules => Set<RecRetentionRule>();
    public DbSet<RecReview> Reviews => Set<RecReview>();
    public DbSet<RecSettings> Settings => Set<RecSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RecCoverSheet>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(12); e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Category).HasMaxLength(20); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<RecScanItem>(e =>
        {
            e.HasIndex(x => x.Status); e.HasIndex(x => x.Sha256); e.HasIndex(x => x.PatientId);
            e.Property(x => x.FileName).HasMaxLength(255); e.Property(x => x.ContentType).HasMaxLength(100); e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.Source).HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.CoverCode).HasMaxLength(12);
            e.Property(x => x.Note).HasMaxLength(300); e.Property(x => x.ReceivedBy).HasMaxLength(100); e.Property(x => x.DoneBy).HasMaxLength(100);
        });
        b.Entity<RecDowntime>(e =>
        {
            e.HasIndex(x => x.StartedAt); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Reason).HasMaxLength(300); e.Property(x => x.StartedBy).HasMaxLength(100); e.Property(x => x.EndedBy).HasMaxLength(100); e.Property(x => x.Notes).HasMaxLength(1000);
        });
        b.Entity<RecRecoveryItem>(e =>
        {
            e.HasIndex(x => x.DowntimeId); e.HasIndex(x => x.PatientId);
            e.HasOne<RecDowntime>().WithMany().HasForeignKey(x => x.DowntimeId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.What).HasMaxLength(300); e.Property(x => x.AddedBy).HasMaxLength(100); e.Property(x => x.DoneBy).HasMaxLength(100);
        });
        b.Entity<RecRetentionRule>(e =>
        {
            e.HasIndex(x => x.Country); e.Property(x => x.Country).HasMaxLength(2); e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Basis).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Source).HasMaxLength(200);
        });
        b.Entity<RecReview>(e =>
        {
            e.HasIndex(x => x.PatientId).IsUnique(); e.HasIndex(x => x.Status);
            e.Property(x => x.Rule).HasMaxLength(100); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16); e.Property(x => x.Reason).HasMaxLength(300);
            e.Property(x => x.ArchiveSha256).HasMaxLength(64); e.Property(x => x.ArchivedBy).HasMaxLength(100); e.Property(x => x.RequestedBy).HasMaxLength(100);
            e.Property(x => x.ApprovedBy).HasMaxLength(100); e.Property(x => x.Register).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<RecSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.ScanFolder).HasMaxLength(400); e.Property(x => x.PackFolder).HasMaxLength(400);
            e.Property(x => x.LastPackFile).HasMaxLength(255); e.Property(x => x.LastPackError).HasMaxLength(500); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new RecSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create RecDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RecDbContextFactory : IDesignTimeDbContextFactory<RecDbContext>
{
    public RecDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<RecDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", RecDbContext.Schema)).Options);
}
