using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Smart;

// AI and devices (0.83.0, ADR 0100): an AI assistant for the record (summaries, questions, draft notes and orders – clinicians decide),
// smart infusion pump orders with a drug library, alarm routing to staff phones with escalation, and automated dispensing cabinets
// (Omnicell, Pyxis). Each is its own licence.

public sealed class AiAssistModule : IPasModule
{
    public const string Id = "aiassist";
    public ModuleManifest Manifest { get; } = new(Id, "AI assistant", typeof(AiAssistModule).Assembly.GetName().Version ?? new Version(0, 0), AiaDbContext.Schema, [],
        "Summarises a patient's record, answers questions about it with the sources shown, and drafts notes and orders for a clinician to check. Works without any AI (built-in summary), with an on-site model, or with a cloud model that only sees de-identified text.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AiaDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AiaDbContext.Schema));
        services.AddScoped<AiAssistantService>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<IAssistEngine, NoAssistEngine>(services);
    }
}

public sealed class PumpsModule : IPasModule
{
    public const string Id = "pumps";
    public ModuleManifest Manifest { get; } = new(Id, "Smart infusion pumps", typeof(PumpsModule).Assembly.GetName().Version ?? new Version(0, 0), PumpDbContext.Schema, [],
        "A drug library with soft and hard limits, infusion orders worked out to a rate, sent to the pump (HL7 or file) and checked against the library, and pump events read back.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<PumpDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, PumpDbContext.Schema));
        services.AddScoped<PumpService>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<IAlarmSink, NoAlarmSink>(services);
    }
}

public sealed class AlarmsModule : IPasModule
{
    public const string Id = "alarms";
    public ModuleManifest Manifest { get; } = new(Id, "Alarm routing", typeof(AlarmsModule).Assembly.GetName().Version ?? new Version(0, 0), AlmDbContext.Schema, [],
        "Routes alarms from nurse call, pumps and monitors to the right nurse's phone by ward and priority, escalates when nobody answers, and keeps a record of every alarm.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AlmDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AlmDbContext.Schema));
        services.AddScoped<AlarmService>();
    }
}

public sealed class CabinetsModule : IPasModule
{
    public const string Id = "cabinets";
    public ModuleManifest Manifest { get; } = new(Id, "Dispensing cabinets", typeof(CabinetsModule).Assembly.GetName().Version ?? new Version(0, 0), AdcDbContext.Schema, [],
        "Automated dispensing cabinets and pharmacy robots (Omnicell, Pyxis): stock by pocket, removals, returns, waste with a witness, overrides, count discrepancies and refill lists; cabinet files in and patient lists out.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AdcDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AdcDbContext.Schema));
        services.AddScoped<CabinetService>();
    }
}

// ------------------------------------------------------------------ AI assistant
public enum AssistKind { Summary = 1, Question = 2, DraftNote = 3, DraftOrders = 4 }
public enum AssistMode { BuiltIn = 1, OnSite = 2, Cloud = 3 }
public enum AssistStatus { Draft = 1, Accepted = 2, Rejected = 3 }

public sealed class AssistRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public AssistKind Kind { get; set; }
    public string? Question { get; set; }
    public required string Answer { get; set; }
    /// <summary>The record items the answer rests on, as "kind|date|text" lines.</summary>
    public string? Sources { get; set; }
    public int Unsupported { get; set; }
    public required string Engine { get; set; }
    public AssistMode Mode { get; set; }
    public bool DeIdentified { get; set; }
    public AssistStatus Status { get; set; } = AssistStatus.Draft;
    public string? FinalText { get; set; }
    public string? Feedback { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecidedBy { get; set; }
}

