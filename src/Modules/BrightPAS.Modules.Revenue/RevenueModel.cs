using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Revenue;

/// <summary>
/// Revenue cycle by country (0.60.0, ADR 0077). Payers and fee schedules per country (New Zealand, Australia, United Kingdom, United States),
/// charge capture with diagnosis codes and the clinician's provider number, claims checked against the country's rules and sent as a file
/// in that country's format (US X12 837P, Australian Medicare/insurer claim file, UK and NZ insurer files), remittances read back (US X12 835
/// or a CSV), a denials worklist with reason codes (resubmit, appeal, write off, move to the patient), accounts receivable ageing and
/// timely-filing warnings. NZ billing (estimates and invoices) is unchanged; this module is off unless licensed.
/// </summary>
public sealed class RevenueModule : IPasModule
{
    public const string Id = "revenue";
    public ModuleManifest Manifest { get; } = new(Id, "Revenue cycle", typeof(RevenueModule).Assembly.GetName().Version ?? new Version(0, 0),
        RcmDbContext.Schema, [], "Payers and fee schedules per country, charge capture, claims files (US 837P, AU Medicare, UK/NZ insurers), remittances, denials and receivables ageing.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RcmDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RcmDbContext.Schema));
        services.AddScoped<RevenueService>();
    }
}

/// <summary>Choices for RcmPayer.Kind and PayerInput.Kind.</summary>
public enum PayerKind { Government = 1, Insurer = 2, Accident = 3, Employer = 4, Other = 5 }
/// <summary>File format a payer receives claims in.</summary>
public enum ClaimFormat { Csv = 1, AuMedicare = 2, UsX12837P = 3 }
/// <summary>Choices for RcmCharge.Status.</summary>
public enum ChargeStatus { Open = 1, Claimed = 2, Paid = 3, Denied = 4, WrittenOff = 5, PatientPays = 6 }
/// <summary>Draft → Submitted (in a batch file) → Paid / PartPaid / Denied; a denied claim can be Resubmitted, Appealed, WrittenOff or moved to the patient.</summary>
public enum ClaimStatus { Draft = 1, Submitted = 2, Paid = 3, PartPaid = 4, Denied = 5, Appealed = 6, WrittenOff = 7, PatientPays = 8 }

