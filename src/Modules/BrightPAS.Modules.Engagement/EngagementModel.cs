using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Engagement;

// Patient engagement (0.81.0, ADR 0098): e-signature on any document, the patient contact centre (calls, web chat,
// reminder campaigns), family/carer proxy access to the portal, medical certificates, and third-party record requests.
// Each is its own licence.

public sealed class ESignModule : IPasModule
{
    public const string Id = "esign";
    public ModuleManifest Manifest { get; } = new(Id, "E-signature", typeof(ESignModule).Assembly.GetName().Version ?? new Version(0, 0), EsgDbContext.Schema, [],
        "Sign any patient document on screen or from the portal: patient, staff, witness and interpreter signatures, a signed copy with a signing certificate, and a tamper check.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EsgDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EsgDbContext.Schema));
        services.AddScoped<ESignService>();
    }
}

public sealed class ContactCentreModule : IPasModule
{
    public const string Id = "contact";
    public ModuleManifest Manifest { get; } = new(Id, "Patient contact centre", typeof(ContactCentreModule).Assembly.GetName().Version ?? new Version(0, 0), CcDbContext.Schema, [],
        "Call-centre screens (calls in and out, call-backs, outcomes), web chat with patients from the portal, and reminder campaigns by text or email.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<CcDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, CcDbContext.Schema));
        services.AddScoped<ContactCentreService>();
    }
}

public sealed class ProxyModule : IPasModule
{
    public const string Id = "proxy";
    public ModuleManifest Manifest { get; } = new(Id, "Family and carer portal access", typeof(ProxyModule).Assembly.GetName().Version ?? new Version(0, 0), PrxDbContext.Schema, ["portal"],
        "Family members, carers and attorneys get their own portal link for a patient, limited to what the patient (or the law) allows, with an expiry and a full record of use.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PrxDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PrxDbContext.Schema));
        services.AddScoped<ProxyService>();
    }
}

public sealed class MedCertsModule : IPasModule
{
    public const string Id = "medcerts";
    public ModuleManifest Manifest { get; } = new(Id, "Medical certificates", typeof(MedCertsModule).Assembly.GetName().Version ?? new Version(0, 0), McDbContext.Schema, [],
        "Medical certificates and sick notes: unfit for work or study, light duties, fit to return, carer's leave; numbered, signed by the clinician, sent to the portal.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<McDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, McDbContext.Schema));
        services.AddScoped<MedCertService>();
    }
}

public sealed class RecordRequestsModule : IPasModule
{
    public const string Id = "recordreq";
    public ModuleManifest Manifest { get; } = new(Id, "Third-party record requests", typeof(RecordRequestsModule).Assembly.GetName().Version ?? new Version(0, 0), RrDbContext.Schema, [],
        "Requests for patient records from lawyers, police, insurers, ACC and others: authority checked, due dates, fees, pages withheld with reasons, and a protected release pack.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RrDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RrDbContext.Schema));
        services.AddScoped<RecordRequestService>();
    }
}

// ------------------------------------------------------------------ e-signature
public enum SignerRole { Patient = 1, Staff = 2, Witness = 3, Interpreter = 4, Guardian = 5 }
public enum SignVia { InPerson = 1, Portal = 2 }
public enum SignStatus { Waiting = 1, Signed = 2, Cancelled = 3 }

public sealed class SignRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    /// <summary>The patient document (PDF) being signed.</summary>
    public Guid DocumentId { get; set; }
    public string Title { get; set; } = "";
    /// <summary>SHA-256 of the document when the request was made – signing is refused if the document changed.</summary>
    public string DocumentSha256 { get; set; } = "";
    public SignStatus Status { get; set; }
    public Guid? SignedDocumentId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? CompletedAt { get; set; }
    public string? CancelReason { get; set; }
}

public sealed class Signer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public int Order { get; set; }
    public string Name { get; set; } = "";
    public SignerRole Role { get; set; }
    public SignVia Via { get; set; }
    /// <summary>For portal signing: SHA-256 of the one-off link token.</summary>
    public string? TokenHash { get; set; }
    public DateTimeOffset? TokenExpiresAt { get; set; }
    public DateTimeOffset? SignedAt { get; set; }
    public string? TypedName { get; set; }
    public byte[]? SignaturePng { get; set; }
    public string? SignatureSha256 { get; set; }
    public string? Workstation { get; set; }
    /// <summary>Staff user who witnessed in-person signing, or who signed (staff).</summary>
    public string? RecordedBy { get; set; }
    /// <summary>Wrong dates of birth on the signing link; locks for 30 minutes after 5.</summary>
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
}

