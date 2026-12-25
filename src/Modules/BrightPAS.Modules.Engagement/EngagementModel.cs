using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Engagement;

// Patient engagement (0.81.0, ADR 0098): e-signature on any document, the patient contact centre (calls, web chat,
// reminder campaigns), family/carer proxy access to the portal, medical certificates, and third-party record requests.
// Each is its own licence.

/// <summary>The E-signature module. Sign any patient document on screen or from the portal: patient, staff, witness and interpreter signatures, a signed copy with a signing certificate, and a tamper check.</summary>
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

/// <summary>The Patient contact centre module. Call-centre screens (calls in and out, call-backs, outcomes), web chat with patients from the portal, and reminder campaigns by text or email.</summary>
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

/// <summary>The Family and carer portal access module. Family members, carers and attorneys get their own portal link for a patient, limited to what the patient (or the law) allows, with an expiry and a full record of use.</summary>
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

/// <summary>The Medical certificates module. Medical certificates and sick notes: unfit for work or study, light duties, fit to return, carer's leave; numbered, signed by the clinician, sent to the portal.</summary>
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

/// <summary>The Third-party record requests module. Requests for patient records from lawyers, police, insurers, ACC and others: authority checked, due dates, fees, pages withheld with reasons, and a protected release pack.</summary>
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
/// <summary>Choices for Signer.Role and SignerEdit.Role.</summary>
public enum SignerRole { Patient = 1, Staff = 2, Witness = 3, Interpreter = 4, Guardian = 5 }
/// <summary>Choices for Signer.Via and SignerEdit.Via.</summary>
public enum SignVia { InPerson = 1, Portal = 2 }
/// <summary>Choices for SignRequest.Status.</summary>
public enum SignStatus { Waiting = 1, Signed = 2, Cancelled = 3 }

/// <summary>A document waiting for one or more signatures.</summary>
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
    /// <summary>The signed copy in patient documents.</summary>
    public Guid? SignedDocumentId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? CompletedAt { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>A person asked to sign, and their signature.</summary>
public sealed class Signer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The signature request.</summary>
    public Guid RequestId { get; set; }
    public int Order { get; set; }
    public string Name { get; set; } = "";
    public SignerRole Role { get; set; }
    /// <summary>How they sign: in person or by portal.</summary>
    public SignVia Via { get; set; }
    /// <summary>For portal signing: SHA-256 of the one-off link token.</summary>
    public string? TokenHash { get; set; }
    public DateTimeOffset? TokenExpiresAt { get; set; }
    public DateTimeOffset? SignedAt { get; set; }
    /// <summary>Name typed when signing.</summary>
    public string? TypedName { get; set; }
    /// <summary>Picture of the signature.</summary>
    public byte[]? SignaturePng { get; set; }
    /// <summary>SHA-256 of the signature picture.</summary>
    public string? SignatureSha256 { get; set; }
    public string? Workstation { get; set; }
    /// <summary>Staff user who witnessed in-person signing, or who signed (staff).</summary>
    public string? RecordedBy { get; set; }
    /// <summary>Wrong dates of birth on the signing link; locks for 30 minutes after 5.</summary>
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
}

/// <summary>The next reference number of the E-signature module (one row).</summary>
public sealed class EsgCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the E-signature module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for Call.Direction and CallEdit.Direction.</summary>
public enum CallDirection { Inbound = 1, Outbound = 2 }
/// <summary>Choices for Call.Reason and CallEdit.Reason.</summary>
public enum CallReason { Booking = 1, Results = 2, Billing = 3, Clinical = 4, Prescription = 5, Complaint = 6, General = 7 }
/// <summary>Choices for Call.Status.</summary>
public enum CallStatus { Open = 1, CallBack = 2, Done = 3 }
/// <summary>Choices for ChatThread.Status.</summary>
public enum ChatStatus { Waiting = 1, Open = 2, Closed = 3 }
/// <summary>Choices for Campaign.Channel and CampaignEdit.Channel.</summary>
public enum CampaignChannel { Sms = 1, Email = 2 }
/// <summary>Choices for Campaign.Status.</summary>
public enum CampaignStatus { Draft = 1, Sent = 2 }

