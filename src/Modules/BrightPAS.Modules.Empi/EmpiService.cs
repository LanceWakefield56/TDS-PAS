using System.Globalization;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Empi;

/// <summary>Request body for POST /api/empi/sources.</summary>
public sealed record SourceInput(Guid? Id, string Code, string Name, string? Authority, bool IsActive);
/// <summary>Request body for POST /api/empi/identities.</summary>
public sealed record IdentityInput(string SourceCode, string LocalId, string FamilyName, string GivenNames, DateOnly? DateOfBirth, string? Sex, string? HealthId, string? Postcode, string? Phone);
/// <summary>Request body for PUT /api/empi/settings.</summary>
public sealed record EmpiSettingsInput(bool AutoLink, int AutoLinkScore, int ReviewScore);

/// <summary>Returned by EmpiService.View.</summary>
public sealed record PersonView(Guid? PatientId, string? Mrn, string Name, DateOnly? DateOfBirth, string Sex, string? HealthId, string? Postcode, string? Phone);
/// <summary>Returned by EmpiService.IdentitiesAsync.</summary>
public sealed record IdentityRow(Guid Id, string Source, string SourceName, string LocalId, PersonView Person, string State, int? Score, Guid? PatientId, string? Patient, string? Mrn,
    DateTimeOffset ReceivedAt, DateTimeOffset? LinkedAt, string? LinkedBy);
/// <summary>Returned by EmpiService.CandidatesAsync.</summary>
public sealed record CandidateRow(Guid Id, string Kind, int Score, string Reasons, string Status, PersonView Left, PersonView Right, string? LeftSource, Guid? IdentityId, DateTimeOffset FoundAt,
    string? DecidedBy, string? Note);
/// <summary>Returned by EmpiService.ReceiveAsync.</summary>
public sealed record ReceiveResult(Guid? IdentityId, string State, Guid? PatientId, int? Score, IReadOnlyList<string> Errors);
/// <summary>Returned by EmpiService.ImportAsync.</summary>
public sealed record EmpiImportResult(int Linked, int Review, int Unlinked, IReadOnlyList<string> Problems);
/// <summary>Input to EmpiService.Xref.</summary>
public sealed record XrefRow(string Source, string SourceName, string? Authority, string LocalId, string State);
/// <summary>Returned by EmpiService.XrefAsync.</summary>
public sealed record Xref(Guid PatientId, string Mrn, string? Nhi, string? NationalId, string Name, IReadOnlyList<XrefRow> Identities);
/// <summary>Input to EmpiService.EmpiStats.</summary>
public sealed record SourceStats(string Code, string Name, int Identities, int Linked, int Review, int Unlinked);
/// <summary>Returned by EmpiService.StatsAsync.</summary>
public sealed record EmpiStats(int Identities, int Linked, int Review, int Unlinked, int OpenCandidates, int DuplicatesOpen, int MergesRequested, int NotSame, IReadOnlyList<SourceStats> Sources);

