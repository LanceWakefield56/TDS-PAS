using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>What an import did: rows added, rows skipped, and what was wrong with them.</summary>
public sealed record DataImportResult(int Added, int Skipped, List<string> Problems);

/// <summary>Imports contacts, accounts, invoices and bills from CSV. Column names follow the Xero and MYOB exports, with loose matching.</summary>
public sealed class DataImport(BooksContext ctx, Documents documents)
{
    private BooksDb Db => ctx.Db;

    /// <summary>A CSV file with its headings, so a value can be found by any of several heading names.</summary>
    internal sealed class Table
    {
        private readonly string[] _heads; public List<string[]> Rows { get; }
        public Table(string text)
        {
            var all = Csv.Read(text);
            if (all.Count < 2) throw new UserError("That file has no rows under its headings.");
            _heads = all[0].Select(Norm).ToArray(); Rows = all.Skip(1).ToList();
        }
        private static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        public int Col(params string[] names) { foreach (var n in names) { var i = Array.IndexOf(_heads, n); if (i >= 0) return i; } return -1; }
        public static string? At(string[] r, int i) => i >= 0 && i < r.Length && r[i].Length > 0 ? r[i] : null;
    }

    public Task<DataImportResult> ContactsAsync(string text) => ctx.AtomicAsync(async () =>
    {
        var t = new Table(text); int name = t.Col("contactname", "name", "companyname", "colastname", "customername", "suppliername"), email = t.Col("emailaddress", "email", "addr1email"), phone = t.Col("phonenumber", "phone", "mobile", "addr1phoneno1"), tax = t.Col("taxnumber", "gstnumber", "irdnumber", "abn"), bank = t.Col("bankaccountnumber", "bankaccount", "accountnumber");
        if (name < 0) throw new UserError("No name column found. The first row should have headings such as Name, Email and Phone.");
        var known = (await Db.Contacts.Select(c => c.Name).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase); int added = 0, skipped = 0; var problems = new List<string>();
        foreach (var r in t.Rows)
        {
            if (Ledger.Trim(Table.At(r, name), 200) is not { } n || !known.Add(n)) { skipped++; continue; }
            string? account = null; try { account = Table.At(r, bank) is { } b ? BankNumbers.Read(b) : null; } catch (UserError e) { problems.Add($"{n} was added without a bank account. {e.Message}"); }
            Db.Contacts.Add(new Contact { Name = n, BankNumber = account, Email = Ledger.Trim(Table.At(r, email), 200), Phone = Ledger.Trim(Table.At(r, phone), 100), TaxNumber = Ledger.Trim(Table.At(r, tax), 50) }); added++;
        }
        ctx.Log("Contacts imported", $"{added}"); await Db.SaveChangesAsync();
        return new DataImportResult(added, skipped, problems);
    });

