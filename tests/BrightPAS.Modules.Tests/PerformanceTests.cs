using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Insight;
using BrightPAS.Modules.Performance;

namespace BrightPAS.Modules.Tests;

/// <summary>0.77.0 Quality and costing: data quality rules and scores, benchmark import and verdicts, costing lines, registry cases and batches.</summary>
public sealed class PerformanceTests
{
    private static readonly DatasetInfo Adm = new("admissions", "Admissions", "", "Test", "admitted",
        [new("number", "Admission", ColType.Text), new("ward", "Ward", ColType.Text), new("status", "Status", ColType.Text), new("specialty", "Specialty", ColType.Text),
         new("admitted", "Admitted", ColType.Date), new("discharged", "Discharged", ColType.Date), new("destination", "To", ColType.Text)], []);

    private sealed class Data(List<object?[]> rows) : IReportData
    {
        public IReadOnlyList<DatasetInfo> Datasets => [Adm];
        public Task<List<object?[]>> LoadAsync(string dataset, DateOnly fromDay, DateOnly toDay, CancellationToken ct) => Task.FromResult(rows);
    }

    private static readonly DateOnly D = new(2026, 3, 1);

    [Fact]
    public async Task Data_quality_scores_each_rule_and_names_records_to_fix()
    {
        List<object?[]> rows =
        [
            ["A1", "Ward 1", "Discharged", "Surgery", D, D.AddDays(2), "Home"],
            ["A2", null, "Discharged", "Surgery", D, D.AddDays(-1), null],
            ["A3", "Ward 2", "Requested", "", null, null, null],
        ];
        var o = DataQualityService.Evaluate(Adm, rows);
        var ward = o.Single(x => x.Rule.Key == "ward");
        Assert.Equal((2, 1, 50m), (ward.Checked, ward.Failed, ward.Score)); // a requested admission isn't checked
        Assert.Equal(["A2"], ward.Examples);
        Assert.Equal(1, o.Single(x => x.Rule.Key == "order").Failed);
        Assert.Equal(1, o.Single(x => x.Rule.Key == "specialty").Failed);
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<DataQualityService>();
        var run = await svc.RunAsync(new Data(rows), D, D.AddDays(5), "coder");
        Assert.Equal(run.Checked - run.Failed, (int)Math.Round(run.Score * run.Checked / 100m));
        Assert.Equal(4, (await svc.ResultsAsync(run.Id)).Count);
    }

