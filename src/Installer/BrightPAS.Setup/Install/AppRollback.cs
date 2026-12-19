using System.Diagnostics;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.85.0 (ADR 0102): every upgrade keeps the program files it replaces in "&lt;install folder&gt;.previous", so a bad upgrade can be
/// rolled back in a minute with "Setup.exe rollback". Only the program goes back: the database keeps the newer tables (upgrades only add
/// tables and columns, which older versions ignore). If the upgrade must be undone in the database too, restore the backup taken before it.
/// </summary>
public static class AppRollback
{
    public static string PreviousOf(string installDir) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(installDir)) + ".previous";

    public static string? VersionIn(string folder)
    {
        var dll = Path.Combine(folder, "BrightPAS.Web.dll");
        return File.Exists(dll) ? FileVersionInfo.GetVersionInfo(dll).FileVersion : null;
    }

    /// <summary>Copies the current program (if there is one) to the .previous folder, replacing an older copy. Returns its version.</summary>
    public static string? SavePrevious(string installDir, IInstallLog log)
    {
        if (!File.Exists(Path.Combine(installDir, "BrightPAS.Web.dll"))) return null;
        var previous = PreviousOf(installDir);
        if (Directory.Exists(previous)) Directory.Delete(previous, recursive: true);
        var n = Copy(installDir, previous);
        File.Delete(Path.Combine(previous, "app_offline.htm"));
        var version = VersionIn(previous);
        log.Info($"Kept the current program ({version ?? "unknown version"}, {n} files) in {previous} for a roll-back.");
        return version;
    }

    /// <summary>Puts the kept program back. The caller stops the site first and starts it afterwards.</summary>
    public static StepResult Restore(string installDir, IInstallLog log)
    {
        var previous = PreviousOf(installDir);
        var version = VersionIn(previous);
        if (version is null) return StepResult.Fail($"There is no earlier version to go back to ({previous} not found). Restore from the release folder instead: run the older Setup.exe.");
        var now = VersionIn(installDir);
        foreach (var f in Directory.EnumerateFiles(installDir, "*", SearchOption.AllDirectories))
            if (!string.Equals(Path.GetFileName(f), "app_offline.htm", StringComparison.OrdinalIgnoreCase)) { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); }
        var n = Copy(previous, installDir);
        log.Info($"Put back {n} files of version {version} (was {now ?? "unknown"}).");
        return StepResult.Done($"Rolled back from {now ?? "the new version"} to {version}. The database keeps the newer tables; older versions ignore them.");
    }

    private static int Copy(string from, string to)
    {
        var n = 0;
        Directory.CreateDirectory(to);
        foreach (var dir in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, dir)));
        foreach (var f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            File.Copy(f, Path.Combine(to, Path.GetRelativePath(from, f)), overwrite: true);
            n++;
        }
        return n;
    }
}
