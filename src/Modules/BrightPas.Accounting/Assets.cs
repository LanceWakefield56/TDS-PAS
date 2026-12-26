using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>An asset as typed. Cost, Residual and OpeningDepreciation are cents, Cost without the GST claimed. The last two are for something already part-way through its life.</summary>
public sealed record AssetInput(string Name, string? Number, string? Serial, string? Notes, int? DepartmentId, DateOnly PurchaseDate, long Cost, long Residual, DepreciationMethod Method, decimal Rate, int CostAccountId, int AccumulatedAccountId, int ExpenseAccountId, long OpeningDepreciation, DateOnly? DepreciatedTo);
/// <summary>An asset in the register. Cents. YearDepreciation is so far this financial year.</summary>
public sealed record AssetView(int Id, string Name, string? Number, string? Serial, string? Notes, int? DepartmentId, DateOnly PurchaseDate, long Cost, long Residual, DepreciationMethod Method, decimal Rate, int CostAccountId, int AccumulatedAccountId, int ExpenseAccountId, long OpeningDepreciation, DateOnly? DepreciatedTo, DateOnly? DisposedOn, long YearDepreciation, long Depreciation, long BookValue, bool Started);
/// <summary>An asset account whose register doesn't add up to the books. Cents.</summary>
public sealed record AssetCheck(int AccountId, string Account, long Register, long Books);

/// <summary>The asset register, monthly depreciation, and taking assets off the books. This is book depreciation; the tax return may use other rates.</summary>
public sealed class Assets(BooksContext ctx, Ledger ledger)
{
    private BooksDb Db => ctx.Db;

    private static DateOnly MonthEnd(DateOnly d) => new DateOnly(d.Year, d.Month, 1).AddMonths(1).AddDays(-1);
    private static int Months(DateOnly from, DateOnly to) => (to.Year - from.Year) * 12 + to.Month - from.Month + 1;

    public async Task<List<AssetView>> ListAsync()
    {
        var year = Reports.YearStart(await ctx.TodayAsync(), (await ctx.CompanyAsync()).YearEndMonth);
        var sums = await Db.Depreciation.GroupBy(d => d.FixedAssetId).Select(g => new { g.Key, All = g.Sum(d => d.Amount), Year = g.Sum(d => d.Month >= year ? d.Amount : 0) }).ToDictionaryAsync(x => x.Key);
        return [.. (await Db.Assets.AsNoTracking().OrderBy(a => a.Name).ThenBy(a => a.Id).ToListAsync()).Select(a =>
        {
            var s = sums.GetValueOrDefault(a.Id); var all = a.OpeningDepreciation + (s?.All ?? 0);
            return new AssetView(a.Id, a.Name, a.Number, a.Serial, a.Notes, a.DepartmentId, a.PurchaseDate, a.Cost, a.Residual, a.Method, a.Rate, a.CostAccountId, a.AccumulatedAccountId, a.ExpenseAccountId, a.OpeningDepreciation, a.DepreciatedTo, a.DisposedOn, s?.Year ?? 0, all, a.DisposedOn is null ? a.Cost - all : 0, s is not null);
        })];
    }

