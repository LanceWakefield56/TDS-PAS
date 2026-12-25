using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Endoscopy;

/// <summary>
/// Endoscopy reporting and image/video documentation (spec 7.18, ADR 0027) – EndoBASE-style: one procedure per endoscopy booking
/// (gastroscopy, colonoscopy, flexible sigmoidoscopy, bidirectional) with structured terminology (extent, landmarks, Boston Bowel
/// Preparation Scale, withdrawal time, comfort, findings with LA/Prague/Forrest/Mayo grades, polyps with Paris/NICE, technique,
/// retrieval and histology, tattoos, biopsies and therapy, complications), pictures and video from the Olympus tower (DICOM worklist,
/// storage and MPPS, or a capture card in the browser), clinical and patient reports with pictures, and quality indicators (KPIs).
/// </summary>
public sealed class EndoscopyModule : IPasModule
{
    public const string Id = "endoscopy";
    public ModuleManifest Manifest { get; } = new(Id, "Endoscopy", typeof(EndoscopyModule).Assembly.GetName().Version ?? new Version(0, 0),
        EndoDbContext.Schema, [], "Endoscopy reporting, image and video capture from the tower, patient reports and quality indicators.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<EndoDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, EndoDbContext.Schema));
        services.AddScoped<EndoService>();
        services.AddScoped<MediaStore>();
    }
}

/// <summary>Choices for Procedure.Kind and DetailsEdit.Kind.</summary>
public enum ProcedureKind { Gastroscopy = 1, Colonoscopy = 2, FlexibleSigmoidoscopy = 3, Bidirectional = 4 }
/// <summary>Choices for Procedure.Status.</summary>
public enum ProcedureStatus { Planned = 1, InProgress = 2, Completed = 3, Signed = 4 }
/// <summary>Choices for Procedure.Sedation and DetailsEdit.Sedation.</summary>
public enum SedationKind { None = 1, ThroatSpray = 2, Conscious = 3, Propofol = 4, GeneralAnaesthetic = 5 }
/// <summary>Choices for Procedure.UpperExtent and ProcedureEdit.UpperExtent.</summary>
public enum UpperExtent { Oesophagus = 1, Stomach = 2, D1 = 3, D2 = 4, Failed = 5 }
/// <summary>Choices for Procedure.LowerExtent and ProcedureEdit.LowerExtent.</summary>
public enum LowerExtent { Rectum = 1, Sigmoid = 2, Descending = 3, SplenicFlexure = 4, Transverse = 5, HepaticFlexure = 6, Ascending = 7, Caecum = 8, TerminalIleum = 9, Anastomosis = 10 }
/// <summary>Choices for Media.Kind.</summary>
public enum MediaKind { Image = 1, Video = 2 }
/// <summary>Choices for Media.Source.</summary>
public enum MediaSource { CaptureStation = 1, Dicom = 2, Upload = 3 }
/// <summary>Choices for Media.Status.</summary>
public enum MediaStatus { Recording = 1, Ready = 2, Deleted = 3 }

