using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Records;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Read-only mode during a declared downtime (0.66.0, ADR 0083): the flag is read from the database at most every 15 seconds (so every web
/// server in a farm follows it) and changes are refused with 503 while it is on, except signing in and the downtime screens themselves.
/// </summary>
public sealed class DowntimeGate(IServiceScopeFactory scopes, LicenceCache licence, TimeProvider clock) : IDisposable
{
    public void Dispose() => _lock.Dispose();

    private bool _readOnly;
    private string? _reason;
    private DateTimeOffset _checked = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public void Invalidate() => _checked = DateTimeOffset.MinValue;

    public async Task<(bool ReadOnly, string? Reason)> StateAsync(CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(RecordsModule.Id) == ModuleAccess.None) return (false, null);
        if (clock.GetUtcNow() - _checked < TimeSpan.FromSeconds(15)) return (_readOnly, _reason);
        await _lock.WaitAsync(ct);
        try
        {
            if (clock.GetUtcNow() - _checked >= TimeSpan.FromSeconds(15))
            {
                await using var scope = scopes.CreateAsyncScope();
                var d = await scope.ServiceProvider.GetRequiredService<DowntimeService>().CurrentAsync(ct);
                (_readOnly, _reason, _checked) = (d?.ReadOnly == true, d?.Reason, clock.GetUtcNow());
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException) { _checked = clock.GetUtcNow(); }
        finally { _lock.Release(); }
        return (_readOnly, _reason);
    }

    private static readonly string[] Allowed = ["/api/auth/", "/api/records/downtime", "/api/me", "/api/setup/", "/api/hooks/"];

    public static bool IsChange(HttpRequest r) => r.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        && !HttpMethods.IsGet(r.Method) && !HttpMethods.IsHead(r.Method) && !HttpMethods.IsOptions(r.Method)
        && !Allowed.Any(a => r.Path.Value!.StartsWith(a, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Downtime packs (0.66.0, ADR 0083): an encrypted zip of the lists wards need when BrightPAS is down – inpatients by bed, today's theatre
/// lists, the ED board, current diets and the alerts of those patients – written to a folder every few minutes; the oldest are removed.
/// </summary>
public sealed class DowntimePack(IServiceProvider sp, LicenceCache licence, TimeProvider clock, IDocumentCipher cipher)
{
    private bool Has(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;
    private static string C(string? s) => s is null ? "" : s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{s.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : s;

    /// <summary>Makes the lists staff need on paper when BrightPAS is not available.</summary>
    public async Task<IReadOnlyList<SecureExportService.ExportFile>> FilesAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var today = NzTime.Today(clock);
        var patients = sp.GetRequiredService<PatientsDbContext>();
        var files = new List<SecureExportService.ExportFile>();
        var ids = new HashSet<Guid>();
        if (Has(BrightPAS.Modules.Beds.BedsModule.Id))
        {
            var beds = sp.GetRequiredService<BrightPAS.Modules.Beds.BedsDbContext>();
            var wards = await beds.Wards.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, ct);
            var bedCodes = await beds.Beds.AsNoTracking().ToDictionaryAsync(b => b.Id, b => (b.WardId, b.Code), ct);
            var adms = await beds.Admissions.AsNoTracking().Where(a => a.AdmittedAt != null && a.DischargedAt == null).ToListAsync(ct);
            var sb = new StringBuilder("ward,bed,mrn,patient,nhi,date_of_birth,admitted\n");
            var pats = await PatientsAsync(patients, adms.Select(a => a.PatientId), ct);
            foreach (var a in adms.OrderBy(a => a.WardId).ThenBy(a => a.BedId))
            {
                ids.Add(a.PatientId);
                var (wardId, code) = a.BedId is { } b && bedCodes.TryGetValue(b, out var x) ? x : (a.WardId ?? Guid.Empty, "");
                var p = pats.GetValueOrDefault(a.PatientId);
                sb.Append(string.Join(',', C(wards.GetValueOrDefault(wardId, "")), C(code), C(p?.Mrn), C(p?.Name), C(p?.Nhi), p?.Dob, a.AdmittedAt?.ToNz().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))).Append('\n');
            }
            files.Add(new("inpatients.csv", SecureExportService.Utf8Bom(sb.ToString())));
        }
        if (Has(BrightPAS.Modules.Theatre.TheatreModule.Id))
        {
            var th = sp.GetRequiredService<BrightPAS.Modules.Theatre.TheatreDbContext>();
            var rows = await th.Bookings.AsNoTracking().Where(b => b.Status != BrightPAS.Modules.Theatre.BookingStatus.Cancelled)
                .Join(th.Sessions.AsNoTracking().Where(s => s.Date == today), b => b.SessionId, s => s.Id, (b, s) => new { s.StartTime, b.Order, b.PatientId, b.Procedure }).ToListAsync(ct);
            var pats = await PatientsAsync(patients, rows.Select(r => r.PatientId), ct);
            var sb = new StringBuilder("list_start,order,mrn,patient,nhi,date_of_birth,procedure\n");
            foreach (var r in rows.OrderBy(r => r.StartTime).ThenBy(r => r.Order))
            {
                ids.Add(r.PatientId);
                var p = pats.GetValueOrDefault(r.PatientId);
                sb.Append(string.Join(',', r.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture), r.Order, C(p?.Mrn), C(p?.Name), C(p?.Nhi), p?.Dob, C(r.Procedure))).Append('\n');
            }
            files.Add(new("theatre-today.csv", SecureExportService.Utf8Bom(sb.ToString())));
        }
        if (Has(BrightPAS.Modules.Ed.EdModule.Id))
        {
            var ed = sp.GetRequiredService<BrightPAS.Modules.Ed.EdDbContext>();
            var rows = await ed.Attendances.AsNoTracking().Where(a => a.Status != BrightPAS.Modules.Ed.EdStatus.Departed).OrderBy(a => a.ArrivedAt).ToListAsync(ct);
            var pats = await PatientsAsync(patients, rows.Select(r => r.PatientId), ct);
            var sb = new StringBuilder("arrived,mrn,patient,nhi,date_of_birth,complaint,triage\n");
            foreach (var r in rows)
            {
                ids.Add(r.PatientId);
                var p = pats.GetValueOrDefault(r.PatientId);
                sb.Append(string.Join(',', r.ArrivedAt.ToNz().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), C(p?.Mrn), C(p?.Name), C(p?.Nhi), p?.Dob, C(r.PresentingComplaint), r.TriageCategory)).Append('\n');
            }
            files.Add(new("ed-board.csv", SecureExportService.Utf8Bom(sb.ToString())));
        }
        if (Has(BrightPAS.Modules.Services.ServicesModule.Id))
        {
            var csv = await sp.GetRequiredService<BrightPAS.Modules.Services.DietService>().MealListCsvAsync(null, ct);
            files.Add(new("diets.csv", SecureExportService.Utf8Bom(csv)));
        }
        var alerts = await patients.Alerts.AsNoTracking().Where(a => a.IsActive && ids.Contains(a.PatientId)).ToListAsync(ct);
        var ap = await PatientsAsync(patients, alerts.Select(a => a.PatientId), ct);
        var asb = new StringBuilder("mrn,patient,type,severity,alert\n");
        foreach (var a in alerts.OrderBy(a => a.PatientId))
            asb.Append(string.Join(',', C(ap.GetValueOrDefault(a.PatientId)?.Mrn), C(ap.GetValueOrDefault(a.PatientId)?.Name), a.Type, a.Severity, C(a.Description))).Append('\n');
        files.Add(new("alerts.csv", SecureExportService.Utf8Bom(asb.ToString())));
        files.Add(new("README.txt", Encoding.UTF8.GetBytes($"BrightPAS downtime pack made {now.ToNz():yyyy-MM-dd HH:mm} (NZ time).\r\nFor use only while BrightPAS is unavailable. Use paper forms and enter them afterwards (Records › Downtime).\r\nDelete copies when BrightPAS is back.\r\n")));
        return files;
    }

    /// <summary>Returned by DowntimePack.PatientsAsync.</summary>
    private sealed record Brief(string Mrn, string Name, string? Nhi, string Dob);

    private static async Task<Dictionary<Guid, Brief>> PatientsAsync(PatientsDbContext db, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return await db.Patients.AsNoTracking().Where(p => list.Contains(p.Id)).ToDictionaryAsync(p => p.Id,
            p => new Brief(p.Mrn, $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p.Nhi, p.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)), ct);
    }

    public async Task<string?> PasswordAsync(CancellationToken ct = default)
    {
        var s = await sp.GetRequiredService<DowntimeService>().SettingsAsync(ct);
        return s.PackPassword is null ? null : Encoding.UTF8.GetString(cipher.Unprotect(s.PackPassword));
    }

    /// <summary>Writes a pack to the folder when one is due (or when forced). Returns the file name or null.</summary>
    public async Task<string?> WriteIfDueAsync(bool force, CancellationToken ct = default)
    {
        var svc = sp.GetRequiredService<DowntimeService>();
        var s = await svc.SettingsAsync(ct);
        if (s.PackMinutes <= 0 && !force) return null;
        if (!force && s.LastPackAt is { } last && clock.GetUtcNow() - last < TimeSpan.FromMinutes(s.PackMinutes)) return null;
        if (string.IsNullOrWhiteSpace(s.PackFolder)) { await svc.PackResultAsync(null, "No pack folder is set.", ct); return null; }
        var pw = await PasswordAsync(ct);
        if (pw is null) { await svc.PackResultAsync(null, "No pack password is set.", ct); return null; }
        try
        {
            Directory.CreateDirectory(s.PackFolder);
            var name = $"BrightPAS-downtime-{clock.GetUtcNow().ToNz():yyyyMMdd-HHmm}.zip";
            await File.WriteAllBytesAsync(Path.Combine(s.PackFolder, name), SecureExportService.Zip(await FilesAsync(ct), pw), ct);
            foreach (var old in new DirectoryInfo(s.PackFolder).GetFiles("BrightPAS-downtime-*.zip").OrderByDescending(f => f.Name, StringComparer.Ordinal).Skip(s.PackKeep)) old.Delete();
            await svc.PackResultAsync(name, null, ct);
            return name;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await svc.PackResultAsync(null, ex.Message, ct);
            return null;
        }
    }
}