/// <summary>A phone call taken or made by the contact centre.</summary>
public sealed class Call
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    /// <summary>Incoming or outgoing.</summary>
    public CallDirection Direction { get; set; }
    public Guid? PatientId { get; set; }
    /// <summary>Name of the caller.</summary>
    public string CallerName { get; set; } = "";
    public string? Phone { get; set; }
    public CallReason Reason { get; set; }
    public string Notes { get; set; } = "";
    public string? Outcome { get; set; }
    public CallStatus Status { get; set; }
    /// <summary>Time the caller must be rung back by.</summary>
    public DateTimeOffset? CallBackBy { get; set; }
    public string? AssignedTo { get; set; }
    /// <summary>Length of the call in seconds.</summary>
    public int? Seconds { get; set; }
    public DateTimeOffset At { get; set; }
    public string TakenBy { get; set; } = "";
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

/// <summary>A web chat between a patient and the contact centre.</summary>
public sealed class ChatThread
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    /// <summary>Who wrote from the portal: the patient or a proxy (by name).</summary>
    public string StartedBy { get; set; } = "";
    /// <summary>What the patient chose as the topic.</summary>
    public string Topic { get; set; } = "";
    public ChatStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    /// <summary>When the last message was sent.</summary>
    public DateTimeOffset LastAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
}

/// <summary>One message in a web chat with a patient.</summary>
public sealed class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The chat.</summary>
    public Guid ThreadId { get; set; }
    /// <summary>True when the patient wrote it, false for staff.</summary>
    public bool FromPatient { get; set; }
    public string By { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

/// <summary>A message sent to a group of patients.</summary>
public sealed class Campaign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>SMS or email.</summary>
    public CampaignChannel Channel { get; set; }
    /// <summary>Message text; {name} is replaced by the patient's preferred or first name.</summary>
    public string Message { get; set; } = "";
    /// <summary>Which patients receive it.</summary>
    public string Audience { get; set; } = "";
    public CampaignStatus Status { get; set; }
    /// <summary>Number of patients chosen.</summary>
    public int Targets { get; set; }
    /// <summary>Number sent.</summary>
    public int Sent { get; set; }
    /// <summary>Number not sent, for example because they opted out.</summary>
    public int Skipped { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    public string? SentBy { get; set; }
}

/// <summary>One person in a message campaign and whether it was sent.</summary>
public sealed class CampaignTarget
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The campaign.</summary>
    public Guid CampaignId { get; set; }
    public Guid PatientId { get; set; }
    public string? To { get; set; }
    /// <summary>Waiting, Sent, NoContact, OptedOut, Failed.</summary>
    public string Status { get; set; } = "Waiting";
    public DateTimeOffset? At { get; set; }
}

/// <summary>The next reference number of the Patient contact centre module (one row).</summary>
public sealed class CcCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Patient contact centre module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for ProxyGrant.Authority and ProxyEdit.Authority.</summary>
public enum ProxyAuthority { PatientConsent = 1, Parent = 2, EnduringPowerOfAttorney = 3, WelfareGuardian = 4, Other = 5 }
/// <summary>Choices for ProxyGrant.Status.</summary>
public enum ProxyStatus { Active = 1, Revoked = 2 }

/// <summary>What a proxy may see. Flags, stored as a comma list: appointments, results, messages, forms, billing, documents.</summary>
public static class ProxyScopes
{
    public const string Appointments = "appointments", Results = "results", Messages = "messages", Forms = "forms", Billing = "billing", Documents = "documents";
    public static readonly string[] All = [Appointments, Results, Messages, Forms, Billing, Documents];
}

/// <summary>Permission for another person to use a patient's portal.</summary>
public sealed class ProxyGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Relationship to the patient.</summary>
    public string Relationship { get; set; } = "";
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    /// <summary>Legal reason; see the values.</summary>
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
    /// <summary>How many times it was used.</summary>
    public int Uses { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    /// <summary>Why it was ended.</summary>
    public string? RevokeReason { get; set; }
}

/// <summary>Database tables of the Family and carer portal access module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for MedCertificate.Kind and CertEdit.Kind.</summary>
public enum CertKind { UnfitForWork = 1, LightDuties = 2, FitToReturn = 3, UnfitForStudy = 4, CarersLeave = 5, FitToFly = 6 }

