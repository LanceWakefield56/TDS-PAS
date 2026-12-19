using System.Text;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Adoption;

namespace BrightPAS.Modules.Tests;

/// <summary>0.79.0 People-proofing and adoption: security lessons, practice emails, reports, unusual activity, training, helpdesk, data migration and ERP files.</summary>
public sealed class AdoptionTests
{
    private static readonly StaffMember Nurse = new("nurse", "Nurse Demo", "nurse@example.test", ["Nurse"]);
    private static readonly StaffMember Desk = new("reception", "Reception Demo", null, ["Reception"]);

    [Fact]
    public void Quiz_needs_eighty_percent_and_never_reveals_the_answer()
    {
        Assert.Equal((3, 4, 8), (Quiz.PassMark(3), Quiz.PassMark(5), Quiz.PassMark(10)));
        var lesson = AwarenessContent.Lessons[0];
        var shown = Quiz.ForPerson(lesson.Questions, "nurse|phishing");
        Assert.Equal(shown.Select(q => q.Choices.Count), lesson.Questions.Select(q => q.Choices.Length));
        Assert.Equal(shown.Select(q => q.Choices.Select(c => c.Text)), Quiz.ForPerson(lesson.Questions, "nurse|phishing").Select(q => q.Choices.Select(c => c.Text)));
        var right = Quiz.Mark(lesson.Questions, lesson.Questions.Select(q => q.Answer).ToList());
        Assert.True(right.Passed);
        var oneWrong = Quiz.Mark(lesson.Questions, [.. lesson.Questions.Select((q, i) => i == 0 ? (q.Answer + 1) % q.Choices.Length : q.Answer)]);
        Assert.Equal([0], oneWrong.Wrong);
        Assert.False(Quiz.Mark(lesson.Questions, null).Passed);
        Assert.All(AwarenessContent.Lessons, l => Assert.Null(Quiz.Check(l.Questions)));
        Assert.NotNull(Quiz.Check([new Question("Q", ["only one"], 0)]));
    }