public sealed class EsgCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class EsgDbContext(DbContextOptions<EsgDbContext> options) : DbContext(options)
{
    public const string Schema = "esg";
    public DbSet<SignRequest> Requests => Set<SignRequest>();
    public DbSet<Signer> Signers => Set<Signer>();
    public DbSet<EsgCounter> Counter => Set<EsgCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EngDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<SignRequest>(e =>
        {
            e.ToTable("Requests"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.DocumentSha256).HasMaxLength(64);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.CancelReason).HasMaxLength(300);
        });
        b.Entity<Signer>(e =>
        {
            e.ToTable("Signers"); e.HasIndex(x => x.RequestId); e.HasIndex(x => x.TokenHash).IsUnique().HasFilter("[TokenHash] IS NOT NULL");
            e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Role).HasConversion<string>().HasMaxLength(12); e.Property(x => x.Via).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.TokenHash).HasMaxLength(64); e.Property(x => x.TypedName).HasMaxLength(150); e.Property(x => x.SignatureSha256).HasMaxLength(64);
            e.Property(x => x.Workstation).HasMaxLength(100); e.Property(x => x.RecordedBy).HasMaxLength(100);
        });
        b.Entity<EsgCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new EsgCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ contact centre
public enum CallDirection { Inbound = 1, Outbound = 2 }
public enum CallReason { Booking = 1, Results = 2, Billing = 3, Clinical = 4, Prescription = 5, Complaint = 6, General = 7 }
public enum CallStatus { Open = 1, CallBack = 2, Done = 3 }
public enum ChatStatus { Waiting = 1, Open = 2, Closed = 3 }
public enum CampaignChannel { Sms = 1, Email = 2 }
public enum CampaignStatus { Draft = 1, Sent = 2 }

public sealed class Call
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public CallDirection Direction { get; set; }
    public Guid? PatientId { get; set; }
    public string CallerName { get; set; } = "";
    public string? Phone { get; set; }
    public CallReason Reason { get; set; }
    public string Notes { get; set; } = "";
    public string? Outcome { get; set; }
    public CallStatus Status { get; set; }
    public DateTimeOffset? CallBackBy { get; set; }
    public string? AssignedTo { get; set; }
    public int? Seconds { get; set; }
    public DateTimeOffset At { get; set; }
    public string TakenBy { get; set; } = "";
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

public sealed class ChatThread
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Who wrote from the portal: the patient or a proxy (by name).</summary>
    public string StartedBy { get; set; } = "";
    public string Topic { get; set; } = "";
    public ChatStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset LastAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
}

public sealed class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ThreadId { get; set; }
    public bool FromPatient { get; set; }
    public string By { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

public sealed class Campaign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public CampaignChannel Channel { get; set; }
    /// <summary>Message text; {name} is replaced by the patient's preferred or first name.</summary>
    public string Message { get; set; } = "";
    public string Audience { get; set; } = "";
    public CampaignStatus Status { get; set; }
    public int Targets { get; set; }
    public int Sent { get; set; }
    public int Skipped { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    public string? SentBy { get; set; }
}

public sealed class CampaignTarget
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CampaignId { get; set; }
    public Guid PatientId { get; set; }
    public string? To { get; set; }
    /// <summary>Waiting, Sent, NoContact, OptedOut, Failed.</summary>
    public string Status { get; set; } = "Waiting";
    public DateTimeOffset? At { get; set; }
}

