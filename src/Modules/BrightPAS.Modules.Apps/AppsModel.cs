using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Apps;

// Apps and devices (0.73.0, ADR 0090): the staff app (secure messages, on-call paging), the patient kiosk (check-in, wayfinding,
// interpreter bookings) and nurse call with real-time locations and wearables. Each is its own licence and schema.
// BrightPAS suggests; clinicians decide.

/// <summary>The Staff app module. Secure staff messages, on-call rotas and paging with acknowledgement and escalation, on phones as an installable app.</summary>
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

/// <summary>The Patient kiosk module. Self check-in on a kiosk, directions to the clinic, and interpreter bookings.</summary>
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

/// <summary>The Nurse call, locations and wearables module. Nurse call events and response times, where tagged staff, patients and equipment are, and wearable readings with warning signs.</summary>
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
/// <summary>A message thread between staff.</summary>
public sealed class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Subject { get; set; } = "";
    public Guid? PatientId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    /// <summary>When the last message was sent.</summary>
    public DateTimeOffset LastAt { get; set; }
    public List<ConversationMember> Members { get; set; } = [];
}

/// <summary>A person in a staff conversation.</summary>
public sealed class ConversationMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; }
    public string UserName { get; set; } = "";
    /// <summary>When they last read it.</summary>
    public DateTimeOffset? LastReadAt { get; set; }
}

/// <summary>One message in a staff conversation.</summary>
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
    /// <summary>Team on call.</summary>
    public string Team { get; set; } = "";
    public DateOnly Date { get; set; }
    public string UserName { get; set; } = "";
    /// <summary>Second person to call.</summary>
    public string? Backup { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Choices for Page.Priority and PageInput.Priority.</summary>
public enum PagePriority { Routine = 1, Urgent = 2, Emergency = 3 }
/// <summary>Choices for Page.Status.</summary>
public enum PageStatus { Sent = 1, Acknowledged = 2, Escalated = 3, Cancelled = 4 }

/// <summary>A page sent to a person or on-call team.</summary>
public sealed class Page
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Team paged.</summary>
    public string Team { get; set; } = "";
    public string To { get; set; } = "";
    public PagePriority Priority { get; set; }
    public string Message { get; set; } = "";
    public Guid? PatientId { get; set; }
    /// <summary>Number to ring.</summary>
    public string? CallBack { get; set; }
    public PageStatus Status { get; set; } = PageStatus.Sent;
    public DateTimeOffset SentAt { get; set; }
    public string SentBy { get; set; } = "";
    /// <summary>When it was accepted.</summary>
    public DateTimeOffset? AckAt { get; set; }
    /// <summary>User who accepted it.</summary>
    public string? AckBy { get; set; }
    /// <summary>Who was paged next.</summary>
    public string? EscalatedTo { get; set; }
    public DateTimeOffset? EscalatedAt { get; set; }
}

/// <summary>Database tables of the Staff app module and how they are stored (keys, lengths, indexes).</summary>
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
    /// <summary>How to get there.</summary>
    public string Directions { get; set; } = "";
    public string? Match { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>A patient's check-in at a kiosk.</summary>
public sealed class CheckIn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateTimeOffset At { get; set; }
    /// <summary>Name of the kiosk.</summary>
    public string Kiosk { get; set; } = "";
    /// <summary>What was checked in (e.g. "Orthopaedic clinic 10:30"), or why not.</summary>
    public string Detail { get; set; } = "";
    /// <summary>True when the appointment was marked as arrived.</summary>
    public bool Arrived { get; set; }
    /// <summary>Where the patient was told to go.</summary>
    public string? PlaceName { get; set; }
}

/// <summary>Choices for InterpreterBooking.Status and InterpreterInput.Status.</summary>
public enum InterpreterStatus { Requested = 1, Booked = 2, Done = 3, Cancelled = 4 }

/// <summary>An interpreter booked for a patient.</summary>
public sealed class InterpreterBooking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Language.</summary>
    public string Language { get; set; } = "";
    public DateTimeOffset NeededAt { get; set; }
    public int Minutes { get; set; }
    /// <summary>What it is for.</summary>
    public string For { get; set; } = "";
    /// <summary>True in person, false by phone or video.</summary>
    public bool InPerson { get; set; }
    public InterpreterStatus Status { get; set; } = InterpreterStatus.Requested;
    /// <summary>Name of the interpreter.</summary>
    public string? Interpreter { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Database tables of the Patient kiosk module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for NurseCall.Kind and CallInput.Kind.</summary>
public enum CallKind { Call = 1, Bathroom = 2, StaffAssist = 3, Emergency = 4 }

/// <summary>A nurse call from a bed, and when it was answered.</summary>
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

/// <summary>Choices for Tag.Kind and TagInput.Kind.</summary>
public enum TagKind { Staff = 1, Patient = 2, Equipment = 3 }

/// <summary>A tracking tag on equipment or a person.</summary>
public sealed class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public TagKind Kind { get; set; }
    public string Label { get; set; } = "";
    public Guid? PatientId { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Area where it was last seen.</summary>
    public string? Zone { get; set; }
    public DateTimeOffset? SeenAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Where a tracked tag was last seen.</summary>
public sealed class Sighting
{
    public long Id { get; set; }
    public Guid TagId { get; set; }
    /// <summary>Area of the building.</summary>
    public string Zone { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

/// <summary>A measurement sent by a connected device.</summary>
public sealed class Reading
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Kind { get; set; } = "";
    public decimal Value { get; set; }
    public DateTimeOffset At { get; set; }
    /// <summary>Device name.</summary>
    public string? Device { get; set; }
    /// <summary>Set when the reading is outside its limits.</summary>
    public string? Warning { get; set; }
}

/// <summary>Database tables of the Nurse call, locations and wearables module and how they are stored (keys, lengths, indexes).</summary>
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

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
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

/// <summary>Lets the dotnet ef tool create SappDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class SappDbContextFactory : IDesignTimeDbContextFactory<SappDbContext> { public SappDbContext CreateDbContext(string[] args) => new(AppsDb.Design<SappDbContext>(SappDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create KioskDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class KioskDbContextFactory : IDesignTimeDbContextFactory<KioskDbContext> { public KioskDbContext CreateDbContext(string[] args) => new(AppsDb.Design<KioskDbContext>(KioskDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create NcallDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class NcallDbContextFactory : IDesignTimeDbContextFactory<NcallDbContext> { public NcallDbContext CreateDbContext(string[] args) => new(AppsDb.Design<NcallDbContext>(NcallDbContext.Schema)); }
