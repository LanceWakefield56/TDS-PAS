using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Orders;

/// <summary>
/// Orders and decision support (0.69.0, ADR 0086): one place to order tests, imaging, medicines and care (sent on to the laboratory,
/// radiology and pharmacy modules when licensed), order sets, care pathways with variance, and scored assessments for VTE, falls, sepsis
/// and readmission risk that raise alerts. BrightPAS suggests; clinicians decide.
/// </summary>
public sealed class OrdersModule : IPasModule
{
    public const string Id = "orders";
    public ModuleManifest Manifest { get; } = new(Id, "Orders and decision support", typeof(OrdersModule).Assembly.GetName().Version ?? new Version(0, 0),
        OrdDbContext.Schema, [], "Order entry, order sets, care pathways, and VTE, falls, sepsis and readmission alerts.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<OrdDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, OrdDbContext.Schema));
        services.AddScoped<OrderService>();
        services.AddScoped<DecisionService>();
    }
}

public enum OrderKind { Lab = 1, Imaging = 2, Medicine = 3, Nursing = 4, Referral = 5, Diet = 6, Other = 7 }
public enum OrderPriority { Routine = 1, Urgent = 2, Stat = 3 }
public enum OrderStatus { Requested = 1, Sent = 2, Done = 3, Cancelled = 4 }
public enum PathwayStatus { Active = 1, Completed = 2, Stopped = 3 }
public enum AssessmentKind { Vte = 1, Falls = 2, Sepsis = 3, Readmission = 4 }
public enum RiskLevel { Low = 1, Medium = 2, High = 3 }

/// <summary>A named group of orders chosen together, e.g. "Colonoscopy pre-assessment".</summary>
public sealed class OrdSet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? Specialty { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public List<OrdSetItem> Items { get; set; } = [];
}

public sealed class OrdSetItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SetId { get; set; }
    public OrderKind Kind { get; set; }
    /// <summary>Catalogue code in the receiving module (LIS test, RIS exam, pharmacy item); empty for care orders.</summary>
    public string? Code { get; set; }
    public required string Text { get; set; }
    public string? Detail { get; set; }
    /// <summary>Ticked when the set is opened (staff can untick).</summary>
    public bool Selected { get; set; } = true;
    public int Sort { get; set; }
}

/// <summary>One order for a patient.</summary>
public sealed class OrdOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>OR000001…</summary>
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public OrderKind Kind { get; set; }
    public string? Code { get; set; }
    public required string Text { get; set; }
    public string? Detail { get; set; }
    public OrderPriority Priority { get; set; } = OrderPriority.Routine;
    public OrderStatus Status { get; set; } = OrderStatus.Requested;
    public Guid? SetId { get; set; }
    public DateTimeOffset OrderedAt { get; set; }
    public string OrderedBy { get; set; } = "";
    /// <summary>Where it went (lis, radiology, pharmacy) and that module's number.</summary>
    public string? SentTo { get; set; }
    public Guid? SentId { get; set; }
    public string? SentNumber { get; set; }
    public string? SendNote { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
}

/// <summary>A care pathway: steps by day, e.g. "Day surgery hip arthroscopy" day 0 mobilise, day 1 phone call.</summary>
public sealed class OrdPathway
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public List<OrdPathwayStep> Steps { get; set; } = [];
}

public sealed class OrdPathwayStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PathwayId { get; set; }
    /// <summary>Day from the start (0 = start day).</summary>
    public int Day { get; set; }
    public required string Text { get; set; }
    public int Sort { get; set; }
}

/// <summary>A patient on a pathway.</summary>
public sealed class OrdPatientPathway
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid PathwayId { get; set; }
    public DateOnly StartedOn { get; set; }
    public PathwayStatus Status { get; set; } = PathwayStatus.Active;
    public DateTimeOffset StartedAt { get; set; }
    public string StartedBy { get; set; } = "";
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
    public List<OrdStepRecord> Records { get; set; } = [];
}

/// <summary>A step done, or not done as planned (a variance, with the reason).</summary>
public sealed class OrdStepRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientPathwayId { get; set; }
    public Guid StepId { get; set; }
    public bool Variance { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

/// <summary>A scored risk assessment (VTE, falls, sepsis screen, readmission).</summary>
public sealed class OrdAssessment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public AssessmentKind Kind { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
    /// <summary>The answers as JSON (question key → value).</summary>
    public string Answers { get; set; } = "{}";
    public int Score { get; set; }
    public RiskLevel Level { get; set; }
    public string Advice { get; set; } = "";
}

/// <summary>A decision-support alert for a patient, until a clinician acknowledges it.</summary>
public sealed class OrdAlert
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public AssessmentKind Kind { get; set; }
    public RiskLevel Level { get; set; }
    public required string Message { get; set; }
    public Guid? AssessmentId { get; set; }
    public DateTimeOffset RaisedAt { get; set; }
    public DateTimeOffset? AckAt { get; set; }
    public string? AckBy { get; set; }
    public string? AckNote { get; set; }
}

