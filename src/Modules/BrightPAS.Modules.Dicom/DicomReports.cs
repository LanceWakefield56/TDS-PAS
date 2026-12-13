using System.Globalization;
using System.Text;
using BrightPAS.Modules.Patients;
using FellowOakDicom;

namespace BrightPAS.Modules.Dicom;

/// <summary>
/// Reports as DICOM structured reports (Basic Text SR) so other PACS and viewers show the report with the pictures, and reading the text of
/// SRs received from elsewhere (0.67.0).
/// </summary>
public static class DicomSr
{
    private static DicomDataset Code(string value, string scheme, string meaning) => new()
    {
        { DicomTag.CodeValue, value }, { DicomTag.CodingSchemeDesignator, scheme }, { DicomTag.CodeMeaning, meaning },
    };

    /// <summary>A Basic Text SR in the study, holding the report text, verified by the person who wrote it.</summary>
    public static DicomFile BasicText(string studyUid, string? accession, Patient p, string patientKey, string report, string author, DateTimeOffset at, string institution)
    {
        if (string.IsNullOrWhiteSpace(report)) throw new ArgumentException("There is no report to send.", nameof(report));
        var nz = BrightPAS.Core.NzTime.ToNz(at);
        var date = nz.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var time = nz.ToString("HHmmss", CultureInfo.InvariantCulture);
        var finding = new DicomDataset
        {
            { DicomTag.RelationshipType, "CONTAINS" }, { DicomTag.ValueType, "TEXT" }, { DicomTag.TextValue, report.Trim() },
        };
        finding.Add(new DicomSequence(DicomTag.ConceptNameCodeSequence, Code("121071", "DCM", "Finding")));
        var ds = new DicomDataset
        {
            { DicomTag.SpecificCharacterSet, "ISO_IR 192" },
            { DicomTag.SOPClassUID, DicomUID.BasicTextSRStorage }, { DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID() },
            { DicomTag.StudyInstanceUID, studyUid }, { DicomTag.SeriesInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID() },
            { DicomTag.Modality, "SR" }, { DicomTag.SeriesNumber, "900" }, { DicomTag.InstanceNumber, "1" }, { DicomTag.SeriesDescription, "Report" },
            { DicomTag.PatientID, patientKey }, { DicomTag.PatientName, DicomQuery.PatientName(p) },
            { DicomTag.PatientBirthDate, p.DateOfBirth.ToString("yyyyMMdd", CultureInfo.InvariantCulture) }, { DicomTag.PatientSex, DicomQuery.Sex(p) },
            { DicomTag.AccessionNumber, accession ?? "" }, { DicomTag.StudyDate, date }, { DicomTag.StudyTime, time }, { DicomTag.ContentDate, date }, { DicomTag.ContentTime, time },
            { DicomTag.InstitutionName, institution.Length > 64 ? institution[..64] : institution }, { DicomTag.Manufacturer, "BrightPAS" },
            { DicomTag.ReferringPhysicianName, "" }, { DicomTag.StudyID, "" },
            { DicomTag.ValueType, "CONTAINER" }, { DicomTag.ContinuityOfContent, "SEPARATE" },
            { DicomTag.CompletionFlag, "COMPLETE" }, { DicomTag.VerificationFlag, "VERIFIED" },
        };
        ds.Add(new DicomSequence(DicomTag.ConceptNameCodeSequence, Code("18748-4", "LN", "Diagnostic Imaging Report")));
        ds.Add(new DicomSequence(DicomTag.VerifyingObserverSequence, new DicomDataset
        {
            { DicomTag.VerifyingObserverName, author.Replace(' ', '^') }, { DicomTag.VerificationDateTime, date + time }, { DicomTag.VerifyingOrganization, institution.Length > 64 ? institution[..64] : institution },
        }));
        ds.Add(new DicomSequence(DicomTag.ContentSequence, finding));
        return new DicomFile(ds);
    }

    /// <summary>The readable text of a structured report (headings and text, codes and numbers), or null if it is not one.</summary>
    public static string? Text(DicomDataset ds)
    {
        if (!ds.TryGetSequence(DicomTag.ContentSequence, out var seq)) return null;
        var sb = new StringBuilder();
        if (ds.TryGetSequence(DicomTag.ConceptNameCodeSequence, out var title) && title.Items.Count > 0) sb.AppendLine(title.Items[0].GetSingleValueOrDefault(DicomTag.CodeMeaning, ""));
        Walk(seq, 0, sb);
        return sb.ToString().Trim();
    }

    private static void Walk(DicomSequence seq, int depth, StringBuilder sb)
    {
        if (depth > 10) return;
        foreach (var item in seq.Items)
        {
            var name = item.TryGetSequence(DicomTag.ConceptNameCodeSequence, out var cn) && cn.Items.Count > 0 ? cn.Items[0].GetSingleValueOrDefault(DicomTag.CodeMeaning, "") : "";
            var type = item.GetSingleValueOrDefault(DicomTag.ValueType, "");
            var value = type switch
            {
                "TEXT" => item.GetSingleValueOrDefault(DicomTag.TextValue, ""),
                "CODE" => item.TryGetSequence(DicomTag.ConceptCodeSequence, out var cc) && cc.Items.Count > 0 ? cc.Items[0].GetSingleValueOrDefault(DicomTag.CodeMeaning, "") : "",
                "NUM" => item.TryGetSequence(DicomTag.MeasuredValueSequence, out var mv) && mv.Items.Count > 0 ? mv.Items[0].GetSingleValueOrDefault(DicomTag.NumericValue, "") : "",
                "PNAME" => item.GetSingleValueOrDefault(DicomTag.PersonName, "").Replace('^', ' '),
                "DATE" => item.GetSingleValueOrDefault(DicomTag.Date, ""),
                _ => "",
            };
            var line = (name.Length > 0 && value.Length > 0 ? $"{name}: {value}" : name + value).Trim();
            if (line.Length > 0) sb.Append(new string(' ', depth * 2)).AppendLine(line);
            if (item.TryGetSequence(DicomTag.ContentSequence, out var child)) Walk(child, depth + 1, sb);
        }
    }
}

/// <summary>
/// De-identified copies for teaching, research or sending outside (DICOM PS3.15 basic profile; 0.67.0): names, numbers, dates of birth,
/// addresses and free text are removed and UIDs replaced consistently across the study, so it still opens as one study.
/// </summary>
public sealed class DicomDeidentifier
{
    private readonly DicomAnonymizer _anon;

    public DicomDeidentifier(string pseudonym)
    {
        var profile = DicomAnonymizer.SecurityProfile.LoadProfile(null, DicomAnonymizer.SecurityProfileOptions.BasicProfile);
        profile.PatientName = pseudonym;
        profile.PatientID = pseudonym;
        _anon = new DicomAnonymizer(profile);
    }

    public byte[] Deidentify(byte[] file)
    {
        using var input = new MemoryStream(file, writable: false);
        var f = DicomFile.Open(input, FileReadOption.ReadAll);
        var copy = _anon.Anonymize(f);
        copy.Dataset.AddOrUpdate(DicomTag.PatientIdentityRemoved, "YES");
        copy.Dataset.AddOrUpdate(DicomTag.DeidentificationMethod, "BrightPAS PS3.15 Basic Application Confidentiality Profile");
        using var ms = new MemoryStream();
        copy.Save(ms);
        return ms.ToArray();
    }
}
