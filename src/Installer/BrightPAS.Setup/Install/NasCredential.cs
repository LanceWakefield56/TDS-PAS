using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.42 (ADR 0059): sites without Active Directory sign in to the NAS with a NAS user. The backup task runs as SYSTEM, so the user name
/// and password are kept encrypted for this computer only (Windows DPAPI, machine scope) in a file only SYSTEM and Administrators can
/// read. Before copying a backup the task connects to the share with them (WNetAddConnection2 – the password never appears on a command
/// line). With a domain, the NAS share instead grants the server's computer account, and nothing is stored.
/// </summary>
public static class NasCredential
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("BrightPAS NAS credential v1");

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BrightPAS", "Secrets", "nas-credential.bin");

    /// <summary>The network share user name and encrypted password as kept in the file.</summary>
    private sealed record Stored(string Share, string User, string Password);

    /// <summary>The share part of a path (\\nas\BrightPAS\copies → \\nas\BrightPAS).</summary>
    public static string? ShareOf(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith(@"\\", StringComparison.Ordinal)) return null;
        var parts = path[2..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? $@"\\{parts[0]}\{parts[1]}" : null;
    }

    [SupportedOSPlatform("windows")]
    public static void Save(string share, string user, string password, string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var plain = JsonSerializer.SerializeToUtf8Bytes(new Stored(share, user, password));
        try { File.WriteAllBytes(path, ProtectedData.Protect(plain, Entropy, DataProtectionScope.LocalMachine)); }
        finally { CryptographicOperations.ZeroMemory(plain); }
        LockDown(path);
    }

    [SupportedOSPlatform("windows")]
    private static void LockDown(string path)
    {
        var acl = new System.Security.AccessControl.FileSecurity();
        acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var sid in new[] { System.Security.Principal.WellKnownSidType.LocalSystemSid, System.Security.Principal.WellKnownSidType.BuiltinAdministratorsSid })
            acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier(sid, null),
                System.Security.AccessControl.FileSystemRights.FullControl, System.Security.AccessControl.AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(acl);
    }

    /// <summary>Connects to the stored share if the copy folder is on it. Returns null when connected (or nothing is stored), else the reason.</summary>
    [SupportedOSPlatform("windows")]
    public static string? Connect(string copyFolder, string? path = null)
    {
        path ??= DefaultPath;
        var share = ShareOf(copyFolder);
        if (share is null || !File.Exists(path)) return null;
        byte[] plain;
        try { plain = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.LocalMachine); }
        catch (CryptographicException) { return "the stored NAS sign-in could not be opened (it was saved on another computer?) – run Setup → backups again"; }
        Stored s;
        try { s = JsonSerializer.Deserialize<Stored>(plain)!; }
        finally { CryptographicOperations.ZeroMemory(plain); }
        if (!string.Equals(s.Share, share, StringComparison.OrdinalIgnoreCase)) return null;
        var res = new NetResource { Type = 1 /* disk */, RemoteName = s.Share };
        var code = WNetAddConnection2(ref res, s.Password, s.User, 0);
        return code switch
        {
            0 or 1219 /* already connected with these or other credentials */ or 85 => null,
            86 => $"the NAS refused the password for {s.User} (error 86)",
            1326 => $"the NAS refused the sign-in for {s.User} (error 1326)",
            53 or 67 => $"the NAS share {s.Share} was not found (error {code})",
            _ => $"could not connect to {s.Share} (Windows error {code})",
        };
    }

    /// <summary>The structure Windows needs to connect to a network share.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NetResource
    {
        public int Scope;
        public int Type;
        public int DisplayType;
        public int Usage;
        public string? LocalName;
        public string? RemoteName;
        public string? Comment;
        public string? Provider;
    }

    [DllImport("mpr.dll", CharSet = CharSet.Unicode, EntryPoint = "WNetAddConnection2W")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WNetAddConnection2(ref NetResource netResource, string? password, string? username, int flags);
}