/// <summary>Last contact per patient across the licensed modules (for the retention review) and the archive copy of one record.</summary>
public sealed class RecordsData(IServiceProvider sp, LicenceCache licence, IDocumentCipher cipher)
{
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerOptions.Web) { WriteIndented = true };

    private bool Has(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;

    public async Task<Dictionary<Guid, DateOnly>> LastContactAsync(CancellationToken ct = default)
    {
        var map = new Dictionary<Guid, DateOnly>();
        void Seen(Guid id, DateOnly d) { if (!map.TryGetValue(id, out var x) || d > x) map[id] = d; }
        var patients = sp.GetRequiredService<PatientsDbContext>();
        foreach (var p in await patients.Patients.AsNoTracking().Select(p => new { p.Id, p.CreatedAt }).ToListAsync(ct)) Seen(p.Id, p.CreatedAt.NzDate());
        foreach (var d in await patients.Documents.AsNoTracking().GroupBy(d => d.PatientId).Select(g => new { g.Key, At = g.Max(x => x.UploadedAt) }).ToListAsync(ct)) Seen(d.Key, d.At.NzDate());
        if (Has(BrightPAS.Modules.Theatre.TheatreModule.Id))
        {
            var th = sp.GetRequiredService<BrightPAS.Modules.Theatre.TheatreDbContext>();
            foreach (var b in await th.Bookings.AsNoTracking().Join(th.Sessions.AsNoTracking(), b => b.SessionId, s => s.Id, (b, s) => new { b.PatientId, s.Date })
                         .GroupBy(x => x.PatientId).Select(g => new { g.Key, D = g.Max(x => x.Date) }).ToListAsync(ct)) Seen(b.Key, b.D);
        }
        if (Has(BrightPAS.Modules.Beds.BedsModule.Id))
        {
            var beds = sp.GetRequiredService<BrightPAS.Modules.Beds.BedsDbContext>();
            foreach (var a in await beds.Admissions.AsNoTracking().Select(a => new { a.PatientId, a.RequestedAt, a.DischargedAt }).ToListAsync(ct))
                Seen(a.PatientId, (a.DischargedAt ?? a.RequestedAt).NzDate());
        }
        if (Has(BrightPAS.Modules.Ed.EdModule.Id))
        {
            var ed = sp.GetRequiredService<BrightPAS.Modules.Ed.EdDbContext>();
            foreach (var a in await ed.Attendances.AsNoTracking().GroupBy(a => a.PatientId).Select(g => new { g.Key, At = g.Max(x => x.ArrivedAt) }).ToListAsync(ct)) Seen(a.Key, a.At.NzDate());
        }
        return map;
    }

    /// <summary>The archive copy: the patient's details and alerts (JSON) and every document as it was filed.</summary>
    public async Task<IReadOnlyList<SecureExportService.ExportFile>?> ArchiveFilesAsync(Guid patientId, CancellationToken ct = default)
    {
        var db = sp.GetRequiredService<PatientsDbContext>();
        var p = await db.Patients.AsNoTracking().Include(x => x.Alerts).Include(x => x.Ethnicities).SingleOrDefaultAsync(x => x.Id == patientId, ct);
        if (p is null) return null;
        var files = new List<SecureExportService.ExportFile>
        {
            new("patient.json", JsonSerializer.SerializeToUtf8Bytes(new
            {
                p.Mrn, p.Nhi, p.NationalId, p.FamilyName, p.GivenNames, p.PreferredName, p.DateOfBirth, Sex = p.Sex.ToString(), p.Gender, p.MobilePhone, p.HomePhone, p.Email,
                p.AddressLine1, p.AddressLine2, p.Suburb, p.City, p.Postcode, p.CreatedAt,
                Alerts = p.Alerts.Select(a => new { Type = a.Type.ToString(), Severity = a.Severity.ToString(), a.Description, a.IsActive, a.RecordedAt, a.RecordedBy }),
            }, Indented)),
        };
        var docs = await db.Documents.AsNoTracking().Where(d => d.PatientId == patientId && !d.IsDeleted).ToListAsync(ct);
        var n = 0;
        foreach (var d in docs) files.Add(new($"documents/{++n:000}-{d.Category}-{d.FileName}", cipher.Unprotect(d.Content)));
        return files;
    }

    public static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}

