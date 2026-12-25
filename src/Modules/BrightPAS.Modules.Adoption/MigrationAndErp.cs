using System.Globalization;
using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Patients;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Adoption;

/// <summary>Small RFC 4180 CSV reader (quoted fields, doubled quotes, commas and line breaks inside quotes).</summary>
public static class CsvText
{
    /// <summary>Splits CSV text into rows and cells, with quotes and line breaks inside quotes.</summary>
    public static List<string[]> Parse(string text)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else field.Append(ch);
            }
            else if (ch == '"' && field.Length == 0) quoted = true;
            else if (ch == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (ch is '\r' or '\n')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString()); field.Clear();
                if (row.Count > 1 || row[0].Length > 0) rows.Add([.. row]);
                row.Clear();
            }
            else field.Append(ch);
        }
        row.Add(field.ToString());
        if (row.Count > 1 || row[0].Length > 0) rows.Add([.. row]);
        return rows;
    }

    /// <summary>A cell safe to open in a spreadsheet (no formulas).</summary>
    public static string Cell(string? v)
    {
        var s = v ?? "";
        if (s.Length > 0 && s[0] is '=' or '+' or '-' or '@' or '\t' or '\r') s = "'" + s;
        return s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s;
    }

    public static string Row(params string?[] cells) => string.Join(",", cells.Select(Cell));
}

/// <summary>Returned by MigrationService.Read, and passed to MigrationService.DuplicatesAsync.</summary>
public sealed record MigrationRow(int RowNumber, PatientRegistration Patient, string? OldId);

/// <summary>
/// Data migration (0.79.0, ADR 0096): patients from an old system as a CSV file. Check first (nothing saved but the check),
/// then import; a batch can be undone for 30 days as long as the patients have not been used since.
/// </summary>
public sealed class MigrationService(MigDbContext db, PatientsDbContext patients, PatientService register, AuditWriter audit, TimeProvider clock)
{
    public const int MaxRows = 20000;
    public const int MaxChars = 10_000_000;

