using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Interop;

/// <summary>Request body for POST /api/terminology/systems.</summary>
public sealed record SystemInput(Guid? Id, string Code, string Name, string? Uri, string? Version, bool IsDemo);
/// <summary>Returned by TerminologyService.SearchAsync and TerminologyService.ExpandAsync.</summary>
public sealed record ConceptRow(string System, string Code, string Display, string? Parent, bool Active);
/// <summary>Returned by TerminologyService.LookupAsync.</summary>
public sealed record LookupResult(ConceptRow Concept, IReadOnlyList<ConceptRow> Ancestors, IReadOnlyList<ConceptRow> Children, IReadOnlyList<string> ValueSets);
/// <summary>Returned by TerminologyService.ValidateAsync.</summary>
public sealed record ValidateResult(bool Valid, string Message, string? Display);
/// <summary>Returned by TerminologyService.TranslateAsync.</summary>
public sealed record Translation(string System, string Code, string? Display, MapRelationship Relationship);
/// <summary>Returned by TerminologyService.ImportConceptsAsync.</summary>
public sealed record ImportResult(int Added, int Updated, IReadOnlyList<string> Errors);
/// <summary>Request body for POST /api/terminology/valuesets.</summary>
public sealed record ValueSetInput(Guid? Id, string Name, string? Purpose, IReadOnlyList<string> Members);
/// <summary>Request body for POST /api/terminology/maps.</summary>
public sealed record MapInput(string FromSystem, string FromCode, string ToSystem, string ToCode, MapRelationship Relationship);

/// <summary>
/// Terminology service (0.75.0, ADR 0092). Code systems hold concepts with a parent code; value sets list allowed codes; maps translate
/// between systems. Licensed releases (SNOMED CT, ICD-10-AM, LOINC…) are loaded by each customer from files: BrightPAS ships no licensed content.
/// </summary>
public sealed class TerminologyService(TermDbContext db, TimeProvider clock)
{
    public const int MaxImportLines = 200_000;

    public async Task<IReadOnlyList<(CodeSystem System, int Concepts)>> SystemsAsync(CancellationToken ct = default)
    {
        var systems = await db.Systems.AsNoTracking().OrderBy(s => s.Code).ToListAsync(ct);
        var counts = await db.Concepts.AsNoTracking().GroupBy(c => c.SystemId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        return [.. systems.Select(s => (s, counts.FirstOrDefault(c => c.Key == s.Id)?.N ?? 0))];
    }

    private async Task<CodeSystem?> SystemAsync(string code, CancellationToken ct)
    {
        var c = (code ?? "").Trim().ToUpperInvariant();
        return await db.Systems.AsNoTracking().SingleOrDefaultAsync(s => s.Code == c, ct);
    }

    public async Task<(CodeSystem? System, IReadOnlyList<string> Errors)> SaveSystemAsync(SystemInput r, string user, CancellationToken ct = default)
    {
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var e = new List<string>();
        if (code.Length is 0 or > 20 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) e.Add("The short code is 1 to 20 letters, digits, - or _ (e.g. SNOMED).");
        if (string.IsNullOrWhiteSpace(r.Name)) e.Add("Give the name.");
        if (await db.Systems.AnyAsync(s => s.Code == code && s.Id != r.Id, ct)) e.Add($"There is already a code system {code}.");
        if (e.Count > 0) return (null, e);
        var s = r.Id is { } id ? await db.Systems.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && s is null) return (null, ["Code system not found."]);
        if (s is null) db.Systems.Add(s = new CodeSystem());
        s.Code = code; s.Name = r.Name.Trim(); s.Uri = string.IsNullOrWhiteSpace(r.Uri) ? null : r.Uri.Trim(); s.Version = string.IsNullOrWhiteSpace(r.Version) ? null : r.Version.Trim();
        s.IsDemo = r.IsDemo; s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return (s, []);
    }

