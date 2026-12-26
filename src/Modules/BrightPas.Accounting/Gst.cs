using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>A GST return period and the date it is due.</summary>
public sealed record GstPeriod(DateOnly From, DateOnly To, DateOnly Due);
/// <summary>One sale or purchase counted in a return. Amounts are cents; credits are negative.</summary>
public sealed record GstLine(DateOnly Date, string Description, bool Sale, long Gross, long Gst, bool ZeroRated, int EntryId);
/// <summary>Box names follow Inland Revenue's GST101A return.</summary>
public sealed record GstReturn(GstPeriod Period, GstBasis Basis, long Box5, long Box6, long Box7, long Box8, long Box9, long Box10, long Box11, long Box12, long Box13, long Box14, long Box15, long LedgerGst, List<GstLine> Lines);

/// <summary>Works out New Zealand GST returns from the books, on the invoice, payments or hybrid basis.</summary>
public sealed class Gst(BooksContext ctx)
{
    private BooksDb Db => ctx.Db;

    public static GstPeriod PeriodFor(DateOnly date, Company c)
    {
        var months = c.GstPeriodMonths is 1 or 2 or 6 ? c.GstPeriodMonths : 2;
        var end = new DateOnly(date.Year, date.Month, 1);
        while (((end.Month - c.GstPeriodEndMonth) % months + months) % months != 0) end = end.AddMonths(1);
        var last = end.AddMonths(1).AddDays(-1);
        return new(end.AddMonths(1 - months), last, DueDate(last));
    }

    /// <summary>The 28th of the next month, except 7 May for March periods and 15 January for November periods.</summary>
    public static DateOnly DueDate(DateOnly end) => end.Month switch { 3 => new(end.Year, 5, 7), 11 => new(end.Year + 1, 1, 15), _ => new DateOnly(end.Year, end.Month, 28).AddMonths(1) };

    /// <summary>Every sale and purchase that belongs in a GST period. Which date counts depends on the basis: the invoice date, or each payment's date and share.</summary>
    public async Task<List<GstLine>> LinesAsync(DateOnly from, DateOnly to)
    {
        var basis = (await ctx.CompanyAsync()).GstBasis; var result = new List<GstLine>();
        // Money coded straight from the bank counts on its date whatever the basis.
        var direct = await Db.Lines.AsNoTracking().Where(l => l.Tax != TaxCode.None && !l.Entry.Voided && l.Entry.Source != EntrySource.Document && l.Entry.Date >= from && l.Entry.Date <= to)
            .Select(l => new { l.Entry.Date, l.Entry.Description, l.Account.Type, l.Amount, l.TaxAmount, l.Tax, l.JournalEntryId }).ToListAsync();
        foreach (var l in direct)
        {
            var sale = l.Type == AccountType.Income; var sign = sale ? -1 : 1;
            result.Add(new(l.Date, l.Description, sale, sign * (l.Amount + l.TaxAmount), sign * l.TaxAmount, l.Tax == TaxCode.ZeroRated, l.JournalEntryId));
        }
        foreach (var type in Enum.GetValues<DocType>())
        {
            var sale = type.IsSale(); var sign = type.IsCredit() ? -1 : 1;
            if (basis == GstBasis.Invoice || basis == GstBasis.Hybrid && sale)
            {
                var docs = await Db.Documents.AsNoTracking().Where(d => d.Type == type && d.Status == DocStatus.Approved && d.Date >= from && d.Date <= to)
                    .Select(d => new { d.Date, d.Number, d.Contact.Name, EntryId = d.JournalEntryId!.Value, Parts = d.Lines.Where(l => l.Tax != TaxCode.None).Select(l => new { l.Tax, l.Net, l.Gst }).ToList() }).ToListAsync();
                foreach (var d in docs) foreach (var g in d.Parts.GroupBy(p => p.Tax))
                        result.Add(new(d.Date, $"{d.Number} {d.Name}".Trim(), sale, sign * g.Sum(p => p.Net + p.Gst), sign * g.Sum(p => p.Gst), g.Key == TaxCode.ZeroRated, d.EntryId));
                continue;
            }
            var paid = await Db.Documents.AsNoTracking().Where(d => d.Type == type && d.Payments.Any(p => p.Date >= from && p.Date <= to))
                .Select(d => new { d.Number, d.Contact.Name, d.Total, Payments = d.Payments.OrderBy(p => p.Date).ThenBy(p => p.Id).Select(p => new { p.Date, p.Amount, p.JournalEntryId }).ToList(), Parts = d.Lines.Where(l => l.Tax != TaxCode.None).Select(l => new { l.Tax, l.Net, l.Gst }).ToList() }).ToListAsync();
            foreach (var d in paid) foreach (var g in d.Parts.GroupBy(p => p.Tax))
                {
                    long gross = sign * g.Sum(p => p.Net + p.Gst), gst = sign * g.Sum(p => p.Gst), before = 0;
                    foreach (var p in d.Payments)
                    {
                        // Shares are taken from the running total, so part payments always add up to exactly the full GST.
                        var after = before + p.Amount;
                        if (p.Date >= from && p.Date <= to)
                            result.Add(new(p.Date, $"{d.Number} {d.Name}".Trim(), sale, Money.Share(gross, after, d.Total) - Money.Share(gross, before, d.Total), Money.Share(gst, after, d.Total) - Money.Share(gst, before, d.Total), g.Key == TaxCode.ZeroRated, p.JournalEntryId));
                        before = after;
                    }
                }
        }
        // A receipt can be only part taxable (some groceries, say). Count just the part its GST stands for, or the return would claim too much.
        var rate = (await ctx.CompanyAsync()).GstRate;
        return [.. result.Select(l => l.ZeroRated || rate == 0 || Math.Abs(l.Gst - Money.GstInGross(l.Gross, rate)) <= 5 ? l : l with { Gross = Money.Share(l.Gst, 10000 + rate, rate) }).OrderBy(l => l.Date)];
    }