    public Task<DataImportResult> AccountsAsync(string text) => ctx.AtomicAsync(async () =>
    {
        var t = new Table(text); int code = t.Col("code", "accountcode", "accountnumber"), name = t.Col("name", "accountname"), type = t.Col("type", "accounttype"), tax = t.Col("taxcode", "taxtype", "taxrate");
        if (code < 0 || name < 0 || type < 0) throw new UserError("The chart of accounts needs Code, Name and Type columns.");
        var known = (await Db.Accounts.Select(a => a.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase); int added = 0, skipped = 0; var problems = new List<string>(); var n = 1;
        foreach (var r in t.Rows)
        {
            n++;
            if (Ledger.Trim(Table.At(r, code), 20) is not { } c || Ledger.Trim(Table.At(r, name), 200) is not { } nm) { skipped++; continue; }
            if (known.Contains(c)) { skipped++; continue; }
            if (TypeOf(Table.At(r, type)) is not { } ty) { problems.Add($"Row {n}: account type \"{Table.At(r, type)}\" not recognised."); continue; }
            known.Add(c); Db.Accounts.Add(new Account { Code = c, Name = nm, Type = ty, DefaultTax = Tax(Table.At(r, tax)) ?? TaxCode.None }); added++;
        }
        ctx.Log("Accounts imported", $"{added}"); await Db.SaveChangesAsync();
        return new DataImportResult(added, skipped, problems);
    });

    private static AccountType? TypeOf(string? s) => new string((s ?? "").ToLowerInvariant().Where(char.IsLetter).ToArray()) switch
    {
        "bank" => AccountType.Bank,
        "currentasset" or "inventory" or "prepayment" or "otherasset" or "othercurrentasset" or "asset" or "accountsreceivable" => AccountType.CurrentAsset,
        "fixedasset" or "noncurrentasset" => AccountType.FixedAsset,
        "currentliability" or "liability" or "creditcard" or "othercurrentliability" or "otherliability" or "accountspayable" => AccountType.CurrentLiability,
        "termliability" or "noncurrentliability" or "longtermliability" => AccountType.LongTermLiability,
        "equity" => AccountType.Equity,
        "revenue" or "income" or "sales" or "otherincome" => AccountType.Income,
        "directcosts" or "costofsales" => AccountType.CostOfSales,
        "expense" or "overhead" or "depreciation" or "otherexpense" => AccountType.Expense,
        _ => null
    };

    /// <summary>Null when the text is not a tax type we know, so the account's own default applies.</summary>
    private static TaxCode? Tax(string? s)
    {
        var u = (s ?? "").ToUpperInvariant();
        if (u.Length == 0) return null;
        if (u.Contains("ZERO")) return TaxCode.ZeroRated;
        if (u is "NONE" or "NT" or "FRE" or "N-T" || u.Contains("NO GST") || u.Contains("EXEMPT") || u.Contains("NO TAX") || u.StartsWith("0%", StringComparison.Ordinal)) return TaxCode.None;
        return u.Contains("GST") || u.StartsWith("OUTPUT", StringComparison.Ordinal) || u.StartsWith("INPUT", StringComparison.Ordinal) || u.Contains("15%") || u.Contains("10%") ? TaxCode.Gst : null;
    }

    /// <summary>Everything arrives as a draft unless told otherwise. One bad invoice does not stop the rest. A minus total is a credit, as in Xero's file, and is set against the invoice its reference names.</summary>
    public async Task<DataImportResult> DocumentsAsync(DocType type, string text, bool approve)
    {
        var t = new Table(text);
        int contact = t.Col("contactname", "customername", "suppliername", "colastname", "name"), number = t.Col("invoicenumber", "billnumber", "invoiceno", "invoice", "number"), date = t.Col("invoicedate", "billdate", "date"), due = t.Col("duedate"),
            desc = t.Col("description"), qty = t.Col("quantity", "qty"), unit = t.Col("unitamount", "unitprice", "price", "amount", "total"), account = t.Col("accountcode", "accountnumber", "account"), tax = t.Col("taxtype", "taxcode"), reference = t.Col("reference"), inclusive = t.Col("lineamounttypes", "amountsincludetax");
        if (contact < 0 || number < 0 || date < 0 || unit < 0) throw new UserError("Needs at least ContactName, InvoiceNumber, InvoiceDate and UnitAmount columns (the Xero import layout).");
        var accounts = await Db.Accounts.AsNoTracking().ToDictionaryAsync(a => a.Code, StringComparer.OrdinalIgnoreCase);
        var fallback = accounts.Values.Where(a => a.Type == (type == DocType.Invoice ? AccountType.Income : AccountType.Expense)).OrderBy(a => a.Code).FirstOrDefault() ?? throw new UserError("Add an income and an expense account first.");
        var monthFirst = Csv.MonthFirst(t.Rows.SelectMany(r => new[] { Table.At(r, date) ?? "", Table.At(r, due) ?? "" }));
        var creditType = type.Opposite();
        var existing = (await Db.Documents.Where(d => (d.Type == type || d.Type == creditType) && d.Status != DocStatus.Void).Select(d => new { d.Number, d.Contact.Name }).ToListAsync()).Select(d => Key(d.Number, d.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int added = 0, skipped = 0; var problems = new List<string>();
        string Key(string? num, string? name) => type == DocType.Invoice ? num ?? "" : num + "|" + name;
        foreach (var g in t.Rows.Where(r => Table.At(r, number) is not null).GroupBy(r => Key(Table.At(r, number), Table.At(r, contact)), StringComparer.OrdinalIgnoreCase))
        {
            var f = g.First(); var num = Table.At(f, number)!;
            if (existing.Contains(g.Key)) { skipped++; continue; }
            try
            {
                var d = Csv.Date(Table.At(f, date), monthFirst) ?? throw new UserError("the date can't be read");
                var lines = g.Where(r => Table.At(r, unit) is not null).Select(r =>
                {
                    var codeText = Table.At(r, account);
                    var a = codeText is null ? fallback : accounts.GetValueOrDefault(codeText) ?? throw new UserError($"account code {codeText} doesn't exist here");
                    return new DocumentLineInput(Table.At(r, desc) ?? "", Csv.Amount(Table.At(r, qty)) ?? 1, Csv.Amount(Table.At(r, unit)) ?? throw new UserError("the amount can't be read"), a.Id, Tax(Table.At(r, tax)) ?? a.DefaultTax);
                }).ToList();
                var credit = lines.Sum(l => l.Quantity * l.UnitPrice) < 0; int? creditFor = null; var refer = Table.At(f, reference); var contactName = Table.At(f, contact);
                if (credit)
                {
                    lines = [.. lines.Select(l => l with { UnitPrice = -l.UnitPrice })]; const string marker = "Credit for ";
                    if (refer is not null && refer.StartsWith(marker, StringComparison.OrdinalIgnoreCase)) { var original = refer[marker.Length..].Trim(); creditFor = await Db.Documents.Where(x => x.Type == type && x.Number == original && x.Contact.Name == contactName && x.Status != DocStatus.Void).Select(x => (int?)x.Id).FirstOrDefaultAsync(); }
                }
                await documents.SaveAsync(null, new(credit ? creditType : type, num, null, contactName, d, Csv.Date(Table.At(f, due), monthFirst) ?? d.AddDays(20), refer, null,
                    (Table.At(f, inclusive) ?? "").StartsWith("Incl", StringComparison.OrdinalIgnoreCase), lines, approve, null, null, creditFor));
                added++;
            }
            catch (UserError e) { Db.ChangeTracker.Clear(); problems.Add($"{num}: {e.Message}"); }
        }
        return new(added, skipped, problems);
    }
}
