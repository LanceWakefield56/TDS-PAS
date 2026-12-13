using Microsoft.EntityFrameworkCore;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Organisation;
using BrightPAS.Core.Setup;

namespace BrightPAS.Core.Data;

/// <summary>Core platform database context (schema "core"). Each module has its own schema and context.</summary>
public sealed class PasDbContext(DbContextOptions<PasDbContext> options) : DbContext(options)
{
    public const string Schema = "core";

    public DbSet<Organisation.Organisation> Organisations => Set<Organisation.Organisation>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<StaffSite> StaffSites => Set<StaffSite>(); // 0.68.0
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<SetupState> SetupState => Set<SetupState>();
    public DbSet<LicenceState> LicenceState => Set<LicenceState>();
    public DbSet<ModuleSetupState> ModuleSetup => Set<ModuleSetupState>();
    public DbSet<Clinician> Clinicians => Set<Clinician>();
    public DbSet<ProcedureItem> Procedures => Set<ProcedureItem>();
    public DbSet<SystemSetting> Settings => Set<SystemSetting>();
    public DbSet<KeyEscrowRecord> KeyEscrow => Set<KeyEscrowRecord>();
    public DbSet<Localisation.Translation> Translations => Set<Localisation.Translation>();
    public DbSet<Fhir.FhirClient> FhirClients => Set<Fhir.FhirClient>(); // 0.47.0
    public DbSet<Fhir.FhirToken> FhirTokens => Set<Fhir.FhirToken>();
    public DbSet<Fhir.FhirJti> FhirJtis => Set<Fhir.FhirJti>();
    public DbSet<Cluster.ServerNode> ServerNodes => Set<Cluster.ServerNode>(); // 0.49.0
    public DbSet<Cluster.ClusterLease> ClusterLeases => Set<Cluster.ClusterLease>();
    public DbSet<Cluster.SharedCacheEntry> SharedCache => Set<Cluster.SharedCacheEntry>();
    public DbSet<Privacy.PrivacyRequest> PrivacyRequests => Set<Privacy.PrivacyRequest>(); // 0.50.0

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite (used only for fast tests) cannot compare or sort DateTimeOffset; store as sortable binary there.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        // 0.10.1: indexes on lookup columns and referential integrity within the schema.
        b.Entity<AuditEvent>().HasIndex(x => new { x.UserId, x.OccurredAt });
        b.Entity<AuditEvent>().HasIndex(x => new { x.EntityType, x.EntityId });


        b.Entity<ModuleSetupState>(e =>
        {
            e.HasKey(x => x.ModuleId);
            e.Property(x => x.ModuleId).HasMaxLength(40);
            e.Property(x => x.SetUpBy).HasMaxLength(100);
            e.Property(x => x.SkippedChecks).HasMaxLength(1000);
        });

