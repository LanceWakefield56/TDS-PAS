using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BrightPAS.Modules.Messaging;

/// <summary>
/// 0.51.0 (ADR 0068): rows and columns – CSV/TXT (comma, tab, pipe or semicolon, found from the header line) and Excel sheets (held as
/// CSV text once read). Paths: <c>row[*].Column name</c> (header text, any case) or <c>row[2].#3</c> (third column); <c>row[*]</c> counts
/// rows. Setting a row or column that does not exist yet adds it.
/// </summary>
public sealed class TableDoc : IMessageDoc
{
    public MessageFormat Format { get; }
    public char Delimiter { get; }
    public List<string> Header { get; }
    public List<List<string>> Rows { get; }

    private TableDoc(MessageFormat format, char delimiter, List<string> header, List<List<string>> rows) { Format = format; Delimiter = delimiter; Header = header; Rows = rows; }

    public static char Detect(string firstLine)
    {
        char[] candidates = [',', '\t', '|', ';'];
        return candidates.OrderByDescending(c => firstLine.Count(x => x == c)).First() is var best && firstLine.Contains(best) ? best : ',';
    }

    public static TableDoc Parse(string text, MessageFormat format = MessageFormat.Csv)
    {
        text = text.TrimStart('﻿');
        var firstLine = text.Split('\n', 2)[0];
        var d = Detect(firstLine);
        var records = ReadCsv(text, d);
        var header = records.Count > 0 ? records[0].Select(h => h.Trim()).ToList() : [];
        var rows = records.Skip(1).Where(r => r.Any(c => c.Length > 0)).ToList();
        return new TableDoc(format, d, header, rows);
    }

    public static TableDoc Create(MessageFormat format, IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows) =>
        new(format, ',', header.ToList(), rows.Select(r => r.ToList()).ToList());