    public static readonly IReadOnlyDictionary<string, string[]> Columns = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["family"] = ["family_name", "familyname", "family", "surname", "last_name", "lastname"],
        ["given"] = ["given_names", "givennames", "given", "first_name", "firstname", "first_names"],
        ["dob"] = ["date_of_birth", "dateofbirth", "dob", "birth_date"],
        ["sex"] = ["sex", "birth_sex", "gender_at_birth"],
        ["nhi"] = ["nhi", "nhi_number"],
        ["mobile"] = ["mobile", "mobile_phone", "cell"],
        ["home"] = ["home_phone", "phone"],
        ["email"] = ["email", "email_address"],
        ["address1"] = ["address1", "address_line1", "address"],
        ["address2"] = ["address2", "address_line2"],
        ["suburb"] = ["suburb"],
        ["city"] = ["city", "town"],
        ["postcode"] = ["postcode", "post_code", "zip"],
        ["oldid"] = ["old_id", "external_id", "legacy_id", "id"],
    };

    private static readonly string[] DateFormats = ["yyyy-MM-dd", "d/MM/yyyy", "dd/MM/yyyy", "d/M/yyyy", "yyyyMMdd"];

    public static BirthSex? Sex(string? s) => (s ?? "").Trim().ToUpperInvariant() switch
    {
        "F" or "FEMALE" => BirthSex.Female,
        "M" or "MALE" => BirthSex.Male,
        "I" or "X" or "INDETERMINATE" => BirthSex.Indeterminate,
        "U" or "UNKNOWN" or "" => BirthSex.Unknown,
        _ => null,
    };

    /// <summary>Reads the file into registrations and problems (pure: no database).</summary>
    public static (List<MigrationRow> Rows, List<string> Problems, int Total) Read(string text, DateOnly today)
    {
        var problems = new List<string>();
        var rows = new List<MigrationRow>();
        var all = CsvText.Parse(text.TrimStart('﻿'));
        if (all.Count < 2) return (rows, ["The file needs a heading row and at least one patient."], 0);
        var head = all[0].Select(h => h.Trim().ToLowerInvariant().Replace(' ', '_')).ToList();
        int Col(string key) => Columns[key].Select(n => head.IndexOf(n)).FirstOrDefault(i => i >= 0, -1);
        var map = Columns.Keys.ToDictionary(k => k, Col, StringComparer.Ordinal);
        foreach (var need in new[] { "family", "given", "dob" })
            if (map[need] < 0) problems.Add($"No column for {need switch { "family" => "family name", "given" => "given names", _ => "date of birth" }} (heading row: {string.Join(", ", head.Take(20))}).");
        if (problems.Count > 0) return (rows, problems, all.Count - 1);
        for (var i = 1; i < all.Count; i++)
        {
            var r = all[i];
            string? V(string key) => map[key] is var c && c >= 0 && c < r.Length && r[c].Trim().Length > 0 ? r[c].Trim() : null;
            var n = i + 1;
            var errs = new List<string>();
            if (V("family") is null) errs.Add("family name missing");
            if (V("given") is null) errs.Add("given names missing");
            DateOnly dob = default;
            if (V("dob") is not { } d || !DateOnly.TryParseExact(d, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out dob)) errs.Add("date of birth not a date (use 2001-12-31 or 31/12/2001)");
            else if (dob > today || dob < new DateOnly(1900, 1, 1)) errs.Add("date of birth not possible");
            var sex = Sex(V("sex"));
            if (sex is null) errs.Add("sex not F, M, X or U");
            if (V("nhi") is { } nhi && !NhiValidator.Validate(nhi).IsValid) errs.Add($"NHI {nhi} not valid");
            if (V("email") is { } em && (em.Length > 200 || !em.Contains('@', StringComparison.Ordinal))) errs.Add("email not valid");
            if (errs.Count > 0) { if (problems.Count < 200) problems.Add($"Row {n}: {string.Join("; ", errs)}."); continue; }
            rows.Add(new(n, new PatientRegistration(V("family")!, V("given")!, dob, sex!.Value, Nhi: V("nhi")?.ToUpperInvariant(), MobilePhone: V("mobile"), HomePhone: V("home"), Email: V("email"),
                AddressLine1: V("address1"), AddressLine2: V("address2"), Suburb: V("suburb"), City: V("city"), Postcode: V("postcode")), V("oldid")));
        }
        return (rows, problems, all.Count - 1);
    }

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private async Task<HashSet<int>> DuplicatesAsync(IReadOnlyList<MigrationRow> rows, CancellationToken ct)
    {
        var dup = new HashSet<int>();
        var nhis = rows.Where(r => r.Patient.Nhi is not null).Select(r => r.Patient.Nhi!).Distinct().ToList();
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in nhis.Chunk(500)) known.UnionWith(await patients.Patients.Where(p => p.Nhi != null && chunk.Contains(p.Nhi)).Select(p => p.Nhi!).ToListAsync(ct));
        var dobs = rows.Select(r => r.Patient.DateOfBirth).Distinct().ToList();
        var people = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in dobs.Chunk(500))
            foreach (var p in await patients.Patients.Where(p => p.MergedIntoId == null && chunk.Contains(p.DateOfBirth)).Select(p => new { p.FamilyNameSearch, p.GivenNamesSearch, p.DateOfBirth }).ToListAsync(ct))
                people.Add($"{p.FamilyNameSearch}|{p.GivenNamesSearch}|{p.DateOfBirth:yyyyMMdd}");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            var key = $"{PatientService.SearchKey(r.Patient.FamilyName)}|{PatientService.SearchKey(r.Patient.GivenNames)}|{r.Patient.DateOfBirth:yyyyMMdd}";
            if ((r.Patient.Nhi is { } n && known.Contains(n)) || people.Contains(key) || !seen.Add(key) || (r.Patient.Nhi is { } n2 && !seen.Add("NHI|" + n2))) dup.Add(r.RowNumber);
        }
        return dup;
    }

    public async Task<(MigBatch? Batch, string? Error)> CheckAsync(string? fileName, string? text, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return (null, "Choose a CSV file.");
        if (text.Length > MaxChars) return (null, "The file is too big – split it into files of up to 20,000 patients.");
        var (rows, problems, total) = Read(text, Today);
        if (total > MaxRows) return (null, $"Up to {MaxRows:N0} patients per file.");
        var dup = rows.Count > 0 ? await DuplicatesAsync(rows, ct) : [];
        foreach (var r in rows.Where(r => dup.Contains(r.RowNumber)).Take(Math.Max(0, 200 - problems.Count)))
            problems.Add($"Row {r.RowNumber}: {r.Patient.FamilyName}, {r.Patient.GivenNames} looks like a patient already in BrightPAS (or twice in the file) – will be skipped.");
        var b = new MigBatch
        {
            FileName = Path.GetFileName(fileName ?? "patients.csv") is { Length: > 0 and <= 260 } f ? f : "patients.csv",
            Rows = total,
            Ready = rows.Count - dup.Count,
            Duplicates = dup.Count,
            Errors = total - rows.Count,
            Problems = string.Join("\n", problems),
            Content = rows.Count - dup.Count > 0 ? text : null,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Batches.Add(b);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Check", "MigrationBatch", b.Id.ToString(), reason: $"{b.Rows} rows, {b.Ready} ready, {b.Duplicates} duplicates, {b.Errors} with problems", ct: ct);
        return (b, null);
    }

    public Task<List<MigBatch>> BatchesAsync(CancellationToken ct = default) =>
        db.Batches.AsNoTracking().OrderByDescending(b => b.CreatedAt).Take(50).Select(b => new MigBatch
        {
            Id = b.Id,
            Kind = b.Kind,
            FileName = b.FileName,
            Status = b.Status,
            Rows = b.Rows,
            Ready = b.Ready,
            Duplicates = b.Duplicates,
            Errors = b.Errors,
            Imported = b.Imported,
            Problems = b.Problems,
            CreatedAt = b.CreatedAt,
            CreatedBy = b.CreatedBy,
            ImportedAt = b.ImportedAt,
            ImportedBy = b.ImportedBy,
            UndoneAt = b.UndoneAt,
            UndoneBy = b.UndoneBy,
        }).ToListAsync(ct);

    /// <summary>Imports the ready rows of a checked batch; duplicates and rows with problems are skipped. Needs a second person when the policy says so (caller).</summary>
    public async Task<(int Imported, string? Error)> ImportAsync(Guid id, string user, CancellationToken ct = default)
    {
        var b = await db.Batches.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (b is null) return (0, "Batch not found.");
        if (b.Status != BatchStatus.Checked || b.Content is null) return (0, "Only a checked batch with patients ready can be imported.");
        if (string.Equals(b.CreatedBy, user, StringComparison.OrdinalIgnoreCase) is false && b.CreatedAt < clock.GetUtcNow().AddDays(-7)) return (0, "This check is over a week old – check the file again.");
        var (rows, _, _) = Read(b.Content, Today);
        var dup = await DuplicatesAsync(rows, ct);
        var done = 0;
        foreach (var r in rows.Where(r => !dup.Contains(r.RowNumber)))
        {
            var res = await register.RegisterAsync(r.Patient, user, ct);
            if (res.Patient is not { } p) continue;
            db.Rows.Add(new MigRow { BatchId = b.Id, RowNumber = r.RowNumber, PatientId = p.Id, Mrn = p.Mrn, OldId = r.OldId is { Length: > 50 } o ? o[..50] : r.OldId });
            done++;
            if (done % 200 == 0) await db.SaveChangesAsync(ct);
        }
        b.Status = BatchStatus.Imported; b.Imported = done; b.ImportedAt = clock.GetUtcNow(); b.ImportedBy = user; b.Content = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Import", "MigrationBatch", b.Id.ToString(), reason: $"{done} patients", ct: ct);
        return (done, null);
    }

    /// <summary>Undoes an import within 30 days: patients that have been used since (bookings, notes…) are kept and listed.</summary>
    public async Task<(int Removed, IReadOnlyList<string> Kept, string? Error)> UndoAsync(Guid id, string user, CancellationToken ct = default)
    {
        var b = await db.Batches.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (b is null) return (0, [], "Batch not found.");
        if (b.Status != BatchStatus.Imported) return (0, [], "Only an imported batch can be undone.");
        if (b.ImportedAt < clock.GetUtcNow().AddDays(-30)) return (0, [], "Imports can be undone for 30 days only.");
        var rows = await db.Rows.Where(r => r.BatchId == id).ToListAsync(ct);
        var kept = new List<string>();
        var removed = 0;
        foreach (var r in rows)
        {
            var p = await patients.Patients.Include(x => x.Ethnicities).SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
            if (p is null) { db.Rows.Remove(r); continue; }
            if (p.UpdatedAt is not null || p.MergedIntoId is not null) { kept.Add($"{p.Mrn} (changed since import)"); continue; }
            patients.Patients.Remove(p);
            try { await patients.SaveChangesAsync(ct); removed++; db.Rows.Remove(r); }
            catch (DbUpdateException) { patients.ChangeTracker.Clear(); kept.Add($"{r.Mrn} (already used elsewhere)"); }
        }
        b.Status = BatchStatus.Undone; b.UndoneAt = clock.GetUtcNow(); b.UndoneBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Undo", "MigrationBatch", b.Id.ToString(), reason: $"{removed} removed, {kept.Count} kept", ct: ct);
        return (removed, kept, null);
    }

    public const string Template = "family_name,given_names,date_of_birth,sex,nhi,mobile,home_phone,email,address1,address2,suburb,city,postcode,old_id\r\n";
}

