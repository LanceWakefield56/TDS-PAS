using System.IO.Compression;
using System.Text;
using System.Xml;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Quality;

/// <summary>
/// Recognises the files policies come in and reads the words out of Word, Excel and PowerPoint files (0.92.0, ADR 0109).
/// Pure functions: the type is found from the contents, never from the file name. Files with macros are refused.
/// </summary>
public static class OfficeFile
{
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string Pptx = "application/vnd.openxmlformats-officedocument.presentationml.presentation";
    /// <summary>Most text kept for searching (characters); also stops a "zip bomb" filling the memory.</summary>
    public const int MaxText = 1_000_000;
    private const int MaxEntries = 5000;

    /// <summary>File type, or the reason the file can't be used. PDF, JPEG, PNG and macro-free Word, Excel and PowerPoint files are accepted.</summary>
    public static (string? Type, string? Problem) Detect(byte[] bytes)
    {
        const string no = "Use a PDF, Word (.docx), Excel (.xlsx), PowerPoint (.pptx), JPEG or PNG file. Save older Word or Excel files in the new format first.";
        if (DocumentService.DetectType(bytes) is { } t) return t == "image/tiff" ? (null, no) : (t, null);
        if (bytes.Length < 4 || bytes[0] != 0x50 || bytes[1] != 0x4B || bytes[2] != 3 || bytes[3] != 4) return (null, no);
        try
        {
            using var zip = new ZipArchive(new MemoryStream(bytes, false), ZipArchiveMode.Read);
            if (zip.Entries.Count > MaxEntries || zip.GetEntry("[Content_Types].xml") is null) return (null, no);
            if (zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))) return (null, "This file contains macros. Save it without macros, or as a PDF.");
            if (zip.GetEntry("word/document.xml") is not null) return (Docx, null);
            if (zip.GetEntry("xl/workbook.xml") is not null) return (Xlsx, null);
            if (zip.GetEntry("ppt/presentation.xml") is not null) return (Pptx, null);
        }
        catch (InvalidDataException) { return (null, "The file is damaged and could not be read."); }
        return (null, no);
    }

    public static bool IsOffice(string contentType) => contentType is Docx or Xlsx or Pptx;

    /// <summary>File ending that matches the real type, so a renamed file is stored with the right one.</summary>
    public static string Extension(string contentType) => contentType switch
    {
        "application/pdf" => ".pdf",
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        Docx => ".docx",
        Xlsx => ".xlsx",
        Pptx => ".pptx",
        _ => "",
    };

    /// <summary>The words of an Office file (body, headers and footers, shared cell text, slides), or null when there are none.</summary>
    public static string? Text(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes, false), ZipArchiveMode.Read);
        var sb = new StringBuilder();
        foreach (var e in zip.Entries.Where(e => Wanted(e.FullName)).OrderBy(e => e.FullName, StringComparer.Ordinal))
        {
            using var stream = e.Open();
            var inText = false;
            // No DTDs and a cap on characters read: the file comes from outside.
            using var x = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 40_000_000 });
            while (sb.Length < MaxText && x.Read())
            {
                // Paragraph, cell or line ends become a space so words don't run together; runs inside a word stay joined.
                if (x.NodeType == XmlNodeType.EndElement && x.LocalName is "p" or "si" or "tc") sb.Append(' ');
                else if (x.NodeType == XmlNodeType.Element && x.LocalName is "tab" or "br") sb.Append(' ');
                else if (inText && x.NodeType is XmlNodeType.Text or XmlNodeType.CDATA) sb.Append(x.Value);
                if (x.NodeType == XmlNodeType.Element && !x.IsEmptyElement) inText = x.LocalName == "t";
                else if (x.NodeType == XmlNodeType.EndElement) inText = false;
            }
        }
        var text = sb.ToString().Trim();
        return text.Length == 0 ? null : text.Length <= MaxText ? text : text[..MaxText];
    }

    private static bool Wanted(string n) => n is "word/document.xml" or "xl/sharedStrings.xml"
        || (n.StartsWith("word/header", StringComparison.Ordinal) || n.StartsWith("word/footer", StringComparison.Ordinal) || n.StartsWith("ppt/slides/slide", StringComparison.Ordinal)) && n.EndsWith(".xml", StringComparison.Ordinal);
}
