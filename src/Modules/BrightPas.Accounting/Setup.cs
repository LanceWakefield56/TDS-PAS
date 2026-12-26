using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>The answers to the first-time questions. Demo makes two years of made-up books instead.</summary>
public sealed record SetupInput(string? CompanyName, bool Demo, bool GstRegistered, GstBasis GstBasis, int GstPeriodMonths, int YearEndMonth);

/// <summary>Starts new books: company, standard New Zealand chart of accounts, opening balances and the demo.</summary>
public sealed class Setup(BooksContext ctx, Ledger ledger, Documents documents, Banking banking, Mailer mailer)
{
    private BooksDb Db => ctx.Db;

    private static readonly (string Code, string Name, AccountType Type, TaxCode Tax, string? Key)[] Chart =
    [
        ("090", "Business cheque account", AccountType.Bank, TaxCode.None, null), ("091", "Savings account", AccountType.Bank, TaxCode.None, null),
        ("200", "Sales", AccountType.Income, TaxCode.Gst, null), ("210", "Service income", AccountType.Income, TaxCode.Gst, null), ("220", "Export sales", AccountType.Income, TaxCode.ZeroRated, null), ("270", "Interest received", AccountType.Income, TaxCode.None, null), ("280", "Other income", AccountType.Income, TaxCode.Gst, null),
        ("310", "Materials and stock", AccountType.CostOfSales, TaxCode.Gst, null), ("320", "Subcontractors", AccountType.CostOfSales, TaxCode.Gst, null),
        ("400", "Advertising", AccountType.Expense, TaxCode.Gst, null), ("404", "Bank fees", AccountType.Expense, TaxCode.None, null), ("412", "Accounting and advice", AccountType.Expense, TaxCode.Gst, null), ("416", "Depreciation", AccountType.Expense, TaxCode.None, null), ("420", "Meals and entertainment", AccountType.Expense, TaxCode.Gst, null), ("425", "Freight and courier", AccountType.Expense, TaxCode.Gst, null), ("429", "General expenses", AccountType.Expense, TaxCode.Gst, null), ("433", "Insurance", AccountType.Expense, TaxCode.Gst, null), ("437", "Interest paid", AccountType.Expense, TaxCode.None, null), ("445", "Power and heating", AccountType.Expense, TaxCode.Gst, null), ("449", "Vehicle and fuel", AccountType.Expense, TaxCode.Gst, null), ("453", "Office supplies", AccountType.Expense, TaxCode.Gst, null), ("461", "Printing and stationery", AccountType.Expense, TaxCode.Gst, null), ("469", "Rent", AccountType.Expense, TaxCode.Gst, null), ("473", "Repairs and maintenance", AccountType.Expense, TaxCode.Gst, null), ("477", "Wages and salaries", AccountType.Expense, TaxCode.None, null), ("479", "ACC levies", AccountType.Expense, TaxCode.Gst, null), ("482", "KiwiSaver employer contributions", AccountType.Expense, TaxCode.None, null), ("485", "Software and subscriptions", AccountType.Expense, TaxCode.Gst, null), ("489", "Phone and internet", AccountType.Expense, TaxCode.Gst, null), ("493", "Travel", AccountType.Expense, TaxCode.Gst, null), ("505", "Income tax", AccountType.Expense, TaxCode.None, null),
        ("610", "Accounts receivable", AccountType.CurrentAsset, TaxCode.None, SystemAccounts.Receivable), ("620", "Prepayments", AccountType.CurrentAsset, TaxCode.None, null), ("630", "Stock on hand", AccountType.CurrentAsset, TaxCode.None, null),
        ("710", "Office equipment", AccountType.FixedAsset, TaxCode.Gst, null), ("711", "Less accumulated depreciation on office equipment", AccountType.FixedAsset, TaxCode.None, null), ("740", "Vehicles and machinery", AccountType.FixedAsset, TaxCode.Gst, null), ("741", "Less accumulated depreciation on vehicles and machinery", AccountType.FixedAsset, TaxCode.None, null),
        ("800", "Accounts payable", AccountType.CurrentLiability, TaxCode.None, SystemAccounts.Payable), ("820", "GST", AccountType.CurrentLiability, TaxCode.None, SystemAccounts.Gst), ("825", "PAYE payable", AccountType.CurrentLiability, TaxCode.None, null), ("830", "Income tax payable", AccountType.CurrentLiability, TaxCode.None, null), ("855", "Credit card", AccountType.CurrentLiability, TaxCode.None, null), ("900", "Loan", AccountType.LongTermLiability, TaxCode.None, null),
        ("960", "Retained earnings", AccountType.Equity, TaxCode.None, SystemAccounts.RetainedEarnings), ("970", "Owner funds introduced", AccountType.Equity, TaxCode.None, null), ("980", "Owner drawings", AccountType.Equity, TaxCode.None, null), ("999", "Opening balances", AccountType.Equity, TaxCode.None, SystemAccounts.OpeningBalances),
    ];

