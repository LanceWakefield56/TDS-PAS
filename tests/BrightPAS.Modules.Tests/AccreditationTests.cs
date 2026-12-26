using System.IO.Compression;
using System.Text;
using BrightPAS.Modules.Quality;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Tests;

/// <summary>0.92.0 Policy files (versions, approval, reviews, search, reminders) and accreditation (clauses, evidence, gaps, pack). Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class AccreditationTests
{
    static readonly DateOnly Today = new(2026, 11, 9);
    static readonly string Pdf = Convert.ToBase64String(Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF"));

    /// <summary>A small Word file with these paragraphs; <paramref name="extra"/> adds another part (e.g. a macro).</summary>
    static string Docx(string text, string? extra = null)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Add(string name, string body) { using var w = new StreamWriter(zip.CreateEntry(name).Open()); w.Write(body); }
            Add("[Content_Types].xml", "<Types/>");
            // The word "tourniquet" is split over two runs, as Word does after an edit.
            Add("word/document.xml", $"<w:document xmlns:w=\"http://x\"><w:body><w:p><w:r><w:t>{text} tourni</w:t></w:r><w:r><w:t>quet</w:t></w:r></w:p><w:p><w:r><w:t>Second</w:t></w:r></w:p></w:body></w:document>");
            if (extra is not null) Add(extra, "x");
        }
        return Convert.ToBase64String(ms.ToArray());
    }

    static async Task<Guid> PolicyAsync(IServiceProvider sp, string code, bool managersOnly = false, string title = "Hand hygiene")
    {
        var (p, e) = await sp.GetRequiredService<QualityService>().SavePolicyAsync(null, new PolicyEdit(code, title, "1.0", "DON", null, Today.AddYears(1), true, true, PolicyKind.Procedure, "Theatre", 12, managersOnly), "qm");
        Assert.Empty(e);
        return p!.Id;
    }

    [Fact]
    public void File_types_come_from_the_contents_and_macros_are_refused()
    {
        static (string? Type, string? Problem) D(string b64) => OfficeFile.Detect(Convert.FromBase64String(b64));
        Assert.Equal("application/pdf", D(Pdf).Type);
        Assert.Equal(OfficeFile.Docx, D(Docx("a")).Type);
        Assert.Contains("macros", D(Docx("a", "word/vbaProject.bin")).Problem, StringComparison.Ordinal);
        Assert.Null(D(Convert.ToBase64String([0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1])).Type); // old .doc
        Assert.Null(D(Convert.ToBase64String(Encoding.UTF8.GetBytes("<html><script>"))).Type);
        Assert.Contains("damaged", D(Convert.ToBase64String([0x50, 0x4B, 3, 4, 1, 2, 3])).Problem, StringComparison.Ordinal);
        Assert.Equal("Wash hands tourniquet Second", OfficeFile.Text(Convert.FromBase64String(Docx("Wash hands"))));
    }

    [Fact]
    public async Task A_second_person_approves_and_old_versions_are_kept()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var f = s.ServiceProvider.GetRequiredService<PolicyFileService>();
        var q = s.ServiceProvider.GetRequiredService<QualityService>();
        var id = await PolicyAsync(s.ServiceProvider, "P-1");
        // Approved before BrightPAS: current at once, and both name and date are needed.
        Assert.NotEmpty((await f.UploadAsync(id, new("1.0", "a.pdf", Pdf, null, Today.AddYears(-1), null), "qm")).Errors);
        Assert.NotEmpty((await f.UploadAsync(id, new("1.0", "a.pdf", Pdf, null, Today.AddDays(1), "Board"), "qm")).Errors);
        var (v1, e1) = await f.UploadAsync(id, new("1.0", "renamed.exe", Pdf, null, Today.AddMonths(-2), "Board"), "qm");
        Assert.Empty(e1);
        var doc = (await q.PoliciesAsync()).Single();
        Assert.Equal(v1, doc.CurrentVersionId);
        Assert.Equal(Today.AddMonths(10), doc.ReviewBy); // approval + 12 months
        Assert.Equal("renamed.pdf", (await f.OpenAsync(v1!.Value, false, "rn"))!.FileName);
        // The version number can't be typed over once a file is approved, or used again.
        Assert.NotEmpty((await q.SavePolicyAsync(id, new PolicyEdit("P-1", "Hand hygiene", "9.9", "DON", null, Today.AddYears(1), true, true), "qm")).Errors);
        Assert.NotEmpty((await f.UploadAsync(id, new("1.0", "a.pdf", Pdf, null), "qm")).Errors);

        var (v2, _) = await f.UploadAsync(id, new("2.0", "b.docx", Docx("New text"), "Rewritten"), "qm");
        Assert.NotEmpty((await f.UploadAsync(id, new("3.0", "c.pdf", Pdf, null), "qm")).Errors); // one waiting at a time
        Assert.Null(await f.OpenAsync(v2!.Value, false, "rn")); // staff don't see a draft
        Assert.NotEmpty(await f.DecideAsync(v2.Value, true, null, "QM")); // not your own, whatever the capitals
        Assert.NotEmpty(await f.DecideAsync(v2.Value, false, " ", "gm")); // a return needs a reason
        Assert.Empty(await f.DecideAsync(v2.Value, false, "Fix step 3", "gm"));
        var (v2b, eb) = await f.UploadAsync(id, new("2.0", "b.docx", Docx("Better text"), "Step 3 fixed"), "qm"); // same number again after a return
        Assert.Empty(eb);
        Assert.Null(await q.AcknowledgeAsync(id, "rn")); // read version 1.0
        Assert.Empty(await f.DecideAsync(v2b!.Value, true, null, "gm"));
        Assert.NotEmpty(await f.DecideAsync(v2b.Value, true, null, "gm"));
        doc = (await q.PoliciesAsync()).Single();
        Assert.Equal(("2.0", v2b, Today.AddMonths(12)), (doc.Version, doc.CurrentVersionId, doc.ReviewBy));
        Assert.Equal([PolicyVersionStatus.Current, PolicyVersionStatus.Superseded, PolicyVersionStatus.Returned], (await f.VersionsAsync(id)).Select(v => v.Status).Order());
        Assert.Null(await f.OpenAsync(v1.Value, false, "rn"));
        Assert.NotNull(await f.OpenAsync(v1.Value, true, "gm"));
        // The new version has to be read again.
        Assert.DoesNotContain(await q.AcknowledgementsAsync(id), a => a.Version == "2.0");

        var (v3, _) = await f.UploadAsync(id, new("3.0", "c.pdf", Pdf, null), "qm");
        Assert.Empty(await f.WithdrawAsync(v3!.Value, "qm"));
        Assert.Equal("2.0", (await q.PoliciesAsync()).Single().Version);
    }

    [Fact]
    public async Task Search_looks_inside_current_files_ignores_macrons_and_hides_managers_documents()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var f = s.ServiceProvider.GetRequiredService<PolicyFileService>();
        var a = await PolicyAsync(s.ServiceProvider, "P-1");
        var b = await PolicyAsync(s.ServiceProvider, "P-2", managersOnly: true, title: "Staff concerns");
        await f.UploadAsync(a, new("1.0", "a.docx", Docx("Kōrero with the whānau"), null, Today, "Board"), "qm");
        await f.UploadAsync(b, new("1.0", "b.docx", Docx("Whānau meeting"), null, Today, "Board"), "qm");
        await f.UploadAsync(a, new("2.0", "c.docx", Docx("Secretdraft"), null), "qm");
        var hit = Assert.Single(await f.SearchAsync("WHANAU korero", false));
        Assert.Equal("P-1", hit.Code);
        Assert.Contains("whānau", hit.Snippet!, StringComparison.Ordinal);
        Assert.Equal(2, (await f.SearchAsync("whanau", true)).Count);
        Assert.Single(await f.SearchAsync("tourniquet", false));
        Assert.Empty(await f.SearchAsync("Secretdraft", true)); // only current versions
        Assert.Empty(await f.SearchAsync("whanau missingword", true));
        Assert.Empty(await f.SearchAsync(" ", true));
    }

    [Fact]
    public async Task Reviews_move_the_date_and_the_reminder_goes_once_a_week()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var f = s.ServiceProvider.GetRequiredService<PolicyFileService>();
        var q = s.ServiceProvider.GetRequiredService<QualityService>();
        var (p, _) = await q.SavePolicyAsync(null, new PolicyEdit("P-1", "Falls", "1.0", "DON", null, Today.AddDays(-3), false, true), "qm");
        Assert.True(Assert.Single(await f.DueAsync()).Overdue);
        Assert.Null(await f.ClaimReminderAsync()); // no address yet
        Assert.NotEmpty(await f.SaveReminderAsync(60, "a@b.nz, c@d.nz", "qm"));
        Assert.Empty(await f.SaveReminderAsync(60, "quality@example.nz", "qm"));
        Assert.Equal("quality@example.nz", (await f.ClaimReminderAsync())!.Value.To);
        Assert.Null(await f.ClaimReminderAsync());
        await f.ReminderFailedAsync();
        Assert.Null(await f.ClaimReminderAsync());
        h.Clock.Advance(TimeSpan.FromDays(1));
        Assert.NotNull(await f.ClaimReminderAsync()); // tried again the next day after a failure
        h.Clock.Advance(TimeSpan.FromDays(7));
        Assert.NotNull(await f.ClaimReminderAsync());

        Assert.NotEmpty(await f.ReviewAsync(p!.Id, new(true, null, null), "qm"));
        Assert.Empty(await f.ReviewAsync(p.Id, new(true, "New bed rails", null), "qm"));
        Assert.Single(await f.DueAsync()); // still due until a new version comes
        Assert.Empty(await f.ReviewAsync(p.Id, new(false, null, null), "qm"));
        Assert.Empty(await f.DueAsync());
        Assert.Equal(2, (await f.ReviewsAsync(p.Id)).Count);
    }

    [Fact]
    public void Gap_rules_and_clause_order()
    {
        static EvidenceRow Ev(bool usable, string? problem = null) => new(Guid.NewGuid(), EvidenceKind.Policy, "P", null, null, null, null, null, usable, problem);
        static Clause C(ClauseAssessment a, DateOnly? on = null) => new() { Number = "1", Description = "x", Assessment = a, AssessedOn = on ?? Today };
        ClauseState St(Clause c, params EvidenceRow[] ev) => GapRules.Check(c, ev, Today).State;
        Assert.Equal(ClauseState.Gap, St(C(ClauseAssessment.NotAssessed)));
        Assert.Equal(ClauseState.Gap, St(C(ClauseAssessment.Met), Ev(false, "expired")));
        Assert.Equal(ClauseState.Gap, St(C(ClauseAssessment.NotMet), Ev(true)));
        Assert.Equal(ClauseState.Attention, St(C(ClauseAssessment.PartlyMet), Ev(true)));
        Assert.Equal(ClauseState.Attention, St(C(ClauseAssessment.NotAssessed), Ev(true)));
        Assert.Equal(ClauseState.Attention, St(C(ClauseAssessment.Met), Ev(true), Ev(false, "expired")));
        Assert.Equal(ClauseState.Ready, St(C(ClauseAssessment.Met, Today.AddMonths(-12)), Ev(true)));
        Assert.Equal(ClauseState.Attention, St(C(ClauseAssessment.Met, Today.AddMonths(-12).AddDays(-1)), Ev(true)));
        var na = C(ClauseAssessment.NotAssessed); na.Applies = false;
        Assert.Equal(ClauseState.NotApplicable, St(na));
        Assert.Equal(["4.1", "7.5.2", "7.5.10", "9", "10.1", "A.5.1", "A.5.10"], new[] { "A.5.10", "10.1", "9", "7.5.10", "A.5.1", "4.1", "7.5.2" }.OrderBy(AccreditationService.SortKey, StringComparer.Ordinal));
    }

    [Fact]
    public void Starter_lists_are_complete_and_hold_only_short_descriptions()
    {
        Assert.Equal(StarterStandards.All.Count, StarterStandards.All.Select(s => s.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var s in StarterStandards.All)
        {
            Assert.Equal(s.Clauses.Count, s.Clauses.Select(c => c.Number).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            // Standards are copyright: long descriptions would mean someone pasted the text.
            Assert.All(s.Clauses, c => Assert.InRange(c.Description.Length, 3, 120));
        }
        var iso27001 = StarterStandards.All.Single(s => s.Key == "iso27001");
        Assert.Equal(93, iso27001.Clauses.Count(c => c.Number.StartsWith("A.", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Clauses_evidence_gaps_actions_and_pack()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var sp = s.ServiceProvider;
        var a = sp.GetRequiredService<AccreditationService>();
        var f = sp.GetRequiredService<PolicyFileService>();
        var (id, e) = await a.SaveAsync(new(null, "TEST:2026", "Test standard", null, null, null, Today.AddDays(-1), Today.AddDays(30), null), "qm");
        Assert.Empty(e);
        Assert.NotEmpty((await a.SaveAsync(new(null, "TEST:2026", "Again", null, null, null, null, null, null), "qm")).Errors);
        // A check changes nothing; a bad line stops the whole file.
        Assert.NotEmpty((await a.ImportClausesAsync(id!.Value, "1.1,Leaders\n1.1,Twice\nnodescription", true, "qm")).Errors);
        const string csv = "number,description\r\n1.10,Ten\r\n1.2,\"Two, with a comma\"\r\n1.1,One\r\n";
        var check = await a.ImportClausesAsync(id.Value, csv, false, "qm");
        Assert.Equal((3, false), (check.Added, check.Applied));
        Assert.Empty((await a.GetAsync(id.Value))!.Clauses);
        await a.ImportClausesAsync(id.Value, csv, true, "qm");
        var d = (await a.GetAsync(id.Value))!;
        Assert.Equal(["1.1", "1.2", "1.10"], d.Clauses.Select(c => c.Number));
        Assert.Equal("Two, with a comma", d.Clauses[1].Description);
        Assert.Equal((3, 30, true), (d.Row.Gaps, d.Row.DaysToAudit, d.Row.CertificateExpired));
        var (c1, c2, c3) = (d.Clauses[0].Id, d.Clauses[1].Id, d.Clauses[2].Id);

        var met = new ClauseEdit("One", true, null, "DON", ClauseAssessment.Met, null);
        Assert.NotEmpty(await a.SaveClauseAsync(c1, met, "qm")); // "met" needs evidence
        var policy = await PolicyAsync(sp, "P-1");
        Assert.Empty(await a.AddEvidenceAsync(c1, new(EvidenceKind.Policy, policy, null, null, null), "qm"));
        Assert.NotEmpty(await a.AddEvidenceAsync(c1, new(EvidenceKind.Policy, policy, null, null, null), "qm")); // once only
        Assert.Empty(await a.SaveClauseAsync(c1, met, "qm"));
        Assert.Equal(ClauseState.Gap, (await a.GetAsync(id.Value))!.Clauses[0].State); // no approved file yet
        await f.UploadAsync(policy, new("1.0", "a.pdf", Pdf, null, Today, "Board"), "qm");
        Assert.Equal(ClauseState.Ready, (await a.GetAsync(id.Value))!.Clauses[0].State);
        Assert.Equal(["TEST:2026 1.1"], await a.UsedForAsync(policy));

        foreach (var bad in new[] { "javascript:alert(1)", "//evil.example", "/\\evil.example", "file:///c:/x", "" })
            Assert.NotEmpty(await a.AddEvidenceAsync(c2, new(EvidenceKind.Link, null, null, bad, null), "qm"));
        Assert.Empty(await a.AddEvidenceAsync(c2, new(EvidenceKind.Link, null, null, "/quality?tab=risks", "Risks"), "qm"));
        var (file, fe) = await a.UploadAsync(new("P-1 Hand hygiene (v1.0)", "cert.txt", Pdf, null), "qm"); // same title as the policy, so the pack must keep both
        Assert.Empty(fe);
        var (old, _) = await a.UploadAsync(new("Old certificate", "old.pdf", Pdf, Today.AddDays(-1)), "qm");
        Assert.Empty(await a.AddEvidenceAsync(c2, new(EvidenceKind.File, null, file, null, null), "qm"));
        Assert.Empty(await a.AddEvidenceAsync(c2, new(EvidenceKind.File, null, old, null, null), "qm"));
        Assert.Empty(await a.AddEvidenceAsync(c1, new(EvidenceKind.File, null, file, null, null), "qm"));
        Assert.NotEmpty(await a.SaveClauseAsync(c3, new("Ten", false, null, null, ClauseAssessment.NotAssessed, null), "qm")); // needs a reason
        Assert.Empty(await a.SaveClauseAsync(c3, new("Ten", false, "Day surgery only", null, ClauseAssessment.NotAssessed, null), "qm"));
        d = (await a.GetAsync(id.Value))!;
        Assert.Equal((1, 1, 0, 1), (d.Row.Ready, d.Row.Attention, d.Row.Gaps, d.Row.NotApplicable));
        var gap = Assert.Single(await a.GapsAsync());
        Assert.Contains("Old certificate: expired", gap.Clause.Reasons);

        var (pack, pe) = await a.PackAsync(id.Value, "qm");
        Assert.Empty(pe);
        Assert.Equal(2, pack!.Files.Count); // each file once, the expired one left out
        Assert.Equal(2, pack.Files.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(pack.Files, x => Assert.Matches(@"^Evidence/[^/\\]+\.pdf$", x.Name));

        var (act, ae) = await a.NewActionAsync(c2, "Get a new certificate", "DON", Today.AddDays(14), "qm");
        Assert.Empty(ae);
        Assert.Equal((ActionSource.InternalAudit, "TEST:2026 1.2"), (act!.Source, act.SourceRef));
        Assert.Empty(await a.RemoveEvidenceAsync(d.Clauses[1].Evidence.First(x => x.FileId == old).Id, "qm"));
        Assert.Equal(2, (await a.FilesAsync()).Count); // the file itself stays
    }

    [Fact]
    public async Task A_changed_file_in_the_database_is_noticed()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var f = s.ServiceProvider.GetRequiredService<PolicyFileService>();
        var db = s.ServiceProvider.GetRequiredService<QualityDbContext>();
        var id = await PolicyAsync(s.ServiceProvider, "P-1");
        var (v, _) = await f.UploadAsync(id, new("1.0", "a.pdf", Pdf, null, Today, "Board"), "qm");
        await db.PolicyVersions.ExecuteUpdateAsync(u => u.SetProperty(x => x.Sha256, new string('0', 64)));
        db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.OpenAsync(v!.Value, true, "gm"));
    }
}
