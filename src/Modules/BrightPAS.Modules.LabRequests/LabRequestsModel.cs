using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.LabRequests;

// Blood tests and booking (0.80.0, ADR 0097): lab requests to outside labs (NZ request forms, tube labels, custom request sheets,
// electronic orders out, result copies, results released to the portal, standing orders), and booking (short-notice list, online self-booking).

/// <summary>The Lab requests module. Blood test requests to any laboratory: NZ request forms, barcoded tube labels, the lab's own request sheets, electronic orders, copies of results to GPs, results released to patients, and standing orders with recalls.</summary>
public sealed class LabRequestsModule : IPasModule
{
    public const string Id = "labrequests";
    public ModuleManifest Manifest { get; } = new(Id, "Lab requests", typeof(LabRequestsModule).Assembly.GetName().Version ?? new Version(0, 0), LreqDbContext.Schema, [],
        "Blood test requests to any laboratory: NZ request forms, barcoded tube labels, the lab's own request sheets, electronic orders, copies of results to GPs, results released to patients, and standing orders with recalls.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<LreqDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, LreqDbContext.Schema));
        services.AddScoped<LabRequestService>();
    }
}

/// <summary>The Online booking and short-notice list module. Patients and specialists' rooms book free clinic times online; a short-notice list fills cancelled times quickly.</summary>
public sealed class SelfBookModule : IPasModule
{
    public const string Id = "selfbook";
    public ModuleManifest Manifest { get; } = new(Id, "Online booking and short-notice list", typeof(SelfBookModule).Assembly.GetName().Version ?? new Version(0, 0), SbkDbContext.Schema, [],
        "Patients and specialists' rooms book free clinic times online; a short-notice list fills cancelled times quickly.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<SbkDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, SbkDbContext.Schema));
        services.AddScoped<SelfBookService>();
    }
}

// ------------------------------------------------------------------ lab requests
/// <summary>Choices for DestinationEdit.Kind and LabDestination.Kind.</summary>
public enum DestinationKind { Print = 1, Hl7File = 2, HealthLink = 3, OwnLab = 4 }
/// <summary>Choices for RequestInput.Priority and LabRequest.Priority.</summary>
public enum RequestPriority { Routine = 1, Urgent = 2 }
/// <summary>Choices for RequestInput.Funding and LabRequest.Funding.</summary>
public enum RequestFunding { Public = 1, Private = 2, Acc = 3, Insurer = 4, Overseas = 5 }
/// <summary>Choices for LabRequest.Status.</summary>
public enum RequestStatus { Ready = 1, Sent = 2, Resulted = 3, Cancelled = 4 }
/// <summary>Choices for ResultCopy.Status.</summary>
public enum CopyStatus { Waiting = 1, Sent = 2, Print = 3 }