/// <summary>A medical certificate given to a patient.</summary>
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
    /// <summary>True when the reason is printed.</summary>
    public bool ShowReason { get; set; }
    /// <summary>What the person must not do at work.</summary>
    public string? Restrictions { get; set; }
    /// <summary>For carer's leave: who is being cared for.</summary>
    public string? CaringFor { get; set; }
    /// <summary>Clinician who issued it.</summary>
    public string ClinicianName { get; set; } = "";
    public string? Registration { get; set; }
    /// <summary>True when the patient can see it on the portal.</summary>
    public bool SharedToPortal { get; set; }
    public DateTimeOffset IssuedAt { get; set; }
    public string IssuedBy { get; set; } = "";
    public DateTimeOffset? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
}

/// <summary>The next reference number of the Medical certificates module (one row).</summary>
public sealed class McCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Medical certificates module and how they are stored (keys, lengths, indexes).</summary>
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
/// <summary>Choices for RecordRequest.RequesterType and RecordRequestEdit.RequesterType.</summary>
public enum RequesterType { Lawyer = 1, Police = 2, Insurer = 3, Acc = 4, Coroner = 5, OtherProvider = 6, Employer = 7, Other = 8 }
/// <summary>Choices for RecordRequest.Authority and RecordRequestEdit.Authority.</summary>
public enum RequestAuthority { PatientConsent = 1, Warrant = 2, Statutory = 3, CourtOrder = 4, Other = 5 }
/// <summary>Choices for RecordRequest.Status and RecordDecision.Status.</summary>
public enum RecordRequestStatus { Received = 1, Checking = 2, AwaitingFee = 3, Ready = 4, Released = 5, Refused = 6, Withdrawn = 7 }

/// <summary>A request from a third party for a patient's records.</summary>
public sealed class RecordRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    /// <summary>Lawyer, police and so on.</summary>
    public RequesterType RequesterType { get; set; }
    /// <summary>Name of the requester.</summary>
    public string RequesterName { get; set; } = "";
    public string? Organisation { get; set; }
    /// <summary>How to reach them.</summary>
    public string? Contact { get; set; }
    /// <summary>Legal reason; see the values.</summary>
    public RequestAuthority Authority { get; set; }
    /// <summary>Number of the warrant, order or consent.</summary>
    public string? AuthorityRef { get; set; }
    /// <summary>What they asked for.</summary>
    public string Scope { get; set; } = "";
    public DateOnly ReceivedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public RecordRequestStatus Status { get; set; }
    /// <summary>Fee charged.</summary>
    public decimal Fee { get; set; }
    /// <summary>True when the fee is paid.</summary>
    public bool FeePaid { get; set; }
    public DateOnly? PaidOn { get; set; }
    /// <summary>Why it was refused.</summary>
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
    /// <summary>The record request.</summary>
    public Guid RequestId { get; set; }
    /// <summary>The document.</summary>
    public Guid DocumentId { get; set; }
    public string Title { get; set; } = "";
    /// <summary>True when it will be released.</summary>
    public bool Include { get; set; } = true;
    /// <summary>Pages withheld, e.g. "2, 5-6" (blank = none).</summary>
    public string? WithholdPages { get; set; }
    /// <summary>Why it is held back.</summary>
    public string? WithholdReason { get; set; }
}

/// <summary>The next reference number of the Third-party record requests module (one row).</summary>
public sealed class RrCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Third-party record requests module and how they are stored (keys, lengths, indexes).</summary>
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

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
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

/// <summary>Lets the dotnet ef tool create EsgDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EsgDbContextFactory : IDesignTimeDbContextFactory<EsgDbContext> { public EsgDbContext CreateDbContext(string[] args) => new(EngDb.Design<EsgDbContext>(EsgDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create CcDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class CcDbContextFactory : IDesignTimeDbContextFactory<CcDbContext> { public CcDbContext CreateDbContext(string[] args) => new(EngDb.Design<CcDbContext>(CcDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create PrxDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class PrxDbContextFactory : IDesignTimeDbContextFactory<PrxDbContext> { public PrxDbContext CreateDbContext(string[] args) => new(EngDb.Design<PrxDbContext>(PrxDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create McDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class McDbContextFactory : IDesignTimeDbContextFactory<McDbContext> { public McDbContext CreateDbContext(string[] args) => new(EngDb.Design<McDbContext>(McDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create RrDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RrDbContextFactory : IDesignTimeDbContextFactory<RrDbContext> { public RrDbContext CreateDbContext(string[] args) => new(EngDb.Design<RrDbContext>(RrDbContext.Schema)); }
