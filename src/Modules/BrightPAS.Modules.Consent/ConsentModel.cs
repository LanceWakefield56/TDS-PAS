using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;
using BrightPAS.Modules.Theatre;

namespace BrightPAS.Modules.Consent;

/// <summary>
/// E-consent with patient education (0.29.0, ADR 0042). TDS keeps procedure information sheets (what the operation is, benefits, risks with how
/// often they happen, alternatives, what happens without treatment, getting ready, recovery, videos and web pages), versioned and approved by a
/// clinician. For each booking the surgeon's team prepares a consent from the sheet (adding risks that apply to this patient) and sends the patient
/// a secret link (date of birth as a second factor). The patient reads each section, can ask the surgeon a question, and signs (themselves, or a
/// parent / guardian / welfare guardian / EPOA attorney), with an interpreter recorded if one helped. A signed PDF is filed in the patient record.
/// What the patient signs at home is the pre-admission consent (preliminary). On admission the surgeon or clinician goes through it with the patient,
/// the patient signs again, and the consent is confirmed, which ticks the theatre "consent" check (0.53.0). Paper consent can be scanned in instead.
/// The patient can withdraw at any time before surgery. BrightPAS records consent; the surgeon remains responsible for the consent discussion.
/// </summary>
public sealed class ConsentModule : IPasModule
{
    public const string Id = "consent";
    public ModuleManifest Manifest { get; } = new(Id, "E-consent and patient education", typeof(ConsentModule).Assembly.GetName().Version ?? new Version(0, 0),
        ConsentDbContext.Schema, ["theatre", "reminders"], "Procedure information sheets, consent sent to the patient by a secure link, signed online or on paper, confirmed on the day.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<ConsentDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, ConsentDbContext.Schema));
        services.AddScoped<ConsentSheetService>();
        services.AddScoped<ConsentService>();
    }
}

/// <summary>Draft: being written. Published: the one in use (one per code). Retired: replaced or withdrawn; kept because signed consents refer to it.</summary>
public enum SheetStatus { Draft = 1, Published = 2, Retired = 3 }

/// <summary>How often a risk happens, in the words the Royal Colleges use (with the numbers shown to the patient).</summary>
public enum RiskFrequency { Common = 1, Uncommon = 2, Rare = 3, VeryRare = 4 }

/// <summary>A procedure information sheet (one version). The text the patient reads before they sign.</summary>
public sealed class ConsentSheet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Groups the versions of one sheet, e.g. LAPCHOLE.</summary>
    public string Code { get; set; } = "";
    public int Version { get; set; } = 1;
    public SheetStatus Status { get; set; } = SheetStatus.Draft;
    public string Name { get; set; } = "";
    /// <summary>Words that pick this sheet for a booking's procedure (comma separated, any one matches), e.g. "cholecystectomy, gallbladder".</summary>
    public string? ProcedureWords { get; set; }
    /// <summary>What the procedure is.</summary>
    public string About { get; set; } = "";
    /// <summary>Expected benefits.</summary>
    public string Benefits { get; set; } = "";
    /// <summary>Other choices.</summary>
    public string Alternatives { get; set; } = "";
    /// <summary>What may happen without treatment.</summary>
    public string NoTreatment { get; set; } = "";
    /// <summary>What the patient is told about the anaesthetic.</summary>
    public string? Anaesthetic { get; set; }
    /// <summary>How to get ready.</summary>
    public string? Preparation { get; set; }
    /// <summary>What to expect afterwards.</summary>
    public string? Recovery { get; set; }
    public List<SheetRisk> Risks { get; set; } = [];
    public List<SheetLink> Links { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public string? ApprovalNote { get; set; }
    public DateTimeOffset? RetiredAt { get; set; }
}

/// <summary>One risk listed on an information sheet.</summary>
public sealed class SheetRisk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SheetId { get; set; }
    public int Order { get; set; }
    public string Text { get; set; } = "";
    public RiskFrequency Frequency { get; set; }
    /// <summary>A serious risk (death, disability, further surgery) – always shown, even when rare.</summary>
    public bool Serious { get; set; }
}

/// <summary>A video or web page the patient can watch or read (opens outside BrightPAS).</summary>
public sealed class SheetLink
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SheetId { get; set; }
    public int Order { get; set; }
    public string Title { get; set; } = "";
    /// <summary>Web address.</summary>
    public string Url { get; set; } = "";
}

