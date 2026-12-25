using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Lis;

namespace BrightPAS.Modules.Tests;

/// <summary>0.59.0 Laboratory (LIS): tests and flags, ordering, collection, receipt, rejection, bench and analyser-file results, critical
/// authorisation, amendments, quality control gate, turnaround, figures and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class LisTests
{
    private static async Task<(LisTest K, LisTest Hb, LisTest Cul)> SetUpAsync(LisService svc)
    {
        var (k, e1) = await svc.SaveTestAsync(new(null, "k", "Potassium", "Biochemistry", "Blood", "SST", false, "mmol/L", 1, 3.5m, 5.2m, 2.5m, 6.5m, 4, true), "admin");
        var (hb, e2) = await svc.SaveTestAsync(new(null, "HB", "Haemoglobin", "Haematology", "Blood", "EDTA", false, "g/L", 0, 115, 165, 70, 200, 2, true), "admin");
        var (cul, e3) = await svc.SaveTestAsync(new(null, "UCUL", "Urine culture", "Microbiology", "Urine", null, true, "ignored", 0, 1, 2, null, null, 72, true), "admin");
        Assert.Empty(e1.Concat(e2).Concat(e3));
        return (k!, hb!, cul!);
    }

    [Fact]
    public async Task Tests_are_checked_and_results_are_flagged()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<LisService>();
        var (k, _, cul) = await SetUpAsync(svc);
        Assert.Equal("K", k.Code);
        Assert.Null(cul.Unit);
        Assert.Null(cul.RefLow);
        Assert.Contains("critical low", (await svc.SaveTestAsync(new(null, "X", "Bad", "Biochemistry", "Blood", null, false, null, 1, 3, 5, 4, null, 4, true), "admin")).Errors.Single());
        Assert.Contains("already uses", (await svc.SaveTestAsync(new(null, "K", "Again", "Biochemistry", "Blood", null, false, null, 1, null, null, null, null, 4, true), "admin")).Errors.Single());
        Assert.Equal(["LL", "L", "N", "H", "HH"], new decimal[] { 2.4m, 3.4m, 4.0m, 5.3m, 6.6m }.Select(v => LisService.FlagFor(k, v)));
        Assert.Null(LisService.FlagFor(cul, 1));
        Assert.Equal("3.5–5.2", LisService.Range(k));
    }

    [Fact]
    public async Task An_order_goes_from_collection_to_authorised_with_a_critical_result_phoned_through()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<LisService>();
        var (k, hb, cul) = await SetUpAsync(svc);

        Assert.Contains("1 to 30 tests", (await svc.OrderAsync(new(p.Id, [], LisPriority.Routine, LisSource.Inpatient, null, null), "dr")).Errors.Single());
        var (o, e) = await svc.OrderAsync(new(p.Id, [k.Id, hb.Id, k.Id], LisPriority.Urgent, LisSource.Emergency, "Weak", "Dr Reid"), "dr");
        Assert.Empty(e);
        Assert.Equal("LB000001", o!.Number);
        Assert.Equal(2, o.Results.Count);

        Assert.Equal("Only a collected specimen can be received.", await svc.ReceiveAsync(o.Id, "sci"));
        Assert.Null(await svc.CollectAsync(o.Id, "nurse"));
        Assert.Equal("Results can be entered once the specimen is received, and before authorising.", await svc.EnterAsync(o.Id, [new(k.Id, 4, null)], "sci"));
        Assert.Null(await svc.ReceiveAsync(o.Id, "sci"));
        Assert.Single(await svc.ListAsync("bench"));
        Assert.Equal(120, (await svc.RowAsync(o.Id))!.DueInMinutes);

        Assert.Null(await svc.EnterAsync(o.Id, [new(k.Id, 6.84m, null), new(hb.Id, null, null)], "sci"));
        var row = (await svc.RowAsync(o.Id))!;
        Assert.Equal(("Received", 1, true), (row.Status, row.ResultsIn, row.HasCritical));
        Assert.Equal(6.8m, row.Results.Single(r => r.TestId == k.Id).Value);
        Assert.Equal("Some results are still outstanding.", await svc.AuthoriseAsync(o.Id, new(null, null), "sci"));
        Assert.Equal("Results are already entered for this specimen.", await svc.RejectAsync(o.Id, "x", "sci"));

        Assert.Null(await svc.EnterAsync(o.Id, [new(hb.Id, 131, null)], "sci"));
        Assert.Equal("Resulted", (await svc.RowAsync(o.Id))!.Status);
        Assert.Contains("say who was told", await svc.AuthoriseAsync(o.Id, new(null, " "), "sci"));
        h.Clock.Advance(TimeSpan.FromMinutes(45));
        Assert.Null(await svc.AuthoriseAsync(o.Id, new("Repeat advised", "Dr Reid by phone"), "sci"));
        row = (await svc.RowAsync(o.Id))!;
        Assert.Equal(("Authorised", true, "Dr Reid by phone"), (row.Status, row.Critical, row.CriticalToldTo));
        Assert.Single(await svc.ListAsync("recent"));

        Assert.Equal("Say why the result is changed.", await svc.AmendAsync(o.Id, new(hb.Id, 13.1m, null, null), "sci"));
        Assert.Null(await svc.AmendAsync(o.Id, new(hb.Id, 113, null, "Transcription error"), "sci"));
        row = (await svc.RowAsync(o.Id))!;
        Assert.Equal("L", row.Results.Single(r => r.TestId == hb.Id).Flag);
        Assert.Contains("HB 131 → 113: Transcription error", row.Amendments);

        var stats = await svc.StatsAsync(new(2026, 11, 9), new(2026, 11, 9));
        Assert.Equal((1, 1, 1, 45), (stats.Ordered, stats.Authorised, stats.Critical, stats.MedianTurnaroundMinutes));

        // A culture (text result), specimen rejection and cancellation.
        var (c, _) = await svc.OrderAsync(new(p.Id, [cul.Id], LisPriority.Routine, LisSource.Outpatient, null, null), "dr");
        Assert.Null(await svc.CollectAsync(c!.Id, "nurse"));
        Assert.Contains("Say why", await svc.RejectAsync(c.Id, null, "sci"));
        Assert.Null(await svc.RejectAsync(c.Id, "Unlabelled", "sci"));
        var (x, _) = await svc.OrderAsync(new(p.Id, [cul.Id], LisPriority.Routine, LisSource.Outpatient, null, null), "dr");
        Assert.Null(await svc.CancelAsync(x!.Id, "Duplicate", "dr"));
        Assert.Equal(["Unlabelled"], (await svc.StatsAsync(new(2026, 11, 9), new(2026, 11, 9))).RejectReasons.Select(r => r.Key));

        var other = await h.PatientAsync("Second", "Person", nhi: null);
        Assert.Equal(3, await svc.MergeAsync(other.Id, p.Id));
        Assert.Equal(3, (await svc.ForPatientAsync(other.Id)).Count);
    }

    [Fact]
    public async Task Analyser_files_and_the_quality_control_gate()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<LisService>();
        var (k, hb, cul) = await SetUpAsync(svc);
        var (o, _) = await svc.OrderAsync(new(p.Id, [k.Id, hb.Id, cul.Id], LisPriority.Routine, LisSource.Inpatient, null, null), "dr");
        Assert.Null(await svc.CollectAsync(o!.Id, "nurse"));
        Assert.Null(await svc.ReceiveAsync(o.Id, "sci"));

        var imp = await svc.ImportAsync("lab number,test,value\nLB000001,K,4.1\nLB000001,HB,abc\nLB000009,K,4\nLB000001,XX,1\nLB000001,HB,140\nLB000001,UCUL,Mixed growth, likely contaminant", "analyser1");
        Assert.Equal(3, imp.Filed);
        Assert.Equal(3, imp.Problems.Count);
        var row = (await svc.RowAsync(o.Id))!;
        Assert.Equal("Resulted", row.Status);
        Assert.Equal("Mixed growth, likely contaminant", row.Results.Single(r => r.TestId == cul.Id).Display);
        Assert.All(row.Results, r => Assert.Equal("analyser", r.Source));

        Assert.Empty(await svc.SaveSettingsAsync(new(true, 2, 1), "admin"));
        Assert.Contains("no passing quality control", await svc.AuthoriseAsync(o.Id, new(null, null), "sci"));
        Assert.Contains("needs a note", (await svc.RecordQcAsync(new(k.Id, "Normal", 4.5m, 0.1m, 4.9m, null), "sci")).Error);
        var (fail, _) = await svc.RecordQcAsync(new(k.Id, "Normal", 4.5m, 0.1m, 4.9m, "New reagent"), "sci");
        Assert.Equal(("Fail", 4.0m), (fail!.Outcome, fail.Z));
        Assert.Equal("Warn", (await svc.RecordQcAsync(new(hb.Id, "Low", 80, 2, 85, null), "sci")).Row!.Outcome);
        Assert.Contains("Potassium", await svc.AuthoriseAsync(o.Id, new(null, null), "sci"));
        Assert.Equal("Pass", (await svc.RecordQcAsync(new(k.Id, "Normal", 4.5m, 0.1m, 4.52m, null), "sci")).Row!.Outcome);
        Assert.Null(await svc.AuthoriseAsync(o.Id, new(null, null), "sci"));
        Assert.Equal(3, (await svc.QcAsync(new(2026, 11, 9))).Count);
        Assert.Equal("Choose a test with a number result.", (await svc.RecordQcAsync(new(cul.Id, "Normal", 1, 1, 1, null), "sci")).Error);
    }
}