/// <summary>A laboratory that requests are sent to, and how.</summary>
public sealed class LabDestination
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public DestinationKind Kind { get; set; } = DestinationKind.Print;
    /// <summary>Drop folder for HL7 files / the HealthLink outbox (a share on the network).</summary>
    public string? Folder { get; set; }
    /// <summary>Application name in the message.</summary>
    public string? ReceivingApp { get; set; }
    /// <summary>Facility name in the message.</summary>
    public string? ReceivingFacility { get; set; }
    /// <summary>Folder the laboratory's acknowledgements (HL7 ACK / ORR) come back to – the HealthLink inbox (0.90). Empty = no acknowledgements read.</summary>
    public string? AckFolder { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>What the laboratory said about an electronic order (0.90): accepted (AA/CA), rejected (AR/CR) or an error (AE/CE).</summary>
public enum AckStatus { None = 0, Accepted = 1, Rejected = 2, Error = 3 }

/// <summary>A laboratory's own request sheet, imported from a list of tick boxes (section, code, name, tube).</summary>
public sealed class RequestSheet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    /// <summary>The laboratory it belongs to.</summary>
    public Guid? DestinationId { get; set; }
    /// <summary>JSON list of SheetItem.</summary>
    public string ItemsJson { get; set; } = "[]";
    /// <summary>File it was imported from.</summary>
    public string? ImportedFrom { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Returned by LabRequestService.ParseSheet, LabRequestService.Clean and others.</summary>
public sealed record SheetItem(string Section, string Code, string Name, string Tube);
/// <summary>Returned by LabRequestService.Copies, and passed to LabRequestService.SendCopiesAsync.</summary>
public sealed record CopyTo(string Name, string? Hpi, string? Practice, string? Edi);

/// <summary>A request for blood or other tests.</summary>
public sealed class LabRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>RQ000001 – printed as a barcode on the form and tubes and sent as the placer order number.</summary>
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>The laboratory.</summary>
    public Guid? DestinationId { get; set; }
    /// <summary>The request sheet used.</summary>
    public Guid? SheetId { get; set; }
    /// <summary>JSON list of SheetItem (what was ticked).</summary>
    public string TestsJson { get; set; } = "[]";
    public RequestPriority Priority { get; set; } = RequestPriority.Routine;
    /// <summary>True when the patient must fast.</summary>
    public bool Fasting { get; set; }
    /// <summary>Who pays; see the values.</summary>
    public RequestFunding Funding { get; set; } = RequestFunding.Public;
    /// <summary>ACC claim number.</summary>
    public string? AccClaim { get; set; }
    /// <summary>Insurer's reference.</summary>
    public string? InsurerRef { get; set; }
    public string? ClinicalNotes { get; set; }
    /// <summary>Clinician who asked.</summary>
    public string RequesterName { get; set; } = "";
    /// <summary>Health practitioner index (CPN) of the requester.</summary>
    public string? RequesterHpi { get; set; }
    /// <summary>JSON list of CopyTo – who else gets the results.</summary>
    public string CopiesJson { get; set; } = "[]";
    public RequestStatus Status { get; set; } = RequestStatus.Ready;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    /// <summary>Name of the message file sent.</summary>
    public string? SentFile { get; set; }
    /// <summary>The standing order that made it.</summary>
    public Guid? StandingOrderId { get; set; }
    public string? CancelReason { get; set; }
    /// <summary>HL7 message control id of the last order sent (MSH-10) – the laboratory's acknowledgement names it (MSA-2).</summary>
    public string? ControlId { get; set; }
    /// <summary>The laboratory's answer; see the values.</summary>
    public AckStatus Ack { get; set; }
    /// <summary>When the laboratory answered.</summary>
    public DateTimeOffset? AckAt { get; set; }
    /// <summary>Text of the laboratory's answer.</summary>
    public string? AckText { get; set; }
}

/// <summary>Standing (repeat) order: a request made again every so many days, with a recall when it is due.</summary>
public sealed class StandingOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Title { get; set; }
    /// <summary>The tests to repeat (JSON).</summary>
    public string TestsJson { get; set; } = "[]";
    /// <summary>The laboratory.</summary>
    public Guid? DestinationId { get; set; }
    /// <summary>Days between requests.</summary>
    public int EveryDays { get; set; }
    /// <summary>How many more times; 0 = until the end date or stopped.</summary>
    public int Remaining { get; set; }
    public DateOnly NextDue { get; set; }
    /// <summary>Last date.</summary>
    public DateOnly? EndsOn { get; set; }
    public string? Reason { get; set; }
    /// <summary>Clinician who asked.</summary>
    public string RequesterName { get; set; } = "";
    /// <summary>The clinician's HPI number.</summary>
    public string? RequesterHpi { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    /// <summary>Date the last request was made.</summary>
    public DateOnly? LastMade { get; set; }
}

/// <summary>A copy of a result to be sent to another clinician.</summary>
public sealed class ResultCopy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The laboratory request.</summary>
    public Guid RequestId { get; set; }
    /// <summary>The laboratory report.</summary>
    public Guid ReportId { get; set; }
    /// <summary>Who receives the copy.</summary>
    public string ToName { get; set; } = "";
    /// <summary>Their HPI number.</summary>
    public string? ToHpi { get; set; }
    /// <summary>Their HealthLink address.</summary>
    public string? ToEdi { get; set; }
    public CopyStatus Status { get; set; } = CopyStatus.Waiting;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? FileName { get; set; }
}

/// <summary>A result a clinician has released for the patient to see in the portal.</summary>
public sealed class ResultRelease
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The laboratory report.</summary>
    public Guid ReportId { get; set; }
    public Guid PatientId { get; set; }
    public DateTimeOffset ReleasedAt { get; set; }
    public string ReleasedBy { get; set; } = "";
    /// <summary>A plain-language note for the patient.</summary>
    public string? Note { get; set; }
}

