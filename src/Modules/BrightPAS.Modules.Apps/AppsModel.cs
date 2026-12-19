using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Apps;

// Apps and devices (0.73.0, ADR 0090): the staff app (secure messages, on-call paging), the patient kiosk (check-in, wayfinding,
// interpreter bookings) and nurse call with real-time locations and wearables. Each is its own licence and schema.
// BrightPAS suggests; clinicians decide.

public sealed class StaffAppModule : IPasModule
{
    public const string Id = "staffapp";
    public ModuleManifest Manifest { get; } = new(Id, "Staff app", typeof(StaffAppModule).Assembly.GetName().Version ?? new Version(0, 0), SappDbContext.Schema, [],
        "Secure staff messages, on-call rotas and paging with acknowledgement and escalation, on phones as an installable app.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<SappDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, SappDbContext.Schema));
        services.AddScoped<StaffAppService>();
    }
}

public sealed class KioskModule : IPasModule
{
    public const string Id = "kiosk";
    public ModuleManifest Manifest { get; } = new(Id, "Patient kiosk", typeof(KioskModule).Assembly.GetName().Version ?? new Version(0, 0), KioskDbContext.Schema, [],
        "Self check-in on a kiosk, directions to the clinic, and interpreter bookings.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<KioskDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, KioskDbContext.Schema));
        services.AddScoped<KioskService>();
    }
}

public sealed class NurseCallModule : IPasModule
{
    public const string Id = "nursecall";
    public ModuleManifest Manifest { get; } = new(Id, "Nurse call, locations and wearables", typeof(NurseCallModule).Assembly.GetName().Version ?? new Version(0, 0), NcallDbContext.Schema, [],
        "Nurse call events and response times, where tagged staff, patients and equipment are, and wearable readings with warning signs.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<NcallDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, NcallDbContext.Schema));
        services.AddScoped<NurseCallService>();
    }
}

// ---------------- Staff app ----------------
public sealed class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Subject { get; set; } = "";
    public Guid? PatientId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset LastAt { get; set; }
    public List<ConversationMember> Members { get; set; } = [];
}

public sealed class ConversationMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; }
    public string UserName { get; set; } = "";
    public DateTimeOffset? LastReadAt { get; set; }
}

public sealed class StaffMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
    public string Text { get; set; } = "";
}

/// <summary>Who is on call for a team on a date (with a backup for escalation).</summary>
public sealed class OnCall
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Team { get; set; } = "";
    public DateOnly Date { get; set; }
    public string UserName { get; set; } = "";
    public string? Backup { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public enum PagePriority { Routine = 1, Urgent = 2, Emergency = 3 }
public enum PageStatus { Sent = 1, Acknowledged = 2, Escalated = 3, Cancelled = 4 }

public sealed class Page
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Team { get; set; } = "";
    public string To { get; set; } = "";
    public PagePriority Priority { get; set; }
    public string Message { get; set; } = "";
    public Guid? PatientId { get; set; }
    public string? CallBack { get; set; }
    public PageStatus Status { get; set; } = PageStatus.Sent;
    public DateTimeOffset SentAt { get; set; }
    public string SentBy { get; set; } = "";
    public DateTimeOffset? AckAt { get; set; }
    public string? AckBy { get; set; }
    public string? EscalatedTo { get; set; }
    public DateTimeOffset? EscalatedAt { get; set; }
}

