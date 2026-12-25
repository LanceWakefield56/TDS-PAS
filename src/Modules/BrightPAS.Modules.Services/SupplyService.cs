using System.Globalization;
using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Services;

/// <summary>Request body for PUT /api/services/stores.</summary>
public sealed record StoreInput(Guid? Id, string Code, string Name, bool IsCentral, bool IsActive);
/// <summary>Request body for PUT /api/services/items.</summary>
public sealed record ItemInput(Guid? Id, string Code, string Name, string Unit, string? Gtin, decimal UnitCost, bool IsActive);
/// <summary>Request body for PUT /api/services/pars.</summary>
public sealed record ParInput(Guid StoreId, Guid ItemId, int Par);
/// <summary>Input to SupplyService.CountAsync.</summary>
public sealed record CountLine(Guid ItemId, int OnHand);
/// <summary>Part of RequisitionInput.Lines.</summary>
public sealed record ReqLineInput(Guid ItemId, int Quantity);
/// <summary>Request body for POST /api/services/requisitions.</summary>
public sealed record RequisitionInput(Guid StoreId, IReadOnlyList<ReqLineInput> Lines, string? Note);
/// <summary>Input to SupplyService.PickAsync.</summary>
public sealed record PickLine(Guid LineId, int Supplied);
/// <summary>Returned by SupplyService.ParsAsync.</summary>
public sealed record ParRow(Guid ItemId, string Code, string Name, string Unit, string? Gtin, int Par, int OnHand, int Short, DateTimeOffset? CountedAt, string? CountedBy);
/// <summary>Part of RequisitionRow.Lines.</summary>
public sealed record ReqLineRow(Guid Id, Guid ItemId, string Code, string Name, string Unit, int Quantity, int? Supplied, decimal Cost);
/// <summary>Returned by SupplyService.RequisitionsAsync.</summary>
public sealed record RequisitionRow(Guid Id, string Number, Guid StoreId, string Store, string Status, bool TopUp, DateTimeOffset RequestedAt, string RequestedBy,
    DateTimeOffset? PickedAt, string? PickedBy, DateTimeOffset? DeliveredAt, string? DeliveredBy, string? Note, decimal Cost, IReadOnlyList<ReqLineRow> Lines);
/// <summary>Returned by Svc.PatientsAsync.</summary>
public sealed record PatientBrief(Guid Id, string Mrn, string Name, string? Nhi, bool IsTest);

/// <summary>Shared helpers for the support services.</summary>
internal static class Svc
{
    public static async Task<Dictionary<Guid, PatientBrief>> PatientsAsync(PatientsDbContext patients, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        var rows = await patients.Patients.AsNoTracking().Where(p => list.Contains(p.Id))
            .Select(p => new { p.Id, p.Mrn, p.FamilyName, p.GivenNames, p.Nhi, p.IsTestPatient }).ToListAsync(ct);
        return rows.ToDictionary(p => p.Id, p => new PatientBrief(p.Id, p.Mrn, $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p.Nhi, p.IsTestPatient));
    }

    public static async Task<SvcSettings> SettingsAsync(SvcDbContext db, CancellationToken ct)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new SvcSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public static string Csv(string? s) => s is null ? "" : s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{s.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : s;

    public static int? Minutes(DateTimeOffset from, DateTimeOffset? to) => to is { } t ? (int)Math.Round((t - from).TotalMinutes) : null;
}

/// <summary>
/// Ward stores (0.65.0, ADR 0082): items and par levels per store, counts that make a top-up requisition to the central store, then pick and
/// deliver. Counts set the store's on-hand figure; delivery adds what was supplied.
/// </summary>
public sealed class SupplyService(SvcDbContext db, AuditWriter audit, TimeProvider clock)
{
    public const string ItemsHeader = "code,name,unit,gtin,unit_cost";