        b.Entity<SystemSetting>(e =>
        {
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(60);
            e.Property(x => x.Value).HasMaxLength(500);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<Fhir.FhirClient>(e =>
        {
            e.ToTable("FhirClients");
            e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.ClientId).HasMaxLength(64); e.HasIndex(x => x.ClientId).IsUnique();
            e.Property(x => x.SecretHash).HasMaxLength(64); e.Property(x => x.PublicKeyPem).HasMaxLength(4000); e.Property(x => x.Scopes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<Fhir.FhirToken>(e =>
        {
            e.ToTable("FhirTokens"); e.HasKey(x => x.TokenHash);
            e.Property(x => x.TokenHash).HasMaxLength(64); e.Property(x => x.Scopes).HasMaxLength(1000); e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<Fhir.FhirJti>(e =>
        {
            e.ToTable("FhirJtis"); e.HasKey(x => x.Id); e.Property(x => x.Id).HasMaxLength(200); e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<Cluster.ServerNode>(e =>
        {
            e.ToTable("ServerNodes"); e.HasKey(x => x.Name);
            e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Role).HasMaxLength(20); e.Property(x => x.Version).HasMaxLength(40);
        });
        b.Entity<Cluster.ClusterLease>(e =>
        {
            e.ToTable("ClusterLeases"); e.HasKey(x => x.Name);
            e.Property(x => x.Name).HasMaxLength(40); e.Property(x => x.Holder).HasMaxLength(100);
        });
        b.Entity<Cluster.SharedCacheEntry>(e =>
        {
            e.ToTable("SharedCache"); e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(200); e.Property(x => x.Value).HasMaxLength(8000); e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<Privacy.PrivacyRequest>(e =>
        {
            e.ToTable("PrivacyRequests");
            e.Property(x => x.Kind).HasMaxLength(20); e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.RequestedBy).HasMaxLength(200); e.Property(x => x.Details).HasMaxLength(2000);
            e.Property(x => x.ExtensionReason).HasMaxLength(500); e.Property(x => x.Outcome).HasMaxLength(2000);
            e.Property(x => x.CreatedBy).HasMaxLength(100); e.Property(x => x.ClosedBy).HasMaxLength(100);
            e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Status, x.DueOn });
        });
        b.Entity<Localisation.Translation>(e =>
        {
            e.ToTable("Translations");
            e.HasKey(x => new { x.Language, x.TextHash });
            e.Property(x => x.Language).HasMaxLength(16);
            e.Property(x => x.TextHash).HasMaxLength(64);
            e.Property(x => x.Text).HasMaxLength(4000);
            e.Property(x => x.Value).HasMaxLength(4000);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<KeyEscrowRecord>(e =>
        {
            e.ToTable("KeyEscrow");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Fingerprint).HasMaxLength(16);
            e.Property(x => x.SetUpBy).HasMaxLength(100);
        });

        b.Entity<Organisation.Organisation>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.HpiOrganisationId).HasMaxLength(20);
            e.HasMany(x => x.Sites).WithOne().HasForeignKey(x => x.OrganisationId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Site>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.HpiFacilityId).HasMaxLength(20);
            e.Property(x => x.AddressLine1).HasMaxLength(150);
            e.Property(x => x.AddressLine2).HasMaxLength(150);
            e.Property(x => x.Suburb).HasMaxLength(100);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Postcode).HasMaxLength(10);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Code).HasMaxLength(12);
            e.Property(x => x.TimeZone).HasMaxLength(64);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.HasMany(x => x.Facilities).WithOne().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<StaffSite>(e =>
        {
            e.ToTable("StaffSites");
            e.Property(x => x.UserName).HasMaxLength(256);
            e.HasIndex(x => new { x.UserName, x.SiteId }).IsUnique();
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Facility>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.HasMany(x => x.Locations).WithOne().HasForeignKey(x => x.FacilityId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Location>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.FacilityId, x.Code }).IsUnique();
        });

        b.Entity<Clinician>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Specialty).HasMaxLength(100);
            e.Property(x => x.HpiCpn).HasMaxLength(10);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.PracticeName).HasMaxLength(150);
            e.Property(x => x.UserName).HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<ProcedureItem>(e =>
        {
            e.ToTable("Procedures");
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Service).HasMaxLength(20);
            e.Property(x => x.DefaultAnaesthetic).HasMaxLength(20);
            e.Property(x => x.FeeCode).HasMaxLength(20);
        });

        b.Entity<AuditEvent>(e =>
        {
            e.HasKey(x => x.Sequence);
            e.Property(x => x.Sequence).ValueGeneratedNever();
            e.Property(x => x.UserId).HasMaxLength(100);
            e.Property(x => x.Action).HasMaxLength(50);
            e.Property(x => x.EntityType).HasMaxLength(100);
            e.Property(x => x.EntityId).HasMaxLength(100);
            e.Property(x => x.PatientId).HasMaxLength(100);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.Workstation).HasMaxLength(100);
            e.Property(x => x.PreviousHash).HasMaxLength(64);
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.OccurredAt);
        });

        b.Entity<SetupState>(e =>
        {
            e.ToTable("SetupState");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.BootstrapCodeHash).HasMaxLength(200);
            e.Property(x => x.InstalledVersion).HasMaxLength(50);
            e.ToTable(t => t.HasCheckConstraint("CK_SetupState_SingleRow", "[Id] = 1"));
        });

        b.Entity<LicenceState>(e =>
        {
            e.ToTable("LicenceState", t => t.HasCheckConstraint("CK_LicenceState_SingleRow", "[Id] = 1"));
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.LicenceInstalledBy).HasMaxLength(100);
            e.Property(x => x.ActivationError).HasMaxLength(500);
            e.Property(x => x.LastKnownModules).HasMaxLength(500);
        });
    }
}