/// <summary>
/// Draft: prepared, not sent. Sent: the patient has the link. Signed: the pre-admission consent – the patient (or their representative) signed
/// before coming in, online or on paper; it is preliminary. Confirmed: confirmed on admission – the surgeon or clinician went through it with the
/// patient on the day and the patient signed again (0.53.0). Withdrawn: the patient withdrew consent, or staff cancelled it.
/// </summary>
public enum ConsentStatus { Draft = 1, Sent = 2, Signed = 3, Confirmed = 4, Withdrawn = 5 }

/// <summary>Choices for ConsentRecord.Method.</summary>
public enum ConsentMethod { Online = 1, Paper = 2 }

/// <summary>Who signed. Under-16s and people who cannot consent are signed for by a representative (NZ Code of Rights, right 7).</summary>
public enum SignerKind { Patient = 1, Parent = 2, WelfareGuardian = 3, Epoa = 4, Other = 5 }

/// <summary>Consent for one booking.</summary>
public sealed class ConsentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    /// <summary>Theatre booking (theatre.Bookings).</summary>
    public Guid BookingId { get; set; }
    public Guid SheetId { get; set; }
    public ConsentStatus Status { get; set; } = ConsentStatus.Draft;
    public ConsentMethod Method { get; set; } = ConsentMethod.Online;
    public string Procedure { get; set; } = "";
    /// <summary>Side of the body.</summary>
    public Laterality Laterality { get; set; }
    /// <summary>Surgeon or endoscopist doing the procedure (core.Clinicians).</summary>
    public Guid? ClinicianId { get; set; }
    /// <summary>Clinician who takes the consent.</summary>
    public string? ClinicianName { get; set; }
    /// <summary>The sheet as the patient saw it (JSON): later edits to the sheet never change a consent.</summary>
    public string Snapshot { get; set; } = "";
    /// <summary>Risks that apply to this patient in particular (one per line), added by the surgeon's team.</summary>
    public string? ExtraRisks { get; set; }
    /// <summary>Message shown to the patient with the information sheet.</summary>
    public string? NoteToPatient { get; set; }

    // Secure link.
    public string? TokenHash { get; set; }
    /// <summary>When the patient's link was last sent.</summary>
    public DateTimeOffset? LinkSentAt { get; set; }
    /// <summary>When the link stops working.</summary>
    public DateTimeOffset? LinkExpiresAt { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
    /// <summary>Sections the patient marked as read (comma separated keys).</summary>
    public string? SectionsRead { get; set; }

    // Signature.
    /// <summary>Who signed: the patient or someone for them.</summary>
    public SignerKind? Signer { get; set; }
    /// <summary>Name of the person who signed.</summary>
    public string? SignerName { get; set; }
    /// <summary>Relationship to the patient when signing for them.</summary>
    public string? SignerRelationship { get; set; }
    /// <summary>Interpreter who helped.</summary>
    public string? Interpreter { get; set; }
    /// <summary>Drawn signature (PNG), encrypted like patient documents.</summary>
    public byte[]? SignatureImage { get; set; }
    public DateTimeOffset? SignedAt { get; set; }
    public string? SignedBy { get; set; }
    /// <summary>The signed PDF filed in the patient record (patients.Documents).</summary>
    public Guid? DocumentId { get; set; }

    // On the day.
    public DateTimeOffset? ConfirmedAt { get; set; }
    public string? ConfirmedBy { get; set; }
    /// <summary>Note written when the clinician confirmed.</summary>
    public string? ConfirmNote { get; set; }
    /// <summary>0.53.0: on admission the patient (or their representative) signs again. Who signed on the day.</summary>
    public string? AdmissionSignerName { get; set; }
    /// <summary>0.53.0: the signature drawn on admission (PNG), encrypted like patient documents.</summary>
    public byte[]? AdmissionSignature { get; set; }
    /// <summary>0.53.0: the patient signed a printed copy on admission instead of drawing on the screen (scan it into the record).</summary>
    public bool AdmissionSignedOnPaper { get; set; }
    /// <summary>0.53.0: the clinician doing the procedure who went through the consent with the patient (NZ: the performing clinician is responsible).</summary>
    public string? AdmissionClinician { get; set; }
    /// <summary>0.53.0: what was gone through on admission (comma separated keys from <see cref="AdmissionItems"/>).</summary>
    public string? AdmissionItemsCovered { get; set; }
    /// <summary>Interpreter who helped on admission.</summary>
    public string? AdmissionInterpreter { get; set; }
    /// <summary>0.53.0: students or observers – true agreed, false declined, null not asked / none present.</summary>
    public bool? ObserversAgreed { get; set; }
    /// <summary>0.53.0: what the patient wants done with any tissue removed (dispose, return, keep for tests…).</summary>
    public string? TissueWish { get; set; }

    // 0.53.0: the anaesthetist's own consent discussion (separate from the surgeon's).
    /// <summary>User who confirmed the anaesthetic consent.</summary>
    public string? AnaestheticConfirmedBy { get; set; }
    /// <summary>Anaesthetist who took the anaesthetic consent.</summary>
    public string? AnaesthetistName { get; set; }
    /// <summary>When the anaesthetic consent was confirmed.</summary>
    public DateTimeOffset? AnaestheticConfirmedAt { get; set; }
    /// <summary>Note about the anaesthetic consent.</summary>
    public string? AnaestheticNote { get; set; }

    public DateTimeOffset? WithdrawnAt { get; set; }
    public string? WithdrawnBy { get; set; }
    public string? WithdrawnReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<ConsentQuestion> Questions { get; set; } = [];
}