    /// <summary>Loads concepts from text: one per line, <c>code,display,parent,active</c> (parent and active optional; a header line starting "code" is skipped). Existing codes are updated.</summary>
    public async Task<ImportResult> ImportConceptsAsync(string systemCode, string text, string user, CancellationToken ct = default)
    {
        var sys = await SystemAsync(systemCode, ct);
        if (sys is null) return new(0, 0, ["Code system not found."]);
        var errors = new List<string>();
        var rows = new Dictionary<string, (string Display, string? Parent, bool Active)>(StringComparer.Ordinal);
        var lines = (text ?? "").Split('\n');
        if (lines.Length > MaxImportLines) return new(0, 0, [$"At most {MaxImportLines:N0} lines per file; split the file."]);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (line.Trim().Length == 0 || (i == 0 && line.StartsWith("code", StringComparison.OrdinalIgnoreCase))) continue;
            var f = Csv.Split(line);
            var code = f.ElementAtOrDefault(0)?.Trim() ?? "";
            var display = f.ElementAtOrDefault(1)?.Trim() ?? "";
            if (code.Length is 0 or > 40) { errors.Add($"Line {i + 1}: the code is 1 to 40 characters."); continue; }
            if (display.Length is 0 or > 300) { errors.Add($"Line {i + 1}: the display is 1 to 300 characters."); continue; }
            var parent = f.ElementAtOrDefault(2)?.Trim() is { Length: > 0 } p ? p : null;
            if (parent is { Length: > 40 }) { errors.Add($"Line {i + 1}: the parent code is up to 40 characters."); continue; }
            var activeText = f.ElementAtOrDefault(3)?.Trim() ?? "";
            var active = activeText.Length == 0 || activeText is "1" || activeText.Equals("true", StringComparison.OrdinalIgnoreCase) || activeText.Equals("active", StringComparison.OrdinalIgnoreCase);
            rows[code] = (display, parent, active);
        }
        if (errors.Count > 20) return new(0, 0, [.. errors.Take(20), $"…and {errors.Count - 20} more. Nothing was loaded."]);
        if (errors.Count > 0) return new(0, 0, errors);
        int added = 0, updated = 0;
        foreach (var chunk in rows.Keys.Chunk(1000))
        {
            var existing = await db.Concepts.Where(c => c.SystemId == sys.Id && chunk.Contains(c.Code)).ToDictionaryAsync(c => c.Code, StringComparer.Ordinal, ct);
            foreach (var code in chunk)
            {
                var (display, parent, active) = rows[code];
                if (existing.TryGetValue(code, out var c)) { (c.Display, c.Parent, c.Active) = (display, parent, active); updated++; }
                else { db.Concepts.Add(new Concept { SystemId = sys.Id, Code = code, Display = display, Parent = parent, Active = active }); added++; }
            }
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
        var s = await db.Systems.SingleAsync(x => x.Id == sys.Id, ct);
        (s.UpdatedAt, s.UpdatedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        return new(added, updated, []);
    }

    public async Task<IReadOnlyList<ConceptRow>> SearchAsync(string? system, string text, int take = 50, CancellationToken ct = default)
    {
        var t = (text ?? "").Trim();
        if (t.Length < 2) return [];
        var q = from c in db.Concepts.AsNoTracking() join s in db.Systems.AsNoTracking() on c.SystemId equals s.Id select new { c, s.Code };
        if (!string.IsNullOrWhiteSpace(system)) { var sc = system.Trim().ToUpperInvariant(); q = q.Where(x => x.Code == sc); }
        var like = "%" + t.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal) + "%";
        var rows = await q.Where(x => x.c.Code == t || EF.Functions.Like(x.c.Display, like, "\\")).OrderBy(x => x.c.Code == t ? 0 : 1).ThenBy(x => !x.c.Active).ThenBy(x => x.c.Display.Length).Take(Math.Clamp(take, 1, 200)).ToListAsync(ct);
        return [.. rows.Select(x => new ConceptRow(x.Code, x.c.Code, x.c.Display, x.c.Parent, x.c.Active))];
    }