/// <summary>Settings and next number for laboratory requests (one row).</summary>
public sealed class LreqSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>Sending facility code in HL7 messages (e.g. the HealthLink EDI account).</summary>
    public string Facility { get; set; } = "BRIGHTPAS";
    /// <summary>Laboratory chosen first.</summary>
    public Guid? DefaultDestinationId { get; set; }
    /// <summary>Make standing-order requests this many days before they are due.</summary>
    public int MakeDaysAhead { get; set; } = 3;
    /// <summary>Folder (share) where result copies for GPs are written as HL7 files for HealthLink to deliver; empty = print them.</summary>
    public string? CopiesFolder { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Lab requests module and how they are stored (keys, lengths, indexes).</summary>
public sealed class LreqDbContext(DbContextOptions<LreqDbContext> options) : DbContext(options)
{
    public const string Schema = "lreq";
    public DbSet<LabDestination> Destinations => Set<LabDestination>();
    public DbSet<RequestSheet> Sheets => Set<RequestSheet>();
    public DbSet<LabRequest> Requests => Set<LabRequest>();
    public DbSet<StandingOrder> Standing => Set<StandingOrder>();
    public DbSet<ResultCopy> Copies => Set<ResultCopy>();
    public DbSet<ResultRelease> Releases => Set<ResultRelease>();
    public DbSet<LreqSettings> Settings => Set<LreqSettings>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => LabDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<LabDestination>(e =>
        {
            e.ToTable("Destinations"); e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Folder).HasMaxLength(400); e.Property(x => x.ReceivingApp).HasMaxLength(60); e.Property(x => x.ReceivingFacility).HasMaxLength(60); e.Property(x => x.AckFolder).HasMaxLength(400);
        });
        b.Entity<RequestSheet>(e => { e.ToTable("Sheets"); e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.ImportedFrom).HasMaxLength(200); e.Property(x => x.UpdatedBy).HasMaxLength(100); });
        b.Entity<LabRequest>(e =>
        {
            e.ToTable("Requests"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Funding).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.AccClaim).HasMaxLength(20); e.Property(x => x.InsurerRef).HasMaxLength(40);
            e.Property(x => x.ClinicalNotes).HasMaxLength(1000); e.Property(x => x.RequesterName).HasMaxLength(150); e.Property(x => x.RequesterHpi).HasMaxLength(10);
            e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.SentFile).HasMaxLength(200); e.Property(x => x.CancelReason).HasMaxLength(300);
            e.Property(x => x.ControlId).HasMaxLength(40); e.HasIndex(x => x.ControlId); e.Property(x => x.Ack).HasConversion<string>().HasMaxLength(10); e.Property(x => x.AckText).HasMaxLength(500);
        });
        b.Entity<StandingOrder>(e =>
        {
            e.ToTable("StandingOrders"); e.HasIndex(x => new { x.Active, x.NextDue }); e.HasIndex(x => x.PatientId); e.Property(x => x.Title).HasMaxLength(150);
            e.Property(x => x.Reason).HasMaxLength(500); e.Property(x => x.RequesterName).HasMaxLength(150); e.Property(x => x.RequesterHpi).HasMaxLength(10); e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<ResultCopy>(e =>
        {
            e.ToTable("Copies"); e.HasIndex(x => new { x.ReportId, x.ToName }).IsUnique(); e.HasIndex(x => x.Status); e.Property(x => x.ToName).HasMaxLength(150); e.Property(x => x.ToHpi).HasMaxLength(10);
            e.Property(x => x.ToEdi).HasMaxLength(40); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.FileName).HasMaxLength(200);
        });
        b.Entity<ResultRelease>(e => { e.ToTable("Releases"); e.HasIndex(x => x.ReportId).IsUnique(); e.HasIndex(x => x.PatientId); e.Property(x => x.ReleasedBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000); });
        b.Entity<LreqSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.Facility).HasMaxLength(40); e.Property(x => x.CopiesFolder).HasMaxLength(400); e.Property(x => x.UpdatedBy).HasMaxLength(100); e.HasData(new LreqSettings { Id = 1 }); });
    }
}

// ------------------------------------------------------------------ booking
/// <summary>Choices for ShortNoticeEntry.Kind and ShortNoticeInput.Kind.</summary>
public enum ShortNoticeKind { Clinic = 1, Theatre = 2 }
/// <summary>Choices for ShortNoticeEntry.Status.</summary>
public enum ShortNoticeStatus { Waiting = 1, Offered = 2, Booked = 3, Removed = 4 }
/// <summary>Choices for SlotOffer.Outcome.</summary>
public enum OfferOutcome { Waiting = 1, Accepted = 2, Declined = 3, NoAnswer = 4 }

/// <summary>A clinic opened for online booking.</summary>
public sealed class OnlineClinic
{
    /// <summary>The clinic.</summary>
    public Guid ClinicId { get; set; }
    /// <summary>True when patients can book.</summary>
    public bool ForPatients { get; set; }
    /// <summary>True when specialists' rooms can book.</summary>
    public bool ForRooms { get; set; }
    /// <summary>New patients may book (follow-ups always may).</summary>
    public bool NewPatients { get; set; }
    /// <summary>How many days ahead can be booked.</summary>
    public int DaysAhead { get; set; } = 28;
    /// <summary>Shortest notice in hours.</summary>
    public int MinNoticeHours { get; set; } = 24;
    public string? Note { get; set; }
}

