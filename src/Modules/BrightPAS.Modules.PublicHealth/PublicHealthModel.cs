using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.PublicHealth;

/// <summary>
/// Public health, infection prevention and control, and immunisation (0.64.0, ADR 0081). Notifiable diseases are recorded against a list of
/// conditions with how fast the health authority must be told, sent as a file or by hand and tracked to acknowledgement. Infection control
/// keeps organisms (colonised or infected, hospital-acquired or not), isolation with a patient alert, outbreaks and contact tracing from the
/// bed history. Immunisations are recorded (given here or elsewhere) and sent to the national register as a file, with the register's answer
/// read back. Off unless licensed.
/// </summary>
public sealed class PublicHealthModule : IPasModule
{
    public const string Id = "publichealth";
    public ModuleManifest Manifest { get; } = new(Id, "Public health, infection control and immunisation", typeof(PublicHealthModule).Assembly.GetName().Version ?? new Version(0, 0),
        PhDbContext.Schema, [], "Notifiable diseases, infections, isolation, outbreaks, contact tracing and immunisation records with register files.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PhDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PhDbContext.Schema));
        services.AddScoped<PublicHealthService>();
        services.AddScoped<InfectionService>();
        services.AddScoped<ImmunisationService>();
        services.AddScoped<ElectronicReportingService>();
    }
}

/// <summary>How fast the health authority must be told.</summary>
public enum Urgency { Immediate = 1, Within24Hours = 2, Within7Days = 3 }
public enum Precaution { Standard = 1, Contact = 2, Droplet = 3, Airborne = 4 }
public enum NotificationStatus { Draft = 1, Sent = 2, Acknowledged = 3, Withdrawn = 4 }
public enum InfectionKind { Colonised = 1, Infection = 2 }
public enum ContactStatus { ToScreen = 1, Screened = 2, Negative = 3, Positive = 4, NotNeeded = 5 }
public enum RegisterStatus { NotSent = 1, Sent = 2, Accepted = 3, Rejected = 4, NotForRegister = 5 }

/// <summary>A notifiable condition (country list, editable).</summary>
public sealed class PhCondition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public Urgency Urgency { get; set; } = Urgency.Within7Days;
    public Precaution Precaution { get; set; } = Precaution.Standard;
    public bool IsActive { get; set; } = true;
}

/// <summary>A notification of a notifiable disease to the health authority (in NZ the Medical Officer of Health).</summary>
public sealed class PhNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public Guid ConditionId { get; set; }
    /// <summary>Suspected, Probable or Confirmed.</summary>
    public required string Certainty { get; set; }
    public DateOnly? OnsetDate { get; set; }
    public DateTimeOffset DiagnosedAt { get; set; }
    public DateTimeOffset DueBy { get; set; }
    public string? Notes { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Draft;
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? SentBy { get; set; }
    /// <summary>How it was sent: File, Phone, Email, Online form.</summary>
    public string? SentHow { get; set; }
    public string? AuthorityReference { get; set; }
    public DateTimeOffset? AcknowledgedAt { get; set; }
    public string? WithdrawnReason { get; set; }
    /// <summary>0.77.0: where the notification came from: Clinician (typed in) or Lab (found in a lab result).</summary>
    public string Source { get; set; } = "Clinician";
    /// <summary>0.77.0: the lab result it came from (lab number / accession and test), so the same result is never notified twice.</summary>
    public string? SourceRef { get; set; }
}

/// <summary>An organism found in a patient (alert organism or infection).</summary>
public sealed class IcInfection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public required string Organism { get; set; }
    public InfectionKind Kind { get; set; } = InfectionKind.Colonised;
    public bool HospitalAcquired { get; set; }
    public string? Site { get; set; }
    public string? Ward { get; set; }
    public DateTimeOffset DetectedAt { get; set; }
    public Precaution Precaution { get; set; } = Precaution.Standard;
    public DateTimeOffset? IsolationFrom { get; set; }
    public DateTimeOffset? IsolationTo { get; set; }
    /// <summary>The patient alert raised while in isolation (patients.Alerts).</summary>
    public Guid? AlertId { get; set; }
    public DateTimeOffset? ClearedAt { get; set; }
    public string? ClearedReason { get; set; }
    public Guid? OutbreakId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

public sealed class IcOutbreak
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Organism { get; set; }
    public string? Wards { get; set; }
    public DateTimeOffset DeclaredAt { get; set; }
    public required string DeclaredBy { get; set; }
    public string? Actions { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

/// <summary>A patient who shared a ward with an infected patient.</summary>
public sealed class IcContact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InfectionId { get; set; }
    public Guid PatientId { get; set; }
    public required string Where { get; set; }
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public ContactStatus Status { get; set; } = ContactStatus.ToScreen;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>A vaccine in the catalogue.</summary>
public sealed class ImmVaccine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Protects { get; set; }
    public int Doses { get; set; } = 1;
    public bool IsActive { get; set; } = true;
}

