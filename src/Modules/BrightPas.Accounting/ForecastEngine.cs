namespace BrightPas.Accounting;

/// <summary>An unpaid invoice or bill in the forecast. Expected is when it will probably be paid, going by how that contact usually pays. Amounts are cents.</summary>
public sealed record OpenDoc(long Amount, long Gst, DateOnly Due, DateOnly Expected, int ContactId, bool Incoming, bool GstOnPayment);
/// <summary>A GST payment to come. Known is the part already in the books, in cents.</summary>
public sealed record GstDue(DateOnly From, DateOnly To, DateOnly Due, long Known);
/// <summary>Everything the engine needs, so it never reads the database and can be tested alone. Money is in cents.</summary>
public sealed record ForecastInput(
    DateOnly Today, DateOnly End, long Opening, long Buffer, TrendResult In, TrendResult Out, double[] InDays, double[] OutDays,
    double InGst, double OutGst, IReadOnlyList<OpenDoc> Open, IReadOnlyDictionary<int, int[]> LateBy, int[] LateAll, IReadOnlyList<ForecastItem> Items, IReadOnlyList<GstDue> Gst, int GstRate);

/// <summary>The bank balance expected on one day, with the low and high end of the likely range, in cents.</summary>
public sealed record ForecastDay(DateOnly Date, long Expected, long Low, long High);
/// <summary>What makes up one month of the forecast, in cents.</summary>
public sealed record ForecastMonth(string Month, long InvoicesDue, long UsualIncome, long PlannedIn, long BillsDue, long UsualSpending, long PlannedOut, long Gst, long Net, long Closing);
/// <summary>The whole forecast. SafeToSpend is what could be spent today and still very likely stay above the cash buffer.</summary>
public sealed record ForecastResult(List<ForecastDay> Days, List<ForecastMonth> Months, long Opening, long Closing, long ClosingLow, long ClosingHigh,
    DateOnly LowestDate, long Lowest, long LowestLow, double ChanceBelowZero, double ChanceBelowBuffer, long SafeToSpend, DateOnly? FirstRisk);
/// <summary>How much one uncertain item matters: the closing and lowest balance if it does and does not happen, in cents.</summary>
public sealed record ItemImpact(int ItemId, string Name, long ClosingIfNot, long ClosingIfSo, long LowestIfNot, long LowestIfSo);

/// <summary>
/// Plays the coming months out many times. Each run draws its own late payers, good and bad months, and whether each uncertain item happens.
/// The spread of the runs is the forecast range. The same draws are reused for every scenario, so differences come from the scenario and not from chance.
/// </summary>
public static class ForecastEngine
{
    private const int InvoicesDue = 0, UsualIn = 1, PlannedIn = 2, BillsDue = 3, UsualOut = 4, PlannedOut = 5, GstLine = 6, Groups = 7;

    /// <summary>A small random number generator. Its own, so the same books give the same forecast every time.</summary>
    private struct Dice(ulong seed)
    {
        private ulong _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL;
        public double Next() { _s += 0x9E3779B97F4A7C15UL; var z = _s; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return ((z ^ (z >> 31)) >> 11) * (1.0 / (1UL << 53)); }
        public T Pick<T>(T[] a) => a[(int)(Next() * a.Length)];
    }
    private static Dice DiceFor(int run, int stream, int part) => new((ulong)run * 1_000_003UL + (ulong)stream * 7_919UL + (ulong)part * 104_729UL);