/// <summary>One endoscopy procedure (one theatre/procedure-room booking).</summary>
public sealed class Procedure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookingId { get; set; }
    public Guid PatientId { get; set; }
    public ProcedureKind Kind { get; set; }
    public ProcedureStatus Status { get; set; } = ProcedureStatus.Planned;
    public Guid? EndoscopistId { get; set; }
    /// <summary>Endoscopist.</summary>
    public string? EndoscopistName { get; set; }
    /// <summary>Nurses and assistants.</summary>
    public string? Assistants { get; set; }
    public Guid? UpperScopeId { get; set; }
    public Guid? LowerScopeId { get; set; }
    public Guid? TowerId { get; set; }
    /// <summary>DICOM accession number given to the tower on the worklist (E + yyMMdd + 4 digits).</summary>
    public string AccessionNumber { get; set; } = "";
    /// <summary>DICOM id of the study.</summary>
    public string StudyInstanceUid { get; set; } = "";
    /// <summary>True for the National Bowel Screening Programme.</summary>
    public bool NbspScreening { get; set; }
    /// <summary>Bowel screening number.</summary>
    public string? NbspNumber { get; set; }
    /// <summary>Reason not in the list.</summary>
    public string? OtherIndication { get; set; }
    /// <summary>True when consent was confirmed.</summary>
    public bool ConsentConfirmed { get; set; }
    /// <summary>Kind of sedation.</summary>
    public SedationKind Sedation { get; set; } = SedationKind.Conscious;
    /// <summary>Medicines used for sedation.</summary>
    public string? SedationNotes { get; set; }
    /// <summary>True when CO2 was used instead of air.</summary>
    public bool Co2 { get; set; } = true;
    /// <summary>True when water was used to help insertion.</summary>
    public bool WaterAssisted { get; set; }
    /// <summary>True when a magnetic imager was used.</summary>
    public bool ScopeGuide { get; set; }
    /// <summary>True when the patient was turned.</summary>
    public bool PositionChange { get; set; }
    /// <summary>True when abdominal pressure was used.</summary>
    public bool AbdominalPressure { get; set; }
    // Upper GI
    /// <summary>Start of the gastroscopy.</summary>
    public DateTimeOffset? UpperStartAt { get; set; }
    /// <summary>End of the gastroscopy.</summary>
    public DateTimeOffset? UpperEndAt { get; set; }
    public UpperExtent? UpperExtent { get; set; }
    /// <summary>True when the stomach was viewed in retroflexion.</summary>
    public bool? Retroflexion { get; set; }
    /// <summary>True when all landmarks were photographed.</summary>
    public bool? UpperPhotoDocumentation { get; set; }
    // Lower GI
    public DateTimeOffset? InsertedAt { get; set; }
    /// <summary>When the caecum was reached.</summary>
    public DateTimeOffset? CaecumAt { get; set; }
    /// <summary>When withdrawal began.</summary>
    public DateTimeOffset? WithdrawalStartAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public LowerExtent? LowerExtent { get; set; }
    /// <summary>True when the appendix opening was seen.</summary>
    public bool? AppendicealOrifice { get; set; }
    /// <summary>True when the ileocaecal valve was seen.</summary>
    public bool? IleocaecalValve { get; set; }
    /// <summary>True when the terminal ileum was entered.</summary>
    public bool? TerminalIleum { get; set; }
    /// <summary>True when the caecum was photographed.</summary>
    public bool? CaecumPhotographed { get; set; }
    /// <summary>Boston bowel preparation score, right colon (0 to 3).</summary>
    public int? BbpsRight { get; set; }
    /// <summary>Boston bowel preparation score, transverse colon (0 to 3).</summary>
    public int? BbpsTransverse { get; set; }
    /// <summary>Boston bowel preparation score, left colon (0 to 3).</summary>
    public int? BbpsLeft { get; set; }
    /// <summary>True when the rectum was viewed in retroflexion.</summary>
    public bool? RectalRetroflexion { get; set; }
    /// <summary>Why the caecum was not reached.</summary>
    public string? IncompleteReason { get; set; }
    /// <summary>Modified Gloucester comfort score 1 (comfortable) – 5 (severe discomfort).</summary>
    public int? Comfort { get; set; }
    /// <summary>Complication; see the values.</summary>
    public string Complication { get; set; } = "None";
    /// <summary>What happened.</summary>
    public string? ComplicationDetails { get; set; }
    /// <summary>Diagnosis.</summary>
    public string? Diagnosis { get; set; }
    /// <summary>Recommendations.</summary>
    public string? Recommendations { get; set; }
    /// <summary>Follow-up plan.</summary>
    public string? FollowUp { get; set; }
    /// <summary>Months until the next examination.</summary>
    public int? SurveillanceMonths { get; set; }
    /// <summary>Advice for the patient.</summary>
    public string? PatientAdvice { get; set; }
    /// <summary>DICOM id of the performed procedure step.</summary>
    public string? MppsUid { get; set; }
    /// <summary>Letter (Letters module) that sent the signed report to the GP.</summary>
    public Guid? GpLetterId { get; set; }
    /// <summary>When it was put in a bowel screening export.</summary>
    public DateTimeOffset? NbspExportedAt { get; set; }
    public string? SignedBy { get; set; }
    public DateTimeOffset? SignedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public List<ProcedureIndication> Indications { get; set; } = [];
}

/// <summary>A reason for an endoscopy procedure.</summary>
public sealed class ProcedureIndication { public Guid ProcedureId { get; set; } public string Code { get; set; } = ""; }

