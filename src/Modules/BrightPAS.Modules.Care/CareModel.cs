using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Care;

// Flow, community and care (0.74.0, ADR 0091): patient flow command centre with hospital escalation levels, home care and virtual
// wards, end of life (advance care plans, resuscitation decisions, deaths, mortuary, organ and tissue donation), and pastoral care
// (chaplaincy, volunteers, compliments and feedback). Each is its own licence and schema. BrightPAS suggests; clinicians decide.

public sealed class FlowModule : IPasModule
{
    public const string Id = "flow";
    public ModuleManifest Manifest { get; } = new(Id, "Patient flow command centre", typeof(FlowModule).Assembly.GetName().Version ?? new Version(0, 0), FlowDbContext.Schema, [],
        "Live capacity across beds, ED and clinics on one screen, predicted discharges, and the hospital's escalation level with actions.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<FlowDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, FlowDbContext.Schema));
        services.AddScoped<FlowService>();
    }
}

public sealed class CommunityModule : IPasModule
{
    public const string Id = "community";
    public ModuleManifest Manifest { get; } = new(Id, "Home care and virtual wards", typeof(CommunityModule).Assembly.GetName().Version ?? new Version(0, 0), CommDbContext.Schema, [],
        "Patients cared for at home: programmes, planned visits and calls, home readings with warning signs, escalation back to hospital.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<CommDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, CommDbContext.Schema));
        services.AddScoped<CommunityService>();
    }
}

public sealed class EndOfLifeModule : IPasModule
{
    public const string Id = "endoflife";
    public ModuleManifest Manifest { get; } = new(Id, "End of life, deaths and donation", typeof(EndOfLifeModule).Assembly.GetName().Version ?? new Version(0, 0), EolDbContext.Schema, [],
        "Advance care plans, resuscitation decisions, recording a death, the mortuary register, and organ and tissue donation referrals.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EolDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EolDbContext.Schema));
        services.AddScoped<EndOfLifeService>();
    }
}

public sealed class PastoralModule : IPasModule
{
    public const string Id = "pastoral";
    public ModuleManifest Manifest { get; } = new(Id, "Chaplaincy, volunteers and feedback", typeof(PastoralModule).Assembly.GetName().Version ?? new Version(0, 0), PastDbContext.Schema, [],
        "Chaplain and spiritual care requests, the volunteer register with checks and hours, and compliments and patient feedback.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PastDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PastDbContext.Schema));
        services.AddScoped<PastoralService>();
    }
}

// ---------------- Flow ----------------
public enum FlowLevel { Normal = 1, Busy = 2, Pressure = 3, Critical = 4 }