public sealed class AiaSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }
public sealed class AiaCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class AiaDbContext(DbContextOptions<AiaDbContext> options) : DbContext(options)
{
    public const string Schema = "aia";
    public DbSet<AssistRequest> Requests => Set<AssistRequest>();
    public DbSet<AiaSetting> Settings => Set<AiaSetting>();
    public DbSet<AiaCounter> Counter => Set<AiaCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SmtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<AssistRequest>(e =>
        {
            e.ToTable("Requests"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.PatientId, x.At });
            e.Property(x => x.Question).HasMaxLength(1000); e.Property(x => x.Answer).HasMaxLength(-1); e.Property(x => x.Sources).HasMaxLength(-1);
            e.Property(x => x.FinalText).HasMaxLength(-1); e.Property(x => x.Feedback).HasMaxLength(1000);
        });
        b.Entity<AiaSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); e.Property(x => x.Value).HasMaxLength(2000); });
        b.Entity<AiaCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new AiaCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ smart pumps
public enum DoseUnit { MlPerHour = 1, McgPerKgPerMin = 2, MgPerHour = 3, UnitsPerHour = 4, McgPerMin = 5, MgPerKgPerHour = 6 }
public enum PumpOrderStatus { Ordered = 1, Sent = 2, Running = 3, Paused = 4, Stopped = 5, Completed = 6, Cancelled = 7 }

