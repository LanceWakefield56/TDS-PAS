using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BrightPas.Accounting;

/// <summary>Every table of the books. One model for both databases; the two classes below only choose the provider and schema.</summary>
public abstract class BooksDb(DbContextOptions options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<JournalEntry> Entries => Set<JournalEntry>();
    public DbSet<JournalLine> Lines => Set<JournalLine>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentLine> DocumentLines => Set<DocumentLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<BankLine> BankLines => Set<BankLine>();
    public DbSet<BankRule> BankRules => Set<BankRule>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptFile> ReceiptFiles => Set<ReceiptFile>();
    public DbSet<ForecastItem> ForecastItems => Set<ForecastItem>();
    public DbSet<Scenario> Scenarios => Set<Scenario>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<MailSettings> Mail => Set<MailSettings>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<RepeatingDocument> Repeating => Set<RepeatingDocument>();
    public DbSet<RepeatingLine> RepeatingLines => Set<RepeatingLine>();
    public DbSet<ReminderSettings> ReminderSettings => Set<ReminderSettings>();
    public DbSet<ReminderSent> RemindersSent => Set<ReminderSent>();
    public DbSet<PaymentRun> PaymentRuns => Set<PaymentRun>();
    public DbSet<PaymentRunItem> PaymentRunItems => Set<PaymentRunItem>();
    public DbSet<FixedAsset> Assets => Set<FixedAsset>();
    public DbSet<AssetDepreciation> Depreciation => Set<AssetDepreciation>();
    public DbSet<PurchaseOrder> Orders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> OrderLines => Set<PurchaseOrderLine>();
    public DbSet<FeedSettings> Feed => Set<FeedSettings>();
    public DbSet<SourceLink> SourceLinks => Set<SourceLink>();
    public DbSet<AuditEvent> Audit => Set<AuditEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(500);
        c.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Account>(e => { e.HasIndex(a => a.Code).IsUnique(); e.Property(a => a.Code).HasMaxLength(20); e.Property(a => a.BankNumber).HasMaxLength(16); });
        b.Entity<Contact>(e => { e.HasIndex(c => c.Name); e.Property(c => c.Name).HasMaxLength(200); e.Property(c => c.BankNumber).HasMaxLength(16); });
        b.Entity<JournalEntry>(e => { e.HasIndex(x => x.Date); e.HasOne<Contact>().WithMany().HasForeignKey(x => x.ContactId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<JournalLine>(e =>
        {
            e.HasOne(l => l.Entry).WithMany(x => x.Lines).HasForeignKey(l => l.JournalEntryId);
            e.HasOne(l => l.Account).WithMany().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Document>(e =>
        {
            e.Property(d => d.Number).HasMaxLength(100);
            e.HasIndex(d => new { d.Type, d.Status, d.DueDate });
            e.Property(d => d.Paid).IsConcurrencyToken();
            e.Property(d => d.Status).IsConcurrencyToken();
            // So a bill can't be approved at the same moment as someone changes it.
            e.Property(d => d.SubmittedUtc).IsConcurrencyToken();
            e.HasOne(d => d.Contact).WithMany().HasForeignKey(d => d.ContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(d => d.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
            e.Property(d => d.Notes).HasMaxLength(2000);
        });
        b.Entity<DocumentLine>().HasOne<Account>().WithMany().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>(e =>
        {
            e.HasOne<Account>().WithMany().HasForeignKey(p => p.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(p => p.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<BankLine>(e =>
        {
            e.Property(l => l.Fingerprint).HasMaxLength(100);
            e.HasIndex(l => new { l.BankAccountId, l.Fingerprint }).IsUnique();
            e.Property(l => l.Status).IsConcurrencyToken();
            e.HasOne<Account>().WithMany().HasForeignKey(l => l.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(l => l.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<BankRule>().HasOne<Account>().WithMany().HasForeignKey(r => r.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Receipt>(e =>
        {
            e.Property(r => r.OcrText).HasMaxLength(-1);
            e.Property(r => r.Status).IsConcurrencyToken();
            e.HasOne(r => r.File).WithOne().HasForeignKey<ReceiptFile>(f => f.ReceiptId);
            e.HasOne<Document>().WithMany().HasForeignKey(r => r.DocumentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(r => r.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Scenario>().HasMany(s => s.Items).WithOne().HasForeignKey(i => i.ScenarioId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Company>(e => { e.Property(c => c.NextInvoiceNumber).IsConcurrencyToken(); e.Property(c => c.NextCreditNumber).IsConcurrencyToken().HasDefaultValue(1); });
        b.Entity<MailSettings>().Property(m => m.Password).HasMaxLength(4000);
        b.Entity<AppUser>(e => { e.HasIndex(u => u.UserName).IsUnique(); e.Property(u => u.UserName).HasMaxLength(100); });
        MapPlanning(b);
        b.Entity<AuditEvent>(e => { e.HasIndex(a => a.AtUtc); e.Property(a => a.Detail).HasMaxLength(1000); });
    }

    /// <summary>Tables added after the first release: departments, budgets, repeating documents, reminders, payment runs, assets, orders and the host feed.</summary>
    private static void MapPlanning(ModelBuilder b)
    {
        b.Entity<Department>(e => { e.HasIndex(d => d.Name).IsUnique(); e.Property(d => d.Name).HasMaxLength(100); });
        b.Entity<Budget>(e => { e.HasIndex(x => new { x.AccountId, x.Month }).IsUnique(); e.HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<RepeatingDocument>(e =>
        {
            e.Property(d => d.Notes).HasMaxLength(2000);
            // Two servers, or a person and the timer, must not make the same one twice.
            e.Property(d => d.NextDate).IsConcurrencyToken();
            e.HasOne(d => d.Contact).WithMany().HasForeignKey(d => d.ContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(d => d.Lines).WithOne().HasForeignKey(l => l.RepeatingDocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<RepeatingLine>().HasOne<Account>().WithMany().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReminderSent>(e => { e.HasIndex(r => new { r.DocumentId, r.Stage }).IsUnique(); e.HasOne<Document>().WithMany().HasForeignKey(r => r.DocumentId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<PaymentRun>(e =>
        {
            e.Property(r => r.BankNumber).HasMaxLength(16);
            e.HasMany(r => r.Items).WithOne().HasForeignKey(i => i.PaymentRunId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Account>().WithMany().HasForeignKey(r => r.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(r => r.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<PaymentRunItem>(e => { e.Property(i => i.BankNumber).HasMaxLength(16); e.HasOne<Document>().WithMany().HasForeignKey(i => i.DocumentId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<FixedAsset>(e =>
        {
            e.Property(a => a.Notes).HasMaxLength(2000);
            e.Property(a => a.DepreciatedTo).IsConcurrencyToken();
            e.HasOne<Account>().WithMany().HasForeignKey(a => a.CostAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Account>().WithMany().HasForeignKey(a => a.AccumulatedAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Account>().WithMany().HasForeignKey(a => a.ExpenseAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(a => a.DisposalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<AssetDepreciation>(e =>
        {
            e.HasIndex(d => new { d.FixedAssetId, d.Month }).IsUnique();
            e.HasOne<FixedAsset>().WithMany().HasForeignKey(d => d.FixedAssetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(d => d.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<PurchaseOrder>(e =>
        {
            e.HasIndex(o => o.Number).IsUnique(); e.Property(o => o.Number).HasMaxLength(100); e.Property(o => o.Notes).HasMaxLength(2000);
            e.Property(o => o.Status).IsConcurrencyToken();
            e.HasOne(o => o.Contact).WithMany().HasForeignKey(o => o.ContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<PurchaseOrderLine>().HasOne<Account>().WithMany().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<FeedSettings>(e =>
        {
            e.ToTable("FeedSettings");
            e.HasOne<Account>().WithMany().HasForeignKey(f => f.IncomeAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Account>().WithMany().HasForeignKey(f => f.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Account>().WithMany().HasForeignKey(f => f.TakingsAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<SourceLink>(e => { e.Property(l => l.SourceId).HasMaxLength(64); e.HasIndex(l => new { l.Kind, l.SourceId }).IsUnique(); });
    }
}

/// <summary>The books in a SQLite file, for the standalone app.</summary>
public sealed class SqliteBooksDb(DbContextOptions<SqliteBooksDb> o) : BooksDb(o);

/// <summary>The books in SQL Server, either their own database or inside another application such as BrightPAS.</summary>
public sealed class SqlServerBooksDb(DbContextOptions<SqlServerBooksDb> o) : BooksDb(o)
{
    /// <summary>Own schema, so the tables can live inside another application's database.</summary>
    public const string Schema = "accounting";
    protected override void OnModelCreating(ModelBuilder b) { b.HasDefaultSchema(Schema); base.OnModelCreating(b); }
}

/// <summary>Lets the dotnet ef tool make SQLite migrations.</summary>
public sealed class SqliteFactory : IDesignTimeDbContextFactory<SqliteBooksDb>
{
    public SqliteBooksDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SqliteBooksDb>().UseSqlite("Data Source=design.db").Options);
}

/// <summary>Lets the dotnet ef tool make SQL Server migrations. Each model change needs a migration for both.</summary>
public sealed class SqlServerFactory : IDesignTimeDbContextFactory<SqlServerBooksDb>
{
    public SqlServerBooksDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SqlServerBooksDb>()
        .UseSqlServer("Server=localhost;Database=design", s => s.MigrationsHistoryTable("__EFMigrationsHistory", SqlServerBooksDb.Schema)).Options);
}