    public async Task<GstReturn> ReturnAsync(DateOnly inPeriod, long debitAdjust = 0, long creditAdjust = 0)
    {
        var c = await ctx.CompanyAsync(); var p = PeriodFor(inPeriod, c); var lines = await LinesAsync(p.From, p.To);
        long b5 = lines.Where(l => l.Sale).Sum(l => l.Gross), b6 = lines.Where(l => l.Sale && l.ZeroRated).Sum(l => l.Gross), b7 = b5 - b6, b8 = Money.GstInGross(b7, c.GstRate);
        long b11 = lines.Where(l => !l.Sale && !l.ZeroRated).Sum(l => l.Gross), b12 = Money.GstInGross(b11, c.GstRate);
        long b10 = b8 + debitAdjust, b14 = b12 + creditAdjust;
        return new(p, c.GstBasis, b5, b6, b7, b8, debitAdjust, b10, b11, b12, creditAdjust, b14, b10 - b14, lines.Sum(l => l.Sale ? l.Gst : -l.Gst), lines);
    }

    /// <summary>Net GST recorded so far for a period, less what has been paid towards it since it ended.</summary>
    public async Task<long> OwedAsync(GstPeriod p, DateOnly today)
    {
        var net = (await LinesAsync(p.From, p.To < today ? p.To : today)).Sum(l => l.Sale ? l.Gst : -l.Gst);
        if (p.To >= today) return net;
        var gst = await ctx.SystemAccountAsync(SystemAccounts.Gst); var until = p.Due.AddDays(20);
        var paid = await Db.Lines.Where(l => l.AccountId == gst.Id && !l.Entry.Voided && l.Entry.Date > p.To && l.Entry.Date <= until && l.Tax == TaxCode.None
            && (l.Entry.Source == EntrySource.BankLine || l.Entry.Source == EntrySource.Expense) && l.Entry.Lines.All(x => x.AccountId == gst.Id || x.Account.Type == AccountType.Bank)).SumAsync(l => l.Amount);
        return net - paid;
    }
}
