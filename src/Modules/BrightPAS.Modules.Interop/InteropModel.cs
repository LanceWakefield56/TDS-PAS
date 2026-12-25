using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Interop;

// Interoperability (0.75.0, ADR 0092): national record exchange (send a patient summary out, take summaries in for review, opt-outs),
// a terminology service (code systems, concepts, value sets, maps, lookup/validate/translate), and openEHR (EHR ids, compositions
// in FLAT JSON, sending to a clinical data repository). Each is its own licence and schema; connections are off until set up and
// every one has a file fallback.

/// <summary>The National record exchange module. Send a patient summary (FHIR document) to the national exchange, take in summaries from other providers for review, and record opt-outs.</summary>
public sealed class ExchangeModule : IPasModule
{
    public const string Id = "exchange";
    public ModuleManifest Manifest { get; } = new(Id, "National record exchange", typeof(ExchangeModule).Assembly.GetName().Version ?? new Version(0, 0), XchgDbContext.Schema, [],
        "Send a patient summary (FHIR document) to the national exchange, take in summaries from other providers for review, and record opt-outs.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<XchgDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, XchgDbContext.Schema));
        services.AddScoped<ExchangeService>();
    }
}

/// <summary>The Terminology module: code systems, value sets and maps between codes.</summary>
public sealed class TerminologyModule : IPasModule
{
    public const string Id = "terminology";
    public ModuleManifest Manifest { get; } = new(Id, "Terminology service", typeof(TerminologyModule).Assembly.GetName().Version ?? new Version(0, 0), TermDbContext.Schema, [],
        "Code systems (SNOMED CT, ICD, LOINC, local), value sets and maps: look up, check and translate codes; load your licensed releases from files.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<TermDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, TermDbContext.Schema));
        services.AddScoped<TerminologyService>();
    }
}

/// <summary>The openEHR module. An openEHR EHR id per patient, compositions from BrightPAS records in FLAT JSON, and sending them to your clinical data repository.</summary>
public sealed class OpenEhrModule : IPasModule
{
    public const string Id = "openehr";
    public ModuleManifest Manifest { get; } = new(Id, "openEHR", typeof(OpenEhrModule).Assembly.GetName().Version ?? new Version(0, 0), EhrDbContext.Schema, [],
        "An openEHR EHR id per patient, compositions from BrightPAS records in FLAT JSON, and sending them to your clinical data repository.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EhrDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EhrDbContext.Schema));
        services.AddScoped<OpenEhrService>();
    }
}

// ---------- National record exchange (xchg) ----------

/// <summary>Choices for ExchangeSettingsInput.Network and ExchangeSettings.Network.</summary>
public enum ExchangeNetwork { NzHie = 1, AuMyHealthRecord = 2, UkGpConnect = 3, UsTefca = 4, Other = 5 }
/// <summary>Choices for Share.Kind.</summary>
public enum ShareKind { Summary = 1, Discharge = 2 }
/// <summary>Choices for Share.Status.</summary>
public enum ShareStatus { Ready = 1, Sent = 2, Failed = 3, Withdrawn = 4 }
/// <summary>Choices for Received.Status.</summary>
public enum ReceivedStatus { New = 1, Reviewed = 2, Rejected = 3 }

/// <summary>One row (Id 1). Off by default: shares are made as files to download until an endpoint is set and switched on.</summary>
public sealed class ExchangeSettings
{
    public int Id { get; set; } = 1;
    public ExchangeNetwork Network { get; set; } = ExchangeNetwork.NzHie;
    public string? Endpoint { get; set; }
    public bool Enabled { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A patient who does not want their record shared with other providers.</summary>
public sealed class OptOut
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A record shared with another provider.</summary>
public sealed class Share
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public ShareKind Kind { get; set; }
    /// <summary>Who received it.</summary>
    public string Destination { get; set; } = "";
    public string Document { get; set; } = "";
    public ShareStatus Status { get; set; } = ShareStatus.Ready;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    public string? Error { get; set; }
}

/// <summary>A record received from another provider.</summary>
public sealed class Received
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? PatientId { get; set; }
    public string MatchedBy { get; set; } = "";
    public string Source { get; set; } = "";
    /// <summary>The document as received.</summary>
    public string Document { get; set; } = "";
    /// <summary>Plain lines read from the document (allergies, medicines, problems) for a clinician to review.</summary>
    public string Summary { get; set; } = "";
    public ReceivedStatus Status { get; set; } = ReceivedStatus.New;
    public DateTimeOffset ReceivedAt { get; set; }
    public string ReceivedBy { get; set; } = "";
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewedBy { get; set; }
    public string? Note { get; set; }
}

