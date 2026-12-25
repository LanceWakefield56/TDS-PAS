using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Outpatients;

/// <summary>
/// Outpatients and telehealth (0.56.0, ADR 0073). Clinics (specialty, clinician, place, usual visit type), clinic sessions on a date with
/// slot lengths, appointments in person, by video or by phone, arrival and seen times, outcomes (discharge, follow-up in N weeks, waiting
/// list, bed request, referred on), did-not-attend and cancellations, follow-ups that are due, and clinic figures. Video visits use the
/// organisation's own video service through a link template (no video is carried by BrightPAS).
/// </summary>
public sealed class OutpatientsModule : IPasModule
{
    public const string Id = "outpatients";
    public ModuleManifest Manifest { get; } = new(Id, "Outpatients and telehealth", typeof(OutpatientsModule).Assembly.GetName().Version ?? new Version(0, 0),
        OpdDbContext.Schema, [], "Clinics and sessions, appointments in person, by video or phone, arrivals, outcomes, follow-ups due, did-not-attend and clinic figures.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<OpdDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, OpdDbContext.Schema));
        services.AddScoped<OutpatientService>();
    }
}

/// <summary>Choices for ClinicInput.DefaultMode, BookInput.Mode, Clinic.DefaultMode and others.</summary>
public enum VisitMode { InPerson = 1, Video = 2, Phone = 3 }
/// <summary>Choices for BookInput.Kind and Appointment.Kind.</summary>
public enum VisitKind { New = 1, FollowUp = 2, Procedure = 3 }
/// <summary>Choices for ClinicSession.Status.</summary>
public enum SessionStatus { Open = 1, Cancelled = 2 }

/// <summary>Booked → Arrived (in person) → InConsult → Completed; or DidNotAttend / Cancelled.</summary>
public enum AppointmentStatus { Booked = 1, Arrived = 2, InConsult = 3, Completed = 4, DidNotAttend = 5, Cancelled = 6 }

/// <summary>Choices for OutcomeInput.Outcome and Appointment.Outcome.</summary>
public enum VisitOutcome { Discharged = 1, FollowUp = 2, AddedToWaitingList = 3, AdmissionRequested = 4, ReferredOn = 5 }

/// <summary>An outpatient clinic.</summary>
public sealed class Clinic
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Specialty { get; set; }
    public string? Clinician { get; set; }
    public string? Location { get; set; }
    public Guid? SiteId { get; set; }
    public VisitMode DefaultMode { get; set; } = VisitMode.InPerson;
    public int NewMinutes { get; set; } = 30;
    public int FollowUpMinutes { get; set; } = 15;
    public bool IsActive { get; set; } = true;
}

/// <summary>One clinic on one day.</summary>
public sealed class ClinicSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClinicId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public string? Clinician { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.Open;
    public string? CancelReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

/// <summary>An outpatient appointment.</summary>
public sealed class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid SessionId { get; set; }
    public Guid ClinicId { get; set; }
    public Guid PatientId { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public int Minutes { get; set; }
    public VisitKind Kind { get; set; }
    /// <summary>In person, video or phone.</summary>
    public VisitMode Mode { get; set; }
    public string? Reason { get; set; }
    /// <summary>Random room name for a video visit (put into the organisation's video link template).</summary>
    public string? VideoRoom { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Booked;
    public DateTimeOffset? ArrivedAt { get; set; }
    public DateTimeOffset? SeenAt { get; set; }
    public string? SeenBy { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? CompletedBy { get; set; }
    public VisitOutcome? Outcome { get; set; }
    /// <summary>Weeks until the next visit.</summary>
    public int? FollowUpWeeks { get; set; }
    /// <summary>Note about the outcome.</summary>
    public string? OutcomeNote { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Settings and next number for outpatients (one row).</summary>
public sealed class OpdSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>The organisation's video service link with {room} where the room name goes, e.g. https://video.example.org/{room}. Empty = video visits can be booked but no link is shown.</summary>
    public string? VideoUrlTemplate { get; set; }
    /// <summary>Follow-ups due within this many days are listed (overdue ones always are).</summary>
    public int FollowUpLookAheadDays { get; set; } = 28;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Outpatients and telehealth module and how they are stored (keys, lengths, indexes).</summary>
public sealed class OpdDbContext(DbContextOptions<OpdDbContext> options) : DbContext(options)
{
    public const string Schema = "opd";
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicSession> Sessions => Set<ClinicSession>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<OpdSettings> Settings => Set<OpdSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Clinic>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Specialty).HasMaxLength(100);
            e.Property(x => x.Clinician).HasMaxLength(150);
            e.Property(x => x.Location).HasMaxLength(100);
            e.HasIndex(x => x.SiteId);
            e.Property(x => x.DefaultMode).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<ClinicSession>(e =>
        {
            e.HasIndex(x => new { x.ClinicId, x.Date });
            e.HasIndex(x => x.Date);
            e.HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Clinician).HasMaxLength(150);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<Appointment>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.SessionId);
            e.HasIndex(x => x.ClinicId);
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.StartsAt);
            e.HasIndex(x => new { x.Status, x.CompletedAt });
            e.HasOne<ClinicSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Reason).HasMaxLength(300);
            e.Property(x => x.VideoRoom).HasMaxLength(64);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.SeenBy).HasMaxLength(100);
            e.Property(x => x.CompletedBy).HasMaxLength(100);
            e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.OutcomeNote).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<OpdSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.VideoUrlTemplate).HasMaxLength(300);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new OpdSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create OpdDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class OpdDbContextFactory : IDesignTimeDbContextFactory<OpdDbContext>
{
    public OpdDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<OpdDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", OpdDbContext.Schema)).Options);
}