    [Fact]
    public async Task Lessons_are_due_until_passed_and_again_after_the_refresh()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AwarenessService>();
        Assert.All(await svc.MyLessonsAsync("nurse"), l => Assert.True(l.Overdue));
        var l0 = AwarenessContent.Lessons[0];
        var (fail, _) = await svc.SubmitAsync("nurse", l0.Key, [-1, -1, -1]);
        Assert.False(fail!.Passed);
        var (pass, _) = await svc.SubmitAsync("nurse", l0.Key, [.. l0.Questions.Select(q => q.Answer)]);
        Assert.True(pass!.Passed);
        Assert.False((await svc.MyLessonsAsync("nurse")).Single(l => l.Key == l0.Key).Overdue);
        h.Clock.Advance(TimeSpan.FromDays(400));
        Assert.True((await svc.MyLessonsAsync("nurse")).Single(l => l.Key == l0.Key).Overdue);
        var p = (await svc.ProgressAsync([Nurse, Desk])).Single(x => x.UserName == "nurse");
        Assert.Equal(AwarenessContent.Lessons.Count, p.Total);
    }

    [Fact]
    public async Task Practice_emails_teach_whoever_clicks_and_reward_reporting()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AwarenessService>();
        Assert.NotNull((await svc.CreateCampaignAsync("x", "nope", "Everyone", [Nurse], "privacy")).Error);
        var (c, e) = await svc.CreateCampaignAsync("Parcel practice", "parcel", "Everyone", [Nurse, Desk], "privacy");
        Assert.Null(e);
        var nurseTarget = c!.Targets.Single(t => t.UserName == "nurse");
        var deskTarget = c.Targets.Single(t => t.UserName == "reception");
        var (subject, body) = AwarenessService.Message(c, nurseTarget, "https://pas.example");
        Assert.Contains($"https://pas.example/practice/{nurseTarget.Token}", body, StringComparison.Ordinal);
        Assert.Contains(nurseTarget.Code, body, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(subject));
        Assert.Null(await svc.OpenedAsync(nurseTarget.Token, "nurse")); // not sent yet
        await svc.MarkSentAsync(c.Id, [nurseTarget.Id, deskTarget.Id], "privacy");
        var shown = await svc.OpenedAsync(nurseTarget.Token, "nurse");
        Assert.NotEmpty(shown!.Clues);
        Assert.NotNull(await svc.OpenedAsync(nurseTarget.Token, "reception")); // someone else sees the lesson but the nurse's record is what counts
        var (r, _) = await svc.ReportAsync(new ReportEdit(ReportKind.Email, "Odd parcel email", deskTarget.Code.ToLowerInvariant()), "reception");
        Assert.True(r!.IsPractice);
        Assert.Equal(ReportStatus.Closed, r.Status);
        var (real, _) = await svc.ReportAsync(new ReportEdit(ReportKind.Phone, "Caller said they were IT and asked for my code", null), "nurse");
        Assert.False(real!.IsPractice);
        Assert.NotNull((await svc.ReportAsync(new ReportEdit(ReportKind.Email, "", null), "nurse")).Error);
        var full = await svc.CampaignAsync(c.Id);
        Assert.NotNull(full!.Targets.Single(t => t.UserName == "nurse").OpenedAt);
        Assert.Null(full.Targets.Single(t => t.UserName == "reception").OpenedAt);
        Assert.NotNull(full.Targets.Single(t => t.UserName == "reception").ReportedAt);
        Assert.Null(await svc.CloseCampaignAsync(c.Id, "privacy"));
        Assert.Null(await svc.OpenedAsync(nurseTarget.Token, "nurse")); // closed links stop working
        Assert.Single(await svc.ReportsAsync(true));
    }

    [Fact]
    public async Task Unusual_activity_raises_one_alert_a_day_per_person()
    {
        var s = new AwSettings { ViewsPerHour = 10, ExportsPerHour = 2, FailedSignInsPerHour = 3 };
        var f = AwarenessService.Findings(s, new Dictionary<string, int> { ["a"] = 11, ["b"] = 10 }, new Dictionary<string, int> { ["a"] = 3 }, new Dictionary<string, int> { ["c"] = 9 });
        Assert.Equal(["a:Many records opened", "a:Many downloads", "c:Many failed sign-ins"], f.Select(x => $"{x.UserName}:{x.Kind}"));
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AwarenessService>();
        Assert.Equal(3, await svc.AddAlertsAsync(f));
        Assert.Equal(0, await svc.AddAlertsAsync(f));
        var open = await svc.AlertsAsync(true);
        Assert.NotNull(await svc.CloseAlertAsync(open[0].Id, "", "privacy"));
        Assert.Null(await svc.CloseAlertAsync(open[0].Id, "Checked with them – audit work.", "privacy"));
        Assert.Equal(2, (await svc.AlertsAsync(true)).Count);
    }

    [Fact]
    public async Task Training_follows_roles_and_refresh()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<TrainingService>();
        Assert.Equal(TrainingService.Starter.Count, await svc.StarterAsync("quality"));
        Assert.Equal(0, await svc.StarterAsync("quality"));
        Assert.NotEmpty(await svc.SaveAsync(new CourseEdit(null, "NURSE1", "Nurses only", "Summary", "Body", [], "Nurse", 0, true), "quality"));
        Assert.Empty(await svc.SaveAsync(new CourseEdit(null, "NURSE2", "Nurses only", "Summary", "Body text", [new Question("Is it?", ["Yes", "No"], 0)], "Nurse", 0, true), "quality"));
        var nurse = await svc.MineAsync("nurse", ["Nurse"]);
        var desk = await svc.MineAsync("reception", ["Reception"]);
        Assert.Equal(desk.Count + 1, nurse.Count);
        var once = nurse.Single(c => c.Code == "NURSE2");
        Assert.True(once.Overdue);
        Assert.True((await svc.SubmitAsync(once.Id, "nurse", [0])).Result!.Passed);
        h.Clock.Advance(TimeSpan.FromDays(3000));
        Assert.False((await svc.MineAsync("nurse", ["Nurse"])).Single(c => c.Code == "NURSE2").Overdue); // done once is enough
    }

    [Fact]
    public async Task Helpdesk_sets_targets_and_security_is_never_low()
    {
        Assert.Equal(TimeSpan.FromHours(2), HelpdeskService.Target(TicketPriority.Urgent));
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<HelpdeskService>();
        Assert.NotNull((await svc.RaiseAsync(new TicketEdit("", "x", TicketCategory.Fault, TicketPriority.Normal, null), "nurse")).Error);
        var (a, _) = await svc.RaiseAsync(new TicketEdit("Printer jammed", "Ward 2 printer", TicketCategory.Fault, TicketPriority.Normal, null), "nurse");
        var (b, _) = await svc.RaiseAsync(new TicketEdit("Odd email", "Asked for my password", TicketCategory.Security, TicketPriority.Low, null), "reception");
        Assert.Equal(("HD-000001", "HD-000002"), (a!.Number, b!.Number));
        Assert.Equal(TicketPriority.High, b.Priority);
        Assert.Equal(b.CreatedAt.AddHours(8), b.DueAt);
        Assert.Single(await svc.ListAsync("nurse", false));
        Assert.Null(await svc.UpdateAsync(a.Id, new TicketUpdate(TicketStatus.Resolved, TicketPriority.Normal, "admin", "Cleared the jam"), "admin"));
        Assert.Single(await svc.ListAsync(null, true));
    }

    [Fact]
    public async Task Migration_checks_imports_and_undoes()
    {
        var csv = "family_name,given_names,date_of_birth,sex,old_id\nMoana,Aroha,1980-02-03,F,A1\nSmith,John,31/12/1975,M,A2\nBad,Date,2099-01-01,M,A3\nMoana,Aroha,1980-02-03,F,A4\n";
        var (rows, problems, total) = MigrationService.Read(csv, new DateOnly(2026, 11, 9));
        Assert.Equal((4, 3), (total, rows.Count));
        Assert.Single(problems);
        Assert.Equal("'=1+1", CsvText.Cell("=1+1"));
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<MigrationService>();
        var (batch, e) = await svc.CheckAsync("old.csv", csv, "admin");
        Assert.Null(e);
        Assert.Equal((4, 2, 1, 1), (batch!.Rows, batch.Ready, batch.Duplicates, batch.Errors));
        var (n, ie) = await svc.ImportAsync(batch.Id, "admin");
        Assert.Equal((2, null), (n, ie));
        Assert.NotNull((await svc.ImportAsync(batch.Id, "admin")).Error);
        var (again, _) = await svc.CheckAsync("old.csv", csv, "admin");
        Assert.Equal(0, again!.Ready); // already here now
        var (removed, kept, ue) = await svc.UndoAsync(batch.Id, "admin");
        Assert.Equal((2, 0, null), (removed, kept.Count, ue));
    }

    [Fact]
    public void Erp_journal_balances_in_every_layout()
    {
        var s = new ErpSettings { Company = "TDS", CostCentre = "CC1" };
        var d = new DateOnly(2026, 11, 2);
        var lines = ErpService.Lines(s, [(d, 100m, 15m), (d, 200m, 30m)], [(d, 50m)]);
        Assert.Equal(lines.Sum(l => l.Debit), lines.Sum(l => l.Credit));
        Assert.Equal(345m + 50m, lines.Sum(l => l.Debit));
        foreach (var sys in Enum.GetValues<ErpSystem>())
        {
            s.System = sys;
            var (file, name) = ErpService.Journal(s, lines, d, d);
            var text = Encoding.UTF8.GetString(file);
            Assert.Equal(lines.Count + 1, text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
            Assert.EndsWith(".csv", name, StringComparison.Ordinal);
            var (time, _) = ErpService.Time(s, [new TimeLine("Nurse Demo", "P100", d, 7.5m, "Theatre")], d, d);
            Assert.Contains("P100", Encoding.UTF8.GetString(time), StringComparison.Ordinal);
        }
    }
}
