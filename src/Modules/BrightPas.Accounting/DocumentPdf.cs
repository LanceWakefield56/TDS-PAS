using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace BrightPas.Accounting;

/// <summary>The printable invoice or credit note, laid out like the one on screen.</summary>
public static class DocumentPdf
{
    private const string Font = "Liberation Sans";

    /// <summary>The font travels with the app: a server may have none, and it has to include macrons for Māori names.</summary>
    private sealed class Fonts : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string family, bool bold, bool italic) => new(bold ? "Bold" : "Regular", false, italic);
        public byte[]? GetFont(string face)
        {
            using var s = typeof(DocumentPdf).Assembly.GetManifestResourceStream($"BrightPas.Accounting.Fonts.LiberationSans-{face}.ttf")!;
            var data = new byte[s.Length]; s.ReadExactly(data); return data;
        }
    }

    // The PDF library has one font source for the whole program, and refuses to change it once a PDF has been made. An application this is
    // plugged into that has its own must set it before the first invoice PDF, and is then left alone. BrightPAS embeds the same font.
    static DocumentPdf() { if (GlobalFontSettings.FontResolver is null) GlobalFontSettings.FallbackFontResolver ??= new Fonts(); }

    public static CultureInfo Culture(Company c) { try { return CultureInfo.GetCultureInfo(c.Culture); } catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; } }

    /// <summary>Lays out one invoice or credit note as a PDF. The screen shows the same facts, so change both together.</summary>
    public static byte[] Render(Document d, Company c, string? creditFor, bool credited = false)
    {
        var culture = Culture(c); string Money(long cents) => (cents / 100m).ToString("N2", culture); string Date(DateOnly x) => x.ToString("d MMM yyyy", culture);
        var credit = d.Type.IsCredit(); var gst = c.GstRegistered || d.Gst != 0;
        var doc = new MigraDoc.DocumentObjectModel.Document(); doc.Info.Title = $"{d.Type.Title()} {d.Number}"; doc.Info.Author = c.Name;
        var normal = doc.Styles[StyleNames.Normal]!; normal.Font.Name = Font; normal.Font.Size = 10;
        var page = doc.AddSection(); page.PageSetup = doc.DefaultPageSetup.Clone(); page.PageSetup.PageFormat = PageFormat.A4;
        page.PageSetup.LeftMargin = page.PageSetup.RightMargin = "2cm"; page.PageSetup.TopMargin = "2cm"; page.PageSetup.BottomMargin = "2cm";
        var foot = page.Footers.Primary.AddParagraph(); foot.Format.Alignment = ParagraphAlignment.Right; foot.Format.Font.Size = 8; foot.AddText($"{d.Number}   Page "); foot.AddPageField(); foot.AddText(" of "); foot.AddNumPagesField();

        var top = page.AddTable(); top.AddColumn("10cm"); top.AddColumn("3cm"); top.AddColumn("4cm");
        var r = top.AddRow(); var left = r.Cells[0]; left.MergeDown = 0;
        var title = left.AddParagraph(credit ? (gst ? "Credit note (GST)" : "Credit note") : gst ? "Tax invoice" : "Invoice"); title.Format.Font.Size = 20; title.Format.Font.Bold = true; title.Format.SpaceAfter = "4mm";
        left.AddParagraph().AddFormattedText(c.Name, TextFormat.Bold); Lines(left.Elements, c.Address); if (!string.IsNullOrEmpty(c.TaxNumber)) left.AddParagraph($"GST number {c.TaxNumber}");
        void Fact(string label, string? value) { if (string.IsNullOrEmpty(value)) return; var a = r.Cells[1].AddParagraph(label); a.Format.Font.Color = Colors.DimGray; a.Format.SpaceAfter = "1mm"; var b = r.Cells[2].AddParagraph(value); b.Format.Alignment = ParagraphAlignment.Right; b.Format.SpaceAfter = "1mm"; }
        Fact("Number", d.Number); Fact("Date", Date(d.Date)); if (!credit) Fact("Due", Date(d.DueDate)); Fact("For invoice", creditFor);

        var to = page.AddParagraph(credit ? "Credit to" : "Bill to"); to.Format.SpaceBefore = "8mm"; to.Format.Font.Color = Colors.DimGray; to.Format.Font.Size = 9;
        page.AddParagraph().AddFormattedText(d.Contact.Name, TextFormat.Bold); Lines(page.Elements, d.Contact.Address);
        if (!string.IsNullOrEmpty(d.Reference)) { var p = page.AddParagraph($"Reference: {d.Reference}"); p.Format.SpaceBefore = "3mm"; }
        page.AddParagraph().Format.SpaceAfter = "3mm";

        var t = page.AddTable(); t.TopPadding = t.BottomPadding = "1.2mm"; foreach (var w in new[] { "8.6cm", "2cm", "3.2cm", "3.2cm" }) t.AddColumn(w);
        void Right(Row row, params int[] cells) { foreach (var i in cells) row.Cells[i].Format.Alignment = ParagraphAlignment.Right; }
        var head = t.AddRow(); head.HeadingFormat = true; head.Format.Font.Bold = true; head.Borders.Bottom.Width = 0.75; Right(head, 1, 2, 3);
        head.Cells[0].AddParagraph("Description"); head.Cells[1].AddParagraph("Quantity"); head.Cells[2].AddParagraph(d.AmountsIncludeGst && gst ? "Price incl. GST" : "Price"); head.Cells[3].AddParagraph("Amount");
        foreach (var l in d.Lines.OrderBy(l => l.Id))
        {
            var row = t.AddRow(); row.Borders.Bottom.Width = 0.25; row.Borders.Bottom.Color = Colors.LightGray; Right(row, 1, 2, 3);
            Lines(row.Cells[0].Elements, l.Description.Length == 0 ? " " : l.Description); row.Cells[1].AddParagraph(l.Quantity.ToString("0.####", culture)); row.Cells[2].AddParagraph(l.UnitPrice.ToString("#,##0.00##", culture)); row.Cells[3].AddParagraph(Money(d.AmountsIncludeGst ? l.Net + l.Gst : l.Net));
        }

        var sums = new List<(string, long, bool)>(); if (gst) { sums.Add(("Subtotal", d.Total - d.Gst, false)); sums.Add(("GST", d.Gst, false)); }
        sums.Add(($"Total {c.Currency}", d.Total, true)); if (d.Paid != 0) { sums.Add((credit ? "Used or refunded" : credited ? "Paid or credited" : "Paid", -d.Paid, false)); sums.Add((credit ? "Left to use" : "Owing", d.Total - d.Paid, true)); }
        for (var i = 0; i < sums.Count; i++)
        {
            var (label, value, strong) = sums[i]; var row = t.AddRow(); row.KeepWith = sums.Count - 1 - i; row.Cells[1].MergeRight = 1; row.Cells[1].AddParagraph(label); row.Cells[3].AddParagraph(Money(value)); Right(row, 1, 3); row.Format.Font.Bold = strong;
        }

        if (!string.IsNullOrEmpty(d.Notes)) { var p = page.AddParagraph(); p.Format.SpaceBefore = "6mm"; Lines(page.Elements, d.Notes); }
        if (!credit && !string.IsNullOrEmpty(c.PaymentDetails) && d.Total > d.Paid) { var p = page.AddParagraph(); p.Format.SpaceBefore = "6mm"; p.Format.KeepWithNext = true; p.AddFormattedText("How to pay", TextFormat.Bold); Lines(page.Elements, c.PaymentDetails); }

        var renderer = new PdfDocumentRenderer { Document = doc }; renderer.RenderDocument();
        using var ms = new MemoryStream(); renderer.PdfDocument.Save(ms, false); return ms.ToArray();
    }

    private static void Lines(DocumentElements to, string? text) { foreach (var line in (text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) to.AddParagraph(line); }
}