    public Task RunAsync(SetupInput i) => ctx.AtomicAsync(async () =>
    {
        if (await Db.Companies.AnyAsync()) throw new UserError("The books are already set up.");
        if (!i.Demo && string.IsNullOrWhiteSpace(i.CompanyName)) throw new UserError("Enter your business name.");
        Db.Companies.Add(new Company
        {
            Name = i.Demo ? "Harbour Joinery (demo)" : Ledger.Trim(i.CompanyName, 200)!,
            GstRegistered = i.Demo || i.GstRegistered,
            GstBasis = i.Demo ? GstBasis.Payments : i.GstBasis,
            GstPeriodMonths = i.GstPeriodMonths is 1 or 2 or 6 ? i.GstPeriodMonths : 2,
            YearEndMonth = i.YearEndMonth is >= 1 and <= 12 ? i.YearEndMonth : 3,
            IsDemo = i.Demo
        });
        Db.Accounts.AddRange(Chart.Select(a => new Account { Code = a.Code, Name = a.Name, Type = a.Type, DefaultTax = a.Tax, SystemKey = a.Key }));
        await Db.SaveChangesAsync();
        if (i.Demo) await DemoAsync();
    });

    public Task OpeningBalanceAsync(int bankId, DateOnly date, long amount) => ctx.AtomicAsync(async () =>
    {
        await ledger.RequireBankAsync(bankId);
        var ob = await ctx.SystemAccountAsync(SystemAccounts.OpeningBalances);
        await ledger.PostAsync(date, "Opening balance", null, EntrySource.Opening, [new() { AccountId = bankId, Amount = amount }, new() { AccountId = ob.Id, Amount = -amount }]);
    });

    /// <summary>Clears the demo so real books can start. Never touches real books.</summary>
    public Task RemoveDemoAsync() => ctx.AtomicAsync(async () =>
    {
        if (!(await ctx.CompanyAsync()).IsDemo) throw new UserError("These are real books, so they can't be cleared here.");
        await Db.SourceLinks.ExecuteDeleteAsync(); await Db.Feed.ExecuteDeleteAsync(); await Db.RemindersSent.ExecuteDeleteAsync(); await Db.ReminderSettings.ExecuteDeleteAsync(); await Db.PaymentRunItems.ExecuteDeleteAsync(); await Db.PaymentRuns.ExecuteDeleteAsync(); await Db.Depreciation.ExecuteDeleteAsync(); await Db.Assets.ExecuteDeleteAsync();
        await Db.Budgets.ExecuteDeleteAsync(); await Db.RepeatingLines.ExecuteDeleteAsync(); await Db.Repeating.ExecuteDeleteAsync();
        await Db.BankLines.ExecuteDeleteAsync(); await Db.ReceiptFiles.ExecuteDeleteAsync(); await Db.Receipts.ExecuteDeleteAsync(); await Db.Payments.ExecuteDeleteAsync(); await Db.DocumentLines.ExecuteDeleteAsync(); await Db.Documents.ExecuteDeleteAsync(); await Db.OrderLines.ExecuteDeleteAsync(); await Db.Orders.ExecuteDeleteAsync();
        await Db.Lines.ExecuteDeleteAsync(); await Db.Entries.ExecuteDeleteAsync(); await Db.BankRules.ExecuteDeleteAsync(); await Db.ForecastItems.ExecuteDeleteAsync(); await Db.Scenarios.ExecuteDeleteAsync(); await Db.Departments.ExecuteDeleteAsync();
        await Db.Contacts.ExecuteDeleteAsync(); await Db.Accounts.ExecuteDeleteAsync(); await Db.Companies.ExecuteDeleteAsync(); await Db.Audit.ExecuteDeleteAsync();
        Db.ChangeTracker.Clear();
    });

