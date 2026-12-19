using BrightPAS.Modules.Records;
using MigraDoc.DocumentObjectModel;

namespace BrightPAS.Web.Pdf;

/// <summary>Scanning cover sheet (0.66.0): the cover code in large type (read from the scan to file it), with the patient and document type.</summary>
public static class CoverSheetPdf
{
    public static byte[] Build(RecCoverSheet s, string patient, string mrn, string? nhi, DateOnly? dob)
    {
        var d = PdfReports.NewDocument("Scanning cover sheet");
        var sec = d.LastSection;
        sec.AddParagraph("Scanning cover sheet").Style = StyleNames.Heading1;
        sec.AddParagraph("Put this sheet on top of the pages and scan them together. BrightPAS reads the code and files the scan to this patient.");
        var code = sec.AddParagraph(s.Code);
        code.Format.Font.Size = 40; code.Format.Font.Bold = true; code.Format.SpaceBefore = Unit.FromCentimeter(2); code.Format.SpaceAfter = Unit.FromCentimeter(2);
        code.Format.Alignment = ParagraphAlignment.Center;
        foreach (var (k, v) in new[] { ("Patient", patient), ("MRN", mrn), ("NHI", nhi ?? "–"), ("Date of birth", dob?.ToString("d MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-NZ")) ?? "–"), ("Document type", s.Category), ("Title", s.Title) })
        {
            var p = sec.AddParagraph();
            p.AddFormattedText($"{k}: ", TextFormat.Bold);
            p.AddText(v);
            p.Format.Font.Size = 14;
        }
        return PdfReports.Render(d, null);
    }
}
