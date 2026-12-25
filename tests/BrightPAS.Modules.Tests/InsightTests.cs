using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Insight;

namespace BrightPAS.Modules.Tests;

/// <summary>0.76.0 Reporting platform: report engine, saved reports, warehouse facts and BI files, governance gate, government return layouts.</summary>
public sealed class InsightTests
{
    private static readonly DatasetInfo Ds = new("adm", "Admissions", "", "Test", "admitted",
        [new("mrn", "Patient number", ColType.Text, true), new("ward", "Ward", ColType.Text), new("admitted", "Admitted", ColType.Date), new("discharged", "Discharged", ColType.Date),
         new("los", "Length of stay", ColType.Number), new("sex", "Sex", ColType.Text), new("dob", "Date of birth", ColType.Date, true), new("postcode", "Postcode", ColType.Text),
         new("destination", "Discharged to", ColType.Text), new("nationalId", "National id", ColType.Text, true), new("specialty", "Specialty", ColType.Text), new("cost", "Cost", ColType.Money)],
        ["ward"], "cost");

    private static object?[] Row(string mrn, string ward, DateOnly adm, int los, string sex = "Female", string postcode = "2000", string dest = "Home", string? nid = "1234567890") =>
        [mrn, ward, adm, adm.AddDays(los), (decimal)los, sex, new DateOnly(1960, 2, 29), postcode, dest, nid, "Surgery", 100m * los];

    private static readonly DateOnly D = new(2026, 3, 1);
    private static readonly List<object?[]> Rows = [Row("A1", "Ward 1", D, 2), Row("A2", "Ward 1", D, 5, "Male"), Row("A3", "Ward 2", D.AddDays(1), 1, dest: "Died"), Row("A4", "Ward 2", D.AddDays(40), 3)];

    [Fact]
    public void Report_engine_filters_groups_and_hides_patient_details()
    {
        var all = ReportEngine.Run(Ds, Rows, new("adm"), identifiable: false);
        Assert.DoesNotContain(all.Columns, c => c.Key == "mrn");
        Assert.Equal(4, all.Rows.Count);
        Assert.NotEmpty(ReportEngine.Run(Ds, Rows, new("adm", Columns: ["mrn"]), identifiable: false).Errors);
        Assert.NotEmpty(ReportEngine.Run(Ds, Rows, new("adm", Filters: [new("mrn", "eq", "A1")]), identifiable: false).Errors);
        var f = ReportEngine.Run(Ds, Rows, new("adm", Columns: ["mrn", "los"], Filters: [new("los", "gt", "1"), new("ward", "contains", "ward 1")], SortBy: "los", Descending: true), identifiable: true);
        Assert.Equal(["A2", "A1"], f.Rows.Select(r => (string)r[0]!));
        var g = ReportEngine.Run(Ds, Rows, new("adm", GroupBy: "ward", Measure: "sum", MeasureColumn: "los", SortBy: "value", Descending: true), identifiable: false);
        Assert.Equal(["Ward 1", "Ward 2"], g.Rows.Select(r => (string)r[0]!));
        Assert.Equal(7m, g.Rows[0][2]);
        var m = ReportEngine.Run(Ds, Rows, new("adm", GroupBy: "admitted:month"), identifiable: false);
        Assert.Equal(["2026-03", "2026-04"], m.Rows.Select(r => (string)r[0]!));
        Assert.NotEmpty(ReportEngine.Run(Ds, Rows, new("adm", GroupBy: "ward:month"), identifiable: false).Errors);
        Assert.NotEmpty(ReportEngine.Run(Ds, Rows, new("adm", GroupBy: "ward", Measure: "sum", MeasureColumn: "ward"), identifiable: false).Errors);
        var d = ReportEngine.Run(Ds, Rows, new("adm", Filters: [new("admitted", "lt", "2/3/2026")], Limit: 1), identifiable: false);
        Assert.Equal((2, true, 1), (d.MatchedRows, d.Cut, d.Rows.Count));
        var csv = ReportEngine.Csv(new([new("a", "Name, full", ColType.Text)], [["=SUM(A1)"], ["-5"]], 2, false, []));
        Assert.Equal("\"Name, full\"\r\n'=SUM(A1)\r\n-5\r\n", csv);
    }

