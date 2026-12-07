using BrightPAS.Modules.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Tests;

/// <summary>0.52.0 (ADR 0069): scheduled batch jobs – folder of CSV/Excel rows through a mapping to an outbound interface.</summary>
public class BatchJobTests
{
    private static async Task<Guid> LiveMapping(MappingService maps, MessageFormat to, string template, IReadOnlyList<RuleEdit> rules)
    {
        var (m, errors) = await maps.CreateMappingAsync(new NewMappingEdit("Rows " + to, MessageFormat.Json, to, null), "ia");
        Assert.True(m is not null, string.Join(" ", errors));
        var v = (await maps.MappingAsync(m!.Id))!.Selected;
        Assert.Empty(await maps.SaveDraftAsync(v.Id, new VersionEdit(StartFrom.Template, template, "{\"NHI\":\"ZZZ0016\",\"Result\":\"48\"}", "v1", rules, []), "ia"));
        Assert.Null(await maps.SubmitAsync(v.Id, "ia"));
        Assert.Null(await maps.ApproveAsync(v.Id, "boss", true));
        return m.Id;
    }

    private static async Task<Interface> Out(MessagingService svc, string code, MessageFormat f)
    {
        var (o, e) = await svc.SaveInterfaceAsync(new InterfaceEdit(null, code, code, InterfaceDirection.Outbound, Transport.FolderWrite, f,
            InboundHandler.None, null, null, Path.GetTempPath(), null, null, null, null, true, 3, null, null), "ia");
        Assert.True(o is not null, string.Join(" ", e));
        return o!;
    }

    [Fact]
    public async Task Rows_from_a_folder_are_mapped_one_message_each_and_bad_rows_are_listed()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var sp = s.ServiceProvider;
        var svc = sp.GetRequiredService<MessagingService>();
        var jobs = sp.GetRequiredService<BatchJobService>();
        var hl7 = await Out(svc, "results-out", MessageFormat.Hl7v2);
        var map = await LiveMapping(sp.GetRequiredService<MappingService>(), MessageFormat.Hl7v2, "MSH|^~\\&|BrightPAS|TDS|||||ORU^R01|1|P|2.4\rPID|1\rOBX|1\r",
            [new RuleEdit("PID-3.1", "NHI", RuleFunction.Copy, null, null, null, null, null), new RuleEdit("OBX-5", "Result", RuleFunction.Copy, null, null, null, null, null)]);
        var dir = Directory.CreateTempSubdirectory("batch").FullName;
        await File.WriteAllTextAsync(Path.Combine(dir, "results.csv"), "NHI,Result\r\nZZZ0016,48\r\nZZZ0024,52\r\n");
        await File.WriteAllBytesAsync(Path.Combine(dir, "broken.xlsx"), "not a workbook"u8.ToArray());
        try
        {
            // Checks: a JSON-only destination needs a mapping; a daily time must be HH:mm.
            var (_, bad) = await jobs.SaveAsync(new BatchJobEdit(null, "Lab rows", "folder", null, null, dir, MessageFormat.Csv, null, hl7.Id, false, null, "25:99", true), "ia");
            Assert.Equal(2, bad.Count);
            var (job, errors) = await jobs.SaveAsync(new BatchJobEdit(null, "Lab rows", "folder", null, null, dir, MessageFormat.Csv, map, hl7.Id, false, null, "02:30", true), "ia");
            Assert.True(job is not null, string.Join(" ", errors));
            Assert.NotNull(job!.NextRunAt);

            var run = await jobs.RunAsync(job.Id, "ia");
            Assert.Equal(2, run!.RowsRead);
            Assert.Equal(2, run.RowsSent);
            Assert.Equal("Done", run.Status);
            var db = sp.GetRequiredService<MsgDbContext>();
            var queued = await db.Messages.Where(m => m.InterfaceId == hl7.Id).ToListAsync();
            Assert.Equal(2, queued.Count);
            Assert.True(File.Exists(Directory.GetFiles(Path.Combine(dir, "processed")).Single()));
            Assert.False(File.Exists(Path.Combine(dir, "results.csv")));
            Assert.True(await db.BatchRuns.AnyAsync(r => r.JobId == job.Id));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Excel_rows_can_be_collected_into_one_csv_file_and_bad_files_are_set_aside()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var sp = s.ServiceProvider;
        var svc = sp.GetRequiredService<MessagingService>();
        var jobs = sp.GetRequiredService<BatchJobService>();
        var csv = await Out(svc, "summary-out", MessageFormat.Csv);
        var dir = Directory.CreateTempSubdirectory("batch").FullName;
        await File.WriteAllBytesAsync(Path.Combine(dir, "a.xlsx"), OfficeDocs.CsvToXlsx("NHI,Ward\r\nZZZ0016,Day stay\r\nZZZ0024,Endoscopy\r\n"));
        await File.WriteAllBytesAsync(Path.Combine(dir, "b.xlsx"), "not a workbook"u8.ToArray());
        try
        {
            var (job, errors) = await jobs.SaveAsync(new BatchJobEdit(null, "Ward list", "folder", null, null, dir, MessageFormat.Xlsx, null, csv.Id, true, 60, null, true), "ia");
            Assert.True(job is not null, string.Join(" ", errors));
            var run = await jobs.RunAsync(job!.Id, "ia");
            Assert.Equal(2, run!.RowsSent);
            Assert.Contains("b.xlsx", run.Detail, StringComparison.Ordinal);
            var msg = await sp.GetRequiredService<MsgDbContext>().Messages.SingleAsync(m => m.InterfaceId == csv.Id);
            Assert.Contains("Endoscopy", svc.ContentOf(msg), StringComparison.Ordinal);
            Assert.Single(Directory.GetFiles(Path.Combine(dir, "failed")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Daily_runs_are_at_the_local_time_and_survive_daylight_saving()
    {
        var j = new BatchJob { DailyAt = "02:30" };
        var before = new DateTimeOffset(2026, 9, 26, 10, 0, 0, TimeSpan.Zero); // Sat 27 Sep 2026 23:00 NZST; clocks go forward at 2am Sunday
        var next = BatchJobService.NextRun(j, before)!.Value;
        Assert.True(next > before);
        Assert.Equal(new DateOnly(2026, 9, 27), BrightPAS.Core.NzTime.NzDate(next));
        Assert.Equal(3, BrightPAS.Core.NzTime.ToNz(next).Hour); // 02:30 does not exist that night: runs at 03:30
        Assert.Equal(before.AddMinutes(15), BatchJobService.NextRun(new BatchJob { EveryMinutes = 15 }, before));
    }
}
