using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public sealed class FixedClock(DateTimeOffset now) : TimeProvider { public DateTimeOffset Now { get; set; } = now; public override DateTimeOffset GetUtcNow() => Now; }

/// <summary>Empty books with a bank account. Uses SQLite, or SQL Server when BPA_TEST_SQLSERVER holds a connection string.</summary>
public sealed class TestBooks : IAsyncDisposable
{
    public static readonly DateOnly Today = new(2026, 6, 15);
    public BooksDb Db { get; }
    public BooksContext Ctx { get; }
    public Ledger Ledger { get; }
    public Documents Docs { get; }
    public Banking Bank { get; }
    public Gst Gst { get; }
    public Reports Reports { get; }
    public Forecasting Forecast { get; }
    public Setup Setup { get; }
    public DataImport Import { get; }
    public Users Users { get; }
    public Mailer Mail { get; }
    public Repeating Repeating { get; }
    public Statements Statements { get; }
    public PaymentRuns Runs { get; }
    public Contacts Contacts { get; }
    public Budgets Budgets { get; }
    public Assets Assets { get; }
    public Purchasing Orders { get; }
    public FixedClock Clock { get; } = new(new(2026, 6, 14, 22, 0, 0, TimeSpan.Zero)); // 10 am on 15 June in Auckland
    public Dictionary<string, int> Acc { get; private set; } = []; public int BankId => Acc["090"];
    private readonly SqliteConnection? _sqlite;

    private TestBooks()
    {
        if (Environment.GetEnvironmentVariable("BPA_TEST_SQLSERVER") is { Length: > 0 } sql)
            Db = new SqlServerBooksDb(new DbContextOptionsBuilder<SqlServerBooksDb>().UseSqlServer($"{sql};Database=bpa_test_{Guid.NewGuid():N}", s => s.MigrationsHistoryTable("__EFMigrationsHistory", SqlServerBooksDb.Schema)).Options);
        else { _sqlite = new("Data Source=:memory:"); _sqlite.Open(); Db = new SqliteBooksDb(new DbContextOptionsBuilder<SqliteBooksDb>().UseSqlite(_sqlite).Options); }
        Ctx = new(Db, Clock, new HttpContextAccessor()); Ledger = new(Ctx); Docs = new(Ctx, Ledger); Bank = new(Ctx, Ledger, Docs); Gst = new(Ctx); Reports = new(Ctx); Forecast = new(Ctx, Gst); Import = new(Ctx, Docs); Users = new(Ctx); Mail = new(Ctx, new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider()); Setup = new(Ctx, Ledger, Docs, Bank, Mail); Repeating = new(Ctx, Docs, Mail); Statements = new(Ctx, Mail); Runs = new(Ctx, Ledger); Contacts = new(Ctx); Budgets = new(Ctx, Reports); Assets = new(Ctx, Ledger); Orders = new(Ctx, Docs, Mail);
    }
    public static async Task<TestBooks> NewAsync(GstBasis basis = GstBasis.Invoice, bool demo = false)
    {
        var t = new TestBooks(); await t.Db.Database.MigrateAsync(); await t.Setup.RunAsync(new("Test Ltd", demo, true, basis, 2, 3)); t.Acc = await t.Db.Accounts.ToDictionaryAsync(a => a.Code, a => a.Id); return t;
    }
    public Task<int> Doc(DocType type, decimal price, DateOnly date, string account = "200", string? number = null, TaxCode tax = TaxCode.Gst, bool inclusive = false, long? gst = null, int? creditFor = null) =>
        Docs.SaveAsync(null, new(type, number, null, "Acme", date, date.AddDays(20), null, null, inclusive, [new("Work", 1, price, Acc[account], tax)], true, null, gst, creditFor));
    public async Task<long> Balance(string code) { var id = Acc[code]; return await Db.Lines.Where(l => l.AccountId == id && !l.Entry.Voided).SumAsync(l => l.Amount); }
    public async Task CheckBalanced() => Assert.Equal(0, await Db.Lines.Where(l => !l.Entry.Voided).SumAsync(l => l.Amount));
    public async ValueTask DisposeAsync() { if (_sqlite is null) await Db.Database.EnsureDeletedAsync(); await Db.DisposeAsync(); _sqlite?.Dispose(); }
}
