namespace BrightPas.Accounting.Tests;

public class ForecastTests
{
    private static readonly DateOnly Today = new(2026, 6, 15); private static readonly double[] Even = [.. Enumerable.Repeat(1.0, 31)]; private static readonly TrendResult None = new("", new double[20], [], 0, 0, 0);
    private static ForecastInput Input(params ForecastItem[] items) => new(Today, Today.AddMonths(6), 1_000_000, 0, None, None, Even, Even, 0, 0, [], new Dictionary<int, int[]>(), [], items, [], 1500);
    private static ForecastItem Cash(int id, long amount, int days, int likelihood = 100, string? ev = null) => new() { Id = id, Name = "x", Amount = amount, StartDate = Today.AddDays(days), Likelihood = likelihood, Event = ev };

    [Fact]
    public void Certain_items_land_on_their_day_and_every_total_agrees()
    {
        var rent = Cash(1, -10_000, 16); rent.Frequency = Frequency.Monthly; var r = ForecastEngine.Run(Input(rent, Cash(2, 50_000, 40)));
        Assert.Equal(1_000_000, r.Days[15].Expected); Assert.Equal(990_000, r.Days[16].Expected); Assert.Equal(1_000_000 - 6 * 10_000 + 50_000, r.Closing); Assert.Equal(r.Closing, r.ClosingLow); Assert.Equal(r.Closing, r.Months[^1].Closing);
    }

    [Fact]
    public void Likelihood_is_respected_and_linked_items_move_together()
    {
        var alone = ForecastEngine.Run(Input(Cash(1, -2_000_000, 10, 30)), 4000); Assert.InRange(alone.ChanceBelowZero, 0.27, 0.33); Assert.InRange(alone.Closing, 1_000_000 - 660_000, 1_000_000 - 540_000);
        // Cost and income that cancel: linked they never leave a hole at the end, unlinked they often do.
        var linked = ForecastEngine.Run(Input(Cash(1, -900_000, 10, 50, "job"), Cash(2, 900_000, 20, 50, "job"))); Assert.Equal(linked.ClosingLow, linked.ClosingHigh);
        var apart = ForecastEngine.Run(Input(Cash(1, -900_000, 10, 50), Cash(2, 900_000, 20, 50))); Assert.True(apart.ClosingHigh - apart.ClosingLow > 1_000_000);
    }

    [Fact]
    public void Late_payers_and_pay_later_what_ifs_push_money_out()
    {
        OpenDoc[] open = [new(100_000, 0, Today.AddDays(10), Today.AddDays(30), 5, true, false)]; var input = Input() with { Open = open, LateBy = new Dictionary<int, int[]> { [5] = [.. Enumerable.Repeat(20, 40)] }, LateAll = [20] };
        var r = ForecastEngine.Run(input); Assert.Equal(1_000_000, r.Days[29].Expected); Assert.Equal(1_100_000, r.Days[30].Expected);
        var later = ForecastEngine.Run(input with { Items = [new() { Id = 9, Kind = ForecastKind.CustomersPayLaterDays, Amount = 15, StartDate = Today }] }); Assert.Equal(1_000_000, later.Days[44].Expected); Assert.Equal(1_100_000, later.Days[45].Expected);
    }

    [Fact]
    public void Sales_drop_scales_usual_income_and_gst_follows()
    {
        var trend = new TrendResult("", [.. Enumerable.Repeat(115_000.0, 20)], [0], 0, 0, 0); GstDue[] gst = [new(new(2026, 6, 1), new(2026, 7, 31), new(2026, 8, 28), 0)]; var b = Input() with { In = trend, InGst = 15 / 115.0, Gst = gst, End = Today.AddMonths(3) };
        var r = ForecastEngine.Run(b); var july = r.Months[1]; Assert.InRange(july.UsualIncome, 114_990, 115_010); Assert.InRange(r.Months[2].Gst, -22_600, -22_400);
        var down = ForecastEngine.Run(b with { Items = [new() { Id = 1, Kind = ForecastKind.SalesChangePercent, Amount = -20, StartDate = new(2026, 7, 1) }] }); Assert.InRange(down.Months[1].UsualIncome, 91_990, 92_010);
    }

    [Fact]
    public void Open_invoices_are_not_counted_twice()
    {
        var trend = new TrendResult("", [.. Enumerable.Repeat(100_000.0, 20)], [0], 0, 0, 0); var due = new DateOnly(2026, 7, 10); var r = ForecastEngine.Run(Input() with { In = trend, Open = [new(60_000, 0, due, due, 1, true, false)], LateAll = [0] });
        Assert.Equal(60_000, r.Months[1].InvoicesDue); Assert.InRange(r.Months[1].UsualIncome, 39_990, 40_010);
    }

    private static double[] Series(int n, Func<int, double> level, double noise, int seed) { var r = new Random(seed); return [.. Enumerable.Range(0, n).Select(i => level(i) * (1 + noise * (r.NextDouble() + r.NextDouble() + r.NextDouble() - 1.5)))]; }

    [Fact]
    public void Seasons_and_growth_are_learned_and_noise_is_not_mistaken_for_them()
    {
        double Season(int i) => 100_000 * (1 + 0.5 * Math.Sin(i * Math.PI / 6)); var s = Trend.Fit(Series(36, Season, 0.05, 1), 6); for (var i = 0; i < 6; i++) Assert.InRange(s.Forecast[i] / Season(36 + i), 0.8, 1.2); Assert.True(s.Accuracy > s.SimpleAccuracy + 0.1);
        var growing = Trend.Fit(Series(20, i => 50_000 + 4_000 * i, 0.03, 2), 2); Assert.InRange(growing.Forecast[0], 120_000, 142_000);
        var flat = Trend.Fit(Series(30, _ => 100_000, 0.2, 3), 6); Assert.All(flat.Forecast, f => Assert.InRange(f, 80_000, 120_000)); Assert.Empty(Trend.Fit([], 3).Errors);
    }

    /// <summary>The range says "8 times in 10". Make many businesses whose next six months are known, and count.</summary>
    [Fact]
    public void Likely_range_holds_about_as_often_as_it_claims()
    {
        int inside = 0, total = 240; var today = new DateOnly(2026, 6, 30);
        Parallel.For(0, total, k =>
        {
            var y = Series(30, i => 100_000 * (1 + 0.15 * Math.Sin(i * Math.PI / 6 + k)), 0.35, k + 100); var f = Input() with { Today = today, End = today.AddMonths(6), Opening = 0, In = Trim(Trend.Fit(y[..24], 7)) };
            var r = ForecastEngine.Run(f, 400); var actual = y[24..].Sum(); if (actual >= r.ClosingLow && actual <= r.ClosingHigh) Interlocked.Increment(ref inside);
        });
        static TrendResult Trim(TrendResult t) => t with { Forecast = [0, .. t.Forecast[..6]] };
        Assert.InRange(inside / (double)total, 0.70, 0.95);
    }
}