    /// <summary>Just over two years of a made-up joinery business, always ending today.</summary>
    /// <summary>A little of each planning feature: bank numbers, an asset with its depreciation, a budget, an order and a repeating invoice.</summary>
    private async Task DemoPlanningAsync(int bank, Dictionary<string, int> id, int timber, int hardware, int[] customers, int workshop, DateOnly today, DateOnly sawBought)
    {
        // Sample account numbers from Inland Revenue's published specification, so nobody's real account is in the demo.
        (await Db.Accounts.FindAsync(bank))!.BankNumber = BankNumbers.Read("08-6523-1954512-001"); foreach (var s in new[] { timber, hardware }) (await Db.Contacts.FindAsync(s))!.BankNumber = BankNumbers.Read("01-902-0068389-00");
        foreach (var c in customers) (await Db.Contacts.FindAsync(c))!.Email = "accounts@example.com";
        await Db.SaveChangesAsync();
        var assets = new Assets(ctx, ledger); await assets.SaveAsync(null, new("Panel saw", "A-001", null, null, workshop, sawBought, 1_600_000, 0, DepreciationMethod.DiminishingValue, 16m, id["740"], id["741"], id["416"], 0, null)); await assets.DepreciateAsync(new DateOnly(today.Year, today.Month, 1).AddDays(-1)); Db.ChangeTracker.Clear();
        var budgets = new Budgets(ctx, new Reports(ctx)); var year = Reports.YearStart(today, (await ctx.CompanyAsync()).YearEndMonth); await budgets.SaveAsync(new(year, await budgets.FromLastYearAsync(year, 4)));
        // Neither sends anything here, so the mail set-up isn't needed.
        await new Purchasing(ctx, documents, mailer).SaveAsync(null, new(hardware, null, today.AddDays(-3), today.AddDays(10), "12 Example Wharf\nNelson 7010", null, false, [new("Soft-close hinges, box of 50", 6, 148.50m, id["310"], TaxCode.Gst, workshop), new("Drawer runners, pair", 40, 23.90m, id["310"], TaxCode.Gst, workshop)], true));
        await new Repeating(ctx, documents, mailer).SaveAsync(null, new(DocType.Invoice, customers[^1], null, null, null, false, Frequency.Monthly, new DateOnly(today.Year, today.Month, 1).AddMonths(1), null, DueRule.DaysAfter, 20, RepeatAction.SaveDraft, false, [new("Maintenance visit, {month}", 1, 380m, id["210"], TaxCode.Gst)]));
    }