public sealed class ImmRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid VaccineId { get; set; }
    public int Dose { get; set; } = 1;
    public DateOnly GivenOn { get; set; }
    public string? Batch { get; set; }
    public DateOnly? Expiry { get; set; }
    /// <summary>Left arm, Right arm, Left thigh, Right thigh, Oral, Nasal.</summary>
    public string? Site { get; set; }
    /// <summary>True when given here; false when recorded from elsewhere (for history only, not sent to the register).</summary>
    public bool GivenHere { get; set; } = true;
    public string? GivenBy { get; set; }
    public string? Notes { get; set; }
    public RegisterStatus Register { get; set; } = RegisterStatus.NotSent;
    public string? RegisterReference { get; set; }
    public string? RegisterMessage { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

public sealed class PhSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Who receives notifications (e.g. "Medical Officer of Health, Nelson Marlborough").</summary>
    public string? Authority { get; set; }
    public string? AuthorityPhone { get; set; }
    public string? AuthorityEmail { get; set; }
    /// <summary>National immunisation register name (NIR, AIR, NIMS…).</summary>
    public string Register { get; set; } = "NIR";
    /// <summary>Raise a patient alert when isolation starts (on by default).</summary>
    public bool IsolationAlerts { get; set; } = true;
    /// <summary>0.77.0: look through new lab results every hour and draft a notification for any notifiable organism found (off by default).</summary>
    public bool AutoFromLabs { get; set; }
    /// <summary>0.77.0: electronic report format: HL7v2 (ORU^R01 lab report) or FHIR (R4 bundle).</summary>
    public string ElectronicFormat { get; set; } = "HL7v2";
    /// <summary>0.77.0: last time lab results were looked through.</summary>
    public DateTimeOffset? LabsScannedAt { get; set; }
    public int LastNumber { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class PhDbContext(DbContextOptions<PhDbContext> options) : DbContext(options)
{
    public const string Schema = "ph";
    public DbSet<PhCondition> Conditions => Set<PhCondition>();
    public DbSet<PhNotification> Notifications => Set<PhNotification>();
    public DbSet<IcInfection> Infections => Set<IcInfection>();
    public DbSet<IcOutbreak> Outbreaks => Set<IcOutbreak>();
    public DbSet<IcContact> Contacts => Set<IcContact>();
    public DbSet<ImmVaccine> Vaccines => Set<ImmVaccine>();
    public DbSet<ImmRecord> Immunisations => Set<ImmRecord>();
    public DbSet<PhSettings> Settings => Set<PhSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<PhCondition>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Urgency).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Precaution).HasConversion<string>().HasMaxLength(12);
        });
        b.Entity<PhNotification>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.Status);
            e.HasOne<PhCondition>().WithMany().HasForeignKey(x => x.ConditionId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Certainty).HasMaxLength(12);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(14);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.Property(x => x.SentBy).HasMaxLength(100);
            e.Property(x => x.SentHow).HasMaxLength(20);
            e.Property(x => x.AuthorityReference).HasMaxLength(60);
            e.Property(x => x.WithdrawnReason).HasMaxLength(300);
            e.Property(x => x.Source).HasMaxLength(12).HasDefaultValue("Clinician");
            e.Property(x => x.SourceRef).HasMaxLength(120);
            e.HasIndex(x => x.SourceRef);
        });
        b.Entity<IcInfection>(e =>
        {
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.OutbreakId);
            e.Property(x => x.Organism).HasMaxLength(100);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Site).HasMaxLength(100);
            e.Property(x => x.Ward).HasMaxLength(100);
            e.Property(x => x.Precaution).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.ClearedReason).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasOne<IcOutbreak>().WithMany().HasForeignKey(x => x.OutbreakId).OnDelete(DeleteBehavior.SetNull);
        });
        b.Entity<IcOutbreak>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Organism).HasMaxLength(100);
            e.Property(x => x.Wards).HasMaxLength(300);
            e.Property(x => x.DeclaredBy).HasMaxLength(100);
            e.Property(x => x.ClosedBy).HasMaxLength(100);
            e.Property(x => x.Actions).HasMaxLength(2000);
        });
        b.Entity<IcContact>(e =>
        {
            e.HasIndex(x => new { x.InfectionId, x.PatientId }).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasOne<IcInfection>().WithMany().HasForeignKey(x => x.InfectionId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Where).HasMaxLength(150);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<ImmVaccine>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Protects).HasMaxLength(200);
        });
        b.Entity<ImmRecord>(e =>
        {
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.Register);
            e.HasOne<ImmVaccine>().WithMany().HasForeignKey(x => x.VaccineId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Batch).HasMaxLength(40);
            e.Property(x => x.Site).HasMaxLength(20);
            e.Property(x => x.GivenBy).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.Register).HasConversion<string>().HasMaxLength(14);
            e.Property(x => x.RegisterReference).HasMaxLength(60);
            e.Property(x => x.RegisterMessage).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<PhSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Authority).HasMaxLength(200);
            e.Property(x => x.AuthorityPhone).HasMaxLength(40);
            e.Property(x => x.AuthorityEmail).HasMaxLength(200);
            e.Property(x => x.Register).HasMaxLength(20);
            e.Property(x => x.ElectronicFormat).HasMaxLength(10).HasDefaultValue("HL7v2");
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new PhSettings { Id = 1 });
        });
    }
}

public sealed class PhDbContextFactory : IDesignTimeDbContextFactory<PhDbContext>
{
    public PhDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PhDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", PhDbContext.Schema)).Options);
}