    public async Task<LookupResult?> LookupAsync(string system, string code, CancellationToken ct = default)
    {
        var sys = await SystemAsync(system, ct);
        if (sys is null) return null;
        var c = await db.Concepts.AsNoTracking().SingleOrDefaultAsync(x => x.SystemId == sys.Id && x.Code == code.Trim(), ct);
        if (c is null) return null;
        var ancestors = new List<ConceptRow>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { c.Code };
        var parent = c.Parent;
        while (parent is not null && seen.Add(parent) && ancestors.Count < 30)
        {
            var p = await db.Concepts.AsNoTracking().SingleOrDefaultAsync(x => x.SystemId == sys.Id && x.Code == parent, ct);
            if (p is null) break;
            ancestors.Add(new(sys.Code, p.Code, p.Display, p.Parent, p.Active));
            parent = p.Parent;
        }
        var children = await db.Concepts.AsNoTracking().Where(x => x.SystemId == sys.Id && x.Parent == c.Code).OrderBy(x => x.Display).Take(100).ToListAsync(ct);
        var sets = await (from m in db.Members.AsNoTracking() join v in db.ValueSets.AsNoTracking() on m.ValueSetId equals v.Id where m.SystemId == sys.Id && m.Code == c.Code select v.Name).ToListAsync(ct);
        return new(new(sys.Code, c.Code, c.Display, c.Parent, c.Active), ancestors, [.. children.Select(x => new ConceptRow(sys.Code, x.Code, x.Display, x.Parent, x.Active))], sets);
    }

    /// <summary>Checks a code: it must exist and be active in the system, and – when a value set is named – be in that value set (or under one of its codes).</summary>
    public async Task<ValidateResult> ValidateAsync(string system, string code, string? valueSet, CancellationToken ct = default)
    {
        var sys = await SystemAsync(system, ct);
        if (sys is null) return new(false, $"Unknown code system {system}.", null);
        var c = await db.Concepts.AsNoTracking().SingleOrDefaultAsync(x => x.SystemId == sys.Id && x.Code == (code ?? "").Trim(), ct);
        if (c is null) return new(false, $"{code} is not a {sys.Code} code.", null);
        if (!c.Active) return new(false, $"{code} is no longer active in {sys.Code}.", c.Display);
        if (string.IsNullOrWhiteSpace(valueSet)) return new(true, "Valid.", c.Display);
        var vs = await db.ValueSets.AsNoTracking().SingleOrDefaultAsync(v => v.Name == valueSet.Trim(), ct);
        if (vs is null) return new(false, $"Unknown value set {valueSet}.", c.Display);
        var members = await db.Members.AsNoTracking().Where(m => m.ValueSetId == vs.Id && m.SystemId == sys.Id).Select(m => m.Code).ToListAsync(ct);
        if (members.Contains(c.Code)) return new(true, "Valid.", c.Display);
        var look = await LookupAsync(sys.Code, c.Code, ct);
        return look!.Ancestors.Any(a => members.Contains(a.Code)) ? new(true, "Valid (under a code in the value set).", c.Display) : new(false, $"{code} is not in the value set {vs.Name}.", c.Display);
    }

    public async Task<IReadOnlyList<Translation>> TranslateAsync(string system, string code, string target, CancellationToken ct = default)
    {
        var a = await SystemAsync(system, ct);
        var b = await SystemAsync(target, ct);
        if (a is null || b is null) return [];
        var maps = await db.Maps.AsNoTracking().Where(m => m.FromSystemId == a.Id && m.FromCode == code.Trim() && m.ToSystemId == b.Id).ToListAsync(ct);
        var codes = maps.Select(m => m.ToCode).ToList();
        var names = await db.Concepts.AsNoTracking().Where(c => c.SystemId == b.Id && codes.Contains(c.Code)).ToDictionaryAsync(c => c.Code, c => c.Display, StringComparer.Ordinal, ct);
        return [.. maps.OrderBy(m => m.Relationship).Select(m => new Translation(b.Code, m.ToCode, names.GetValueOrDefault(m.ToCode), m.Relationship))];
    }

