using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Modules.Engagement;
using BrightPAS.Modules.Patients;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace BrightPAS.Web.Pdf;

/// <summary>
/// 0.81.0 (ADR 0098) patient engagement PDFs: the signed copy of a document (original pages + a signing certificate page),
/// the medical certificate, and the third-party record release pack (chosen pages only, withheld pages left out, cover letter).
/// </summary>
public static class EngagementPdf
{
    private static CultureInfo Nz => Regional.Culture;

    /// <summary>Imports pages of a PDF; returns false when the file cannot be read (e.g. password protected).</summary>
    private static bool TryAppend(PdfDocument target, byte[] pdf, ISet<int>? skip, out int added, out int total)
    {
        added = 0; total = 0;
        try
        {
            using var ms = new MemoryStream(pdf);
            using var src = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
            total = src.PageCount;
            for (var i = 0; i < src.PageCount; i++)
            {
                if (skip?.Contains(i + 1) == true) continue;
                target.AddPage(src.Pages[i]);
                added++;
            }
            return true;
        }
        catch (Exception ex) when (ex is PdfReaderException or InvalidOperationException or NotSupportedException or IOException)
        {
            return false;
        }
    }

    private static PdfDocument RenderToPdf(Document d)
    {
        var r = new PdfDocumentRenderer { Document = d };
        r.RenderDocument();
        return r.PdfDocument;
    }