    /// <summary>RFC 4180 reader: quoted fields, doubled quotes, line breaks inside quotes.</summary>
    public static List<List<string>> ReadCsv(string text, char d)
    {
        var result = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else field.Append(c);
            }
            else if (c == '"' && field.Length == 0) quoted = true;
            else if (c == d) { row.Add(field.ToString()); field.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n') { row.Add(field.ToString()); field.Clear(); result.Add(row); row = []; }
            else field.Append(c);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); result.Add(row); }
        return result;
    }

    private static readonly Regex PathRx = new(@"^row\[(\*|\d+)\]\.(#\d+|.+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

    private (int Row, int Col)? Locate(string path, int occurrence, bool create)
    {
        var m = PathRx.Match(path.Trim());
        if (!m.Success) return null;
        var row = m.Groups[1].Value == "*" ? occurrence : int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        if (row < 1) return null;
        var colText = m.Groups[2].Value;
        int col;
        if (colText.StartsWith('#')) col = int.Parse(colText[1..], CultureInfo.InvariantCulture) - 1;
        else
        {
            col = Header.FindIndex(h => string.Equals(h, colText, StringComparison.OrdinalIgnoreCase));
            if (col < 0 && create) { Header.Add(colText); col = Header.Count - 1; }
        }
        if (col < 0) return null;
        return (row - 1, col);
    }

    public string Get(string path, int occurrence = 1)
    {
        var at = Locate(path, occurrence, false);
        if (at is not { } a || a.Row >= Rows.Count) return "";
        var r = Rows[a.Row];
        return a.Col < r.Count ? r[a.Col] : "";
    }

    public void Set(string path, string value, int occurrence = 1)
    {
        var at = Locate(path, occurrence, true) ?? throw new MappingException($"\"{path}\" is not a table path – use row[*].Column or row[1].#2.");
        while (Rows.Count <= at.Row) Rows.Add([]);
        var r = Rows[at.Row];
        while (r.Count <= at.Col) r.Add("");
        r[at.Col] = value;
    }

    public int Count(string path) => path.Trim().StartsWith("row[", StringComparison.OrdinalIgnoreCase) ? Rows.Count : 0;

    public string Render()
    {
        string Q(string s) => s.IndexOfAny([Delimiter, '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s;
        var sb = new StringBuilder();
        sb.Append(string.Join(Delimiter, Header.Select(Q))).Append("\r\n");
        foreach (var r in Rows)
        {
            var cells = Enumerable.Range(0, Math.Max(Header.Count, r.Count)).Select(i => i < r.Count ? r[i] : "");
            sb.Append(string.Join(Delimiter, cells.Select(Q))).Append("\r\n");
        }
        return sb.ToString();
    }

    public IReadOnlyList<DocNode> Tree() =>
        Rows.Take(50).Select((r, i) => new DocNode($"row[{i + 1}]", $"Row {i + 1}", null,
            Header.Select((h, c) => new DocNode($"row[{i + 1}].{(h.Length > 0 ? h : "#" + (c + 1))}", h.Length > 0 ? h : $"Column {c + 1}", c < r.Count ? r[c] : "", [])).ToList())).ToList();

    public IReadOnlyList<string> Problems()
    {
        var errors = new List<string>();
        if (Header.Count == 0 || Header.All(h => h.Length == 0)) errors.Add("The first line must hold the column names.");
        var dupes = Header.Where(h => h.Length > 0).GroupBy(h => h, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (dupes.Count > 0) errors.Add($"Column names appear twice: {string.Join(", ", dupes)}.");
        var wide = Rows.Select((r, i) => (r, i)).Where(x => x.r.Count > Header.Count).Take(3).ToList();
        foreach (var (r, i) in wide) errors.Add($"Row {i + 1} has {r.Count} values but there are {Header.Count} columns (a missing quote or extra separator?).");
        return errors;
    }
}

/// <summary>
/// 0.51.0 (ADR 0068): Excel (.xlsx), Word (.docx) and PDF files in and out of the messaging engine. Files are turned into text when they
/// arrive (Excel → CSV of the first sheet, Word → its text with table cells separated by tabs, PDF → its text layer) and back into a
/// file when sent. Only the .NET zip and XML classes are used – no Office needed on the server. PDF reading and writing are supplied by
/// the web application (PDFsharp/MigraDoc).
/// </summary>
public static class OfficeDocs
{
    public static Func<byte[], string?>? PdfToText { get; set; }
    public static Func<string, byte[]>? TextToPdf { get; set; }
    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace PR = "http://schemas.openxmlformats.org/package/2006/relationships";
    public const long MaxUnzippedBytes = 100L * 1024 * 1024;

    public static bool IsBinary(MessageFormat f) => f is MessageFormat.Xlsx or MessageFormat.Docx or MessageFormat.Pdf;

    public static string ToText(MessageFormat format, byte[] bytes) => format switch
    {
        MessageFormat.Xlsx => XlsxToCsv(bytes),
        MessageFormat.Docx => DocxToText(bytes),
        MessageFormat.Pdf => (PdfToText ?? throw new MappingException("PDF reading is not available here."))(bytes) ?? throw new MappingException("The PDF has no text layer (scanned pages need the document reader with OCR)."),
        _ => Encoding.UTF8.GetString(bytes).TrimStart('﻿'),
    };

    public static byte[] ToBytes(MessageFormat format, string text) => format switch
    {
        MessageFormat.Xlsx => CsvToXlsx(text),
        MessageFormat.Docx => TextToDocx(text),
        MessageFormat.Pdf => (TextToPdf ?? throw new MappingException("PDF writing is not available here."))(text),
        _ => new UTF8Encoding(false).GetBytes(text),
    };

    private static XDocument Load(ZipArchive zip, string path)
    {
        var e = zip.GetEntry(path) ?? throw new MappingException($"The file is not a valid Office document ({path} missing).");
        if (e.Length > MaxUnzippedBytes) throw new MappingException("The file is too large once unpacked.");
        using var s = e.Open();
        return XDocument.Load(s, LoadOptions.None);
    }

    private static ZipArchive Open(byte[] bytes)
    {
        try { return new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read); }
        catch (InvalidDataException) { throw new MappingException("The file is not a valid Office document (not a zip package)."); }
    }

    // ------------------------------------------------------------------ Excel
    public static string XlsxToCsv(byte[] bytes)
    {
        using var zip = Open(bytes);
        var wb = Load(zip, "xl/workbook.xml");
        var firstSheet = wb.Descendants(S + "sheet").FirstOrDefault() ?? throw new MappingException("The workbook has no sheets.");
        var relId = (string?)firstSheet.Attribute(R + "id");
        var rels = Load(zip, "xl/_rels/workbook.xml.rels");
        var target = rels.Descendants(PR + "Relationship").FirstOrDefault(x => (string?)x.Attribute("Id") == relId)?.Attribute("Target")?.Value ?? "worksheets/sheet1.xml";
        var sheetPath = target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
        var shared = zip.GetEntry("xl/sharedStrings.xml") is null ? [] : Load(zip, "xl/sharedStrings.xml").Descendants(S + "si").Select(si => string.Concat(si.Descendants(S + "t").Select(t => t.Value))).ToList();
        var dateStyles = DateStyles(zip);
        var sheet = Load(zip, sheetPath);
        var rows = new SortedDictionary<int, SortedDictionary<int, string>>();
        foreach (var row in sheet.Descendants(S + "row"))
            foreach (var c in row.Elements(S + "c"))
            {
                var (col, r) = CellRef((string?)c.Attribute("r") ?? "A1");
                var t = (string?)c.Attribute("t");
                var v = c.Element(S + "v")?.Value ?? "";
                var value = t switch
                {
                    "s" => int.TryParse(v, CultureInfo.InvariantCulture, out var si) && si < shared.Count ? shared[si] : "",
                    "inlineStr" => string.Concat(c.Descendants(S + "t").Select(x => x.Value)),
                    "b" => v == "1" ? "TRUE" : "FALSE",
                    _ when int.TryParse((string?)c.Attribute("s"), CultureInfo.InvariantCulture, out var style) && dateStyles.Contains(style)
                           && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var oa) => FromOaDate(oa),
                    _ => v,
                };
                if (!rows.TryGetValue(r, out var cells)) rows[r] = cells = [];
                cells[col] = value;
            }
        var width = rows.Count == 0 ? 0 : rows.Values.Max(x => x.Keys.Max()) + 1;
        var doc = TableDoc.Create(MessageFormat.Xlsx,
            rows.Count == 0 ? [] : Enumerable.Range(0, width).Select(i => rows.First().Value.GetValueOrDefault(i, "")),
            rows.Skip(1).Select(kv => Enumerable.Range(0, width).Select(i => kv.Value.GetValueOrDefault(i, ""))));
        return doc.Render();
    }

    private static string FromOaDate(double oa)
    {
        var d = DateTime.FromOADate(oa);
        return d.TimeOfDay == TimeSpan.Zero ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private static HashSet<int> DateStyles(ZipArchive zip)
    {
        var result = new HashSet<int>();
        if (zip.GetEntry("xl/styles.xml") is null) return result;
        var st = Load(zip, "xl/styles.xml");
        var custom = st.Descendants(S + "numFmt").ToDictionary(n => (int?)n.Attribute("numFmtId") ?? -1, n => ((string?)n.Attribute("formatCode") ?? "").ToLowerInvariant());
        var xfs = st.Descendants(S + "cellXfs").FirstOrDefault()?.Elements(S + "xf").ToList() ?? [];
        for (var i = 0; i < xfs.Count; i++)
        {
            var id = (int?)xfs[i].Attribute("numFmtId") ?? 0;
            var isDate = id is (>= 14 and <= 22) or (>= 45 and <= 47)
                || (custom.TryGetValue(id, out var code) && Regex.Replace(code, "\"[^\"]*\"|\\[[^\\]]*\\]", "", RegexOptions.None, TimeSpan.FromSeconds(1)) is var bare && (bare.Contains('y') || (bare.Contains('d') && bare.Contains('m'))));
            if (isDate) result.Add(i);
        }
        return result;
    }

    private static (int Col, int Row) CellRef(string r)
    {
        var col = 0; var i = 0;
        while (i < r.Length && char.IsAsciiLetter(r[i])) { col = (col * 26) + (char.ToUpperInvariant(r[i]) - 'A' + 1); i++; }
        return (col - 1, int.TryParse(r[i..], CultureInfo.InvariantCulture, out var row) ? row : 1);
    }

    private static string ColName(int c) { var s = ""; c++; while (c > 0) { var m = (c - 1) % 26; s = (char)('A' + m) + s; c = (c - 1) / 26; } return s; }

    public static byte[] CsvToXlsx(string csv)
    {
        var t = TableDoc.Parse(csv, MessageFormat.Xlsx);
        var all = new List<List<string>> { t.Header };
        all.AddRange(t.Rows);
        var sheet = new XElement(S + "worksheet", new XElement(S + "sheetData",
            all.Select((row, r) => new XElement(S + "row", new XAttribute("r", r + 1),
                row.Select((v, c) => double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out _) && r > 0 && v.Length < 16 && !v.StartsWith('0')
                    ? new XElement(S + "c", new XAttribute("r", ColName(c) + (r + 1)), new XElement(S + "v", v))
                    : new XElement(S + "c", new XAttribute("r", ColName(c) + (r + 1)), new XAttribute("t", "inlineStr"), new XElement(S + "is", new XElement(S + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), v))))))));
        return Package(new()
        {
            ["[Content_Types].xml"] = new XDocument(new XElement((XNamespace)"http://schemas.openxmlformats.org/package/2006/content-types" + "Types",
                Default("rels", "application/vnd.openxmlformats-package.relationships+xml"), Default("xml", "application/xml"),
                Override("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
                Override("/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"))),
            ["_rels/.rels"] = Rels(("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml")),
            ["xl/workbook.xml"] = new XDocument(new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", R.NamespaceName),
                new XElement(S + "sheets", new XElement(S + "sheet", new XAttribute("name", "Sheet1"), new XAttribute("sheetId", 1), new XAttribute(R + "id", "rId1"))))),
            ["xl/_rels/workbook.xml.rels"] = Rels(("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml")),
            ["xl/worksheets/sheet1.xml"] = new XDocument(sheet),
        });
    }

    // ------------------------------------------------------------------ Word
    public static string DocxToText(byte[] bytes)
    {
        using var zip = Open(bytes);
        var doc = Load(zip, "word/document.xml");
        var body = doc.Root?.Element(W + "body") ?? throw new MappingException("The Word document has no body.");
        var sb = new StringBuilder();
        foreach (var block in body.Elements())
        {
            if (block.Name == W + "p") sb.Append(Para(block)).Append('\n');
            else if (block.Name == W + "tbl")
                foreach (var tr in block.Elements(W + "tr"))
                    sb.Append(string.Join('\t', tr.Elements(W + "tc").Select(tc => string.Join(' ', tc.Elements(W + "p").Select(Para))))).Append('\n');
        }
        return sb.ToString().TrimEnd('\n') + "\n";
    }

    private static string Para(XElement p) => string.Concat(p.Descendants().Select(e => e.Name == W + "t" ? e.Value : e.Name == W + "tab" ? "\t" : e.Name == W + "br" ? "\n" : ""));

    public static byte[] TextToDocx(string text)
    {
        var body = new XElement(W + "body", text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Select(line =>
            new XElement(W + "p", new XElement(W + "r", new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), line)))));
        return Package(new()
        {
            ["[Content_Types].xml"] = new XDocument(new XElement((XNamespace)"http://schemas.openxmlformats.org/package/2006/content-types" + "Types",
                Default("rels", "application/vnd.openxmlformats-package.relationships+xml"), Default("xml", "application/xml"),
                Override("/word/document.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"))),
            ["_rels/.rels"] = Rels(("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "word/document.xml")),
            ["word/document.xml"] = new XDocument(new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W.NamespaceName), body)),
        });
    }

    // ------------------------------------------------------------------ packaging
    private static XElement Default(string ext, string type) => new((XNamespace)"http://schemas.openxmlformats.org/package/2006/content-types" + "Default", new XAttribute("Extension", ext), new XAttribute("ContentType", type));
    private static XElement Override(string part, string type) => new((XNamespace)"http://schemas.openxmlformats.org/package/2006/content-types" + "Override", new XAttribute("PartName", part), new XAttribute("ContentType", type));
    private static XDocument Rels(params (string Id, string Type, string Target)[] rels) =>
        new(new XElement(PR + "Relationships", rels.Select(r => new XElement(PR + "Relationship", new XAttribute("Id", r.Id), new XAttribute("Type", r.Type), new XAttribute("Target", r.Target)))));

    private static byte[] Package(Dictionary<string, XDocument> parts)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (name, xml) in parts)
            {
                var e = zip.CreateEntry(name, CompressionLevel.Optimal);
                e.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
                using var s = e.Open();
                xml.Save(s, SaveOptions.DisableFormatting);
            }
        return ms.ToArray();
    }
}
