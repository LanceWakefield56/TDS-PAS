using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Identity;

/// <summary>Identity database context (schema "identity").</summary>
public sealed class PasIdentityDbContext(DbContextOptions<PasIdentityDbContext> options)
    : IdentityDbContext<PasUser, PasRole, Guid>(options)
{
    public const string Schema = "identity";

    public DbSet<BreakGlassGrant> BreakGlassGrants => Set<BreakGlassGrant>();

    private static readonly IServiceProvider V3Services = new ServiceCollection()
        .Configure<IdentityOptions>(o => o.Stores.SchemaVersion = IdentitySchemaVersions.Version3)
        .BuildServiceProvider();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Identity picks its table layout from IdentityOptions in the application services; a context built
        // without them (design time, some tests) would otherwise miss the passkeys table.
        var core = optionsBuilder.Options.FindExtension<Microsoft.EntityFrameworkCore.Infrastructure.CoreOptionsExtension>();
        if (core?.ApplicationServiceProvider is null) optionsBuilder.UseApplicationServiceProvider(V3Services);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite (used only for fast tests) cannot compare or sort DateTimeOffset; store as sortable binary there.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    /// <summary>0.86.0: schema version 3 (passkeys) also at design time and in tests that build the context directly.</summary>
    protected override Version SchemaVersion => IdentitySchemaVersions.Version3;

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(Schema);
        // 0.86.0: schema version 3 shortens some key columns and PhoneNumber; keep the existing columns as they are
        // (shrinking primary-key columns on a live database is risky and gains nothing).
        b.Entity<IdentityUserToken<Guid>>(e => { e.Property(x => x.LoginProvider).Metadata.SetMaxLength(null); e.Property(x => x.Name).Metadata.SetMaxLength(null); });
        b.Entity<IdentityUserLogin<Guid>>(e => { e.Property(x => x.LoginProvider).Metadata.SetMaxLength(null); e.Property(x => x.ProviderKey).Metadata.SetMaxLength(null); });
        b.Entity<PasUser>().Property(x => x.PhoneNumber).Metadata.SetMaxLength(null);
        // 0.10.1: indexes on lookup columns and referential integrity within the schema.
        b.Entity<BreakGlassGrant>().HasIndex(x => x.PatientId);

        b.Entity<PasUser>(e =>
        {
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.Property(x => x.HpiCpn).HasMaxLength(20);
        });
        b.Entity<PasRole>(e => e.Property(x => x.Description).HasMaxLength(500));
        b.Entity<BreakGlassGrant>(e =>
        {
            e.Property(x => x.PatientId).HasMaxLength(100);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.ReviewedBy).HasMaxLength(100);
            e.Property(x => x.ReviewNotes).HasMaxLength(1000);
            e.Property(x => x.ReviewStatus).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.UserId, x.PatientId, x.ExpiresAt });
            e.HasIndex(x => x.ReviewStatus);
        });
    }
}

/// <summary>Design-time factory for migrations only.</summary>
public sealed class PasIdentityDbContextFactory : IDesignTimeDbContextFactory<PasIdentityDbContext>
{
    public PasIdentityDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PasIdentityDbContext>()
            .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PasIdentityDbContext.Schema))
            .Options);
}
