using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Orders;

/// <summary>Part of SetInput.Items.</summary>
public sealed record SetItemInput(OrderKind Kind, string? Code, string Text, string? Detail, bool Selected);
/// <summary>Request body for POST /api/orders/sets.</summary>
public sealed record SetInput(Guid? Id, string Name, string? Description, string? Specialty, bool IsActive, IReadOnlyList<SetItemInput> Items);
/// <summary>Part of PlaceInput.Lines.</summary>
public sealed record OrderLine(OrderKind Kind, string? Code, string Text, string? Detail, OrderPriority Priority);
/// <summary>Request body for POST /api/orders/place.</summary>
public sealed record PlaceInput(Guid PatientId, Guid? SetId, IReadOnlyList<OrderLine> Lines);
/// <summary>Part of PathwayInput.Steps.</summary>
public sealed record StepInput(int Day, string Text);
/// <summary>Request body for POST /api/orders/pathways.</summary>
public sealed record PathwayInput(Guid? Id, string Name, string? Description, bool IsActive, IReadOnlyList<StepInput> Steps);
/// <summary>Request body for POST /api/orders/pathways/start.</summary>
public sealed record StartPathwayInput(Guid PatientId, Guid PathwayId, DateOnly? StartOn);
/// <summary>Request body for POST /api/orders/patient-pathways/{id:guid}/steps.</summary>
public sealed record StepRecordInput(Guid StepId, bool Variance, string? Note);
/// <summary>Request body for PUT /api/orders/settings.</summary>
public sealed record OrdSettingsInput(bool AlertsOn, int AssessmentHours, bool SendToModules);