/// <summary>A structured finding (oesophagitis, Barrett's, ulcer, diverticulosis …) at a site.</summary>
public sealed class Finding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProcedureId { get; set; }
    public int Number { get; set; }
    /// <summary>Where in the bowel or stomach.</summary>
    public string Site { get; set; } = "";
    public string Kind { get; set; } = "";
    /// <summary>Grade on the scale for this finding.</summary>
    public string? Grade { get; set; }
    /// <summary>Size in mm.</summary>
    public int? SizeMm { get; set; }
    public string? Description { get; set; }
}

/// <summary>A polyp found at endoscopy, how it was removed and its histology.</summary>
public sealed class Polyp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProcedureId { get; set; }
    public int Number { get; set; }
    /// <summary>Bowel segment.</summary>
    public string Site { get; set; } = "";
    /// <summary>Distance from the anus in cm.</summary>
    public int? DistanceCm { get; set; }
    /// <summary>Size in mm.</summary>
    public int SizeMm { get; set; }
    /// <summary>Paris shape class.</summary>
    public string Paris { get; set; } = "";
    /// <summary>NICE surface class.</summary>
    public string? Nice { get; set; }
    /// <summary>JNET surface class.</summary>
    public string? Jnet { get; set; }
    /// <summary>How it was removed.</summary>
    public string Technique { get; set; } = "";
    /// <summary>True when it lifted after injection.</summary>
    public bool? Lifted { get; set; }
    public string Resection { get; set; } = "EnBloc";
    public string Retrieved { get; set; } = "Yes";
    /// <summary>Specimen pot number.</summary>
    public string? Pot { get; set; }
    public string Complete { get; set; } = "Yes";
    /// <summary>Number of clips placed.</summary>
    public int Clips { get; set; }
    /// <summary>True when the site was tattooed.</summary>
    public bool Tattooed { get; set; }
    public string? Notes { get; set; }
    /// <summary>Histology result; see the values.</summary>
    public string? Histology { get; set; }
    public string? Dysplasia { get; set; }
    /// <summary>Notes from the histology report.</summary>
    public string? HistologyNotes { get; set; }
    /// <summary>User who entered the histology.</summary>
    public string? HistologyBy { get; set; }
    /// <summary>When the histology was entered.</summary>
    public DateTimeOffset? HistologyAt { get; set; }
}

/// <summary>An ink mark placed to find a site again.</summary>
public sealed class Tattoo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProcedureId { get; set; }
    /// <summary>Bowel segment.</summary>
    public string Site { get; set; } = "";
    /// <summary>Distance from the anus in cm.</summary>
    public int? DistanceCm { get; set; }
    public string Position { get; set; } = "Distal";
    /// <summary>Ink used.</summary>
    public string Ink { get; set; } = "";
    /// <summary>Volume in mL.</summary>
    public decimal? VolumeMl { get; set; }
    /// <summary>Number of injections.</summary>
    public int? Injections { get; set; }
    /// <summary>The polyp it marks.</summary>
    public Guid? PolypId { get; set; }
    public string? Reason { get; set; }
}

/// <summary>Biopsies and therapy: biopsy, clip, banding, dilatation, APC, injection, haemostasis, foreign body …</summary>
public sealed class Intervention
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProcedureId { get; set; }
    public string Kind { get; set; } = "";
    /// <summary>Where it was done.</summary>
    public string Site { get; set; } = "";
    /// <summary>How many.</summary>
    public int? Count { get; set; }
    /// <summary>Specimen pot number.</summary>
    public string? Pot { get; set; }
    /// <summary>Why it was done.</summary>
    public string? Purpose { get; set; }
    public string? Details { get; set; }
    /// <summary>How it went.</summary>
    public string? Result { get; set; }
}