public sealed class SappDbContext(DbContextOptions<SappDbContext> options) : DbContext(options)
{
    public const string Schema = "sapp";
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> Members => Set<ConversationMember>();
    public DbSet<StaffMessage> Messages => Set<StaffMessage>();
    public DbSet<OnCall> OnCall => Set<OnCall>();
    public DbSet<Page> Pages => Set<Page>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AppsDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Conversation>(e =>
        {
            e.ToTable("Conversations"); e.HasIndex(x => x.LastAt); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Subject).HasMaxLength(200); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasMany(x => x.Members).WithOne().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ConversationMember>(e => { e.ToTable("Members"); e.HasIndex(x => new { x.ConversationId, x.UserName }).IsUnique(); e.HasIndex(x => x.UserName); e.Property(x => x.UserName).HasMaxLength(100); });
        b.Entity<StaffMessage>(e =>
        {
            e.ToTable("Messages"); e.HasIndex(x => new { x.ConversationId, x.At }); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Text).HasMaxLength(2000);
            e.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OnCall>(e =>
        {
            e.ToTable("OnCall"); e.HasIndex(x => new { x.Team, x.Date }).IsUnique(); e.HasIndex(x => x.Date);
            e.Property(x => x.Team).HasMaxLength(60); e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.Backup).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<Page>(e =>
        {
            e.ToTable("Pages"); e.HasIndex(x => new { x.To, x.Status }); e.HasIndex(x => new { x.Status, x.SentAt }); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Team).HasMaxLength(60); e.Property(x => x.To).HasMaxLength(100); e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(14); e.Property(x => x.Message).HasMaxLength(500); e.Property(x => x.CallBack).HasMaxLength(40);
            e.Property(x => x.SentBy).HasMaxLength(100); e.Property(x => x.AckBy).HasMaxLength(100); e.Property(x => x.EscalatedTo).HasMaxLength(100);
        });
    }
}

// ---------------- Kiosk ----------------
/// <summary>A place patients can be sent to, with plain directions; Match is part of a clinic name that sends people here.</summary>
public sealed class Place
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Directions { get; set; } = "";
    public string? Match { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class CheckIn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateTimeOffset At { get; set; }
    public string Kiosk { get; set; } = "";
    /// <summary>What was checked in (e.g. "Orthopaedic clinic 10:30"), or why not.</summary>
    public string Detail { get; set; } = "";
    public bool Arrived { get; set; }
    public string? PlaceName { get; set; }
}

public enum InterpreterStatus { Requested = 1, Booked = 2, Done = 3, Cancelled = 4 }

public sealed class InterpreterBooking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Language { get; set; } = "";
    public DateTimeOffset NeededAt { get; set; }
    public int Minutes { get; set; }
    public string For { get; set; } = "";
    public bool InPerson { get; set; }
    public InterpreterStatus Status { get; set; } = InterpreterStatus.Requested;
    public string? Interpreter { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class KioskDbContext(DbContextOptions<KioskDbContext> options) : DbContext(options)
{
    public const string Schema = "kiosk";
    public DbSet<Place> Places => Set<Place>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<InterpreterBooking> Interpreters => Set<InterpreterBooking>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AppsDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Place>(e =>
        {
            e.ToTable("Places"); e.HasIndex(x => x.Name).IsUnique(); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Directions).HasMaxLength(500);
            e.Property(x => x.Match).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<CheckIn>(e =>
        {
            e.ToTable("CheckIns"); e.HasIndex(x => x.At); e.HasIndex(x => new { x.PatientId, x.At }); e.Property(x => x.Kiosk).HasMaxLength(100);
            e.Property(x => x.Detail).HasMaxLength(300); e.Property(x => x.PlaceName).HasMaxLength(100);
        });
        b.Entity<InterpreterBooking>(e =>
        {
            e.ToTable("Interpreters"); e.HasIndex(x => new { x.Status, x.NeededAt }); e.HasIndex(x => x.PatientId); e.Property(x => x.Language).HasMaxLength(60);
            e.Property(x => x.For).HasMaxLength(200); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Interpreter).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
    }
}

// ---------------- Nurse call, locations, wearables ----------------
public enum CallKind { Call = 1, Bathroom = 2, StaffAssist = 3, Emergency = 4 }

public sealed class NurseCall
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Location { get; set; } = "";
    public CallKind Kind { get; set; }
    public DateTimeOffset RaisedAt { get; set; }
    public DateTimeOffset? AnsweredAt { get; set; }
    public string? AnsweredBy { get; set; }
    public string Source { get; set; } = "";
}

public enum TagKind { Staff = 1, Patient = 2, Equipment = 3 }

public sealed class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public TagKind Kind { get; set; }
    public string Label { get; set; } = "";
    public Guid? PatientId { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Zone { get; set; }
    public DateTimeOffset? SeenAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class Sighting
{
    public long Id { get; set; }
    public Guid TagId { get; set; }
    public string Zone { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

public sealed class Reading
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Kind { get; set; } = "";
    public decimal Value { get; set; }
    public DateTimeOffset At { get; set; }
    public string? Device { get; set; }
    public string? Warning { get; set; }
}

public sealed class NcallDbContext(DbContextOptions<NcallDbContext> options) : DbContext(options)
{
    public const string Schema = "ncall";
    public DbSet<NurseCall> Calls => Set<NurseCall>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Sighting> Sightings => Set<Sighting>();
    public DbSet<Reading> Readings => Set<Reading>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AppsDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<NurseCall>(e =>
        {
            e.ToTable("Calls"); e.HasIndex(x => x.RaisedAt); e.HasIndex(x => x.AnsweredAt); e.Property(x => x.Location).HasMaxLength(60);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(14); e.Property(x => x.AnsweredBy).HasMaxLength(100); e.Property(x => x.Source).HasMaxLength(20);
        });
        b.Entity<Tag>(e =>
        {
            e.ToTable("Tags"); e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => x.PatientId); e.Property(x => x.Code).HasMaxLength(40); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Label).HasMaxLength(100); e.Property(x => x.Zone).HasMaxLength(60); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<Sighting>(e =>
        {
            e.ToTable("Sightings"); e.HasIndex(x => new { x.TagId, x.At }); e.HasIndex(x => x.At); e.Property(x => x.Zone).HasMaxLength(60);
            e.HasOne<Tag>().WithMany().HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Reading>(e =>
        {
            e.ToTable("Readings"); e.HasIndex(x => new { x.PatientId, x.At }); e.HasIndex(x => x.At); e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.Value).HasPrecision(6, 1);
            e.Property(x => x.Device).HasMaxLength(60); e.Property(x => x.Warning).HasMaxLength(200);
        });
    }
}

internal static class AppsDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

public sealed class SappDbContextFactory : IDesignTimeDbContextFactory<SappDbContext> { public SappDbContext CreateDbContext(string[] args) => new(AppsDb.Design<SappDbContext>(SappDbContext.Schema)); }
public sealed class KioskDbContextFactory : IDesignTimeDbContextFactory<KioskDbContext> { public KioskDbContext CreateDbContext(string[] args) => new(AppsDb.Design<KioskDbContext>(KioskDbContext.Schema)); }
public sealed class NcallDbContextFactory : IDesignTimeDbContextFactory<NcallDbContext> { public NcallDbContext CreateDbContext(string[] args) => new(AppsDb.Design<NcallDbContext>(NcallDbContext.Schema)); }