/// <summary>A question from the patient and the answer from the surgeon's team (shown to the patient when they open the link again).</summary>
public sealed class ConsentQuestion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsentId { get; set; }
    public string Text { get; set; } = "";
    public DateTimeOffset AskedAt { get; set; }
    /// <summary>The clinician's answer.</summary>
    public string? Answer { get; set; }
    public DateTimeOffset? AnsweredAt { get; set; }
    public string? AnsweredBy { get; set; }
}

/// <summary>Settings for e-consent (one row).</summary>
public sealed class ConsentSettings
{
    public int Id { get; set; } = 1;
    public int NextNumber { get; set; } = 1;
    /// <summary>The address patients use to open links from outside, e.g. https://portal.tasmandaysurgery.co.nz.</summary>
    public string? PublicUrl { get; set; }
    /// <summary>Days a patient's link works.</summary>
    public int LinkDays { get; set; } = 14;
    /// <summary>Off by default: a theatre booking cannot be confirmed until the consent is signed.</summary>
    public bool RequireBeforeConfirm { get; set; }
    /// <summary>0.53.0, off by default: a patient cannot go into theatre until the consent is confirmed on admission (otherwise the theatre list warns).</summary>
    public bool RequireConfirmBeforeTheatre { get; set; }
    /// <summary>0.53.0: what must be gone through on admission (comma separated keys). Default: NZ Code of Rights, right 6. Change per country.</summary>
    public string AdmissionItems { get; set; } = BrightPAS.Modules.Consent.AdmissionItems.Default;
    /// <summary>0.53.0: flag a pre-admission consent signed fewer than this many days before the procedure (time to think, talk to whānau).</summary>
    public int MinDaysBefore { get; set; } = 1;
    /// <summary>Bookings this many days ahead appear on the "To prepare" list.</summary>
    public int PrepareDaysAhead { get; set; } = 28;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>0.53.0: what the clinician goes through with the patient on admission (NZ Code of Rights, right 6; MCNZ informed consent statement).</summary>
public static class AdmissionItems
{
    public static readonly IReadOnlyList<(string Key, string Label)> All =
    [
        ("condition", "The condition, and what the procedure aims to do"),
        ("options", "Other options, including doing nothing"),
        ("risks", "Benefits, common side effects and serious risks – including risks for this patient"),
        ("recovery", "Recovery and how long things take"),
        ("costs", "Costs the patient will pay"),
        ("who", "Who will do the procedure, and whether students or observers will be there (the patient may decline them)"),
        ("tissue", "What happens to any tissue removed (the patient may ask for it back)"),
        ("questions", "The patient's questions were answered"),
    ];
    public const string Default = "condition,options,risks,recovery,costs,who,tissue,questions";
    public static IReadOnlyList<string> Parse(string? v) => [.. (v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(k => All.Any(a => a.Key == k)).Distinct()];
}

/// <summary>Database tables of the E-consent and patient education module and how they are stored (keys, lengths, indexes).</summary>
public sealed class ConsentDbContext(DbContextOptions<ConsentDbContext> options) : DbContext(options)
{
    public const string Schema = "consent";
    public DbSet<ConsentSheet> Sheets => Set<ConsentSheet>();
    public DbSet<SheetRisk> Risks => Set<SheetRisk>();
    public DbSet<SheetLink> Links => Set<SheetLink>();
    public DbSet<ConsentRecord> Consents => Set<ConsentRecord>();
    public DbSet<ConsentQuestion> Questions => Set<ConsentQuestion>();
    public DbSet<ConsentSettings> Settings => Set<ConsentSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<ConsentSheet>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30);
            e.HasIndex(x => new { x.Code, x.Version }).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Status);
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.ProcedureWords).HasMaxLength(300);
            e.Property(x => x.About).HasMaxLength(4000);
            e.Property(x => x.Benefits).HasMaxLength(4000);
            e.Property(x => x.Alternatives).HasMaxLength(4000);
            e.Property(x => x.NoTreatment).HasMaxLength(4000);
            e.Property(x => x.Anaesthetic).HasMaxLength(4000);
            e.Property(x => x.Preparation).HasMaxLength(4000);
            e.Property(x => x.Recovery).HasMaxLength(4000);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.Property(x => x.ApprovedBy).HasMaxLength(100);
            e.Property(x => x.ApprovalNote).HasMaxLength(500);
            e.HasMany(x => x.Risks).WithOne().HasForeignKey(r => r.SheetId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Links).WithOne().HasForeignKey(r => r.SheetId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<SheetRisk>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(500);
            e.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.SheetId, x.Order });
        });
        b.Entity<SheetLink>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(150);
            e.Property(x => x.Url).HasMaxLength(500);
            e.HasIndex(x => new { x.SheetId, x.Order });
        });
        b.Entity<ConsentRecord>(e =>
        {
            e.ToTable("Consents");
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.BookingId);
            e.HasIndex(x => x.SheetId);
            e.HasIndex(x => x.ClinicianId);
            e.HasIndex(x => x.DocumentId);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Status);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Procedure).HasMaxLength(300);
            e.Property(x => x.Laterality).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ClinicianName).HasMaxLength(150);
            e.Property(x => x.ExtraRisks).HasMaxLength(2000);
            e.Property(x => x.NoteToPatient).HasMaxLength(1000);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash);
            e.Property(x => x.SectionsRead).HasMaxLength(200);
            e.Property(x => x.Signer).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.SignerName).HasMaxLength(150);
            e.Property(x => x.SignerRelationship).HasMaxLength(100);
            e.Property(x => x.Interpreter).HasMaxLength(150);
            e.Property(x => x.SignedBy).HasMaxLength(100);
            e.Property(x => x.ConfirmedBy).HasMaxLength(100);
            e.Property(x => x.ConfirmNote).HasMaxLength(1000);
            e.Property(x => x.AdmissionSignerName).HasMaxLength(150);
            e.Property(x => x.AdmissionClinician).HasMaxLength(150);
            e.Property(x => x.AdmissionItemsCovered).HasMaxLength(300);
            e.Property(x => x.AdmissionInterpreter).HasMaxLength(150);
            e.Property(x => x.TissueWish).HasMaxLength(200);
            e.Property(x => x.AnaestheticConfirmedBy).HasMaxLength(100);
            e.Property(x => x.AnaesthetistName).HasMaxLength(150);
            e.Property(x => x.AnaestheticNote).HasMaxLength(1000);
            e.Property(x => x.WithdrawnBy).HasMaxLength(100);
            e.Property(x => x.WithdrawnReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasOne<ConsentSheet>().WithMany().HasForeignKey(x => x.SheetId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Questions).WithOne().HasForeignKey(q => q.ConsentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ConsentQuestion>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(1000);
            e.Property(x => x.Answer).HasMaxLength(2000);
            e.Property(x => x.AnsweredBy).HasMaxLength(100);
            e.HasIndex(x => new { x.ConsentId, x.AskedAt });
        });
        b.Entity<ConsentSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.PublicUrl).HasMaxLength(300);
            e.Property(x => x.AdmissionItems).HasMaxLength(300); // existing rows get the default list in the migration
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new ConsentSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create ConsentDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class ConsentDbContextFactory : IDesignTimeDbContextFactory<ConsentDbContext>
{
    public ConsentDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ConsentDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", ConsentDbContext.Schema)).Options);
}