/// <summary>Enterprise master patient index (0.62.0, ADR 0079).</summary>
public sealed class EmpiService(EmpiDbContext db, PatientsDbContext patients, IdentityService identity, AuditWriter audit, TimeProvider clock)
{
    // ------------------------------------------------------------------ settings and sources
    public async Task<EmpiSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new EmpiSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(EmpiSettingsInput r, string user, CancellationToken ct = default)
    {
        if (r.ReviewScore is < 1 or > Matcher.Max) return [$"The review score must be 1 to {Matcher.Max}."];
        if (r.AutoLinkScore <= r.ReviewScore || r.AutoLinkScore > Matcher.Max) return [$"The automatic link score must be above the review score and at most {Matcher.Max}."];
        if (r.AutoLink && r.AutoLinkScore < 17) return ["Automatic linking needs a score of at least 17, so the health number must match."];
        var s = await SettingsAsync(ct);
        (s.AutoLink, s.AutoLinkScore, s.ReviewScore, s.UpdatedAt, s.UpdatedBy) = (r.AutoLink, r.AutoLinkScore, r.ReviewScore, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "EmpiSettings", "1", reason: $"auto {(r.AutoLink ? "on" : "off")} at {r.AutoLinkScore}; review {r.ReviewScore}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<EmpiSource>> SourcesAsync(CancellationToken ct = default) => await db.Sources.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);

    public async Task<(EmpiSource? Source, IReadOnlyList<string> Errors)> SaveSourceAsync(SourceInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length is < 1 or > 20 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) errors.Add("Enter a short code (letters, numbers, - or _).");
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length > 150) errors.Add("Enter the system's name.");
        if (r.Authority is { Length: > 200 }) errors.Add("The assigning authority is too long.");
        if (await db.Sources.AnyAsync(s => s.Code == code && s.Id != r.Id, ct)) errors.Add("That code is already used.");
        if (errors.Count > 0) return (null, errors);
        var s = r.Id is Guid id ? await db.Sources.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && s is null) return (null, ["That system no longer exists."]);
        if (s is null) db.Sources.Add(s = new EmpiSource { Code = code, Name = r.Name.Trim() });
        (s.Code, s.Name, s.Authority, s.IsActive) = (code, r.Name.Trim(), string.IsNullOrWhiteSpace(r.Authority) ? null : r.Authority.Trim(), r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "EmpiSource", s.Id.ToString(), reason: s.Code, ct: ct);
        return (s, []);
    }

    // ------------------------------------------------------------------ incoming identities
    public async Task<ReceiveResult> ReceiveAsync(IdentityInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.SourceCode ?? "").Trim().ToUpperInvariant();
        var src = await db.Sources.SingleOrDefaultAsync(s => s.Code == code, ct);
        if (src is null || !src.IsActive) errors.Add($"System {code} is not set up or not in use.");
        var local = (r.LocalId ?? "").Trim();
        if (local.Length is < 1 or > 60) errors.Add("The system's own patient number is missing.");
        if (string.IsNullOrWhiteSpace(r.FamilyName) || r.FamilyName.Trim().Length > 100) errors.Add("The family name is missing.");
        if (string.IsNullOrWhiteSpace(r.GivenNames) || r.GivenNames.Trim().Length > 150) errors.Add("The given name is missing.");
        if (r.DateOfBirth is DateOnly d && (d.Year < 1890 || d > DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(1))) errors.Add("The birth date is not possible.");
        if (errors.Count > 0) return new(null, "", null, null, errors);
        var sex = (r.Sex ?? "").Trim().ToUpperInvariant() switch { "F" or "FEMALE" => "F", "M" or "MALE" => "M", _ => "U" };
        var now = clock.GetUtcNow();
        var x = await db.Identities.SingleOrDefaultAsync(i => i.SourceId == src!.Id && i.LocalId == local, ct);
        if (x is null) db.Identities.Add(x = new EmpiIdentity { SourceId = src!.Id, LocalId = local, FamilyName = "", GivenNames = "", Sex = sex });
        (x.FamilyName, x.GivenNames, x.DateOfBirth, x.Sex, x.HealthId, x.Postcode, x.Phone, x.ReceivedAt) =
            (r.FamilyName.Trim(), r.GivenNames.Trim(), r.DateOfBirth, sex, Cut(Matcher.Id(r.HealthId), 20), Cut(r.Postcode?.Trim(), 10), Cut(r.Phone?.Trim(), 20), now);
        await db.SaveChangesAsync(ct);
        if (x.State is LinkState.Linked or LinkState.AutoLinked && x.PatientId is not null)
            return new(x.Id, x.State.ToString(), x.PatientId, x.Score, []);
        await MatchAsync(x, user, ct);
        return new(x.Id, x.State.ToString(), x.PatientId, x.Score, []);
    }

    /// <summary>CSV: system, number, family name, given names, birth date (yyyy-mm-dd), sex, health number, postcode, phone.</summary>
    public async Task<EmpiImportResult> ImportAsync(string csv, string user, CancellationToken ct = default)
    {
        int linked = 0, review = 0, unlinked = 0;
        var problems = new List<string>();
        var lines = (csv ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var l = lines[i].Trim();
            if (l.Length == 0 || (i == 0 && l.StartsWith("system", StringComparison.OrdinalIgnoreCase))) continue;
            var f = l.Split(',');
            if (f.Length < 6) { problems.Add($"Line {i + 1}: needs at least system, number, family name, given names, birth date and sex."); continue; }
            DateOnly? dob = null;
            if (f[4].Trim().Length > 0)
            {
                if (!DateOnly.TryParseExact(f[4].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) { problems.Add($"Line {i + 1}: birth date must be yyyy-mm-dd."); continue; }
                dob = d;
            }
            string? F(int n) => f.Length > n && f[n].Trim().Length > 0 ? f[n].Trim() : null;
            var r = await ReceiveAsync(new(f[0], f[1], f[2], f[3], dob, f[5], F(6), F(7), F(8)), user, ct);
            if (r.Errors.Count > 0) { problems.Add($"Line {i + 1}: {r.Errors[0]}"); continue; }
            if (r.State is nameof(LinkState.Linked) or nameof(LinkState.AutoLinked)) linked++;
            else if (r.State == nameof(LinkState.Review)) review++;
            else unlinked++;
        }
        await audit.WriteAsync(user, "Import", "EmpiIdentity", "file", reason: $"{linked} linked, {review} to review, {unlinked} unlinked, {problems.Count} problems", ct: ct);
        return new(linked, review, unlinked, problems);
    }

    private async Task MatchAsync(EmpiIdentity x, string user, CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        var person = new Person(x.FamilyName, x.GivenNames, x.DateOfBirth, x.Sex, x.HealthId, x.Postcode, x.Phone);
        var family = Matcher.Key(x.FamilyName);
        var hid = x.HealthId;
        var pool = await patients.Patients.AsNoTracking()
            .Where(p => p.MergedIntoId == null && ((hid != null && (p.Nhi == hid || p.NationalId == hid)) || (x.DateOfBirth != null && p.DateOfBirth == x.DateOfBirth) || p.FamilyNameSearch == family))
            .Take(300).ToListAsync(ct);
        var notSame = (await db.Candidates.Where(c => c.IdentityId == x.Id && c.Status == CandidateStatus.NotSame).Select(c => c.PatientId).ToListAsync(ct)).ToHashSet();
        var scored = pool.Where(p => !notSame.Contains(p.Id)).Select(p => (p, m: Matcher.Score(person, Matcher.From(p)))).OrderByDescending(t => t.m.Score).ToList();
        var open = await db.Candidates.Where(c => c.IdentityId == x.Id && c.Status == CandidateStatus.Open).ToListAsync(ct);
        db.Candidates.RemoveRange(open);
        var best = scored.FirstOrDefault();
        var now = clock.GetUtcNow();
        if (best.p is not null && s.AutoLink && best.m.Score >= s.AutoLinkScore && (scored.Count == 1 || scored[1].m.Score < s.ReviewScore))
        {
            (x.PatientId, x.State, x.Score, x.LinkedAt, x.LinkedBy) = (best.p.Id, LinkState.AutoLinked, best.m.Score, now, "automatic");
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(user, "EmpiAutoLink", "EmpiIdentity", x.Id.ToString(), best.p.Id.ToString(), reason: $"score {best.m.Score}: {best.m.Text}", ct: ct);
            return;
        }
        var review = scored.Where(t => t.m.Score >= s.ReviewScore).Take(3).ToList();
        foreach (var (p, m) in review)
            db.Candidates.Add(new EmpiCandidate { IdentityId = x.Id, PatientId = p.Id, Score = m.Score, Reasons = Cut(m.Text, 500)!, FoundAt = now });
        (x.PatientId, x.State, x.Score, x.LinkedAt, x.LinkedBy) = (null, review.Count > 0 ? LinkState.Review : LinkState.Unlinked, best.p is null ? null : best.m.Score, null, null);
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ review
    public async Task<IReadOnlyList<CandidateRow>> CandidatesAsync(bool openOnly, CancellationToken ct = default)
    {
        var list = await db.Candidates.AsNoTracking().Where(c => !openOnly || c.Status == CandidateStatus.Open).OrderByDescending(c => c.Status == CandidateStatus.Open).ThenByDescending(c => c.Score).Take(300).ToListAsync(ct);
        var ids = list.Select(c => c.PatientId).Concat(list.Where(c => c.OtherPatientId != null).Select(c => c.OtherPatientId!.Value)).Distinct().ToList();
        var pats = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var idIds = list.Where(c => c.IdentityId != null).Select(c => c.IdentityId!.Value).ToList();
        var idents = await db.Identities.AsNoTracking().Where(i => idIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var sources = await db.Sources.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var rows = new List<CandidateRow>();
        foreach (var c in list)
        {
            if (!pats.TryGetValue(c.PatientId, out var right)) continue;
            PersonView left;
            string? src = null;
            if (c.IdentityId is Guid iid && idents.TryGetValue(iid, out var i)) { left = View(i); src = sources.TryGetValue(i.SourceId, out var so) ? so.Name : null; }
            else if (c.OtherPatientId is Guid op && pats.TryGetValue(op, out var other)) left = View(other);
            else continue;
            rows.Add(new CandidateRow(c.Id, c.IdentityId is null ? "duplicate" : "identity", c.Score, c.Reasons, c.Status.ToString(), left, View(right), src, c.IdentityId, c.FoundAt, c.DecidedBy, c.Note));
        }
        return rows;
    }

    /// <summary>Same person: links the outside identity, or asks for the two register records to be merged (second-person check). Not the same: remembered.</summary>
    public async Task<IReadOnlyList<string>> DecideAsync(Guid candidateId, bool same, string? note, string user, CancellationToken ct = default)
    {
        var c = await db.Candidates.SingleOrDefaultAsync(x => x.Id == candidateId, ct);
        if (c is null || c.Status != CandidateStatus.Open) return ["That possible match has already been dealt with."];
        var now = clock.GetUtcNow();
        if (c.IdentityId is Guid iid)
        {
            var x = await db.Identities.SingleAsync(i => i.Id == iid, ct);
            if (same)
            {
                (x.PatientId, x.State, x.Score, x.LinkedAt, x.LinkedBy) = (c.PatientId, LinkState.Linked, c.Score, now, user);
                foreach (var o in await db.Candidates.Where(o => o.IdentityId == iid && o.Status == CandidateStatus.Open && o.Id != c.Id).ToListAsync(ct))
                    (o.Status, o.DecidedAt, o.DecidedBy, o.Note) = (CandidateStatus.NotSame, now, user, "Linked to another patient");
                (c.Status, c.DecidedAt, c.DecidedBy, c.Note) = (CandidateStatus.Linked, now, user, Cut(note?.Trim(), 500));
            }
            else
            {
                (c.Status, c.DecidedAt, c.DecidedBy, c.Note) = (CandidateStatus.NotSame, now, user, Cut(note?.Trim(), 500));
                if (!await db.Candidates.AnyAsync(o => o.IdentityId == iid && o.Status == CandidateStatus.Open && o.Id != c.Id, ct)) x.State = LinkState.Unlinked;
            }
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(user, same ? "EmpiLink" : "EmpiNotSame", "EmpiIdentity", iid.ToString(), c.PatientId.ToString(), reason: $"score {c.Score}; {note}", ct: ct);
            return [];
        }
        if (same)
        {
            if (string.IsNullOrWhiteSpace(note) || note.Trim().Length < 5) return ["Give the reason (how you confirmed they are the same person)."];
            var a = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(p => p.Id == c.PatientId, ct);
            var b = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(p => p.Id == c.OtherPatientId, ct);
            if (a is null || b is null) return ["One of the records no longer exists."];
            var (survivor, dup) = string.CompareOrdinal(a.Mrn, b.Mrn) <= 0 ? (a, b) : (b, a);
            var (m, errors) = await identity.RequestMergeAsync(new MergeRequest(survivor.Id, dup.Id, $"EMPI duplicate check (score {c.Score}): {note.Trim()}"), user, ct);
            if (m is null) return errors;
            (c.Status, c.DecidedAt, c.DecidedBy, c.Note) = (CandidateStatus.MergeRequested, now, user, Cut(note.Trim(), 500));
        }
        else (c.Status, c.DecidedAt, c.DecidedBy, c.Note) = (CandidateStatus.NotSame, now, user, Cut(note?.Trim(), 500));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, same ? "EmpiMergeRequested" : "EmpiNotSame", "Patient", c.PatientId.ToString(), c.PatientId.ToString(), reason: $"with {c.OtherPatientId}; score {c.Score}; {note}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> LinkAsync(Guid identityId, Guid patientId, string user, CancellationToken ct = default)
    {
        var x = await db.Identities.SingleOrDefaultAsync(i => i.Id == identityId, ct);
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(q => q.Id == patientId && q.MergedIntoId == null, ct);
        if (x is null) return ["That identity no longer exists."];
        if (p is null) return ["Choose the patient."];
        var m = Matcher.Score(new Person(x.FamilyName, x.GivenNames, x.DateOfBirth, x.Sex, x.HealthId, x.Postcode, x.Phone), Matcher.From(p));
        if (m.Reasons.Any(r => r.StartsWith("health number different", StringComparison.Ordinal))) return ["The health numbers are different – check with the national index before linking."];
        var now = clock.GetUtcNow();
        (x.PatientId, x.State, x.Score, x.LinkedAt, x.LinkedBy) = (p.Id, LinkState.Linked, m.Score, now, user);
        foreach (var o in await db.Candidates.Where(o => o.IdentityId == identityId && o.Status == CandidateStatus.Open).ToListAsync(ct))
            (o.Status, o.DecidedAt, o.DecidedBy, o.Note) = (o.PatientId == p.Id ? CandidateStatus.Linked : CandidateStatus.NotSame, now, user, "Linked by hand");
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EmpiLink", "EmpiIdentity", identityId.ToString(), patientId.ToString(), reason: $"by hand; score {m.Score}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> UnlinkAsync(Guid identityId, string? reason, string user, CancellationToken ct = default)
    {
        var x = await db.Identities.SingleOrDefaultAsync(i => i.Id == identityId, ct);
        if (x is null) return ["That identity no longer exists."];
        if (x.PatientId is null) return ["It is not linked."];
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return ["Say why the link is wrong."];
        var was = x.PatientId;
        db.Candidates.Add(new EmpiCandidate { IdentityId = x.Id, PatientId = was.Value, Score = x.Score ?? 0, Reasons = "Unlinked by hand", Status = CandidateStatus.NotSame, FoundAt = clock.GetUtcNow(), DecidedAt = clock.GetUtcNow(), DecidedBy = user, Note = Cut(reason.Trim(), 500) });
        (x.PatientId, x.State, x.LinkedAt, x.LinkedBy) = (null, LinkState.Unlinked, null, null);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EmpiUnlink", "EmpiIdentity", identityId.ToString(), was.ToString(), reason: reason.Trim(), ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ duplicates in the register
    /// <summary>Compares register records that share a birth date or a health number; pairs at or above the review score go to the review list
    /// (once – a pair decided before is not raised again).</summary>
    public async Task<int> ScanAsync(string user, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var all = await patients.Patients.AsNoTracking().Where(p => p.MergedIntoId == null).ToListAsync(ct);
        var known = (await db.Candidates.AsNoTracking().Where(c => c.OtherPatientId != null).Select(c => new { c.PatientId, c.OtherPatientId }).ToListAsync(ct))
            .Select(c => Pair(c.PatientId, c.OtherPatientId!.Value)).ToHashSet();
        var pending = (await patients.Merges.AsNoTracking().Where(m => m.Status == ChangeStatus.Pending).Select(m => new { m.SurvivorId, m.DuplicateId }).ToListAsync(ct))
            .Select(m => Pair(m.SurvivorId, m.DuplicateId)).ToHashSet();
        var blocks = all.GroupBy(p => p.DateOfBirth).Where(g => g.Count() > 1).Select(g => g.ToList())
            .Concat(all.Where(p => (p.Nhi ?? p.NationalId) is not null).GroupBy(p => p.Nhi ?? p.NationalId).Where(g => g.Count() > 1).Select(g => g.ToList()));
        var found = 0;
        var now = clock.GetUtcNow();
        foreach (var block in blocks)
            for (var i = 0; i < block.Count; i++)
                for (var j = i + 1; j < block.Count; j++)
                {
                    var (a, b) = (block[i], block[j]);
                    if (a.IsTestPatient != b.IsTestPatient) continue;
                    var key = Pair(a.Id, b.Id);
                    if (known.Contains(key) || pending.Contains(key)) continue;
                    var m = Matcher.Score(Matcher.From(a), Matcher.From(b));
                    if (m.Score < s.ReviewScore) continue;
                    db.Candidates.Add(new EmpiCandidate { PatientId = a.Id, OtherPatientId = b.Id, Score = m.Score, Reasons = Cut(m.Text, 500)!, FoundAt = now });
                    known.Add(key);
                    found++;
                }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EmpiScan", "Patient", "register", reason: $"{all.Count} records; {found} possible duplicate pair(s)", ct: ct);
        return found;
    }

    // ------------------------------------------------------------------ look-ups and lists
    public async Task<IReadOnlyList<IdentityRow>> IdentitiesAsync(string view, string? search, Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Identities.AsNoTracking().AsQueryable();
        q = view switch
        {
            "unlinked" => q.Where(i => i.State == LinkState.Unlinked),
            "review" => q.Where(i => i.State == LinkState.Review),
            "linked" => q.Where(i => i.State == LinkState.Linked || i.State == LinkState.AutoLinked),
            _ => q,
        };
        if (patientId is Guid pid) q = q.Where(i => i.PatientId == pid);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var t = search.Trim();
            q = q.Where(i => i.LocalId == t || i.FamilyName.StartsWith(t) || i.HealthId == t);
        }
        var list = await q.OrderByDescending(i => i.ReceivedAt).Take(300).ToListAsync(ct);
        var sources = await db.Sources.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var ids = list.Where(i => i.PatientId != null).Select(i => i.PatientId!.Value).Distinct().ToList();
        var pats = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        return [.. list.Select(i =>
        {
            var p = i.PatientId is Guid g && pats.TryGetValue(g, out var x) ? x : null;
            var s = sources[i.SourceId];
            return new IdentityRow(i.Id, s.Code, s.Name, i.LocalId, View(i), i.State.ToString(), i.Score, i.PatientId, p is null ? null : Name(p), p?.Mrn, i.ReceivedAt, i.LinkedAt, i.LinkedBy);
        })];
    }

    /// <summary>Cross-reference (PIX-style): from a system's number, or from a BrightPAS patient, to every number the patient has.</summary>
    public async Task<Xref?> XrefAsync(string? sourceCode, string? localId, Guid? patientId, CancellationToken ct = default)
    {
        var pid = patientId;
        if (pid is null && !string.IsNullOrWhiteSpace(sourceCode) && !string.IsNullOrWhiteSpace(localId))
        {
            var code = sourceCode.Trim().ToUpperInvariant();
            var local = localId.Trim();
            var src = await db.Sources.AsNoTracking().SingleOrDefaultAsync(s => s.Code == code, ct);
            if (src is null) return null;
            pid = await db.Identities.AsNoTracking().Where(i => i.SourceId == src.Id && i.LocalId == local).Select(i => i.PatientId).SingleOrDefaultAsync(ct);
        }
        if (pid is null) return null;
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == pid, ct);
        while (p?.MergedIntoId is Guid into) p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == into, ct);
        if (p is null) return null;
        var sources = await db.Sources.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var idents = await db.Identities.AsNoTracking().Where(i => i.PatientId == p.Id).OrderBy(i => i.LocalId).ToListAsync(ct);
        return new Xref(p.Id, p.Mrn, p.Nhi, p.NationalId, Name(p), [.. idents.Select(i => new XrefRow(sources[i.SourceId].Code, sources[i.SourceId].Name, sources[i.SourceId].Authority, i.LocalId, i.State.ToString()))]);
    }

    public async Task<EmpiStats> StatsAsync(CancellationToken ct = default)
    {
        var idents = await db.Identities.AsNoTracking().Select(i => new { i.SourceId, i.State }).ToListAsync(ct);
        var cands = await db.Candidates.AsNoTracking().Select(c => new { c.Status, Dup = c.OtherPatientId != null }).ToListAsync(ct);
        var sources = await SourcesAsync(ct);
        static bool L(LinkState s) => s is LinkState.Linked or LinkState.AutoLinked;
        return new EmpiStats(idents.Count, idents.Count(i => L(i.State)), idents.Count(i => i.State == LinkState.Review), idents.Count(i => i.State == LinkState.Unlinked),
            cands.Count(c => c.Status == CandidateStatus.Open), cands.Count(c => c.Dup && c.Status == CandidateStatus.Open), cands.Count(c => c.Status == CandidateStatus.MergeRequested),
            cands.Count(c => c.Status == CandidateStatus.NotSame),
            [.. sources.Select(s => new SourceStats(s.Code, s.Name, idents.Count(i => i.SourceId == s.Id), idents.Count(i => i.SourceId == s.Id && L(i.State)),
                idents.Count(i => i.SourceId == s.Id && i.State == LinkState.Review), idents.Count(i => i.SourceId == s.Id && i.State == LinkState.Unlinked)))]);
    }

    public Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) => MergeAsync(db, survivorId, duplicateId, ct);

    /// <summary>Moves identities and possible matches to the surviving record. Static so the merge participant needs only the database
    /// (EmpiService depends on IdentityService, which depends on the merge participants).</summary>
    public static async Task<int> MergeAsync(EmpiDbContext db, Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Identities.Where(i => i.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(i => i.PatientId, survivorId), ct)
        + await db.Candidates.Where(c => c.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(c => c.PatientId, survivorId), ct)
        + await db.Candidates.Where(c => c.OtherPatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(c => c.OtherPatientId, survivorId), ct);

    // ------------------------------------------------------------------ helpers
    private static (Guid, Guid) Pair(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);
    private static string Name(Patient p) => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}";
    private static PersonView View(Patient p) => new(p.Id, p.Mrn, Name(p), p.DateOfBirth, p.Sex switch { BirthSex.Female => "F", BirthSex.Male => "M", _ => "U" }, p.Nhi ?? p.NationalId, p.Postcode, p.MobilePhone ?? p.HomePhone);
    private static PersonView View(EmpiIdentity i) => new(null, null, $"{i.FamilyName.ToUpperInvariant()}, {i.GivenNames}", i.DateOfBirth, i.Sex, i.HealthId, i.Postcode, i.Phone);
    private static string? Cut(string? s, int max) => string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s;
}