    public static ForecastResult Run(ForecastInput f, int runs = 1000)
    {
        var days = Math.Max(1, f.End.DayNumber - f.Today.DayNumber); var paths = new double[runs][]; var totals = new double[days + 1, Groups];
        Parallel.For(0, runs, () => new double[days + 1, Groups], (r, _, mine) => { paths[r] = Play(f, r, days, mine); return mine; },
            mine => { lock (totals) for (var d = 0; d <= days; d++) for (var g = 0; g < Groups; g++) totals[d, g] += mine[d, g]; });

        var points = new List<ForecastDay>(days + 1); var column = new double[runs]; DateOnly? firstRisk = null;
        for (var d = 0; d <= days; d++)
        {
            double sum = 0; var below = 0;
            for (var r = 0; r < runs; r++) { column[r] = paths[r][d]; sum += column[r]; if (column[r] < f.Buffer) below++; }
            Array.Sort(column);
            if (firstRisk is null && below > runs * 0.1) firstRisk = f.Today.AddDays(d);
            points.Add(new(f.Today.AddDays(d), Cents(sum / runs), Cents(At(column, 0.1)), Cents(At(column, 0.9))));
        }
        var lows = paths.Select(p => p.Min()).Order().ToArray(); var lowest = points.MinBy(p => p.Expected)!; var last = points[^1];
        return new(points, Months(f, totals, runs, days), f.Opening, last.Expected, last.Low, last.High, lowest.Date, lowest.Expected, Cents(At(lows, 0.1)),
            lows.Count(l => l < 0) / (double)runs, lows.Count(l => l < f.Buffer) / (double)runs, Math.Max(0, Cents(At(lows, 0.1)) - f.Buffer), firstRisk);
    }

    /// <summary>For each uncertain item (or linked group): where cash ends up, and how low it gets, if it does and if it doesn't happen.</summary>
    public static List<ItemImpact> Impacts(ForecastInput f, IEnumerable<ForecastItem> items, int runs = 300) => [.. items.GroupBy(i => i.Event is null ? $"#{i.Id}" : Key(i)).Take(12).Select(group =>
    {
        var ids = group.Select(i => i.Id).ToHashSet();
        ForecastResult With(int likelihood) => Run(f with { Items = [.. f.Items.Select(i => ids.Contains(i.Id) ? Copy(i, likelihood) : i)] }, runs);
        ForecastResult no = With(0), yes = With(100); var first = group.First();
        return new ItemImpact(first.Id, first.Event ?? first.Name, no.Closing, yes.Closing, no.Lowest, yes.Lowest);
    })];

    private static string Key(ForecastItem i) => $"{i.ScenarioId}/{i.Event!.ToUpperInvariant()}";
    private static int EventKey(ForecastItem i)
    {
        if (i.Event is null) return i.Id;
        var h = 17; foreach (var c in Key(i)) h = unchecked(h * 31 + c); return h & 0x7FFFFFFF;
    }

    private static ForecastItem Copy(ForecastItem i, int likelihood) => new() { Id = i.Id, ScenarioId = i.ScenarioId, Name = i.Name, Kind = i.Kind, Amount = i.Amount, Low = i.Low, High = i.High, StartDate = i.StartDate, EndDate = i.EndDate, Frequency = i.Frequency, Likelihood = likelihood, MaxDelayDays = i.MaxDelayDays, Event = i.Event, IncludesGst = i.IncludesGst, MatchText = i.MatchText, Enabled = i.Enabled };

