using ICSharpCode.SharpZipLib.Zip;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf.Security;

namespace BrightPas.Accounting;

/// <summary>A file about to be downloaded.</summary>
public sealed record DownloadFile(string Name, string Type, byte[] Data);
/// <summary>What the host application says about downloads: whether a password is required, and how long it has to be.</summary>
public sealed record ExportRules(bool Required, int MinLength);
/// <summary>Body of a request for a file. An empty password means no protection, where that is allowed.</summary>
public sealed record ExportInput(string? Password);
/// <summary>A CSV made on screen, sent back to be protected.</summary>
public sealed record ExportTextInput(string Name, string Text, string? Password);

/// <summary>Protects downloads with a password: a PDF stays a PDF that asks for it, and anything else goes in an encrypted zip. Both use AES-256.</summary>
public static class FileExport
{
    /// <summary>The key in HttpContext.Items that says a file is going out, and whether it has a password. For the host's audit trail.</summary>
    public const string DownloadItem = "BrightPas.Accounting.Download";

    /// <summary>The file as it should be downloaded. The password is not kept anywhere, so a forgotten one can't be recovered.</summary>
    public static DownloadFile Protect(DownloadFile f, string? password, ExportRules rules)
    {
        if (string.IsNullOrEmpty(password)) return rules.Required ? throw new UserError("Downloads have to have a password here. Enter one to protect the file.") : f;
        if (password.Length < rules.MinLength || password.Length > 128 || password.Distinct().Count() < 4) throw new UserError($"Use a password of {rules.MinLength} to 128 characters that isn't the same few repeated.");
        return f.Type == "application/pdf" ? f with { Data = Pdf(f.Data, password) } : new(Path.ChangeExtension(f.Name, ".zip"), "application/zip", Zip(f, password));
    }

    private static byte[] Pdf(byte[] data, string password)
    {
        using var doc = PdfReader.Open(new MemoryStream(data), PdfDocumentOpenMode.Modify); doc.SecuritySettings.UserPassword = password; doc.SecuritySettings.OwnerPassword = password; doc.SecurityHandler.SetEncryption(PdfDefaultEncryption.V5);
        using var ms = new MemoryStream(); doc.Save(ms, false); return ms.ToArray();
    }

    private static byte[] Zip(DownloadFile f, string password)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipOutputStream(ms) { IsStreamOwner = false, Password = password })
        { zip.PutNextEntry(new ZipEntry(ZipEntry.CleanName(f.Name)) { AESKeySize = 256, IsUnicodeText = true }); zip.Write(f.Data); zip.CloseEntry(); }
        return ms.ToArray();
    }
}
