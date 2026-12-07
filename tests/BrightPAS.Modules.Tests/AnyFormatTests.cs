using BrightPAS.Modules.Messaging;

namespace BrightPAS.Modules.Tests;

/// <summary>0.51.0 (ADR 0068): CSV/delimited text, Excel, Word and PDF through the messaging engine.</summary>
public class AnyFormatTests
{
    private static MappingRule R(int seq, string target, string? source, RuleFunction f = RuleFunction.Copy, string? arg = null) =>
        new() { Sequence = seq, Target = target, Source = source, Function = f, Argument = arg };

    [Theory]
    [InlineData("a,b,c", ',')]
    [InlineData("a\tb\tc", '\t')]
    [InlineData("a|b|c", '|')]
    [InlineData("a;b;c", ';')]
    [InlineData("single", ',')]
    public void The_separator_is_found_from_the_header(string header, char expected) => Assert.Equal(expected, TableDoc.Detect(header));

    [Fact]
    public void Csv_reads_quotes_and_line_breaks_and_writes_back()
    {
        var doc = TableDoc.Parse("﻿NHI,Name,Note\r\nZZZ0016,\"Test, Aroha\",\"Line one\nline \"\"two\"\"\"\r\nZZZ0024,Sample,\r\n");
        Assert.Equal(2, doc.Count("row[*]"));
        Assert.Equal("Test, Aroha", doc.Get("row[*].name", 1));
        Assert.Equal("Line one\nline \"two\"", doc.Get("row[1].Note"));
        Assert.Equal("ZZZ0024", doc.Get("row[2].#1"));
        doc.Set("row[3].NHI", "ZZZ0032");
        doc.Set("row[1].Ward", "Day stay");
        var again = TableDoc.Parse(doc.Render());
        Assert.Equal(3, again.Rows.Count);
        Assert.Equal("Day stay", again.Get("row[1].Ward"));
        Assert.Equal("Test, Aroha", again.Get("row[1].Name"));
        Assert.Empty(MessageDocs.Validate(MessageFormat.Csv, doc.Render()));
        Assert.Contains(MessageDocs.Validate(MessageFormat.Csv, "A,A\r\n1,2,3\r\n"), e => e.Contains("twice", StringComparison.Ordinal));
        Assert.Null(MappingEngine.PathProblem(MessageFormat.Csv, "row[*].Surname"));
        Assert.NotNull(MappingEngine.PathProblem(MessageFormat.Csv, "PID-5"));
    }

    [Fact]
    public void A_spreadsheet_of_results_maps_to_hl7_one_obx_per_row()
    {
        var csv = "NHI,Surname,Test,Result\r\nZZZ0016,Test,HbA1c,48\r\nZZZ0016,Test,Glucose,6.1\r\n";
        var rules = new[]
        {
            R(1, "PID-3.1", "row[1].NHI"),
            R(2, "PID-5.1", "row[1].Surname", RuleFunction.Upper),
            R(3, "OBX[*]-3.1", "row[*].Test"),
            R(4, "OBX[*]-5", "row[*].Result"),
        };
        var res = MappingEngine.Run(MessageFormat.Csv, MessageFormat.Hl7v2, csv, StartFrom.Template, "MSH|^~\\&|BrightPAS|TDS|||||ORU^R01|1|P|2.4\rPID|1\r", [], rules, new Dictionary<Guid, Translation>());
        Assert.True(res.Errors.Count == 0, string.Join(" ", res.Errors));
        var hl7 = Hl7Doc.Parse(res.Output!);
        Assert.Equal("TEST", hl7.Get("PID-5.1"));
        Assert.Equal(2, hl7.Count("OBX[*]"));
        Assert.Equal("6.1", hl7.Get("OBX[*]-5", 2));
    }

    [Fact]
    public void Json_maps_to_a_csv_file()
    {
        var json = "{\"results\":[{\"nhi\":\"ZZZ0016\",\"value\":\"48\"},{\"nhi\":\"ZZZ0024\",\"value\":\"52\"}]}";
        var res = MappingEngine.Run(MessageFormat.Json, MessageFormat.Csv, json, StartFrom.Template, "NHI,Value\r\n", [],
            [R(1, "row[*].NHI", "results[*].nhi"), R(2, "row[*].Value", "results[*].value")], new Dictionary<Guid, Translation>());
        Assert.True(res.Errors.Count == 0, string.Join(" ", res.Errors));
        Assert.Equal("NHI,Value\r\nZZZ0016,48\r\nZZZ0024,52\r\n", res.Output);
    }

    [Fact]
    public void Excel_files_go_in_and_out_without_office()
    {
        var csv = "NHI,Name,Born,Count\r\nZZZ0016,\"Test, Aroha\",1980-05-17,0042\r\nZZZ0024,Sample,1975-02-03,7\r\n";
        var xlsx = OfficeDocs.ToBytes(MessageFormat.Xlsx, csv);
        Assert.Equal((byte)'P', xlsx[0]); // a zip package
        var back = OfficeDocs.ToText(MessageFormat.Xlsx, xlsx);
        Assert.Equal(csv, back);
        Assert.Throws<MappingException>(() => OfficeDocs.ToText(MessageFormat.Xlsx, "not a zip"u8.ToArray()));
    }

    [Fact]
    public void Excel_dates_are_read_as_dates()
    {
        // A sheet as Excel saves it: shared strings, a numeric date with a date style (numFmtId 14).
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            void Put(string n, string x) { using var w = new StreamWriter(zip.CreateEntry(n).Open()); w.Write(x); }
            const string s = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            Put("xl/workbook.xml", $"<workbook xmlns=\"{s}\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Results\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Put("xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            Put("xl/sharedStrings.xml", $"<sst xmlns=\"{s}\"><si><t>NHI</t></si><si><t>Seen</t></si><si><t>ZZZ0016</t></si></sst>");
            Put("xl/styles.xml", $"<styleSheet xmlns=\"{s}\"><cellXfs count=\"2\"><xf numFmtId=\"0\"/><xf numFmtId=\"14\"/></cellXfs></styleSheet>");
            Put("xl/worksheets/sheet1.xml", $"<worksheet xmlns=\"{s}\"><sheetData><row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\" t=\"s\"><v>1</v></c></row><row r=\"2\"><c r=\"A2\" t=\"s\"><v>2</v></c><c r=\"B2\" s=\"1\"><v>46363</v></c></row></sheetData></worksheet>");
        }
        var text = OfficeDocs.ToText(MessageFormat.Xlsx, ms.ToArray());
        var doc = TableDoc.Parse(text);
        Assert.Equal("ZZZ0016", doc.Get("row[1].NHI"));
        Assert.Equal("2026-12-07", doc.Get("row[1].Seen"));
    }

    [Fact]
    public void Word_files_go_in_and_out_as_text()
    {
        var docx = OfficeDocs.ToBytes(MessageFormat.Docx, "Referral\nPatient: Aroha Test\n");
        var text = OfficeDocs.ToText(MessageFormat.Docx, docx);
        Assert.Contains("Patient: Aroha Test", text, StringComparison.Ordinal);
        Assert.StartsWith("Referral\n", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_zip_bomb_is_refused()
    {
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            using var w = zip.CreateEntry("word/document.xml", System.IO.Compression.CompressionLevel.SmallestSize).Open();
            var chunk = new byte[1024 * 1024];
            for (var i = 0; i < 101; i++) w.Write(chunk);
        }
        Assert.Throws<MappingException>(() => OfficeDocs.ToText(MessageFormat.Docx, ms.ToArray()));
    }
}
