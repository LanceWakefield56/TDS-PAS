using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Performance;

// Population health (0.77.0, ADR 0094): screening and follow-up programmes with overdue lists, a simple risk score, social needs and
// outreach lists. Own licence "pophealth", schema "pop".

/// <summary>The Population health module. Who is overdue for screening or follow-up, who is at highest risk, social needs, and outreach lists to contact them.</summary>
public sealed class PopulationHealthModule : IPasModule
{
    public const string Id = "pophealth";
    public ModuleManifest Manifest { get; } = new(Id, "Population health", typeof(PopulationHealthModule).Assembly.GetName().Version ?? new Version(0, 0), PopDbContext.Schema, [],
        "Who is overdue for screening or follow-up, who is at highest risk, social needs, and outreach lists to contact them.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PopDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PopDbContext.Schema));
        services.AddScoped<PopulationHealthService>();
    }
}

/// <summary>Choices for PopProgramme.Kind and ProgrammeInput.Kind.</summary>
public enum ProgrammeKind { Screening = 1, FollowUp = 2, Vaccine = 3 }
/// <summary>Choices for PopNeed.Status.</summary>
public enum NeedStatus { Open = 1, Referred = 2, Resolved = 3 }
/// <summary>Choices for PopOutreachItem.Status.</summary>
public enum OutreachStatus { ToContact = 1, Contacted = 2, Booked = 3, Declined = 4, Unreachable = 5 }

/// <summary>A screening, follow-up or vaccine programme: who it is for and how often.</summary>
public sealed class PopProgramme
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public ProgrammeKind Kind { get; set; } = ProgrammeKind.Screening;
    /// <summary>Female, Male or null for everyone.</summary>
    public string? Sex { get; set; }
    /// <summary>Youngest age.</summary>
    public int MinAge { get; set; }
    /// <summary>Oldest age.</summary>
    public int MaxAge { get; set; } = 120;
    /// <summary>Months between checks.</summary>
    public int IntervalMonths { get; set; } = 24;
    /// <summary>Words in a procedure, test or vaccine name that count as "done" (comma separated).</summary>
    public string DoneWords { get; set; } = "";
    /// <summary>Follow-up only: words in a procedure that start the clock (e.g. "polypectomy"). Empty = everyone in the age range.</summary>
    public string? AfterWords { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>A programme done elsewhere (e.g. a GP smear), recorded so the patient is not called again.</summary>
public sealed class PopDone
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Screening or recall programme.</summary>
    public string Programme { get; set; } = "";
    public DateOnly Day { get; set; }
    /// <summary>Where it was done.</summary>
    public string? Where { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A social need (housing, food, transport…) and what was done about it.</summary>
public sealed class PopNeed
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Need { get; set; } = "";
    public NeedStatus Status { get; set; } = NeedStatus.Open;
    /// <summary>Service the patient was referred to.</summary>
    public string? ReferredTo { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>A list of patients to contact for a programme.</summary>
public sealed class PopOutreachList
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>Screening or recall programme.</summary>
    public string? Programme { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<PopOutreachItem> Items { get; set; } = [];
}

/// <summary>One patient on an outreach list and what happened.</summary>
public sealed class PopOutreachItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ListId { get; set; }
    public Guid PatientId { get; set; }
    public string? Reason { get; set; }
    public OutreachStatus Status { get; set; } = OutreachStatus.ToContact;
    public int Attempts { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Population health module and how they are stored (keys, lengths, indexes).</summary>
public sealed class PopDbContext(DbContextOptions<PopDbContext> options) : DbContext(options)
{
    public const string Schema = "pop";
    public DbSet<PopProgramme> Programmes => Set<PopProgramme>();
    public DbSet<PopDone> Done => Set<PopDone>();
    public DbSet<PopNeed> Needs => Set<PopNeed>();
    public DbSet<PopOutreachList> Lists => Set<PopOutreachList>();
    public DbSet<PopOutreachItem> Items => Set<PopOutreachItem>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => PerfDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<PopProgramme>(e =>
        {
            e.ToTable("Programmes"); e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Sex).HasMaxLength(10); e.Property(x => x.DoneWords).HasMaxLength(300);
            e.Property(x => x.AfterWords).HasMaxLength(300); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<PopDone>(e =>
        {
            e.ToTable("Done"); e.HasIndex(x => new { x.PatientId, x.Programme }); e.Property(x => x.Programme).HasMaxLength(20); e.Property(x => x.Where).HasMaxLength(100); e.Property(x => x.By).HasMaxLength(100);
        });
        b.Entity<PopNeed>(e =>
        {
            e.ToTable("Needs"); e.HasIndex(x => new { x.PatientId, x.Status }); e.Property(x => x.Need).HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.ReferredTo).HasMaxLength(150); e.Property(x => x.Notes).HasMaxLength(500); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<PopOutreachList>(e =>
        {
            e.ToTable("Lists"); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Programme).HasMaxLength(20); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ListId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<PopOutreachItem>(e =>
        {
            e.ToTable("Items"); e.HasIndex(x => new { x.ListId, x.PatientId }).IsUnique(); e.HasIndex(x => x.PatientId); e.Property(x => x.Reason).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Notes).HasMaxLength(500); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
    }
}

/// <summary>Lets the dotnet ef tool create PopDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class PopDbContextFactory : IDesignTimeDbContextFactory<PopDbContext> { public PopDbContext CreateDbContext(string[] args) => new(PerfDb.Design<PopDbContext>(PopDbContext.Schema)); }