/// <summary>Every minute: reads new files from the scan folder, writes a downtime pack when due, and once a day works out the retention review.</summary>
public sealed class RecordsWorker(IServiceScopeFactory scopes, LicenceCache licence, TimeProvider clock, ILogger<RecordsWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (licence.Status.AccessTo(RecordsModule.Id) != ModuleAccess.Full) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var s = scope.ServiceProvider;
                var settings = await s.GetRequiredService<DowntimeService>().SettingsAsync(stoppingToken);
                if (!string.IsNullOrWhiteSpace(settings.ScanFolder)) await ScanFolderAsync(s, settings.ScanFolder, stoppingToken);
                await s.GetRequiredService<DowntimePack>().WriteIfDueAsync(false, stoppingToken);
                if (settings.LastReviewAt is null || clock.GetUtcNow() - settings.LastReviewAt > TimeSpan.FromDays(1))
                {
                    var contacts = await s.GetRequiredService<RecordsData>().LastContactAsync(stoppingToken);
                    await s.GetRequiredService<RetentionService>().ReviewAsync(contacts, Regional.CountryCode, "system", stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Records worker failed; it will try again in a minute."); }
        }
    }

    private static async Task ScanFolderAsync(IServiceProvider s, string folder, CancellationToken ct)
    {
        if (!Directory.Exists(folder)) return;
        var scan = s.GetRequiredService<ScanService>();
        foreach (var f in new DirectoryInfo(folder).GetFiles().Where(f => f.Length > 0).OrderBy(f => f.LastWriteTimeUtc).Take(20))
        {
            byte[] bytes;
            try { bytes = await File.ReadAllBytesAsync(f.FullName, ct); } catch (IOException) { continue; } // still being written by the scanner
            var (_, errors) = await scan.ReceiveAsync(f.Name, bytes, "Folder", "scan-folder", ct);
            var to = Path.Combine(folder, errors.Count == 0 ? "done" : "rejected");
            Directory.CreateDirectory(to);
            File.Move(f.FullName, Path.Combine(to, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{f.Name}"), true);
        }
    }
}