    private static double[] Play(ForecastInput f, int run, int days, double[,] totals)
    {
        var flow = new double[days + 1]; var gst = new double[f.Gst.Count];
        void Add(double day, double amount, int group, double gstPart)
        {
            var d = (int)day; if (d < 0 || d > days || amount == 0) return;
            flow[d] += amount; totals[d, group] += amount;
            if (gstPart != 0) { var date = f.Today.DayNumber + d; for (var p = 0; p < f.Gst.Count; p++) if (date <= f.Gst[p].To.DayNumber) { gst[p] += gstPart; break; } }
        }

        // Percentage and payment-time what-ifs change the usual pattern rather than adding cash of their own.
        var salesUp = new List<(int From, int To, double Factor)>(); var costUp = new List<(int From, int To, double Factor)>(); var slower = new List<(int From, int To, double Days)>();
        foreach (var i in f.Items)
        {
            if (!i.Enabled) continue;
            var shared = DiceFor(run, i.Event is null ? 5 : 6, EventKey(i)); var dice = DiceFor(run, 7, i.Id);
            double happens = shared.Next(), delay = shared.Next(), size = dice.Next();
            if (happens * 100 >= i.Likelihood) continue;
            var amount = Triangular(i.Low ?? i.Amount, i.Amount, i.High ?? i.Amount, size); var late = (int)Math.Round(delay * i.MaxDelayDays);
            var from = i.StartDate.DayNumber - f.Today.DayNumber + late; var to = i.EndDate is { } e ? e.DayNumber - f.Today.DayNumber : int.MaxValue;
            switch (i.Kind)
            {
                case ForecastKind.SalesChangePercent: salesUp.Add((from, to, Math.Max(-1, amount / 100))); break;
                case ForecastKind.CostChangePercent: costUp.Add((from, to, Math.Max(-1, amount / 100))); break;
                case ForecastKind.CustomersPayLaterDays: slower.Add((from, to, amount)); break;
                default:
                    foreach (var date in Dates(i, f.Today, f.End))
                        Add(date.DayNumber - f.Today.DayNumber + late, amount, amount >= 0 ? PlannedIn : PlannedOut, i.IncludesGst ? amount * f.GstRate / (10000.0 + f.GstRate) : 0);
                    break;
            }
        }
        double Slower(double d) => slower.Where(s => d >= s.From && d <= s.To).Sum(s => s.Days);

        for (var k = 0; k < f.Open.Count; k++)
        {
            var o = f.Open[k]; var dice = DiceFor(run, 1, k); double day;
            if (o.Incoming)
            {
                // A customer's own record counts most; with little of it, lean on how customers pay in general.
                var own = f.LateBy.GetValueOrDefault(o.ContactId, []); var pool = own.Length > 0 && dice.Next() < own.Length / (own.Length + 3.0) ? own : f.LateAll;
                day = o.Due.DayNumber - f.Today.DayNumber + (pool.Length > 0 ? dice.Pick(pool) : dice.Next() * 7);
                // Already later than that: assume a few more weeks, longer the more overdue it is.
                if (day < 1) day = 1 + dice.Next() * Math.Clamp(14 + (f.Today.DayNumber - o.Due.DayNumber) / 2.0, 14, 60);
                day += Slower(Math.Max(0, o.Due.DayNumber - f.Today.DayNumber));
            }
            else { day = o.Due.DayNumber - f.Today.DayNumber; if (day < 1) day = 1 + dice.Next() * 7; }
            Add(day, o.Incoming ? o.Amount : -o.Amount, o.Incoming ? InvoicesDue : BillsDue, o.GstOnPayment ? o.Incoming ? o.Gst : -o.Gst : 0);
        }

        Usual(f.In, f.InDays, 2, true); Usual(f.Out, f.OutDays, 3, false);
        void Usual(TrendResult trend, double[] shape, int stream, bool incoming)
        {
            if (trend.Errors.Length == 0) return;
            var dice = DiceFor(run, stream, 0);
            // Part of each miss carries through the whole run (a good or bad year), the rest is month by month.
            var lasting = dice.Pick(trend.Errors) * 0.5; var month = new DateOnly(f.Today.Year, f.Today.Month, 1);
            for (var m = 0; m < trend.Forecast.Length; m++, month = month.AddMonths(1))
            {
                var size = trend.Forecast[m] * Math.Max(0, 1 + lasting + dice.Pick(trend.Errors) * 0.866);
                // Open invoices and bills due this month are part of the usual total, so only the rest is new.
                var known = 0.0; foreach (var o in f.Open) if (o.Incoming == incoming && InMonth(o.Expected, month, f.Today)) known += o.Amount;
                var length = DateTime.DaysInMonth(month.Year, month.Month); double left = 0, whole = 0; var first = month.DayNumber - f.Today.DayNumber;
                for (var d = 0; d < length; d++) { whole += shape[d]; if (first + d > 0) left += shape[d]; }
                if (left <= 0 || whole <= 0) continue;
                var fresh = Math.Max(0, size * left / whole - known);
                for (var d = 0; d < length; d++)
                {
                    var day = first + d; if (day <= 0 || day > days) continue;
                    var amount = fresh * shape[d] / left; foreach (var c in incoming ? salesUp : costUp) if (day >= c.From && day <= c.To) amount *= 1 + c.Factor;
                    if (amount <= 0) continue;
                    Add(incoming ? day + Slower(day) : day, incoming ? amount : -amount, incoming ? UsualIn : UsualOut, incoming ? amount * f.InGst : -amount * f.OutGst);
                }
            }
        }

        for (var p = 0; p < f.Gst.Count; p++)
        {
            var d = f.Gst[p].Due.DayNumber - f.Today.DayNumber; if (d < 0) d = 1;
            if (d <= days) { var pay = -(f.Gst[p].Known + gst[p]); flow[d] += pay; totals[d, GstLine] += pay; }
        }
        double balance = f.Opening; for (var d = 0; d <= days; d++) flow[d] = balance += flow[d];
        return flow;
    }

