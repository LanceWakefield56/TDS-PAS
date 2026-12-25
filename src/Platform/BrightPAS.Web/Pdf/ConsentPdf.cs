using System.Globalization;
using MigraDoc.DocumentObjectModel;
using BrightPAS.Core;
using BrightPAS.Modules.Consent;
using BrightPAS.Web.Localisation;

namespace BrightPAS.Web.Pdf;

/// <summary>The signed consent (0.29.0, ADR 0042): patient and procedure, the information sheet as the patient read it, their questions and answers,
/// the signature (drawn image when given, typed name always), who signed and any interpreter, and the clinician's confirmation on the day.</summary>
public sealed class ConsentPdf : IConsentPdf
{

    /// <summary>Draws the signed consent in the patient's language, from the copy of the sheet they saw.</summary>
    public byte[] Render(ConsentPdfModel m)
    {
        // 0.46.0: in the patient's language when switched on (Regional settings) and printable; English otherwise.
        var lang = DocText.LanguageFor(m.Language);
        string L(string s, params object?[] a) => DocText.T(lang, s, a);
        var dc = DocText.DateCulture(lang);
        string When(DateTimeOffset? t) => t is { } v ? v.ToNz().ToString(lang.StartsWith("en", StringComparison.Ordinal) ? "d MMMM yyyy, h:mm tt" : "d MMMM yyyy, HH:mm", dc) : "—";
        var doc = PdfReports.NewDocument(L("Consent {0}", m.Number));
        var sec = doc.LastSection;
        var head = sec.AddParagraph(m.ClinicName);
        head.Format.Font.Size = 14; head.Format.Font.Bold = true;
        sec.AddParagraph(L("Consent to treatment – {0}", m.Number), StyleNames.Heading1);
        var status = L(m.ConfirmedAt is not null ? "Pre-admission consent signed, and confirmed on admission" : m.SignedAt is not null ? "Pre-admission consent signed – to be confirmed with the patient on admission" : "NOT SIGNED");
        var sp = sec.AddParagraph(status);
        sp.Format.Font.Bold = true; sp.Format.SpaceAfter = 6;
        if (m.SignedAt is null) sp.Format.Font.Color = Colors.DarkRed;

        var t = sec.AddTable();
        t.Borders.Width = 0.25; t.Borders.Color = Colors.Gray;
        t.AddColumn(Unit.FromCentimeter(4.5)); t.AddColumn(Unit.FromCentimeter(12.5));
        void Row(string k, string? v)
        {
            var r = t.AddRow();
            r.Cells[0].AddParagraph(k).Format.Font.Bold = true;
            r.Cells[1].AddParagraph(string.IsNullOrWhiteSpace(v) ? "—" : v);
        }
        Row(L("Patient"), m.Patient);
        Row(L("NHI"), m.Nhi);
        Row(L("Date of birth"), m.DateOfBirth.ToString("d MMMM yyyy", dc));
        Row(L("Procedure"), m.Side.Length > 0 ? $"{m.Procedure} – {m.Side}" : m.Procedure);
        Row(L("Surgeon / proceduralist"), m.Clinician);
        Row(L("Information sheet"), m.Sheet.ApprovedBy is null ? L("{0} (version {1})", m.Sheet.Name, m.Sheet.Version.ToString(CultureInfo.InvariantCulture)) : L("{0} (version {1}, approved by {2})", m.Sheet.Name, m.Sheet.Version.ToString(CultureInfo.InvariantCulture), m.Sheet.ApprovedBy));

        void Section(string title, string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            sec.AddParagraph(L(title), StyleNames.Heading2);
            foreach (var line in text.Split('\n')) sec.AddParagraph(line.TrimEnd());
        }
        Section("What the procedure is", m.Sheet.About);
        Section("Benefits", m.Sheet.Benefits);
        sec.AddParagraph(L("Risks"), StyleNames.Heading2);
        foreach (var r in m.Sheet.Risks)
        {
            var p = sec.AddParagraph();
            p.Format.LeftIndent = Unit.FromCentimeter(0.4);
            p.AddText("• ");
            if (r.Serious) p.AddFormattedText(L("Serious: "), TextFormat.Bold);
            p.AddText($"{r.Text} – {r.Frequency}");
        }
        foreach (var x in m.ExtraRisks)
        {
            var p = sec.AddParagraph();
            p.Format.LeftIndent = Unit.FromCentimeter(0.4);
            p.AddText("• ");
            p.AddFormattedText(L("Applies to this patient: "), TextFormat.Bold);
            p.AddText(x);
        }
        Section("Alternatives", m.Sheet.Alternatives);
        Section("If the patient does not have the procedure", m.Sheet.NoTreatment);
        Section("Anaesthetic", m.Sheet.Anaesthetic);
        Section("Getting ready", m.Sheet.Preparation);
        Section("After the procedure", m.Sheet.Recovery);
        if (m.Sheet.Links.Count > 0)
        {
            sec.AddParagraph(L("Videos and web pages offered"), StyleNames.Heading2);
            foreach (var l in m.Sheet.Links) sec.AddParagraph($"• {l.Title} – {l.Url}");
        }
        if (m.Questions.Count > 0)
        {
            sec.AddParagraph(L("Questions asked"), StyleNames.Heading2);
            foreach (var (q, a) in m.Questions)
            {
                var p = sec.AddParagraph(); p.AddFormattedText(L("Q: "), TextFormat.Bold); p.AddText(q);
                var pa = sec.AddParagraph(); pa.AddFormattedText(L("A: "), TextFormat.Bold); pa.AddText(a ?? L("(not answered)"));
                pa.Format.SpaceAfter = 4;
            }
        }

        sec.AddParagraph(L("Consent"), StyleNames.Heading2);
        if (m.SignedAt is not null)
        {
            if (m.Method == nameof(ConsentMethod.Online))
            {
                sec.AddParagraph(L("The person signing confirmed online that: they have read the information about the procedure, including the risks, benefits and alternatives, and understand it; " +
                                 "they had the chance to ask questions and are satisfied with the answers; and they agree to the procedure described above. They can withdraw consent at any time before the procedure."));
            }
            else sec.AddParagraph(L("Signed on a paper consent form; the scanned form is filed in the patient record."));
            var st = sec.AddTable();
            st.Borders.Width = 0.25; st.Borders.Color = Colors.Gray;
            st.AddColumn(Unit.FromCentimeter(4.5)); st.AddColumn(Unit.FromCentimeter(12.5));
            void SRow(string k, string? v) { var r = st.AddRow(); r.Cells[0].AddParagraph(k).Format.Font.Bold = true; r.Cells[1].AddParagraph(string.IsNullOrWhiteSpace(v) ? "—" : v); }
            SRow(L("Signed by"), m.Signer == nameof(SignerKind.Patient) ? L("{0} (the patient)", m.SignerName) : $"{m.SignerName} ({m.Relationship})");
            if (m.Signature is { Length: > 0 } img)
            {
                var r = st.AddRow();
                r.Cells[0].AddParagraph(L("Signature")).Format.Font.Bold = true;
                var pic = r.Cells[1].AddImage("base64:" + Convert.ToBase64String(img));
                pic.Height = Unit.FromCentimeter(2); pic.LockAspectRatio = true;
            }
            SRow(L("Signed"), When(m.SignedAt));
            SRow(L("Interpreter"), m.Interpreter ?? L("None"));
            SRow(L("Confirmed on admission by"), m.ConfirmedBy is null ? L("Not yet") : $"{m.ConfirmedBy}, {When(m.ConfirmedAt)}");
            if (m.AdmissionSignerName is not null)
                SRow(L("Signed again on admission by"), m.AdmissionSignedOnPaper ? L("{0} (on a printed copy)", m.AdmissionSignerName) : m.AdmissionSignerName);
            if (m.AdmissionSignature is { Length: > 0 } img2)
            {
                var r = st.AddRow();
                r.Cells[0].AddParagraph(L("Signature on admission")).Format.Font.Bold = true;
                var pic = r.Cells[1].AddImage("base64:" + Convert.ToBase64String(img2));
                pic.Height = Unit.FromCentimeter(2); pic.LockAspectRatio = true;
            }
            if (m.AdmissionClinician is not null) SRow(L("Clinician doing the procedure"), m.AdmissionClinician);
            if (m.ObserversAgreed is { } obs) SRow(L("Students or observers"), obs ? L("Agreed") : L("Declined"));
            if (m.TissueWish is not null) SRow(L("Tissue removed"), m.TissueWish);
            if (m.Anaesthetist is not null) SRow(L("Anaesthetic consent"), $"{m.Anaesthetist}, {When(m.AnaestheticConfirmedAt)}");
            if (m.ConfirmNote is not null) SRow(L("Note"), m.ConfirmNote);
        }
        else sec.AddParagraph(L("Not signed yet."));
        return PdfReports.Render(doc, null);
    }
}