public sealed class Escalation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public FlowLevel Level { get; set; }
    public string Reason { get; set; } = "";
    public string? Actions { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

public sealed class FlowDbContext(DbContextOptions<FlowDbContext> options) : DbContext(options)
{
    public const string Schema = "flow";
    public DbSet<Escalation> Escalations => Set<Escalation>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => CareDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Escalation>(e =>
        {
            e.ToTable("Escalations"); e.HasIndex(x => x.At); e.Property(x => x.Level).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Reason).HasMaxLength(500); e.Property(x => x.Actions).HasMaxLength(1000); e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

// ---------------- Community ----------------
public enum CareKind { VirtualWard = 1, HomeCare = 2 }
public enum EnrolmentStatus { Active = 1, Escalated = 2, Discharged = 3 }
public enum ContactKind { HomeVisit = 1, Phone = 2, Video = 3 }

public sealed class Enrolment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public CareKind Kind { get; set; }
    public string Programme { get; set; } = "";
    public DateOnly StartedOn { get; set; }
    public DateOnly? EndedOn { get; set; }
    public EnrolmentStatus Status { get; set; } = EnrolmentStatus.Active;
    public string Plan { get; set; } = "";
    public string? EscalationPlan { get; set; }
    public string? Lead { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class CareContact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnrolmentId { get; set; }
    public ContactKind Kind { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public string? DoneBy { get; set; }
    public string? Note { get; set; }
}

public sealed class HomeReading
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnrolmentId { get; set; }
    public string Kind { get; set; } = "";
    public decimal Value { get; set; }
    public DateTimeOffset At { get; set; }
    public string? Warning { get; set; }
    public string By { get; set; } = "";
}

public sealed class CommDbContext(DbContextOptions<CommDbContext> options) : DbContext(options)
{
    public const string Schema = "comm";
    public DbSet<Enrolment> Enrolments => Set<Enrolment>();
    public DbSet<CareContact> Contacts => Set<CareContact>();
    public DbSet<HomeReading> Readings => Set<HomeReading>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => CareDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Enrolment>(e =>
        {
            e.ToTable("Enrolments"); e.HasIndex(x => new { x.PatientId, x.Status }); e.HasIndex(x => x.Status); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Programme).HasMaxLength(100); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Plan).HasMaxLength(2000);
            e.Property(x => x.EscalationPlan).HasMaxLength(1000); e.Property(x => x.Lead).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<CareContact>(e =>
        {
            e.ToTable("Contacts"); e.HasIndex(x => new { x.EnrolmentId, x.DueAt }); e.HasIndex(x => new { x.DoneAt, x.DueAt }); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.DoneBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000);
            e.HasOne<Enrolment>().WithMany().HasForeignKey(x => x.EnrolmentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<HomeReading>(e =>
        {
            e.ToTable("Readings"); e.HasIndex(x => new { x.EnrolmentId, x.At }); e.HasIndex(x => x.At); e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.Value).HasPrecision(6, 1);
            e.Property(x => x.Warning).HasMaxLength(200); e.Property(x => x.By).HasMaxLength(100);
            e.HasOne<Enrolment>().WithMany().HasForeignKey(x => x.EnrolmentId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

// ---------------- End of life ----------------
public sealed class CarePlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Wishes { get; set; } = "";
    public string? PreferredPlace { get; set; }
    public string? Spokesperson { get; set; }
    public string? DocumentRef { get; set; }
    public DateOnly ReviewedOn { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public enum ResusDecision { ForCpr = 1, NotForCpr = 2 }
public enum OrderStatus { Active = 1, Ended = 2 }

public sealed class ResusOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public ResusDecision Decision { get; set; }
    public string? Limits { get; set; }
    public string Reason { get; set; } = "";
    public string DiscussedWith { get; set; } = "";
    public string MadeBy { get; set; } = "";
    public DateTimeOffset MadeAt { get; set; }
    public DateOnly? ReviewOn { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Active;
    public string? EndedBy { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndReason { get; set; }
}

public sealed class Death
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateTimeOffset DiedAt { get; set; }
    public string Place { get; set; } = "";
    public bool Expected { get; set; }
    public string VerifiedBy { get; set; } = "";
    public DateTimeOffset VerifiedAt { get; set; }
    public bool CoronerReferred { get; set; }
    public string? CertifiedBy { get; set; }
    public DateTimeOffset? MortuaryIn { get; set; }
    public string? MortuaryPlace { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public string? ReleasedTo { get; set; }
    public string? Notes { get; set; }
    public string RecordedBy { get; set; } = "";
}

public enum DonationKind { Organ = 1, Tissue = 2, Eye = 3 }
public enum DonationOutcome { Pending = 1, Proceeded = 2, NotSuitable = 3, Declined = 4 }

public sealed class DonationReferral
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DonationKind Kind { get; set; }
    public DateTimeOffset ReferredAt { get; set; }
    public string ReferredBy { get; set; } = "";
    public string? Coordinator { get; set; }
    public DonationOutcome Outcome { get; set; } = DonationOutcome.Pending;
    public string? Note { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class EolDbContext(DbContextOptions<EolDbContext> options) : DbContext(options)
{
    public const string Schema = "eol";
    public DbSet<CarePlan> Plans => Set<CarePlan>();
    public DbSet<ResusOrder> ResusOrders => Set<ResusOrder>();
    public DbSet<Death> Deaths => Set<Death>();
    public DbSet<DonationReferral> Donations => Set<DonationReferral>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => CareDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<CarePlan>(e =>
        {
            e.ToTable("CarePlans"); e.HasIndex(x => x.PatientId).IsUnique(); e.Property(x => x.Wishes).HasMaxLength(2000); e.Property(x => x.PreferredPlace).HasMaxLength(100);
            e.Property(x => x.Spokesperson).HasMaxLength(200); e.Property(x => x.DocumentRef).HasMaxLength(200); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<ResusOrder>(e =>
        {
            e.ToTable("ResusOrders"); e.HasIndex(x => new { x.PatientId, x.Status }); e.Property(x => x.Decision).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Limits).HasMaxLength(500);
            e.Property(x => x.Reason).HasMaxLength(1000); e.Property(x => x.DiscussedWith).HasMaxLength(300); e.Property(x => x.MadeBy).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(8); e.Property(x => x.EndedBy).HasMaxLength(100); e.Property(x => x.EndReason).HasMaxLength(300);
        });
        b.Entity<Death>(e =>
        {
            e.ToTable("Deaths"); e.HasIndex(x => x.PatientId).IsUnique(); e.HasIndex(x => x.DiedAt); e.Property(x => x.Place).HasMaxLength(100); e.Property(x => x.VerifiedBy).HasMaxLength(100);
            e.Property(x => x.CertifiedBy).HasMaxLength(100); e.Property(x => x.MortuaryPlace).HasMaxLength(40); e.Property(x => x.ReleasedTo).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000); e.Property(x => x.RecordedBy).HasMaxLength(100);
        });
        b.Entity<DonationReferral>(e =>
        {
            e.ToTable("Donations"); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Outcome, x.ReferredAt }); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.ReferredBy).HasMaxLength(100); e.Property(x => x.Coordinator).HasMaxLength(100); e.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Note).HasMaxLength(1000);
        });
    }
}

// ---------------- Pastoral ----------------
public enum RequestStatus { Open = 1, Visited = 2, Closed = 3 }

public sealed class ChaplainRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string? Faith { get; set; }
    public string Request { get; set; } = "";
    public bool Urgent { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Open;
    public DateTimeOffset RequestedAt { get; set; }
    public string RequestedBy { get; set; } = "";
    public string? VisitedBy { get; set; }
    public DateTimeOffset? VisitedAt { get; set; }
    public string? Note { get; set; }
}

public sealed class Volunteer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string Roles { get; set; } = "";
    public DateOnly? CheckedOn { get; set; }
    public DateOnly? CheckExpires { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class VolunteerShift
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VolunteerId { get; set; }
    public DateOnly Date { get; set; }
    public decimal Hours { get; set; }
    public string Area { get; set; } = "";
    public string By { get; set; } = "";
}

public enum FeedbackKind { Compliment = 1, Survey = 2 }

public sealed class Feedback
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public FeedbackKind Kind { get; set; }
    public string Area { get; set; } = "";
    /// <summary>1 (very poor) to 5 (very good).</summary>
    public int? Rating { get; set; }
    public bool? WouldRecommend { get; set; }
    public string? Comment { get; set; }
    public string? StaffNamed { get; set; }
    public Guid? PatientId { get; set; }
    public DateTimeOffset At { get; set; }
    public string By { get; set; } = "";
}

public sealed class PastDbContext(DbContextOptions<PastDbContext> options) : DbContext(options)
{
    public const string Schema = "pastoral";
    public DbSet<ChaplainRequest> Requests => Set<ChaplainRequest>();
    public DbSet<Volunteer> Volunteers => Set<Volunteer>();
    public DbSet<VolunteerShift> Shifts => Set<VolunteerShift>();
    public DbSet<Feedback> Feedback => Set<Feedback>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => CareDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<ChaplainRequest>(e =>
        {
            e.ToTable("Requests"); e.HasIndex(x => new { x.Status, x.RequestedAt }); e.HasIndex(x => x.PatientId); e.Property(x => x.Faith).HasMaxLength(60); e.Property(x => x.Request).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(8); e.Property(x => x.RequestedBy).HasMaxLength(100); e.Property(x => x.VisitedBy).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000);
        });
        b.Entity<Volunteer>(e =>
        {
            e.ToTable("Volunteers"); e.HasIndex(x => x.Name); e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Phone).HasMaxLength(30); e.Property(x => x.Roles).HasMaxLength(200); e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<VolunteerShift>(e =>
        {
            e.ToTable("Shifts"); e.HasIndex(x => new { x.VolunteerId, x.Date }); e.HasIndex(x => x.Date); e.Property(x => x.Hours).HasPrecision(4, 1); e.Property(x => x.Area).HasMaxLength(60); e.Property(x => x.By).HasMaxLength(100);
            e.HasOne<Volunteer>().WithMany().HasForeignKey(x => x.VolunteerId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Feedback>(e =>
        {
            e.ToTable("Feedback"); e.HasIndex(x => x.At); e.HasIndex(x => x.PatientId); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Area).HasMaxLength(60);
            e.Property(x => x.Comment).HasMaxLength(2000); e.Property(x => x.StaffNamed).HasMaxLength(200); e.Property(x => x.By).HasMaxLength(100);
        });
    }
}

internal static class CareDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

public sealed class FlowDbContextFactory : IDesignTimeDbContextFactory<FlowDbContext> { public FlowDbContext CreateDbContext(string[] args) => new(CareDb.Design<FlowDbContext>(FlowDbContext.Schema)); }
public sealed class CommDbContextFactory : IDesignTimeDbContextFactory<CommDbContext> { public CommDbContext CreateDbContext(string[] args) => new(CareDb.Design<CommDbContext>(CommDbContext.Schema)); }
public sealed class EolDbContextFactory : IDesignTimeDbContextFactory<EolDbContext> { public EolDbContext CreateDbContext(string[] args) => new(CareDb.Design<EolDbContext>(EolDbContext.Schema)); }
public sealed class PastDbContextFactory : IDesignTimeDbContextFactory<PastDbContext> { public PastDbContext CreateDbContext(string[] args) => new(CareDb.Design<PastDbContext>(PastDbContext.Schema)); }
