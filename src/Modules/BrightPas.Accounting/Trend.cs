namespace BrightPas.Accounting;

/// <summary>The forecast of a monthly series, the method used, its past misses, and how it compared with a simple average.</summary>
public sealed record TrendResult(string Model, double[] Forecast, double[] Errors, double Accuracy, double SimpleAccuracy, int Tested);

/// <summary>
/// Forecasts a monthly series. Several methods are each made to "predict" past months they have not seen;
/// the one that would have been closest wins, and its real misses become the uncertainty range.
/// </summary>
public static class Trend
{
    private delegate double[] Method(double[] y, int horizon);
    private static readonly (string Name, int Needs, Method Run)[] Methods =
    [
        ("Average of the last 6 months", 1, (y, h) => Flat(Mean(y, 6), h)),
        ("Average of the last 3 months", 3, (y, h) => Flat(Mean(y, 3), h)),
        ("Average of the last 12 months", 9, (y, h) => Flat(Mean(y, 12), h)),
        ("Weighted towards recent months", 5, Smoothed),
        ("Growth or decline trend", 8, Damped),
        ("Same month last year, scaled", 15, SeasonalNaive),
        ("Seasonal pattern with trend", 25, (y, h) => Seasonal(y, h, Damped)),
        ("Seasonal pattern", 25, (y, h) => Seasonal(y, h, Smoothed)),
    ];

    public static TrendResult Fit(double[] history, int horizon)
    {
        if (history.Length == 0) return new("Not enough history", new double[horizon], [], 0, 0, 0);
        var y = Tame(history); var n = y.Length;
        (string Name, Method Run, List<double> Errors, double Score)? best = null; double simple = 0;
        foreach (var m in Methods.Where(m => m.Needs <= n))
        {
            double miss = 0, actual = 0; var errors = new List<double>();
            for (var origin = Math.Max(Math.Max(3, m.Needs - 1), n - 12); origin < n; origin++)
            {
                var steps = Math.Min(3, n - origin); var f = m.Run(y[..origin], steps);
                for (var s = 0; s < steps; s++)
                {
                    miss += Math.Abs(f[s] - history[origin + s]); actual += Math.Abs(history[origin + s]);
                    if (f[s] > 1) errors.Add(history[origin + s] / f[s] - 1);
                }
            }
            var score = actual > 0 ? miss / actual : 0;
            if (errors.Count == 0) score = double.MaxValue;
            if (best is null) { best = (m.Name, m.Run, errors, score); simple = score; }
            // A fancier method has to be clearly better, or luck would pick it.
            else if (score < best.Value.Score * 0.95) best = (m.Name, m.Run, errors, score);
        }
        var b = best!.Value;
        var spread = b.Errors.Count >= 4 ? b.Errors.Select(e => Math.Clamp(e, -0.95, 2)).ToArray() : [-0.35, -0.2, -0.1, 0, 0.1, 0.2, 0.35];
        var mean = spread.Average();
        var known = b.Score < double.MaxValue;
        return new(b.Name, b.Run(y, horizon).Select(v => Math.Max(0, v)).ToArray(), [.. spread.Select(e => e - mean)], known ? Math.Max(0, 1 - b.Score) : 0, simple < double.MaxValue ? Math.Max(0, 1 - simple) : 0, b.Errors.Count);
    }

    /// <summary>Pulls one-off spikes back to a believable level so they don't bend the trend.</summary>
    private static double[] Tame(double[] y)
    {
        if (y.Length < 6) return y;
        var median = Median(y); var spread = Median([.. y.Select(v => Math.Abs(v - median))]) * 1.4826;
        return spread <= 0 ? y : [.. y.Select(v => Math.Clamp(v, median - 4 * spread, median + 4 * spread))];
    }

    private static double Median(double[] v) { var s = v.Order().ToArray(); return s.Length % 2 == 1 ? s[s.Length / 2] : (s[s.Length / 2 - 1] + s[s.Length / 2]) / 2; }
    private static double Mean(double[] y, int last) => y[^Math.Min(last, y.Length)..].Average();
    private static double[] Flat(double v, int h) => [.. Enumerable.Repeat(v, h)];

    private static double[] Smoothed(double[] y, int h)
    {
        double bestError = double.MaxValue, best = y[^1];
        for (var a = 0.1; a < 0.85; a += 0.1)
        {
            double level = Mean(y[..Math.Min(3, y.Length)], 3), error = 0;
            foreach (var v in y) { error += (v - level) * (v - level); level += a * (v - level); }
            if (error < bestError) { bestError = error; best = level; }
        }
        return Flat(best, h);
    }

    /// <summary>Holt's method with the trend fading out, so growth isn't projected forever.</summary>
    private static double[] Damped(double[] y, int h)
    {
        const double phi = 0.9; double bestError = double.MaxValue, bestLevel = y[^1], bestTrend = 0;
        for (var a = 0.1; a < 0.85; a += 0.1)
            for (var b = 0.05; b < 0.35; b += 0.05)
            {
                var k = Math.Min(4, y.Length - 1); double level = y[0], trend = (y[k] - y[0]) / Math.Max(1, k), error = 0;
                foreach (var v in y.Skip(1))
                {
                    var f = level + phi * trend; error += (v - f) * (v - f);
                    var next = f + a * (v - f); trend = b * (next - level) + (1 - b) * phi * trend; level = next;
                }
                if (error < bestError) (bestError, bestLevel, bestTrend) = (error, level, trend);
            }
        var result = new double[h]; double sum = 0, p = 1;
        for (var i = 0; i < h; i++) { p *= phi; sum += p; result[i] = Math.Max(0, bestLevel + sum * bestTrend); }
        return result;
    }

    private static double[] SeasonalNaive(double[] y, int h)
    {
        var k = Math.Min(12, y.Length - 12); double now = y[^k..].Sum(), then = y[^(k + 12)..^12].Sum(); var growth = then > 0 ? Math.Clamp(now / then, 0.5, 2) : 1;
        return [.. Enumerable.Range(0, h).Select(i => y[y.Length - 12 + i % 12] * growth)];
    }

    private static double[] Seasonal(double[] y, int h, Method inner)
    {
        var n = y.Length; var ratios = new List<double>[12]; for (var i = 0; i < 12; i++) ratios[i] = [];
        for (var i = 6; i < n - 6; i++)
        {
            var centred = (y[(i - 6)..(i + 6)].Average() + y[(i - 5)..(i + 7)].Average()) / 2;
            if (centred > 0) ratios[i % 12].Add(y[i] / centred);
        }
        // Few years means noisy ratios, so pull each half-way towards "no season".
        var index = ratios.Select(r => r.Count == 0 ? 1 : (r.Sum() + 1) / (r.Count + 1)).ToArray(); var scale = index.Average(); if (scale <= 0) return inner(y, h);
        for (var i = 0; i < 12; i++) index[i] = Math.Max(0.05, index[i] / scale);
        var flat = inner([.. y.Select((v, i) => v / index[i % 12])], h);
        return [.. flat.Select((v, i) => v * index[(n + i) % 12])];
    }
}