/// <summary>A picture or video. Files are kept in the endoscopy media folder; the row holds where, a checksum and how it is used.</summary>
public sealed class Media
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ProcedureId { get; set; }
    public Guid? PatientId { get; set; }
    public MediaKind Kind { get; set; }
    public MediaSource Source { get; set; }
    public MediaStatus Status { get; set; } = MediaStatus.Ready;
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Bytes { get; set; }
    public string? Sha256 { get; set; }
    /// <summary>Number of stored pieces of the file.</summary>
    public int Chunks { get; set; }
    public DateTimeOffset CapturedAt { get; set; }
    public string CapturedBy { get; set; } = "";
    /// <summary>Length of the video in seconds.</summary>
    public decimal? DurationSeconds { get; set; }
    /// <summary>Where in the body it was taken.</summary>
    public string? Site { get; set; }
    /// <summary>Caption shown in the report.</summary>
    public string? Caption { get; set; }
    /// <summary>True when printed in the clinical report.</summary>
    public bool InReport { get; set; }
    /// <summary>True when printed in the patient's copy.</summary>
    public bool InPatientReport { get; set; }
    public int Sort { get; set; }
    public Guid? FindingId { get; set; }
    public Guid? PolypId { get; set; }
    public string? SopInstanceUid { get; set; }
    /// <summary>For an annotated copy: the original picture (kept unchanged).</summary>
    public Guid? AnnotatedFromId { get; set; }
    /// <summary>Original file when it was converted for display (e.g. TIFF kept beside the PNG shown).</summary>
    public string? OriginalFileName { get; set; }
    /// <summary>File type before conversion.</summary>
    public string? OriginalContentType { get; set; }
    /// <summary>Patient id in the DICOM file.</summary>
    public string? DicomPatientId { get; set; }
    /// <summary>Patient name in the DICOM file.</summary>
    public string? DicomPatientName { get; set; }
    /// <summary>Accession number in the DICOM file.</summary>
    public string? DicomAccession { get; set; }
    public string? DeletedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    /// <summary>Why it was deleted.</summary>
    public string? DeleteReason { get; set; }
    /// <summary>When a copy was written as an AES-256 encrypted ZIP to the archive folder (network share or USB drive) – 0.20.0.</summary>
    public DateTimeOffset? ArchivedAt { get; set; }
    public string? ArchivedTo { get; set; }
}

/// <summary>Patient-friendly wording used in the patient report (editable by administrators).</summary>
public sealed class AdviceText
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>The text given to the patient.</summary>
    public string Body { get; set; } = "";
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