/// <summary>A patient who can come at short notice.</summary>
public sealed class ShortNoticeEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public ShortNoticeKind Kind { get; set; }
    /// <summary>The clinic.</summary>
    public Guid? ClinicId { get; set; }
    public string? Surgeon { get; set; }
    public string? Procedure { get; set; }
    public int Minutes { get; set; } = 30;
    /// <summary>How much notice the patient needs (hours).</summary>
    public int NoticeHours { get; set; } = 24;
    /// <summary>Days they can come: digits 1 (Mon) to 7 (Sun).</summary>
    public string Days { get; set; } = "12345";
    public string? Note { get; set; }
    public ShortNoticeStatus Status { get; set; } = ShortNoticeStatus.Waiting;
    public DateTimeOffset AddedAt { get; set; }
    public string AddedBy { get; set; } = "";
    /// <summary>When they were last offered a time.</summary>
    public DateTimeOffset? LastOfferAt { get; set; }
}

/// <summary>An offer of a free time to a patient on the short-notice list.</summary>
public sealed class SlotOffer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The short-notice entry.</summary>
    public Guid EntryId { get; set; }
    /// <summary>The time offered, as shown to the patient.</summary>
    public string Slot { get; set; } = "";
    /// <summary>The clinic session.</summary>
    public Guid? SessionId { get; set; }
    /// <summary>The time offered.</summary>
    public TimeOnly? Time { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
    public OfferOutcome Outcome { get; set; } = OfferOutcome.Waiting;
    /// <summary>The appointment made when accepted.</summary>
    public Guid? AppointmentId { get; set; }
}

/// <summary>An appointment a patient or rooms booked online.</summary>
public sealed class OnlineBooking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The appointment made.</summary>
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>"patient" or "rooms".</summary>
    public string Via { get; set; } = "";
    public string By { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

/// <summary>Settings for online booking (one row).</summary>
public sealed class SbkSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Patients book from the portal (off by default).</summary>
    public bool PatientsOn { get; set; }
    /// <summary>Specialists' rooms book directly (off by default).</summary>
    public bool RoomsOn { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Online booking and short-notice list module and how they are stored (keys, lengths, indexes).</summary>
public sealed class SbkDbContext(DbContextOptions<SbkDbContext> options) : DbContext(options)
{
    public const string Schema = "sbk";
    public DbSet<OnlineClinic> Clinics => Set<OnlineClinic>();
    public DbSet<ShortNoticeEntry> ShortNotice => Set<ShortNoticeEntry>();
    public DbSet<SlotOffer> Offers => Set<SlotOffer>();
    public DbSet<OnlineBooking> Bookings => Set<OnlineBooking>();
    public DbSet<SbkSettings> Settings => Set<SbkSettings>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => LabDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<OnlineClinic>(e => { e.ToTable("OnlineClinics"); e.HasKey(x => x.ClinicId); e.Property(x => x.Note).HasMaxLength(300); });
        b.Entity<ShortNoticeEntry>(e =>
        {
            e.ToTable("ShortNotice"); e.HasIndex(x => new { x.Status, x.Kind }); e.HasIndex(x => x.PatientId); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Surgeon).HasMaxLength(150); e.Property(x => x.Procedure).HasMaxLength(200);
            e.Property(x => x.Days).HasMaxLength(7); e.Property(x => x.Note).HasMaxLength(500); e.Property(x => x.AddedBy).HasMaxLength(100);
        });
        b.Entity<SlotOffer>(e => { e.ToTable("Offers"); e.HasIndex(x => x.EntryId); e.Property(x => x.Slot).HasMaxLength(200); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(10); });
        b.Entity<OnlineBooking>(e => { e.ToTable("Bookings"); e.HasIndex(x => x.At); e.Property(x => x.Via).HasMaxLength(10); e.Property(x => x.By).HasMaxLength(100); });
        b.Entity<SbkSettings>(e => { e.ToTable("Settings"); e.Property(x => x.Id).ValueGeneratedNever(); e.Property(x => x.UpdatedBy).HasMaxLength(100); e.HasData(new SbkSettings { Id = 1 }); });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class LabDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create LreqDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class LreqDbContextFactory : IDesignTimeDbContextFactory<LreqDbContext> { public LreqDbContext CreateDbContext(string[] args) => new(LabDb.Design<LreqDbContext>(LreqDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create SbkDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class SbkDbContextFactory : IDesignTimeDbContextFactory<SbkDbContext> { public SbkDbContext CreateDbContext(string[] args) => new(LabDb.Design<SbkDbContext>(SbkDbContext.Schema)); }
