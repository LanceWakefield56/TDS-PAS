using System.Security.Cryptography;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.79.0 (ADR 0096): SQL Server on an uncommon, private port. Moves the local SQL Server instance off 1433 to a
/// fixed port picked at random (or chosen), forces encrypted connections, switches SQL Browser off (so the port is
/// not advertised), blocks the well-known SQL ports in Windows Firewall and allows the new port only from the
/// BrightPAS app server(s). SQL Server is restarted. Never used on a SQL Server on another machine.
/// </summary>
public static class SqlPrivatePort
{
    /// <summary>Ports never picked: SQL defaults, common services and anything scanners try first.</summary>
    private static readonly HashSet<int> Avoid = [1433, 1434, 2383, 3306, 3389, 4022, 5000, 5432, 5985, 5986, 8080, 8443, 11113, 27017, 44300];

    /// <summary>Uncommon range: above the registered "popular" ports, below Windows' dynamic range (49152+).</summary>
    public const int Low = 20000, High = 49151;

    public static int PickPort()
    {
        while (true)
        {
            var p = RandomNumberGenerator.GetInt32(Low, High + 1);
            if (!Avoid.Contains(p) && p % 1000 != 0 && p % 1111 != 0) return p;
        }
    }

    /// <summary>Checks a chosen port: in range, not a well-known one.</summary>
    public static string? Problem(int port) =>
        port is < Low or > High ? $"Choose a port between {Low} and {High}."
        : Avoid.Contains(port) ? $"Port {port} is well known – choose another."
        : null;

    /// <summary>Instance name from the server name (localhost\SQLEXPRESS → SQLEXPRESS; localhost → MSSQLSERVER).</summary>
    public static string Instance(string? sqlServer) => InstallSqlServerStep.InstanceName(sqlServer);

    /// <summary>The server name with the new port (keeps the host and drops any instance name: a fixed port needs no SQL Browser).</summary>
    public static string WithPort(string? sqlServer, int port)
    {
        var host = InstallOptions.SplitHost(sqlServer).Host.Split('\\')[0].Trim();
        return $"{(host.Length == 0 ? "localhost" : host)},{port}";
    }

    /// <summary>The PowerShell that moves SQL Server to a private port, forces encryption and opens the firewall to the app servers only.</summary>
    public static string Script(string instance, int port, IReadOnlyList<string> appServers)
    {
        var allow = appServers.Count == 0 ? "" : string.Join(",", appServers.Select(a => "'" + a.Replace("'", "''", StringComparison.Ordinal) + "'"));
        return """
            $ErrorActionPreference = 'Stop'
            $instance = '__INSTANCE__'
            $port = __PORT__
            $id = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL').$instance
            if (-not $id) { throw "SQL Server instance $instance not found on this server." }
            $net = "HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\$id\MSSQLServer\SuperSocketNetLib"
            Set-ItemProperty -Path "$net\Tcp" -Name Enabled -Value 1
            Set-ItemProperty -Path "$net\Tcp\IPAll" -Name TcpPort -Value "$port"
            Set-ItemProperty -Path "$net\Tcp\IPAll" -Name TcpDynamicPorts -Value ''
            Set-ItemProperty -Path $net -Name ForceEncryption -Value 1
            "SQL Server listens on TCP $port only, encrypted connections forced."
            $browser = Get-Service -Name SQLBrowser -ErrorAction SilentlyContinue
            if ($browser) { Stop-Service SQLBrowser -Force -ErrorAction SilentlyContinue; Set-Service SQLBrowser -StartupType Disabled; 'SQL Browser stopped and disabled (the port is not advertised).' }
            foreach ($n in @('BrightPAS SQL Server (from app servers)','BrightPAS SQL Server private port','BrightPAS block default SQL ports')) {
                Get-NetFirewallRule -DisplayName $n -ErrorAction SilentlyContinue | Remove-NetFirewallRule
            }
            New-NetFirewallRule -DisplayName 'BrightPAS block default SQL ports' -Direction Inbound -Protocol TCP -LocalPort 1433,1434 -Action Block | Out-Null
            New-NetFirewallRule -DisplayName 'BrightPAS block default SQL ports' -Direction Inbound -Protocol UDP -LocalPort 1434 -Action Block | Out-Null
            $allow = @(__ALLOW__)
            if ($allow.Count -gt 0) {
                New-NetFirewallRule -DisplayName 'BrightPAS SQL Server private port' -Direction Inbound -Protocol TCP -LocalPort $port -RemoteAddress $allow -Action Allow -Profile Domain,Private | Out-Null
                "Firewall: TCP $port open to $($allow -join ', ') only; 1433 and 1434 blocked."
            } else { "Firewall: no outside access to SQL Server (BrightPAS runs on this server); 1433 and 1434 blocked." }
            $svc = if ($instance -eq 'MSSQLSERVER') { 'MSSQLSERVER' } else { "MSSQL`$$instance" }
            Restart-Service -Name $svc -Force
            Start-Sleep -Seconds 5
            "SQL Server restarted."
            """
            .Replace("__INSTANCE__", instance.Replace("'", "", StringComparison.Ordinal), StringComparison.Ordinal)
            .Replace("__PORT__", port.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("__ALLOW__", allow, StringComparison.Ordinal);
    }

    /// <summary>Points the website's saved connection string at the new port (appsettings.Production.json). Returns false when there is none.</summary>
    public static bool UpdateWebSettings(string installDir, int port)
    {
        var file = Path.Combine(installDir, "appsettings.Production.json");
        if (!File.Exists(file)) return false;
        var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file));
        var cs = root?["ConnectionStrings"]?["Pas"]?.GetValue<string>();
        if (root is null || cs is null) return false;
        var b = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(cs);
        b.DataSource = WithPort(b.DataSource, port);
        b.Encrypt = Microsoft.Data.SqlClient.SqlConnectionEncryptOption.Mandatory;
        root["ConnectionStrings"]!["Pas"] = b.ConnectionString;
        File.WriteAllText(file, root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        return true;
    }
}