/// <summary>Database tables of the Endoscopy module and how they are stored (keys, lengths, indexes).</summary>
public sealed class EndoDbContext(DbContextOptions<EndoDbContext> options) : DbContext(options)
{
    public const string Schema = "endo";
    public DbSet<Procedure> Procedures => Set<Procedure>();
    public DbSet<ProcedureIndication> Indications => Set<ProcedureIndication>();
    public DbSet<Finding> Findings => Set<Finding>();
    public DbSet<Polyp> Polyps => Set<Polyp>();
    public DbSet<Tattoo> Tattoos => Set<Tattoo>();
    public DbSet<Intervention> Interventions => Set<Intervention>();
    public DbSet<Media> Media => Set<Media>();
    public DbSet<AdviceText> Advice => Set<AdviceText>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Procedure>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Sedation).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.UpperExtent).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.LowerExtent).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.EndoscopistName).HasMaxLength(100); e.Property(x => x.Assistants).HasMaxLength(200);
            e.Property(x => x.AccessionNumber).HasMaxLength(16); e.Property(x => x.StudyInstanceUid).HasMaxLength(64);
            e.Property(x => x.NbspNumber).HasMaxLength(30); e.Property(x => x.OtherIndication).HasMaxLength(300); e.Property(x => x.SedationNotes).HasMaxLength(200);
            e.Property(x => x.IncompleteReason).HasMaxLength(300); e.Property(x => x.Complication).HasMaxLength(30); e.Property(x => x.ComplicationDetails).HasMaxLength(1000);
            e.Property(x => x.Diagnosis).HasMaxLength(2000); e.Property(x => x.Recommendations).HasMaxLength(2000); e.Property(x => x.FollowUp).HasMaxLength(500);
            e.Property(x => x.PatientAdvice).HasMaxLength(2000); e.Property(x => x.MppsUid).HasMaxLength(64);
            e.Property(x => x.SignedBy).HasMaxLength(100); e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasIndex(x => x.BookingId).IsUnique(); e.HasIndex(x => x.AccessionNumber).IsUnique(); e.HasIndex(x => x.PatientId);
            e.HasIndex(x => new { x.Status, x.Kind }); e.HasIndex(x => x.EndoscopistId);
            e.HasIndex(x => x.UpperScopeId); e.HasIndex(x => x.LowerScopeId); e.HasIndex(x => x.TowerId); e.HasIndex(x => x.GpLetterId);
            e.HasMany(x => x.Indications).WithOne().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ProcedureIndication>(e => { e.ToTable("ProcedureIndications"); e.HasKey(x => new { x.ProcedureId, x.Code }); e.Property(x => x.Code).HasMaxLength(40); });
        b.Entity<Finding>(e =>
        {
            e.Property(x => x.Site).HasMaxLength(40); e.Property(x => x.Kind).HasMaxLength(40); e.Property(x => x.Grade).HasMaxLength(60); e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => new { x.ProcedureId, x.Number }).IsUnique();
            e.HasOne<Procedure>().WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Polyp>(e =>
        {
            e.Property(x => x.Site).HasMaxLength(40); e.Property(x => x.Paris).HasMaxLength(10); e.Property(x => x.Nice).HasMaxLength(10); e.Property(x => x.Jnet).HasMaxLength(10);
            e.Property(x => x.Technique).HasMaxLength(30); e.Property(x => x.Resection).HasMaxLength(20); e.Property(x => x.Retrieved).HasMaxLength(10); e.Property(x => x.Pot).HasMaxLength(20);
            e.Property(x => x.Complete).HasMaxLength(10); e.Property(x => x.Notes).HasMaxLength(500); e.Property(x => x.Histology).HasMaxLength(40); e.Property(x => x.Dysplasia).HasMaxLength(20);
            e.Property(x => x.HistologyNotes).HasMaxLength(500); e.Property(x => x.HistologyBy).HasMaxLength(100);
            e.HasIndex(x => new { x.ProcedureId, x.Number }).IsUnique();
            e.HasOne<Procedure>().WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Tattoo>(e =>
        {
            e.Property(x => x.Site).HasMaxLength(40); e.Property(x => x.Position).HasMaxLength(20); e.Property(x => x.Ink).HasMaxLength(60); e.Property(x => x.Reason).HasMaxLength(300);
            e.Property(x => x.VolumeMl).HasPrecision(5, 1);
            e.HasIndex(x => x.ProcedureId); e.HasIndex(x => x.PolypId);
            e.HasOne<Procedure>().WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Intervention>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(30); e.Property(x => x.Site).HasMaxLength(40); e.Property(x => x.Pot).HasMaxLength(20); e.Property(x => x.Purpose).HasMaxLength(100);
            e.Property(x => x.Details).HasMaxLength(500); e.Property(x => x.Result).HasMaxLength(100);
            e.HasIndex(x => x.ProcedureId);
            e.HasOne<Procedure>().WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Media>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10); e.Property(x => x.Source).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.FileName).HasMaxLength(260); e.Property(x => x.ContentType).HasMaxLength(60); e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.CapturedBy).HasMaxLength(100); e.Property(x => x.DurationSeconds).HasPrecision(9, 1);
            e.Property(x => x.Site).HasMaxLength(40); e.Property(x => x.Caption).HasMaxLength(200);
            e.Property(x => x.SopInstanceUid).HasMaxLength(64); e.Property(x => x.DicomPatientId).HasMaxLength(64); e.Property(x => x.DicomPatientName).HasMaxLength(100); e.Property(x => x.DicomAccession).HasMaxLength(16);
            e.Property(x => x.DeletedBy).HasMaxLength(100); e.Property(x => x.DeleteReason).HasMaxLength(300); e.Property(x => x.ArchivedTo).HasMaxLength(400);
            e.Property(x => x.OriginalFileName).HasMaxLength(260); e.Property(x => x.OriginalContentType).HasMaxLength(60); e.HasIndex(x => x.AnnotatedFromId); e.HasOne<Media>().WithMany().HasForeignKey(x => x.AnnotatedFromId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.ProcedureId, x.Sort }); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.Status);
            e.HasIndex(x => x.SopInstanceUid).IsUnique().HasFilter("[SopInstanceUid] IS NOT NULL");
            e.HasOne<Procedure>().WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Finding>().WithMany().HasForeignKey(x => x.FindingId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Polyp>().WithMany().HasForeignKey(x => x.PolypId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<AdviceText>(e =>
        {
            e.ToTable("AdviceTexts");
            e.Property(x => x.Key).HasMaxLength(40); e.Property(x => x.Title).HasMaxLength(100); e.Property(x => x.Body).HasMaxLength(4000); e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasIndex(x => x.Key).IsUnique();
        });
    }
}

/// <summary>Lets the dotnet ef tool create EndoDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class EndoDbContextFactory : IDesignTimeDbContextFactory<EndoDbContext>
{
    public EndoDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<EndoDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", EndoDbContext.Schema)).Options);
}
