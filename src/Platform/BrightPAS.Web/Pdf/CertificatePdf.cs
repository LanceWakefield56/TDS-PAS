using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Modules.Adoption;
using MigraDoc.DocumentObjectModel;

namespace BrightPAS.Web.Pdf;

/// <summary>Training certificate for a passed ability test (0.80.0, ADR 0097): one landscape page with the certificate number to check against the training record.</summary>
public static class CertificatePdf
{
    private static CultureInfo Nz => Regional.Culture;

    public static byte[] Render(AbilityAttempt a, string org, string? password)
    {
        var doc = PdfReports.NewDocument($"Training certificate {a.CertificateNo}");
        var sec = doc.LastSection;
        sec.PageSetup.Orientation = Orientation.Landscape;
        sec.PageSetup.TopMargin = Unit.FromCentimeter(3);
        void Line(string text, double size, bool bold = false, double before = 0)
        {
            var p = sec.AddParagraph(text);
            p.Format.Alignment = ParagraphAlignment.Center; p.Format.Font.Size = size; p.Format.Font.Bold = bold; p.Format.SpaceBefore = before;
        }
        Line(org, 14);
        Line("Certificate of training", 28, true, 18);
        Line("This certifies that", 12, before: 24);
        Line(a.DisplayName.Length > 0 ? a.DisplayName : a.UserName, 22, true, 8);
        Line("has passed the BrightPAS ability test", 12, before: 12);
        Line(a.TestTitle, 18, true, 8);
        Line($"Score {a.Percent}% – {a.TasksDone} of {a.TasksTotal} hands-on tasks and {a.QuizScore} of {a.QuizTotal} questions", 11, before: 16);
        Line($"Passed {a.FinishedAt?.ToNz().ToString("d MMMM yyyy", Nz)}{(a.ValidUntil is { } v ? "   ·   Valid until " + v.ToNz().ToString("d MMMM yyyy", Nz) : "")}", 11, before: 6);
        Line($"Certificate number {a.CertificateNo}", 11, true, 24);
        var note = sec.AddParagraph("Check this number on the Training screen (Team progress). The test shows the person used the screens and knew the rules on the day; it does not replace supervision or clinical competency sign-off.");
        note.Format.Alignment = ParagraphAlignment.Center; note.Format.Font.Size = 8; note.Format.Font.Color = Colors.Gray; note.Format.SpaceBefore = 20;
        return PdfReports.Render(doc, password);
    }
}
