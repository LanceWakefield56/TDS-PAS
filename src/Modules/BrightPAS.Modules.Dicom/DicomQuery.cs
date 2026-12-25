using System.Globalization;
using BrightPAS.Modules.Pacs;
using BrightPAS.Modules.Patients;
using FellowOakDicom;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Dicom;

/// <summary>What a query asks for (from a C-FIND identifier or DICOMweb query parameters).</summary>
public sealed record DicomCriteria(string Level, string? PatientId = null, string? PatientName = null, DateOnly? DateFrom = null, DateOnly? DateTo = null,
    string? Accession = null, string? Modality = null, IReadOnlyList<string>? StudyUids = null, string? SeriesUid = null, string? SopUid = null, int Limit = 200)
{
    private static string? V(DicomDataset q, DicomTag t)
    {
        var v = q.GetSingleValueOrDefault(t, "")?.Trim() ?? "";
        return v.Length == 0 || v == "*" ? null : v;
    }

    /// <summary>DICOM date range: yyyyMMdd, yyyyMMdd-, -yyyyMMdd or yyyyMMdd-yyyyMMdd.</summary>
    public static (DateOnly? From, DateOnly? To) Range(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return (null, null);
        static DateOnly? D(string s) => DateOnly.TryParseExact(s.Trim().Replace("-", "", StringComparison.Ordinal).PadRight(8)[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        var t = v.Trim();
        if (t.Length == 10 && t[4] == '-' && t[7] == '-') { var d = D(t); return (d, d); } // DICOMweb may send 2026-12-13
        if (!t.Contains('-', StringComparison.Ordinal)) { var d = D(t); return (d, d); }
        var parts = t.Split('-');
        return (parts[0].Length > 0 ? D(parts[0]) : null, parts.Length > 1 && parts[1].Length > 0 ? D(parts[1]) : null);
    }

    public static DicomCriteria FromDataset(DicomDataset q, string? level = null)
    {
        var lvl = (level ?? q.GetSingleValueOrDefault(DicomTag.QueryRetrieveLevel, "STUDY") ?? "STUDY").Trim().ToUpperInvariant();
        var (f, t) = Range(V(q, DicomTag.StudyDate));
        var uids = q.TryGetValues<string>(DicomTag.StudyInstanceUID, out var all) ? all.SelectMany(u => u.Split('\\')).Select(u => u.Trim()).Where(u => u.Length > 0 && u != "*").ToArray() : null;
        if (uids is { Length: 0 }) uids = null;
        return new(lvl, V(q, DicomTag.PatientID), V(q, DicomTag.PatientName), f, t, V(q, DicomTag.AccessionNumber), V(q, DicomTag.ModalitiesInStudy) ?? V(q, DicomTag.Modality),
            uids, V(q, DicomTag.SeriesInstanceUID), V(q, DicomTag.SOPInstanceUID));
    }

    /// <summary>DICOM wildcard match (* and ?), case-insensitive; names match ignoring ^ and spaces.</summary>
    public static bool Match(string? query, string? value)
    {
        if (string.IsNullOrEmpty(query) || query == "*") return true;
        var v = value ?? "";
        var rx = "^" + System.Text.RegularExpressions.Regex.Escape(query).Replace("\\*", ".*", StringComparison.Ordinal).Replace("\\?", ".", StringComparison.Ordinal) + "$";
        return System.Text.RegularExpressions.Regex.IsMatch(v, rx, System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    }

    public static string NameKey(string? pn) => (pn ?? "").Replace('^', ' ').Replace("  ", " ", StringComparison.Ordinal).Trim();
}

/// <summary>Returned by DicomQuery.InstancesAsync.</summary>
public sealed record DicomInstance(Image Image, string StudyUid, string SeriesUid);

/// <summary>
/// Queries over the imaging archive for C-FIND, DICOMweb and retrieval (0.67.0). Only studies filed to a patient are served to other
/// systems – pictures still waiting to be matched stay inside BrightPAS. Patient ID is the NHI (or MRN when there is none).
/// </summary>
public sealed class DicomQuery(ImagingDbContext imaging, PatientsDbContext patients, ImagingStore store)
{
    public static string PatientKey(Patient p) => p.Nhi ?? p.Mrn;
    public static string PatientName(Patient p) => $"{p.FamilyName.ToUpperInvariant()}^{p.GivenNames}";
    public static string Sex(Patient p) => p.Sex.ToString() switch { "Male" => "M", "Female" => "F", _ => "O" };

    private async Task<List<(Study Study, Patient Patient)>> StudiesAsync(DicomCriteria c, CancellationToken ct)
    {
        var q = imaging.Studies.AsNoTracking().Where(s => s.Status == StudyStatus.Filed && s.PatientId != null);
        if (c.StudyUids is { Count: > 0 } uids) q = q.Where(s => uids.Contains(s.StudyInstanceUid));
        if (c.Accession is { } acc && !acc.Contains('*', StringComparison.Ordinal) && !acc.Contains('?', StringComparison.Ordinal)) q = q.Where(s => s.AccessionNumber == acc);
        Dictionary<Guid, Patient>? byPatient = null;
        if (c.PatientId is { } pid && !pid.Contains('*', StringComparison.Ordinal) && !pid.Contains('?', StringComparison.Ordinal))
        {
            byPatient = await patients.Patients.AsNoTracking().Where(p => p.MergedIntoId == null && (p.Nhi == pid || p.Mrn == pid)).ToDictionaryAsync(p => p.Id, ct);
            var ids = byPatient.Keys.ToList();
            q = q.Where(s => ids.Contains(s.PatientId!.Value));
        }
        var studies = await q.OrderByDescending(s => s.StudyDate).ThenByDescending(s => s.ReceivedAt).Take(5000).ToListAsync(ct);
        var need = studies.Select(s => s.PatientId!.Value).Distinct().Where(id => byPatient is null || !byPatient.ContainsKey(id)).ToList();
        var pts = byPatient ?? [];
        foreach (var p in await patients.Patients.AsNoTracking().Where(p => need.Contains(p.Id)).ToListAsync(ct)) pts[p.Id] = p;
        var result = new List<(Study, Patient)>();
        foreach (var s in studies)
        {
            if (!pts.TryGetValue(s.PatientId!.Value, out var p)) continue;
            if (c.DateFrom is { } f && (s.StudyDate is null || s.StudyDate < f)) continue;
            if (c.DateTo is { } t && (s.StudyDate is null || s.StudyDate > t)) continue;
            if (!DicomCriteria.Match(c.PatientId, PatientKey(p))) continue;
            if (c.PatientName is { } pn && !DicomCriteria.Match(DicomCriteria.NameKey(pn), DicomCriteria.NameKey(PatientName(p)))) continue;
            if (!DicomCriteria.Match(c.Accession, s.AccessionNumber)) continue;
            if (c.Modality is { } m && !s.Modalities.Split(',').Any(x => DicomCriteria.Match(m, x))) continue;
            result.Add((s, p));
        }
        return result;
    }

    private static DicomDataset PatientPart(Patient p) => new()
    {
        { DicomTag.SpecificCharacterSet, "ISO_IR 192" }, { DicomTag.PatientID, PatientKey(p) }, { DicomTag.PatientName, PatientName(p) },
        { DicomTag.PatientBirthDate, p.DateOfBirth.ToString("yyyyMMdd", CultureInfo.InvariantCulture) }, { DicomTag.PatientSex, Sex(p) },
    };

    private static DicomDataset StudyPart(Study s, Patient p, string retrieveAe)
    {
        var ds = PatientPart(p);
        ds.AddOrUpdate(DicomTag.StudyInstanceUID, s.StudyInstanceUid);
        ds.AddOrUpdate(DicomTag.StudyDate, s.StudyDate?.ToString("yyyyMMdd", CultureInfo.InvariantCulture) ?? "");
        ds.AddOrUpdate(DicomTag.StudyTime, s.StudyTime ?? "");
        ds.AddOrUpdate(DicomTag.AccessionNumber, s.AccessionNumber ?? "");
        ds.AddOrUpdate(DicomTag.StudyDescription, s.Description ?? "");
        ds.AddOrUpdate(DicomTag.ReferringPhysicianName, s.ReferringPhysician ?? "");
        ds.AddOrUpdate(DicomTag.StudyID, "");
        ds.AddOrUpdate(DicomTag.ModalitiesInStudy, s.Modalities.Split(',', StringSplitOptions.RemoveEmptyEntries));
        ds.AddOrUpdate(DicomTag.NumberOfStudyRelatedInstances, s.ImageCount.ToString(CultureInfo.InvariantCulture));
        ds.AddOrUpdate(DicomTag.NumberOfStudyRelatedSeries, s.Series.Count.ToString(CultureInfo.InvariantCulture));
        ds.AddOrUpdate(DicomTag.RetrieveAETitle, retrieveAe);
        return ds;
    }

    /// <summary>C-FIND / QIDO-RS at PATIENT, STUDY, SERIES or IMAGE level.</summary>
    public async Task<List<DicomDataset>> FindAsync(DicomCriteria c, string retrieveAe, CancellationToken ct = default)
    {
        var found = await StudiesAsync(c, ct);
        var result = new List<DicomDataset>();
        if (c.Level == "PATIENT")
        {
            foreach (var g in found.GroupBy(x => x.Patient.Id).Take(c.Limit))
            {
                var ds = PatientPart(g.First().Patient);
                ds.AddOrUpdate(DicomTag.NumberOfPatientRelatedStudies, g.Count().ToString(CultureInfo.InvariantCulture));
                result.Add(ds);
            }
            return result;
        }
        var ids = found.Select(x => x.Study.Id).ToList();
        var series = await imaging.Series.AsNoTracking().Where(s => ids.Contains(s.StudyId)).ToListAsync(ct);
        foreach (var (s, _) in found) s.Series = series.Where(x => x.StudyId == s.Id).OrderBy(x => x.SeriesNumber).ToList();
        if (c.Level == "STUDY")
            return found.Take(c.Limit).Select(x => StudyPart(x.Study, x.Patient, retrieveAe)).ToList();
        foreach (var (s, p) in found)
        {
            foreach (var se in s.Series.Where(x => DicomCriteria.Match(c.SeriesUid, x.SeriesInstanceUid) && (c.Level != "SERIES" || DicomCriteria.Match(c.Modality, x.Modality) || s.Modalities.Contains(c.Modality ?? "", StringComparison.Ordinal))))
            {
                if (c.Level == "SERIES")
                {
                    var ds = StudyPart(s, p, retrieveAe);
                    ds.AddOrUpdate(DicomTag.SeriesInstanceUID, se.SeriesInstanceUid);
                    ds.AddOrUpdate(DicomTag.Modality, se.Modality);
                    ds.AddOrUpdate(DicomTag.SeriesNumber, (se.SeriesNumber ?? 0).ToString(CultureInfo.InvariantCulture));
                    ds.AddOrUpdate(DicomTag.SeriesDescription, se.Description ?? "");
                    ds.AddOrUpdate(DicomTag.BodyPartExamined, se.BodyPart ?? "");
                    ds.AddOrUpdate(DicomTag.NumberOfSeriesRelatedInstances, se.ImageCount.ToString(CultureInfo.InvariantCulture));
                    result.Add(ds);
                    if (result.Count >= c.Limit) return result;
                    continue;
                }
                var images = await imaging.Images.AsNoTracking().Where(i => i.SeriesId == se.Id).OrderBy(i => i.InstanceNumber).ToListAsync(ct);
                foreach (var i in images.Where(i => DicomCriteria.Match(c.SopUid, i.SopInstanceUid)))
                {
                    var ds = StudyPart(s, p, retrieveAe);
                    ds.AddOrUpdate(DicomTag.SeriesInstanceUID, se.SeriesInstanceUid);
                    ds.AddOrUpdate(DicomTag.Modality, se.Modality);
                    ds.AddOrUpdate(DicomTag.SOPInstanceUID, i.SopInstanceUid);
                    ds.AddOrUpdate(DicomTag.SOPClassUID, i.SopClassUid);
                    ds.AddOrUpdate(DicomTag.InstanceNumber, (i.InstanceNumber ?? 0).ToString(CultureInfo.InvariantCulture));
                    ds.AddOrUpdate(DicomTag.Rows, (ushort)Math.Clamp(i.Rows, 0, ushort.MaxValue));
                    ds.AddOrUpdate(DicomTag.Columns, (ushort)Math.Clamp(i.Columns, 0, ushort.MaxValue));
                    ds.AddOrUpdate(DicomTag.NumberOfFrames, i.Frames.ToString(CultureInfo.InvariantCulture));
                    result.Add(ds);
                    if (result.Count >= c.Limit) return result;
                }
            }
        }
        return result;
    }

    /// <summary>The stored objects a C-MOVE, C-GET or WADO-RS asks for (filed studies only).</summary>
    public async Task<(List<DicomInstance> Items, Guid? PatientId)> InstancesAsync(DicomCriteria c, CancellationToken ct = default)
    {
        var found = await StudiesAsync(c with { Limit = 2000 }, ct);
        if (found.Count == 0) return ([], null);
        var ids = found.Select(x => x.Study.Id).ToList();
        var series = await imaging.Series.AsNoTracking().Where(s => ids.Contains(s.StudyId)).ToDictionaryAsync(s => s.Id, ct);
        var q = imaging.Images.AsNoTracking().Where(i => ids.Contains(i.StudyId));
        if (c.SopUid is { } sop) q = q.Where(i => i.SopInstanceUid == sop);
        var images = await q.OrderBy(i => i.InstanceNumber).Take(5000).ToListAsync(ct);
        var studyUid = found.ToDictionary(x => x.Study.Id, x => x.Study.StudyInstanceUid);
        var items = images.Where(i => c.SeriesUid is null || series[i.SeriesId].SeriesInstanceUid == c.SeriesUid)
            .Select(i => new DicomInstance(i, studyUid[i.StudyId], series[i.SeriesId].SeriesInstanceUid)).ToList();
        var patientIds = found.Select(x => x.Patient.Id).Distinct().ToList();
        return (items, patientIds.Count == 1 ? patientIds[0] : null);
    }

    public Task<byte[]?> ReadAsync(Image image, CancellationToken ct = default) => store.ReadAsync(image, ct);

    // ------------------------------------------------------------------ Modality Worklist
    /// <summary>Requested imaging (Imaging requests not yet done) as Modality Worklist items. Without a date, today's and undated requests.</summary>
    public async Task<List<DicomDataset>> WorklistAsync(DicomDataset q, string station, IReadOnlyCollection<string> modalities, DateOnly today, CancellationToken ct = default)
    {
        var sps = q.TryGetSequence(DicomTag.ScheduledProcedureStepSequence, out var seq) && seq.Items.Count > 0 ? seq.Items[0] : null;
        string? V(DicomDataset? d, DicomTag t) { var v = d?.GetSingleValueOrDefault(t, "")?.Trim() ?? ""; return v.Length == 0 || v == "*" ? null : v; }
        var modality = V(sps, DicomTag.Modality);
        var (from, to) = DicomCriteria.Range(V(sps, DicomTag.ScheduledProcedureStepStartDate));
        from ??= to is null ? today : DateOnly.MinValue;
        to ??= from == today ? today : DateOnly.MaxValue;
        if (to.Value.DayNumber - from.Value.DayNumber > 31 && from != DateOnly.MinValue) to = from.Value.AddDays(31);
        var reqs = await imaging.Requests.AsNoTracking().Where(r => r.Status == RequestStatus.Requested).OrderBy(r => r.WantedOn).ThenBy(r => r.RequestedAt).Take(1000).ToListAsync(ct);
        reqs = reqs.Where(r => r.WantedOn is null ? from <= today && today <= to : r.WantedOn >= from && r.WantedOn <= to).ToList();
        var pids = reqs.Select(r => r.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var result = new List<DicomDataset>();
        foreach (var r in reqs)
        {
            if (!pts.TryGetValue(r.PatientId, out var p)) continue;
            if (modalities.Count > 0 && !modalities.Contains(r.Modality)) continue;
            if (!DicomCriteria.Match(modality, r.Modality)) continue;
            if (!DicomCriteria.Match(V(q, DicomTag.PatientID), PatientKey(p))) continue;
            if (V(q, DicomTag.PatientName) is { } pn && !DicomCriteria.Match(DicomCriteria.NameKey(pn), DicomCriteria.NameKey(PatientName(p)))) continue;
            if (!DicomCriteria.Match(V(q, DicomTag.AccessionNumber), r.AccessionNumber)) continue;
            var on = r.WantedOn ?? today;
            var item = new DicomDataset
            {
                { DicomTag.Modality, r.Modality }, { DicomTag.ScheduledStationAETitle, V(sps, DicomTag.ScheduledStationAETitle) ?? station },
                { DicomTag.ScheduledProcedureStepStartDate, on.ToString("yyyyMMdd", CultureInfo.InvariantCulture) }, { DicomTag.ScheduledProcedureStepStartTime, "" },
                { DicomTag.ScheduledProcedureStepDescription, Cut(r.Examination, 64) }, { DicomTag.ScheduledProcedureStepID, r.AccessionNumber },
                { DicomTag.ScheduledPerformingPhysicianName, "" },
            };
            var ds = PatientPart(p);
            ds.AddOrUpdate(DicomTag.AccessionNumber, r.AccessionNumber);
            ds.AddOrUpdate(DicomTag.StudyInstanceUID, r.StudyInstanceUid);
            ds.AddOrUpdate(DicomTag.RequestedProcedureID, r.AccessionNumber);
            ds.AddOrUpdate(DicomTag.RequestedProcedureDescription, Cut(r.Examination + (r.BodyPart is null ? "" : " – " + r.BodyPart), 64));
            ds.AddOrUpdate(DicomTag.ReferringPhysicianName, "");
            ds.AddOrUpdate(new DicomSequence(DicomTag.ScheduledProcedureStepSequence, item));
            result.Add(ds);
        }
        return result;
    }

    private static string Cut(string s, int n) => s.Length > n ? s[..n] : s;

    public async Task<Guid?> RequestIdAsync(string? accession, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(accession) ? null : await imaging.Requests.AsNoTracking().Where(r => r.AccessionNumber == accession).Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
}