/// <summary>Request body for PUT /api/erp/settings.</summary>
public sealed record ErpSettingsEdit(ErpSystem System, string? Company, string? Currency, string? ReceivablesAccount, string? SalesAccount, string? TaxAccount, string? BankAccount, string? CostCentre, string? JournalSource, string? TimeCode);

/// <summary>One general ledger line (debit or credit).</summary>
public sealed record JournalLine(DateOnly Date, string Account, decimal Debit, decimal Credit, string Description);
/// <summary>Hours worked by one person on one day.</summary>
public sealed record TimeLine(string Name, string PayrollId, DateOnly Date, decimal Hours, string? Area);

/// <summary>
/// Finance, HR and payroll links (0.79.0, ADR 0096): journals and time sheets as import files for Oracle Fusion (general ledger
/// interface and time cards), SAP S/4HANA (journal entry upload and CATS time) and Workday (EIB spreadsheets). The column layouts
/// follow each product's standard import templates – check them against the customer's own configuration before the first load.
/// </summary>
public sealed class ErpService(ErpDbContext db, AuditWriter audit, TimeProvider clock)
{
    public async Task<ErpSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct) ?? new ErpSettings();

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(ErpSettingsEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(e.System)) errors.Add("Choose the finance system.");
        if (e.Currency is not { Length: 3 } || !e.Currency.All(char.IsAsciiLetterUpper)) errors.Add("Currency: three capital letters, e.g. NZD.");
        foreach (var (name, v) in new[] { ("Receivables account", e.ReceivablesAccount), ("Sales account", e.SalesAccount), ("Tax account", e.TaxAccount), ("Bank account", e.BankAccount) })
            if (string.IsNullOrWhiteSpace(v) || v.Length > 60) errors.Add($"{name}: required (up to 60 characters).");
        foreach (var v in new[] { e.Company, e.CostCentre, e.JournalSource, e.TimeCode })
            if ((v?.Length ?? 0) > 60) errors.Add("Each code: up to 60 characters.");
        if (errors.Count > 0) return errors;
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new ErpSettings(); db.Settings.Add(s); }
        s.System = e.System; s.Company = e.Company?.Trim() ?? ""; s.Currency = e.Currency!; s.ReceivablesAccount = e.ReceivablesAccount!.Trim(); s.SalesAccount = e.SalesAccount!.Trim();
        s.TaxAccount = e.TaxAccount!.Trim(); s.BankAccount = e.BankAccount!.Trim(); s.CostCentre = e.CostCentre?.Trim() ?? ""; s.JournalSource = string.IsNullOrWhiteSpace(e.JournalSource) ? "BrightPAS" : e.JournalSource.Trim();
        s.TimeCode = string.IsNullOrWhiteSpace(e.TimeCode) ? "Regular" : e.TimeCode.Trim(); s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "ErpSettings", "1", ct: ct);
        return [];
    }

    public async Task RecordAsync(string kind, ErpSystem system, DateOnly from, DateOnly to, int lines, decimal total, string fileName, string user, CancellationToken ct = default)
    {
        db.Exports.Add(new ErpExport { Kind = kind, System = system, FromDay = from, ToDay = to, Lines = lines, Total = total, FileName = fileName, CreatedAt = clock.GetUtcNow(), CreatedBy = user });
        await db.SaveChangesAsync(ct);
    }

    public Task<List<ErpExport>> ExportsAsync(CancellationToken ct = default) => db.Exports.AsNoTracking().OrderByDescending(e => e.CreatedAt).Take(50).ToListAsync(ct);

    private static string M(decimal v) => v == 0 ? "" : v.ToString("0.00", CultureInfo.InvariantCulture);
    private static string H(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static byte[] Bytes(StringBuilder sb) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];

    /// <summary>Journal file in the chosen system's layout. Debits must equal credits.</summary>
    public static (byte[] File, string Name) Journal(ErpSettings s, IReadOnlyList<JournalLine> lines, DateOnly from, DateOnly to)
    {
        var sb = new StringBuilder();
        var batch = $"{s.JournalSource}-{from:yyyyMMdd}-{to:yyyyMMdd}";
        switch (s.System)
        {
            case ErpSystem.Oracle:
                sb.Append(CsvText.Row("STATUS", "LEDGER_NAME", "ACCOUNTING_DATE", "USER_JE_SOURCE_NAME", "USER_JE_CATEGORY_NAME", "CURRENCY_CODE", "ACTUAL_FLAG", "SEGMENT1", "SEGMENT2", "ENTERED_DR", "ENTERED_CR", "REFERENCE1", "REFERENCE10")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row("NEW", s.Company, l.Date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture), s.JournalSource, "Sales", s.Currency, "A", s.CostCentre, l.Account, M(l.Debit), M(l.Credit), batch, l.Description)).Append("\r\n");
                return (Bytes(sb), $"Oracle-GL-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            case ErpSystem.Sap:
                sb.Append(CsvText.Row("Batch ID", "Company Code", "Document Type", "Document Date", "Posting Date", "Transaction Currency", "Reference", "G/L Account", "Debit", "Credit", "Cost Center", "Item Text")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(batch, s.Company, "SA", l.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture), l.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture), s.Currency, s.JournalSource, l.Account, M(l.Debit), M(l.Credit), s.CostCentre, l.Description)).Append("\r\n");
                return (Bytes(sb), $"SAP-Journal-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            case ErpSystem.Workday:
                sb.Append(CsvText.Row("Journal Key", "Company", "Accounting Date", "Journal Source", "Currency", "Ledger Account", "Debit Amount", "Credit Amount", "Cost Center", "Line Memo")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(batch, s.Company, l.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), s.JournalSource, s.Currency, l.Account, M(l.Debit), M(l.Credit), s.CostCentre, l.Description)).Append("\r\n");
                return (Bytes(sb), $"Workday-Journal-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            default:
                sb.Append(CsvText.Row("Date", "Account", "Debit", "Credit", "Description", "Currency", "Reference")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(l.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), l.Account, M(l.Debit), M(l.Credit), l.Description, s.Currency, batch)).Append("\r\n");
                return (Bytes(sb), $"Journal-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
        }
    }

    /// <summary>Time sheet file in the chosen system's layout (hours per person per day).</summary>
    public static (byte[] File, string Name) Time(ErpSettings s, IReadOnlyList<TimeLine> lines, DateOnly from, DateOnly to)
    {
        var sb = new StringBuilder();
        switch (s.System)
        {
            case ErpSystem.Oracle:
                sb.Append(CsvText.Row("PersonNumber", "StartDate", "Measure", "UnitOfMeasure", "PayrollTimeType", "Comment")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(l.PayrollId, l.Date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture), H(l.Hours), "HR", s.TimeCode, l.Area)).Append("\r\n");
                return (Bytes(sb), $"Oracle-Time-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            case ErpSystem.Sap:
                sb.Append(CsvText.Row("Personnel Number", "Date", "Hours", "Attendance Type", "Cost Center", "Short Text")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(l.PayrollId, l.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture), H(l.Hours), s.TimeCode, s.CostCentre, l.Area)).Append("\r\n");
                return (Bytes(sb), $"SAP-CATS-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            case ErpSystem.Workday:
                sb.Append(CsvText.Row("Worker ID", "Date", "Quantity", "Time Entry Code", "Comment")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(l.PayrollId, l.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), H(l.Hours), s.TimeCode, l.Area)).Append("\r\n");
                return (Bytes(sb), $"Workday-Time-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            default:
                sb.Append(CsvText.Row("Name", "Payroll ID", "Date", "Hours", "Area")).Append("\r\n");
                foreach (var l in lines) sb.Append(CsvText.Row(l.Name, l.PayrollId, l.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), H(l.Hours), l.Area)).Append("\r\n");
                return (Bytes(sb), $"Time-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
        }
    }

    /// <summary>Summary journal from invoice and payment totals: invoices Dr receivables / Cr sales and tax; payments Dr bank / Cr receivables.</summary>
    public static IReadOnlyList<JournalLine> Lines(ErpSettings s, IEnumerable<(DateOnly Day, decimal Net, decimal Tax)> invoices, IEnumerable<(DateOnly Day, decimal Amount)> payments)
    {
        var list = new List<JournalLine>();
        foreach (var d in invoices.GroupBy(x => x.Day).OrderBy(g => g.Key))
        {
            var net = d.Sum(x => x.Net); var tax = d.Sum(x => x.Tax);
            if (net + tax == 0) continue;
            list.Add(new(d.Key, s.ReceivablesAccount, net + tax, 0, $"Invoices {d.Key:d MMM yyyy}"));
            list.Add(new(d.Key, s.SalesAccount, 0, net, $"Sales {d.Key:d MMM yyyy}"));
            if (tax != 0) list.Add(new(d.Key, s.TaxAccount, 0, tax, $"Tax {d.Key:d MMM yyyy}"));
        }
        foreach (var d in payments.GroupBy(x => x.Day).OrderBy(g => g.Key))
        {
            var amt = d.Sum(x => x.Amount);
            if (amt == 0) continue;
            list.Add(new(d.Key, s.BankAccount, amt > 0 ? amt : 0, amt < 0 ? -amt : 0, $"Payments {d.Key:d MMM yyyy}"));
            list.Add(new(d.Key, s.ReceivablesAccount, amt < 0 ? -amt : 0, amt > 0 ? amt : 0, $"Payments {d.Key:d MMM yyyy}"));
        }
        return list;
    }
}
