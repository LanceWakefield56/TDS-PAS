using BrightPAS.Core;
using System.Globalization;
using MigraDoc.DocumentObjectModel;
using BrightPAS.Modules.LabRequests;

namespace BrightPAS.Web.Pdf;

/// <summary>Input to LabRequestPdf.Render.</summary>
public sealed record LabRequestPdfModel(string Org, string? OrgAddress, string? OrgPhone, string? FacilityHpi, RequestRow Request, IReadOnlyList<SheetItem> Sheet, string? Sex,
    IReadOnlyList<string> PatientAddress, string? PatientPhone, string? Laboratory);

/// <summary>
/// The laboratory request form (0.80.0, ADR 0097), laid out like NZ community lab forms: requester and HPI number, patient with NHI and address,
/// who pays (public, private, ACC claim, insurer, overseas visitor), the tests ticked by section, the request number as a Code 128 barcode
/// (the same number is on the tube labels and in the electronic order), copies of results, and the collection box for the collector.
/// </summary>
public static class LabRequestPdf
{
    private static CultureInfo Nz => BrightPAS.Core.Regional.Culture;

    /// <summary>Draws a laboratory request form.</summary>
    public static byte[] Render(LabRequestPdfModel m, string? password)
    {
        var r = m.Request;
        var doc = PdfReports.NewDocument($"Laboratory request {r.Number}");
        var sec = doc.LastSection;
        sec.PageSetup.TopMargin = Unit.FromCentimeter(1.3); sec.PageSetup.BottomMargin = Unit.FromCentimeter(1.5);
        sec.PageSetup.LeftMargin = Unit.FromCentimeter(1.5); sec.PageSetup.RightMargin = Unit.FromCentimeter(1.5);

        var head = sec.AddTable();
        head.AddColumn(Unit.FromCentimeter(10)); head.AddColumn(Unit.FromCentimeter(8));
        var hr = head.AddRow();
        var title = hr.Cells[0].AddParagraph(r.Priority == "Urgent" ? "LABORATORY REQUEST – URGENT" : "LABORATORY REQUEST");
        title.Format.Font.Size = 15; title.Format.Font.Bold = true;
        hr.Cells[0].AddParagraph(m.Laboratory is null ? "Laboratory: any" : $"Laboratory: {m.Laboratory}").Format.Font.Bold = true;
        hr.Cells[0].AddParagraph(m.Org);
        if (m.OrgAddress is not null) hr.Cells[0].AddParagraph(m.OrgAddress);
        if (m.OrgPhone is not null) hr.Cells[0].AddParagraph($"Phone {m.OrgPhone}");
        if (m.FacilityHpi is not null) hr.Cells[0].AddParagraph($"HPI facility {m.FacilityHpi}");
        var bc = hr.Cells[1].AddParagraph(); bc.Format.Alignment = ParagraphAlignment.Right;
        var img = bc.AddImage("base64:" + Convert.ToBase64String(BarcodePng.Code128(r.Number)));
        img.Width = Unit.FromCentimeter(6); img.Height = Unit.FromCentimeter(1.3);
        var num = hr.Cells[1].AddParagraph(r.Number); num.Format.Alignment = ParagraphAlignment.Right; num.Format.Font.Size = 12; num.Format.Font.Bold = true;
        hr.Cells[1].AddParagraph($"Requested {r.CreatedAt.ToNz().ToString("d MMM yyyy HH:mm", Nz)}").Format.Alignment = ParagraphAlignment.Right;

        var who = sec.AddTable();
        who.Borders.Width = 0.25; who.Borders.Color = Colors.Gray; who.TopPadding = 3; who.BottomPadding = 3; who.LeftPadding = 4;
        who.AddColumn(Unit.FromCentimeter(9)); who.AddColumn(Unit.FromCentimeter(9));
        var wr = who.AddRow();
        var pt = wr.Cells[0].AddParagraph(); pt.AddFormattedText("Patient", TextFormat.Bold); pt.AddLineBreak(); pt.AddFormattedText(r.Patient, TextFormat.Bold);
        pt.AddLineBreak(); pt.AddText($"NHI {r.Nhi ?? "not recorded"}");
        if (r.DateOfBirth is { } dob) { pt.AddLineBreak(); pt.AddText($"Date of birth {dob.ToString("d MMM yyyy", Nz)}{(m.Sex is null ? "" : "   Sex " + m.Sex)}"); }
        foreach (var l in m.PatientAddress) { pt.AddLineBreak(); pt.AddText(l); }
        if (m.PatientPhone is not null) { pt.AddLineBreak(); pt.AddText($"Phone {m.PatientPhone}"); }
        var rq = wr.Cells[1].AddParagraph(); rq.AddFormattedText("Requested by", TextFormat.Bold); rq.AddLineBreak(); rq.AddText(r.RequesterName);
        rq.AddLineBreak(); rq.AddText($"HPI CPN {r.RequesterHpi ?? "______"}");
        rq.AddLineBreak(); rq.AddLineBreak(); rq.AddFormattedText("Who pays", TextFormat.Bold); rq.AddLineBreak();
        rq.AddText(r.Funding switch
        {
            "Acc" => $"ACC – claim number {r.AccClaim}",
            "Insurer" => $"Health insurer – approval {r.InsurerRef}",
            "Private" => "Private – patient pays",
            "Overseas" => "Overseas visitor – not eligible for public funding",
            _ => "Publicly funded (eligible)",
        });
        if (r.Fasting) { rq.AddLineBreak(); rq.AddFormattedText("Patient is fasting", TextFormat.Bold); }

        if (r.ClinicalNotes is not null)
        {
            var cn = sec.AddParagraph(); cn.Format.SpaceBefore = 5;
            cn.AddFormattedText("Clinical details: ", TextFormat.Bold); cn.AddText(r.ClinicalNotes);
        }

        sec.AddParagraph("Tests").Style = StyleNames.Heading2;
        var ticked = r.Tests.Select(t => t.Code).ToHashSet(StringComparer.Ordinal);
        var sheet = m.Sheet.Count > 0 ? m.Sheet : r.Tests;
        var extra = r.Tests.Where(t => !sheet.Any(s => s.Code == t.Code)).ToList();
        var t2 = sec.AddTable();
        t2.Borders.Width = 0.25; t2.Borders.Color = Colors.LightGray; t2.TopPadding = 1.5; t2.BottomPadding = 1.5;
        t2.AddColumn(Unit.FromCentimeter(9)); t2.AddColumn(Unit.FromCentimeter(9));
        var items = sheet.Concat(extra).ToList();
        var sections = items.GroupBy(i => i.Section, StringComparer.Ordinal).ToList();
        var cells = new List<(string Text, bool Bold, bool Heading)>();
        foreach (var g in sections)
        {
            cells.Add((g.Key.Length == 0 ? "Other" : g.Key, true, true));
            foreach (var i in g) cells.Add(($"{(ticked.Contains(i.Code) ? "[X]" : "[  ]")}  {i.Name}{(i.Tube.Length > 0 ? "  · " + i.Tube : "")}", ticked.Contains(i.Code), false));
        }
        var half = (cells.Count + 1) / 2;
        for (var k = 0; k < half; k++)
        {
            var row = t2.AddRow();
            foreach (var (col, idx) in new[] { (0, k), (1, k + half) })
            {
                if (idx >= cells.Count) continue;
                var c = cells[idx];
                var p = row.Cells[col].AddParagraph(c.Text);
                p.Format.Font.Size = c.Heading ? 9 : 8.5; p.Format.Font.Bold = c.Bold;
                if (c.Heading) row.Cells[col].Shading.Color = Colors.WhiteSmoke;
            }
        }

        var tubes = sec.AddParagraph(); tubes.Format.SpaceBefore = 6;
        tubes.AddFormattedText("Tubes: ", TextFormat.Bold);
        tubes.AddText(string.Join("; ", r.Tubes.Select(t => $"{t.Tube} ({string.Join(", ", t.Codes)})")));

        if (r.Copies.Count > 0)
        {
            var cp = sec.AddParagraph(); cp.Format.SpaceBefore = 4;
            cp.AddFormattedText("Copies of results to: ", TextFormat.Bold);
            cp.AddText(string.Join("; ", r.Copies.Select(c => $"{c.Name}{(c.Hpi is null ? "" : " (" + c.Hpi + ")")}{(c.Practice is null ? "" : ", " + c.Practice)}")));
        }

        var box = sec.AddTable();
        box.Borders.Width = 0.5; box.TopPadding = 4; box.BottomPadding = 4; box.LeftPadding = 4;
        box.AddColumn(Unit.FromCentimeter(18));
        var br = box.AddRow();
        var cb = br.Cells[0].AddParagraph(); cb.AddFormattedText("Collection (collector to complete)", TextFormat.Bold);
        cb.AddLineBreak(); cb.AddText("Collected by ______________________   Date ____/____/______   Time ____:____   Patient identity checked [  ]");
        box.Format.SpaceBefore = 8;
        var note = sec.AddParagraph("Label every tube in front of the patient with the request labels (same barcode as this form). Results are sent to the requester and to the copies named above.");
        note.Format.SpaceBefore = 6; note.Format.Font.Size = 8; note.Format.Font.Color = Colors.Gray;
        return PdfReports.Render(doc, password);
    }
}
