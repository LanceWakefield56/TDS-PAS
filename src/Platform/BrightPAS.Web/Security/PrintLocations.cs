using System.Net;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Web.Security;

/// <summary>Request body for POST /api/admin/print-locations.</summary>
public sealed record PrintLocationEdit(Guid? Id, string? Code, string? Name, string? IpRanges, Guid? WristbandPrinterId, Guid? LabelPrinterId, string? DocumentPrinter, bool IsActive);

/// <summary>
/// 0.87.0 (ADR 0104): print locations. A request's location is the X-BrightPAS-Location header (picked on the workstation – needed on
/// Citrix / Remote Desktop, where every session comes from the server's address), or else the active location whose address ranges hold
/// the real client address (behind a trusted proxy, the forwarded address). No locations = default printers, exactly as before.
/// </summary>
public sealed class PrintLocationService(PatientsDbContext db, AuditWriter audit, TimeProvider clock, RemoteAccessService remote, IHttpContextAccessor http)
{
    public const string Header = "X-BrightPAS-Location";

    public Task<List<PrintLocation>> ListAsync(bool activeOnly, CancellationToken ct = default) =>
        db.PrintLocations.AsNoTracking().Where(l => !activeOnly || l.IsActive).OrderBy(l => l.Name).ToListAsync(ct);

    /// <summary>The current request's location, and how it was found ("picked" or "address"), or null.</summary>
    public async Task<(PrintLocation? Location, string? How)> CurrentAsync(CancellationToken ct = default)
    {
        var ctx = http.HttpContext;
        if (ctx is null) return (null, null);
        var all = await ListAsync(true, ct);
        if (all.Count == 0) return (null, null);
        var code = ctx.Request.Headers[Header].FirstOrDefault()?.Trim();
        if (!string.IsNullOrEmpty(code) && all.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase)) is { } picked) return (picked, "picked");
        var ip = remote.ClientAddress(ctx.Connection.RemoteIpAddress, h => ctx.Request.Headers[h].FirstOrDefault());
        if (ip is null) return (null, null);
        var match = all.FirstOrDefault(l => Ranges(l.IpRanges).Any(n => n.Contains(ip)));
        return match is null ? (null, null) : (match, "address");
    }

    /// <summary>Saves a print desk with its printers.</summary>
    public async Task<IReadOnlyList<string>> SaveAsync(PrintLocationEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (e.Code ?? "").Trim().ToUpperInvariant();
        var name = (e.Name ?? "").Trim();
        var ranges = string.Join(", ", (e.IpRanges ?? "").Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (code.Length is < 1 or > 20 || code.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) errors.Add("Give a short code (letters, digits, - or _; up to 20), e.g. ADM-DESK.");
        if (name.Length is < 2 or > 80) errors.Add("Name the location (e.g. 'Admissions desk').");
        if (ranges.Length > 500) errors.Add("Too many address ranges (500 characters at most).");
        foreach (var r in ranges.Split(", ", StringSplitOptions.RemoveEmptyEntries))
            if (Parse(r) is null) errors.Add($"'{r}' is not an address or range (use 10.1.20.0/24 or 10.1.20.15).");
        if ((e.DocumentPrinter?.Length ?? 0) > 200) errors.Add("Document printer name is too long.");
        foreach (var (pid, kind) in new[] { (e.WristbandPrinterId, PrinterKind.Wristband), (e.LabelPrinterId, PrinterKind.Label) })
            if (pid is { } id && !await db.Printers.AnyAsync(p => p.Id == id && p.Kind == kind, ct)) errors.Add($"Choose a {kind.ToString().ToLowerInvariant()} printer from the list.");
        if (await db.PrintLocations.AnyAsync(l => l.Code == code && l.Id != e.Id, ct)) errors.Add("Another location already uses this code.");
        if (errors.Count > 0) return errors;
        PrintLocation row;
        if (e.Id is { } eid)
        {
            var found = await db.PrintLocations.SingleOrDefaultAsync(l => l.Id == eid, ct);
            if (found is null) return ["Location not found."];
            row = found;
        }
        else { row = new PrintLocation(); db.PrintLocations.Add(row); }
        row.Code = code; row.Name = name; row.IpRanges = ranges; row.WristbandPrinterId = e.WristbandPrinterId; row.LabelPrinterId = e.LabelPrinterId;
        row.DocumentPrinter = string.IsNullOrWhiteSpace(e.DocumentPrinter) ? null : e.DocumentPrinter.Trim(); row.IsActive = e.IsActive;
        row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "PrintLocation", row.Id.ToString(), reason: $"{row.Code} {row.Name} [{row.IpRanges}]", ct: ct);
        return errors;
    }

    public static IEnumerable<IPNetwork> Ranges(string? text) =>
        (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Parse).Where(n => n is not null).Select(n => n!.Value);

    public static IPNetwork? Parse(string text)
    {
        if (IPNetwork.TryParse(text, out var n)) return n;
        if (IPAddress.TryParse(text, out var ip)) return new IPNetwork(ip, ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128);
        return null;
    }
}

/// <summary>Gives the label service the current workstation's printer (0.87.0).</summary>
public sealed class PrinterRouting(PrintLocationService locations) : IPrinterRouting
{
    public async Task<Guid?> PrinterForAsync(PrinterKind kind, CancellationToken ct = default)
    {
        var (loc, _) = await locations.CurrentAsync(ct);
        return loc is null ? null : kind == PrinterKind.Wristband ? loc.WristbandPrinterId : loc.LabelPrinterId;
    }
}