    /// <summary>Asset accounts that don't agree with the register, such as a purchase that was never added to it.</summary>
    public async Task<List<AssetCheck>> CheckAsync()
    {
        var list = (await ListAsync()).Where(a => a.DisposedOn is null).ToList(); var register = new Dictionary<int, long>();
        foreach (var a in list) { register[a.CostAccountId] = register.GetValueOrDefault(a.CostAccountId) + a.Cost; register[a.AccumulatedAccountId] = register.GetValueOrDefault(a.AccumulatedAccountId) - a.Depreciation; }
        var books = await Db.Lines.Where(l => !l.Entry.Voided && l.Account.Type == AccountType.FixedAsset).GroupBy(l => l.AccountId).Select(g => new { g.Key, Sum = g.Sum(l => l.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum);
        return [.. (await Db.Accounts.AsNoTracking().Where(a => a.Type == AccountType.FixedAsset).OrderBy(a => a.Code).ToListAsync()).Select(a => new AssetCheck(a.Id, $"{a.Code} {a.Name}", register.GetValueOrDefault(a.Id), books.GetValueOrDefault(a.Id))).Where(c => c.Register != c.Books)];
    }

    /// <summary>Adds or changes an asset. Buying it is recorded by its bill or bank line, not here. Once it has been depreciated only its rate and description can change, from then on.</summary>
    public Task<int> SaveAsync(int? id, AssetInput i) => ctx.AtomicAsync(async () =>
    {
        var name = Ledger.Trim(i.Name, 200) ?? throw new UserError("Enter a name.");
        if (i.Cost <= 0 || i.Residual < 0 || i.Residual > i.Cost) throw new UserError("Check the cost, and what it will still be worth at the end.");
        if (i.Method != DepreciationMethod.None && i.Rate is <= 0 or > 100) throw new UserError("Enter a rate between 0 and 100 percent a year.");
        if (i.OpeningDepreciation < 0 || i.OpeningDepreciation > i.Cost - i.Residual) throw new UserError("Depreciation so far can't be more than the asset has to lose.");
        if (i.OpeningDepreciation > 0 && i.DepreciatedTo is null) throw new UserError("Enter the month it has been depreciated to.");
        if (i.DepreciatedTo is { } to && (to != MonthEnd(to) || to < i.PurchaseDate)) throw new UserError("Depreciated to has to be the last day of a month, after it was bought.");
        if (i.PurchaseDate > await ctx.TodayAsync()) throw new UserError("The purchase date is in the future.");
        var types = await Db.Accounts.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.Type);
        if (types.GetValueOrDefault(i.CostAccountId, AccountType.Bank) != AccountType.FixedAsset || types.GetValueOrDefault(i.AccumulatedAccountId, AccountType.Bank) != AccountType.FixedAsset || i.CostAccountId == i.AccumulatedAccountId) throw new UserError("Choose two different fixed asset accounts: one for the cost and one that adds up the depreciation.");
        if (types.GetValueOrDefault(i.ExpenseAccountId, AccountType.Bank) is not (AccountType.Expense or AccountType.CostOfSales)) throw new UserError("Choose an expense account for the depreciation.");
        await Documents.CheckDepartmentsAsync(Db, [i.DepartmentId]);
        var a = id is { } e ? await Db.Assets.FindAsync(e) ?? throw new UserError("That asset no longer exists.") : null;
        if (a?.DisposedOn is not null) throw new UserError("This asset has been sold or disposed of. Undo that first.");
        var started = a is not null && await Db.Depreciation.AnyAsync(d => d.FixedAssetId == a.Id);
        if (started && (a!.Cost != i.Cost || a.PurchaseDate != i.PurchaseDate || a.OpeningDepreciation != i.OpeningDepreciation || a.CostAccountId != i.CostAccountId || a.AccumulatedAccountId != i.AccumulatedAccountId)) throw new UserError("This has already been depreciated, so its cost, dates and accounts are fixed. Undo the depreciation first.");
        var last = await Db.Depreciation.MaxAsync(d => (DateOnly?)d.Month);
        if (a is null) Db.Assets.Add(a = new() { DepreciatedTo = i.DepreciatedTo });
        else if (!started) a.DepreciatedTo = i.DepreciatedTo;
        // A fully written-down asset stands still, so a new rate must not reach back over months already closed.
        else if ((a.Rate, a.Method, a.Residual) != (i.Rate, i.Method, i.Residual) && last > a.DepreciatedTo) a.DepreciatedTo = last;
        (a.Name, a.Number, a.Serial, a.Notes, a.DepartmentId) = (name, Ledger.Trim(i.Number, 100), Ledger.Trim(i.Serial, 100), Ledger.Trim(i.Notes, 2000), i.DepartmentId);
        (a.PurchaseDate, a.Cost, a.Residual, a.Method, a.Rate, a.OpeningDepreciation) = (i.PurchaseDate, i.Cost, i.Residual, i.Method, i.Method == DepreciationMethod.None ? 0 : i.Rate, i.OpeningDepreciation);
        (a.CostAccountId, a.AccumulatedAccountId, a.ExpenseAccountId) = (i.CostAccountId, i.AccumulatedAccountId, i.ExpenseAccountId);
        ctx.Log(id is null ? "Asset added" : "Asset changed", $"{name} {i.Cost / 100m:0.00}"); await Db.SaveChangesAsync(); return a.Id;
    });

    public Task DeleteAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var a = await Db.Assets.FindAsync(id); if (a is null) return;
        if (a.DisposedOn is not null || await Db.Depreciation.AnyAsync(d => d.FixedAssetId == id)) throw new UserError("This has been depreciated or disposed of, so it is kept on record.");
        Db.Assets.Remove(a); ctx.Log("Asset removed", a.Name); await Db.SaveChangesAsync();
    });

    /// <summary>One month's depreciation in cents. Worked out from the running total for the year, so rounding never adds up.</summary>
    private static long MonthAmount(FixedAsset a, DateOnly month, long before, long beforeYear, int yearEndMonth)
    {
        if (a.Method == DepreciationMethod.None) return 0;
        var start = a.PurchaseDate; var year = Reports.YearStart(month, yearEndMonth); long baseline; int n;
        if (a.Method == DepreciationMethod.StraightLine) { baseline = a.Cost; n = Months(start, month); }
        else { baseline = a.Cost - beforeYear; n = Months(start > year ? start : year, month); }
        long UpTo(int months) => (long)Math.Round(baseline * a.Rate * months / 1200m, 0, MidpointRounding.AwayFromZero);
        return Math.Clamp(UpTo(n) - UpTo(n - 1), 0, Math.Max(0, a.Cost - a.Residual - before));
    }

    /// <summary>Records depreciation for every month still to do, up to and including the month given. Returns how many months were posted.</summary>
    public Task<int> DepreciateAsync(DateOnly through) => ctx.AtomicAsync(async () =>
    {
        through = MonthEnd(through); if (through > MonthEnd(await ctx.TodayAsync())) throw new UserError("Depreciation can't be recorded ahead of time.");
        return await PostAsync(await Db.Assets.Where(a => a.DisposedOn == null && a.Method != DepreciationMethod.None).ToListAsync(), through);
    });

    /// <summary>Posts month by month, one entry a month for all the assets given.</summary>
    private async Task<int> PostAsync(List<FixedAsset> assets, DateOnly through)
    {
        var yearEnd = (await ctx.CompanyAsync()).YearEndMonth; var posted = 0; var ids = assets.Select(a => a.Id).ToList(); var history = (await Db.Depreciation.AsNoTracking().Where(d => ids.Contains(d.FixedAssetId)).ToListAsync()).ToLookup(d => d.FixedAssetId).ToDictionary(g => g.Key, g => g.Select(d => (d.Month, d.Amount)).ToList());
        DateOnly NextFor(FixedAsset a) => MonthEnd(a.DepreciatedTo is { } d ? d.AddDays(1) : a.PurchaseDate);
        if (assets.Count == 0) return 0;
        for (var month = assets.Min(NextFor); month <= through; month = MonthEnd(month.AddDays(1)))
        {
            var year = Reports.YearStart(month, yearEnd); var amounts = new List<(FixedAsset Asset, long Amount)>();
            foreach (var a in assets.Where(a => NextFor(a) == month).ToList())
            {
                var past = history.GetValueOrDefault(a.Id) ?? []; var before = a.OpeningDepreciation + past.Sum(p => p.Amount);
                // What was already gone when the year began. Something brought in during the year counts from its opening figure.
                var amount = MonthAmount(a, month, before, a.OpeningDepreciation + past.Where(p => p.Month < year).Sum(p => p.Amount), yearEnd); if (amount > 0) amounts.Add((a, amount));
                // Too small to round to a cent this month, but not finished: move on rather than get stuck here.
                else if (Remaining(a) > 0) a.DepreciatedTo = month;
            }
            if (amounts.Count == 0) { if (assets.All(a => Remaining(a) <= 0)) break; continue; }
            var lines = amounts.GroupBy(x => (x.Asset.ExpenseAccountId, x.Asset.DepartmentId)).Select(g => new JournalLine { AccountId = g.Key.ExpenseAccountId, DepartmentId = g.Key.DepartmentId, Amount = g.Sum(x => x.Amount) })
                .Concat(amounts.GroupBy(x => x.Asset.AccumulatedAccountId).Select(g => new JournalLine { AccountId = g.Key, Amount = -g.Sum(x => x.Amount) }));
            var e = await ledger.PostAsync(month, $"Depreciation for {month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)}", null, EntrySource.Depreciation, lines);
            foreach (var (a, amount) in amounts)
            {
                Db.Depreciation.Add(new() { FixedAssetId = a.Id, Month = month, Amount = amount, Before = a.DepreciatedTo, JournalEntryId = e.Id }); a.DepreciatedTo = month;
                if (!history.TryGetValue(a.Id, out var past)) history[a.Id] = past = []; past.Add((month, amount));
            }
            posted++;
            // Nothing left to lose: stand still from here.
            if (assets.All(a => Remaining(a) <= 0)) break;
        }
        if (posted > 0) ctx.Log("Depreciation recorded", $"{posted} month{(posted == 1 ? "" : "s")} to {through:yyyy-MM-dd}"); await Db.SaveChangesAsync(); return posted;

        long Remaining(FixedAsset a) => a.Cost - a.Residual - a.OpeningDepreciation - (history.GetValueOrDefault(a.Id) ?? []).Sum(p => p.Amount);
    }

    /// <summary>Takes back the latest month of depreciation.</summary>
    public Task UndoMonthAsync() => ctx.AtomicAsync(async () =>
    {
        var month = await Db.Depreciation.MaxAsync(d => (DateOnly?)d.Month) ?? throw new UserError("There is no depreciation to undo."); var rows = await Db.Depreciation.Where(d => d.Month == month).ToListAsync(); var ids = rows.Select(r => r.FixedAssetId).ToList(); var assets = await Db.Assets.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id);
        if (assets.Values.FirstOrDefault(a => a.DisposedOn is not null) is { } gone) throw new UserError($"{gone.Name} has since been sold or disposed of. Undo that first.");
        await ctx.CheckUnlockedAsync(month); var entries = rows.Select(r => r.JournalEntryId).Distinct().ToList();
        foreach (var e in await Db.Entries.Where(e => entries.Contains(e.Id)).ToListAsync()) e.Voided = true;
        foreach (var r in rows) assets[r.FixedAssetId].DepreciatedTo = r.Before;
        Db.Depreciation.RemoveRange(rows); ctx.Log("Depreciation undone", $"{month:yyyy-MM}"); await Db.SaveChangesAsync();
    });

    /// <summary>The latest month recorded, or null.</summary>
    public Task<DateOnly?> LatestAsync() => Db.Depreciation.MaxAsync(d => (DateOnly?)d.Month);

    /// <summary>Takes an asset off the books when it is sold or thrown away, after depreciating it to the month before. What it was still worth goes to "Gain or loss on asset sales"; code the sale itself there too, and the two show the gain or loss.</summary>
    public Task DisposeAsync(int id, DateOnly date) => ctx.AtomicAsync(async () =>
    {
        var a = await Db.Assets.FindAsync(id) ?? throw new UserError("That asset no longer exists.");
        if (a.DisposedOn is not null) throw new UserError("This asset is already off the books.");
        if (date < a.PurchaseDate || date > await ctx.TodayAsync()) throw new UserError("Choose a date between buying it and today.");
        var before = new DateOnly(date.Year, date.Month, 1).AddDays(-1);
        if (a.DepreciatedTo > before) throw new UserError($"This has been depreciated to {a.DepreciatedTo:d MMM yyyy}. Undo the depreciation back to {before:d MMM yyyy} first, or choose a later date.");
        if (a.Method != DepreciationMethod.None && before >= a.PurchaseDate) await PostAsync([a], before);
        var lost = a.OpeningDepreciation + await Db.Depreciation.Where(d => d.FixedAssetId == id).SumAsync(d => d.Amount); var gain = await SalesAccountAsync();
        var e = await ledger.PostAsync(date, $"{a.Name} taken off the books", a.Number, EntrySource.AssetDisposal,
            [new() { AccountId = a.CostAccountId, Amount = -a.Cost }, new() { AccountId = a.AccumulatedAccountId, Amount = lost }, new() { AccountId = gain, Amount = a.Cost - lost, DepartmentId = a.DepartmentId }]);
        a.DisposedOn = date; a.DisposalEntryId = e.Id; ctx.Log("Asset disposed of", $"{a.Name}, book value {(a.Cost - lost) / 100m:0.00}"); await Db.SaveChangesAsync();
    });

    public Task UndoDisposalAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var a = await Db.Assets.FindAsync(id) ?? throw new UserError("That asset no longer exists."); if (a.DisposalEntryId is not { } entry) throw new UserError("This asset is still on the books.");
        var e = (await Db.Entries.FindAsync(entry))!; await ctx.CheckUnlockedAsync(e.Date); e.Voided = true; a.DisposedOn = null; a.DisposalEntryId = null; ctx.Log("Asset disposal undone", a.Name); await Db.SaveChangesAsync();
    });

    private async Task<int> SalesAccountAsync()
    {
        if (await Db.Accounts.FirstOrDefaultAsync(x => x.SystemKey == SystemAccounts.AssetSales) is { } there) return there.Id;
        var codes = (await Db.Accounts.Select(x => x.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase); var n = 285; while (codes.Contains($"{n}")) n++;
        var made = new Account { Code = $"{n}", Name = "Gain or loss on asset sales", Type = AccountType.Income, DefaultTax = TaxCode.Gst, SystemKey = SystemAccounts.AssetSales }; Db.Accounts.Add(made); await Db.SaveChangesAsync(); return made.Id;
    }

    /// <summary>Adds assets from a CSV file. Each uses the account codes given, or the first pair of asset accounts. Ones already there by number, or by name and date, are left out.</summary>
    public async Task<DataImportResult> ImportAsync(string? text)
    {
        var t = new DataImport.Table(text ?? ""); int name = t.Col("name", "assetname", "description"), number = t.Col("number", "assetnumber", "code"), bought = t.Col("purchasedate", "datepurchased", "dateacquired", "date"), cost = t.Col("cost", "purchaseprice", "price"), rate = t.Col("rate", "depreciationrate"), method = t.Col("method", "depreciationmethod"),
            so = t.Col("depreciationsofar", "accumulateddepreciation", "openingaccumulateddepreciation", "openingdepreciation"), to = t.Col("depreciatedto"), serial = t.Col("serial", "serialnumber"), residual = t.Col("residualvalue", "residual"), department = t.Col("department"), account = t.Col("assetaccount", "costaccount", "accountcode"), accumulated = t.Col("accumulatedaccount", "accumulateddepreciationaccount"), expense = t.Col("expenseaccount", "depreciationexpenseaccount");
        if (name < 0 || bought < 0 || cost < 0) throw new UserError("Needs at least Name, Purchase date and Cost columns.");
        var accounts = await Db.Accounts.AsNoTracking().OrderBy(a => a.Code).ToListAsync(); var departments = await Db.Departments.AsNoTracking().ToListAsync(); var there = await Db.Assets.AsNoTracking().Select(a => new { a.Name, a.Number, a.PurchaseDate }).ToListAsync();
        var isTotal = (Account a) => a.Name.Contains("accumulated", StringComparison.OrdinalIgnoreCase); var fixedAccounts = accounts.Where(a => a.Type == AccountType.FixedAsset && !a.Archived).ToList();
        var monthFirst = Csv.MonthFirst(t.Rows.SelectMany(r => new[] { DataImport.Table.At(r, bought) ?? "", DataImport.Table.At(r, to) ?? "" })); int added = 0, skipped = 0, line = 1; var problems = new List<string>();
        foreach (var r in t.Rows)
        {
            line++; string? At(int c) => DataImport.Table.At(r, c); if (At(name) is not { } n) { skipped++; continue; }
            try
            {
                var date = Csv.Date(At(bought), monthFirst) ?? throw new UserError("the purchase date can't be read"); if (there.Any(a => At(number) is { } no ? no.Equals(a.Number, StringComparison.OrdinalIgnoreCase) : a.Name.Equals(n, StringComparison.OrdinalIgnoreCase) && a.PurchaseDate == date)) { skipped++; continue; }
                int Find(int column, Func<Account, bool> usual, string what) => (At(column) is { } code ? accounts.Find(a => a.Code.Equals(code, StringComparison.OrdinalIgnoreCase)) ?? throw new UserError($"account code {code} doesn't exist here") : accounts.Find(a => !a.Archived && usual(a)) ?? throw new UserError($"there is no {what} account")).Id;
                long Cents(int column) => At(column) is { } s ? Money.Cents(Csv.Amount(s) ?? throw new UserError($"{s} isn't an amount")) : 0;
                var how = new string([.. (At(method) ?? "DV").ToUpperInvariant().Where(char.IsLetter)]) switch { "DV" or "DIMINISHINGVALUE" => DepreciationMethod.DiminishingValue, "SL" or "STRAIGHTLINE" => DepreciationMethod.StraightLine, "NONE" or "NODEPRECIATION" => DepreciationMethod.None, _ => throw new UserError("the method has to be DV, SL or None") };
                await SaveAsync(null, new(n, At(number), At(serial), null, At(department) is { } dep ? (departments.Find(d => d.Name.Equals(dep, StringComparison.OrdinalIgnoreCase)) ?? throw new UserError($"there is no department called {dep}")).Id : null, date, Cents(cost), Cents(residual), how, Csv.Amount(At(rate)?.Replace("%", "", StringComparison.Ordinal)) ?? 0,
                    Find(account, a => fixedAccounts.Contains(a) && !isTotal(a), "fixed asset"), Find(accumulated, a => fixedAccounts.Contains(a) && isTotal(a), "accumulated depreciation"), Find(expense, a => a.Type == AccountType.Expense && a.Name.Contains("depreciation", StringComparison.OrdinalIgnoreCase), "depreciation expense"), Cents(so), Csv.Date(At(to), monthFirst))); added++;
            }
            catch (UserError e) { Db.ChangeTracker.Clear(); problems.Add($"Row {line}, {n}: {e.Message}"); }
        }
        return new(added, skipped, problems);
    }
}
