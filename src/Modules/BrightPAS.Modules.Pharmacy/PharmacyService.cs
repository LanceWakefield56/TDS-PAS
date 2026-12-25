using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Pharmacy;

/// <summary>Request body for POST /api/pharmacy/items.</summary>
public sealed record ItemInput(Guid? Id, string Code, string Name, string? Form, string? Strength, string Unit, int PackSize, bool IsControlled, int ReorderLevel, Guid? MedicineId, bool IsActive);
/// <summary>Request body for POST /api/pharmacy/locations.</summary>
public sealed record LocationInput(Guid? Id, string Code, string Name, LocationKind Kind, Guid? SiteId, bool IsActive);
/// <summary>Request body for POST /api/pharmacy/stock/receive.</summary>
public sealed record ReceiveInput(Guid ItemId, Guid LocationId, string BatchNumber, DateOnly Expiry, int Quantity, string? Supplier, string? Witness);
/// <summary>Request body for POST /api/pharmacy/stock/transfer.</summary>
public sealed record TransferInput(Guid ItemId, Guid FromLocationId, Guid ToLocationId, int Quantity, Guid? BatchId, string? Witness, string? Note);
/// <summary>Request body for POST /api/pharmacy/stock/waste.</summary>
public sealed record WasteInput(Guid LocationId, Guid BatchId, int Quantity, string? Reason, string? Witness);
/// <summary>Request body for POST /api/pharmacy/stock/count.</summary>
public sealed record CountInput(Guid LocationId, Guid BatchId, int Counted, string? Reason, string? Witness);
/// <summary>Request body for POST /api/pharmacy/requests.</summary>
public sealed record RequestInput(Guid PatientId, Guid ItemId, int Quantity, string? Directions, RequestSource Source, bool Urgent, Guid? LocationId);
/// <summary>Request body for PUT /api/pharmacy/settings.</summary>
public sealed record PharmSettingsInput(int ExpiryWarnDays, bool RequireCheck, int TurnaroundMinutes);

/// <summary>Part of StockRow.Batches.</summary>
public sealed record BatchRow(Guid BatchId, string BatchNumber, DateOnly Expiry, int Quantity, bool Expired, bool ExpiringSoon);
/// <summary>Returned by PharmacyService.StockAsync, and passed to PharmacyService.LabelOf.</summary>
public sealed record StockRow(Guid ItemId, string Code, string Name, string? Strength, string Unit, bool IsControlled, int ReorderLevel, Guid LocationId, string Location,
    int Quantity, bool BelowReorder, bool HasExpired, bool HasExpiringSoon, IReadOnlyList<BatchRow> Batches);
/// <summary>Returned by PharmacyService.QueueAsync, PharmacyService.ForPatientAsync and others.</summary>
public sealed record RequestRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, Guid ItemId, string Item, bool IsControlled, int Quantity, string Unit,
    string? Directions, string Source, bool Urgent, string Status, DateTimeOffset RequestedAt, string RequestedBy, int WaitingMinutes, bool Late, string? CheckedBy, string? CheckNote,
    string? DispensedBy, string? Witness, int InStock);
/// <summary>Returned by PharmacyService.RegisterAsync.</summary>
public sealed record RegisterLine(DateTimeOffset At, string Kind, string BatchNumber, int In, int Out, int Balance, string By, string? Witness, string? Patient, string? Reference, string? Note);
/// <summary>Returned by PharmacyService.AlertsAsync.</summary>
public sealed record PharmAlert(string Kind, Guid ItemId, string Item, string Location, string Detail);
/// <summary>Returned by PharmacyService.StatsAsync.</summary>
public sealed record PharmStats(DateOnly From, DateOnly To, int Requests, int Dispensed, int Rejected, int Cancelled, int Urgent, int? MedianTurnaroundMinutes, int LateCount,
    int UnitsWasted, int UnitsReceived, IReadOnlyList<KeyValuePair<string, int>> BySource, IReadOnlyList<KeyValuePair<string, int>> TopItems);

