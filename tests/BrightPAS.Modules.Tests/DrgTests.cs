using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Drg;

namespace BrightPAS.Modules.Tests;

/// <summary>0.61.0 DRG groupers and casemix: rule order, complications, age, same-day / short-stay / long-stay weights, funding, table and rule files,
/// the version in use, episodes, official grouper export/results, refresh from coding, figures and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class DrgTests
{
    private const string Table = "code,title,mdc,weight,sameday,alos,lowtrim,hightrim,perdiem\nG48A,Colonoscopy cc,06,1.2,0.62,3.5,1,10,0.15\nG48B,Colonoscopy,06,0.55,0.38,1.2,1,5,0.12\n" +
        "H08B,Lap chole,07,1.45,,1.8,2,6,0.2\nP01Z,Child,15,0.9,,2,1,5,0.1\n";
    private const string Rules = "sequence,drg,dx,px,cc,min\n5,P01Z,,,,0,0,15\n10,G48A,,32090;32093,E11;I50,1\n20,G48B,,32090,,0\n30,H08B,K80,30445,,0\n";

    private static DrgGroup G(string code, decimal w, decimal? sd, int lo, int hi, decimal pd) => new() { Code = code, Title = code, Weight = w, SameDayWeight = sd, LowTrim = lo, HighTrim = hi, PerDiem = pd };

    [Fact]
    public void Grouper_picks_the_first_matching_rule_and_adjusts_the_weight_for_the_stay()
    {
        Assert.Equal("K8020", Grouper.Norm(" k80.20 "));
        Assert.Equal(["E119", "I10"], Grouper.Codes("e11.9; I10, E11.9"));
        var groups = new[] { G("A", 2m, 1m, 2, 6, 0.25m), G("B", 1m, null, 2, 6, 0.1m) }.ToDictionary(g => g.Code, StringComparer.Ordinal);
        var rules = new[]
        {
            new DrgRule { Sequence = 20, DrgCode = "B", Procedures = "30445" },
            new DrgRule { Sequence = 10, DrgCode = "A", Procedures = "30445", Complications = "E11;I50", MinComplications = 1 },
            new DrgRule { Sequence = 30, DrgCode = "Z", Diagnoses = "R69" },
        };
        var d = new DateOnly(2026, 11, 1);
        GroupResult Run(int los, string pdx, string[] other, string[] px) => Grouper.Group(new("F", 46, d, d.AddDays(los), pdx, other, px), rules, groups, 5000m);

        var inlier = Run(3, "K80.20", ["E11.9"], ["30445-00"]);
        Assert.Equal(("A", StayBand.Inlier, 2m, 10000m), (inlier.DrgCode, inlier.Band, inlier.Weight, inlier.Funding));
        Assert.Contains("1 complication code", inlier.Trace, StringComparison.Ordinal);
        var plain = Run(0, "K80.20", ["I10"], ["30445-00"]);
        Assert.Equal(("B", StayBand.ShortStay, 0.5m), (plain.DrgCode, plain.Band, plain.Weight));
        var sameDay = Run(0, "K80.20", ["I50.0"], ["30445-00"]);
        Assert.Equal((StayBand.SameDay, 1m), (sameDay.Band, sameDay.Weight));
        var shortStay = Run(1, "K80.20", ["E11.9"], ["30445-00"]);
        Assert.Equal((StayBand.ShortStay, 1m), (shortStay.Band, shortStay.Weight));
        var longStay = Run(10, "K80.20", ["E11.9"], ["30445-00"]);
        Assert.Equal((StayBand.LongStay, 3m, 15000m), (longStay.Band, longStay.Weight, longStay.Funding));
        Assert.False(Run(2, "J18.9", [], []).Grouped);
        var missing = Run(2, "R69", [], []);
        Assert.Equal((false, "Z"), (missing.Grouped, missing.DrgCode));
        Assert.Contains("not in the DRG table", missing.Trace, StringComparison.Ordinal);
        Assert.False(Run(2, "", [], []).Grouped);
    }

    [Fact]
    public async Task Tables_episodes_grouping_official_grouper_files_and_figures()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var child = await h.PatientAsync("Young", "Kid", nhi: null, dob: new DateOnly(2018, 3, 1));
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<DrgService>();
        Assert.Equal(5, (await svc.SaveVersionAsync(new(null, "", "", "XX", "dollars", 0, true, null), "admin")).Errors.Count);
        var (v, _) = await svc.SaveVersionAsync(new(null, "AR-DRG 11.0", "Test", "AU", "aud", 6000m, true, null), "admin");
        Assert.Equal("AUD", v!.Currency);
        Assert.False(v.IsDemo);
        Assert.True((await svc.SaveVersionAsync(new(null, "DEMO", "Demo", "AU", "AUD", 1m, true, null, IsDemo: true), "admin")).Version!.IsDemo);
        Assert.Contains("already used", (await svc.SaveVersionAsync(new(null, "AR-DRG 11.0", "Copy", "AU", "AUD", 1m, true, null), "admin")).Errors.Single());
        Assert.Contains("Load the DRG table", (await svc.UseVersionAsync(v.Id, "admin")).Single());
        Assert.Contains("Load the DRG table", (await svc.ImportRulesAsync(v.Id, Rules, "admin")).Problems.Single());

        var bad = await svc.ImportGroupsAsync(v.Id, Table + "X1,Bad,01,abc,,1,1,2,0\nX2,Short\nG48B,Twice,06,1,,1,1,2,0\n", "admin");
        Assert.Equal(4, bad.Added);
        Assert.Equal(3, bad.Problems.Count);
        var rules = await svc.ImportRulesAsync(v.Id, Rules + "40,NOPE,,,,0\n50,G48B,,,,2\n", "admin");
        Assert.Equal((4, 2), (rules.Added, rules.Problems.Count));
        Assert.Contains("Choose the grouper version", (await svc.GroupAllAsync(false, "coder")).Errors.Single());

        var today = new DateOnly(2026, 11, 9);
        var (waiting, _) = await svc.AddEpisodeAsync(new(p.Id, "E1", today.AddDays(-3), today.AddDays(-3), "Home", "K63.5", null, "32090-00"), "coder");
        Assert.Equal(EpisodeState.ToGroup, waiting!.State);
        Assert.Empty(await svc.UseVersionAsync(v.Id, "admin"));
        var g = await svc.GroupAllAsync(false, "coder");
        Assert.Equal((1, 0), (g.Grouped, g.Ungroupable));
        Assert.Equal(3, (await svc.AddEpisodeAsync(new(p.Id, null, today, today.AddDays(1), "Gone", "1", null, null), "coder")).Errors.Count);
        await svc.AddEpisodeAsync(new(p.Id, "E2", today.AddDays(-14), today.AddDays(-2), "Home", "K63.5", "E11.9", "32093-00"), "coder");
        await svc.AddEpisodeAsync(new(p.Id, "E3", today.AddDays(-5), today.AddDays(-4), "Transfer", "K80.20", null, "30445-00"), "coder");
        await svc.AddEpisodeAsync(new(child.Id, "E4", today.AddDays(-2), today.AddDays(-1), "Home", "J18.9", null, null), "coder");
        await svc.AddEpisodeAsync(new(p.Id, "E5", today.AddDays(-2), today.AddDays(-1), "Died", "J18.9", null, null), "coder");

        var all = (await svc.EpisodesAsync("all", null, null)).ToDictionary(e => e.Reference);
        Assert.Equal(("G48B", "SameDay", 0.38m, 2280m), (all["E1"].DrgCode, all["E1"].Band, all["E1"].Weight, all["E1"].Funding));
        Assert.Equal(("G48A", "LongStay", 1.5m), (all["E2"].DrgCode, all["E2"].Band, all["E2"].Weight));
        Assert.Equal(("H08B", "ShortStay", 0.725m), (all["E3"].DrgCode, all["E3"].Band, all["E3"].Weight));
        Assert.Equal(("P01Z", 8), (all["E4"].DrgCode, all["E4"].AgeYears));
        Assert.Equal("Ungroupable", all["E5"].State);
        Assert.Single(await svc.EpisodesAsync("ungroupable", null, null));
        Assert.Equal(2, (await svc.EpisodesAsync("outliers", null, null)).Count);

        var (csv, n) = await svc.ExportAsync(false);
        Assert.Equal(5, n);
        Assert.StartsWith(DrgService.ExportHeader, csv, StringComparison.Ordinal);
        Assert.Contains("E2,F,46,2026-10-26,2026-11-07,12,Home,K635,E119,3209300", csv, StringComparison.Ordinal);
        var res = await svc.ImportResultsAsync("episode,drg,weight\nE5,E62C,0.9\nE3,H08B,\nE9,G48B,1\nE1,ZZZZ,\n", "coder");
        Assert.Equal((2, 2), (res.Updated, res.Problems.Count));
        all = (await svc.EpisodesAsync("all", null, null)).ToDictionary(e => e.Reference);
        Assert.Equal(("E62C", 5400m, "external", "Grouped"), (all["E5"].DrgCode, all["E5"].Funding, all["E5"].GroupedBy, all["E5"].State));
        Assert.Equal(0.725m, all["E3"].Weight);
        await svc.GroupAllAsync(true, "coder");
        Assert.Equal("E62C", (await svc.EpisodesAsync("all", null, null)).Single(e => e.Reference == "E5").DrgCode);

        var src = new SourceEpisode(Guid.NewGuid(), p.Id, "C1", today.AddDays(-6), today.AddDays(-6), "Home", "K63.5", [], ["32090-00"]);
        Assert.Equal((1, 0), ((await svc.AddFromSourceAsync([src], "coder")).Added, 0));
        Assert.Equal(0, (await svc.AddFromSourceAsync([src], "coder")).Updated);
        Assert.Equal(1, (await svc.AddFromSourceAsync([src with { OtherDiagnoses = ["E11.9"] }], "coder")).Updated);
        await svc.GroupAllAsync(false, "coder");
        var c1 = (await svc.EpisodesAsync("all", null, null)).Single(e => e.Reference == "C1");
        Assert.Equal(("G48A", 0.62m), (c1.DrgCode, c1.Weight));
        Assert.Contains("changed in Coding", (await svc.RemoveEpisodeAsync(c1.Id, "coder")).Single());

        var stats = await svc.StatsAsync(today.AddDays(-30), today);
        Assert.Equal((6, 6, 0, 0), (stats.Episodes, stats.Grouped, stats.Ungroupable, stats.ToGroup));
        Assert.Equal(0.38m + 1.5m + 0.725m + 0.9m + 0.9m + 0.62m, stats.TotalWeight);
        Assert.Equal(Math.Round(stats.TotalWeight / 6, 4), stats.CasemixIndex);
        Assert.Equal("G48A", stats.TopDrgs[0].Code);

        Assert.Empty(await svc.RemoveEpisodeAsync(all["E1"].Id, "coder"));
        var other = await h.PatientAsync("Second", "Person", nhi: null);
        Assert.Equal(4, await svc.MergeAsync(other.Id, p.Id));
    }
}
