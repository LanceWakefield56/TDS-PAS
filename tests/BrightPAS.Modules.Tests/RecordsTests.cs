using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Records;

namespace BrightPAS.Modules.Tests;

/// <summary>0.66.0 Records and continuity. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class RecordsTests
{
    private static readonly byte[] Pdf = [.. "%PDF-1.4\n"u8, .. "fake scan"u8];

    private sealed class TextOf(string text) : IDocumentTextExtractor
    {
        public Task<(string? Text, string Method, string? Problem)> ExtractAsync(string contentType, byte[] content, CancellationToken ct) => Task.FromResult<(string?, string, string?)>((text, "text", null));
    }

    private static ScanService Scan(IServiceProvider sp, string text) => new(sp.GetRequiredService<RecDbContext>(), sp.GetRequiredService<PatientsDbContext>(), sp.GetRequiredService<DocumentService>(),
        sp.GetRequiredService<IDocumentCipher>(), sp.GetRequiredService<AuditWriter>(), sp.GetRequiredService<TimeProvider>(), [new TextOf(text)]);

    [Fact]
    public async Task Cover_code_files_a_scan_others_wait_and_are_filed_or_rejected()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        Assert.Equal("BP-7K3QX9MD", ScanService.FindCode("Scanning cover sheet bp-7k3q x9md Patient"));
        Assert.Null(ScanService.FindCode("BP-OOOOIIII")); // look-alike letters are never used
        var svc = sp.GetRequiredService<ScanService>();
        Assert.Equal(2, (await svc.CoverSheetAsync(new(Guid.NewGuid(), "Nonsense", null), "reception")).Errors.Count);
        var (sheet, _) = await svc.CoverSheetAsync(new(p.Id, "consent", null), "reception");
        Assert.Equal("Consent", sheet!.Category);
        Assert.Equal("Scanned consent", sheet.Title);

        var (filed, e1) = await Scan(sp, $"Cover sheet {sheet.Code} signed form").ReceiveAsync("consent.pdf", Pdf, "Upload", "reception");
        Assert.Empty(e1);
        Assert.Equal(ScanStatus.Filed, filed!.Status);
        Assert.Empty(filed.Content);
        var doc = await sp.GetRequiredService<PatientsDbContext>().Documents.SingleAsync(d => d.Id == filed.DocumentId);
        Assert.Equal((p.Id, DocumentCategory.Consent, DocumentSource.Scan), (doc.PatientId, doc.Category, doc.Source));
        Assert.Contains("already been received", (await svc.ReceiveAsync("again.pdf", Pdf, "Upload", "reception")).Errors.Single());
        Assert.Contains("Only PDF", (await svc.ReceiveAsync("x.txt", "hello"u8.ToArray(), "Upload", "reception")).Errors.Single());

        // The same sheet again: waits, with a note. No code: waits. Then filed by hand and rejected.
        var (again, _) = await Scan(sp, sheet.Code).ReceiveAsync("dup.pdf", [.. Pdf, 1], "Folder", "scan-folder");
        Assert.Equal(ScanStatus.Waiting, again!.Status);
        Assert.Contains("already used", again.Note);
        var (plain, _) = await svc.ReceiveAsync("letter.pdf", [.. Pdf, 2], "Upload", "reception");
        Assert.Equal(2, (await svc.InboxAsync(true)).Count);
        Assert.Equal(["Choose the document type."], await svc.FileAsync(plain!.Id, new(p.Id, "x", null), "reception"));
        Assert.Empty(await svc.FileAsync(plain.Id, new(p.Id, "Correspondence", "GP letter"), "reception"));
        Assert.Contains("Say why", await svc.RejectAsync(again.Id, "", "reception"));
        Assert.Null(await svc.RejectAsync(again.Id, "Duplicate", "reception"));
        Assert.Empty(await svc.InboxAsync(true));
        Assert.Equal(3, (await svc.InboxAsync(false)).Count);
    }

    [Fact]
    public async Task Downtime_is_declared_once_paper_records_are_tracked_and_pack_settings_checked()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<DowntimeService>();
        Assert.Contains("Say why", (await svc.DeclareAsync(new(DowntimeKind.Planned, " ", true), "admin")).Errors.Single());
        var (d, _) = await svc.DeclareAsync(new(DowntimeKind.Planned, "Upgrade", true), "admin");
        Assert.True((await svc.CurrentAsync())!.ReadOnly);
        Assert.Contains("already running", (await svc.DeclareAsync(new(DowntimeKind.Unplanned, "Again", false), "admin")).Errors.Single());
        var (i, _) = await svc.AddRecoveryAsync(d!.Id, new(p.Id, "Paper admission form"), "nurse");
        Assert.NotNull(i);
        h.Clock.Advance(TimeSpan.FromMinutes(95));
        Assert.Null(await svc.EndAsync(d.Id, "Done", "admin"));
        Assert.Null(await svc.CurrentAsync());
        var row = Assert.Single(await svc.HistoryAsync());
        Assert.Equal((95, 1, 1), (row.Minutes, row.Recovery, row.RecoveryOpen));
        Assert.Null(await svc.RecoveryDoneAsync(i.Id, "nurse"));
        Assert.Empty(await svc.RecoveryAsync(null, true));

        var bad = await svc.SavePackSettingsAsync(new(30, "relative", 24, "short", null), "admin");
        Assert.Equal(["Give the full path of the pack folder.", "The pack password must be at least 12 characters."], bad);
        var folder = Path.Combine(Path.GetTempPath(), "packs");
        Assert.Empty(await svc.SavePackSettingsAsync(new(30, folder, 24, "correct horse battery", null), "admin"));
        Assert.Equal("correct horse battery", await svc.PackPasswordAsync("admin"));
        Assert.Empty(await svc.SavePackSettingsAsync(new(15, folder, 10, null, null), "admin")); // keeps the password
        Assert.Equal("correct horse battery", await svc.PackPasswordAsync("admin"));
    }

    [Fact]
    public async Task Retention_review_keep_archive_and_two_person_destruction()
    {
        await using var h = new ModulesHost();
        var old = await h.PatientAsync("Historic", "Rowena", nhi: null, dob: new DateOnly(1948, 6, 14));
        var child = await h.PatientAsync("Young", "Kid", nhi: null, dob: new DateOnly(2010, 1, 1));
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var svc = sp.GetRequiredService<RetentionService>();
        Assert.Equal(2, await svc.LoadStarterAsync("AU", "admin"));
        Assert.Equal(1, await svc.LoadStarterAsync("NZ", "admin"));
        var au = (await svc.RulesAsync()).Where(r => r.Country == "AU").ToList();
        Assert.Equal(new DateOnly(2035, 1, 1), RetentionService.DueOn(au, new DateOnly(2010, 1, 1), new DateOnly(2020, 5, 5))); // child: until 25
        Assert.Equal(new DateOnly(2027, 5, 6), RetentionService.DueOn(au, new DateOnly(1950, 1, 1), new DateOnly(2020, 5, 5))); // adult: 7 years after

        var contacts = new Dictionary<Guid, DateOnly> { [old.Id] = new DateOnly(2014, 3, 1), [child.Id] = new DateOnly(2020, 1, 1) };
        Assert.Equal(1, await svc.ReviewAsync(contacts, "NZ", "admin"));
        var due = Assert.Single(await svc.ReviewsAsync("due"));
        Assert.Equal((old.Id, new DateOnly(2024, 3, 2)), (due.Patient!.Id, due.DueOn));
        Assert.Contains("Say why", await svc.KeepAsync(due.Id, new("", 5), "privacy"));
        Assert.Null(await svc.KeepAsync(due.Id, new("Legal hold", 2), "privacy"));
        Assert.Equal(0, await svc.ReviewAsync(contacts, "NZ", "admin")); // kept – not due again until 2028
        Assert.Equal(new DateOnly(2028, 11, 9), Assert.Single(await svc.ReviewsAsync("keep")).KeepUntil);

        Assert.Equal("Destroying records is switched off in Set-up.", await svc.RequestDestroyAsync(due.Id, "privacy"));
        await svc.SetDestructionAsync(true, "admin");
        Assert.Equal("Archive the record before asking for it to be destroyed.", await svc.RequestDestroyAsync(due.Id, "privacy"));
        Assert.Null(await svc.ArchivedAsync(due.Id, new string('A', 64), "privacy"));
        Assert.Null(await svc.RequestDestroyAsync(due.Id, "privacy"));
        Assert.Equal("A second person must approve destruction.", await svc.ApproveDestroyAsync(due.Id, "PRIVACY"));
        var docs = sp.GetRequiredService<DocumentService>();
        Assert.NotNull((await docs.AddAsync(new(old.Id, null, DocumentCategory.Clinical, "Notes", "n.pdf", Convert.ToBase64String(Pdf), DocumentSource.Upload), "nurse")).Document);
        Assert.Null(await svc.ApproveDestroyAsync(due.Id, "admin"));

        var pdb = sp.GetRequiredService<PatientsDbContext>();
        var gone = await pdb.Patients.AsNoTracking().SingleAsync(x => x.Id == old.Id);
        Assert.Equal((RetentionService.DestroyedName, (string?)null, new DateOnly(1948, 1, 1)), (gone.FamilyName, gone.Nhi, gone.DateOfBirth));
        var doc = await pdb.Documents.AsNoTracking().SingleAsync(d => d.PatientId == old.Id);
        Assert.True(doc.IsDeleted);
        Assert.Empty(doc.Content);
        var reg = await svc.RegisterCsvAsync();
        Assert.Contains($"{old.Mrn} RH born 1948,2014-03-01,2024-03-02", reg, StringComparison.Ordinal);
        Assert.Contains("privacy,admin", reg, StringComparison.Ordinal);
    }
}
