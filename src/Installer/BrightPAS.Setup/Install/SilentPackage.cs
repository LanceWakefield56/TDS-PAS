namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.87.0 (ADR 0104): writes a folder that Microsoft Intune, Configuration Manager (SCCM) or any deployment tool can push:
/// install.cmd (silent install from a saved answer file), uninstall.cmd (removes the website, keeps the database, keys and backups),
/// detect.ps1 (says whether this version is installed) and README.txt. Setup.exe and the web package are copied in when found.
/// Exit codes: 0 done, 2 failed (details in the log), 3 unexpected error; 3010 is never used (no reboot needed by the web install).
/// </summary>
public static class SilentPackage
{
    public static StepResult Write(string outFolder, string answersFile, string version, WebDeployOptions web, string setupFolder, IInstallLog log)
    {
        if (!File.Exists(answersFile)) return StepResult.Fail($"Answer file not found: {answersFile}. Make one first: Setup.exe install --save-answers answers.json --what-if");
        Directory.CreateDirectory(outFolder);
        File.Copy(answersFile, Path.Combine(outFolder, "answers.json"), overwrite: true);
        var copied = new List<string>();
        foreach (var f in Directory.EnumerateFiles(setupFolder).Where(f => Path.GetFileName(f) is var n
                     && (n.StartsWith("BrightPAS-Setup", StringComparison.OrdinalIgnoreCase) || n.StartsWith("BrightPAS-Web", StringComparison.OrdinalIgnoreCase))
                     && (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))))
        {
            File.Copy(f, Path.Combine(outFolder, Path.GetFileName(f)), overwrite: true);
            copied.Add(Path.GetFileName(f));
        }
        var setupExe = copied.FirstOrDefault(n => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && n.StartsWith("BrightPAS-Setup", StringComparison.OrdinalIgnoreCase)) ?? $"BrightPAS-Setup-{version}.exe";
        File.WriteAllText(Path.Combine(outFolder, "install.cmd"), InstallCmd(setupExe));
        File.WriteAllText(Path.Combine(outFolder, "uninstall.cmd"), UninstallCmd(web));
        File.WriteAllText(Path.Combine(outFolder, "detect.ps1"), DetectPs1(version, web));
        File.WriteAllText(Path.Combine(outFolder, "README.txt"), Readme(version, setupExe));
        log.Info($"Silent install package written to {outFolder} ({string.Join(", ", copied.Append("install.cmd").Append("uninstall.cmd").Append("detect.ps1"))}).");
        return copied.Count == 0
            ? StepResult.Done($"Package written to {outFolder}. Copy Setup.exe and the web package (.zip) into it before uploading to Intune/SCCM.")
            : StepResult.Done($"Package written to {outFolder}, ready for Intune or Configuration Manager.");
    }

    // The SQL password (if a SQL login is used) comes from the deployment tool's environment, never from the package.
    public static string InstallCmd(string setupExe) => $"""
        @echo off
        rem BrightPAS silent install / upgrade. Run as administrator (Intune: System context).
        rem SQL login password, if used: set BRIGHTPAS_SQL_PASSWORD in the deployment tool, never in this file.
        cd /d "%~dp0"
        "%~dp0{setupExe}" install --answers "%~dp0answers.json" --quiet
        exit /b %ERRORLEVEL%
        """.Replace("\n", "\r\n", StringComparison.Ordinal);

    public static string UninstallCmd(WebDeployOptions w) => $$"""
        @echo off
        rem Removes the BrightPAS website from this server. The DATABASE, encryption keys and backups are NOT removed.
        powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Import-Module WebAdministration; if (Test-Path 'IIS:\Sites\{{w.SiteName}}') { Remove-Website -Name '{{w.SiteName}}' }; if (Test-Path 'IIS:\AppPools\{{w.AppPoolName}}') { Remove-WebAppPool -Name '{{w.AppPoolName}}' }; if (Test-Path '{{w.InstallDir}}') { Remove-Item -Recurse -Force '{{w.InstallDir}}' }; exit 0"
        exit /b %ERRORLEVEL%
        """.Replace("\n", "\r\n", StringComparison.Ordinal);

    public static string DetectPs1(string version, WebDeployOptions w) => $$"""
        # BrightPAS detection rule: prints a line and exits 0 when version {{version}} (or later) is installed; prints nothing otherwise.
        $dll = Join-Path '{{w.InstallDir}}' 'BrightPAS.Web.dll'
        if (-not (Test-Path $dll)) { exit 0 }
        $v = [version](Get-Item $dll).VersionInfo.ProductVersion.Split('+')[0]
        if ($v -ge [version]'{{version}}') { Write-Output "BrightPAS $v installed"; exit 0 }
        exit 0
        """.Replace("\n", "\r\n", StringComparison.Ordinal);

    public static string Readme(string version, string setupExe) => $"""
        BrightPAS {version} – silent install package
        =============================================
        install.cmd    Installs or upgrades silently with answers.json ({setupExe} install --answers answers.json --quiet).
        uninstall.cmd  Removes the website only. The database, keys and backups stay.
        detect.ps1     Detection rule for Intune / Configuration Manager (script detection).

        Exit codes: 0 = done, 2 = a step failed (see C:\ProgramData\BrightPAS\logs), 3 = unexpected error.

        Intune (Win32 app): wrap this folder with the Microsoft Win32 Content Prep Tool (IntuneWinAppUtil.exe -c . -s install.cmd),
        install command "install.cmd", uninstall command "uninstall.cmd", install behaviour System, detection rule = detect.ps1.
        Configuration Manager: Application, Script Installer, same commands, detection method = detect.ps1.
        A SQL login password, if used, goes in BRIGHTPAS_SQL_PASSWORD – never in answers.json.
        """.Replace("\n", "\r\n", StringComparison.Ordinal);
}
