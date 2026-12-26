using System.Globalization;
using MigraDoc.DocumentObjectModel;
using BrightPAS.Modules.Quality;

namespace BrightPAS.Web.Pdf;

/// <summary>The index of an evidence pack (0.92.0, ADR 0109): each clause, how it was assessed, and which file in the pack proves it.</summary>
public static class AccreditationPdf
{
    /// <summary>Where the auditor finds a piece of evidence: the file name in the pack, the link, or why it isn't in the pack.</summary>
    public static string Where(EvidenceRow e, EvidencePack pack) =>
        (e.VersionId ?? e.FileId) is { } key && pack.FileNames.TryGetValue(key, out var name) ? name : e.Link ?? (e.Kind == EvidenceKind.Note ? "" : $"not in this pack{(e.Problem is null ? "" : $" ({e.Problem})")}");

    private static string Spaced(ClauseAssessment a) => a switch { ClauseAssessment.Met => "Met", ClauseAssessment.PartlyMet => "Partly met", ClauseAssessment.NotMet => "Not met", _ => "Not assessed" };

    /// <summary>Draws the index. The heading says the assessments are the hospital's own, so nobody takes the pack for a certificate.</summary>
    public static byte[] Index(string organisation, EvidencePack pack, DateOnly today)
    {
        var s = pack.Standard.Row.Standard;
        var doc = PdfReports.NewDocument($"Evidence pack {s.Code}", landscape: true);
        var sec = doc.LastSection;
        var head = sec.AddParagraph(organisation); head.Format.Font.Size = 14; head.Format.Font.Bold = true;
        sec.AddParagraph($"Evidence pack \u2013 {s.Code} {s.Name}", StyleNames.Heading1);
        string D(DateOnly? d) => d?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "\u2014";
        var r = pack.Standard.Row;
        sec.AddParagraph($"Made {D(today)}. Certificate: {s.CertificateNumber ?? "\u2014"}, until {D(s.CertifiedUntil)}. Auditor: {s.Auditor ?? "\u2014"}. Next audit: {D(s.NextAuditOn)}.");
        sec.AddParagraph($"{r.Clauses} clauses: {r.Ready} ready, {r.Attention} need attention, {r.Gaps} gaps, {r.NotApplicable} do not apply.");
        var note = sec.AddParagraph("The assessments are the organisation's own. Descriptions are short summaries, not the wording of the standard; read this index beside your copy of the standard.");
        note.Format.Font.Size = 8; note.Format.Font.Color = Colors.DimGray; note.Format.SpaceAfter = 6;
        var t = sec.AddTable();
        t.Borders.Width = 0.25; t.Borders.Color = Colors.Gray; t.Format.Font.Size = 8;
        foreach (var w in new[] { 1.8, 6.2, 3.0, 5.6, 8.4 }) t.AddColumn(Unit.FromCentimeter(w));
        var hr = t.AddRow(); hr.HeadingFormat = true; hr.Shading.Color = Colors.WhiteSmoke;
        var titles = new[] { "Clause", "What it is about", "Assessed", "How it is met", "Evidence" };
        for (var i = 0; i < titles.Length; i++) hr.Cells[i].AddParagraph(titles[i]).Format.Font.Bold = true;
        foreach (var c in pack.Standard.Clauses)
        {
            var row = t.AddRow();
            row.Cells[0].AddParagraph(c.Number);
            row.Cells[1].AddParagraph(c.Description);
            row.Cells[2].AddParagraph(c.Applies ? Spaced(c.Assessment) + (c.AssessedOn is { } on ? $", {D(on)}" : "") : "Does not apply");
            row.Cells[3].AddParagraph((c.Applies ? c.Note : c.NotApplicableReason) ?? "");
            if (c.Applies && c.Evidence.Count == 0) row.Cells[4].AddParagraph("None recorded");
            foreach (var e in c.Evidence)
            {
                row.Cells[4].AddParagraph(e.Title).Format.Font.Bold = true;
                if (Where(e, pack) is { Length: > 0 } where && where != e.Title) row.Cells[4].AddParagraph(where);
            }
        }
        return PdfReports.Render(doc, null);
    }
}