    // ------------------------------------------------------------------ stores and items
    public async Task<IReadOnlyList<SvcStore>> StoresAsync(CancellationToken ct = default) =>
        await db.Stores.AsNoTracking().OrderByDescending(s => s.IsCentral).ThenBy(s => s.Name).ToListAsync(ct);

    public async Task<(SvcStore? Store, IReadOnlyList<string> Errors)> SaveStoreAsync(StoreInput r, string user, CancellationToken ct = default)
    {
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var errors = new List<string>();
        if (code.Length is 0 or > 20) errors.Add("Give a short code (up to 20 characters).");
        if (name.Length is 0 or > 100) errors.Add("Give the store's name.");
        if (errors.Count == 0 && await db.Stores.AnyAsync(s => s.Code == code && s.Id != (r.Id ?? Guid.Empty), ct)) errors.Add($"The code {code} is already used.");
        if (errors.Count == 0 && r.IsCentral && await db.Stores.AnyAsync(s => s.IsCentral && s.Id != (r.Id ?? Guid.Empty), ct)) errors.Add("There is already a central store.");
        if (errors.Count > 0) return (null, errors);
        SvcStore? s;
        if (r.Id is { } id) { s = await db.Stores.SingleOrDefaultAsync(x => x.Id == id, ct); if (s is null) return (null, ["That store no longer exists."]); }
        else db.Stores.Add(s = new SvcStore { Code = code, Name = name });
        s.Code = code; s.Name = name; s.IsCentral = r.IsCentral; s.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "SvcStore", s.Id.ToString(), reason: code, ct: ct);
        return (s, []);
    }

