using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Radiology;

/// <summary>
/// Radiology information system (0.58.0, ADR 0075). Imaging rooms by modality, an examination list (modality, body part, minutes,
/// contrast), orders from wards, clinics, ED and outside referrers, radiologist vetting (protocol or reject), booking into a room,
/// arrival, examination done (radiographer, dose, contrast, pregnancy check for ionising examinations), report (findings, conclusion,
/// critical result told to someone), addenda, reporting worklist with turnaround targets, and figures. When the imaging (PACS) module is
/// licensed, booking an order makes the matching imaging request so images file by accession number.
/// </summary>
public sealed class RadiologyModule : IPasModule
{
    public const string Id = "radiology";
    public ModuleManifest Manifest { get; } = new(Id, "Radiology (RIS)", typeof(RadiologyModule).Assembly.GetName().Version ?? new Version(0, 0),
        RisDbContext.Schema, [], "Imaging orders, vetting, room bookings, examinations with dose and pregnancy check, radiology reports, critical results and turnaround figures.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RisDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RisDbContext.Schema));
        services.AddScoped<RadiologyService>();
    }
}

public enum Priority { Routine = 1, Urgent = 2, Stat = 3 }
public enum OrderSource { Inpatient = 1, Outpatient = 2, Emergency = 3, Theatre = 4, External = 5 }

/// <summary>Requested → Vetted (radiologist) → Booked → Arrived → Performed → Reported; or Rejected (at vetting) / Cancelled.</summary>
public enum OrderStatus { Requested = 1, Vetted = 2, Booked = 3, Arrived = 4, Performed = 5, Reported = 6, Rejected = 7, Cancelled = 8 }

/// <summary>Pregnancy check before an ionising examination: not needed (not applicable), confirmed not pregnant, or pregnant/possibly pregnant with the radiologist's agreement.</summary>
public enum PregnancyCheck { NotNeeded = 0, NotPregnant = 1, PregnantAgreed = 2 }

public sealed class RisRoom
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Modality { get; set; }
    public Guid? SiteId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class RisExam
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Modality { get; set; }
    public string? BodyPart { get; set; }
    public int Minutes { get; set; } = 15;
    public bool UsesContrast { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class RisOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Accession number (RA000001…).</summary>
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public Guid ExamId { get; set; }
    public Priority Priority { get; set; } = Priority.Routine;
    public OrderSource Source { get; set; }
    public required string ClinicalQuestion { get; set; }
    public string? Referrer { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Requested;
    public DateTimeOffset RequestedAt { get; set; }
    public required string RequestedBy { get; set; }
    public DateTimeOffset? VettedAt { get; set; }
    public string? VettedBy { get; set; }
    public string? Protocol { get; set; }
    public string? RejectReason { get; set; }
    public Guid? RoomId { get; set; }
    public DateTimeOffset? BookedFor { get; set; }
    public int? Minutes { get; set; }
    public DateTimeOffset? ArrivedAt { get; set; }
    public DateTimeOffset? PerformedAt { get; set; }
    public string? PerformedBy { get; set; }
    public decimal? Dose { get; set; }
    public string? DoseUnit { get; set; }
    public bool ContrastGiven { get; set; }
    public PregnancyCheck Pregnancy { get; set; }
    public string? PerformNote { get; set; }
    public string? Findings { get; set; }
    public string? Conclusion { get; set; }
    public bool Critical { get; set; }
    public string? CriticalToldTo { get; set; }
    public DateTimeOffset? CriticalToldAt { get; set; }
    public DateTimeOffset? ReportedAt { get; set; }
    public string? ReportedBy { get; set; }
    public string? Addenda { get; set; }
    public DateTimeOffset? AddendumAt { get; set; }
    public string? CancelReason { get; set; }
    /// <summary>The imaging (PACS) request made for this order, when that module is licensed.</summary>
    public string? ImagingAccession { get; set; }
}

public sealed class RisSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>A radiologist vets each order before it can be booked.</summary>
    public bool RequireVetting { get; set; } = true;
    /// <summary>Ask for a pregnancy check before ionising examinations for people of birth sex female aged 12–55.</summary>
    public bool RequirePregnancyCheck { get; set; } = true;
    public int RoutineReportHours { get; set; } = 48;
    public int UrgentReportHours { get; set; } = 4;
    public int StatReportHours { get; set; } = 1;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class RisDbContext(DbContextOptions<RisDbContext> options) : DbContext(options)
{
    public const string Schema = "ris";
    public DbSet<RisRoom> Rooms => Set<RisRoom>();
    public DbSet<RisExam> Exams => Set<RisExam>();
    public DbSet<RisOrder> Orders => Set<RisOrder>();
    public DbSet<RisSettings> Settings => Set<RisSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RisRoom>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Modality).HasMaxLength(4);
            e.HasIndex(x => x.SiteId);
        });
        b.Entity<RisExam>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Modality).HasMaxLength(4);
            e.Property(x => x.BodyPart).HasMaxLength(64);
        });
        b.Entity<RisOrder>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.ExamId);
            e.HasIndex(x => x.RoomId);
            e.HasIndex(x => new { x.Status, x.RequestedAt });
            e.HasIndex(x => x.BookedFor);
            e.HasOne<RisExam>().WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RisRoom>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Pregnancy).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ClinicalQuestion).HasMaxLength(1000);
            e.Property(x => x.Referrer).HasMaxLength(150);
            e.Property(x => x.RequestedBy).HasMaxLength(100);
            e.Property(x => x.VettedBy).HasMaxLength(100);
            e.Property(x => x.Protocol).HasMaxLength(500);
            e.Property(x => x.RejectReason).HasMaxLength(500);
            e.Property(x => x.PerformedBy).HasMaxLength(100);
            e.Property(x => x.Dose).HasPrecision(12, 2);
            e.Property(x => x.DoseUnit).HasMaxLength(20);
            e.Property(x => x.PerformNote).HasMaxLength(500);
            e.Property(x => x.Findings).HasMaxLength(8000);
            e.Property(x => x.Conclusion).HasMaxLength(2000);
            e.Property(x => x.CriticalToldTo).HasMaxLength(150);
            e.Property(x => x.ReportedBy).HasMaxLength(100);
            e.Property(x => x.Addenda).HasMaxLength(8000);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.Property(x => x.ImagingAccession).HasMaxLength(20);
        });
        b.Entity<RisSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new RisSettings { Id = 1 });
        });
    }
}

public sealed class RisDbContextFactory : IDesignTimeDbContextFactory<RisDbContext>
{
    public RisDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<RisDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", RisDbContext.Schema)).Options);
}
