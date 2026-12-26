using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace BrightPas.Accounting;

/// <summary>The printable invoice or credit note, laid out like the one on screen, and the page set-up shared by statements and purchase orders.</summary>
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
        var (doc, page) = Start(c, $"{d.Type.Title()} {d.Number}", d.Number, credit ? (gst ? "Credit note (GST)" : "Credit note") : gst ? "Tax invoice" : "Invoice",
            [("Number", d.Number), ("Date", Date(d.Date)), ("Due", credit ? null : Date(d.DueDate)), ("For invoice", creditFor)], credit ? "Credit to" : "Bill to", d.Contact);
        if (!string.IsNullOrEmpty(d.Reference)) { var p = page.AddParagraph($"Reference: {d.Reference}"); p.Format.SpaceBefore = "3mm"; }
        page.AddParagraph().Format.SpaceAfter = "3mm";

        var t = Grid(page, [("Description", "8.6cm"), ("Quantity", "2cm"), (d.AmountsIncludeGst && gst ? "Price incl. GST" : "Price", "3.2cm"), ("Amount", "3.2cm")], 1);
        foreach (var l in d.Lines.OrderBy(l => l.Id))
        {
            var row = Row(t, 1);
            Lines(row.Cells[0].Elements, l.Description.Length == 0 ? " " : l.Description); row.Cells[1].AddParagraph(l.Quantity.ToString("0.####", culture)); row.Cells[2].AddParagraph(l.UnitPrice.ToString("#,##0.00##", culture)); row.Cells[3].AddParagraph(Money(d.AmountsIncludeGst ? l.Net + l.Gst : l.Net));
        }

        var sums = new List<(string, long, bool)>(); if (gst) { sums.Add(("Subtotal", d.Total - d.Gst, false)); sums.Add(("GST", d.Gst, false)); }
        sums.Add(($"Total {c.Currency}", d.Total, true)); if (d.Paid != 0) { sums.Add((credit ? "Used or refunded" : credited ? "Paid or credited" : "Paid", -d.Paid, false)); sums.Add((credit ? "Left to use" : "Owing", d.Total - d.Paid, true)); }
        Totals(t, [.. sums.Select(s => (s.Item1, Money(s.Item2), s.Item3))]);

        if (!string.IsNullOrEmpty(d.Notes)) { var p = page.AddParagraph(); p.Format.SpaceBefore = "6mm"; Lines(page.Elements, d.Notes); }
        if (!credit && !string.IsNullOrEmpty(c.PaymentDetails) && d.Total > d.Paid) { var p = page.AddParagraph(); p.Format.SpaceBefore = "6mm"; p.Format.KeepWithNext = true; p.AddFormattedText("How to pay", TextFormat.Bold); Lines(page.Elements, c.PaymentDetails); }

        return Finish(doc);
    }

    /// <summary>Starts an A4 page: title, the business, a few facts on the right, and who it is to.</summary>
    internal static (MigraDoc.DocumentObjectModel.Document Doc, Section Page) Start(Company c, string name, string foot, string heading, (string Label, string? Value)[] facts, string toLabel, Contact to)
    {
        var doc = new MigraDoc.DocumentObjectModel.Document(); doc.Info.Title = name; doc.Info.Author = c.Name;
        var normal = doc.Styles[StyleNames.Normal]!; normal.Font.Name = Font; normal.Font.Size = 10;
        var page = doc.AddSection(); page.PageSetup = doc.DefaultPageSetup.Clone(); page.PageSetup.PageFormat = PageFormat.A4;
        page.PageSetup.LeftMargin = page.PageSetup.RightMargin = "2cm"; page.PageSetup.TopMargin = "2cm"; page.PageSetup.BottomMargin = "2cm";
        var f = page.Footers.Primary.AddParagraph(); f.Format.Alignment = ParagraphAlignment.Right; f.Format.Font.Size = 8; f.AddText($"{foot}   Page "); f.AddPageField(); f.AddText(" of "); f.AddNumPagesField();

        var top = page.AddTable(); top.AddColumn("10cm"); top.AddColumn("3cm"); top.AddColumn("4cm"); var r = top.AddRow(); var left = r.Cells[0];
        var title = left.AddParagraph(heading); title.Format.Font.Size = 20; title.Format.Font.Bold = true; title.Format.SpaceAfter = "4mm";
        left.AddParagraph().AddFormattedText(c.Name, TextFormat.Bold); Lines(left.Elements, c.Address); if (!string.IsNullOrEmpty(c.TaxNumber)) left.AddParagraph($"GST number {c.TaxNumber}");
        foreach (var (label, value) in facts)
        {
            if (string.IsNullOrEmpty(value)) continue;
            var a = r.Cells[1].AddParagraph(label); a.Format.Font.Color = Colors.DimGray; a.Format.SpaceAfter = "1mm"; var b = r.Cells[2].AddParagraph(value); b.Format.Alignment = ParagraphAlignment.Right; b.Format.SpaceAfter = "1mm";
        }
        var who = page.AddParagraph(toLabel); who.Format.SpaceBefore = "8mm"; who.Format.Font.Color = Colors.DimGray; who.Format.Font.Size = 9;
        page.AddParagraph().AddFormattedText(to.Name, TextFormat.Bold); Lines(page.Elements, to.Address);
        return (doc, page);
    }

    /// <summary>A table with headings that repeat on each page. Columns from <paramref name="right"/> on hold numbers, so line up on the right.</summary>
    internal static Table Grid(Section page, (string Heading, string Width)[] columns, int right)
    {
        var t = page.AddTable(); t.TopPadding = t.BottomPadding = "1.2mm"; foreach (var col in columns) t.AddColumn(col.Width);
        var head = t.AddRow(); head.HeadingFormat = true; head.Format.Font.Bold = true; head.Borders.Bottom.Width = 0.75;
        for (var i = 0; i < columns.Length; i++) { head.Cells[i].AddParagraph(columns[i].Heading); if (i >= right) head.Cells[i].Format.Alignment = ParagraphAlignment.Right; }
        return t;
    }

    internal static Row Row(Table t, int right)
    {
        var row = t.AddRow(); row.Borders.Bottom.Width = 0.25; row.Borders.Bottom.Color = Colors.LightGray;
        for (var i = right; i < t.Columns.Count; i++) row.Cells[i].Format.Alignment = ParagraphAlignment.Right;
        return row;
    }

    /// <summary>Totals under a table, kept together on one page: label, amount, and whether it stands out.</summary>
    internal static void Totals(Table t, List<(string Label, string Value, bool Strong)> sums)
    {
        var last = t.Columns.Count - 1;
        for (var i = 0; i < sums.Count; i++)
        {
            var row = t.AddRow(); row.KeepWith = sums.Count - 1 - i; row.Cells[last - 2].MergeRight = 1; row.Cells[last - 2].AddParagraph(sums[i].Label); row.Cells[last].AddParagraph(sums[i].Value); row.Format.Font.Bold = sums[i].Strong;
            row.Cells[last - 2].Format.Alignment = row.Cells[last].Format.Alignment = ParagraphAlignment.Right;
        }
    }

    internal static byte[] Finish(MigraDoc.DocumentObjectModel.Document doc)
    {
        var renderer = new PdfDocumentRenderer { Document = doc }; renderer.RenderDocument();
        using var ms = new MemoryStream(); renderer.PdfDocument.Save(ms, false); return ms.ToArray();
    }

    internal static void Lines(DocumentElements to, string? text) { foreach (var line in (text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) to.AddParagraph(line); }
}