public sealed class DrugEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Drug { get; set; }
    public required string CareArea { get; set; }
    /// <summary>Amount per mL in the dose unit's mass (mcg, mg or units); for mL/h entries the concentration is 1.</summary>
    public decimal Concentration { get; set; }
    public required string ConcentrationText { get; set; }
    public DoseUnit Unit { get; set; }
    public decimal? SoftMin { get; set; }
    public decimal? SoftMax { get; set; }
    public decimal? HardMin { get; set; }
    public decimal? HardMax { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class PumpDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Serial { get; set; }
    public required string Model { get; set; }
    public required string Ward { get; set; }
    public string? Bed { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastSeenAt { get; set; }
}

public sealed class PumpOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    public Guid DrugId { get; set; }
    public required string Drug { get; set; }
    public required string ConcentrationText { get; set; }
    public decimal Dose { get; set; }
    public DoseUnit Unit { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal RateMlPerHour { get; set; }
    public decimal VolumeMl { get; set; }
    public required string Ward { get; set; }
    public string? PumpSerial { get; set; }
    public PumpOrderStatus Status { get; set; } = PumpOrderStatus.Ordered;
    public string? LimitWarning { get; set; }
    public string? OverrideReason { get; set; }
    public string? CheckedBy { get; set; }
    public decimal VolumeInfused { get; set; }
    public DateTimeOffset OrderedAt { get; set; }
    public required string OrderedBy { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
}

public sealed class PumpEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OrderId { get; set; }
    public required string PumpSerial { get; set; }
    public DateTimeOffset At { get; set; }
    public required string Kind { get; set; }
    public decimal? Rate { get; set; }
    public decimal? VolumeInfused { get; set; }
    public string? Message { get; set; }
    public bool Mismatch { get; set; }
}

public sealed class PumpCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class PumpDbContext(DbContextOptions<PumpDbContext> options) : DbContext(options)
{
    public const string Schema = "pump";
    public DbSet<DrugEntry> Library => Set<DrugEntry>();
    public DbSet<PumpDevice> Pumps => Set<PumpDevice>();
    public DbSet<PumpOrder> Orders => Set<PumpOrder>();
    public DbSet<PumpEvent> Events => Set<PumpEvent>();
    public DbSet<PumpCounter> Counter => Set<PumpCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SmtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<DrugEntry>(e =>
        {
            e.ToTable("Library"); e.HasIndex(x => new { x.Drug, x.CareArea, x.ConcentrationText });
            foreach (var p in new[] { nameof(DrugEntry.Concentration), nameof(DrugEntry.SoftMin), nameof(DrugEntry.SoftMax), nameof(DrugEntry.HardMin), nameof(DrugEntry.HardMax) }) e.Property(p).HasPrecision(12, 4);
        });
        b.Entity<PumpDevice>(e => { e.ToTable("Pumps"); e.HasIndex(x => x.Serial).IsUnique(); });
        b.Entity<PumpOrder>(e =>
        {
            e.ToTable("Orders"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.PatientId, x.Status }); e.HasIndex(x => x.PumpSerial);
            foreach (var p in new[] { nameof(PumpOrder.Dose), nameof(PumpOrder.WeightKg), nameof(PumpOrder.RateMlPerHour), nameof(PumpOrder.VolumeMl), nameof(PumpOrder.VolumeInfused) }) e.Property(p).HasPrecision(12, 4);
            e.Property(x => x.LimitWarning).HasMaxLength(500); e.Property(x => x.OverrideReason).HasMaxLength(500);
        });
        b.Entity<PumpEvent>(e =>
        {
            e.ToTable("Events"); e.HasIndex(x => new { x.PumpSerial, x.At }); e.HasIndex(x => x.OrderId);
            e.Property(x => x.Rate).HasPrecision(12, 4); e.Property(x => x.VolumeInfused).HasPrecision(12, 4); e.Property(x => x.Message).HasMaxLength(500);
        });
        b.Entity<PumpCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new PumpCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ alarm routing
public enum AlarmSource { NurseCall = 1, Pump = 2, Monitor = 3, Bed = 4, Other = 5 }
public enum AlarmPriority { High = 1, Medium = 2, Low = 3 }
public enum AlarmStatus { Sent = 1, Acknowledged = 2, Escalated = 3, Cleared = 4, NoRoute = 5 }

public sealed class AlarmRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public AlarmSource Source { get; set; }
    /// <summary>Words that must appear in the alarm type (blank = any).</summary>
    public string? TypeContains { get; set; }
    /// <summary>Ward name (blank = every ward).</summary>
    public string? Ward { get; set; }
    public AlarmPriority Priority { get; set; }
    /// <summary>Who gets it first, then second, then third: a role name or "user:&lt;user name&gt;".</summary>
    public required string First { get; set; }
    public string? Second { get; set; }
    public string? Third { get; set; }
    public int EscalateAfterSeconds { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class Alarm
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public AlarmSource Source { get; set; }
    public required string Type { get; set; }
    public required string Ward { get; set; }
    public string? Bed { get; set; }
    public Guid? PatientId { get; set; }
    public string? Device { get; set; }
    public string? Message { get; set; }
    public AlarmPriority Priority { get; set; }
    public Guid? RuleId { get; set; }
    public int Level { get; set; }
    public string? SentTo { get; set; }
    public AlarmStatus Status { get; set; }
    public DateTimeOffset RaisedAt { get; set; }
    public DateTimeOffset? LevelAt { get; set; }
    public DateTimeOffset? AckAt { get; set; }
    public string? AckBy { get; set; }
    public DateTimeOffset? ClearedAt { get; set; }
    public string? ClearedBy { get; set; }
}

public sealed class AlarmDelivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AlarmId { get; set; }
    public int Level { get; set; }
    public required string To { get; set; }
    public DateTimeOffset At { get; set; }
}

public sealed class AlmCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