/// <summary>Database tables of the National record exchange module and how they are stored (keys, lengths, indexes).</summary>
public sealed class XchgDbContext(DbContextOptions<XchgDbContext> options) : DbContext(options)
{
    public const string Schema = "xchg";
    public DbSet<ExchangeSettings> Settings => Set<ExchangeSettings>();
    public DbSet<OptOut> OptOuts => Set<OptOut>();
    public DbSet<Share> Shares => Set<Share>();
    public DbSet<Received> Received => Set<Received>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InteropDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<ExchangeSettings>(e =>
        {
            e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.Network).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Endpoint).HasMaxLength(400); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<OptOut>(e => { e.ToTable("OptOuts"); e.HasIndex(x => x.PatientId).IsUnique(); e.Property(x => x.Reason).HasMaxLength(300); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<Share>(e =>
        {
            e.ToTable("Shares"); e.HasIndex(x => new { x.PatientId, x.CreatedAt }); e.HasIndex(x => new { x.Status, x.CreatedAt }); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Destination).HasMaxLength(100); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.Error).HasMaxLength(500);
        });
        b.Entity<Received>(e =>
        {
            e.ToTable("Received"); e.HasIndex(x => new { x.Status, x.ReceivedAt }); e.HasIndex(x => x.PatientId); e.Property(x => x.MatchedBy).HasMaxLength(20); e.Property(x => x.Source).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(4000); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.ReceivedBy).HasMaxLength(100);
            e.Property(x => x.ReviewedBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000);
        });
    }
}

// ---------- Terminology (term) ----------

/// <summary>Choices for ConceptMap.Relationship, Translation.Relationship, MapInput.Relationship.</summary>
public enum MapRelationship { Equivalent = 1, Broader = 2, Narrower = 3, Related = 4 }