/// <summary>Install step: after SQL Server is ready, move it to a private port when asked (or when Setup installed SQL Server Express itself).</summary>
public sealed class SqlPrivatePortStep(IReadOnlyList<string>? appServers = null) : IInstallStep
{
    public string Name => "Move SQL Server to a private port";
    public string Description => "SQL Server on an uncommon port with encryption forced, SQL Browser off and the default SQL ports blocked.";

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (!c.Probe.IsWindows) return StepResult.Skip("Not running on Windows.");
        if ((c.Options.SqlPrivatePort ?? (c.InstalledSqlExpress ? 0 : null)) is not { } wanted) return StepResult.Skip("Kept SQL Server's current port (run Setup › 16 to move it later).");
        if (!c.Options.IsLocalSqlServer()) return StepResult.Skip("SQL Server is on another server – run Setup there (role: SQL server) to move its port.");
        var (_, current) = InstallOptions.SplitHost(c.Options.SqlServer);
        if (wanted == 0 && current != 1433) return StepResult.Already($"SQL Server already uses private port {current}.");
        if (appServers is { Count: > 0 } && appServers.Any(a => !System.Net.IPAddress.TryParse(a, out _))) return StepResult.Fail("App server addresses must be IP addresses.");
        var port = wanted == 0 ? SqlPrivatePort.PickPort() : wanted;
        if (SqlPrivatePort.Problem(port) is { } p) return StepResult.Fail(p);
        if (c.Options.WhatIf) return StepResult.Planned($"Would move SQL Server to port {port}, force encryption and switch SQL Browser off.");
        var r = await c.Processes.RunPowerShellAsync(SqlPrivatePort.Script(SqlPrivatePort.Instance(c.Options.SqlServer), port, appServers ?? []), ct);
        c.Log.Block("PowerShell output", r.Output);
        if (r.ExitCode != 0) return StepResult.Fail("SQL Server's port could not be changed – see the log. Nothing else was changed.");
        c.Options = c.Options with { SqlServer = SqlPrivatePort.WithPort(c.Options.SqlServer, port) };
        return StepResult.Done($"SQL Server now listens on private port {port} only (encrypted). Write the port in the site's records.");
    }
}