/// <summary>Pharmacy stock, movements, controlled drug register and dispensing (0.57.0, ADR 0074).</summary>
public sealed class PharmacyService(PharmDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    // ------------------------------------------------------------------ settings
    public async Task<PharmSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new PharmSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(PharmSettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (r.ExpiryWarnDays is < 1 or > 730) errors.Add("Flag expiry within 1 to 730 days.");
        if (r.TurnaroundMinutes is < 10 or > 2880) errors.Add("The turnaround target must be 10 minutes to 2 days.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        (s.ExpiryWarnDays, s.RequireCheck, s.TurnaroundMinutes, s.UpdatedAt, s.UpdatedBy) = (r.ExpiryWarnDays, r.RequireCheck, r.TurnaroundMinutes, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "PharmSettings", "1", reason: $"expiry {r.ExpiryWarnDays} d; check {(r.RequireCheck ? "on" : "off")}; target {r.TurnaroundMinutes} min", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ items and locations
    public async Task<IReadOnlyList<PharmItem>> ItemsAsync(CancellationToken ct = default) => await db.Items.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct);
    public async Task<IReadOnlyList<PharmLocation>> LocationsAsync(CancellationToken ct = default) => await db.Locations.AsNoTracking().OrderBy(l => l.Kind).ThenBy(l => l.Name).ToListAsync(ct);

    public async Task<(PharmItem? Item, IReadOnlyList<string> Errors)> SaveItemAsync(ItemInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var unit = (r.Unit ?? "").Trim();
        if (code.Length is < 1 or > 30) errors.Add("Enter a short code for the item (up to 30 letters).");
        if (name.Length is < 2 or > 150) errors.Add("Enter the item's name.");
        if (unit.Length is < 1 or > 30) errors.Add("Enter what one unit is (e.g. tablet, ampoule, mL).");
        if (r.PackSize is < 1 or > 100000) errors.Add("Pack size must be 1 or more.");
        if (r.ReorderLevel is < 0 or > 1000000) errors.Add("Reorder level must be 0 or more.");
        if (errors.Count == 0 && await db.Items.AnyAsync(i => i.Code == code && i.Id != r.Id, ct)) errors.Add($"Another item already uses the code {code}.");
        PharmItem? i = null;
        if (r.Id is { } id && (i = await db.Items.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Item not found.");
        if (i is not null && i.IsControlled && !r.IsControlled && await db.Stock.AnyAsync(s => s.ItemId == i.Id && s.Quantity > 0, ct))
            errors.Add("A controlled drug with stock cannot be changed to not controlled.");
        if (errors.Count > 0) return (null, errors);
        if (i is null) db.Items.Add(i = new PharmItem { Code = code, Name = name, Unit = unit });
        (i.Code, i.Name, i.Form, i.Strength, i.Unit, i.PackSize, i.IsControlled, i.ReorderLevel, i.MedicineId, i.IsActive) =
            (code, name, Trim(r.Form, 50), Trim(r.Strength, 50), unit, r.PackSize, r.IsControlled, r.ReorderLevel, r.MedicineId, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "PharmItem", i.Id.ToString(), reason: $"{code} {name}{(r.IsControlled ? " (controlled)" : "")}", ct: ct);
        return (i, []);
    }

    public async Task<(PharmLocation? Location, IReadOnlyList<string> Errors)> SaveLocationAsync(LocationInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the location (up to 20 letters).");
        if (name.Length is < 2 or > 100) errors.Add("Enter the location's name.");
        if (!Enum.IsDefined(r.Kind)) errors.Add("Choose the kind of location.");
        if (errors.Count == 0 && await db.Locations.AnyAsync(l => l.Code == code && l.Id != r.Id, ct)) errors.Add($"Another location already uses the code {code}.");
        PharmLocation? l = null;
        if (r.Id is { } id && (l = await db.Locations.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Location not found.");
        if (l is not null && l.IsActive && !r.IsActive && await db.Stock.AnyAsync(s => s.LocationId == l.Id && s.Quantity > 0, ct))
            errors.Add("Move or waste the stock before closing this location.");
        if (errors.Count > 0) return (null, errors);
        if (l is null) db.Locations.Add(l = new PharmLocation { Code = code, Name = name });
        (l.Code, l.Name, l.Kind, l.SiteId, l.IsActive) = (code, name, r.Kind, r.SiteId, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "PharmLocation", l.Id.ToString(), reason: $"{code} {name}", ct: ct);
        return (l, []);
    }

    // ------------------------------------------------------------------ stock movements
    public async Task<IReadOnlyList<string>> ReceiveAsync(ReceiveInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var item = await db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Id == r.ItemId, ct);
        var loc = await db.Locations.AsNoTracking().SingleOrDefaultAsync(l => l.Id == r.LocationId, ct);
        var batchNo = (r.BatchNumber ?? "").Trim().ToUpperInvariant();
        if (item is null || !item.IsActive) errors.Add("Choose an item in use.");
        if (loc is null || !loc.IsActive) errors.Add("Choose an open location.");
        if (batchNo.Length is < 1 or > 50) errors.Add("Enter the batch number from the pack.");
        if (r.Expiry <= NzTime.Today(clock)) errors.Add("The expiry date must be in the future – expired stock cannot be received.");
        if (r.Quantity is < 1 or > 1000000) errors.Add("Enter how many units were received.");
        if (item is { IsControlled: true }) CheckWitness(r.Witness, user, errors);
        var batch = errors.Count == 0 ? await db.Batches.SingleOrDefaultAsync(b => b.ItemId == r.ItemId && b.BatchNumber == batchNo, ct) : null;
        if (batch is not null && batch.Expiry != r.Expiry) errors.Add($"Batch {batchNo} is already recorded with expiry {batch.Expiry:dd/MM/yyyy}. Check the pack.");
        if (errors.Count > 0) return errors;
        if (batch is null) db.Batches.Add(batch = new PharmBatch { ItemId = r.ItemId, BatchNumber = batchNo, Expiry = r.Expiry });
        await AddAsync(r.LocationId, r.ItemId, batch.Id, r.Quantity, ct);
        await db.SaveChangesAsync(ct);
        var m = new PharmMovement
        {
            At = clock.GetUtcNow(),
            By = user,
            Witness = Trim(r.Witness, 100),
            Kind = MovementKind.Receive,
            ItemId = r.ItemId,
            BatchId = batch.Id,
            ToLocationId = r.LocationId,
            Quantity = r.Quantity,
            ToBalance = await TotalAsync(r.LocationId, r.ItemId, ct),
            Reference = Trim(r.Supplier, 100)
        };
        db.Movements.Add(m);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Receive", "PharmStock", m.Id.ToString(), reason: $"{item!.Code} batch {batchNo} x{r.Quantity} into {loc!.Code}", ct: ct);
        return [];
    }

    /// <summary>Move stock between locations (e.g. pharmacy to a ward cupboard, or back). Takes the given batch or first-expiry-first-out.</summary>
    public async Task<IReadOnlyList<string>> TransferAsync(TransferInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var item = await db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Id == r.ItemId, ct);
        var to = await db.Locations.AsNoTracking().SingleOrDefaultAsync(l => l.Id == r.ToLocationId, ct);
        if (item is null) errors.Add("Choose the item.");
        if (to is null || !to.IsActive) errors.Add("Choose an open location to move it to.");
        if (r.FromLocationId == r.ToLocationId) errors.Add("Choose two different locations.");
        if (r.Quantity is < 1 or > 1000000) errors.Add("Enter how many units to move.");
        if (item is { IsControlled: true }) CheckWitness(r.Witness, user, errors);
        if (errors.Count > 0) return errors;
        var (picks, err) = await TakeAsync(r.FromLocationId, r.ItemId, r.Quantity, r.BatchId, ct);
        if (err is not null) return [err];
        foreach (var (batchId, qty) in picks) await AddAsync(r.ToLocationId, r.ItemId, batchId, qty, ct);
        await db.SaveChangesAsync(ct);
        var fromBal = await TotalAsync(r.FromLocationId, r.ItemId, ct);
        var toBal = await TotalAsync(r.ToLocationId, r.ItemId, ct);
        foreach (var (batchId, qty) in picks)
            db.Movements.Add(new PharmMovement
            {
                At = clock.GetUtcNow(),
                By = user,
                Witness = Trim(r.Witness, 100),
                Kind = MovementKind.Transfer,
                ItemId = r.ItemId,
                BatchId = batchId,
                FromLocationId = r.FromLocationId,
                ToLocationId = r.ToLocationId,
                Quantity = qty,
                FromBalance = fromBal,
                ToBalance = toBal,
                Note = Trim(r.Note, 300)
            });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Transfer", "PharmStock", r.ItemId.ToString(), reason: $"{item!.Code} x{r.Quantity} to {to!.Code}", ct: ct);
        return [];
    }

    /// <summary>Records stock thrown away. A controlled drug needs a witness.</summary>
    public async Task<IReadOnlyList<string>> WasteAsync(WasteInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var batch = await db.Batches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == r.BatchId, ct);
        var item = batch is null ? null : await db.Items.AsNoTracking().SingleAsync(i => i.Id == batch.ItemId, ct);
        if (batch is null) errors.Add("Choose the batch.");
        if (r.Quantity is < 1 or > 1000000) errors.Add("Enter how many units are wasted.");
        if (Trim(r.Reason, 300) is null) errors.Add("Say why (expired, broken, dropped, part dose not used…).");
        if (item is { IsControlled: true }) CheckWitness(r.Witness, user, errors);
        if (errors.Count > 0) return errors;
        var (_, err) = await TakeAsync(r.LocationId, batch!.ItemId, r.Quantity, r.BatchId, ct, allowExpired: true);
        if (err is not null) return [err];
        await db.SaveChangesAsync(ct);
        db.Movements.Add(new PharmMovement
        {
            At = clock.GetUtcNow(),
            By = user,
            Witness = Trim(r.Witness, 100),
            Kind = MovementKind.Waste,
            ItemId = batch.ItemId,
            BatchId = batch.Id,
            FromLocationId = r.LocationId,
            Quantity = r.Quantity,
            FromBalance = await TotalAsync(r.LocationId, batch.ItemId, ct),
            Note = Trim(r.Reason, 300)
        });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Waste", "PharmStock", batch.Id.ToString(), reason: $"{item!.Code} batch {batch.BatchNumber} x{r.Quantity}: {r.Reason}", ct: ct);
        return [];
    }

    /// <summary>Stock count: sets a batch at a location to the counted number; the difference is recorded with a reason.</summary>
    public async Task<(int Difference, IReadOnlyList<string> Errors)> CountAsync(CountInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var batch = await db.Batches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == r.BatchId, ct);
        var item = batch is null ? null : await db.Items.AsNoTracking().SingleAsync(i => i.Id == batch.ItemId, ct);
        if (batch is null) errors.Add("Choose the batch.");
        if (!await db.Locations.AnyAsync(l => l.Id == r.LocationId, ct)) errors.Add("Choose the location.");
        if (r.Counted is < 0 or > 1000000) errors.Add("Enter the number counted (0 or more).");
        if (item is { IsControlled: true }) CheckWitness(r.Witness, user, errors);
        if (errors.Count > 0) return (0, errors);
        var row = await db.Stock.SingleOrDefaultAsync(s => s.LocationId == r.LocationId && s.BatchId == r.BatchId, ct);
        var diff = r.Counted - (row?.Quantity ?? 0);
        if (diff == 0)
        {
            await audit.WriteAsync(user, "Count", "PharmStock", batch!.Id.ToString(), reason: $"{item!.Code} batch {batch.BatchNumber} counted {r.Counted}, correct", ct: ct);
            return (0, []);
        }
        if (Trim(r.Reason, 300) is null) return (diff, [$"The count differs by {diff:+#;-#}. Say why before saving."]);
        if (row is null) db.Stock.Add(row = new PharmStock { LocationId = r.LocationId, ItemId = batch!.ItemId, BatchId = batch.Id });
        row.Quantity = r.Counted;
        await db.SaveChangesAsync(ct);
        var bal = await TotalAsync(r.LocationId, batch!.ItemId, ct);
        db.Movements.Add(new PharmMovement
        {
            At = clock.GetUtcNow(),
            By = user,
            Witness = Trim(r.Witness, 100),
            Kind = diff > 0 ? MovementKind.AdjustUp : MovementKind.AdjustDown,
            ItemId = batch.ItemId,
            BatchId = batch.Id,
            FromLocationId = diff < 0 ? r.LocationId : null,
            ToLocationId = diff > 0 ? r.LocationId : null,
            Quantity = Math.Abs(diff),
            FromBalance = diff < 0 ? bal : null,
            ToBalance = diff > 0 ? bal : null,
            Note = Trim(r.Reason, 300)
        });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Count", "PharmStock", batch.Id.ToString(), reason: $"{item!.Code} batch {batch.BatchNumber} counted {r.Counted} ({diff:+#;-#}): {r.Reason}", ct: ct);
        return (diff, []);
    }

    // ------------------------------------------------------------------ dispensing
    public async Task<(DispenseRequest? Request, IReadOnlyList<string> Errors)> RequestAsync(RequestInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var item = await db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Id == r.ItemId, ct);
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        if (item is null || !item.IsActive) errors.Add("Choose an item in use.");
        if (r.Quantity is < 1 or > 100000) errors.Add("Enter how many units are needed.");
        if (!Enum.IsDefined(r.Source)) errors.Add("Choose where the request comes from.");
        var locId = r.LocationId ?? await db.Locations.Where(l => l.Kind == LocationKind.Pharmacy && l.IsActive).OrderBy(l => l.Code).Select(l => (Guid?)l.Id).FirstOrDefaultAsync(ct);
        if (locId is null || !await db.Locations.AnyAsync(l => l.Id == locId && l.IsActive, ct)) errors.Add("Set up a pharmacy store location first.");
        if (errors.Count == 0 && await db.Requests.AnyAsync(x => x.PatientId == r.PatientId && x.ItemId == r.ItemId && (x.Status == RequestStatus.Requested || x.Status == RequestStatus.Checked), ct))
            errors.Add("This patient already has an open request for this item.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        var q = new DispenseRequest
        {
            Number = $"PH{s.NextNumber++:000000}",
            PatientId = r.PatientId,
            ItemId = r.ItemId,
            Quantity = r.Quantity,
            Directions = Trim(r.Directions, 300),
            Source = r.Source,
            Urgent = r.Urgent,
            LocationId = locId!.Value,
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user
        };
        db.Requests.Add(q);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "DispenseRequest", q.Id.ToString(), r.PatientId.ToString(), reason: $"{q.Number} {item!.Code} x{r.Quantity}{(r.Urgent ? " urgent" : "")}", ct: ct);
        return (q, []);
    }

    /// <summary>Pharmacist's clinical check: approve (with an optional note) or reject with a reason.</summary>
    public async Task<string?> CheckAsync(Guid id, bool approve, string? note, string user, CancellationToken ct = default)
    {
        var q = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (q is null) return "Request not found.";
        if (q.Status != RequestStatus.Requested) return "Only a new request can be checked.";
        if (!approve && Trim(note, 300) is null) return "Say why the request is not approved.";
        (q.Status, q.CheckedAt, q.CheckedBy, q.CheckNote) = (approve ? RequestStatus.Checked : RequestStatus.Rejected, clock.GetUtcNow(), user, Trim(note, 300));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, approve ? "Check" : "Reject", "DispenseRequest", q.Id.ToString(), q.PatientId.ToString(), reason: $"{q.Number}{(note is null ? "" : ": " + note)}", ct: ct);
        return null;
    }

    /// <summary>Dispense from the request's location, first expiry first out. Controlled drugs need a second person.</summary>
    public async Task<string?> DispenseAsync(Guid id, string? witness, string user, CancellationToken ct = default)
    {
        var q = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (q is null) return "Request not found.";
        var s = await SettingsAsync(ct);
        if (q.Status == RequestStatus.Requested && s.RequireCheck) return "A pharmacist must check this request first.";
        if (q.Status is not (RequestStatus.Requested or RequestStatus.Checked)) return "This request is not waiting to be dispensed.";
        var item = await db.Items.AsNoTracking().SingleAsync(i => i.Id == q.ItemId, ct);
        var errors = new List<string>();
        if (item.IsControlled) CheckWitness(witness, user, errors);
        if (errors.Count > 0) return errors[0];
        var (picks, err) = await TakeAsync(q.LocationId, q.ItemId, q.Quantity, null, ct);
        if (err is not null) return err;
        (q.Status, q.DispensedAt, q.DispensedBy, q.Witness) = (RequestStatus.Dispensed, clock.GetUtcNow(), user, Trim(witness, 100));
        await db.SaveChangesAsync(ct);
        var bal = await TotalAsync(q.LocationId, q.ItemId, ct);
        foreach (var (batchId, qty) in picks)
            db.Movements.Add(new PharmMovement
            {
                At = clock.GetUtcNow(),
                By = user,
                Witness = Trim(witness, 100),
                Kind = MovementKind.Dispense,
                ItemId = q.ItemId,
                BatchId = batchId,
                FromLocationId = q.LocationId,
                Quantity = qty,
                FromBalance = bal,
                PatientId = q.PatientId,
                RequestId = q.Id,
                Reference = q.Number
            });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Dispense", "DispenseRequest", q.Id.ToString(), q.PatientId.ToString(), reason: $"{q.Number} {item.Code} x{q.Quantity}", ct: ct);
        return null;
    }

    public async Task<string?> CollectAsync(Guid id, string user, CancellationToken ct = default)
    {
        var q = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (q is null) return "Request not found.";
        if (q.Status != RequestStatus.Dispensed) return "Only a dispensed request can be collected.";
        (q.Status, q.CollectedAt, q.CollectedBy) = (RequestStatus.Collected, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Collect", "DispenseRequest", q.Id.ToString(), q.PatientId.ToString(), reason: q.Number, ct: ct);
        return null;
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var q = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (q is null) return "Request not found.";
        if (q.Status is not (RequestStatus.Requested or RequestStatus.Checked)) return "Only a request not yet dispensed can be cancelled.";
        if (Trim(reason, 300) is not { } why) return "Say why the request is cancelled.";
        (q.Status, q.CancelReason) = (RequestStatus.Cancelled, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "DispenseRequest", q.Id.ToString(), q.PatientId.ToString(), reason: $"{q.Number} {why}", ct: ct);
        return null;
    }

    // ------------------------------------------------------------------ views
    /// <summary>Open requests (new, checked, dispensed not yet collected), urgent first then oldest.</summary>
    public async Task<IReadOnlyList<RequestRow>> QueueAsync(CancellationToken ct = default)
    {
        var list = await db.Requests.AsNoTracking()
            .Where(q => q.Status == RequestStatus.Requested || q.Status == RequestStatus.Checked || q.Status == RequestStatus.Dispensed).ToListAsync(ct);
        return await RowsAsync(list, ct);
    }

    public async Task<IReadOnlyList<RequestRow>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await RowsAsync(await db.Requests.AsNoTracking().Where(q => q.PatientId == patientId).OrderByDescending(q => q.RequestedAt).Take(100).ToListAsync(ct), ct);

    private async Task<IReadOnlyList<RequestRow>> RowsAsync(List<DispenseRequest> list, CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        var items = await db.Items.AsNoTracking().ToDictionaryAsync(i => i.Id, ct);
        var pids = list.Select(q => q.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Nhi }).ToDictionaryAsync(p => p.Id, ct);
        var stock = await UsableAsync(ct);
        var now = clock.GetUtcNow();
        return [.. list
            .OrderBy(q => q.Status == RequestStatus.Dispensed).ThenByDescending(q => q.Urgent).ThenBy(q => q.RequestedAt)
            .Select(q =>
            {
                var i = items[q.ItemId];
                var p = pts.GetValueOrDefault(q.PatientId);
                var open = q.Status is RequestStatus.Requested or RequestStatus.Checked;
                var waiting = (int)((open ? now : q.DispensedAt ?? now) - q.RequestedAt).TotalMinutes;
                var target = q.Urgent ? Math.Max(10, s.TurnaroundMinutes / 4) : s.TurnaroundMinutes;
                return new RequestRow(q.Id, q.Number, q.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, i.Id, Label(i), i.IsControlled,
                    q.Quantity, i.Unit, q.Directions, q.Source.ToString(), q.Urgent, q.Status.ToString(), q.RequestedAt, q.RequestedBy, waiting, open && waiting > target,
                    q.CheckedBy, q.CheckNote, q.DispensedBy, q.Witness, stock.GetValueOrDefault((q.LocationId, q.ItemId)));
            })];
    }

    /// <summary>Stock on hand per item and location with batches; optionally one location.</summary>
    public async Task<IReadOnlyList<StockRow>> StockAsync(Guid? locationId = null, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        var soon = today.AddDays(s.ExpiryWarnDays);
        var rows = await db.Stock.AsNoTracking().Where(x => x.Quantity > 0 && (locationId == null || x.LocationId == locationId)).ToListAsync(ct);
        var items = await db.Items.AsNoTracking().ToDictionaryAsync(i => i.Id, ct);
        var locs = await db.Locations.AsNoTracking().ToDictionaryAsync(l => l.Id, ct);
        var batches = await db.Batches.AsNoTracking().ToDictionaryAsync(b => b.Id, ct);
        var result = rows.GroupBy(x => (x.ItemId, x.LocationId)).Select(g =>
        {
            var i = items[g.Key.ItemId];
            var l = locs[g.Key.LocationId];
            var bs = g.Select(x => batches[x.BatchId] is var b ? new BatchRow(b.Id, b.BatchNumber, b.Expiry, x.Quantity, b.Expiry <= today, b.Expiry > today && b.Expiry <= soon) : null!)
                .OrderBy(b => b.Expiry).ToList();
            var usable = bs.Where(b => !b.Expired).Sum(b => b.Quantity);
            return new StockRow(i.Id, i.Code, i.Name, i.Strength, i.Unit, i.IsControlled, i.ReorderLevel, l.Id, l.Name, bs.Sum(b => b.Quantity),
                l.Kind == LocationKind.Pharmacy && i.ReorderLevel > 0 && usable <= i.ReorderLevel, bs.Any(b => b.Expired), bs.Any(b => b.ExpiringSoon), bs);
        }).ToList();
        // Items with a reorder level and no stock at all in a pharmacy store still show (as 0, below reorder).
        if (locationId is null || locs.GetValueOrDefault(locationId.Value)?.Kind == LocationKind.Pharmacy)
            foreach (var store in locs.Values.Where(l => l.Kind == LocationKind.Pharmacy && l.IsActive && (locationId == null || l.Id == locationId)))
                foreach (var i in items.Values.Where(i => i.IsActive && i.ReorderLevel > 0 && !result.Any(r => r.ItemId == i.Id && r.LocationId == store.Id)))
                    result.Add(new StockRow(i.Id, i.Code, i.Name, i.Strength, i.Unit, i.IsControlled, i.ReorderLevel, store.Id, store.Name, 0, true, false, false, []));
        return [.. result.OrderBy(r => r.Location, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal)];
    }

    /// <summary>Below reorder level, expired stock still on the shelf, and batches expiring soon.</summary>
    public async Task<IReadOnlyList<PharmAlert>> AlertsAsync(CancellationToken ct = default)
    {
        var rows = await StockAsync(null, ct);
        var alerts = new List<PharmAlert>();
        foreach (var r in rows)
        {
            if (r.BelowReorder) alerts.Add(new("Reorder", r.ItemId, LabelOf(r), r.Location, $"{r.Batches.Where(b => !b.Expired).Sum(b => b.Quantity)} {r.Unit} left, reorder at {r.ReorderLevel}"));
            foreach (var b in r.Batches.Where(b => b.Expired)) alerts.Add(new("Expired", r.ItemId, LabelOf(r), r.Location, $"Batch {b.BatchNumber} expired {b.Expiry:dd/MM/yyyy}: {b.Quantity} {r.Unit} to waste"));
            foreach (var b in r.Batches.Where(b => b.ExpiringSoon)) alerts.Add(new("Expiring", r.ItemId, LabelOf(r), r.Location, $"Batch {b.BatchNumber} expires {b.Expiry:dd/MM/yyyy}: {b.Quantity} {r.Unit}"));
        }
        return [.. alerts.OrderBy(a => a.Kind switch { "Expired" => 0, "Reorder" => 1, _ => 2 }).ThenBy(a => a.Item, StringComparer.Ordinal)];
    }

    /// <summary>Controlled drug register for one item at one location: every movement in or out with the running balance.</summary>
    public async Task<IReadOnlyList<RegisterLine>> RegisterAsync(Guid itemId, Guid locationId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var moves = await db.Movements.AsNoTracking().Where(m => m.ItemId == itemId && (m.FromLocationId == locationId || m.ToLocationId == locationId) && m.At >= start && m.At < end)
            .OrderBy(m => m.At).ToListAsync(ct);
        var batches = await db.Batches.AsNoTracking().Where(b => b.ItemId == itemId).ToDictionaryAsync(b => b.Id, b => b.BatchNumber, ct);
        var pids = moves.Where(m => m.PatientId != null).Select(m => m.PatientId!.Value).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).Select(p => new { p.Id, p.FamilyName, p.GivenNames }).ToDictionaryAsync(p => p.Id, ct);
        return [.. moves.Select(m =>
        {
            var into = m.ToLocationId == locationId;
            var p = m.PatientId is { } pid ? pts.GetValueOrDefault(pid) : null;
            return new RegisterLine(m.At, m.Kind.ToString(), batches.GetValueOrDefault(m.BatchId) ?? "?", into ? m.Quantity : 0, into ? 0 : m.Quantity,
                (into ? m.ToBalance : m.FromBalance) ?? 0, m.By, m.Witness, p is null ? null : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", m.Reference, m.Note);
        })];
    }

    public async Task<PharmStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var reqs = await db.Requests.AsNoTracking().Where(q => q.RequestedAt >= start && q.RequestedAt < end).ToListAsync(ct);
        var done = reqs.Where(q => q.DispensedAt != null).ToList();
        var turn = done.Select(q => (int)(q.DispensedAt!.Value - q.RequestedAt).TotalMinutes).Order().ToList();
        var late = done.Count(q => (q.DispensedAt!.Value - q.RequestedAt).TotalMinutes > (q.Urgent ? Math.Max(10, s.TurnaroundMinutes / 4) : s.TurnaroundMinutes));
        var moves = await db.Movements.AsNoTracking().Where(m => m.At >= start && m.At < end && (m.Kind == MovementKind.Waste || m.Kind == MovementKind.Receive))
            .Select(m => new { m.Kind, m.Quantity }).ToListAsync(ct);
        var items = await db.Items.AsNoTracking().ToDictionaryAsync(i => i.Id, ct);
        return new PharmStats(from, to, reqs.Count, done.Count, reqs.Count(q => q.Status == RequestStatus.Rejected), reqs.Count(q => q.Status == RequestStatus.Cancelled),
            reqs.Count(q => q.Urgent), turn.Count == 0 ? null : turn[turn.Count / 2], late,
            moves.Where(m => m.Kind == MovementKind.Waste).Sum(m => m.Quantity), moves.Where(m => m.Kind == MovementKind.Receive).Sum(m => m.Quantity),
            [.. reqs.GroupBy(q => q.Source.ToString()).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))],
            [.. done.GroupBy(q => q.ItemId).OrderByDescending(g => g.Count()).ThenBy(g => items[g.Key].Name, StringComparer.Ordinal).Take(10)
                .Select(g => new KeyValuePair<string, int>(Label(items[g.Key]), g.Count()))]);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Requests.Where(q => q.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(q => q.PatientId, survivorId), ct)
        + await db.Movements.Where(m => m.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(m => m.PatientId, survivorId), ct);

    // ------------------------------------------------------------------ helpers
    private static void CheckWitness(string? witness, string user, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(witness) || string.Equals(witness.Trim(), user, StringComparison.OrdinalIgnoreCase))
            errors.Add("Controlled drugs need a second person to witness – name them.");
    }

    /// <summary>Takes stock out of a location: the given batch, or unexpired batches first-expiry-first-out. Changes are tracked, not yet saved.</summary>
    private async Task<(List<(Guid BatchId, int Qty)> Picks, string? Error)> TakeAsync(Guid locationId, Guid itemId, int quantity, Guid? batchId, CancellationToken ct, bool allowExpired = false)
    {
        var today = NzTime.Today(clock);
        var rows = await db.Stock.Where(s => s.LocationId == locationId && s.ItemId == itemId && s.Quantity > 0 && (batchId == null || s.BatchId == batchId)).ToListAsync(ct);
        var ids = rows.Select(r => r.BatchId).ToList();
        var expiry = await db.Batches.AsNoTracking().Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Expiry, ct);
        var usable = rows.Where(r => allowExpired || expiry[r.BatchId] > today).OrderBy(r => expiry[r.BatchId]).ToList();
        var have = usable.Sum(r => r.Quantity);
        if (have < quantity)
            return ([], have == 0 && rows.Count > 0 ? "Only expired stock is left there – waste it and use another batch." : $"Not enough stock there: {have} available, {quantity} needed.");
        var picks = new List<(Guid, int)>();
        var left = quantity;
        foreach (var r in usable)
        {
            if (left == 0) break;
            var take = Math.Min(left, r.Quantity);
            r.Quantity -= take;
            left -= take;
            picks.Add((r.BatchId, take));
        }
        return (picks, null);
    }

    private async Task AddAsync(Guid locationId, Guid itemId, Guid batchId, int quantity, CancellationToken ct)
    {
        var row = db.Stock.Local.SingleOrDefault(s => s.LocationId == locationId && s.BatchId == batchId)
            ?? await db.Stock.SingleOrDefaultAsync(s => s.LocationId == locationId && s.BatchId == batchId, ct);
        if (row is null) db.Stock.Add(row = new PharmStock { LocationId = locationId, ItemId = itemId, BatchId = batchId });
        row.Quantity += quantity;
    }

    private async Task<int> TotalAsync(Guid locationId, Guid itemId, CancellationToken ct) =>
        await db.Stock.Where(s => s.LocationId == locationId && s.ItemId == itemId).SumAsync(s => (int?)s.Quantity, ct) ?? 0;

    private async Task<Dictionary<(Guid, Guid), int>> UsableAsync(CancellationToken ct)
    {
        var today = NzTime.Today(clock);
        var rows = await (from s in db.Stock.AsNoTracking()
                          join b in db.Batches.AsNoTracking() on s.BatchId equals b.Id
                          where s.Quantity > 0 && b.Expiry > today
                          select new { s.LocationId, s.ItemId, s.Quantity }).ToListAsync(ct);
        return rows.GroupBy(r => (r.LocationId, r.ItemId)).ToDictionary(g => g.Key, g => g.Sum(r => r.Quantity));
    }

    private static string Label(PharmItem i) => i.Strength is null ? i.Name : $"{i.Name} {i.Strength}";
    private static string LabelOf(StockRow r) => r.Strength is null ? r.Name : $"{r.Name} {r.Strength}";
    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