    [Fact]
    public async Task Saved_reports_belong_to_their_owner()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<ReportService>();
        Assert.NotEmpty((await svc.SaveAsync(new(null, "", false, new("adm")), Ds, "ana", false)).Errors);
        Assert.NotEmpty((await svc.SaveAsync(new(null, "Bad", false, new("adm", GroupBy: "nope")), Ds, "ana", false)).Errors);
        var (r, _) = await svc.SaveAsync(new(null, "Stays by ward", false, new("adm", GroupBy: "ward")), Ds, "ana", false);
        Assert.NotNull(r);
        Assert.Equal("ward", ReportService.FromJson(r!.Definition)!.GroupBy);
        Assert.Empty(await svc.ListAsync("ben", false));
        Assert.NotEmpty((await svc.SaveAsync(new(r.Id, "Mine now", true, new("adm")), Ds, "ben", false)).Errors);
        Assert.Empty((await svc.SaveAsync(new(r.Id, "Stays by ward", true, new("adm", GroupBy: "ward")), Ds, "ana", false)).Errors);
        Assert.Single(await svc.ListAsync("ben", false));
        Assert.NotNull(await svc.DeleteAsync(r.Id, "ben", false));
        Assert.Null(await svc.DeleteAsync(r.Id, "ben", true));
    }

    private sealed class Data(List<object?[]> rows) : IReportData
    {
        public IReadOnlyList<DatasetInfo> Datasets => [Ds];
        public Task<List<object?[]>> LoadAsync(string dataset, DateOnly fromDay, DateOnly toDay, CancellationToken ct) => Task.FromResult(rows);
    }

    [Fact]
    public async Task Warehouse_loads_daily_facts_and_reloads_safely()
    {
        var facts = WarehouseService.FactsFor(Ds, Rows);
        var all = facts.Single(f => f.Dimension == WarehouseService.AllMembers && f.Day == D);
        Assert.Equal((2, 700m), (all.Count, all.Amount));
        Assert.Equal(1, facts.Single(f => f.Dimension == "ward" && f.Member == "Ward 2" && f.Day == D.AddDays(1)).Count);
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<WarehouseService>();
        var r = await svc.LoadAsync(new Data(Rows), D, D.AddDays(10), "admin");
        Assert.Empty(r.Problems);
        Assert.Equal(4, r.Facts); // two days x (all + ward); the day-40 row is outside the range
        Assert.Equal(4, (await svc.LoadAsync(new Data(Rows), D, D.AddDays(10), "admin")).Facts);
        Assert.Equal(2, (await svc.FactsAsync("adm", "ward", D, D.AddDays(10))).Count(x => x.Day == D || x.Day == D.AddDays(1)));
        Assert.Equal(4, (await svc.SummaryAsync()).Single().Facts);
        Assert.Contains("\"server\": \"db1\\\\SQL\"", WarehouseService.PowerBiFile("db1\\SQL", "BrightPAS"), StringComparison.Ordinal);
        Assert.Contains("dbname='A&amp;B'", WarehouseService.TableauFile("db1", "A&B"), StringComparison.Ordinal);
        Assert.NotNull(await svc.SaveSettingsAsync(new(true, 0, 2), "admin"));
        Assert.Null(await svc.NightlyAsync([Ds], new Data(Rows))); // off by default
    }

    [Fact]
    public async Task Governance_restricts_datasets_until_someone_else_approves()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var gov = scope.ServiceProvider.GetRequiredService<GovernanceService>();
        Assert.Equal(Classification.Confidential, await gov.ClassificationAsync(Ds));
        Assert.Null(await gov.GateAsync(Ds, "ana", false));
        Assert.NotEmpty(await gov.SaveAsync(new("adm", Classification.Restricted, "", null, 10, null, null), [Ds], "privacy"));
        Assert.Empty(await gov.SaveAsync(new("adm", Classification.Restricted, "Director of nursing", null, 10, "Health care", null), [Ds], "privacy"));
        Assert.NotNull(await gov.GateAsync(Ds, "ana", false));
        Assert.Null(await gov.GateAsync(Ds, "ana", true));
        Assert.NotEmpty((await gov.RequestAsync(new("adm", "short"), [Ds], "ana")).Errors);
        var (req, _) = await gov.RequestAsync(new("adm", "Audit of length of stay by ward"), [Ds], "ana");
        Assert.NotEmpty((await gov.RequestAsync(new("adm", "Audit of length of stay again"), [Ds], "ana")).Errors);
        Assert.NotNull(await gov.DecideAsync(req!.Id, new(true, null, null), "ana"));
        Assert.Null(await gov.DecideAsync(req.Id, new(true, new DateOnly(2099, 1, 1), "OK for the audit"), "privacy"));
        Assert.Null(await gov.GateAsync(Ds, "ana", false));
        Assert.Null(await gov.WithdrawAsync(req.Id, "ana", false));
        Assert.NotNull(await gov.GateAsync(Ds, "ana", false));
    }

    [Fact]
    public async Task Government_returns_are_built_and_checked()
    {
        var au = ReturnsService.Format("AU-APC")!;
        var (text, n, problems) = ReturnsService.Build(au, Ds, [Row("A1", "W", D, 2, dest: "Died")]);
        Assert.Equal(1, n);
        Assert.Empty(problems);
        Assert.Equal("DEMO0001|A1|1234567890|29021960|2|2000|01032026|03032026|1|8|2\r\n", text);
        var uk = ReturnsService.Format("UK-APC")!;
        var (ukText, _, ukProblems) = ReturnsService.Build(uk, Ds, [Row("B1", "W", D, 1, "Male", "sw1a 1aa", "OtherHospital"), Row("B2", "W", D, 1, postcode: "7010", nid: null)]);
        Assert.StartsWith("NHS_NUMBER,", ukText, StringComparison.Ordinal);
        Assert.Contains(",SW1A 1AA,", ukText, StringComparison.Ordinal);
        Assert.Contains(",49,", ukText, StringComparison.Ordinal);
        Assert.Equal(2, ukProblems.Count); // record 2: no NHS number, NZ postcode
        Assert.All(ukProblems, p => Assert.StartsWith("Record 2,", p, StringComparison.Ordinal));
        Assert.Equal("U", ReturnsService.Value(ReturnsService.Format("US-IP")!.Fields.Single(f => f.Name == "SEX"), "Unknown"));

        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<ReturnsService>();
        Assert.NotEmpty((await svc.CreateAsync("AU-APC", D, D, null, null, "coder")).Errors);
        var (bad, _) = await svc.CreateAsync("UK-APC", D, D.AddDays(30), Ds, [Row("B2", "W", D, 1, postcode: "7010", nid: null)], "coder");
        Assert.Equal(ReturnStatus.Draft, bad!.Status);
        Assert.NotNull(await svc.MarkSubmittedAsync(bad.Id, "REF1", "coder"));
        var (good, _) = await svc.CreateAsync("AU-APC", D, D.AddDays(30), Ds, [Row("A1", "W", D, 2)], "coder");
        Assert.Equal(ReturnStatus.Ready, good!.Status);
        Assert.NotNull(await svc.MarkSubmittedAsync(good.Id, " ", "coder"));
        Assert.Null(await svc.MarkSubmittedAsync(good.Id, "NSW-2026-0001", "coder"));
        Assert.NotNull(await svc.WithdrawAsync(good.Id));
    }
}
