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
    public DbSet<AuditEvent> Audit => Set<AuditEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(500);
        c.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Account>(e => { e.HasIndex(a => a.Code).IsUnique(); e.Property(a => a.Code).HasMaxLength(20); });
        b.Entity<Contact>(e => { e.HasIndex(c => c.Name); e.Property(c => c.Name).HasMaxLength(200); });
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
        b.Entity<AuditEvent>(e => { e.HasIndex(a => a.AtUtc); e.Property(a => a.Detail).HasMaxLength(1000); });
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