public sealed class CcCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class CcDbContext(DbContextOptions<CcDbContext> options) : DbContext(options)
{
    public const string Schema = "cc";
    public DbSet<Call> Calls => Set<Call>();
    public DbSet<ChatThread> Chats => Set<ChatThread>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignTarget> Targets => Set<CampaignTarget>();
    public DbSet<CcCounter> Counter => Set<CcCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EngDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Call>(e =>
        {
            e.ToTable("Calls"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Status, x.At }); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Reason).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.CallerName).HasMaxLength(150); e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Notes).HasMaxLength(2000); e.Property(x => x.Outcome).HasMaxLength(500); e.Property(x => x.AssignedTo).HasMaxLength(100);
            e.Property(x => x.TakenBy).HasMaxLength(100); e.Property(x => x.ClosedBy).HasMaxLength(100);
        });
        b.Entity<ChatThread>(e =>
        {
            e.ToTable("Chats"); e.HasIndex(x => new { x.Status, x.LastAt }); e.HasIndex(x => x.PatientId);
            e.Property(x => x.StartedBy).HasMaxLength(150); e.Property(x => x.Topic).HasMaxLength(150); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.AssignedTo).HasMaxLength(100);
        });
        b.Entity<ChatMessage>(e => { e.ToTable("ChatMessages"); e.HasIndex(x => new { x.ThreadId, x.At }); e.Property(x => x.By).HasMaxLength(150); e.Property(x => x.Text).HasMaxLength(2000); });
        b.Entity<Campaign>(e =>
        {
            e.ToTable("Campaigns"); e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Message).HasMaxLength(1000);
            e.Property(x => x.Audience).HasMaxLength(500); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.SentBy).HasMaxLength(100);
        });
        b.Entity<CampaignTarget>(e => { e.ToTable("CampaignTargets"); e.HasIndex(x => x.CampaignId); e.Property(x => x.To).HasMaxLength(200); e.Property(x => x.Status).HasMaxLength(12); });
        b.Entity<CcCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new CcCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ proxy access
public enum ProxyAuthority { PatientConsent = 1, Parent = 2, EnduringPowerOfAttorney = 3, WelfareGuardian = 4, Other = 5 }
public enum ProxyStatus { Active = 1, Revoked = 2 }

/// <summary>What a proxy may see. Flags, stored as a comma list: appointments, results, messages, forms, billing, documents.</summary>
public static class ProxyScopes
{
    public const string Appointments = "appointments", Results = "results", Messages = "messages", Forms = "forms", Billing = "billing", Documents = "documents";
    public static readonly string[] All = [Appointments, Results, Messages, Forms, Billing, Documents];
}

public sealed class ProxyGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Name { get; set; } = "";
    public string Relationship { get; set; } = "";
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public ProxyAuthority Authority { get; set; }
    /// <summary>What was seen: signed consent form, EPA document, court order…</summary>
    public string Evidence { get; set; } = "";
    public string Scopes { get; set; } = "";
    public DateOnly ExpiresOn { get; set; }
    public ProxyStatus Status { get; set; }
    public string TokenHash { get; set; } = "";
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public int Uses { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public string? RevokeReason { get; set; }
}

public sealed class PrxDbContext(DbContextOptions<PrxDbContext> options) : DbContext(options)
{
    public const string Schema = "prx";
    public DbSet<ProxyGrant> Grants => Set<ProxyGrant>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EngDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<ProxyGrant>(e =>
        {
            e.ToTable("Grants"); e.HasIndex(x => x.TokenHash).IsUnique(); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Name).HasMaxLength(150); e.Property(x => x.Relationship).HasMaxLength(60); e.Property(x => x.Mobile).HasMaxLength(30); e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Authority).HasConversion<string>().HasMaxLength(25); e.Property(x => x.Evidence).HasMaxLength(500); e.Property(x => x.Scopes).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10); e.Property(x => x.TokenHash).HasMaxLength(64); e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.Property(x => x.RevokedBy).HasMaxLength(100); e.Property(x => x.RevokeReason).HasMaxLength(300);
        });
    }
}

// ------------------------------------------------------------------ medical certificates
public enum CertKind { UnfitForWork = 1, LightDuties = 2, FitToReturn = 3, UnfitForStudy = 4, CarersLeave = 5, FitToFly = 6 }

public sealed class MedCertificate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    public CertKind Kind { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    /// <summary>The reason, printed only when the patient agreed (ShowReason); always kept in the record.</summary>
    public string Reason { get; set; } = "";
    public bool ShowReason { get; set; }
    public string? Restrictions { get; set; }
    /// <summary>For carer's leave: who is being cared for.</summary>
    public string? CaringFor { get; set; }
    public string ClinicianName { get; set; } = "";
    public string? Registration { get; set; }
    public bool SharedToPortal { get; set; }
    public DateTimeOffset IssuedAt { get; set; }
    public string IssuedBy { get; set; } = "";
    public DateTimeOffset? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
}

public sealed class McCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class McDbContext(DbContextOptions<McDbContext> options) : DbContext(options)
{
    public const string Schema = "mc";
    public DbSet<MedCertificate> Certificates => Set<MedCertificate>();
    public DbSet<McCounter> Counter => Set<McCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EngDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<MedCertificate>(e =>
        {
            e.ToTable("Certificates"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId);
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(15); e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.Restrictions).HasMaxLength(500); e.Property(x => x.CaringFor).HasMaxLength(150); e.Property(x => x.ClinicianName).HasMaxLength(150);
            e.Property(x => x.Registration).HasMaxLength(30); e.Property(x => x.IssuedBy).HasMaxLength(100); e.Property(x => x.VoidedBy).HasMaxLength(100); e.Property(x => x.VoidReason).HasMaxLength(300);
        });
        b.Entity<McCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new McCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ third-party record requests
