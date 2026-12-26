using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>0.92.0: policies (search inside files, approval by a second person, managers-only documents, a new version) and accreditation (gaps, evidence, pack).</summary>
public sealed partial class Scenarios
{
    private const string AccreditationArea = "Policies and accreditation";

    // The steps rely on DemoData.AccreditationAsync: TDS-6.4 v1.4 waiting for approval, TDS-9.1 for managers only, "tourniquet" inside TDS-5.9 only,
    // and NZS 8134 clause 4.2 without evidence. Approving uses up the waiting file: run on a fresh demo database.
    private async Task AccreditationStepsAsync()
    {
        await Step(AccreditationArea, "A nurse finds a procedure by a word inside its file and opens it; managers' documents stay hidden", PolicySearchAsync);
        await Step(AccreditationArea, "The person who uploaded a policy can't approve it; a second person can", PolicyApproveAsync);
        await Step(AccreditationArea, "A new version is uploaded on screen and waits for approval; a file with macros is refused", PolicyUploadAsync);
        await Step(AccreditationArea, "A gap in Ngā Paerewa is closed by adding evidence and an assessment", GapCloseAsync);
        await Step(AccreditationArea, "The evidence pack downloads as a protected file; the privacy officer can look but not change", EvidencePackAsync);
    }

    private async Task<IPage> OpenPolicyAsync(Session s, string code)
    {
        await s.Page.GotoAsync(bot.O.Url + "/policies");
        await s.Page.GetByRole(AriaRole.Button, new() { Name = "Manage " + code, Exact = true }).ClickAsync();
        await s.Page.Locator("dialog[open]").Last.WaitForAsync(new() { Timeout = 15000 });
        return s.Page;
    }

    private async Task<(Outcome, string)> PolicySearchAsync()
    {
        var s = await As("nurse");
        await s.Page.GotoAsync(bot.O.Url + "/policies");
        var main = s.Page.Locator("main");
        if (!await Sees(main, "TDS-5.9")) return (Outcome.Fail, "The policies page did not show TDS-5.9.");
        if (await main.GetByText("TDS-9.1").CountAsync() > 0) return (Outcome.Fail, "The nurse could see the managers-only document TDS-9.1.");
        await s.Page.GetByLabel("Search titles and inside the files").FillAsync("tourniquet korero");
        await s.Page.GetByRole(AriaRole.Button, new() { Name = "Search", Exact = true }).ClickAsync();
        if (!await Sees(main, "1 found") || !await Sees(main, "Release the tourniquet")) return (Outcome.Fail, "Searching for a word inside TDS-5.9 did not find it.");
        R.Gallery("/policies — search", await s.ShotAsync("policies-search", fullPage: true));
        var link = await main.GetByRole(AriaRole.Link, new() { Name = "Emergency blood collection procedure" }).GetAttributeAsync("href");
        var file = await s.GetAsync(link!);
        return file.Status == 200 ? (Outcome.Pass, "\"tourniquet korero\" found TDS-5.9 (macrons ignored) and its file opened; TDS-9.1 is hidden from the nurse.") : (Outcome.Fail, $"The file did not open (HTTP {file.Status}).");
    }

