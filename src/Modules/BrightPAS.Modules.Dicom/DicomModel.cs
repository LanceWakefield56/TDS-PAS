using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Dicom;

/// <summary>
/// Full DICOM services (0.67.0, ADR 0084) on top of the Imaging (PACS) archive: BrightPAS as a DICOM node that other systems can echo,
/// send to (C-STORE), query (C-FIND, patient and study root, and Modality Worklist), retrieve from (C-MOVE, C-GET) and report performed
/// steps to (MPPS); BrightPAS calling other nodes (echo, send, query, retrieve); DICOMweb (QIDO-RS, WADO-RS, STOW-RS); reports as DICOM
/// structured reports; de-identified copies; TLS. Only registered nodes are served. Off unless licensed and switched on.
/// </summary>
public sealed class DicomModule : IPasModule
{
    public const string Id = "dicom";
    public ModuleManifest Manifest { get; } = new(Id, "DICOM services", typeof(DicomModule).Assembly.GetName().Version ?? new Version(0, 0),
        DcmDbContext.Schema, [], "DICOM network node for the imaging archive: store, query, retrieve, worklist, MPPS, DICOMweb, SR, de-identify, TLS.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<DcmDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, DcmDbContext.Schema));
        services.AddScoped<DicomNodeService>();
        services.AddScoped<DicomQuery>();
    }
}

/// <summary>Choices for DcmMpps.Status.</summary>
public enum MppsStatus { InProgress = 1, Completed = 2, Discontinued = 3 }
/// <summary>Choices for DcmActivity.Direction.</summary>
public enum DcmDirection { In = 1, Out = 2 }

/// <summary>Another DICOM system BrightPAS talks to: a modality, a PACS, a viewing station or a reporting system.</summary>
public sealed class DcmNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    /// <summary>Its application entity title (1–16 characters, upper case).</summary>
    public required string AeTitle { get; set; }
    /// <summary>IP address or host name. Calls in must come from this address.</summary>
    public required string Host { get; set; }
    /// <summary>Network port.</summary>
    public int Port { get; set; } = 104;
    /// <summary>True when the link is encrypted.</summary>
    public bool UseTls { get; set; }
    /// <summary>May send pictures to BrightPAS (C-STORE) and report performed steps (MPPS).</summary>
    public bool MaySend { get; set; } = true;
    /// <summary>May query BrightPAS (C-FIND, including the worklist).</summary>
    public bool MayQuery { get; set; } = true;
    /// <summary>May retrieve pictures from BrightPAS (C-MOVE to a registered node, C-GET).</summary>
    public bool MayRetrieve { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>When the link was last tested.</summary>
    public DateTimeOffset? LastEchoAt { get; set; }
    /// <summary>True when the last test worked.</summary>
    public bool? LastEchoOk { get; set; }
    /// <summary>Result of the last test.</summary>
    public string? LastEchoMessage { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A performed procedure step a modality reported (N-CREATE in progress; N-SET completed or discontinued).</summary>
public sealed class DcmMpps
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string SopInstanceUid { get; set; }
    /// <summary>Accession number linking images to the request.</summary>
    public string? AccessionNumber { get; set; }
    /// <summary>DICOM id of the study.</summary>
    public string? StudyInstanceUid { get; set; }
    /// <summary>DICOM modality code.</summary>
    public string? Modality { get; set; }
    public string? PatientId { get; set; }
    public string? Description { get; set; }
    /// <summary>Scanner that did the exam.</summary>
    public required string Station { get; set; }
    public MppsStatus Status { get; set; } = MppsStatus.InProgress;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    /// <summary>Number of images.</summary>
    public int Images { get; set; }
    public string? Reason { get; set; }
    public Guid? RequestId { get; set; }
}

/// <summary>One DICOM conversation (in or out), kept 90 days for support and audit.</summary>
public sealed class DcmActivity
{
    public long Id { get; set; }
    public DateTimeOffset At { get; set; }
    public DcmDirection Direction { get; set; }
    /// <summary>DICOM operation, for example C-STORE.</summary>
    public required string Operation { get; set; }
    public required string Party { get; set; }
    /// <summary>True when it worked.</summary>
    public bool Ok { get; set; }
    /// <summary>Number of objects.</summary>
    public int Count { get; set; }
    public string? Detail { get; set; }
}

/// <summary>Node settings (one row). Off until switched on.</summary>
public sealed class DcmSettings
{
    public int Id { get; set; } = 1;
    public bool Enabled { get; set; }
    public string AeTitle { get; set; } = "BRIGHTPAS";
    public int Port { get; set; } = 11113;
    /// <summary>True when incoming links must be encrypted.</summary>
    public bool Tls { get; set; }
    /// <summary>Thumbprint or subject of the server certificate in the Windows store (TLS).</summary>
    public string? Certificate { get; set; }
    public bool DicomWeb { get; set; }
    /// <summary>Worklist modalities served (comma separated; empty = all).</summary>
    public string? WorklistModalities { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the DICOM services module and how they are stored (keys, lengths, indexes).</summary>
public sealed class DcmDbContext(DbContextOptions<DcmDbContext> options) : DbContext(options)
{
    public const string Schema = "dcm";
    public DbSet<DcmNode> Nodes => Set<DcmNode>();
    public DbSet<DcmMpps> Mpps => Set<DcmMpps>();
    public DbSet<DcmActivity> Activity => Set<DcmActivity>();
    public DbSet<DcmSettings> Settings => Set<DcmSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<DcmNode>(e =>
        {
            e.HasIndex(x => x.AeTitle).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.AeTitle).HasMaxLength(16); e.Property(x => x.Host).HasMaxLength(255);
            e.Property(x => x.LastEchoMessage).HasMaxLength(300); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<DcmMpps>(e =>
        {
            e.HasIndex(x => x.SopInstanceUid).IsUnique(); e.HasIndex(x => x.AccessionNumber); e.HasIndex(x => x.StartedAt); e.HasIndex(x => x.RequestId);
            e.Property(x => x.SopInstanceUid).HasMaxLength(64); e.Property(x => x.AccessionNumber).HasMaxLength(16); e.Property(x => x.StudyInstanceUid).HasMaxLength(64);
            e.Property(x => x.Modality).HasMaxLength(16); e.Property(x => x.PatientId).HasMaxLength(64); e.Property(x => x.Description).HasMaxLength(200);
            e.Property(x => x.Station).HasMaxLength(16); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Reason).HasMaxLength(200);
        });
        b.Entity<DcmActivity>(e =>
        {
            e.HasIndex(x => x.At); e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(3);
            e.Property(x => x.Operation).HasMaxLength(20); e.Property(x => x.Party).HasMaxLength(100); e.Property(x => x.Detail).HasMaxLength(500);
        });
        b.Entity<DcmSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.AeTitle).HasMaxLength(16); e.Property(x => x.Certificate).HasMaxLength(200);
            e.Property(x => x.WorklistModalities).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new DcmSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create DcmDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class DcmDbContextFactory : IDesignTimeDbContextFactory<DcmDbContext>
{
    public DcmDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<DcmDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", DcmDbContext.Schema)).Options);
}