public sealed class AlmDbContext(DbContextOptions<AlmDbContext> options) : DbContext(options)
{
    public const string Schema = "alm";
    public DbSet<AlarmRule> Rules => Set<AlarmRule>();
    public DbSet<Alarm> Alarms => Set<Alarm>();
    public DbSet<AlarmDelivery> Deliveries => Set<AlarmDelivery>();
    public DbSet<AlmCounter> Counter => Set<AlmCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SmtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<AlarmRule>(e => e.ToTable("Rules"));
        b.Entity<Alarm>(e => { e.ToTable("Alarms"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => new { x.Status, x.RaisedAt }); e.Property(x => x.Message).HasMaxLength(500); });
        b.Entity<AlarmDelivery>(e => { e.ToTable("Deliveries"); e.HasIndex(x => x.AlarmId); });
        b.Entity<AlmCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new AlmCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ dispensing cabinets
public enum CabinetVendor { Omnicell = 1, Pyxis = 2, Swisslog = 3, Other = 4 }
public enum CabinetAction { Remove = 1, Return = 2, Waste = 3, Refill = 4, Count = 5 }

public sealed class Cabinet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Ward { get; set; }
    public CabinetVendor Vendor { get; set; }
    public bool IsRobot { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastFileAt { get; set; }
}

public sealed class CabinetPocket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CabinetId { get; set; }
    public required string Pocket { get; set; }
    public required string Medicine { get; set; }
    public bool Controlled { get; set; }
    public int Par { get; set; }
    public int Stock { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class CabinetTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CabinetId { get; set; }
    public Guid PocketId { get; set; }
    public CabinetAction Action { get; set; }
    public int Quantity { get; set; }
    public Guid? PatientId { get; set; }
    public bool Override { get; set; }
    public string? OverrideReason { get; set; }
    public string? Witness { get; set; }
    public int? Counted { get; set; }
    public int? Expected { get; set; }
    public string? ExternalRef { get; set; }
    public DateTimeOffset At { get; set; }
    public required string By { get; set; }
    public bool Reviewed { get; set; }
    public string? ReviewedBy { get; set; }
    public string? ReviewNote { get; set; }
}

public sealed class AdcDbContext(DbContextOptions<AdcDbContext> options) : DbContext(options)
{
    public const string Schema = "adc";
    public DbSet<Cabinet> Cabinets => Set<Cabinet>();
    public DbSet<CabinetPocket> Pockets => Set<CabinetPocket>();
    public DbSet<CabinetTransaction> Transactions => Set<CabinetTransaction>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => SmtDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Cabinet>(e => { e.ToTable("Cabinets"); e.HasIndex(x => x.Name).IsUnique(); });
        b.Entity<CabinetPocket>(e => { e.ToTable("Pockets"); e.HasIndex(x => new { x.CabinetId, x.Pocket }).IsUnique(); });
        b.Entity<CabinetTransaction>(e =>
        {
            e.ToTable("Transactions"); e.HasIndex(x => new { x.CabinetId, x.At }); e.HasIndex(x => x.ExternalRef);
            e.Property(x => x.OverrideReason).HasMaxLength(500); e.Property(x => x.ReviewNote).HasMaxLength(500);
        });
    }
}

internal static class SmtDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(200);
        foreach (var t in new[] { typeof(AssistKind), typeof(AssistMode), typeof(AssistStatus), typeof(DoseUnit), typeof(PumpOrderStatus), typeof(AlarmSource),
            typeof(AlarmPriority), typeof(AlarmStatus), typeof(CabinetVendor), typeof(CabinetAction) })
            c.Properties(t).HaveConversion<string>().HaveMaxLength(30);
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

public sealed class AiaDbContextFactory : IDesignTimeDbContextFactory<AiaDbContext> { public AiaDbContext CreateDbContext(string[] args) => new(SmtDb.Design<AiaDbContext>(AiaDbContext.Schema)); }
public sealed class PumpDbContextFactory : IDesignTimeDbContextFactory<PumpDbContext> { public PumpDbContext CreateDbContext(string[] args) => new(SmtDb.Design<PumpDbContext>(PumpDbContext.Schema)); }
public sealed class AlmDbContextFactory : IDesignTimeDbContextFactory<AlmDbContext> { public AlmDbContext CreateDbContext(string[] args) => new(SmtDb.Design<AlmDbContext>(AlmDbContext.Schema)); }
public sealed class AdcDbContextFactory : IDesignTimeDbContextFactory<AdcDbContext> { public AdcDbContext CreateDbContext(string[] args) => new(SmtDb.Design<AdcDbContext>(AdcDbContext.Schema)); }
