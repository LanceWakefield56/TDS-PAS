using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Packs;

// Surgical and clinic packs (0.72.0, ADR 0089): one licence, many small specialty packs (gynaecology, general surgery, endoscopy,
// urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics, dental, physiotherapy). Each pack is a set of forms defined in
// code (PackCatalogue) with its own scoring; every record is kept in one table. Packs can be turned off one by one.
// BrightPAS suggests; clinicians decide.

/// <summary>The Surgical and clinic packs module. Specialty forms and scores for gynaecology, general surgery, endoscopy, urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics, dental and physiotherapy.</summary>
public sealed class PacksModule : IPasModule
{
    public const string Id = "packs";
    public ModuleManifest Manifest { get; } = new(Id, "Surgical and clinic packs", typeof(PacksModule).Assembly.GetName().Version ?? new Version(0, 0), PackDbContext.Schema, [],
        "Specialty forms and scores for gynaecology, general surgery, endoscopy, urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics, dental and physiotherapy.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PackDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PackDbContext.Schema));
        services.AddScoped<PackService>();
    }
}

/// <summary>One filled-in pack form for a patient, with the worked-out score, band and warnings.</summary>
public sealed class PackRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Pack { get; set; } = "";
    /// <summary>Form from the specialty pack.</summary>
    public string Form { get; set; } = "";
    /// <summary>The answers as JSON (key → value).</summary>
    public string Answers { get; set; } = "";
    /// <summary>The score.</summary>
    public decimal? Score { get; set; }
    /// <summary>What the score means.</summary>
    public string Result { get; set; } = "";
    /// <summary>Findings that need attention.</summary>
    public string? Warnings { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A pack switched off by the hospital (packs are on unless listed here as off).</summary>
public sealed class PackSetting
{
    public string Pack { get; set; } = "";
    /// <summary>True when the pack is in use.</summary>
    public bool IsOn { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Database tables of the Surgical and clinic packs module and how they are stored (keys, lengths, indexes).</summary>
public sealed class PackDbContext(DbContextOptions<PackDbContext> options) : DbContext(options)
{
    public const string Schema = "pack";
    public DbSet<PackRecord> Records => Set<PackRecord>();
    public DbSet<PackSetting> Settings => Set<PackSetting>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<PackRecord>(e =>
        {
            e.ToTable("Records"); e.HasIndex(x => new { x.PatientId, x.At }); e.HasIndex(x => new { x.Pack, x.At });
            e.Property(x => x.Pack).HasMaxLength(20); e.Property(x => x.Form).HasMaxLength(30); e.Property(x => x.Answers).HasMaxLength(2000);
            e.Property(x => x.Score).HasPrecision(8, 2); e.Property(x => x.Result).HasMaxLength(300); e.Property(x => x.Warnings).HasMaxLength(500);
            e.Property(x => x.Note).HasMaxLength(1000); e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<PackSetting>(e =>
        {
            e.ToTable("Settings"); e.HasKey(x => x.Pack); e.Property(x => x.Pack).HasMaxLength(20); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
    }
}

/// <summary>Lets the dotnet ef tool create PackDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class PackDbContextFactory : IDesignTimeDbContextFactory<PackDbContext>
{
    public PackDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PackDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", PackDbContext.Schema)).Options);
}