    /// <summary>An overdue invoice counts towards the current month, since that is when it is being chased.</summary>
    private static bool InMonth(DateOnly expected, DateOnly month, DateOnly today) { var d = expected < today ? today : expected; return d.Year == month.Year && d.Month == month.Month; }

    public static IEnumerable<DateOnly> Dates(ForecastItem i, DateOnly today, DateOnly end)
    {
        var last = i.EndDate is { } e && e < end ? e : end;
        for (var n = 0; n < 5000; n++)
        {
            var d = i.Frequency switch
            {
                Frequency.Weekly => i.StartDate.AddDays(7 * n),
                Frequency.Fortnightly => i.StartDate.AddDays(14 * n),
                Frequency.Monthly => i.StartDate.AddMonths(n),
                Frequency.TwoMonthly => i.StartDate.AddMonths(2 * n),
                Frequency.Quarterly => i.StartDate.AddMonths(3 * n),
                Frequency.Yearly => i.StartDate.AddYears(n),
                _ => i.StartDate
            };
            if (d > last) yield break;
            if (d > today) yield return d;
            if (i.Frequency == Frequency.Once) yield break;
        }
    }

    private static double Triangular(double low, double mid, double high, double u)
    {
        if (low > high) (low, high) = (high, low);
        mid = Math.Clamp(mid, low, high); if (high - low < 1e-9) return mid;
        var cut = (mid - low) / (high - low);
        return u < cut ? low + Math.Sqrt(u * (high - low) * (mid - low)) : high - Math.Sqrt((1 - u) * (high - low) * (high - mid));
    }

    private static List<ForecastMonth> Months(ForecastInput f, double[,] totals, int runs, int days)
    {
        var result = new List<ForecastMonth>(); double closing = f.Opening;
        for (var d = 0; d <= days;)
        {
            var date = f.Today.AddDays(d); var g = new double[Groups];
            for (; d <= days && f.Today.AddDays(d) is var x && x.Month == date.Month && x.Year == date.Year; d++) for (var k = 0; k < Groups; k++) g[k] += totals[d, k] / runs;
            var net = g.Sum(); closing += net;
            result.Add(new(date.ToString("yyyy-MM"), Cents(g[0]), Cents(g[1]), Cents(g[2]), Cents(g[3]), Cents(g[4]), Cents(g[5]), Cents(g[6]), Cents(net), Cents(closing)));
        }
        return result;
    }

    private static double At(double[] sorted, double p) => sorted[(int)Math.Clamp(Math.Round(p * (sorted.Length - 1)), 0, sorted.Length - 1)];
    private static long Cents(double v) => (long)Math.Round(v);
}
