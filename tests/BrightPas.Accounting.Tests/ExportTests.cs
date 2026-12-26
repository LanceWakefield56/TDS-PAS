using System.Text;
using ICSharpCode.SharpZipLib.Zip;
using PdfSharp.Pdf.IO;

namespace BrightPas.Accounting.Tests;

public class ExportTests
{
    private const string Password = "kowhai-tree-42";
    private static readonly DownloadFile Text = new("journal.csv", "text/csv", "a,b"u8.ToArray());

    [Fact]
    public void A_file_with_a_password_only_opens_with_it()
    {
        var f = FileExport.Protect(Text, Password, new(false, 10)); Assert.Equal(("journal.zip", "application/zip"), (f.Name, f.Type));
        using var zip = new ZipFile(new MemoryStream(f.Data)) { Password = Password }; var entry = zip[0]; Assert.Equal((256, true, "journal.csv"), (entry.AESKeySize, entry.IsCrypted, entry.Name)); using var r = new StreamReader(zip.GetInputStream(entry)); Assert.Equal("a,b", r.ReadToEnd());
        using var wrong = new ZipFile(new MemoryStream(f.Data)) { Password = "something else" }; Assert.ThrowsAny<Exception>(() => wrong.GetInputStream(0).ReadByte());
    }

    [Fact]
    public async Task A_pdf_stays_a_pdf_and_asks_for_the_password()
    {
        await using var t = await TestBooks.NewAsync(); var (name, data) = await t.Mail.PdfAsync(await t.Doc(DocType.Invoice, 5m, new(2026, 5, 1))); var f = FileExport.Protect(new(name, "application/pdf", data), Password, new(true, 10)); Assert.Equal(name, f.Name);
        Assert.ThrowsAny<Exception>(() => PdfReader.Open(new MemoryStream(f.Data), PdfDocumentOpenMode.Import)); using var open = PdfReader.Open(new MemoryStream(f.Data), Password, PdfDocumentOpenMode.Import); Assert.Equal(1, open.PageCount);
    }

    [Fact]
    public void The_hosts_rules_are_kept()
    {
        Assert.Same(Text, FileExport.Protect(Text, null, new(false, 10))); Assert.Throws<UserError>(() => FileExport.Protect(Text, "", new(true, 10))); foreach (var bad in new[] { "short1", "aaaaaaaaaaaa", new string('x', 60) + new string('y', 70) }) Assert.Throws<UserError>(() => FileExport.Protect(Text, bad, new(false, 10)));
    }
}