    public async Task<IReadOnlyList<SvcItem>> ItemsAsync(CancellationToken ct = default) => await db.Items.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct);

    public static bool GtinOk(string gtin)
    {
        if (gtin.Length is not (8 or 12 or 13 or 14) || !gtin.All(char.IsAsciiDigit)) return false;
        var sum = 0;
        for (var i = 0; i < gtin.Length - 1; i++) sum += (gtin[gtin.Length - 2 - i] - '0') * (i % 2 == 0 ? 3 : 1);
        return (10 - sum % 10) % 10 == gtin[^1] - '0';
    }

    public async Task<(SvcItem? Item, IReadOnlyList<string> Errors)> SaveItemAsync(ItemInput r, string user, CancellationToken ct = default)
    {
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var unit = (r.Unit ?? "").Trim();
        var gtin = string.IsNullOrWhiteSpace(r.Gtin) ? null : r.Gtin.Trim();
        var errors = new List<string>();
        if (code.Length is 0 or > 30) errors.Add("Give a code (up to 30 characters).");
        if (name.Length is 0 or > 150) errors.Add("Give the item's name.");
        if (unit.Length is 0 or > 20) errors.Add("Give the unit (e.g. each, box of 100).");
        if (gtin is not null && !GtinOk(gtin)) errors.Add("The barcode (GTIN) is not valid – check the digits.");
        if (r.UnitCost < 0) errors.Add("The cost can't be negative.");
        if (errors.Count == 0 && await db.Items.AnyAsync(i => i.Code == code && i.Id != (r.Id ?? Guid.Empty), ct)) errors.Add($"The code {code} is already used.");
        if (errors.Count > 0) return (null, errors);
        SvcItem? it;
        if (r.Id is { } id) { it = await db.Items.SingleOrDefaultAsync(x => x.Id == id, ct); if (it is null) return (null, ["That item no longer exists."]); }
        else db.Items.Add(it = new SvcItem { Code = code, Name = name, Unit = unit });
        it.Code = code; it.Name = name; it.Unit = unit; it.Gtin = gtin; it.UnitCost = Math.Round(r.UnitCost, 2); it.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "SvcItem", it.Id.ToString(), reason: code, ct: ct);
        return (it, []);
    }

    /// <summary>Loads items from a CSV (code,name,unit,gtin,unit_cost): new codes are added, known codes updated. Returns (added, updated, errors).</summary>
    public async Task<(int Added, int Updated, IReadOnlyList<string> Errors)> ImportItemsAsync(string text, string user, CancellationToken ct = default)
    {
        var lines = (text ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count > 0 && lines[0].StartsWith("code,", StringComparison.OrdinalIgnoreCase)) lines.RemoveAt(0);
        var errors = new List<string>(); int added = 0, updated = 0, n = 1;
        foreach (var line in lines)
        {
            n++;
            var c = line.Split(',');
            if (c.Length < 3) { errors.Add($"Line {n}: needs at least code, name and unit."); continue; }
            var cost = c.Length > 4 && decimal.TryParse(c[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
            var code = c[0].Trim().ToUpperInvariant();
            var existing = await db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Code == code, ct);
            var (_, e) = await SaveItemAsync(new ItemInput(existing?.Id, code, c[1], c[2], c.Length > 3 ? c[3] : null, cost, true), user, ct);
            if (e.Count > 0) errors.Add($"Line {n}: {string.Join(" ", e)}");
            else if (existing is null) added++; else updated++;
            if (errors.Count >= 20) { errors.Add("Stopped after 20 problems."); break; }
        }
        return (added, updated, errors);
    }

    // ------------------------------------------------------------------ pars and counts
    public async Task<IReadOnlyList<ParRow>> ParsAsync(Guid storeId, CancellationToken ct = default)
    {
        var pars = await db.Pars.AsNoTracking().Where(p => p.StoreId == storeId).ToListAsync(ct);
        var ids = pars.Select(p => p.ItemId).ToList();
        var items = await db.Items.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        return pars.Where(p => items.ContainsKey(p.ItemId)).Select(p =>
        {
            var i = items[p.ItemId];
            return new ParRow(i.Id, i.Code, i.Name, i.Unit, i.Gtin, p.Par, p.OnHand, Math.Max(0, p.Par - p.OnHand), p.CountedAt, p.CountedBy);
        }).OrderBy(r => r.Name, StringComparer.Ordinal).ToList();
    }

    public async Task<IReadOnlyList<string>> SetParAsync(ParInput r, string user, CancellationToken ct = default)
    {
        if (r.Par is < 0 or > 100000) return ["The par level must be 0 to 100,000."];
        if (!await db.Stores.AnyAsync(s => s.Id == r.StoreId, ct) || !await db.Items.AnyAsync(i => i.Id == r.ItemId, ct)) return ["That store or item no longer exists."];
        var p = await db.Pars.SingleOrDefaultAsync(x => x.StoreId == r.StoreId && x.ItemId == r.ItemId, ct);
        if (p is null) db.Pars.Add(p = new SvcPar { StoreId = r.StoreId, ItemId = r.ItemId });
        p.Par = r.Par;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcPar", p.Id.ToString(), reason: $"par {r.Par}", ct: ct);
        return [];
    }

    /// <summary>Records a count of the store. With topUp, makes a requisition for everything below par (when anything is).</summary>
    public async Task<(SvcRequisition? TopUp, IReadOnlyList<string> Errors)> CountAsync(Guid storeId, IReadOnlyList<CountLine> lines, bool topUp, string user, CancellationToken ct = default)
    {
        if (lines is null || lines.Count == 0) return (null, ["Count at least one item."]);
        if (lines.Any(l => l.OnHand is < 0 or > 1000000)) return (null, ["Counts must be 0 or more."]);
        var store = await db.Stores.AsNoTracking().SingleOrDefaultAsync(s => s.Id == storeId, ct);
        if (store is null) return (null, ["That store no longer exists."]);
        var now = clock.GetUtcNow();
        var pars = await db.Pars.Where(p => p.StoreId == storeId).ToListAsync(ct);
        foreach (var l in lines)
        {
            var p = pars.SingleOrDefault(x => x.ItemId == l.ItemId);
            if (p is null) return (null, ["An item counted has no par level in this store."]);
            (p.OnHand, p.CountedAt, p.CountedBy) = (l.OnHand, now, user);
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcStore", storeId.ToString(), reason: $"count of {lines.Count} items", ct: ct);
        if (!topUp) return (null, []);
        var shortLines = pars.Where(p => p.Par > p.OnHand).Select(p => new ReqLineInput(p.ItemId, p.Par - p.OnHand)).ToList();
        if (shortLines.Count == 0) return (null, []);
        return await RequestAsync(new RequisitionInput(storeId, shortLines, "Top-up to par after count"), user, true, ct);
    }

    // ------------------------------------------------------------------ requisitions
    public async Task<(SvcRequisition? Requisition, IReadOnlyList<string> Errors)> RequestAsync(RequisitionInput r, string user, bool topUp = false, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var store = await db.Stores.AsNoTracking().SingleOrDefaultAsync(s => s.Id == r.StoreId, ct);
        if (store is null) errors.Add("Choose the store to deliver to.");
        else if (store.IsCentral) errors.Add("The central store doesn't order from itself.");
        var lines = (r.Lines ?? []).Where(l => l.Quantity != 0).GroupBy(l => l.ItemId).Select(g => new ReqLineInput(g.Key, g.Sum(x => x.Quantity))).ToList();
        if (lines.Count == 0) errors.Add("Add at least one item.");
        if (lines.Any(l => l.Quantity is < 1 or > 100000)) errors.Add("Quantities must be 1 to 100,000.");
        var ids = lines.Select(l => l.ItemId).ToList();
        if (errors.Count == 0 && await db.Items.CountAsync(i => ids.Contains(i.Id) && i.IsActive, ct) != ids.Count) errors.Add("An item is no longer stocked.");
        if ((r.Note ?? "").Length > 300) errors.Add("Keep the note to 300 characters.");
        if (errors.Count > 0) return (null, errors);
        var s = await Svc.SettingsAsync(db, ct);
        s.LastRequisition++;
        var req = new SvcRequisition
        {
            Number = $"RQ-{s.LastRequisition:000000}",
            StoreId = r.StoreId,
            TopUp = topUp,
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user,
            Note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim(),
        };
        db.Requisitions.Add(req);
        foreach (var l in lines) db.RequisitionLines.Add(new SvcRequisitionLine { RequisitionId = req.Id, ItemId = l.ItemId, Quantity = l.Quantity });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "SvcRequisition", req.Id.ToString(), reason: $"{req.Number} {lines.Count} lines", ct: ct);
        return (req, []);
    }

    /// <summary>The central store picks: what it can supply of each line (0 = out of stock).</summary>
    public async Task<string?> PickAsync(Guid id, IReadOnlyList<PickLine> picks, string user, CancellationToken ct = default)
    {
        var req = await db.Requisitions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (req is null) return "That requisition no longer exists.";
        if (req.Status != RequisitionStatus.Requested) return $"{req.Number} is already {req.Status.ToString().ToLowerInvariant()}.";
        var lines = await db.RequisitionLines.Where(l => l.RequisitionId == id).ToListAsync(ct);
        foreach (var l in lines)
        {
            var p = (picks ?? []).FirstOrDefault(x => x.LineId == l.Id);
            var supplied = p?.Supplied ?? l.Quantity;
            if (supplied < 0 || supplied > l.Quantity * 2) return "Supplied amounts must be 0 up to twice what was asked for.";
            l.Supplied = supplied;
        }
        (req.Status, req.PickedAt, req.PickedBy) = (RequisitionStatus.Picked, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcRequisition", id.ToString(), reason: $"{req.Number} picked", ct: ct);
        return null;
    }

    /// <summary>Delivered to the ward: adds what was supplied to the store's on-hand figures.</summary>
    public async Task<string?> DeliverAsync(Guid id, string user, CancellationToken ct = default)
    {
        var req = await db.Requisitions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (req is null) return "That requisition no longer exists.";
        if (req.Status != RequisitionStatus.Picked) return $"{req.Number} must be picked before it is delivered.";
        var lines = await db.RequisitionLines.Where(l => l.RequisitionId == id).ToListAsync(ct);
        var pars = await db.Pars.Where(p => p.StoreId == req.StoreId).ToListAsync(ct);
        foreach (var l in lines)
        {
            var p = pars.SingleOrDefault(x => x.ItemId == l.ItemId);
            if (p is null) db.Pars.Add(p = new SvcPar { StoreId = req.StoreId, ItemId = l.ItemId });
            p.OnHand += l.Supplied ?? 0;
        }
        (req.Status, req.DeliveredAt, req.DeliveredBy) = (RequisitionStatus.Delivered, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcRequisition", id.ToString(), reason: $"{req.Number} delivered", ct: ct);
        return null;
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var why = (reason ?? "").Trim();
        if (why.Length is 0 or > 200) return "Say why it is cancelled.";
        var req = await db.Requisitions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (req is null) return "That requisition no longer exists.";
        if (req.Status is RequisitionStatus.Delivered or RequisitionStatus.Cancelled) return $"{req.Number} is already {req.Status.ToString().ToLowerInvariant()}.";
        req.Status = RequisitionStatus.Cancelled;
        req.Note = $"{req.Note} Cancelled: {why}".Trim();
        if (req.Note.Length > 300) req.Note = req.Note[..300];
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "SvcRequisition", id.ToString(), reason: $"{req.Number}: {why}", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<RequisitionRow>> RequisitionsAsync(Guid? storeId, bool openOnly, CancellationToken ct = default)
    {
        var q = db.Requisitions.AsNoTracking().AsQueryable();
        if (storeId is { } sid) q = q.Where(r => r.StoreId == sid);
        if (openOnly) q = q.Where(r => r.Status == RequisitionStatus.Requested || r.Status == RequisitionStatus.Picked);
        var reqs = await q.OrderByDescending(r => r.RequestedAt).Take(200).ToListAsync(ct);
        var ids = reqs.Select(r => r.Id).ToList();
        var lines = await db.RequisitionLines.AsNoTracking().Where(l => ids.Contains(l.RequisitionId)).ToListAsync(ct);
        var items = await db.Items.AsNoTracking().ToDictionaryAsync(i => i.Id, ct);
        var stores = await db.Stores.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Name, ct);
        return reqs.Select(r =>
        {
            var ls = lines.Where(l => l.RequisitionId == r.Id).Select(l =>
            {
                var i = items[l.ItemId];
                return new ReqLineRow(l.Id, i.Id, i.Code, i.Name, i.Unit, l.Quantity, l.Supplied, (l.Supplied ?? l.Quantity) * i.UnitCost);
            }).OrderBy(l => l.Name, StringComparer.Ordinal).ToList();
            return new RequisitionRow(r.Id, r.Number, r.StoreId, stores.GetValueOrDefault(r.StoreId, "?"), r.Status.ToString(), r.TopUp, r.RequestedAt, r.RequestedBy,
                r.PickedAt, r.PickedBy, r.DeliveredAt, r.DeliveredBy, r.Note, ls.Sum(l => l.Cost), ls);
        }).ToList();
    }

    /// <summary>Pick list for the central store: every open requested line, by item.</summary>
    public async Task<string> PickListCsvAsync(CancellationToken ct = default)
    {
        var open = await RequisitionsAsync(null, true, ct);
        var sb = new StringBuilder("requisition,store,item_code,item,unit,quantity\n");
        foreach (var r in open.Where(r => r.Status == nameof(RequisitionStatus.Requested)).OrderBy(r => r.Number, StringComparer.Ordinal))
            foreach (var l in r.Lines)
                sb.Append(string.Join(',', r.Number, Svc.Csv(r.Store), Svc.Csv(l.Code), Svc.Csv(l.Name), Svc.Csv(l.Unit), l.Quantity.ToString(CultureInfo.InvariantCulture))).Append('\n');
        return sb.ToString();
    }
}
