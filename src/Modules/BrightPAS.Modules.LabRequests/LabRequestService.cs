using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.LabRequests;

/// <summary>Request body for PUT /api/labrequests/settings.</summary>
public sealed record LreqSettingsEdit(string Facility, Guid? DefaultDestinationId, int MakeDaysAhead, string? CopiesFolder);
/// <summary>Request body for POST /api/labrequests/destinations.</summary>
public sealed record DestinationEdit(Guid? Id, string Code, string Name, DestinationKind Kind, string? Folder, string? ReceivingApp, string? ReceivingFacility, bool IsActive, string? AckFolder = null);
/// <summary>The HL7 order a request would send, checked against the HISO 10008.2 rules BrightPAS can check (0.90): problems stop the send, warnings do not.</summary>
public sealed record OrderCheck(string Message, IReadOnlyList<string> Problems, IReadOnlyList<string> Warnings);
/// <summary>Request body for POST /api/labrequests/sheets.</summary>
public sealed record SheetEdit(Guid? Id, string Name, Guid? DestinationId, IReadOnlyList<SheetItem> Items, bool IsActive, string? ImportedFrom = null);
/// <summary>Returned by LabRequestService.SheetsAsync.</summary>
public sealed record SheetRow(Guid Id, string Name, Guid? DestinationId, IReadOnlyList<SheetItem> Items, bool IsActive, string? ImportedFrom, DateTimeOffset UpdatedAt);
/// <summary>Request body for POST /api/labrequests/requests.</summary>
public sealed record RequestInput(Guid PatientId, Guid? DestinationId, Guid? SheetId, IReadOnlyList<string> Codes, RequestPriority Priority, bool Fasting, RequestFunding Funding,
    string? AccClaim, string? InsurerRef, string? ClinicalNotes, string RequesterName, string? RequesterHpi, IReadOnlyList<CopyTo>? Copies);
/// <summary>Returned by LabRequestService.ListAsync, LabRequestService.GetAsync and others.</summary>
public sealed record RequestRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, DateOnly? DateOfBirth, string? Destination, string Kind, IReadOnlyList<SheetItem> Tests,
    IReadOnlyList<TubeGroup> Tubes, string Priority, bool Fasting, string Funding, string? AccClaim, string? InsurerRef, string? ClinicalNotes, string RequesterName, string? RequesterHpi,
    IReadOnlyList<CopyTo> Copies, string Status, DateTimeOffset CreatedAt, string CreatedBy, DateTimeOffset? SentAt, string? SentFile, bool Standing, string? CancelReason,
    string Ack = "None", DateTimeOffset? AckAt = null, string? AckText = null);
/// <summary>Returned by LabRequestService.Tubes.</summary>
public sealed record TubeGroup(string Tube, IReadOnlyList<string> Codes);
/// <summary>Request body for POST /api/labrequests/standing.</summary>
public sealed record StandingInput(Guid PatientId, string Title, IReadOnlyList<string> Codes, Guid? DestinationId, int EveryDays, int Remaining, DateOnly FirstDue, DateOnly? EndsOn,
    string? Reason, string RequesterName, string? RequesterHpi);
/// <summary>Returned by LabRequestService.StandingAsync.</summary>
public sealed record StandingRow(Guid Id, Guid PatientId, string Patient, string? Nhi, string? Mobile, string Title, IReadOnlyList<SheetItem> Tests, int EveryDays, int Remaining,
    DateOnly NextDue, DateOnly? EndsOn, string? Reason, bool Active, bool Due, bool Overdue, DateOnly? LastMade);
/// <summary>Returned by LabRequestService.CopiesAsync.</summary>
public sealed record CopyRow(Guid Id, Guid RequestId, string RequestNumber, Guid ReportId, string ToName, string? ToHpi, string? ToEdi, string Status, DateTimeOffset CreatedAt, DateTimeOffset? SentAt, string? FileName);
/// <summary>What the labs inbox knows about a result report that answers one of our requests.</summary>
public sealed record ResultFound(Guid ReportId, string PlacerOrderNumber, Guid? PatientId);

