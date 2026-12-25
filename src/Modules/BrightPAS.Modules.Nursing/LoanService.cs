using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;

namespace BrightPAS.Modules.Nursing;

/// <summary>Request body for POST /api/nursing/loan-items.</summary>
public sealed record LoanItemInput(Guid? Id, string? Name, string? Category, string? AssetTag, string? Notes, Guid? SiteId = null);
/// <summary>Request body for POST /api/nursing/loans.</summary>
public sealed record LendInput(Guid ItemId, Guid PatientId, Guid? BookingId, DateOnly? DueBack, string? Notes);
/// <summary>Request body for POST /api/nursing/loans/{id:guid}/return.</summary>
public sealed record ReturnInput(string? Condition, bool Withdraw, string? WithdrawReason);
/// <summary>Returned by LoanService.ItemsAsync.</summary>
public sealed record LoanItemRow(Guid Id, string Name, string? Category, string AssetTag, string Status, string? Notes, string? WithdrawnReason, Guid? LoanId,
    string? Patient, Guid? PatientId, DateOnly? DueBack, bool Overdue, Guid? SiteId = null);
/// <summary>Returned by LoanService.LoansAsync.</summary>
public sealed record LoanRow(Guid Id, Guid ItemId, string Item, string AssetTag, Guid PatientId, string Patient, string Mrn, DateTimeOffset LoanedAt, string LoanedBy,
    DateOnly? DueBack, DateTimeOffset? ReturnedAt, string? ReturnedBy, string? ReturnCondition, string? Notes, bool Overdue);