/// <summary>An organisation that pays claims, with its rules.</summary>
public sealed class RcmPayer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Country { get; set; }
    public PayerKind Kind { get; set; }
    public ClaimFormat Format { get; set; }
    /// <summary>The payer's own identifier (e.g. X12 payer ID).</summary>
    public string? PayerNumber { get; set; }
    /// <summary>Days after the service a claim is accepted.</summary>
    public int TimelyFilingDays { get; set; } = 90;
    /// <summary>The member number is the national health number (Medicare AU/US, NHS…) and is checked as one.</summary>
    public bool MemberIsNationalId { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>The price of a service for a payer.</summary>
public sealed class RcmFee
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Country { get; set; }
    /// <summary>MBS, CPT, HCPCS, NZ, GB (insurer code) or LOCAL.</summary>
    public required string CodeSystem { get; set; }
    public required string Code { get; set; }
    public required string Description { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A charge captured for a patient, ready to claim.</summary>
public sealed class RcmCharge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public Guid PayerId { get; set; }
    public Guid FeeId { get; set; }
    /// <summary>Date of the service.</summary>
    public DateOnly ServiceDate { get; set; }
    /// <summary>How many.</summary>
    public int Units { get; set; } = 1;
    public decimal Amount { get; set; }
    /// <summary>ICD-10 codes, comma separated (up to 4).</summary>
    public string? Diagnoses { get; set; }
    public string? Clinician { get; set; }
    /// <summary>Clinician's provider number (US NPI, AU provider number…).</summary>
    public string? ProviderNumber { get; set; }
    /// <summary>Patient's member number with the payer.</summary>
    public string? MemberNumber { get; set; }
    public ChargeStatus Status { get; set; } = ChargeStatus.Open;
    /// <summary>The claim it went on.</summary>
    public Guid? ClaimId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

/// <summary>A claim to a payer in the revenue cycle.</summary>
public sealed class RcmClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public Guid PayerId { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Draft;
    public decimal Total { get; set; }
    /// <summary>Amount paid.</summary>
    public decimal Paid { get; set; }
    /// <summary>Amount written off under the contract.</summary>
    public decimal Adjusted { get; set; }
    /// <summary>Patient's member number with the payer.</summary>
    public string? MemberNumber { get; set; }
    /// <summary>The file it was sent in.</summary>
    public Guid? BatchId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? SettledAt { get; set; }
    public string? DenialCode { get; set; }
    /// <summary>Why the payer refused it.</summary>
    public string? DenialText { get; set; }
    public string? Notes { get; set; }
    /// <summary>How many times it was sent.</summary>
    public int Submissions { get; set; }
}

/// <summary>A file of claims sent to a payer.</summary>
public sealed class RcmBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PayerId { get; set; }
    /// <summary>File format.</summary>
    public ClaimFormat Format { get; set; }
    /// <summary>Number of claims.</summary>
    public int Claims { get; set; }
    public decimal Total { get; set; }
    public required string FileName { get; set; }
    public required string Content { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string CreatedBy { get; set; }
}

/// <summary>Settings and next numbers for the revenue cycle (one row).</summary>
public sealed class RcmSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Next claim number.</summary>
    public int NextClaim { get; set; } = 1;
    /// <summary>Next batch number.</summary>
    public int NextBatch { get; set; } = 1;
    /// <summary>Organisation's billing identifier (US billing NPI, AU provider/location, insurer provider ID).</summary>
    public string? BillingNumber { get; set; }
    /// <summary>Name of the hospital on claims.</summary>
    public string? BillingName { get; set; }
    /// <summary>US: the organisation's tax ID (EIN), needed in 837P files.</summary>
    public string? TaxId { get; set; }
    /// <summary>Warn when a charge is this many days from its payer's timely-filing limit.</summary>
    public int FilingWarnDays { get; set; } = 14;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Database tables of the Revenue cycle module and how they are stored (keys, lengths, indexes).</summary>
public sealed class RcmDbContext(DbContextOptions<RcmDbContext> options) : DbContext(options)
{
    public const string Schema = "rcm";
    public DbSet<RcmPayer> Payers => Set<RcmPayer>();
    public DbSet<RcmFee> Fees => Set<RcmFee>();
    public DbSet<RcmCharge> Charges => Set<RcmCharge>();
    public DbSet<RcmClaim> Claims => Set<RcmClaim>();
    public DbSet<RcmBatch> Batches => Set<RcmBatch>();
    public DbSet<RcmSettings> Settings => Set<RcmSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RcmPayer>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Country).HasMaxLength(2);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.PayerNumber).HasMaxLength(40);
        });
        b.Entity<RcmFee>(e =>
        {
            e.HasIndex(x => new { x.Country, x.CodeSystem, x.Code }).IsUnique();
            e.Property(x => x.Country).HasMaxLength(2);
            e.Property(x => x.CodeSystem).HasMaxLength(10);
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Description).HasMaxLength(200);
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.Currency).HasMaxLength(3);
        });
        b.Entity<RcmCharge>(e =>
        {
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => new { x.Status, x.ServiceDate });
            e.HasIndex(x => x.ClaimId);
            e.HasOne<RcmPayer>().WithMany().HasForeignKey(x => x.PayerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RcmFee>().WithMany().HasForeignKey(x => x.FeeId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.Diagnoses).HasMaxLength(60);
            e.Property(x => x.Clinician).HasMaxLength(150);
            e.Property(x => x.ProviderNumber).HasMaxLength(20);
            e.Property(x => x.MemberNumber).HasMaxLength(40);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<RcmClaim>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => new { x.Status, x.SubmittedAt });
            e.HasOne<RcmPayer>().WithMany().HasForeignKey(x => x.PayerId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Total).HasPrecision(12, 2);
            e.Property(x => x.Paid).HasPrecision(12, 2);
            e.Property(x => x.Adjusted).HasPrecision(12, 2);
            e.Property(x => x.MemberNumber).HasMaxLength(40);
            e.Property(x => x.DenialCode).HasMaxLength(20);
            e.Property(x => x.DenialText).HasMaxLength(300);
            e.Property(x => x.Notes).HasMaxLength(4000);
        });
        b.Entity<RcmBatch>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasOne<RcmPayer>().WithMany().HasForeignKey(x => x.PayerId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Total).HasPrecision(12, 2);
            e.Property(x => x.FileName).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
        });
        b.Entity<RcmSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.BillingNumber).HasMaxLength(20);
            e.Property(x => x.BillingName).HasMaxLength(150);
            e.Property(x => x.TaxId).HasMaxLength(20);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasData(new RcmSettings { Id = 1 });
        });
    }
}

/// <summary>Lets the dotnet ef tool create RcmDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RcmDbContextFactory : IDesignTimeDbContextFactory<RcmDbContext>
{
    public RcmDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<RcmDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", RcmDbContext.Schema)).Options);
}
