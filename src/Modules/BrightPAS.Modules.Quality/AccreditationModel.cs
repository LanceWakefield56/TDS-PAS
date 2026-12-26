using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Quality;

/// <summary>
/// Accreditation (0.92.0, ADR 0109; licence "accreditation", needs quality): the standards the hospital is audited against, clause by clause,
/// with the policies, files and links that prove each one, a gap list and an evidence pack for auditors.
/// Standards are copyright: only clause numbers and BrightPAS's own short descriptions are held, never the wording of a standard.
/// </summary>
public sealed class AccreditationModule : IPasModule
{
    public const string Id = "accreditation";
    public ModuleManifest Manifest { get; } = new(Id, "Accreditation", typeof(AccreditationModule).Assembly.GetName().Version ?? new Version(0, 0), AccreditationDbContext.Schema, [QualityModule.Id],
        "Standards such as Ngā Paerewa and ISO, evidence for each clause, a gap list and an evidence pack for auditors.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AccreditationDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AccreditationDbContext.Schema));
        services.AddScoped<AccreditationService>();
    }
}

/// <summary>Choices for Clause.Assessment: the hospital's own view, not an auditor's.</summary>
public enum ClauseAssessment { NotAssessed = 0, Met = 1, PartlyMet = 2, NotMet = 3 }
/// <summary>Choices for Evidence.Kind.</summary>
public enum EvidenceKind { Policy = 1, File = 2, Link = 3, Note = 4 }

/// <summary>A standard the hospital works to, e.g. Ngā Paerewa or ISO 9001.</summary>
public sealed class Standard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Short code with the edition, e.g. "ISO 9001:2015"; unique.</summary>
    public required string Code { get; set; }
    public required string Name { get; set; }
    /// <summary>Person responsible.</summary>
    public string Owner { get; set; } = "";
    /// <summary>Certification body or designated auditing agency.</summary>
    public string? Auditor { get; set; }
    /// <summary>Certificate number, when certified.</summary>
    public string? CertificateNumber { get; set; }
    /// <summary>Date the certificate runs out.</summary>
    public DateOnly? CertifiedUntil { get; set; }
    /// <summary>Date of the next audit.</summary>
    public DateOnly? NextAuditOn { get; set; }
    /// <summary>Where the hospital keeps its own bought copy of the standard. BrightPAS never holds the wording.</summary>
    public string? OwnCopy { get; set; }
    /// <summary>False when no longer worked to; hidden from the gap list.</summary>
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>One clause of a standard, by number, with the hospital's own assessment.</summary>
public sealed class Clause
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StandardId { get; set; }
    /// <summary>Clause number as printed in the standard, e.g. "7.1.5" or "A.5.1"; unique in the standard.</summary>
    public required string Number { get; set; }
    /// <summary>Place in the list (clause numbers sorted as numbers, so 10 comes after 9).</summary>
    public int Order { get; set; }
    /// <summary>A short description in our own or the hospital's words – never the standard's text.</summary>
    public required string Description { get; set; }
    /// <summary>False when the clause doesn't apply to this hospital.</summary>
    public bool Applies { get; set; } = true;
    /// <summary>Why it doesn't apply (auditors ask for this).</summary>
    public string? NotApplicableReason { get; set; }
    /// <summary>Person responsible.</summary>
    public string? Owner { get; set; }
    /// <summary>The hospital's own assessment.</summary>
    public ClauseAssessment Assessment { get; set; }
    /// <summary>NZ date of the assessment; it counts as out of date after 12 months.</summary>
    public DateOnly? AssessedOn { get; set; }
    public string? AssessedBy { get; set; }
    /// <summary>How the clause is met, or what is missing.</summary>
    public string? Note { get; set; }
}

/// <summary>One thing that proves a clause: a policy in the register, an uploaded file, a link or a note.</summary>
public sealed class Evidence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClauseId { get; set; }
    /// <summary>What sort of evidence; decides which of PolicyId, FileId, Link and Note is filled in.</summary>
    public EvidenceKind Kind { get; set; }
    /// <summary>The policy (quality.Policies). Always its current version, so evidence follows new versions by itself.</summary>
    public Guid? PolicyId { get; set; }
    public Guid? FileId { get; set; }
    /// <summary>Web address, or a BrightPAS page starting with "/".</summary>
    public string? Link { get; set; }
    /// <summary>What it shows; the whole evidence when Kind is Note.</summary>
    public string? Note { get; set; }
    public DateTimeOffset AddedAt { get; set; }
    public string AddedBy { get; set; } = "";
}

/// <summary>An evidence file that isn't a policy, e.g. a certificate, audit report or training record. One file can prove several clauses.</summary>
public sealed class EvidenceFile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Title { get; set; }
    /// <summary>Date it runs out, e.g. a calibration certificate; empty when it doesn't.</summary>
    public DateOnly? ValidUntil { get; set; }
    public required string FileName { get; set; }
    /// <summary>File type found from the contents, not from the name.</summary>
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    /// <summary>SHA-256 of the original file, hex. Checked each time the file is opened.</summary>
    public required string Sha256 { get; set; }
    /// <summary>Encrypted file contents (IDocumentCipher).</summary>
    public byte[] Content { get; set; } = [];
    public DateTimeOffset UploadedAt { get; set; }
    public string UploadedBy { get; set; } = "";
}

/// <summary>Database tables of the Accreditation module and how they are stored (keys, lengths, indexes).</summary>
public sealed class AccreditationDbContext(DbContextOptions<AccreditationDbContext> options) : DbContext(options)
{
    public const string Schema = "accr";
    public DbSet<Standard> Standards => Set<Standard>();
    public DbSet<Clause> Clauses => Set<Clause>();
    public DbSet<Evidence> Evidence => Set<Evidence>();
    public DbSet<EvidenceFile> Files => Set<EvidenceFile>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite") c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Standard>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(40); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.Owner).HasMaxLength(100); e.Property(x => x.Auditor).HasMaxLength(150);
            e.Property(x => x.CertificateNumber).HasMaxLength(60); e.Property(x => x.OwnCopy).HasMaxLength(300); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<Clause>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Description).HasMaxLength(300); e.Property(x => x.NotApplicableReason).HasMaxLength(500); e.Property(x => x.Owner).HasMaxLength(100);
            e.Property(x => x.Assessment).HasConversion<string>().HasMaxLength(12); e.Property(x => x.AssessedBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(2000);
            e.HasIndex(x => new { x.StandardId, x.Number }).IsUnique();
            e.HasOne<Standard>().WithMany().HasForeignKey(x => x.StandardId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Evidence>(e =>
        {
            e.ToTable("Evidence");
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Link).HasMaxLength(500); e.Property(x => x.Note).HasMaxLength(1000); e.Property(x => x.AddedBy).HasMaxLength(100);
            e.HasIndex(x => x.ClauseId); e.HasIndex(x => x.PolicyId);
            e.HasOne<Clause>().WithMany().HasForeignKey(x => x.ClauseId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<EvidenceFile>().WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<EvidenceFile>(e =>
        {
            e.ToTable("Files");
            e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.FileName).HasMaxLength(150); e.Property(x => x.ContentType).HasMaxLength(100); e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.UploadedBy).HasMaxLength(100); e.HasIndex(x => x.ValidUntil);
        });
    }
}

/// <summary>Lets the dotnet ef tool create AccreditationDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class AccreditationDbContextFactory : IDesignTimeDbContextFactory<AccreditationDbContext>
{
    public AccreditationDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AccreditationDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", AccreditationDbContext.Schema)).Options);
}