public enum RequesterType { Lawyer = 1, Police = 2, Insurer = 3, Acc = 4, Coroner = 5, OtherProvider = 6, Employer = 7, Other = 8 }
public enum RequestAuthority { PatientConsent = 1, Warrant = 2, Statutory = 3, CourtOrder = 4, Other = 5 }
public enum RecordRequestStatus { Received = 1, Checking = 2, AwaitingFee = 3, Ready = 4, Released = 5, Refused = 6, Withdrawn = 7 }

public sealed class RecordRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    public RequesterType RequesterType { get; set; }
    public string RequesterName { get; set; } = "";
    public string? Organisation { get; set; }
    public string? Contact { get; set; }
    public RequestAuthority Authority { get; set; }
    public string? AuthorityRef { get; set; }
    public string Scope { get; set; } = "";
    public DateOnly ReceivedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public RecordRequestStatus Status { get; set; }
    public decimal Fee { get; set; }
    public bool FeePaid { get; set; }
    public DateOnly? PaidOn { get; set; }
    public string? RefusalReason { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public string? ReleasedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public string? CheckedBy { get; set; }
}

/// <summary>A document chosen for release, with pages withheld and why.</summary>
public sealed class RecordItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid DocumentId { get; set; }
    public string Title { get; set; } = "";
    public bool Include { get; set; } = true;
    /// <summary>Pages withheld, e.g. "2, 5-6" (blank = none).</summary>
    public string? WithholdPages { get; set; }
    public string? WithholdReason { get; set; }
}

public sealed class RrCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class RrDbContext(DbContextOptions<RrDbContext> options) : DbContext(options)
{
    public const string Schema = "rr";
    public DbSet<RecordRequest> Requests => Set<RecordRequest>();
    public DbSet<RecordItem> Items => Set<RecordItem>();
    public DbSet<RrCounter> Counter => Set<RrCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => EngDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RecordRequest>(e =>
        {
            e.ToTable("Requests"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Status, x.DueOn });
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.RequesterType).HasConversion<string>().HasMaxLength(15); e.Property(x => x.RequesterName).HasMaxLength(150);
            e.Property(x => x.Organisation).HasMaxLength(150); e.Property(x => x.Contact).HasMaxLength(200); e.Property(x => x.Authority).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.AuthorityRef).HasMaxLength(100); e.Property(x => x.Scope).HasMaxLength(1000); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Fee).HasPrecision(10, 2); e.Property(x => x.RefusalReason).HasMaxLength(1000); e.Property(x => x.ReleasedBy).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.CheckedBy).HasMaxLength(100);
        });
        b.Entity<RecordItem>(e => { e.ToTable("Items"); e.HasIndex(x => new { x.RequestId, x.DocumentId }).IsUnique(); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.WithholdPages).HasMaxLength(100); e.Property(x => x.WithholdReason).HasMaxLength(500); });
        b.Entity<RrCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new RrCounter { Id = 1, Next = 1 }); });
    }
}

internal static class EngDb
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

public sealed class EsgDbContextFactory : IDesignTimeDbContextFactory<EsgDbContext> { public EsgDbContext CreateDbContext(string[] args) => new(EngDb.Design<EsgDbContext>(EsgDbContext.Schema)); }
public sealed class CcDbContextFactory : IDesignTimeDbContextFactory<CcDbContext> { public CcDbContext CreateDbContext(string[] args) => new(EngDb.Design<CcDbContext>(CcDbContext.Schema)); }
public sealed class PrxDbContextFactory : IDesignTimeDbContextFactory<PrxDbContext> { public PrxDbContext CreateDbContext(string[] args) => new(EngDb.Design<PrxDbContext>(PrxDbContext.Schema)); }
public sealed class McDbContextFactory : IDesignTimeDbContextFactory<McDbContext> { public McDbContext CreateDbContext(string[] args) => new(EngDb.Design<McDbContext>(McDbContext.Schema)); }
public sealed class RrDbContextFactory : IDesignTimeDbContextFactory<RrDbContext> { public RrDbContext CreateDbContext(string[] args) => new(EngDb.Design<RrDbContext>(RrDbContext.Schema)); }