    public async Task<IReadOnlyList<string>> AddMapAsync(MapInput r, CancellationToken ct = default)
    {
        var a = await SystemAsync(r.FromSystem ?? "", ct);
        var b = await SystemAsync(r.ToSystem ?? "", ct);
        if (a is null || b is null) return ["Both code systems must exist."];
        if (a.Id == b.Id) return ["A map goes between two different code systems."];
        var src = (r.FromCode ?? "").Trim();
        var to = (r.ToCode ?? "").Trim();
        if (!await db.Concepts.AnyAsync(c => c.SystemId == a.Id && c.Code == src, ct)) return [$"{src} is not a {a.Code} code."];
        if (to.Length is 0 or > 40) return ["Give the target code."];
        if (!Enum.IsDefined(r.Relationship)) return ["Choose how the codes relate."];
        if (await db.Maps.AnyAsync(m => m.FromSystemId == a.Id && m.FromCode == src && m.ToSystemId == b.Id && m.ToCode == to, ct)) return ["That map is already there."];
        db.Maps.Add(new ConceptMap { FromSystemId = a.Id, FromCode = src, ToSystemId = b.Id, ToCode = to, Relationship = r.Relationship });
        await db.SaveChangesAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<(ValueSet Set, int Members)>> ValueSetsAsync(CancellationToken ct = default)
    {
        var sets = await db.ValueSets.AsNoTracking().OrderBy(v => v.Name).ToListAsync(ct);
        var counts = await db.Members.AsNoTracking().GroupBy(m => m.ValueSetId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        return [.. sets.Select(s => (s, counts.FirstOrDefault(c => c.Key == s.Id)?.N ?? 0))];
    }

    /// <summary>Saves a value set; members are written <c>SYSTEM|code</c>, one per entry. The member list replaces the old one.</summary>
    public async Task<(ValueSet? Set, IReadOnlyList<string> Errors)> SaveValueSetAsync(ValueSetInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var name = (r.Name ?? "").Trim();
        if (name.Length is 0 or > 100) e.Add("The name is 1 to 100 characters.");
        if (await db.ValueSets.AnyAsync(v => v.Name == name && v.Id != r.Id, ct)) e.Add($"There is already a value set called {name}.");
        var systems = await db.Systems.AsNoTracking().ToDictionaryAsync(s => s.Code, s => s.Id, StringComparer.Ordinal, ct);
        var members = new List<(Guid System, string Code)>();
        foreach (var m in r.Members ?? [])
        {
            var parts = m.Split('|', 2);
            if (parts.Length != 2 || !systems.TryGetValue(parts[0].Trim().ToUpperInvariant(), out var sid)) { e.Add($"\"{m}\": write it as SYSTEM|code with a known code system."); continue; }
            var code = parts[1].Trim();
            if (!await db.Concepts.AnyAsync(c => c.SystemId == sid && c.Code == code, ct)) { e.Add($"\"{m}\": no such code."); continue; }
            if (!members.Contains((sid, code))) members.Add((sid, code));
        }
        if (members.Count == 0 && e.Count == 0) e.Add("Add at least one code.");
        if (e.Count > 0) return (null, e);
        var v = r.Id is { } id ? await db.ValueSets.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && v is null) return (null, ["Value set not found."]);
        if (v is null) db.ValueSets.Add(v = new ValueSet());
        v.Name = name; v.Purpose = string.IsNullOrWhiteSpace(r.Purpose) ? null : r.Purpose.Trim(); v.UpdatedAt = clock.GetUtcNow(); v.UpdatedBy = user;
        db.Members.RemoveRange(await db.Members.Where(m => m.ValueSetId == v.Id).ToListAsync(ct));
        db.Members.AddRange(members.Select(m => new ValueSetMember { ValueSetId = v.Id, SystemId = m.System, Code = m.Code }));
        await db.SaveChangesAsync(ct);
        return (v, []);
    }

    public async Task<IReadOnlyList<ConceptRow>> ExpandAsync(string name, CancellationToken ct = default)
    {
        var v = await db.ValueSets.AsNoTracking().SingleOrDefaultAsync(x => x.Name == name, ct);
        if (v is null) return [];
        var rows = await (from m in db.Members.AsNoTracking()
                          join s in db.Systems.AsNoTracking() on m.SystemId equals s.Id
                          join c in db.Concepts.AsNoTracking() on new { m.SystemId, m.Code } equals new { c.SystemId, c.Code }
                          where m.ValueSetId == v.Id
                          select new ConceptRow(s.Code, c.Code, c.Display, c.Parent, c.Active)).ToListAsync(ct);
        return [.. rows.OrderBy(r => r.Display, StringComparer.Ordinal)];
    }
}

/// <summary>A small CSV splitter: commas, with double quotes around fields that hold commas ("" for a quote).</summary>
public static class Csv
{
    public static List<string> Split(string line)
    {
        var f = new List<string>();
        var sb = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else sb.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',') { f.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        f.Add(sb.ToString());
        return f;
    }
}
