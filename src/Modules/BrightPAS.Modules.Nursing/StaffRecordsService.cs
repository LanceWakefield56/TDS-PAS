using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Rostering;

namespace BrightPAS.Modules.Nursing;

/// <summary>Returned by StaffRecordsService.StatusForAsync.</summary>
public sealed record StaffStatus(IReadOnlyList<string> Skills, IReadOnlyList<string> OutOfDate);
/// <summary>Request body for POST /api/nursing/staff-types.</summary>
public sealed record ItemTypeInput(Guid? Id, string? Name, StaffItemCategory Category, int? RenewMonths, string? RequiredFor, string? Skill, bool IsActive);
/// <summary>Request body for POST /api/nursing/staff-items.</summary>
public sealed record StaffItemInput(Guid StaffId, Guid TypeId, DateOnly AchievedOn, DateOnly? ExpiresOn, string? Reference, decimal? Hours, decimal? Cost, string? Notes);
/// <summary>Returned by StaffRecordsService.ItemsAsync.</summary>
public sealed record StaffItemRow(Guid Id, Guid StaffId, string Staff, Guid TypeId, string Type, string Category, DateOnly AchievedOn, DateOnly? ExpiresOn, string? Reference,
    decimal? Hours, decimal? Cost, string? Notes, string RecordedBy, DateTimeOffset RecordedAt);
/// <summary>One required item for one person: Current, DueSoon, Overdue or Missing.</summary>
public sealed record DueRow(Guid StaffId, string Staff, string Role, string Item, string Category, string State, DateOnly? ExpiresOn);
/// <summary>Request body for POST /api/nursing/staff-health.</summary>
public sealed record HealthInput(Guid StaffId, StaffHealthKind Kind, DateOnly Date, string? Details, DateOnly? FollowUpOn);
/// <summary>Returned by StaffRecordsService.HealthAsync.</summary>
public sealed record HealthRow(Guid Id, Guid StaffId, string Staff, string Kind, DateOnly Date, string Details, DateOnly? FollowUpOn, DateOnly? ClosedOn, string RecordedBy);
/// <summary>Returned by StaffRecordsService.SkillOnShiftAsync.</summary>
public sealed record SkillOnShift(Guid StaffId, string Name, string Role, string Hours, DateOnly? ExpiresOn);
/// <summary>Returned by StaffRecordsService.SickLeaveAsync.</summary>
public sealed record SickRow(Guid StaffId, string Staff, int Episodes, int Days, int NextToWeekend);
/// <summary>Returned by StaffRecordsService.HoursAsync.</summary>
public sealed record HoursRow(Guid StaffId, string Staff, string Role, decimal Rostered, decimal? Contracted, decimal? Difference, decimal TrainingHours, decimal TrainingCost);