/// <summary>
/// Equipment lent to patients (0.39.0): crutches, cold therapy units, slings, shower stools… Lend to a patient (and episode) with a due-back date, take
/// back with its condition, withdraw from use with a reason. Lists: on loan (overdue first), available, a patient's history and withdrawn items.
/// </summary>
public sealed class LoanService(NursingDbContext db, PatientsDbContext patients, TheatreDbContext theatre, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Categories = ["Mobility", "Cold therapy", "Support and slings", "Bathroom", "Other"];

    public async Task<(LoanItem? Item, IReadOnlyList<string> Errors)> SaveItemAsync(LoanItemInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = r.Name?.Trim() ?? "";
        var tag = r.AssetTag?.Trim().ToUpperInvariant() ?? "";
        if (name.Length is 0 or > 120) errors.Add("Enter what the item is (up to 120 characters).");
        if (tag.Length is 0 or > 40) errors.Add("Enter its asset tag or number (up to 40 characters).");
        if (r.Category is { Length: > 0 } c && !Categories.Contains(c, StringComparer.Ordinal)) errors.Add("Choose a category from the list.");
        if (r.Notes?.Length > 500) errors.Add("Notes are too long (500 characters).");
        if (errors.Count == 0 && await db.LoanItems.AnyAsync(x => x.AssetTag == tag && x.Id != (r.Id ?? Guid.Empty), ct)) errors.Add($"Asset tag {tag} is already used.");
        if (errors.Count > 0) return (null, errors);
        var item = r.Id is { } id ? await db.LoanItems.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && item is null) return (null, ["Item not found."]);
        if (item is null) { item = new LoanItem(); db.LoanItems.Add(item); }
        item.Name = name; item.AssetTag = tag; item.SiteId = r.SiteId; item.Category = r.Category is { Length: > 0 } ? r.Category : null; item.Notes = r.Notes?.Trim() is { Length: > 0 } n ? n : null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "LoanItem", item.Id.ToString(), reason: $"{name} ({tag})", ct: ct);
        return (item, []);
    }

    public async Task<IReadOnlyList<string>> LendAsync(LendInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var item = await db.LoanItems.SingleOrDefaultAsync(x => x.Id == r.ItemId, ct);
        if (item is null) errors.Add("Item not found.");
        else if (item.Status != LoanItemStatus.Available) errors.Add($"{item.Name} ({item.AssetTag}) is {(item.Status == LoanItemStatus.OnLoan ? "already on loan" : "withdrawn from use")}.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId && p.MergedIntoId == null, ct)) errors.Add("Patient not found.");
        if (r.BookingId is { } bid && !await theatre.Bookings.AnyAsync(b => b.Id == bid && b.PatientId == r.PatientId, ct)) errors.Add("That episode is not this patient's.");
        if (r.DueBack is { } due && due < NzTime.Today(clock)) errors.Add("Due back cannot be in the past.");
        if (r.Notes?.Length > 500) errors.Add("Notes are too long (500 characters).");
        if (errors.Count > 0) return errors;
        var loan = new PatientLoan { ItemId = item!.Id, PatientId = r.PatientId, BookingId = r.BookingId, DueBack = r.DueBack, Notes = r.Notes?.Trim() is { Length: > 0 } n ? n : null, LoanedAt = clock.GetUtcNow(), LoanedBy = user };
        item.Status = LoanItemStatus.OnLoan;
        db.Loans.Add(loan);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Lend", "PatientLoan", loan.Id.ToString(), r.PatientId.ToString(), reason: $"{item.Name} ({item.AssetTag})", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> ReturnAsync(Guid loanId, ReturnInput r, string user, CancellationToken ct = default)
    {
        var loan = await db.Loans.SingleOrDefaultAsync(x => x.Id == loanId, ct);
        if (loan is null) return ["Loan not found."];
        if (loan.ReturnedAt is not null) return ["Already returned."];
        if (r.Withdraw && string.IsNullOrWhiteSpace(r.WithdrawReason)) return ["Say why the item is being withdrawn from use."];
        if (r.Condition?.Length > 300 || r.WithdrawReason?.Length > 300) return ["Condition or reason is too long (300 characters)."];
        var item = await db.LoanItems.SingleAsync(x => x.Id == loan.ItemId, ct);
        loan.ReturnedAt = clock.GetUtcNow();
        loan.ReturnedBy = user;
        loan.ReturnCondition = r.Condition?.Trim() is { Length: > 0 } c ? c : null;
        if (r.Withdraw) Withdraw(item, r.WithdrawReason!, user);
        else item.Status = LoanItemStatus.Available;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Return", "PatientLoan", loan.Id.ToString(), loan.PatientId.ToString(), reason: $"{item.Name} ({item.AssetTag}){(r.Withdraw ? "; withdrawn" : "")}", ct: ct);
        return [];
    }

    public async Task<string?> WithdrawAsync(Guid itemId, string? reason, string user, CancellationToken ct = default)
    {
        var item = await db.LoanItems.SingleOrDefaultAsync(x => x.Id == itemId, ct);
        if (item is null) return "Item not found.";
        if (item.Status == LoanItemStatus.OnLoan) return "The item is on loan – take it back first.";
        if (item.Status == LoanItemStatus.Withdrawn) return "Already withdrawn.";
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 300) return "Say why the item is being withdrawn (up to 300 characters).";
        Withdraw(item, reason, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Withdraw", "LoanItem", item.Id.ToString(), reason: reason, ct: ct);
        return null;
    }

    public async Task<string?> RestoreAsync(Guid itemId, string user, CancellationToken ct = default)
    {
        var item = await db.LoanItems.SingleOrDefaultAsync(x => x.Id == itemId, ct);
        if (item is null) return "Item not found.";
        if (item.Status != LoanItemStatus.Withdrawn) return "The item is not withdrawn.";
        item.Status = LoanItemStatus.Available;
        item.WithdrawnAt = null; item.WithdrawnBy = null; item.WithdrawnReason = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Restore", "LoanItem", item.Id.ToString(), ct: ct);
        return null;
    }

    private void Withdraw(LoanItem item, string reason, string user)
    {
        item.Status = LoanItemStatus.Withdrawn;
        item.WithdrawnReason = reason.Trim();
        item.WithdrawnAt = clock.GetUtcNow();
        item.WithdrawnBy = user;
    }

    /// <summary>All items with who has them (view: all, available, onloan, overdue, withdrawn).</summary>
    public async Task<IReadOnlyList<LoanItemRow>> ItemsAsync(string? view, Guid? siteId = null, CancellationToken ct = default)
    {
        var items = await db.LoanItems.AsNoTracking().Where(x => siteId == null || x.SiteId == null || x.SiteId == siteId).OrderBy(x => x.Name).ThenBy(x => x.AssetTag).ToListAsync(ct);
        var open = await db.Loans.AsNoTracking().Where(l => l.ReturnedAt == null).ToListAsync(ct);
        var pids = open.Select(l => l.PatientId).Distinct().ToList();
        var names = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames} ({p.Mrn})", ct);
        var today = NzTime.Today(clock);
        var rows = items.Select(i =>
        {
            var l = open.FirstOrDefault(x => x.ItemId == i.Id);
            return new LoanItemRow(i.Id, i.Name, i.Category, i.AssetTag, i.Status.ToString(), i.Notes, i.WithdrawnReason, l?.Id, l is null ? null : names.GetValueOrDefault(l.PatientId, "?"),
                l?.PatientId, l?.DueBack, l?.DueBack is { } d && d < today, i.SiteId);
        });
        return (view switch
        {
            "available" => rows.Where(r => r.Status == nameof(LoanItemStatus.Available)),
            "onloan" => rows.Where(r => r.Status == nameof(LoanItemStatus.OnLoan)).OrderByDescending(r => r.Overdue).ThenBy(r => r.DueBack),
            "overdue" => rows.Where(r => r.Overdue).OrderBy(r => r.DueBack),
            "withdrawn" => rows.Where(r => r.Status == nameof(LoanItemStatus.Withdrawn)),
            _ => rows,
        }).ToList();
    }

    /// <summary>Loan history – for one patient, or everything lent in a period.</summary>
    public async Task<IReadOnlyList<LoanRow>> LoansAsync(Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Loans.AsNoTracking();
        if (patientId is { } p) q = q.Where(l => l.PatientId == p);
        var loans = await q.OrderByDescending(l => l.LoanedAt).Take(500).ToListAsync(ct);
        var itemIds = loans.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.LoanItems.AsNoTracking().Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var pids = loans.Select(l => l.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(x => pids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var today = NzTime.Today(clock);
        return loans.Select(l =>
        {
            items.TryGetValue(l.ItemId, out var i);
            people.TryGetValue(l.PatientId, out var pt);
            return new LoanRow(l.Id, l.ItemId, i?.Name ?? "?", i?.AssetTag ?? "", l.PatientId, pt is null ? "?" : $"{pt.FamilyName.ToUpperInvariant()}, {pt.GivenNames}", pt?.Mrn ?? "",
                l.LoanedAt, l.LoanedBy, l.DueBack, l.ReturnedAt, l.ReturnedBy, l.ReturnCondition, l.Notes, l.ReturnedAt is null && l.DueBack is { } d && d < today);
        }).ToList();
    }
}
