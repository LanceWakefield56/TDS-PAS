using System.Text;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class PaymentRunTests
{
    private static readonly DateOnly Today = TestBooks.Today, D = new(2026, 6, 1);
    private const string Ours = "0102420100194000";

    [Theory]
    [InlineData("01-0242-0100194-00", Ours)]
    [InlineData("01 0242 0100194 000", Ours)]
    [InlineData("010242010019400", Ours)]
    [InlineData("0102420100194000", Ours)]
    [InlineData("1-242-100194-0", Ours)]
    public void Bank_numbers_are_read_however_they_are_written(string typed, string stored) { Assert.Equal(stored, BankNumbers.Read(typed)); Assert.Equal("01-0242-0100194-00", BankNumbers.Show(stored)); }

    [Theory]
    [InlineData("01-0242-0100195-00")] // Fails its check digit.
    [InlineData("01-0242-0100194")]
    [InlineData("01-0242-0100194-00-1")]
    [InlineData("hello")]
    [InlineData("12345")]
    public void Mistyped_bank_numbers_are_refused(string typed) => Assert.Throws<UserError>(() => BankNumbers.Read(typed));

    [Fact]
    public void The_check_total_matches_the_example_the_bank_publishes() => // ANZ Transactive Global file formats
        Assert.Equal("70192802466", BankFile.Hash(["0101230456789000", "0104750123456000", "0161001234567000", "0103210987654000"]));

    private static PaymentRun Run(PaymentFileFormat f, params (string Name, string Bank, string Ref, long Amount)[] items) => new() { Id = 7, Date = new(2026, 6, 20), BankNumber = "0201000123456000", Format = f, CreatedUtc = new(2026, 6, 14, 22, 0, 0), Total = items.Sum(i => i.Amount), Items = [.. items.Select(i => new PaymentRunItem { Name = i.Name, BankNumber = i.Bank, Reference = i.Ref, Amount = i.Amount })] };
    private static readonly (string, string, string, long)[] Two = [("Māori & Sons, Ltd", "0102420100194000", "INV,77", 1_688), ("The Very Long Supplier Name Limited", "0209850999088025", "A/12345678901234", 100_005)];
    private static string[] Lines(PaymentFileFormat f, out byte[] data) { data = BankFile.Build(Run(f, Two), "Test Hospital Ltd", new(2026, 6, 15)).Data; Assert.All(data, b => Assert.InRange(b, (byte)10, (byte)126)); return Encoding.ASCII.GetString(data).Split("\r\n"); }

    [Fact]
    public void Bnz_layout()
    {
        var l = Lines(PaymentFileFormat.Bnz, out _); Assert.Equal(["1,,,,0201000123456000,7,260620,260615,", "2,0102420100194000,50,1688,Maori & Sons Ltd,INV77,,,Test Hospita,Test Hospital Ltd,,INV77,Maori & Sons", "2,0209850999088025,50,100005,The Very Long Suppli,A/1234567890,,,Test Hospita,Test Hospital Ltd,,A/1234567890,The Very Lon", $"3,101693,2,{BankFile.Hash(["0102420100194000", "0209850999088025"])}", ""], l);
    }

    [Fact]
    public void Anz_layout()
    {
        var l = Lines(PaymentFileFormat.Anz, out _); Assert.Equal(5, l.Length); var h = l[0].Split(','); Assert.Equal(16, h.Length); Assert.Equal(["1", "C", "20260620", "", "20260615", "0201000123456000"], h[..6]); Assert.All(l[1..3], x => Assert.Equal(14, x.Split(',').Length)); var c = l[3].Split(','); Assert.Equal(8, c.Length); Assert.Equal(["3", "", "101693", "2"], c[..4]);
    }

    [Fact]
    public void Asb_layout_has_160_characters_a_line()
    {
        var l = Lines(PaymentFileFormat.Asb, out _); Assert.All(l[..4], x => Assert.Equal(160, x.Length)); Assert.StartsWith("120201000123456" + "00 " + "200626", l[0]); Assert.StartsWith("13" + "01" + "0242" + "0100194" + "000" + "051" + "0000001688" + "Maori & Sons Ltd    ", l[1]); Assert.StartsWith("1399" + BankFile.Hash(["0102420100194000", "0209850999088025"]) + "      0000101693", l[3]);
    }

    [Fact]
    public void Westpac_layout_and_the_plain_list()
    {
        var l = Lines(PaymentFileFormat.Westpac, out _); Assert.Equal("\"H\",\"TESTHOSPIT\",\"Test Hospital Ltd\",\"PAYMENT RUN 7\",\"20062026\",\"NZD\",\"4\"", l[0]); Assert.Contains("\"16.88\"", l[1]); Assert.Contains("\"01\",\"0242\",\"0100194\",\"00\"", l[1]); Assert.Equal("\"T\",\"2\",\"1016.93\"", l[3]);
        var (name, _, list) = BankFile.Build(Run(PaymentFileFormat.List, Two), "T", Today); Assert.EndsWith(".csv", name); Assert.Contains("01-0242-0100194-00", Encoding.UTF8.GetString(list));
        Assert.Throws<UserError>(() => BankFile.Build(Run(PaymentFileFormat.Westpac, ("X", "0102420100194123", "1", 5)), "T", Today));
    }

    private static async Task<(TestBooks T, int A, int B)> BooksAsync()
    {
        var t = await TestBooks.NewAsync(); (await t.Db.Accounts.SingleAsync(a => a.Code == "090")).BankNumber = Ours; await t.Db.SaveChangesAsync();
        async Task<int> Bill(string who, string no, decimal price) { var id = await t.Docs.SaveAsync(null, new(DocType.Bill, no, null, who, D, D.AddDays(20), null, null, false, [new("x", 1, price, t.Acc["453"], TaxCode.Gst)], true, null, null)); (await t.Db.Contacts.SingleAsync(c => c.Name == who)).BankNumber = Ours; await t.Db.SaveChangesAsync(); return id; }
        return (t, await Bill("Supplier A", "A1", 100m), await Bill("Supplier B", "B1", 200m));
    }

    [Fact]
    public async Task A_run_pays_many_bills_with_one_entry_and_can_be_undone()
    {
        var (t, a, b) = await BooksAsync(); await using var _ = t; var id = await t.Runs.CreateAsync(new(Today.AddDays(1), t.BankId, PaymentFileFormat.Bnz, [new(a, 11_500), new(b, 5_000)]));
        Assert.Equal(-16_500, await t.Balance("090")); Assert.Equal(-18_000, await t.Balance("800")); Assert.Equal(1, await t.Db.Entries.CountAsync(e => e.Source == EntrySource.Payment)); await t.CheckBalanced();
        var (name, _, data) = await t.Runs.FileAsync(id); Assert.EndsWith(".afi", name); Assert.Contains("3,16500,2,", Encoding.ASCII.GetString(data));
        // The one amount on the bank statement matches the whole run, and the forecast and GST return cope with a shared entry.
        await t.Bank.ImportAsync(t.BankId, new("CSV", [], [], null, [new(Today.AddDays(1), "BULK PAYMENT", null, -16_500, null)], [])); Assert.Equal("entry", (await t.Bank.LinesAsync(t.BankId, BankLineStatus.New)).Single().Suggestion?.Kind); await t.Forecast.RunAsync(3, null); await t.Gst.ReturnAsync(Today);
        await t.Ledger.VoidAsync(await t.Db.PaymentRuns.Select(r => r.JournalEntryId).SingleAsync()); Assert.Equal(0, await t.Balance("090")); Assert.All(await t.Db.Documents.AsNoTracking().ToListAsync(), d => Assert.Equal(0, d.Paid)); await Assert.ThrowsAsync<UserError>(() => t.Runs.FileAsync(id));
    }

    [Fact]
    public async Task Runs_that_would_go_wrong_are_refused_and_nothing_is_posted()
    {
        var (t, a, b) = await BooksAsync(); await using var _ = t; var ok = new PaymentRunInput(Today, t.BankId, PaymentFileFormat.Asb, [new(a, 11_500)]); (await t.Db.Contacts.SingleAsync(c => c.Name == "Supplier B")).BankNumber = null; await t.Db.SaveChangesAsync();
        foreach (var bad in new[] { ok with { Bills = [] }, ok with { Date = Today.AddDays(-1) }, ok with { Bills = [new(a, 11_501)] }, ok with { Bills = [new(a, 0)] }, ok with { Bills = [new(a, 100), new(a, 100)] }, ok with { Bills = [new(a, 100), new(b, 100)] }, ok with { BankAccountId = t.Acc["091"] } }) await Assert.ThrowsAsync<UserError>(() => t.Runs.CreateAsync(bad));
        Assert.Equal(0, await t.Balance("090")); var due = await t.Runs.DueAsync(); Assert.Equal(2, due.Count); Assert.Null(due.Single(d => d.Name == "Supplier B").BankNumber);
    }

    [Fact]
    public async Task A_changed_supplier_bank_account_is_pointed_out_before_paying()
    {
        var (t, a, _) = await BooksAsync(); await using var __ = t; var c = await t.Db.Contacts.SingleAsync(x => x.Name == "Supplier A"); await t.Contacts.SaveAsync(c.Id, new("Supplier A", null, null, null, null, false, "02-0985-0999088-025"));
        Assert.True((await t.Runs.DueAsync()).Single(d => d.Id == a).BankChanged); Assert.Contains(await t.Db.Audit.ToListAsync(), e => e.Action.Contains("bank", StringComparison.OrdinalIgnoreCase)); await Assert.ThrowsAsync<UserError>(() => t.Contacts.SaveAsync(c.Id, new("Supplier A", null, null, null, null, false, "02-0985-0999089-025")));
        t.Clock.Now = t.Clock.Now.AddDays(31); Assert.False((await t.Runs.DueAsync()).Single(d => d.Id == a).BankChanged);
    }
}
