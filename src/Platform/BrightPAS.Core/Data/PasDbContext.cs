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
    public DbSet<Resilience.RecoverySystem> RecoverySystems => Set<Resilience.RecoverySystem>(); // 0.85.0
    public DbSet<Resilience.RecoveryIncident> RecoveryIncidents => Set<Resilience.RecoveryIncident>();
    public DbSet<Resilience.RecoveryEvent> RecoveryEvents => Set<Resilience.RecoveryEvent>();
    public DbSet<Resilience.RestoreDrill> RestoreDrills => Set<Resilience.RestoreDrill>();
    public DbSet<Resilience.AlertRule> AlertRules => Set<Resilience.AlertRule>();
    public DbSet<Access.StaffCredential> StaffCredentials => Set<Access.StaffCredential>(); // 0.86.0
    public DbSet<Access.AccessReview> AccessReviews => Set<Access.AccessReview>();
    public DbSet<Access.AccessReviewItem> AccessReviewItems => Set<Access.AccessReviewItem>();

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
        // 0.85.0 (ADR 0102): resilience – recovery order, recoveries, drills, alert rules.
        b.Entity<Resilience.RecoverySystem>(e =>
        {
            e.ToTable("RecoverySystems");
            e.Property(x => x.Kind).HasMaxLength(10); e.Property(x => x.Name).HasMaxLength(120); e.Property(x => x.Owner).HasMaxLength(120);
            e.Property(x => x.Fallback).HasMaxLength(1000); e.Property(x => x.Routes).HasMaxLength(1000); e.Property(x => x.Status).HasMaxLength(12);
            e.Property(x => x.StatusBy).HasMaxLength(100); e.HasIndex(x => x.Order);
        });
        b.Entity<Resilience.RecoveryIncident>(e =>
        {
            e.ToTable("RecoveryIncidents");
            e.Property(x => x.Number).HasMaxLength(12); e.Property(x => x.Title).HasMaxLength(200); e.Property(x => x.Kind).HasMaxLength(20);
            e.Property(x => x.StartedBy).HasMaxLength(100); e.Property(x => x.EndedBy).HasMaxLength(100); e.Property(x => x.Summary).HasMaxLength(2000);
            e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.StartedAt);
        });
        b.Entity<Resilience.RecoveryEvent>(e =>
        {
            e.ToTable("RecoveryEvents");
            e.Property(x => x.Kind).HasMaxLength(12); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.IncidentId, x.At });
            e.HasOne<Resilience.RecoveryIncident>().WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Resilience.RestoreDrill>(e =>
        {
            e.ToTable("RestoreDrills");
            e.Property(x => x.Kind).HasMaxLength(40); e.Property(x => x.By).HasMaxLength(100); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.StartedAt);
        });
        b.Entity<Resilience.AlertRule>(e =>
        {
            e.ToTable("AlertRules");
            e.Property(x => x.Name).HasMaxLength(120); e.Property(x => x.Metric).HasMaxLength(80); e.Property(x => x.Op).HasMaxLength(2);
            e.Property(x => x.Severity).HasMaxLength(10);
        });
        // 0.86.0 (ADR 0103): smart cards / badges and access reviews.
        b.Entity<Access.StaffCredential>(e =>
        {
            e.ToTable("StaffCredentials");
            e.Property(x => x.Kind).HasMaxLength(10); e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.ValueHash).HasMaxLength(64);
            e.Property(x => x.Hint).HasMaxLength(8); e.Property(x => x.PinHash).HasMaxLength(200); e.Property(x => x.Label).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasIndex(x => new { x.Kind, x.ValueHash }).IsUnique(); e.HasIndex(x => x.UserName);
        });
        b.Entity<Access.AccessReview>(e =>
        {
            e.ToTable("AccessReviews");
            e.Property(x => x.Number).HasMaxLength(12); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.Scope).HasMaxLength(12);
            e.Property(x => x.StartedBy).HasMaxLength(100); e.Property(x => x.Status).HasMaxLength(10); e.Property(x => x.ClosedBy).HasMaxLength(100);
            e.HasIndex(x => x.Number).IsUnique();
        });
        b.Entity<Access.AccessReviewItem>(e =>
        {
            e.ToTable("AccessReviewItems");
            e.Property(x => x.UserName).HasMaxLength(100); e.Property(x => x.DisplayName).HasMaxLength(200); e.Property(x => x.Roles).HasMaxLength(1000);
            e.Property(x => x.Reviewer).HasMaxLength(100); e.Property(x => x.Decision).HasMaxLength(12); e.Property(x => x.RemoveRoles).HasMaxLength(1000);
            e.Property(x => x.Note).HasMaxLength(500); e.Property(x => x.DecidedBy).HasMaxLength(100);
            e.HasIndex(x => new { x.ReviewId, x.UserName }).IsUnique();
            e.HasOne<Access.AccessReview>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Cascade);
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