    private async Task<(Outcome, string)> PolicyApproveAsync()
    {
        var quality = await As("quality");
        var dlg = (await OpenPolicyAsync(quality, "TDS-6.4")).Locator("dialog[open]").Last;
        if (!await Sees(dlg, "Versions")) return (Outcome.Fail, "TDS-6.4 did not open.");
        if (!await Sees(dlg, "Waiting for approval")) return (Outcome.Skip, "Nothing is waiting for approval on this database.");
        if (await dlg.GetByRole(AriaRole.Button, new() { Name = "Approve this version" }).CountAsync() > 0) return (Outcome.Fail, "The person who uploaded the file was offered 'Approve this version'.");
        var privacy = await As("privacy");
        dlg = (await OpenPolicyAsync(privacy, "TDS-6.4")).Locator("dialog[open]").Last;
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Return for changes" }).ClickAsync();
        if (!await Sees(dlg.Locator("[role=alert]"), "Say what needs to change")) return (Outcome.Fail, "A return without a reason was not refused.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Approve this version" }).ClickAsync();
        if (!await Sees(dlg.Locator("p.ok-text"), "now the current version")) return (Outcome.Fail, "Approving the file did not work.");
        R.Gallery("/policies — a document", await privacy.ShotAsync("policies-document"));
        return (Outcome.Pass, "The quality manager had no approve button for their own upload; the privacy officer approved version 1.4.");
    }

    private async Task<(Outcome, string)> PolicyUploadAsync()
    {
        var s = await As("quality");
        var dlg = (await OpenPolicyAsync(s, "TDS-3.2")).Locator("dialog[open]").Last;
        if (await dlg.GetByRole(AriaRole.Button, new() { Name = "Upload new version" }).CountAsync() == 0 && await Sees(dlg, "Withdraw this file")) return (Outcome.Skip, "TDS-3.2 already has a file waiting on this database.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Upload new version" }).ClickAsync();
        await dlg.GetByLabel("Version", new() { Exact = true }).FillAsync("4.1");
        async Task Send(string name, byte[] bytes)
        {
            await dlg.GetByLabel("File", new() { Exact = true }).SetInputFilesAsync(new FilePayload { Name = name, MimeType = "application/octet-stream", Buffer = bytes });
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Upload file" }).ClickAsync();
        }
        await Send("falls.docx", WordFile(macro: true));
        if (!await Sees(dlg.Locator("[role=alert]"), "macros")) return (Outcome.Fail, "A Word file with macros was not refused.");
        await Send("falls.docx", WordFile(macro: false));
        if (!await Sees(dlg.Locator("p.ok-text"), "waits for someone else")) return (Outcome.Fail, "Uploading a new version did not work.");
        var nurse = await As("nurse");
        var shown = Find((await nurse.GetAsync("/api/quality/policies")).Json, p => Str(p, "code") == "TDS-3.2");
        return shown is { } x && Str(x, "version") == "4.0" ? (Outcome.Pass, "Version 4.1 waits for approval and staff still get 4.0; the file with macros was refused.") : (Outcome.Fail, "Staff no longer see version 4.0 while 4.1 waits.");
    }

    /// <summary>The smallest Word file BrightPAS accepts; with <paramref name="macro"/> it also carries a macro part, which must be refused.</summary>
    private static byte[] WordFile(bool macro)
    {
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            void Add(string name, string text) { using var w = new StreamWriter(zip.CreateEntry(name).Open()); w.Write(text); }
            Add("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>");
            Add("word/document.xml", "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>Falls prevention, robot test</w:t></w:r></w:p></w:body></w:document>");
            if (macro) Add("word/vbaProject.bin", "x");
        }
        return ms.ToArray();
    }

    private async Task<(Outcome, string)> GapCloseAsync()
    {
        var s = await As("quality");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/accreditation");
        if (!await Sees(page.Locator("main"), "NZS 8134:2021")) return (Outcome.Fail, "The standards list is empty.");
        R.Gallery("/accreditation — standards", await s.ShotAsync("accreditation", fullPage: true));
        await page.GetByRole(AriaRole.Button, new() { Name = "NZS 8134:2021" }).ClickAsync();
        if (!await Sees(page.Locator("main"), "Building warrant of fitness")) return (Outcome.Fail, "The clause list did not show the evidence.");
        R.Gallery("/accreditation — clauses", await s.ShotAsync("accreditation-clauses", fullPage: true));
        await page.GetByRole(AriaRole.Button, new() { Name = "4.2", Exact = true }).ClickAsync();
        var dlg = page.Locator("dialog[open]").Last;
        if (!await Sees(dlg, "Short description")) return (Outcome.Fail, "Clause 4.2 did not open.");
        if (!(await dlg.InnerTextAsync()).Contains("No evidence", StringComparison.Ordinal)) return (Outcome.Skip, "Clause 4.2 already has evidence on this database.");
        await dlg.GetByLabel("How well it is met").SelectOptionAsync("Met");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save assessment" }).ClickAsync();
        if (!await Sees(dlg.Locator("[role=alert]"), "Add evidence before")) return (Outcome.Fail, "'Met' without evidence was not refused.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Add evidence" }).ClickAsync();
        await dlg.GetByLabel("Kind of evidence").SelectOptionAsync("Note");
        await dlg.GetByLabel("What the evidence is and where it is kept").FillAsync("Fire drill record, red folder at reception (robot)");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save evidence" }).ClickAsync();
        if (!await Sees(dlg.Locator("p.ok-text"), "Evidence added")) return (Outcome.Fail, "Adding evidence did not work.");
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Save assessment" }).ClickAsync();
        if (!await Sees(dlg.Locator("p.ok-text"), "Saved") || !await Sees(dlg.Locator(".badge").First, "Ready")) return (Outcome.Fail, "The clause did not become Ready.");
        R.Gallery("/accreditation — a clause", await s.ShotAsync("accreditation-clause"));
        return (Outcome.Pass, "Clause 4.2 was a gap; 'Met' was refused until evidence was added, then it became Ready.");
    }

    private async Task<(Outcome, string)> EvidencePackAsync()
    {
        var q = await As("quality");
        var std = Find((await q.GetAsync("/api/accreditation")).Json, x => Str(x.GetProperty("standard"), "code") == "NZS 8134:2021");
        if (std is null) return (Outcome.Fail, "NZS 8134:2021 is not in the standards list.");
        var id = Str(std.Value.GetProperty("standard"), "id");
        var open = await q.PostAsync($"/api/accreditation/{id}/pack", new { export = new { protect = false } });
        if (open.Status != 400) return (Outcome.Fail, $"The pack came without a password (HTTP {open.Status}).");
        var pack = await q.PostAsync($"/api/accreditation/{id}/pack", new { export = new { protect = true, password = "Robot-Passphrase-2026" } });
        if (pack.Status != 200) return (Outcome.Fail, $"The evidence pack did not download (HTTP {pack.Status}).");
        var privacy = await As("privacy");
        await privacy.Page.GotoAsync(bot.O.Url + "/accreditation");
        if (!await Sees(privacy.Page.Locator("main"), "NZS 8134:2021")) return (Outcome.Fail, "The privacy officer could not look at accreditation.");
        if (await privacy.Page.GetByRole(AriaRole.Button, new() { Name = "Add standard" }).CountAsync() > 0) return (Outcome.Fail, "The privacy officer was offered 'Add standard'.");
        return (Outcome.Pass, "The pack is refused without a password and downloads with one; the privacy officer can look only.");
    }
}