/// <summary>
/// Lab requests to outside laboratories (0.80.0, ADR 0097): the NZ request form with a barcode, tube labels grouped by tube,
/// the lab's own request sheets (imported from a list), HL7 v2 ORM^O01 orders written to a drop folder (HealthLink or the lab picks them up),
/// copies of results to GPs, results released to the patient portal, and standing orders that make the next request before it is due.
/// BrightPAS suggests; clinicians decide.
/// </summary>
public sealed partial class LabRequestService(LreqDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const int MaxTests = 40;

    // ------------------------------------------------------------------ settings
    public async Task<LreqSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct) ?? new LreqSettings();

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(LreqSettingsEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Facility) || e.Facility.Trim().Length > 40 || !CodeText().IsMatch(e.Facility.Trim())) errors.Add("Give the sending facility code (letters, numbers, - or _, up to 40).");
        if (e.MakeDaysAhead is < 0 or > 30) errors.Add("Make standing requests 0 to 30 days ahead.");
        if (e.DefaultDestinationId is { } d && !await db.Destinations.AnyAsync(x => x.Id == d && x.IsActive, ct)) errors.Add("Choose a laboratory that is in use.");
        if (FolderError(e.CopiesFolder) is { } fe) errors.Add(fe);
        if (errors.Count > 0) return errors;
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new LreqSettings(); db.Settings.Add(s); }
        (s.Facility, s.DefaultDestinationId, s.MakeDaysAhead, s.CopiesFolder, s.UpdatedAt, s.UpdatedBy) = (e.Facility.Trim().ToUpperInvariant(), e.DefaultDestinationId, e.MakeDaysAhead, Blank(e.CopiesFolder), clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "LabRequestSettings", "1", ct: ct);
        return [];
    }

    private static string? FolderError(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return null;
        var f = folder.Trim();
        if (f.Length > 400) return "The folder path is too long.";
        if (f.Contains("..", StringComparison.Ordinal) || f.Any(char.IsControl)) return "Give a plain folder path (no \"..\").";
        if (!Path.IsPathRooted(f) && !f.StartsWith(@"\\", StringComparison.Ordinal)) return "Give the full folder path, e.g. \\\\server\\healthlink\\out or D:\\HealthLink\\Out.";
        return null;
    }

    // ------------------------------------------------------------------ laboratories (destinations)
    public async Task<IReadOnlyList<LabDestination>> DestinationsAsync(bool activeOnly, CancellationToken ct = default) =>
        await db.Destinations.AsNoTracking().Where(x => !activeOnly || x.IsActive).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task<(LabDestination? Destination, IReadOnlyList<string> Errors)> SaveDestinationAsync(DestinationEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (e.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length is 0 or > 20 || !CodeText().IsMatch(code)) errors.Add("Give a short code (letters, numbers, - or _, up to 20).");
        if (string.IsNullOrWhiteSpace(e.Name) || e.Name.Trim().Length > 150) errors.Add("Give the laboratory's name (up to 150 characters).");
        if (!Enum.IsDefined(e.Kind)) errors.Add("Choose how requests go to this laboratory.");
        if (e.Kind is DestinationKind.Hl7File or DestinationKind.HealthLink && string.IsNullOrWhiteSpace(e.Folder)) errors.Add("Give the folder the order files are written to.");
        if (FolderError(e.Folder) is { } fe) errors.Add(fe);
        if (FolderError(e.AckFolder) is { } ae) errors.Add("Acknowledgements folder: " + ae);
        if (e.Kind == DestinationKind.HealthLink && (string.IsNullOrWhiteSpace(e.ReceivingApp) || string.IsNullOrWhiteSpace(e.ReceivingFacility)))
            errors.Add("HealthLink needs the laboratory's receiving application and its HealthLink EDI account (receiving facility).");
        if ((e.ReceivingApp?.Length ?? 0) > 60 || (e.ReceivingFacility?.Length ?? 0) > 60) errors.Add("Receiving application and facility: up to 60 characters.");
        if (await db.Destinations.AnyAsync(x => x.Code == code && x.Id != e.Id, ct)) errors.Add("Another laboratory already uses that code.");
        if (errors.Count > 0) return (null, errors);
        var d = e.Id is { } id ? await db.Destinations.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (e.Id is not null && d is null) return (null, ["Laboratory not found."]);
        if (d is null) { d = new LabDestination { Code = code, Name = e.Name.Trim() }; db.Destinations.Add(d); }
        (d.Code, d.Name, d.Kind, d.Folder, d.ReceivingApp, d.ReceivingFacility, d.IsActive, d.AckFolder) = (code, e.Name.Trim(), e.Kind, Blank(e.Folder), Blank(e.ReceivingApp), Blank(e.ReceivingFacility), e.IsActive, e.Kind is DestinationKind.Hl7File or DestinationKind.HealthLink ? Blank(e.AckFolder) : null);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "LabDestination", d.Id.ToString(), reason: $"{d.Code} {d.Kind}", ct: ct);
        return (d, []);
    }

    // ------------------------------------------------------------------ request sheets
    /// <summary>The common NZ community request form tests, with the tube each is taken in (used when a laboratory has no sheet of its own).</summary>
    public static readonly IReadOnlyList<SheetItem> StandardSheet =
    [
        new("Haematology", "CBC", "Complete blood count", "EDTA (purple)"),
        new("Haematology", "ESR", "ESR", "EDTA (purple)"),
        new("Haematology", "HBA1C", "HbA1c", "EDTA (purple)"),
        new("Haematology", "INR", "INR (warfarin)", "Citrate (light blue)"),
        new("Haematology", "COAG", "Coagulation screen", "Citrate (light blue)"),
        new("Haematology", "GS", "Group and antibody screen", "EDTA (pink)"),
        new("Biochemistry", "ELEC", "Electrolytes and creatinine (eGFR)", "Gel (gold)"),
        new("Biochemistry", "LFT", "Liver function", "Gel (gold)"),
        new("Biochemistry", "LIPID", "Lipids", "Gel (gold)"),
        new("Biochemistry", "GLUF", "Glucose (fasting)", "Fluoride (grey)"),
        new("Biochemistry", "TSH", "TSH (thyroid)", "Gel (gold)"),
        new("Biochemistry", "CRP", "CRP", "Gel (gold)"),
        new("Biochemistry", "FERR", "Ferritin and iron studies", "Gel (gold)"),
        new("Biochemistry", "B12F", "B12 and folate", "Gel (gold)"),
        new("Biochemistry", "VITD", "Vitamin D", "Gel (gold)"),
        new("Biochemistry", "PSA", "PSA", "Gel (gold)"),
        new("Biochemistry", "UA", "Urate", "Gel (gold)"),
        new("Biochemistry", "CALC", "Calcium, phosphate, albumin", "Gel (gold)"),
        new("Biochemistry", "BHCG", "Pregnancy test (beta-hCG)", "Gel (gold)"),
        new("Serology", "HEPB", "Hepatitis B surface antigen", "Gel (gold)"),
        new("Serology", "HEPC", "Hepatitis C antibody", "Gel (gold)"),
        new("Serology", "HIV", "HIV antibody", "Gel (gold)"),
        new("Microbiology", "MSU", "Urine culture (MSU)", "Urine (yellow top)"),
        new("Microbiology", "UACR", "Urine albumin:creatinine ratio", "Urine (yellow top)"),
        new("Microbiology", "SWAB", "Wound swab", "Swab"),
        new("Microbiology", "FOB", "Faecal occult blood", "Faeces pot"),
    ];

    public async Task<IReadOnlyList<SheetRow>> SheetsAsync(bool activeOnly, CancellationToken ct = default) =>
        (await db.Sheets.AsNoTracking().Where(x => !activeOnly || x.IsActive).OrderBy(x => x.Name).ToListAsync(ct))
            .Select(s => new SheetRow(s.Id, s.Name, s.DestinationId, Items(s.ItemsJson), s.IsActive, s.ImportedFrom, s.UpdatedAt)).ToList();

    public async Task<(RequestSheet? Sheet, IReadOnlyList<string> Errors)> SaveSheetAsync(SheetEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Name) || e.Name.Trim().Length > 150) errors.Add("Give the sheet a name (up to 150 characters).");
        var items = (e.Items ?? []).Select(Clean).ToList();
        if (items.Count is 0 or > 200) errors.Add("A sheet has 1 to 200 tests.");
        if (items.Any(i => i.Code.Length == 0 || i.Name.Length == 0)) errors.Add("Every test needs a code and a name.");
        if (items.GroupBy(i => i.Code, StringComparer.Ordinal).Any(g => g.Count() > 1)) errors.Add("Each test code can appear only once.");
        if (e.DestinationId is { } d && !await db.Destinations.AnyAsync(x => x.Id == d, ct)) errors.Add("Choose the laboratory.");
        if (errors.Count > 0) return (null, errors);
        var s = e.Id is { } id ? await db.Sheets.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (e.Id is not null && s is null) return (null, ["Sheet not found."]);
        if (s is null) { s = new RequestSheet { Name = e.Name.Trim() }; db.Sheets.Add(s); }
        (s.Name, s.DestinationId, s.ItemsJson, s.IsActive, s.UpdatedAt, s.UpdatedBy) = (e.Name.Trim(), e.DestinationId, JsonSerializer.Serialize(items, JsonSerializerOptions.Web), e.IsActive, clock.GetUtcNow(), user);
        if (e.ImportedFrom is { } f) s.ImportedFrom = Trim(f, 200);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "RequestSheet", s.Id.ToString(), reason: $"{s.Name}: {items.Count} tests", ct: ct);
        return (s, []);
    }

    /// <summary>Reads a laboratory's request sheet from a list (CSV, one test per line: section, code, name, tube). A heading line is skipped.</summary>
    public static (IReadOnlyList<SheetItem> Items, IReadOnlyList<string> Errors) ParseSheet(string text)
    {
        var items = new List<SheetItem>();
        var errors = new List<string>();
        var n = 0;
        foreach (var raw in (text ?? "").Split('\n'))
        {
            n++;
            var line = raw.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = SplitCsv(line);
            if (n == 1 && parts.Count > 1 && parts[1].Equals("code", StringComparison.OrdinalIgnoreCase)) continue;
            if (parts.Count < 3) { errors.Add($"Line {n}: give section, code, name and tube."); continue; }
            items.Add(Clean(new SheetItem(parts[0], parts[1], parts[2], parts.Count > 3 ? parts[3] : "")));
            if (items.Count > 200) { errors.Add("Up to 200 tests on one sheet."); break; }
        }
        if (items.Count == 0 && errors.Count == 0) errors.Add("The file has no tests.");
        return (items, errors);
    }

    private static List<string> SplitCsv(string line)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else sb.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c is ',' or ';' or '\t') { result.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(c);
        }
        result.Add(sb.ToString().Trim());
        return result;
    }

    private static SheetItem Clean(SheetItem i) => new(Trim(i.Section, 60) ?? "", (Trim(i.Code, 20) ?? "").ToUpperInvariant(), Trim(i.Name, 120) ?? "", Trim(i.Tube, 60) ?? "");

    // ------------------------------------------------------------------ requests
    public async Task<(LabRequest? Request, IReadOnlyList<string> Errors)> CreateAsync(RequestInput r, string user, CancellationToken ct = default, Guid? standingOrderId = null)
    {
        var errors = new List<string>();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        var settings = await SettingsAsync(ct);
        var destId = r.DestinationId ?? settings.DefaultDestinationId;
        if (destId is null || !await db.Destinations.AnyAsync(x => x.Id == destId && x.IsActive, ct)) errors.Add("Choose the laboratory.");
        var sheet = r.SheetId is { } sid ? await db.Sheets.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sid && x.IsActive, ct) : null;
        if (r.SheetId is not null && sheet is null) errors.Add("Choose a request sheet that is in use.");
        var catalogue = sheet is null ? StandardSheet : Items(sheet.ItemsJson);
        var codes = (r.Codes ?? []).Select(c => (c ?? "").Trim().ToUpperInvariant()).Where(c => c.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var tests = catalogue.Where(i => codes.Contains(i.Code, StringComparer.Ordinal)).ToList();
        if (codes.Count is 0 or > MaxTests) errors.Add($"Tick 1 to {MaxTests} tests.");
        else if (tests.Count != codes.Count) errors.Add("Tick tests from the request sheet.");
        if (!Enum.IsDefined(r.Priority)) errors.Add("Choose routine or urgent.");
        if (!Enum.IsDefined(r.Funding)) errors.Add("Choose who pays.");
        if (r.Funding == RequestFunding.Acc && (string.IsNullOrWhiteSpace(r.AccClaim) || !AccClaim().IsMatch(r.AccClaim.Trim().ToUpperInvariant()))) errors.Add("Give the ACC claim number (letters and numbers, up to 12).");
        if (r.Funding == RequestFunding.Insurer && string.IsNullOrWhiteSpace(r.InsurerRef)) errors.Add("Give the insurer's approval or policy number.");
        if (string.IsNullOrWhiteSpace(r.RequesterName) || r.RequesterName.Trim().Length > 150) errors.Add("Give the requesting clinician's name.");
        if (Blank(r.RequesterHpi) is { } hpi && !HpiCpn().IsMatch(hpi.ToUpperInvariant())) errors.Add("The HPI number (CPN) is five characters, like 12ABC.");
        var copies = (r.Copies ?? []).Where(c => !string.IsNullOrWhiteSpace(c.Name)).Select(c => new CopyTo(Trim(c.Name, 150)!, Blank(c.Hpi)?.ToUpperInvariant(), Trim(c.Practice, 150), Trim(c.Edi, 40))).ToList();
        if (copies.Count > 5) errors.Add("Up to 5 copies of the results.");
        if (copies.Any(c => c.Hpi is { } h && !HpiCpn().IsMatch(h))) errors.Add("A copy-to HPI number (CPN) is five characters, like 12ABC.");
        if ((r.ClinicalNotes?.Length ?? 0) > 1000) errors.Add("Clinical notes: up to 1000 characters.");
        if (errors.Count > 0) return (null, errors);
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new LreqSettings(); db.Settings.Add(s); }
        var req = new LabRequest
        {
            Number = $"RQ{s.NextNumber++.ToString("D6", CultureInfo.InvariantCulture)}",
            PatientId = r.PatientId,
            DestinationId = destId,
            SheetId = sheet?.Id,
            TestsJson = JsonSerializer.Serialize(tests, JsonSerializerOptions.Web),
            Priority = r.Priority,
            Fasting = r.Fasting,
            Funding = r.Funding,
            AccClaim = r.Funding == RequestFunding.Acc ? r.AccClaim!.Trim().ToUpperInvariant() : null,
            InsurerRef = r.Funding == RequestFunding.Insurer ? Trim(r.InsurerRef, 40) : null,
            ClinicalNotes = Trim(r.ClinicalNotes, 1000),
            RequesterName = r.RequesterName.Trim(),
            RequesterHpi = Blank(r.RequesterHpi)?.ToUpperInvariant(),
            CopiesJson = JsonSerializer.Serialize(copies, JsonSerializerOptions.Web),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
            StandingOrderId = standingOrderId,
        };
        db.Requests.Add(req);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "LabRequest", req.Id.ToString(), req.PatientId.ToString(), reason: $"{req.Number} {string.Join(' ', tests.Select(t => t.Code))} {r.Priority} {r.Funding}", ct: ct);
        return (req, []);
    }

    public async Task<IReadOnlyList<RequestRow>> ListAsync(RequestStatus? status, Guid? patientId, int days = 30, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 3660));
        var q = db.Requests.AsNoTracking().Where(x => x.CreatedAt >= since || x.Status == RequestStatus.Ready);
        if (status is { } st) q = q.Where(x => x.Status == st);
        if (patientId is { } pid) q = db.Requests.AsNoTracking().Where(x => x.PatientId == pid && (status == null || x.Status == status));
        var list = await q.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct);
        return await RowsAsync(list, ct);
    }

    public async Task<RequestRow?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var r = await db.Requests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return r is null ? null : (await RowsAsync([r], ct))[0];
    }

    public async Task<LabRequest?> FindAsync(Guid id, CancellationToken ct = default) => await db.Requests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    private async Task<IReadOnlyList<RequestRow>> RowsAsync(IReadOnlyList<LabRequest> list, CancellationToken ct)
    {
        var pids = list.Select(x => x.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var dests = await db.Destinations.AsNoTracking().ToDictionaryAsync(d => d.Id, ct);
        return list.Select(r =>
        {
            pts.TryGetValue(r.PatientId, out var p);
            LabDestination? d = r.DestinationId is { } did && dests.TryGetValue(did, out var dd) ? dd : null;
            var tests = Items(r.TestsJson);
            return new RequestRow(r.Id, r.Number, r.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, p?.DateOfBirth, d?.Name, (d?.Kind ?? DestinationKind.Print).ToString(),
                tests, Tubes(tests), r.Priority.ToString(), r.Fasting, r.Funding.ToString(), r.AccClaim, r.InsurerRef, r.ClinicalNotes, r.RequesterName, r.RequesterHpi, Copies(r.CopiesJson),
                r.Status.ToString(), r.CreatedAt, r.CreatedBy, r.SentAt, r.SentFile, r.StandingOrderId is not null, r.CancelReason, r.Ack.ToString(), r.AckAt, r.AckText);
        }).ToList();
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Request not found.";
        if (r.Status is RequestStatus.Resulted or RequestStatus.Cancelled) return "This request is already finished.";
        if (string.IsNullOrWhiteSpace(reason)) return "Say why the request is cancelled.";
        (r.Status, r.CancelReason) = (RequestStatus.Cancelled, Trim(reason, 300));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "LabRequest", r.Id.ToString(), r.PatientId.ToString(), reason: $"{r.Number}: {r.CancelReason}", ct: ct);
        return null;
    }

    /// <summary>
    /// Sends a request: an HL7 order file in the laboratory's drop folder (HL7 file / HealthLink), or marked as printed (paper form).
    /// For the hospital's own laboratory the caller passes <paramref name="ownLab"/>, which places the order in the LIS.
    /// </summary>
    public async Task<string?> SendAsync(Guid id, string user, Func<LabRequest, IReadOnlyList<SheetItem>, Task<string?>>? ownLab = null, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Request not found.";
        if (r.Status == RequestStatus.Cancelled) return "This request was cancelled.";
        if (r.Status == RequestStatus.Sent && r.Ack is not (AckStatus.Rejected or AckStatus.Error)) return "This request has already been sent.";
        var d = r.DestinationId is { } did ? await db.Destinations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == did, ct) : null;
        if (d is null || !d.IsActive) return "The laboratory is not in use any more – choose another and make a new request.";
        var tests = Items(r.TestsJson);
        string? file = null;
        switch (d.Kind)
        {
            case DestinationKind.Print:
                break;
            case DestinationKind.OwnLab:
                if (ownLab is null) return "The hospital laboratory module is not available.";
                if (await ownLab(r, tests) is { } err) return err;
                break;
            default:
                var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == r.PatientId, ct);
                var settings = await SettingsAsync(ct);
                var control = NextControlId(r);
                var text = Hl7Order(r, p, tests, d, settings.Facility, clock.GetUtcNow(), control);
                var check = CheckOrder(text, d.Kind);
                if (check.Problems.Count > 0) return "The order can't be sent yet: " + string.Join(" ", check.Problems);
                file = $"{control}-{clock.GetUtcNow().ToNz():yyyyMMddHHmmss}.hl7";
                (r.ControlId, r.Ack, r.AckAt, r.AckText) = (control, AckStatus.None, null, null);
                try
                {
                    Directory.CreateDirectory(d.Folder!);
                    await File.WriteAllTextAsync(Path.Combine(d.Folder!, file + ".tmp"), text, new UTF8Encoding(false), ct);
                    File.Move(Path.Combine(d.Folder!, file + ".tmp"), Path.Combine(d.Folder!, file), true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    return $"Could not write the order to {d.Folder}. Check the folder exists and BrightPAS may write to it, or print the form instead.";
                }
                break;
        }
        (r.Status, r.SentAt, r.SentFile) = (r.Status == RequestStatus.Resulted ? RequestStatus.Resulted : RequestStatus.Sent, clock.GetUtcNow(), file ?? r.SentFile);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Send", "LabRequest", r.Id.ToString(), r.PatientId.ToString(), reason: $"{r.Number} to {d.Code} ({d.Kind}){(file is null ? "" : " " + file)}", ct: ct);
        return null;
    }

    /// <summary>
    /// Reads the laboratories' acknowledgements (HL7 ACK or ORR^O02 with an MSA segment) from each laboratory's acknowledgements folder – the
    /// HealthLink inbox – and marks the order accepted, rejected or in error. Read files move to "done" (or "unmatched" when no order has that
    /// control id), so each is read once. Safe to call again.
    /// </summary>
    public async Task<int> ReadAcksAsync(CancellationToken ct = default)
    {
        var n = 0;
        foreach (var d in await db.Destinations.AsNoTracking().Where(x => x.IsActive && x.AckFolder != null).ToListAsync(ct))
        {
            if (!Directory.Exists(d.AckFolder)) continue;
            string[] files;
            try { files = Directory.GetFiles(d.AckFolder!).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".hl7" or ".ack" or ".txt" or ".msg").OrderBy(f => f, StringComparer.Ordinal).Take(500).ToArray(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var f in files)
            {
                ct.ThrowIfCancellationRequested();
                var matched = false;
                try
                {
                    if (new FileInfo(f).Length <= 1_000_000 && ParseAck(await File.ReadAllTextAsync(f, ct)) is { } a)
                    {
                        var r = await db.Requests.SingleOrDefaultAsync(x => x.ControlId == a.ControlId, ct);
                        if (r is not null)
                        {
                            matched = true;
                            (r.Ack, r.AckAt, r.AckText) = (a.Status, clock.GetUtcNow(), a.Text);
                            await db.SaveChangesAsync(ct);
                            await audit.WriteAsync("system", "Acknowledged", "LabRequest", r.Id.ToString(), r.PatientId.ToString(), reason: $"{r.Number} {a.Status} by {d.Code}{(a.Text is null ? "" : ": " + a.Text)}", ct: ct);
                            n++;
                        }
                    }
                    var to = Path.Combine(d.AckFolder!, matched ? "done" : "unmatched");
                    Directory.CreateDirectory(to);
                    File.Move(f, Path.Combine(to, Path.GetFileName(f)), true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        return n;
    }

    /// <summary>Returned by LabRequestService.ParseAck.</summary>
    public sealed record AckFound(string ControlId, AckStatus Status, string? Text);

    /// <summary>Reads MSA-1 (AA/CA accepted, AR/CR rejected, AE/CE error), MSA-2 (our control id) and the reason (MSA-3 and ERR) from an HL7 acknowledgement.</summary>
    public static AckFound? ParseAck(string text)
    {
        var segs = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var msa = segs.FirstOrDefault(s => s.StartsWith("MSA|", StringComparison.Ordinal));
        if (msa is null) return null;
        var f = Fields(msa);
        var status = F(f, 1) switch { "AA" or "CA" => AckStatus.Accepted, "AR" or "CR" => AckStatus.Rejected, "AE" or "CE" => AckStatus.Error, _ => AckStatus.None };
        var control = Unescape(F(f, 2));
        if (status == AckStatus.None || control.Length is 0 or > 40) return null;
        var reasons = new List<string>();
        if (Unescape(F(f, 3)) is { Length: > 0 } t) reasons.Add(t);
        foreach (var err in segs.Where(s => s.StartsWith("ERR|", StringComparison.Ordinal)).Select(Fields))
        {
            // v2.4 ERR-1 is segment^sequence^field^code&text; v2.5 puts the text in ERR-8.
            var code = F(err, 1).Split('^');
            var e = code.Length > 3 ? code[3].Split('&') : [];
            var txt = e.Length > 1 ? e[1] : F(err, 8);
            if (Unescape(txt) is { Length: > 0 } u && !reasons.Contains(u)) reasons.Add(u);
        }
        var reason = string.Join("; ", reasons);
        return new(control, status, reason.Length == 0 ? null : reason[..Math.Min(reason.Length, 500)]);
    }

    private static string Unescape(string s) => s.Replace(@"\F\", "|", StringComparison.Ordinal).Replace(@"\S\", "^", StringComparison.Ordinal).Replace(@"\T\", "&", StringComparison.Ordinal)
        .Replace(@"\R\", "~", StringComparison.Ordinal).Replace(@"\E\", @"\", StringComparison.Ordinal).Trim();

    /// <summary>Text for HL7 v2: no field, component, repeat, escape or sub-component characters, no line breaks.</summary>
    public static string H(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            sb.Append(c switch { '\\' => @"\E\", '|' => @"\F\", '^' => @"\S\", '&' => @"\T\", '~' => @"\R\", '\r' or '\n' => " ", _ when char.IsControl(c) => "", _ => c.ToString() });
        return sb.ToString();
    }

    /// <summary>Message control id for the next send: the request number and a send count (RQ000001-1, RQ000001-2 after a rejection) – at most 20 characters (HL7 v2.4 MSH-10).</summary>
    public static string NextControlId(LabRequest r)
    {
        var n = r.ControlId is { } c && c.LastIndexOf('-') is var i and > 0 && int.TryParse(c.AsSpan(i + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var k) ? k + 1 : 1;
        return $"{r.Number}-{n.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>The order message a request would send now, with its checks (nothing is written or changed).</summary>
    public async Task<OrderCheck?> PreviewOrderAsync(Guid id, CancellationToken ct = default)
    {
        var r = await db.Requests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return null;
        var d = r.DestinationId is { } did ? await db.Destinations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == did, ct) : null;
        if (d is null || d.Kind is not (DestinationKind.Hl7File or DestinationKind.HealthLink)) return new("", ["This laboratory does not take electronic orders."], []);
        var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == r.PatientId, ct);
        var text = Hl7Order(r, p, Items(r.TestsJson), d, (await SettingsAsync(ct)).Facility, clock.GetUtcNow(), NextControlId(r));
        return CheckOrder(text, d.Kind);
    }

    private static string[] Fields(string seg) => seg.Split('|');
    private static string F(string[] f, int n, bool msh = false) { var i = msh ? n - 1 : n; return i < f.Length ? f[i] : ""; }

    /// <summary>
    /// Checks an ORM^O01 against what HISO 10008.2:2024 (NZ pathology and radiology messaging, HL7 v2.4) and HealthLink need and BrightPAS can check
    /// without the laboratory: message type, version, control id length, receiving application and EDI account, patient identity (NHI), the ordering
    /// practitioner (CPN), and a coded test on every OBR. Problems stop the send; warnings are shown only.
    /// </summary>
    public static OrderCheck CheckOrder(string text, DestinationKind kind)
    {
        var problems = new List<string>(); var warnings = new List<string>();
        var segs = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var msh = segs.FirstOrDefault(s => s.StartsWith("MSH|", StringComparison.Ordinal));
        if (msh is null) return new(text, ["No MSH segment."], []);
        var m = Fields(msh);
        if (F(m, 9, true) != "ORM^O01") problems.Add("The message type is not ORM^O01.");
        if (F(m, 12, true) != "2.4") problems.Add("The HL7 version is not 2.4.");
        var control = F(m, 10, true);
        if (control.Length is 0 or > 20) problems.Add("The message control id must be 1 to 20 characters.");
        if (F(m, 4, true).Length == 0) problems.Add("Our sending facility code is missing (lab request settings).");
        if (kind == DestinationKind.HealthLink && (F(m, 5, true).Length == 0 || F(m, 6, true).Length == 0))
            problems.Add("The laboratory's receiving application and HealthLink EDI account are missing.");
        var pid = segs.FirstOrDefault(s => s.StartsWith("PID|", StringComparison.Ordinal));
        if (pid is null) problems.Add("No PID (patient) segment.");
        else
        {
            var f = Fields(pid);
            var id = F(f, 3).Split('^');
            if (id.Length > 3 && id[3] == "NHI")
            {
                if (!BrightPAS.Core.Patients.NhiValidator.Validate(id[0]).IsValid) problems.Add("The patient's NHI number is not valid.");
            }
            else warnings.Add("The patient has no NHI number – the laboratory may not match the result to the right person.");
            if (F(f, 5).Split('^')[0].Length == 0) problems.Add("The patient's family name is missing.");
            if (F(f, 7).Length != 8) problems.Add("The patient's date of birth is missing.");
            if (F(f, 8) is not ("F" or "M" or "O" or "U")) problems.Add("The patient's sex is missing.");
        }
        var orcs = segs.Where(s => s.StartsWith("ORC|", StringComparison.Ordinal)).Select(Fields).ToList();
        var obrs = segs.Where(s => s.StartsWith("OBR|", StringComparison.Ordinal)).Select(Fields).ToList();
        if (obrs.Count == 0) problems.Add("No tests (OBR segments).");
        if (orcs.Count != obrs.Count) problems.Add("Each test needs its own ORC and OBR.");
        foreach (var o in orcs)
        {
            if (F(o, 1) != "NW") problems.Add("ORC-1 must be NW (new order).");
            if (F(o, 2).Length == 0) problems.Add("ORC-2 placer order number is missing.");
        }
        var who = orcs.Select(o => F(o, 12).Split('^')).FirstOrDefault();
        if (who is null || who.Length < 2 || who[1].Length == 0) problems.Add("The requesting practitioner's name is missing.");
        else if (!HpiCpn().IsMatch(who[0])) warnings.Add("The requesting practitioner has no HPI number (CPN) – HealthLink laboratories normally need it to send results back.");
        foreach (var o in obrs)
            if (F(o, 4).Split('^')[0].Length == 0) problems.Add($"Test {F(o, 1)} has no code.");
        return new(text, problems.Distinct(StringComparer.Ordinal).ToList(), warnings);
    }

    /// <summary>An HL7 v2.4 ORM^O01 new order (HISO 10008.2): one ORC/OBR per test, placer order number = the request number (results come back with it).</summary>
    public static string Hl7Order(LabRequest r, Patient p, IReadOnlyList<SheetItem> tests, LabDestination d, string facility, DateTimeOffset now, string? controlId = null)
    {
        var ts = now.ToNz().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var sex = p.Sex switch { BirthSex.Female => "F", BirthSex.Male => "M", BirthSex.Indeterminate => "O", _ => "U" };
        // XCN with the Medical Council as assigning authority (CPN), as HISO 10008.2 asks for practitioners.
        static string Xcn(string? hpi, string? name) => $"{H(hpi)}^{H(name)}^^^^^^^{(string.IsNullOrEmpty(hpi) ? "" : "NZMC")}";
        var requester = Xcn(r.RequesterHpi, r.RequesterName);
        var copies = Copies(r.CopiesJson);
        var sb = new StringBuilder();
        void Seg(string s) => sb.Append(s).Append('\r');
        Seg($"MSH|^~\\&|BRIGHTPAS|{H(facility)}|{H(d.ReceivingApp ?? d.Code)}|{H(d.ReceivingFacility ?? d.Code)}|{ts}||ORM^O01|{H(controlId ?? NextControlId(r))}|P|2.4|||AL|NE|NZL");
        Seg($"PID|1||{H(p.Nhi ?? p.Mrn)}^^^{(p.Nhi is null ? H(facility) : "NHI")}^{(p.Nhi is null ? "MR" : "NI")}||{H(p.FamilyName)}^{H(p.GivenNames)}||{p.DateOfBirth:yyyyMMdd}|{sex}|||{H(p.AddressLine1)}^{H(p.AddressLine2)}^{H(p.City)}^^{H(p.Postcode)}^NZL||{H(p.MobilePhone ?? p.HomePhone)}");
        Seg($"PV1|1|O|||||{requester}");
        var funding = r.Funding switch { RequestFunding.Acc => $"ACC {r.AccClaim}", RequestFunding.Insurer => $"Insurer {r.InsurerRef}", RequestFunding.Private => "Private – patient pays", RequestFunding.Overseas => "Overseas visitor – not eligible for public funding", _ => "Publicly funded" };
        var n = 0;
        foreach (var t in tests)
        {
            n++;
            Seg($"ORC|NW|{H(r.Number)}||{H(r.Number)}|||^^^^^{(r.Priority == RequestPriority.Urgent ? "S" : "R")}||{ts}|||{requester}");
            Seg($"OBR|{n}|{H(r.Number)}||{H(t.Code)}^{H(t.Name)}^L|{(r.Priority == RequestPriority.Urgent ? "S" : "R")}|{ts}|||||||{H(r.ClinicalNotes)}||{H(t.Tube)}|{requester}||||||||||^^^^^{(r.Priority == RequestPriority.Urgent ? "S" : "R")}||{string.Join('~', copies.Select(c => Xcn(c.Hpi, c.Name)))}");
        }
        Seg($"NTE|1|P|Funding: {H(funding)}{(r.Fasting ? "; patient fasting" : "")}");
        return sb.ToString();
    }

    /// <summary>Groups the ticked tests by the tube they are taken in – one label per tube.</summary>
    public static IReadOnlyList<TubeGroup> Tubes(IReadOnlyList<SheetItem> tests) =>
        tests.GroupBy(t => string.IsNullOrWhiteSpace(t.Tube) ? "Tube" : t.Tube, StringComparer.Ordinal).Select(g => new TubeGroup(g.Key, g.Select(t => t.Code).ToList())).ToList();

    /// <summary>Tube labels (ZPL, 50 × 25 mm unless the printer says otherwise): patient, NHI, date of birth, the request barcode, the tube and its tests.</summary>
    public static string TubeLabelsZpl(LabRequest r, Patient p, int dpi = 300, int widthMm = 50, int lengthMm = 25)
    {
        int dots(int mm) => (int)Math.Round(mm * dpi / 25.4);
        int f(int pt) => (int)Math.Round(pt * dpi / 72.0);
        var (w, len, m) = (dots(widthMm), dots(lengthMm), dots(2));
        var sb = new StringBuilder();
        foreach (var tube in Tubes(Items(r.TestsJson)))
        {
            sb.Append("^XA^CI28").Append(CultureInfo.InvariantCulture, $"^PW{w}^LL{len}");
            sb.Append(CultureInfo.InvariantCulture, $"^FO{m},{m}^A0N,{f(9)},{f(9)}^FB{w - 2 * m},1,0,L^FD{LabelService.Z(p.FamilyName.ToUpperInvariant())}, {LabelService.Z(p.GivenNames)}^FS");
            sb.Append(CultureInfo.InvariantCulture, $"^FO{m},{m + f(11)}^A0N,{f(7)},{f(7)}^FDNHI {LabelService.Z(p.Nhi ?? "-")}  DOB {p.DateOfBirth:dd/MM/yyyy}^FS");
            sb.Append(CultureInfo.InvariantCulture, $"^FO{m},{m + f(20)}^BY2^BCN,{f(14)},N,N,N^FD{LabelService.Z(r.Number)}^FS");
            sb.Append(CultureInfo.InvariantCulture, $"^FO{m},{m + f(36)}^A0N,{f(7)},{f(7)}^FB{w - 2 * m},1,0,L^FD{LabelService.Z(r.Number)} {LabelService.Z(tube.Tube)}: {LabelService.Z(string.Join(' ', tube.Codes))}^FS");
            sb.Append("^PQ1^XZ");
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ results back: copies and release
    /// <summary>Links a result that names one of our requests: the request becomes resulted and copies are made for each copy-to doctor. Safe to call again.</summary>
    public async Task<int> ResultArrivedAsync(ResultFound f, CancellationToken ct = default)
    {
        var number = (f.PlacerOrderNumber ?? "").Trim().ToUpperInvariant();
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Number == number, ct);
        if (r is null || r.Status == RequestStatus.Cancelled) return 0;
        if (f.PatientId is { } pid && pid != r.PatientId) return 0; // the labs inbox matched another patient – leave it for a person to check
        if (r.Status != RequestStatus.Resulted) r.Status = RequestStatus.Resulted;
        var made = 0;
        var existing = await db.Copies.Where(c => c.ReportId == f.ReportId).Select(c => c.ToName).ToListAsync(ct);
        foreach (var c in Copies(r.CopiesJson).Where(c => !existing.Contains(c.Name)))
        {
            db.Copies.Add(new ResultCopy { RequestId = r.Id, ReportId = f.ReportId, ToName = c.Name, ToHpi = c.Hpi, ToEdi = c.Edi, CreatedAt = clock.GetUtcNow() });
            made++;
        }
        await db.SaveChangesAsync(ct);
        return made;
    }

    public async Task<IReadOnlyList<CopyRow>> CopiesAsync(CopyStatus? status, CancellationToken ct = default)
    {
        var q = db.Copies.AsNoTracking();
        if (status is { } s) q = q.Where(x => x.Status == s);
        var list = await q.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct);
        var rids = list.Select(x => x.RequestId).Distinct().ToList();
        var numbers = await db.Requests.AsNoTracking().Where(x => rids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Number, ct);
        return list.Select(c => new CopyRow(c.Id, c.RequestId, numbers.GetValueOrDefault(c.RequestId, "?"), c.ReportId, c.ToName, c.ToHpi, c.ToEdi, c.Status.ToString(), c.CreatedAt, c.SentAt, c.FileName)).ToList();
    }

    /// <summary>
    /// Sends waiting copies: a doctor with an EDI account gets an HL7 file in the copies folder (HealthLink delivers it);
    /// the rest go on the "to print" list. <paramref name="resultMessage"/> turns a report into the HL7 text to send.
    /// </summary>
    public async Task<(int Sent, int ToPrint)> SendCopiesAsync(Func<Guid, CopyTo, Task<string?>> resultMessage, CancellationToken ct = default)
    {
        var settings = await SettingsAsync(ct);
        var waiting = await db.Copies.Where(c => c.Status == CopyStatus.Waiting).OrderBy(c => c.CreatedAt).Take(200).ToListAsync(ct);
        var (sent, print) = (0, 0);
        foreach (var c in waiting)
        {
            if (string.IsNullOrWhiteSpace(c.ToEdi) || string.IsNullOrWhiteSpace(settings.CopiesFolder)) { c.Status = CopyStatus.Print; print++; continue; }
            var text = await resultMessage(c.ReportId, new CopyTo(c.ToName, c.ToHpi, null, c.ToEdi));
            if (text is null) { c.Status = CopyStatus.Print; print++; continue; }
            var file = $"COPY-{c.Id:N}.hl7";
            try
            {
                Directory.CreateDirectory(settings.CopiesFolder);
                await File.WriteAllTextAsync(Path.Combine(settings.CopiesFolder, file + ".tmp"), text, new UTF8Encoding(false), ct);
                File.Move(Path.Combine(settings.CopiesFolder, file + ".tmp"), Path.Combine(settings.CopiesFolder, file), true);
                (c.Status, c.SentAt, c.FileName) = (CopyStatus.Sent, clock.GetUtcNow(), file);
                sent++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                break; // folder not reachable – try again next time
            }
        }
        await db.SaveChangesAsync(ct);
        return (sent, print);
    }

    public async Task<string?> MarkCopyPrintedAsync(Guid id, string user, CancellationToken ct = default)
    {
        var c = await db.Copies.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Copy not found.";
        if (c.Status == CopyStatus.Sent) return "This copy was already sent.";
        (c.Status, c.SentAt, c.FileName) = (CopyStatus.Sent, clock.GetUtcNow(), "printed");
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Print", "ResultCopy", c.Id.ToString(), reason: $"to {c.ToName}", ct: ct);
        return null;
    }

    public async Task<string?> ReleaseAsync(Guid reportId, Guid patientId, string? note, string user, CancellationToken ct = default)
    {
        if ((note?.Length ?? 0) > 1000) return "The note for the patient: up to 1000 characters.";
        var rel = await db.Releases.SingleOrDefaultAsync(x => x.ReportId == reportId, ct);
        if (rel is null) { rel = new ResultRelease { ReportId = reportId, PatientId = patientId }; db.Releases.Add(rel); }
        (rel.PatientId, rel.ReleasedAt, rel.ReleasedBy, rel.Note) = (patientId, clock.GetUtcNow(), user, Trim(note, 1000));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Release", "LabResult", reportId.ToString(), patientId.ToString(), reason: "shown to the patient in the portal", ct: ct);
        return null;
    }

    public async Task<string?> UnreleaseAsync(Guid reportId, string user, CancellationToken ct = default)
    {
        var rel = await db.Releases.SingleOrDefaultAsync(x => x.ReportId == reportId, ct);
        if (rel is null) return "This result is not released.";
        db.Releases.Remove(rel);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Unrelease", "LabResult", reportId.ToString(), rel.PatientId.ToString(), ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<ResultRelease>> ReleasesAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Releases.AsNoTracking().Where(x => x.PatientId == patientId).OrderByDescending(x => x.ReleasedAt).ToListAsync(ct);

    // ------------------------------------------------------------------ standing orders
    public async Task<(StandingOrder? Order, IReadOnlyList<string> Errors)> CreateStandingAsync(StandingInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Trim().Length > 150) errors.Add("Give the standing order a title, e.g. \"Monthly INR\".");
        var codes = (r.Codes ?? []).Select(c => (c ?? "").Trim().ToUpperInvariant()).Distinct(StringComparer.Ordinal).ToList();
        var tests = StandardSheet.Where(i => codes.Contains(i.Code, StringComparer.Ordinal)).ToList();
        if (codes.Count is 0 or > MaxTests || tests.Count != codes.Count) errors.Add("Tick the tests to repeat.");
        if (r.EveryDays is < 1 or > 366) errors.Add("Repeat every 1 to 366 days.");
        if (r.Remaining is < 0 or > 100) errors.Add("Repeat up to 100 times (0 = until the end date).");
        var today = NzTime.Today(clock);
        if (r.FirstDue < today.AddDays(-1) || r.FirstDue > today.AddYears(2)) errors.Add("The first one is due from today, within two years.");
        if (r.EndsOn is { } end && end < r.FirstDue) errors.Add("The end date is after the first one.");
        if (r.Remaining == 0 && r.EndsOn is null) errors.Add("Give how many times or an end date.");
        if (string.IsNullOrWhiteSpace(r.RequesterName)) errors.Add("Give the requesting clinician's name.");
        if (Blank(r.RequesterHpi) is { } hpi && !HpiCpn().IsMatch(hpi.ToUpperInvariant())) errors.Add("The HPI number (CPN) is five characters, like 12ABC.");
        if (r.DestinationId is { } d && !await db.Destinations.AnyAsync(x => x.Id == d && x.IsActive, ct)) errors.Add("Choose the laboratory.");
        if (errors.Count > 0) return (null, errors);
        var o = new StandingOrder
        {
            PatientId = r.PatientId,
            Title = r.Title.Trim(),
            TestsJson = JsonSerializer.Serialize(tests, JsonSerializerOptions.Web),
            DestinationId = r.DestinationId,
            EveryDays = r.EveryDays,
            Remaining = r.Remaining,
            NextDue = r.FirstDue,
            EndsOn = r.EndsOn,
            Reason = Trim(r.Reason, 500),
            RequesterName = Trim(r.RequesterName, 150)!,
            RequesterHpi = Blank(r.RequesterHpi)?.ToUpperInvariant(),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Standing.Add(o);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "StandingOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Title} every {o.EveryDays} days from {o.NextDue:yyyy-MM-dd}", ct: ct);
        return (o, []);
    }

    public async Task<string?> StopStandingAsync(Guid id, string user, CancellationToken ct = default)
    {
        var o = await db.Standing.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return "Standing order not found.";
        if (!o.Active) return "This standing order has already stopped.";
        o.Active = false;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Stop", "StandingOrder", o.Id.ToString(), o.PatientId.ToString(), reason: o.Title, ct: ct);
        return null;
    }

    /// <summary>Standing orders, with which are due soon (recall list) and which are overdue.</summary>
    public async Task<IReadOnlyList<StandingRow>> StandingAsync(Guid? patientId, bool activeOnly, CancellationToken ct = default)
    {
        var q = db.Standing.AsNoTracking().Where(x => !activeOnly || x.Active);
        if (patientId is { } pid) q = q.Where(x => x.PatientId == pid);
        var list = await q.OrderBy(x => x.NextDue).Take(500).ToListAsync(ct);
        var pids = list.Select(x => x.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var today = NzTime.Today(clock);
        var ahead = (await SettingsAsync(ct)).MakeDaysAhead;
        return list.Select(o =>
        {
            pts.TryGetValue(o.PatientId, out var p);
            return new StandingRow(o.Id, o.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, p?.MobilePhone, o.Title, Items(o.TestsJson), o.EveryDays, o.Remaining,
                o.NextDue, o.EndsOn, o.Reason, o.Active, o.Active && o.NextDue <= today.AddDays(ahead), o.Active && o.NextDue < today, o.LastMade);
        }).ToList();
    }

    /// <summary>Makes the next request for every standing order due within the "days ahead" window, and moves it on. Run daily.</summary>
    public async Task<int> MakeDueAsync(CancellationToken ct = default)
    {
        var settings = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        var until = today.AddDays(settings.MakeDaysAhead);
        var due = await db.Standing.Where(x => x.Active && x.NextDue <= until).OrderBy(x => x.NextDue).Take(200).ToListAsync(ct);
        var made = 0;
        foreach (var o in due)
        {
            if (o.LastMade != o.NextDue)
            {
                var tests = Items(o.TestsJson);
                var (req, errors) = await CreateAsync(new RequestInput(o.PatientId, o.DestinationId, null, tests.Select(t => t.Code).ToList(), RequestPriority.Routine, false, RequestFunding.Public,
                    null, null, $"Standing order: {o.Title}{(o.Reason is null ? "" : " – " + o.Reason)}", o.RequesterName, o.RequesterHpi, null), "system", ct, o.Id);
                if (req is null) continue; // e.g. no laboratory chosen yet – it stays on the recall list
                o.LastMade = o.NextDue;
                made++;
            }
            o.NextDue = o.NextDue.AddDays(o.EveryDays);
            if (o.Remaining > 0 && --o.Remaining == 0) o.Active = false;
            if (o.EndsOn is { } end && o.NextDue > end) o.Active = false;
            await db.SaveChangesAsync(ct);
        }
        return made;
    }

    // ------------------------------------------------------------------ helpers
    public static IReadOnlyList<SheetItem> Items(string json)
    {
        try { return JsonSerializer.Deserialize<List<SheetItem>>(json, JsonSerializerOptions.Web) ?? []; }
        catch (JsonException) { return []; }
    }

    public static IReadOnlyList<CopyTo> Copies(string json)
    {
        try { return JsonSerializer.Deserialize<List<CopyTo>>(json, JsonSerializerOptions.Web) ?? []; }
        catch (JsonException) { return []; }
    }

    internal static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : (s.Trim().Length > max ? s.Trim()[..max] : s.Trim());
    internal static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    [GeneratedRegex("^[A-Za-z0-9_-]+$")] private static partial Regex CodeText();
    [GeneratedRegex("^[0-9]{2}[A-Z]{3}$")] private static partial Regex HpiCpn();
    [GeneratedRegex("^[A-Z0-9]{1,12}$")] private static partial Regex AccClaim();
}