/// <summary>
/// Staff training, competencies and confidential staff health (0.39.0): APC, indemnity, BLS/ALS, sedation and recovery competencies, in-service
/// training and annual reviews, with what is due or overdue for each roster role; who on a shift holds a skill; sick-leave patterns and rostered
/// against contracted hours. Staff health (immunisations, injuries, exposures, return-to-work) needs its own permission and every read is audited.
/// </summary>
public sealed class StaffRecordsService(NursingDbContext db, RosterDbContext roster, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Skills = ["Recovery", "Sedation", "Endoscopy", "Paediatrics", "Resuscitation", "Scrub", "Anaesthetic assistance"];

    /// <summary>Returned by StaffRecordsService.StaffAsync.</summary>
    public sealed record StaffOption(Guid Id, string Name, string Role, bool IsActive);

    /// <summary>Staff from the roster, for choosing whose record it is.</summary>
    public async Task<IReadOnlyList<StaffOption>> StaffAsync(CancellationToken ct = default) =>
        (await roster.Staff.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)).Select(x => new StaffOption(x.Id, x.Name, x.Role.ToString(), x.IsActive)).ToList();

    // ---------------------------------------------------------------- record types
    public async Task<IReadOnlyList<StaffItemType>> TypesAsync(CancellationToken ct = default) =>
        await db.ItemTypes.AsNoTracking().OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(ct);

    public async Task<(StaffItemType? Type, IReadOnlyList<string> Errors)> SaveTypeAsync(ItemTypeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = r.Name?.Trim() ?? "";
        if (name.Length is 0 or > 120) errors.Add("Enter a name (up to 120 characters).");
        if (r.RenewMonths is < 1 or > 120) errors.Add("Renew every 1 to 120 months, or leave blank if it does not expire.");
        var roles = Roles(r.RequiredFor, errors);
        if (!Enum.IsDefined(r.Category)) errors.Add("Choose a category.");
        if (errors.Count == 0 && await db.ItemTypes.AnyAsync(x => x.Name == name && x.Id != (r.Id ?? Guid.Empty), ct)) errors.Add("There is already a record type with that name.");
        if (errors.Count > 0) return (null, errors);
        var t = r.Id is { } id ? await db.ItemTypes.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && t is null) return (null, ["Record type not found."]);
        if (t is null) { t = new StaffItemType(); db.ItemTypes.Add(t); }
        t.Name = name; t.Category = r.Category; t.RenewMonths = r.RenewMonths; t.RequiredFor = roles; t.Skill = Trim(r.Skill, 60); t.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "StaffItemType", t.Id.ToString(), reason: $"{name}; required for {roles ?? "nobody"}", ct: ct);
        return (t, []);
    }

    private static string? Roles(string? csv, List<string> errors)
    {
        var parts = (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var p in parts.Where(p => !Enum.TryParse<StaffRole>(p, out _))) errors.Add($"Unknown roster role \"{p}\".");
        return parts.Length == 0 ? null : string.Join(',', parts.Distinct(StringComparer.Ordinal));
    }

    // ---------------------------------------------------------------- records
    public async Task<(StaffItem? Item, IReadOnlyList<string> Errors)> AddItemAsync(StaffItemInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var type = await db.ItemTypes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.TypeId, ct);
        if (type is null) errors.Add("Choose what the record is.");
        if (!await roster.Staff.AnyAsync(x => x.Id == r.StaffId, ct)) errors.Add("Choose the staff member.");
        var today = NzTime.Today(clock);
        if (r.AchievedOn > today) errors.Add("The date achieved cannot be in the future.");
        if (r.ExpiresOn is { } e && e < r.AchievedOn) errors.Add("It cannot expire before it was achieved.");
        if (r.Hours is < 0 or > 1000 || r.Cost is < 0 or > 1_000_000) errors.Add("Hours and cost cannot be negative.");
        if (errors.Count > 0) return (null, errors);
        // A renewing item without a typed expiry expires after its renewal period (end of month handling by AddMonths covers 29 Feb).
        var expires = r.ExpiresOn ?? (type!.RenewMonths is { } m ? r.AchievedOn.AddMonths(m) : null);
        var item = new StaffItem
        {
            StaffId = r.StaffId,
            TypeId = r.TypeId,
            AchievedOn = r.AchievedOn,
            ExpiresOn = expires,
            Reference = Trim(r.Reference, 100),
            Hours = r.Hours,
            Cost = r.Cost,
            Notes = Trim(r.Notes, 500),
            RecordedAt = clock.GetUtcNow(),
            RecordedBy = user,
        };
        db.StaffItems.Add(item);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "StaffItem", item.Id.ToString(), reason: $"{type!.Name} for staff {r.StaffId}; expires {expires?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "never"}", ct: ct);
        return (item, []);
    }

    public async Task<string?> RemoveItemAsync(Guid id, string user, CancellationToken ct = default)
    {
        var item = await db.StaffItems.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
        if (item is null) return "Record not found.";
        item.IsActive = false;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delete", "StaffItem", id.ToString(), reason: "Entered in error", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<StaffItemRow>> ItemsAsync(Guid? staffId, CancellationToken ct = default)
    {
        var q = db.StaffItems.AsNoTracking().Where(x => x.IsActive);
        if (staffId is { } s) q = q.Where(x => x.StaffId == s);
        var items = await q.OrderByDescending(x => x.AchievedOn).Take(1000).ToListAsync(ct);
        var types = await db.ItemTypes.AsNoTracking().ToDictionaryAsync(x => x.Id, ct);
        var names = await roster.Staff.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        return items.Select(x => new StaffItemRow(x.Id, x.StaffId, names.GetValueOrDefault(x.StaffId, "?"), x.TypeId, types.TryGetValue(x.TypeId, out var t) ? t.Name : "?",
            t?.Category.ToString() ?? "", x.AchievedOn, x.ExpiresOn, x.Reference, x.Hours, x.Cost, x.Notes, x.RecordedBy, x.RecordedAt)).ToList();
    }

    /// <summary>Every required item for every active staff member (by roster role), with its state today. Optionally only the ones needing action.</summary>
    public async Task<IReadOnlyList<DueRow>> DueAsync(bool actionOnly, CancellationToken ct = default)
    {
        var settings = await db.Settings.AsNoTracking().Where(x => x.SiteId == null).OrderBy(x => x.Id).FirstOrDefaultAsync(ct) ?? new NursingSettings();
        var today = NzTime.Today(clock);
        var staff = await roster.Staff.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct);
        var types = await db.ItemTypes.AsNoTracking().Where(x => x.IsActive && x.RequiredFor != null).ToListAsync(ct);
        var items = await db.StaffItems.AsNoTracking().Where(x => x.IsActive).ToListAsync(ct);
        var rows = new List<DueRow>();
        foreach (var m in staff)
            foreach (var t in types.Where(t => Required(t, m.Role.ToString())))
            {
                var latest = items.Where(i => i.StaffId == m.Id && i.TypeId == t.Id).OrderByDescending(i => i.ExpiresOn ?? DateOnly.MaxValue).ThenByDescending(i => i.AchievedOn).FirstOrDefault();
                var state = State(latest, today, settings.DueSoonDays);
                if (!actionOnly || state != "Current") rows.Add(new(m.Id, m.Name, m.Role.ToString(), t.Name, t.Category.ToString(), state, latest?.ExpiresOn));
            }
        return rows.OrderBy(r => r.State switch { "Overdue" => 0, "Missing" => 1, "DueSoon" => 2, _ => 3 }).ThenBy(r => r.ExpiresOn).ThenBy(r => r.Staff, StringComparer.Ordinal).ToList();
    }

    private static bool Required(StaffItemType t, string role) =>
        (t.RequiredFor ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(role, StringComparer.Ordinal);

    private static string State(StaffItem? latest, DateOnly on, int dueSoonDays) =>
        latest is null ? "Missing" : latest.ExpiresOn is not { } e ? "Current" : e < on ? "Overdue" : e <= on.AddDays(dueSoonDays) ? "DueSoon" : "Current";

    /// <summary>For the staffing screen: each person's current skills and the required items they are missing or overdue on, on a given day.</summary>
    internal static async Task<Dictionary<Guid, StaffStatus>> StatusForAsync(NursingDbContext db, IReadOnlyCollection<Guid> staffIds, IReadOnlyDictionary<Guid, string> roles,
        DateOnly on, int dueSoonDays, CancellationToken ct)
    {
        var types = await db.ItemTypes.AsNoTracking().Where(x => x.IsActive).ToListAsync(ct);
        var items = await db.StaffItems.AsNoTracking().Where(x => x.IsActive && staffIds.Contains(x.StaffId)).ToListAsync(ct);
        var result = new Dictionary<Guid, StaffStatus>();
        foreach (var id in staffIds)
        {
            var mine = items.Where(i => i.StaffId == id).ToList();
            var skills = types.Where(t => t.Skill is { Length: > 0 } && mine.Any(i => i.TypeId == t.Id && (i.ExpiresOn is null || i.ExpiresOn >= on)))
                .Select(t => t.Skill!).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).ToList();
            var role = roles.GetValueOrDefault(id, "");
            var missing = types.Where(t => Required(t, role)).Select(t => (t, latest: mine.Where(i => i.TypeId == t.Id).OrderByDescending(i => i.ExpiresOn ?? DateOnly.MaxValue).FirstOrDefault()))
                .Where(x => State(x.latest, on, dueSoonDays) is "Overdue" or "Missing")
                .Select(x => x.latest is null ? $"no {x.t.Name}" : $"{x.t.Name} expired {x.latest.ExpiresOn:d MMM yyyy}").ToList();
            result[id] = new(skills, missing);
        }
        return result;
    }

    /// <summary>Who rostered on a day holds a current record showing a skill (e.g. who can recover a sedation patient this afternoon).</summary>
    public async Task<IReadOnlyList<SkillOnShift>> SkillOnShiftAsync(DateOnly date, string skill, CancellationToken ct = default)
    {
        var onLeave = await roster.Leave.AsNoTracking().Where(l => l.Status == LeaveStatus.Approved && l.From <= date && l.To >= date).Select(l => l.StaffId).ToListAsync(ct);
        var shifts = await roster.Shifts.AsNoTracking().Where(x => x.Date == date && !onLeave.Contains(x.StaffId)).ToListAsync(ct);
        var ids = shifts.Select(x => x.StaffId).Distinct().ToList();
        var typeIds = await db.ItemTypes.AsNoTracking().Where(x => x.IsActive && x.Skill == skill).Select(x => x.Id).ToListAsync(ct);
        var items = await db.StaffItems.AsNoTracking().Where(x => x.IsActive && ids.Contains(x.StaffId) && typeIds.Contains(x.TypeId) && (x.ExpiresOn == null || x.ExpiresOn >= date)).ToListAsync(ct);
        var staff = await roster.Staff.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return items.GroupBy(i => i.StaffId).Where(g => staff.ContainsKey(g.Key)).Select(g => new SkillOnShift(g.Key, staff[g.Key].Name, staff[g.Key].Role.ToString(),
                string.Join(", ", shifts.Where(x => x.StaffId == g.Key).OrderBy(x => x.Start).Select(x => x.AllDay ? "all day" : $"{x.Start:HH\\:mm}–{x.End:HH\\:mm}")),
                g.Max(i => i.ExpiresOn)))
            .OrderBy(x => x.Name, StringComparer.Ordinal).ToList();
    }

    // ---------------------------------------------------------------- confidential staff health
    public async Task<(StaffHealthEntry? Entry, IReadOnlyList<string> Errors)> AddHealthAsync(HealthInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await roster.Staff.AnyAsync(x => x.Id == r.StaffId, ct)) errors.Add("Choose the staff member.");
        if (!Enum.IsDefined(r.Kind)) errors.Add("Choose what kind of entry it is.");
        var details = r.Details?.Trim() ?? "";
        if (details.Length is 0 or > 2000) errors.Add("Enter the details (up to 2000 characters).");
        if (r.Date > NzTime.Today(clock)) errors.Add("The date cannot be in the future.");
        if (r.FollowUpOn is { } f && f < r.Date) errors.Add("Follow-up cannot be before the date.");
        if (errors.Count > 0) return (null, errors);
        var e = new StaffHealthEntry { StaffId = r.StaffId, Kind = r.Kind, Date = r.Date, Details = details, FollowUpOn = r.FollowUpOn, RecordedAt = clock.GetUtcNow(), RecordedBy = user };
        db.StaffHealth.Add(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "StaffHealth", e.Id.ToString(), reason: $"{r.Kind} for staff {r.StaffId}", ct: ct);
        return (e, []);
    }

    public async Task<string?> CloseHealthAsync(Guid id, string user, CancellationToken ct = default)
    {
        var e = await db.StaffHealth.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return "Entry not found.";
        if (e.ClosedOn is not null) return "Already closed.";
        e.ClosedOn = NzTime.Today(clock);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Close", "StaffHealth", id.ToString(), ct: ct);
        return null;
    }

    /// <summary>Staff health entries – for one person, or open follow-ups for everyone. Reading is audited (confidential).</summary>
    public async Task<IReadOnlyList<HealthRow>> HealthAsync(Guid? staffId, string user, CancellationToken ct = default)
    {
        var q = db.StaffHealth.AsNoTracking();
        q = staffId is { } s ? q.Where(x => x.StaffId == s) : q.Where(x => x.ClosedOn == null && x.FollowUpOn != null);
        var rows = await q.OrderByDescending(x => x.Date).Take(500).ToListAsync(ct);
        var names = await roster.Staff.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        await audit.WriteAsync(user, "View", "StaffHealth", staffId?.ToString() ?? "follow-ups", reason: $"{rows.Count} entr{(rows.Count == 1 ? "y" : "ies")}", ct: ct);
        return rows.Select(x => new HealthRow(x.Id, x.StaffId, names.GetValueOrDefault(x.StaffId, "?"), x.Kind.ToString(), x.Date, x.Details, x.FollowUpOn, x.ClosedOn, x.RecordedBy)).ToList();
    }

    // ---------------------------------------------------------------- HR reports
    /// <summary>Sick leave in a period per person: how many separate absences, days, and how many touched a weekend (Friday or Monday).</summary>
    public async Task<IReadOnlyList<SickRow>> SickLeaveAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var leave = await roster.Leave.AsNoTracking().Where(l => l.Type == LeaveType.Sick && l.Status != LeaveStatus.Declined && l.Status != LeaveStatus.Cancelled && l.From <= to && l.To >= from).ToListAsync(ct);
        var names = await roster.Staff.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        return leave.GroupBy(l => l.StaffId).Select(g => new SickRow(g.Key, names.GetValueOrDefault(g.Key, "?"), g.Count(),
                g.Sum(l => (l.To < to ? l.To : to).DayNumber - (l.From > from ? l.From : from).DayNumber + 1),
                g.Count(l => l.From.DayOfWeek == DayOfWeek.Monday || l.To.DayOfWeek == DayOfWeek.Friday)))
            .OrderByDescending(x => x.Episodes).ThenBy(x => x.Staff, StringComparer.Ordinal).ToList();
    }

    /// <summary>Hours rostered in a period against contracted hours (per week × weeks), with training hours and cost recorded in the period.</summary>
    public async Task<IReadOnlyList<HoursRow>> HoursAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var shifts = await roster.Shifts.AsNoTracking().Where(x => x.Date >= from && x.Date <= to).ToListAsync(ct);
        var staff = await roster.Staff.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct);
        var training = await db.StaffItems.AsNoTracking().Where(x => x.IsActive && x.AchievedOn >= from && x.AchievedOn <= to).ToListAsync(ct);
        var weeks = (to.DayNumber - from.DayNumber + 1) / 7m;
        return staff.Select(m =>
        {
            var hours = shifts.Where(x => x.StaffId == m.Id && !x.AllDay && x.Start is not null && x.End is not null)
                .Sum(x => (decimal)(x.End!.Value - x.Start!.Value).TotalMinutes - x.BreakMinutes) / 60m
                + shifts.Count(x => x.StaffId == m.Id && x.AllDay) * 8m;
            decimal? contracted = m.ContractedHours is { } c ? Math.Round(c * weeks, 1) : null;
            var mine = training.Where(t => t.StaffId == m.Id).ToList();
            return new HoursRow(m.Id, m.Name, m.Role.ToString(), Math.Round(hours, 1), contracted, contracted is { } k ? Math.Round(hours - k, 1) : null,
                mine.Sum(t => t.Hours ?? 0), mine.Sum(t => t.Cost ?? 0));
        }).ToList();
    }

    private static string? Trim(string? s, int max) => s?.Trim() is { Length: > 0 } t ? (t.Length > max ? t[..max] : t) : null;
}
