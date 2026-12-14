using System.Security.Cryptography;

namespace BrightPAS.Licensing;

/// <summary>
/// 0.78.0 (ADR 0095): the list of every program file in a BrightPAS release with its SHA-256, signed with the vendor key at build time
/// (file integrity.sig next to the program). BrightPAS checks its own files against it at start-up and on System health, so a planted,
/// patched or swapped file (a back door, a "cracked" licence check, ransomware dropping code) shows up straight away.
/// Files that each server changes on purpose (settings, web.config, logs, keys) are not in the list.
/// </summary>
public sealed record IntegrityManifest(string Version, DateTimeOffset Created, Dictionary<string, string> Files)
{
    public const string FileName = "integrity.sig";

    public static bool Covered(string relative)
    {
        var r = relative.Replace('\\', '/');
        var name = Path.GetFileName(r);
        if (name.Equals(FileName, StringComparison.OrdinalIgnoreCase) || name.Equals("web.config", StringComparison.OrdinalIgnoreCase)) return false;
        if (name.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return false;
        if (r.StartsWith("logs/", StringComparison.OrdinalIgnoreCase) || r.StartsWith("App_Data/", StringComparison.OrdinalIgnoreCase) || r.StartsWith("keys/", StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    public static IntegrityManifest Build(string folder, string version, DateTimeOffset now)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var rel = Path.GetRelativePath(folder, f).Replace('\\', '/');
            if (!Covered(rel)) continue;
            using var s = File.OpenRead(f);
            files[rel] = Convert.ToHexString(SHA256.HashData(s));
        }
        return new IntegrityManifest(version, now, files);
    }

    /// <summary>Compares the folder with the manifest: changed or missing files, and new program files (.dll, .exe, .js) that were never shipped.</summary>
    public IReadOnlyList<string> Check(string folder)
    {
        var problems = new List<string>();
        foreach (var (rel, hash) in Files)
        {
            var path = Path.Combine(folder, rel);
            if (!File.Exists(path)) { problems.Add($"missing: {rel}"); continue; }
            using var s = File.OpenRead(path);
            if (!string.Equals(Convert.ToHexString(SHA256.HashData(s)), hash, StringComparison.Ordinal)) problems.Add($"changed: {rel}");
        }
        foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(folder, f).Replace('\\', '/');
            if (Covered(rel) && !Files.ContainsKey(rel) && (rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || rel.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || rel.EndsWith(".js", StringComparison.OrdinalIgnoreCase)))
                problems.Add($"added: {rel}");
        }
        return problems;
    }
}
