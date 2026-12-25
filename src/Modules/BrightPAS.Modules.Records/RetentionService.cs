using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Records;

/// <summary>Request body for PUT /api/records/rules.</summary>
public sealed record RuleInput(Guid? Id, string Country, string Name, RetentionBasis Basis, int Years, string? Source, bool IsActive);
/// <summary>Request body for POST /api/records/retention/{id:guid}/keep.</summary>
public sealed record KeepInput(string? Reason, int Years);
/// <summary>Returned by RetentionService.ReviewsAsync.</summary>
public sealed record ReviewRow(Guid Id, PatientBrief? Patient, DateOnly LastContact, DateOnly DueOn, string Rule, string Status, string? Reason, DateOnly? KeepUntil,
    string? ArchiveSha256, DateTimeOffset? ArchivedAt, string? ArchivedBy, DateTimeOffset? RequestedAt, string? RequestedBy, DateTimeOffset? ApprovedAt, string? ApprovedBy,
    DateTimeOffset? DestroyedAt, string? Register);

/// <summary>
/// Retention (0.66.0, ADR 0083): rules per country, a review list of records whose retention period has passed (from the last contact the
/// web host works out across modules), and per record: keep for longer (with a reason), archive (an encrypted copy is downloaded and its
/// hash kept), and destruction – only when switched on in settings, only after archiving, and only with a second person's approval.
/// Destruction de-identifies the patient (names, numbers, contact details, alerts) and wipes their documents; the destruction register
/// keeps the MRN, initials and birth year.
/// </summary>
public sealed class RetentionService(RecDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const string DestroyedName = "DESTROYED RECORD";

    /// <summary>Starter rules (check against current law before use; the hospital's own policy may be longer).</summary>
    public static IReadOnlyList<(string Name, RetentionBasis Basis, int Years, string Source)> Starter(string country) => country switch
    {
        "NZ" => [("Health records", RetentionBasis.LastContact, 10, "Health (Retention of Health Information) Regulations 1996 – 10 years from the day after the last care")],
        "AU" => [("Adult records", RetentionBasis.LastContact, 7, "State and territory health records law – commonly 7 years after the last entry"),
                 ("Child records", RetentionBasis.UntilAge, 25, "Commonly until the person turns 25")],
        "GB" => [("Adult records", RetentionBasis.LastContact, 8, "NHS Records Management Code of Practice – 8 years after the conclusion of treatment"),
                 ("Child records", RetentionBasis.UntilAge, 25, "Until the 25th birthday (26th if 17 at the end of treatment)")],
        "US" => [("Adult records", RetentionBasis.LastContact, 10, "Varies by state – a common minimum is 10 years after the last encounter"),
                 ("Minors' records", RetentionBasis.UntilAge, 21, "Commonly until the age of majority plus the limitation period")],
        _ => [],
    };

    public Task<RecSettings> SettingsAsync(CancellationToken ct = default) => Rec.SettingsAsync(db, ct);

    public async Task<IReadOnlyList<string>> SetDestructionAsync(bool allowed, string user, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        (s.DestructionAllowed, s.UpdatedAt, s.UpdatedBy) = (allowed, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "RecSettings", "1", reason: $"record destruction {(allowed ? "allowed" : "off")}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ rules
    public async Task<IReadOnlyList<RecRetentionRule>> RulesAsync(CancellationToken ct = default) =>
        await db.Rules.AsNoTracking().OrderBy(r => r.Country).ThenBy(r => r.Name).ToListAsync(ct);

    public async Task<(RecRetentionRule? Rule, IReadOnlyList<string> Errors)> SaveRuleAsync(RuleInput r, string user, CancellationToken ct = default)
    {
        var country = (r.Country ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var errors = new List<string>();
        if (country.Length != 2 || !country.All(char.IsAsciiLetterUpper)) errors.Add("Give the two-letter country code (e.g. NZ).");
        if (name.Length is 0 or > 100) errors.Add("Give the rule a name.");
        if (!Enum.IsDefined(r.Basis)) errors.Add("Choose what the period counts from.");
        if (r.Years is < 1 or > 150) errors.Add("Years must be 1 to 150.");
        if ((r.Source ?? "").Length > 200) errors.Add("Keep the source to 200 characters.");
        if (errors.Count > 0) return (null, errors);
        RecRetentionRule? x;
        if (r.Id is { } id) { x = await db.Rules.SingleOrDefaultAsync(q => q.Id == id, ct); if (x is null) return (null, ["That rule no longer exists."]); }
        else db.Rules.Add(x = new RecRetentionRule { Country = country, Name = name });
        (x.Country, x.Name, x.Basis, x.Years, x.Source, x.IsActive) = (country, name, r.Basis, r.Years, string.IsNullOrWhiteSpace(r.Source) ? null : r.Source.Trim(), r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "RecRetentionRule", x.Id.ToString(), reason: $"{country} {name} {r.Basis} {r.Years}", ct: ct);
        return (x, []);
    }

    public async Task<int> LoadStarterAsync(string country, string user, CancellationToken ct = default)
    {
        var c = (country ?? "").ToUpperInvariant();
        var added = 0;
        foreach (var (name, basis, years, source) in Starter(c))
        {
            if (await db.Rules.AnyAsync(r => r.Country == c && r.Name == name, ct)) continue;
            var (rule, _) = await SaveRuleAsync(new(null, c, name, basis, years, source, true), user, ct);
            if (rule is not null) added++;
        }
        return added;
    }

    /// <summary>When a record may go under the country's active rules: the latest of every rule that applies (null = no rule).</summary>
    public static DateOnly? DueOn(IReadOnlyList<RecRetentionRule> rules, DateOnly dateOfBirth, DateOnly lastContact)
    {
        DateOnly? due = null;
        foreach (var r in rules.Where(r => r.IsActive))
        {
            var d = r.Basis == RetentionBasis.LastContact ? lastContact.AddDays(1).AddYears(r.Years) : dateOfBirth.AddYears(r.Years);
            if (due is null || d > due) due = d;
        }
        return due;
    }

    // ------------------------------------------------------------------ review
    /// <summary>Works out the review list from each patient's last contact (supplied by the caller). Returns how many records are due.</summary>
    public async Task<int> ReviewAsync(IReadOnlyDictionary<Guid, DateOnly> lastContact, string country, string user, CancellationToken ct = default)
    {
        var rules = (await RulesAsync(ct)).Where(r => r.Country == country && r.IsActive).ToList();
        var today = NzTime.Today(clock);
        var existing = await db.Reviews.ToDictionaryAsync(r => r.PatientId, ct);
        var pats = await patients.Patients.AsNoTracking().Where(p => p.MergedIntoId == null).Select(p => new { p.Id, p.DateOfBirth, p.CreatedAt }).ToListAsync(ct);
        var ruleNames = string.Join(" / ", rules.Select(r => r.Name));
        var now = clock.GetUtcNow();
        foreach (var p in pats)
        {
            var last = lastContact.TryGetValue(p.Id, out var lc) ? lc : DateOnly.FromDateTime(p.CreatedAt.ToNz().DateTime);
            var due = rules.Count == 0 ? null : DueOn(rules, p.DateOfBirth, last);
            existing.TryGetValue(p.Id, out var rev);
            if (due is { } d && d <= today)
            {
                if (rev is null) db.Reviews.Add(new RecReview { PatientId = p.Id, LastContact = last, DueOn = d, Rule = ruleNames, UpdatedAt = now, UpdatedBy = user });
                else if (rev.Status is ReviewStatus.Due or ReviewStatus.Keep)
                {
                    (rev.LastContact, rev.DueOn, rev.Rule) = (last, d, ruleNames);
                    if (rev.Status == ReviewStatus.Keep && rev.KeepUntil is { } k && k <= today) (rev.Status, rev.UpdatedAt, rev.UpdatedBy) = (ReviewStatus.Due, now, user);
                }
            }
            else if (rev is { Status: ReviewStatus.Due }) db.Reviews.Remove(rev); // seen again since – no longer due
        }
        var s = await SettingsAsync(ct);
        s.LastReviewAt = now;
        await db.SaveChangesAsync(ct);
        var count = await db.Reviews.CountAsync(r => r.Status == ReviewStatus.Due, ct);
        await audit.WriteAsync(user, "RetentionReview", "RecReview", "all", reason: $"{country}: {count} due", ct: ct);
        return count;
    }

    public async Task<IReadOnlyList<ReviewRow>> ReviewsAsync(string view, CancellationToken ct = default)
    {
        var q = db.Reviews.AsNoTracking();
        q = view switch
        {
            "due" => q.Where(r => r.Status == ReviewStatus.Due),
            "keep" => q.Where(r => r.Status == ReviewStatus.Keep),
            "archived" => q.Where(r => r.Status == ReviewStatus.Archived || r.Status == ReviewStatus.DestroyRequested),
            "destroyed" => q.Where(r => r.Status == ReviewStatus.Destroyed),
            _ => q,
        };
        var list = await q.OrderBy(r => r.DueOn).Take(500).ToListAsync(ct);
        var pats = await Rec.PatientsAsync(patients, list.Select(r => r.PatientId), ct);
        return list.Select(r => new ReviewRow(r.Id, r.Status == ReviewStatus.Destroyed ? null : pats.GetValueOrDefault(r.PatientId), r.LastContact, r.DueOn, r.Rule, r.Status.ToString(),
            r.Reason, r.KeepUntil, r.ArchiveSha256, r.ArchivedAt, r.ArchivedBy, r.RequestedAt, r.RequestedBy, r.ApprovedAt, r.ApprovedBy, r.DestroyedAt, r.Register)).ToList();
    }

    public async Task<RecReview?> GetAsync(Guid id, CancellationToken ct = default) => await db.Reviews.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);

    public async Task<string?> KeepAsync(Guid id, KeepInput r, string user, CancellationToken ct = default)
    {
        var why = (r.Reason ?? "").Trim();
        if (why.Length is 0 or > 300) return "Say why the record is kept (e.g. legal hold, ongoing care, research).";
        if (r.Years is < 1 or > 50) return "Keep for 1 to 50 more years.";
        var rev = await db.Reviews.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rev is null) return "That review no longer exists.";
        if (rev.Status is ReviewStatus.Destroyed or ReviewStatus.DestroyRequested) return "That record is already being destroyed.";
        (rev.Status, rev.Reason, rev.KeepUntil, rev.UpdatedAt, rev.UpdatedBy) = (ReviewStatus.Keep, why, NzTime.Today(clock).AddYears(r.Years), clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RetentionKeep", "RecReview", id.ToString(), rev.PatientId.ToString(), reason: $"{r.Years} years: {why}", ct: ct);
        return null;
    }

    /// <summary>Records that an archive copy was made (the caller builds and hands over the encrypted file).</summary>
    public async Task<string?> ArchivedAsync(Guid id, string sha256, string user, CancellationToken ct = default)
    {
        var rev = await db.Reviews.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rev is null) return "That review no longer exists.";
        if (rev.Status is ReviewStatus.Destroyed) return "That record has been destroyed.";
        (rev.ArchiveSha256, rev.ArchivedAt, rev.ArchivedBy, rev.UpdatedAt, rev.UpdatedBy) = (sha256, clock.GetUtcNow(), user, clock.GetUtcNow(), user);
        if (rev.Status is ReviewStatus.Due or ReviewStatus.Keep) rev.Status = ReviewStatus.Archived;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RetentionArchive", "RecReview", id.ToString(), rev.PatientId.ToString(), reason: $"archive SHA-256 {sha256}", ct: ct);
        return null;
    }

    public async Task<string?> RequestDestroyAsync(Guid id, string user, CancellationToken ct = default)
    {
        if (!(await SettingsAsync(ct)).DestructionAllowed) return "Destroying records is switched off in Set-up.";
        var rev = await db.Reviews.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rev is null) return "That review no longer exists.";
        if (rev.Status != ReviewStatus.Archived) return "Archive the record before asking for it to be destroyed.";
        if (rev.DueOn > NzTime.Today(clock)) return "The retention period has not ended.";
        (rev.Status, rev.RequestedAt, rev.RequestedBy, rev.UpdatedAt, rev.UpdatedBy) = (ReviewStatus.DestroyRequested, clock.GetUtcNow(), user, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RetentionDestroyRequest", "RecReview", id.ToString(), rev.PatientId.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> CancelDestroyAsync(Guid id, string user, CancellationToken ct = default)
    {
        var rev = await db.Reviews.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rev is null) return "That review no longer exists.";
        if (rev.Status != ReviewStatus.DestroyRequested) return "Destruction has not been asked for.";
        (rev.Status, rev.RequestedAt, rev.RequestedBy, rev.UpdatedAt, rev.UpdatedBy) = (ReviewStatus.Archived, null, null, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "RecReview", id.ToString(), rev.PatientId.ToString(), reason: "destruction request withdrawn", ct: ct);
        return null;
    }

    /// <summary>A second person approves: the patient is de-identified and their documents wiped, inside one transaction.</summary>
    public async Task<string?> ApproveDestroyAsync(Guid id, string user, CancellationToken ct = default)
    {
        if (!(await SettingsAsync(ct)).DestructionAllowed) return "Destroying records is switched off in Set-up.";
        var rev = await db.Reviews.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rev is null) return "That review no longer exists.";
        if (rev.Status != ReviewStatus.DestroyRequested) return "Destruction has not been asked for.";
        if (string.Equals(rev.RequestedBy, user, StringComparison.OrdinalIgnoreCase)) return "A second person must approve destruction.";
        var p = await patients.Patients.Include(x => x.Alerts).Include(x => x.Ethnicities).SingleOrDefaultAsync(x => x.Id == rev.PatientId, ct);
        if (p is null) return "That patient no longer exists.";
        var now = clock.GetUtcNow();
        var strategy = patients.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await patients.Database.BeginTransactionAsync(ct);
            rev.Register = $"{p.Mrn} {Initial(p.GivenNames)}{Initial(p.FamilyName)} born {p.DateOfBirth.Year}";
            (p.FamilyName, p.GivenNames, p.PreferredName, p.FamilyNameSearch, p.GivenNamesSearch) = (DestroyedName, "-", null, "DESTROYED RECORD", "-");
            (p.Nhi, p.NationalId, p.MobilePhone, p.HomePhone, p.Email) = (null, null, null, null, null);
            (p.AddressLine1, p.AddressLine2, p.Suburb, p.City, p.Postcode, p.Gender, p.GpPracticeHpiFacilityId) = (null, null, null, null, null, null, null);
            p.DateOfBirth = new DateOnly(p.DateOfBirth.Year, 1, 1);
            p.UpdatedAt = now;
            p.Alerts.Clear();
            p.Ethnicities.Clear();
            var docIds = await patients.Documents.Where(d => d.PatientId == p.Id).Select(d => d.Id).ToListAsync(ct);
            await patients.DocumentTexts.Where(t => docIds.Contains(t.DocumentId)).ExecuteDeleteAsync(ct);
            await patients.Documents.Where(d => d.PatientId == p.Id).ExecuteUpdateAsync(s => s.SetProperty(d => d.Content, Array.Empty<byte>()).SetProperty(d => d.Title, "Destroyed")
                .SetProperty(d => d.FileName, "destroyed").SetProperty(d => d.IsDeleted, true).SetProperty(d => d.DeletedReason, "Destroyed at the end of the retention period")
                .SetProperty(d => d.DeletedBy, user).SetProperty(d => d.DeletedAt, now), ct);
            await patients.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
        (rev.Status, rev.ApprovedAt, rev.ApprovedBy, rev.DestroyedAt, rev.UpdatedAt, rev.UpdatedBy) = (ReviewStatus.Destroyed, now, user, now, now, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RetentionDestroy", "RecReview", id.ToString(), rev.PatientId.ToString(), reason: $"{rev.Register}; asked by {rev.RequestedBy}", ct: ct);
        return null;
    }

    private static string Initial(string s) => s.Length == 0 ? "" : s[..1].ToUpperInvariant();

    /// <summary>The destruction register (what was destroyed, when, under which rule, who asked and who approved, and the archive hash).</summary>
    public async Task<string> RegisterCsvAsync(CancellationToken ct = default)
    {
        var rows = await db.Reviews.AsNoTracking().Where(r => r.Status == ReviewStatus.Destroyed).OrderBy(r => r.DestroyedAt).ToListAsync(ct);
        var sb = new StringBuilder("record,last_contact,due_on,rule,archive_sha256,asked_by,approved_by,destroyed_at\n");
        foreach (var r in rows)
            sb.Append(string.Join(',', Rec.Csv(r.Register), r.LastContact.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                r.DueOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Rec.Csv(r.Rule), r.ArchiveSha256, Rec.Csv(r.RequestedBy), Rec.Csv(r.ApprovedBy),
                r.DestroyedAt?.ToNz().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture))).Append('\n');
        return sb.ToString();
    }
}
