using System.Reflection;
using System.Text.RegularExpressions;

namespace BrightHMS.Setup.Install;

/// <summary>Embedded, idempotent schema scripts generated from the EF Core migrations (scripts/generate-db-scripts.sh).</summary>
public static partial class SqlScripts
{
    public static IReadOnlyList<(string Name, string Sql)> Embedded()
    {
        var asm = Assembly.GetExecutingAssembly();
        return asm.GetManifestResourceNames()
            .Where(n => n.StartsWith("Database.", StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.Ordinal))
            .OrderBy(n => n, StringComparer.Ordinal)
            .Select(n =>
            {
                using var s = asm.GetManifestResourceStream(n)!;
                using var r = new StreamReader(s);
                return (n["Database.".Length..], r.ReadToEnd());
            })
            .ToList();
    }

    /// <summary>Splits a script into batches on lines containing only GO (as sqlcmd does).</summary>
    public static IReadOnlyList<string> SplitBatches(string script) =>
        GoLine().Split(script.TrimStart('﻿'))
            .Select(b => b.Trim())
            .Where(b => b.Length > 0)
            .ToList();

    /// <summary>
    /// 0.42: schemas a reporting view or procedure needs that the database does not have (module not licensed). Only CREATE batches are
    /// checked; the foreign-key batches already skip absent tables themselves (maintenance.usp_EnsureForeignKey).
    /// </summary>
    public static IReadOnlyList<string> MissingSchemas(string batch, IReadOnlySet<string> present)
    {
        if (!CreateObject().IsMatch(batch)) return [];
        return [.. SchemaRef().Matches(batch).Select(m => m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(s => !present.Contains(s) && !s.Equals("sys", StringComparison.OrdinalIgnoreCase))];
    }

    [GeneratedRegex(@"^\s*CREATE\s+OR\s+ALTER\s+(VIEW|PROCEDURE|FUNCTION)\b", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex CreateObject();

    [GeneratedRegex(@"\[([A-Za-z_][A-Za-z0-9_]*)\]\s*\.\s*\[", RegexOptions.None)]
    private static partial Regex SchemaRef();

    [GeneratedRegex(@"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoLine();
}