    private static byte[] Save(PdfDocument pdf, string? password)
    {
        if (!string.IsNullOrEmpty(password)) PdfReports.Protect(pdf, password);
        using var ms = new MemoryStream();
        pdf.Save(ms, false);
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ e-signature
    /// <summary>The original document's pages followed by a signing certificate: who signed, how, when, and the SHA-256 of the original.</summary>
    public static byte[]? SignedCopy(byte[] original, SignRequest r, IReadOnlyList<Signer> signers, string patientName, string org)
    {
        var outDoc = new PdfDocument();
        outDoc.Info.Title = r.Title + " (signed)";
        if (!TryAppend(outDoc, original, null, out _, out _)) return null;
        var d = PdfReports.NewDocument($"Signing certificate {r.Number}");
        var sec = d.LastSection;
        sec.AddParagraph("Signing certificate", StyleNames.Heading1);
        sec.AddParagraph($"{org} · {r.Number}");
        sec.AddParagraph($"Document: {r.Title}");
        sec.AddParagraph($"Patient: {patientName}");
        sec.AddParagraph($"Sent for signing {r.CreatedAt.ToNz().ToString("d MMM yyyy HH:mm", Nz)} by {r.CreatedBy}");
        var h = sec.AddParagraph($"Original document SHA-256: {r.DocumentSha256}"); h.Format.Font.Size = 8;
        foreach (var s in signers)
        {
            sec.AddParagraph($"{s.Role}: {s.Name}", StyleNames.Heading2);
            sec.AddParagraph($"Signed {s.SignedAt?.ToNz().ToString("d MMM yyyy HH:mm:ss", Nz)} · {(s.Via == SignVia.InPerson ? "in person" : "from a secure link (date of birth checked)")}" +
                (s.RecordedBy is { } by ? $" · with {by}" : "") + (s.Workstation is { } w ? $" · from {w}" : ""));
            sec.AddParagraph($"Typed name: {s.TypedName}");
            if (s.SignaturePng is { Length: > 0 } png)
            {
                var img = sec.AddParagraph().AddImage("base64:" + Convert.ToBase64String(png));
                img.Height = Unit.FromCentimeter(2); img.LockAspectRatio = true;
            }
            var sh = sec.AddParagraph($"Signature SHA-256: {s.SignatureSha256}"); sh.Format.Font.Size = 8;
        }
        var note = sec.AddParagraph("Each person ticked to confirm they had read the document and agreed to sign it. The pages before this certificate are the document exactly as sent: " +
            "BrightPAS refused signing if it had changed. Check the copy against the signing record on the patient's E-signature list.");
        note.Format.Font.Size = 8; note.Format.SpaceBefore = 12;
        using (var cert = RenderToPdf(d))
        {
            using var ms = new MemoryStream();
            cert.Save(ms, false);
            TryAppend(outDoc, ms.ToArray(), null, out _, out _);
        }
        return Save(outDoc, null);
    }

    // ------------------------------------------------------------------ medical certificates
    public static byte[] MedicalCertificate(MedCertificate c, Patient p, string org, string? password)
    {
        var d = PdfReports.NewDocument($"Medical certificate {c.Number}");
        var sec = d.LastSection;
        var t = sec.AddParagraph(org); t.Format.Font.Size = 12;
        sec.AddParagraph("Medical certificate", StyleNames.Heading1).Format.SpaceBefore = 10;
        string D(DateOnly x) => x.ToString("d MMMM yyyy", Nz);
        sec.AddParagraph($"Name: {p.GivenNames} {p.FamilyName}");
        sec.AddParagraph($"Date of birth: {D(p.DateOfBirth)}");
        var body = c.Kind switch
        {
            CertKind.FitToReturn => $"In my opinion this person is fit to return to normal duties from {D(c.From)}.",
            CertKind.LightDuties => $"In my opinion this person is fit for light or modified duties only from {D(c.From)} to {D(c.To)} inclusive.",
            CertKind.CarersLeave => $"This person needs to care for {c.CaringFor ?? "a dependant"} from {D(c.From)} to {D(c.To)} inclusive.",
            CertKind.FitToFly => $"In my opinion this person is fit to fly from {D(c.From)}{(c.To > c.From ? $" to {D(c.To)}" : "")}.",
            CertKind.UnfitForStudy => $"In my opinion this person is unfit to attend school or study from {D(c.From)} to {D(c.To)} inclusive.",
            _ => $"In my opinion this person is unfit for work from {D(c.From)} to {D(c.To)} inclusive.",
        };
        sec.AddParagraph(body).Format.SpaceBefore = 12;
        if (c.ShowReason && c.Reason.Length > 0) sec.AddParagraph($"Reason: {c.Reason}");
        else sec.AddParagraph("The medical reason is kept private at the patient's request.");
        if (c.Restrictions is { Length: > 0 } r) sec.AddParagraph($"Restrictions: {r}");
        var sign = sec.AddParagraph($"{c.ClinicianName}{(c.Registration is { } reg ? $" · registration {reg}" : "")}"); sign.Format.SpaceBefore = 24; sign.Format.Font.Bold = true;
        sec.AddParagraph($"Issued {c.IssuedAt.ToNz().ToString("d MMMM yyyy", Nz)} · Certificate {c.Number}");
        if (c.VoidedAt is not null) { var v = sec.AddParagraph($"VOID – {c.VoidReason}"); v.Format.Font.Bold = true; v.Format.Font.Color = Colors.Red; }
        var note = sec.AddParagraph($"To check this certificate, phone {org} and quote {c.Number}.");
        note.Format.Font.Size = 8; note.Format.SpaceBefore = 18;
        return PdfReports.Render(d, password);
    }

    // ------------------------------------------------------------------ record requests
    /// <summary>Input to EngagementPdf.ReleasePack.</summary>
    public sealed record PackItem(string Title, byte[]? Pdf, ISet<int>? Withhold, string? WithholdReason);

    /// <summary>Cover letter, then each included PDF with the withheld pages removed. Files that are not PDFs (or can't be read) are listed for sending separately.</summary>
    public static byte[] ReleasePack(RecordRequest r, Patient p, IReadOnlyList<PackItem> items, string org, string? password)
    {
        var outDoc = new PdfDocument();
        outDoc.Info.Title = $"Records release {r.Number}";
        var lines = new List<string>();
        foreach (var i in items)
        {
            if (i.Pdf is null) { lines.Add($"{i.Title}: not a PDF – sent separately or by arrangement."); continue; }
            if (!TryAppend(outDoc, i.Pdf, i.Withhold, out var added, out var total)) { lines.Add($"{i.Title}: could not be read – sent separately."); continue; }
            var held = total - added;
            lines.Add(held > 0 ? $"{i.Title}: {added} of {total} pages ({held} withheld – {i.WithholdReason})" : $"{i.Title}: {total} page(s)");
        }
        var d = PdfReports.NewDocument($"Records release {r.Number}");
        var sec = d.LastSection;
        sec.AddParagraph(org).Format.Font.Size = 12;
        sec.AddParagraph($"Release of health information – {r.Number}", StyleNames.Heading1).Format.SpaceBefore = 10;
        sec.AddParagraph($"To: {r.RequesterName}{(r.Organisation is { } o ? ", " + o : "")}");
        sec.AddParagraph($"Patient: {p.GivenNames} {p.FamilyName} (born {p.DateOfBirth.ToString("d MMMM yyyy", Nz)})");
        sec.AddParagraph($"Your request received {r.ReceivedOn.ToString("d MMMM yyyy", Nz)} · Authority: {r.Authority}{(r.AuthorityRef is { } a ? " " + a : "")}");
        sec.AddParagraph($"What was asked for: {r.Scope}");
        sec.AddParagraph("Enclosed", StyleNames.Heading2);
        foreach (var l in lines) sec.AddParagraph("• " + l);
        var n = sec.AddParagraph("Some information may have been withheld where the law allows it (for example where release would be likely to harm someone, or involves another person's information). " +
            "The patient can ask us about anything withheld. This information is supplied for the stated purpose only and must be kept securely.");
        n.Format.Font.Size = 8; n.Format.SpaceBefore = 12;
        using var cover = RenderToPdf(d);
        var final = new PdfDocument();
        final.Info.Title = outDoc.Info.Title;
        using (var ms = new MemoryStream()) { cover.Save(ms, false); TryAppend(final, ms.ToArray(), null, out _, out _); }
        if (outDoc.PageCount > 0)
            using (var ms = new MemoryStream()) { outDoc.Save(ms, false); TryAppend(final, ms.ToArray(), null, out _, out _); }
        return Save(final, password);
    }
}