public sealed class OrdSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Raise alerts from high-risk assessments (and amber sepsis screens).</summary>
    public bool AlertsOn { get; set; } = true;
    /// <summary>How long an assessment counts as current for the "due" list.</summary>
    public int AssessmentHours { get; set; } = 24;
    /// <summary>Send lab, imaging and medicine orders on to the LIS, radiology and pharmacy modules when they are licensed.</summary>
    public bool SendToModules { get; set; } = true;
    public int NextNumber { get; set; } = 1;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class OrdDbContext(DbContextOptions<OrdDbContext> options) : DbContext(options)
{
    public const string Schema = "ord";
    public DbSet<OrdSet> Sets => Set<OrdSet>();
    public DbSet<OrdSetItem> SetItems => Set<OrdSetItem>();
    public DbSet<OrdOrder> Orders => Set<OrdOrder>();
    public DbSet<OrdPathway> Pathways => Set<OrdPathway>();
    public DbSet<OrdPathwayStep> PathwaySteps => Set<OrdPathwayStep>();
    public DbSet<OrdPatientPathway> PatientPathways => Set<OrdPatientPathway>();
    public DbSet<OrdStepRecord> StepRecords => Set<OrdStepRecord>();
    public DbSet<OrdAssessment> Assessments => Set<OrdAssessment>();
    public DbSet<OrdAlert> Alerts => Set<OrdAlert>();
    public DbSet<OrdSettings> Settings => Set<OrdSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<OrdSet>(e =>
        {
            e.ToTable("Sets"); e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Description).HasMaxLength(500); e.Property(x => x.Specialty).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.SetId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OrdSetItem>(e =>
        {
            e.ToTable("SetItems"); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Code).HasMaxLength(30); e.Property(x => x.Text).HasMaxLength(200); e.Property(x => x.Detail).HasMaxLength(500);
        });
        b.Entity<OrdOrder>(e =>
        {
            e.ToTable("Orders"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.PatientId, x.OrderedAt }); e.HasIndex(x => x.Status);
            e.Property(x => x.Number).HasMaxLength(12); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.Text).HasMaxLength(200); e.Property(x => x.Detail).HasMaxLength(500); e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.OrderedBy).HasMaxLength(100); e.Property(x => x.SentTo).HasMaxLength(20);
            e.Property(x => x.SentNumber).HasMaxLength(20); e.Property(x => x.SendNote).HasMaxLength(300); e.Property(x => x.EndedBy).HasMaxLength(100); e.Property(x => x.EndReason).HasMaxLength(300);
        });
        b.Entity<OrdPathway>(e =>
        {
            e.ToTable("Pathways"); e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Description).HasMaxLength(500); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.PathwayId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OrdPathwayStep>(e => { e.ToTable("PathwaySteps"); e.Property(x => x.Text).HasMaxLength(200); });
        b.Entity<OrdPatientPathway>(e =>
        {
            e.ToTable("PatientPathways"); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.Status);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.StartedBy).HasMaxLength(100);
            e.Property(x => x.EndedBy).HasMaxLength(100); e.Property(x => x.EndReason).HasMaxLength(300);
            e.HasOne<OrdPathway>().WithMany().HasForeignKey(x => x.PathwayId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Records).WithOne().HasForeignKey(x => x.PatientPathwayId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OrdStepRecord>(e =>
        {
            e.ToTable("StepRecords"); e.HasIndex(x => new { x.PatientPathwayId, x.StepId }).IsUnique();
            e.Property(x => x.Note).HasMaxLength(500); e.Property(x => x.By).HasMaxLength(100);
            e.HasOne<OrdPathwayStep>().WithMany().HasForeignKey(x => x.StepId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<OrdAssessment>(e =>
        {
            e.ToTable("Assessments"); e.HasIndex(x => new { x.PatientId, x.Kind, x.At });
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Level).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Answers).HasMaxLength(4000); e.Property(x => x.Advice).HasMaxLength(1000);
        });
        b.Entity<OrdAlert>(e =>
        {
            e.ToTable("Alerts"); e.HasIndex(x => new { x.PatientId, x.AckAt }); e.HasIndex(x => x.RaisedAt);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Level).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.Message).HasMaxLength(500); e.Property(x => x.AckBy).HasMaxLength(100); e.Property(x => x.AckNote).HasMaxLength(300);
        });
        b.Entity<OrdSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.UpdatedBy).HasMaxLength(100); e.HasData(new OrdSettings { Id = 1 }); });
    }
}

public sealed class OrdDbContextFactory : IDesignTimeDbContextFactory<OrdDbContext>
{
    public OrdDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<OrdDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", OrdDbContext.Schema)).Options);
}