/// <summary>Order sets, orders and care pathways (0.69.0, ADR 0086). Sending on to other modules is done by the web layer (OrdersLink).</summary>
public sealed class OrderService(OrdDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<OrdSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct) ?? new OrdSettings();

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(OrdSettingsInput r, string user, CancellationToken ct = default)
    {
        if (r.AssessmentHours is < 1 or > 168) return ["An assessment stays current for 1 to 168 hours."];
        var s = await db.Settings.SingleAsync(ct);
        (s.AlertsOn, s.AssessmentHours, s.SendToModules, s.UpdatedAt, s.UpdatedBy) = (r.AlertsOn, r.AssessmentHours, r.SendToModules, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "OrdersSettingsChanged", "OrdSettings", "1", reason: $"alerts={r.AlertsOn} hours={r.AssessmentHours} send={r.SendToModules}", ct: ct);
        return [];
    }

    // ---- Order sets ----
    public async Task<IReadOnlyList<OrdSet>> SetsAsync(bool activeOnly, CancellationToken ct = default) =>
        await db.Sets.AsNoTracking().Include(s => s.Items.OrderBy(i => i.Sort)).Where(s => !activeOnly || s.IsActive).OrderBy(s => s.Name).ToListAsync(ct);

    public async Task<(OrdSet? Set, IReadOnlyList<string> Errors)> SaveSetAsync(SetInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var name = r.Name?.Trim() ?? "";
        if (r.Items is null || r.Items.Any(i => i is null)) return (null, ["Add at least one order to the set."]);
        if (name.Length is 0 or > 150) e.Add("Give the order set a name (up to 150 characters).");
        if (r.Items.Count == 0) e.Add("Add at least one order to the set.");
        if (r.Items.Count > 60) e.Add("An order set holds up to 60 orders.");
        e.AddRange(r.Items.Select((i, n) => LineProblem(i.Kind, i.Code, i.Text) is { } p ? $"Order {n + 1}: {p}" : null).OfType<string>());
        if (await db.Sets.AnyAsync(s => s.Name == name && s.Id != (r.Id ?? Guid.Empty), ct)) e.Add("Another order set has that name.");
        OrdSet? set = null;
        if (r.Id is { } id && (set = await db.Sets.Include(s => s.Items).SingleOrDefaultAsync(s => s.Id == id, ct)) is null) e.Add("Order set not found.");
        if (e.Count > 0) return (null, e);
        if (set is null) { set = new OrdSet { Name = name }; db.Sets.Add(set); }
        else db.SetItems.RemoveRange(set.Items);
        set.Name = name; set.Description = Trim(r.Description, 500); set.Specialty = Trim(r.Specialty, 100); set.IsActive = r.IsActive;
        set.UpdatedAt = clock.GetUtcNow(); set.UpdatedBy = user;
        var items = r.Items.Select((i, n) => new OrdSetItem { SetId = set.Id, Kind = i.Kind, Code = Trim(i.Code, 30)?.ToUpperInvariant(), Text = i.Text.Trim(), Detail = Trim(i.Detail, 500), Selected = i.Selected, Sort = n }).ToList();
        db.SetItems.AddRange(items);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "OrderSetSaved", "OrdSet", set.Id.ToString(), reason: $"{name} ({items.Count} orders)", ct: ct);
        return (set, []);
    }

    private static string? LineProblem(OrderKind kind, string? code, string? text)
    {
        if (!Enum.IsDefined(kind)) return "choose what kind of order it is.";
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 200) return "say what is ordered (up to 200 characters).";
        if (code is { Length: > 30 }) return "the code is up to 30 characters.";
        return null;
    }

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();

    // ---- Orders ----
    public async Task<(IReadOnlyList<OrdOrder> Orders, IReadOnlyList<string> Errors)> PlaceAsync(PlaceInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (r.Lines is null || r.Lines.Any(l => l is null)) return ([], ["Choose at least one order."]);
        if (r.Lines.Count == 0) e.Add("Choose at least one order.");
        if (r.Lines.Count > 60) e.Add("Up to 60 orders at a time.");
        e.AddRange(r.Lines.Select((l, n) => LineProblem(l.Kind, l.Code, l.Text) is { } p ? $"Order {n + 1}: {p}" : Enum.IsDefined(l.Priority) ? null : $"Order {n + 1}: choose a priority.").OfType<string>());
        if (r.SetId is { } sid && !await db.Sets.AnyAsync(s => s.Id == sid, ct)) e.Add("Order set not found.");
        if (e.Count > 0) return ([], e);
        var placed = new List<OrdOrder>();
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            placed.Clear();
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var s = await db.Settings.SingleAsync(ct);
            var now = clock.GetUtcNow();
            foreach (var l in r.Lines)
                placed.Add(new OrdOrder
                {
                    Number = $"OR{s.NextNumber++:000000}",
                    PatientId = r.PatientId,
                    Kind = l.Kind,
                    Code = Trim(l.Code, 30)?.ToUpperInvariant(),
                    Text = l.Text.Trim(),
                    Detail = Trim(l.Detail, 500),
                    Priority = l.Priority,
                    SetId = r.SetId,
                    OrderedAt = now,
                    OrderedBy = user,
                });
            db.Orders.AddRange(placed);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
        await audit.WriteAsync(user, "OrdersPlaced", "OrdOrder", string.Join(",", placed.Select(o => o.Number)), patientId: r.PatientId.ToString(), ct: ct);
        return (placed, []);
    }

    /// <summary>Records where an order went (called by the web layer after the receiving module accepted it, or why it did not).</summary>
    public async Task MarkSentAsync(Guid orderId, string? module, Guid? id, string? number, string? note, CancellationToken ct = default)
    {
        var o = await db.Orders.SingleAsync(x => x.Id == orderId, ct);
        o.SentTo = module; o.SentId = id; o.SentNumber = number; o.SendNote = Trim(note, 300);
        if (module is not null) o.Status = OrderStatus.Sent;
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OrdOrder>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking().Where(o => o.PatientId == patientId).OrderByDescending(o => o.OrderedAt).ThenBy(o => o.Number).Take(200).ToListAsync(ct);

    /// <summary>Open orders not sent to another module (care orders and anything waiting), oldest first; optionally only one kind.</summary>
    public async Task<IReadOnlyList<OrdOrder>> OpenAsync(OrderKind? kind, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Requested && (kind == null || o.Kind == kind))
            .OrderByDescending(o => o.Priority).ThenBy(o => o.OrderedAt).Take(500).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> EndAsync(Guid id, bool done, string? reason, string user, CancellationToken ct = default)
    {
        var o = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return ["Order not found."];
        if (o.Status is OrderStatus.Done or OrderStatus.Cancelled) return ["This order is already finished."];
        if (!done && string.IsNullOrWhiteSpace(reason)) return ["Say why the order is cancelled."];
        o.Status = done ? OrderStatus.Done : OrderStatus.Cancelled; o.EndedAt = clock.GetUtcNow(); o.EndedBy = user; o.EndReason = Trim(reason, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, done ? "OrderDone" : "OrderCancelled", "OrdOrder", o.Number, patientId: o.PatientId.ToString(), reason: o.EndReason, ct: ct);
        return [];
    }

    // ---- Pathways ----
    public async Task<IReadOnlyList<OrdPathway>> PathwaysAsync(bool activeOnly, CancellationToken ct = default) =>
        await db.Pathways.AsNoTracking().Include(p => p.Steps.OrderBy(s => s.Day).ThenBy(s => s.Sort)).Where(p => !activeOnly || p.IsActive).OrderBy(p => p.Name).ToListAsync(ct);

    /// <summary>Saves a care pathway template with its steps.</summary>
    public async Task<(OrdPathway? Pathway, IReadOnlyList<string> Errors)> SavePathwayAsync(PathwayInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var name = r.Name?.Trim() ?? "";
        if (r.Steps is null || r.Steps.Any(s => s is null)) return (null, ["A pathway has 1 to 100 steps."]);
        if (name.Length is 0 or > 150) e.Add("Give the pathway a name (up to 150 characters).");
        if (r.Steps.Count is 0 or > 100) e.Add("A pathway has 1 to 100 steps.");
        if (r.Steps.Any(s => s.Day is < 0 or > 365)) e.Add("Steps are on day 0 to 365.");
        if (r.Steps.Any(s => string.IsNullOrWhiteSpace(s.Text) || s.Text.Trim().Length > 200)) e.Add("Each step needs a description (up to 200 characters).");
        if (await db.Pathways.AnyAsync(p => p.Name == name && p.Id != (r.Id ?? Guid.Empty), ct)) e.Add("Another pathway has that name.");
        OrdPathway? p = null;
        if (r.Id is { } id && (p = await db.Pathways.Include(x => x.Steps).SingleOrDefaultAsync(x => x.Id == id, ct)) is null) e.Add("Pathway not found.");
        if (p is not null && await db.PatientPathways.AnyAsync(x => x.PathwayId == p.Id, ct) && (p.Steps.Count != r.Steps.Count || p.Steps.OrderBy(s => s.Sort).Zip(r.Steps).Any(z => z.First.Day != z.Second.Day || z.First.Text != z.Second.Text.Trim())))
            e.Add("Patients are already on this pathway, so its steps can't change. Save it under a new name instead.");
        if (e.Count > 0) return (null, e);
        if (p is null)
        {
            p = new OrdPathway { Name = name };
            db.Pathways.Add(p);
            db.PathwaySteps.AddRange(r.Steps.Select((s, n) => new OrdPathwayStep { PathwayId = p.Id, Day = s.Day, Text = s.Text.Trim(), Sort = n }));
        }
        else if (!await db.PatientPathways.AnyAsync(x => x.PathwayId == p.Id, ct))
        {
            db.PathwaySteps.RemoveRange(p.Steps);
            db.PathwaySteps.AddRange(r.Steps.Select((s, n) => new OrdPathwayStep { PathwayId = p.Id, Day = s.Day, Text = s.Text.Trim(), Sort = n }));
        }
        p.Name = name; p.Description = Trim(r.Description, 500); p.IsActive = r.IsActive; p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PathwaySaved", "OrdPathway", p.Id.ToString(), reason: name, ct: ct);
        return (p, []);
    }

    public async Task<(OrdPatientPathway? Started, IReadOnlyList<string> Errors)> StartPathwayAsync(StartPathwayInput r, string user, CancellationToken ct = default)
    {
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) return (null, ["Patient not found."]);
        if (!await db.Pathways.AnyAsync(p => p.Id == r.PathwayId && p.IsActive, ct)) return (null, ["Pathway not found."]);
        if (await db.PatientPathways.AnyAsync(x => x.PatientId == r.PatientId && x.PathwayId == r.PathwayId && x.Status == PathwayStatus.Active, ct))
            return (null, ["The patient is already on this pathway."]);
        var pp = new OrdPatientPathway { PatientId = r.PatientId, PathwayId = r.PathwayId, StartedOn = r.StartOn ?? NzTime.Today(clock), StartedAt = clock.GetUtcNow(), StartedBy = user };
        db.PatientPathways.Add(pp);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PathwayStarted", "OrdPatientPathway", pp.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (pp, []);
    }

    public async Task<IReadOnlyList<string>> RecordStepAsync(Guid patientPathwayId, StepRecordInput r, string user, CancellationToken ct = default)
    {
        var pp = await db.PatientPathways.Include(x => x.Records).SingleOrDefaultAsync(x => x.Id == patientPathwayId, ct);
        if (pp is null) return ["Not found."];
        if (pp.Status != PathwayStatus.Active) return ["This pathway has ended."];
        if (!await db.PathwaySteps.AnyAsync(s => s.Id == r.StepId && s.PathwayId == pp.PathwayId, ct)) return ["Step not found."];
        if (pp.Records.Any(x => x.StepId == r.StepId)) return ["This step is already recorded."];
        if (r.Variance && string.IsNullOrWhiteSpace(r.Note)) return ["Say why the step was not done as planned."];
        db.StepRecords.Add(new OrdStepRecord { PatientPathwayId = pp.Id, StepId = r.StepId, Variance = r.Variance, Note = Trim(r.Note, 500), At = clock.GetUtcNow(), By = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Variance ? "PathwayVariance" : "PathwayStepDone", "OrdPatientPathway", pp.Id.ToString(), patientId: pp.PatientId.ToString(), reason: r.Note, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> EndPathwayAsync(Guid id, bool completed, string? reason, string user, CancellationToken ct = default)
    {
        var pp = await db.PatientPathways.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (pp is null) return ["Not found."];
        if (pp.Status != PathwayStatus.Active) return ["This pathway has already ended."];
        if (!completed && string.IsNullOrWhiteSpace(reason)) return ["Say why the pathway is stopped."];
        pp.Status = completed ? PathwayStatus.Completed : PathwayStatus.Stopped; pp.EndedAt = clock.GetUtcNow(); pp.EndedBy = user; pp.EndReason = Trim(reason, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, completed ? "PathwayCompleted" : "PathwayStopped", "OrdPatientPathway", pp.Id.ToString(), patientId: pp.PatientId.ToString(), reason: pp.EndReason, ct: ct);
        return [];
    }

    /// <summary>A patient's pathways with each step's due date and what was recorded.</summary>
    public async Task<IReadOnlyList<object>> PatientPathwaysAsync(Guid patientId, CancellationToken ct = default)
    {
        var list = await db.PatientPathways.AsNoTracking().Include(x => x.Records).Where(x => x.PatientId == patientId).OrderByDescending(x => x.StartedAt).ToListAsync(ct);
        var ids = list.Select(x => x.PathwayId).Distinct().ToList();
        var paths = await db.Pathways.AsNoTracking().Include(p => p.Steps).Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var today = NzTime.Today(clock);
        return [.. list.Select(pp =>
        {
            var p = paths[pp.PathwayId];
            return (object)new
            {
                pp.Id, pp.PathwayId, pathway = p.Name, pp.StartedOn, status = pp.Status.ToString(), pp.StartedBy, pp.EndedAt, pp.EndReason,
                steps = p.Steps.OrderBy(s => s.Day).ThenBy(s => s.Sort).Select(s =>
                {
                    var rec = pp.Records.FirstOrDefault(x => x.StepId == s.Id);
                    var due = pp.StartedOn.AddDays(s.Day);
                    return new { s.Id, s.Day, s.Text, due, overdue = rec is null && pp.Status == PathwayStatus.Active && due < today, done = rec is not null, variance = rec?.Variance ?? false, note = rec?.Note, at = rec?.At, by = rec?.By };
                }),
            };
        })];
    }

    public static string AnswersJson(IReadOnlyDictionary<string, string> a) => JsonSerializer.Serialize(a, JsonSerializerOptions.Web);
}