    [Fact]
    public async Task Benchmarks_load_from_files_and_compare()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<BenchmarkService>();
        Assert.NotEmpty((await svc.ImportAsync("dosc,Peers,2026-01-01,2026-03-31,abc,lower", ["dosc"], "quality")).Errors);
        Assert.NotEmpty((await svc.ImportAsync("nope,Peers,2026-01-01,2026-03-31,2.5,lower", ["dosc"], "quality")).Errors);
        var r = await svc.ImportAsync("indicator,peer,from,to,value,better,source\ndosc,NZ day surgery,2026-01-01,2026-03-31,2.5,lower,Benchmark club\ncir,NZ endoscopy,2026-01-01,2026-03-31,95,higher", ["dosc", "cir"], "quality");
        Assert.Equal((2, 0), (r.Added, r.Updated));
        Assert.Equal((0, 1), ((await svc.ImportAsync("dosc,NZ day surgery,2026-01-01,2026-03-31,3.0,lower", ["dosc"], "quality")).Added, 1));
        var list = await svc.ListAsync();
        var dosc = list.Single(b => b.Indicator == "dosc");
        Assert.Equal(3.0m, dosc.Value);
        Assert.Equal("Better", BenchmarkService.Verdict(1.0m, dosc));
        Assert.Equal("Similar", BenchmarkService.Verdict(3.1m, dosc));
        Assert.Equal("Worse", BenchmarkService.Verdict(5m, dosc));
        Assert.Equal("Worse", BenchmarkService.Verdict(80m, list.Single(b => b.Indicator == "cir")));
        Assert.Equal("No data", BenchmarkService.Verdict(null, dosc));
    }

    [Fact]
    public async Task Costing_prices_each_event_line_by_line()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<CostingService>();
        Assert.NotEmpty(await svc.SaveRateAsync(new(null, "", "x", CostDriver.BedDay, 1, "", true), "finance"));
        Assert.Empty(await svc.SaveRateAsync(new(null, "thmin", "Theatre minute", CostDriver.TheatreMinute, 25, "Theatre staff", true), "finance"));
        Assert.Empty(await svc.SaveRateAsync(new(null, "THCASE", "Theatre case overhead", CostDriver.TheatreCase, 300, "Theatre overheads", true), "finance"));
        Assert.Empty(await svc.SaveRateAsync(new(null, "BED", "Bed-day", CostDriver.BedDay, 900, "Wards", false), "finance"));
        Assert.Contains("There is already a rate THMIN.", await svc.SaveRateAsync(new(null, "THMIN", "Again", CostDriver.TheatreMinute, 1, "", true), "finance"));
        var ev = new CostEvent(Guid.NewGuid(), CostKind.Theatre, "B1", D, "Hernia repair", new Dictionary<CostDriver, decimal> { [CostDriver.TheatreMinute] = 60, [CostDriver.TheatreCase] = 1, [CostDriver.BedDay] = 1 }, 2500m);
        var (lines, total) = CostingService.Cost(ev, await svc.RatesAsync());
        Assert.Equal(1800m, total); // the inactive bed-day rate is not used
        Assert.Contains("Theatre minute: 60 × $25.00 = $1500.00", lines, StringComparison.Ordinal);
        var run = await svc.RunAsync(D, D, [ev, ev with { Reference = "B2", Revenue = null }], "finance");
        Assert.Equal((2, 3600m, 2500m), (run.Events, run.Cost, run.Revenue));
        var sum = Assert.Single(await svc.SummaryAsync(run.Id));
        Assert.Equal(("Hernia repair", 2, 3600m, (decimal?)2500m), (sum.Label, sum.Events, sum.Cost, sum.Revenue));
    }

    [Fact]
    public async Task Registry_cases_are_found_checked_and_sent_in_batches()
    {
        Assert.Equal("HERNIA", RegistryService.Match("Laparoscopic inguinal hernia repair")!.Id);
        Assert.Null(RegistryService.Match("Carpal tunnel release"));
        var hernia = RegistryService.Registry("HERNIA")!;
        Assert.Equal(4, RegistryService.Check(hernia, new Dictionary<string, string>()).Count);
        Assert.Contains("Mesh used: pick one of Yes, No.", RegistryService.Check(hernia, new Dictionary<string, string> { ["type"] = "Inguinal", ["approach"] = "Open", ["mesh"] = "maybe", ["recurrent"] = "No" }));
        Assert.Contains("Boston bowel prep score (0–9): must be 0 to 9.", RegistryService.Check(RegistryService.Registry("ENDO")!, new Dictionary<string, string> { ["caecum"] = "Yes", ["withdrawal"] = "8", ["bbps"] = "12", ["polyps"] = "0" }));
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<RegistryService>();
        var p = Guid.NewGuid();
        RegistryCase[] cases = [new(Guid.NewGuid(), p, "Open umbilical hernia repair", D), new(Guid.NewGuid(), p, "Colonoscopy", D), new(Guid.NewGuid(), p, "Skin lesion excision", D)];
        Assert.Equal(2, await svc.FindAsync(cases, "nurse"));
        Assert.Equal(0, await svc.FindAsync(cases, "nurse"));
        var h1 = (await svc.ListAsync("HERNIA")).Single();
        Assert.Equal(SubmissionStatus.Draft, h1.Status);
        Assert.Null(await svc.BatchAsync("HERNIA", "quality"));
        var (saved, _) = await svc.SaveAsync(h1.Id, new() { ["type"] = "Umbilical", ["approach"] = "Open", ["mesh"] = "Yes", ["recurrent"] = "No", ["junk"] = "x" }, "nurse");
        Assert.Equal(SubmissionStatus.Ready, saved!.Status);
        Assert.DoesNotContain("junk", saved.Answers, StringComparison.Ordinal);
        Assert.NotNull(await svc.ExcludeAsync((await svc.ListAsync("ENDO")).Single().Id, " ", "nurse"));
        Assert.Null(await svc.ExcludeAsync((await svc.ListAsync("ENDO")).Single().Id, "Patient opted out of the registry", "nurse"));
        var b = await svc.BatchAsync("HERNIA", "quality");
        Assert.Equal(1, b!.Value.Count);
        var csv = await svc.BatchFileAsync(b.Value.Batch, _ => new PatientIds("TDS001", "ZZZ0016", new DateOnly(1960, 2, 29), "Male"));
        Assert.StartsWith("PATIENT_NUMBER,NHI,DATE_OF_BIRTH,SEX,OPERATION_DATE,PROCEDURE,TYPE,APPROACH,MESH,RECURRENT\r\n", csv, StringComparison.Ordinal);
        Assert.Contains("TDS001,ZZZ0016,1960-02-29,Male,2026-03-01,Open umbilical hernia repair,Umbilical,Open,Yes,No", csv, StringComparison.Ordinal);
        Assert.NotEmpty((await svc.SaveAsync(h1.Id, new() { ["type"] = "Inguinal" }, "nurse")).Errors);
        Assert.Single(await svc.BatchesAsync());
    }
    private static PopPerson Person(string name, int bornYear, string sex, bool test = false) => new(Guid.NewGuid(), name, name, new DateOnly(bornYear, 6, 1), sex, test, "021 000 000");

    [Fact]
    public async Task Population_health_finds_overdue_people_scores_risk_and_works_outreach_lists()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<PopulationHealthService>();
        Assert.Equal(5, await svc.LoadStarterAsync("admin"));
        Assert.Equal(0, await svc.LoadStarterAsync("admin"));
        Assert.Equal(4, (await svc.SaveProgrammeAsync(new(null, "x y", "", ProgrammeKind.FollowUp, "Other", 0, 120, 12, "colonoscopy", null, true), "admin")).Errors.Count);

        var today = new DateOnly(2026, 11, 9);
        var aroha = Person("A", 1960, "Female");      // 66: bowel screening, colonoscopy 3 years ago → overdue
        var ben = Person("B", 1958, "Male");          // 68: colonoscopy last year → not due
        var cara = Person("C", 1990, "Female");       // 36: too young for bowel screening
        var dan = Person("D", 1950, "Male", test: true); // 76: too old for bowel screening, polyp removed 4 years ago → follow-up overdue
        var people = new[] { aroha, ben, cara, dan };
        var events = new List<PopEvent>
        {
            new(aroha.Id, today.AddYears(-3), "Colonoscopy"), new(ben.Id, today.AddYears(-1), "Colonoscopy and biopsy"), new(dan.Id, today.AddYears(-4), "Colonoscopy with polypectomy"),
        };
        var bowel = await svc.OverdueAsync("BOWEL", people, events);
        Assert.Equal([aroha.Id], bowel.Select(r => r.PatientId));
        Assert.Equal(today.AddYears(-1), bowel[0].Due);
        Assert.Equal([dan.Id], (await svc.OverdueAsync("POLYPFU", people, events)).Select(r => r.PatientId));
        // Never screened: due now
        Assert.Contains(cara.Id, (await svc.OverdueAsync("CERVICAL", people, events)).Select(r => r.PatientId));
        // Done elsewhere stops the call
        Assert.Equal("The date can't be in the future.", await svc.RecordDoneAsync(aroha.Id, "BOWEL", today.AddDays(1), null, "nurse"));
        Assert.Null(await svc.RecordDoneAsync(aroha.Id, "BOWEL", today.AddMonths(-2), "GP", "nurse"));
        Assert.Empty(await svc.OverdueAsync("BOWEL", people, events));

        // Risk is explained
        var (score, level, why) = PopulationHealthService.Risk(82, new PopUse(2, 3), 1, 1);
        Assert.Equal((3 + 4 + 3 + 1 + 1, "High"), (score, level));
        Assert.Equal(5, why.Count);
        Assert.Equal("Low", PopulationHealthService.Risk(30, new PopUse(0, 0), 0, 0).Level);

        // Social needs
        Assert.NotNull((await svc.AddNeedAsync(aroha.Id, "Shelter", null, "nurse")).Error);
        var (need, _) = await svc.AddNeedAsync(aroha.Id, "housing", "Cold, damp flat", "nurse");
        Assert.Equal("Housing", need!.Need);
        Assert.NotNull((await svc.AddNeedAsync(aroha.Id, "Housing", null, "nurse")).Error);
        Assert.Equal("Say who it was referred to.", await svc.UpdateNeedAsync(need.Id, NeedStatus.Referred, null, null, "nurse"));
        Assert.Null(await svc.UpdateNeedAsync(need.Id, NeedStatus.Referred, "Healthy Homes", null, "nurse"));
        var risk = await svc.RiskAsync(people, events, new Dictionary<Guid, PopUse> { [aroha.Id] = new(1, 0) });
        Assert.Contains(risk.Single(r => r.PatientId == aroha.Id).Reasons, r => r.StartsWith("1 open social need", StringComparison.Ordinal));

        // Outreach
        Assert.NotNull((await svc.CreateListAsync("Empty", null, [], "nurse")).Error);
        var (list, _) = await svc.CreateListAsync("Polyp follow-up", "POLYPFU", [(dan.Id, "POLYPFU due"), (aroha.Id, "check"), (aroha.Id, "twice")], "nurse");
        Assert.Equal(2, list!.Items.Count);
        var item = list.Items.Single(i => i.PatientId == aroha.Id);
        Assert.Null(await svc.UpdateItemAsync(item.Id, OutreachStatus.Booked, "Booked 3 Dec", "nurse"));
        var (_, total, open) = (await svc.ListsAsync()).Single();
        Assert.Equal((2, 1), (total, open));
        var file = PopulationHealthService.ListFile((await svc.ListAsync(list.Id))!, people.ToDictionary(p => p.Id));
        Assert.Contains("Booked,1,Booked 3 Dec", file, StringComparison.Ordinal);
        Assert.DoesNotContain("POLYPFU due", file, StringComparison.Ordinal); // test patient left out
    }
}