/// <summary>A code system such as SNOMED CT or LOINC.</summary>
public sealed class CodeSystem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Short code used in the API, e.g. SNOMED, ICD10AM, LOINC, LOCAL.</summary>
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Official web identifier.</summary>
    public string? Uri { get; set; }
    public string? Version { get; set; }
    /// <summary>Demonstration content – not an official release.</summary>
    public bool IsDemo { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A code in a code system.</summary>
public sealed class Concept
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SystemId { get; set; }
    public string Code { get; set; } = "";
    /// <summary>Name of the code.</summary>
    public string Display { get; set; } = "";
    public string? Parent { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>A named list of codes for one purpose.</summary>
public sealed class ValueSet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>What it is for.</summary>
    public string? Purpose { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A code that belongs to a value set.</summary>
public sealed class ValueSetMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ValueSetId { get; set; }
    public Guid SystemId { get; set; }
    public string Code { get; set; } = "";
}

/// <summary>A map from a code in one system to a code in another.</summary>
public sealed class ConceptMap
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FromSystemId { get; set; }
    /// <summary>Code in the first system.</summary>
    public string FromCode { get; set; } = "";
    public Guid ToSystemId { get; set; }
    /// <summary>Code in the second system.</summary>
    public string ToCode { get; set; } = "";
    public MapRelationship Relationship { get; set; } = MapRelationship.Equivalent;
}

/// <summary>Database tables of the Terminology service module and how they are stored (keys, lengths, indexes).</summary>
public sealed class TermDbContext(DbContextOptions<TermDbContext> options) : DbContext(options)
{
    public const string Schema = "term";
    public DbSet<CodeSystem> Systems => Set<CodeSystem>();
    public DbSet<Concept> Concepts => Set<Concept>();
    public DbSet<ValueSet> ValueSets => Set<ValueSet>();
    public DbSet<ValueSetMember> Members => Set<ValueSetMember>();
    public DbSet<ConceptMap> Maps => Set<ConceptMap>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InteropDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<CodeSystem>(e =>
        {
            e.ToTable("Systems"); e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Uri).HasMaxLength(200);
            e.Property(x => x.Version).HasMaxLength(60); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<Concept>(e =>
        {
            e.ToTable("Concepts"); e.HasIndex(x => new { x.SystemId, x.Code }).IsUnique(); e.HasIndex(x => new { x.SystemId, x.Display }); e.HasIndex(x => new { x.SystemId, x.Parent });
            e.Property(x => x.Code).HasMaxLength(40); e.Property(x => x.Display).HasMaxLength(300); e.Property(x => x.Parent).HasMaxLength(40);
            e.HasOne<CodeSystem>().WithMany().HasForeignKey(x => x.SystemId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ValueSet>(e => { e.ToTable("ValueSets"); e.HasIndex(x => x.Name).IsUnique(); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Purpose).HasMaxLength(500); e.Property(x => x.UpdatedBy).HasMaxLength(100); });
        b.Entity<ValueSetMember>(e =>
        {
            e.ToTable("Members"); e.HasIndex(x => new { x.ValueSetId, x.SystemId, x.Code }).IsUnique(); e.HasIndex(x => x.SystemId); e.Property(x => x.Code).HasMaxLength(40);
            e.HasOne<ValueSet>().WithMany().HasForeignKey(x => x.ValueSetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<CodeSystem>().WithMany().HasForeignKey(x => x.SystemId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<ConceptMap>(e =>
        {
            e.ToTable("Maps"); e.HasIndex(x => new { x.FromSystemId, x.FromCode, x.ToSystemId, x.ToCode }).IsUnique(); e.HasIndex(x => x.ToSystemId);
            e.Property(x => x.FromCode).HasMaxLength(40); e.Property(x => x.ToCode).HasMaxLength(40); e.Property(x => x.Relationship).HasConversion<string>().HasMaxLength(12);
            e.HasOne<CodeSystem>().WithMany().HasForeignKey(x => x.FromSystemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<CodeSystem>().WithMany().HasForeignKey(x => x.ToSystemId).OnDelete(DeleteBehavior.NoAction);
        });
    }
}

// ---------- openEHR (ehr) ----------

/// <summary>Choices for Composition.Status.</summary>
public enum CompositionStatus { Ready = 1, Sent = 2, Failed = 3 }

/// <summary>One row (Id 1). Off by default: compositions are kept as files until a repository address is set and switched on.</summary>
public sealed class EhrSettings
{
    public int Id { get; set; } = 1;
    public string? CdrUrl { get; set; }
    public bool Enabled { get; set; }
    /// <summary>Name of this system inside openEHR ids.</summary>
    public string SystemId { get; set; } = "brightpas";
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>The openEHR record of one patient.</summary>
public sealed class EhrRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid EhrId { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>An openEHR composition: one clinical document in the openEHR record.</summary>
public sealed class Composition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>openEHR template used.</summary>
    public string Template { get; set; } = "";
    public string Json { get; set; } = "";
    public CompositionStatus Status { get; set; } = CompositionStatus.Ready;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    /// <summary>openEHR version id.</summary>
    public string? Uid { get; set; }
    public string? Error { get; set; }
}

/// <summary>Database tables of the openEHR module and how they are stored (keys, lengths, indexes).</summary>
public sealed class EhrDbContext(DbContextOptions<EhrDbContext> options) : DbContext(options)
{
    public const string Schema = "ehr";
    public DbSet<EhrSettings> Settings => Set<EhrSettings>();
    public DbSet<EhrRecord> Ehrs => Set<EhrRecord>();
    public DbSet<Composition> Compositions => Set<Composition>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => InteropDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<EhrSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.CdrUrl).HasMaxLength(400); e.Property(x => x.SystemId).HasMaxLength(60); e.Property(x => x.UpdatedBy).HasMaxLength(100); });
        b.Entity<EhrRecord>(e => { e.ToTable("Ehrs"); e.HasIndex(x => x.PatientId).IsUnique(); e.HasIndex(x => x.EhrId).IsUnique(); });
        b.Entity<Composition>(e =>
        {
            e.ToTable("Compositions"); e.HasIndex(x => new { x.PatientId, x.CreatedAt }); e.HasIndex(x => new { x.Status, x.CreatedAt }); e.Property(x => x.Template).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.Uid).HasMaxLength(200); e.Property(x => x.Error).HasMaxLength(500);
        });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class InteropDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create XchgDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class XchgDbContextFactory : IDesignTimeDbContextFactory<XchgDbContext> { public XchgDbContext CreateDbContext(string[] args) => new(InteropDb.Design<XchgDbContext>(XchgDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create TermDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class TermDbContextFactory : IDesignTimeDbContextFactory<TermDbContext> { public TermDbContext CreateDbContext(string[] args) => new(InteropDb.Design<TermDbContext>(TermDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create EhrDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EhrDbContextFactory : IDesignTimeDbContextFactory<EhrDbContext> { public EhrDbContext CreateDbContext(string[] args) => new(InteropDb.Design<EhrDbContext>(EhrDbContext.Schema)); }