    private async Task DemoAsync()
    {
        var company = await ctx.CompanyAsync(); company.CashBuffer = 1_000_000; company.TaxNumber = "49-091-850"; company.Address = "12 Example Wharf\nNelson 7010"; company.PaymentDetails = "Demo only. Do not pay.";
        var today = await ctx.TodayAsync(); var random = new Random(42); var start = new DateOnly(today.Year, today.Month, 1).AddMonths(-27); var id = await Db.Accounts.ToDictionaryAsync(a => a.Code, a => a.Id);
        int bank = id["090"], savings = id["091"]; var statement = new List<StatementLine>(); var recent = today.AddDays(-12);
        await OpeningBalanceAsync(bank, start, 7_600_000); await OpeningBalanceAsync(savings, start, 1_500_000);
        (string Name, int Late, double Weight)[] customers = [("Tui Street Homes", 4, 1.5), ("Bayview Apartments", 18, 1.3), ("Rata Interiors", -2, 1), ("Copper Kettle Cafe", 9, 0.6), ("Marsden Builders", 26, 1.4), ("Wakatu Property Group", 6, 1.1), ("Fern Lodge Motel", 12, 0.7)];
        int[] customerIds = new int[customers.Length]; for (var c = 0; c < customers.Length; c++) customerIds[c] = (await documents.ContactAsync(null, customers[c].Name)).Id;
        int timber = (await documents.ContactAsync(null, "Southern Timber Supplies")).Id, hardware = (await documents.ContactAsync(null, "Anchor Hardware")).Id; var bill = 4410;
        double[] season = [0.62, 0.95, 1.12, 0.98, 1.05, 0.92, 0.88, 0.96, 1.05, 1.12, 1.22, 1.13]; string[] jobs = ["Kitchen cabinetry", "Window joinery", "Reception counter", "Built-in shelving", "Door set and frames", "Stair balustrade", "Bathroom vanity units"];

        Department workshop = new() { Name = "Workshop" }, site = new() { Name = "On site" }; Db.Departments.AddRange(workshop, site); await Db.SaveChangesAsync();

        // Recent bank activity goes in as an uncoded statement, so there is something to match.
        async Task Bank(DateOnly date, string text, long amount, string account, TaxCode tax)
        {
            if (date > today || date < start) return;
            if (date > recent) { statement.Add(new(date, text, null, amount, null)); return; }
            Db.BankLines.Add(new BankLine { BankAccountId = bank, Date = date, Description = text, Amount = amount, Fingerprint = Guid.NewGuid().ToString("N"), Status = BankLineStatus.Matched, CreatedEntry = true, JournalEntryId = (await ledger.PostMoneyAsync(new(date, text, null, bank, amount, id[account], tax, null, null, null), EntrySource.BankLine)).Id });
        }
        async Task Pay(int doc, DateOnly date, long amount, string text, bool incoming)
        {
            if (date > today) return;
            if (date > recent) { statement.Add(new(date, text, null, incoming ? amount : -amount, null)); return; }
            var e = await documents.PostPaymentAsync(doc, new(date, bank, amount), text);
            Db.BankLines.Add(new BankLine { BankAccountId = bank, Date = date, Description = text, Amount = incoming ? amount : -amount, Fingerprint = Guid.NewGuid().ToString("N"), Status = BankLineStatus.Matched, CreatedEntry = true, JournalEntryId = e.Id });
        }

        for (var month = start; month <= today; month = month.AddMonths(1))
        {
            var age = (month.Year - start.Year) * 12 + month.Month - start.Month; var size = season[month.Month - 1] * (1 + age * 0.006);
            var jobsThisMonth = 6 + random.Next(3);
            for (var j = 0; j < jobsThisMonth; j++)
            {
                var date = month.AddDays(random.Next(1, 27)); if (date > today) continue;
                var c = random.Next(customers.Length); var price = Math.Round((decimal)(4600 * size * customers[c].Weight * (0.55 + random.NextDouble() * 0.9)) / 10) * 10;
                var doc = await documents.SaveAsync(null, new(DocType.Invoice, null, customerIds[c], null, date, date.AddDays(20), null, null, false, [new(jobs[random.Next(jobs.Length)], 1, price, id["200"], TaxCode.Gst, j % 3 == 0 ? site.Id : workshop.Id)], true, null, null));
                var d = (await Db.Documents.FindAsync(doc))!; var paidOn = date.AddDays(20 + customers[c].Late + random.Next(-5, 8)); if (paidOn < date) paidOn = date;
                await Pay(doc, paidOn, d.Total, $"{customers[c].Name.ToUpperInvariant()} {d.Number}", true);
            }
            foreach (var (supplier, share, name) in new[] { (timber, 0.27, "SOUTHERN TIMBER SUPPLIES"), (hardware, 0.07, "ANCHOR HARDWARE") })
            {
                var date = month.AddDays(DateTime.DaysInMonth(month.Year, month.Month) - 3); if (date > today) continue;
                var price = Math.Round((decimal)(33_000 * size * share * (0.85 + random.NextDouble() * 0.3)), 2); var number = $"{(supplier == timber ? "ST" : "AH")}-{bill++}"; var due = new DateOnly(date.Year, date.Month, 20).AddMonths(1);
                var doc = await documents.SaveAsync(null, new(DocType.Bill, number, supplier, null, date, due, null, null, false, [new(supplier == timber ? "Timber and board" : "Fittings and fixings", 1, price, id["310"], TaxCode.Gst, supplier == timber ? workshop.Id : site.Id)], true, null, null));
                await Pay(doc, due, (await Db.Documents.FindAsync(doc))!.Total, $"{name} {number}", false);
            }
            long Vary(long cents, double by) => (long)(cents * (1 + (random.NextDouble() - 0.5) * by));
            await Bank(month, "WHARF PROPERTIES RENT", -287_500, "469", TaxCode.Gst);
            await Bank(month.AddDays(17), "SOLACE ENERGY LTD", -Vary(month.Month is >= 5 and <= 9 ? 52_000 : 34_000, 0.15), "445", TaxCode.Gst);
            await Bank(month.AddDays(8), "KEA TELECOM", -14_900, "489", TaxCode.Gst); await Bank(month.AddDays(4), "DRAFTLINE CAD SUBSCRIPTION", -18_975, "485", TaxCode.Gst); await Bank(month.AddDays(21), "SHELTER INSURANCE", -46_300, "433", TaxCode.Gst); await Bank(month.AddDays(27), "MONTHLY ACCOUNT FEE", -1_250, "404", TaxCode.None);
            for (var k = 0; k < 4; k++) await Bank(month.AddDays(3 + 7 * k), $"PORT ROAD FUEL {random.Next(1000, 9999)}", -Vary(14_500, 0.6), "449", TaxCode.Gst);
            await Bank(month.AddDays(14), "OWNER DRAWINGS", -480_000, "980", TaxCode.None);
            // GST for the period that ended the month before this one.
            var ended = month.AddMonths(-1); var due2 = Gst.DueDate(ended.AddMonths(1).AddDays(-1)); await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
            for (var look = month.AddMonths(-3); look < month; look = look.AddMonths(1))
            {
                var p = Gst.PeriodFor(look, company); if (p.From < start || p.To.Month != look.Month || p.Due.Year != month.Year || p.Due.Month != month.Month || p.Due > recent) continue;
                var net = (await new Gst(ctx).LinesAsync(p.From, p.To)).Sum(l => l.Sale ? l.Gst : -l.Gst); if (net != 0) await Bank(p.Due, "INLAND REVENUE GST", -net, "820", TaxCode.None);
            }
            await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        }
        var payday = start.AddDays(3); while (payday.DayOfWeek != DayOfWeek.Wednesday) payday = payday.AddDays(1);
        for (; payday <= today; payday = payday.AddDays(14)) await Bank(payday, "WAGES", -(payday < start.AddMonths(12) ? 742_000 : 786_000), "477", TaxCode.None);
        await Bank(start.AddMonths(15).AddDays(9), "PANEL SAW PURCHASE", -1_840_000, "740", TaxCode.Gst);
        await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        statement.Add(new(today.AddDays(-2), "CITY LOCKSMITH NELSON", null, -23_000, null)); statement.Add(new(today.AddDays(-5), "TRANSFER TO SAVINGS", null, -100_000, null));
        await banking.ImportAsync(bank, new("CSV", [], [], null, [.. statement.Where(s => s.Date <= today).OrderBy(s => s.Date)], []));

        await DemoPlanningAsync(bank, id, timber, hardware, customerIds, workshop.Id, today, start.AddMonths(15).AddDays(9));
        var nextPay = payday; var next = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
        Db.ForecastItems.AddRange(
            new ForecastItem { Name = "Rent", Amount = -287_500, StartDate = next, Frequency = Frequency.Monthly, IncludesGst = true, MatchText = "WHARF PROPERTIES RENT" },
            new ForecastItem { Name = "Wages", Amount = -786_000, StartDate = nextPay, Frequency = Frequency.Fortnightly, MatchText = "WAGES" },
            new ForecastItem { Name = "Income tax instalment", Amount = -620_000, StartDate = today.AddDays(75), Frequency = Frequency.Once });
        Db.Scenarios.AddRange(
            new Scenario
            {
                Name = "School contract",
                Notes = "Quoted, not confirmed. Materials go out before the first payment comes in.",
                Items =
            [
                new() { Name = "Materials up front", Event = "Win the contract", Amount = -2_600_000, Low = -3_100_000, High = -2_300_000, StartDate = today.AddDays(35), Likelihood = 60, MaxDelayDays = 30, IncludesGst = true },
                new() { Name = "School pays on completion", Event = "Win the contract", Amount = 7_400_000, Low = 6_800_000, High = 7_900_000, StartDate = today.AddDays(110), Likelihood = 60, MaxDelayDays = 60, IncludesGst = true }
            ]
            },
            new Scenario { Name = "Take on an apprentice", Items = [new() { Name = "Apprentice wages", Amount = -176_000, StartDate = nextPay.AddDays(28), Frequency = Frequency.Fortnightly }, new() { Name = "Extra work done", Kind = ForecastKind.SalesChangePercent, Amount = 10, Low = 3, High = 16, StartDate = today.AddMonths(4), Likelihood = 80 }] },
            new Scenario { Name = "Building slows down", Items = [new() { Name = "Sales drop", Kind = ForecastKind.SalesChangePercent, Amount = -20, Low = -35, High = -10, StartDate = next, Likelihood = 100 }, new() { Name = "Customers pay slower", Kind = ForecastKind.CustomersPayLaterDays, Amount = 14, StartDate = next, Likelihood = 70 }] });
        // The company was let go of while the demo was being made, so the number it reached is written back here.
        (await Db.Companies.FirstAsync()).NextInvoiceNumber = company.NextInvoiceNumber;
        Db.Audit.RemoveRange(await Db.Audit.ToListAsync()); ctx.Log("Demo books created", "");
        await Db.SaveChangesAsync();
    }
}
