using System.Text;
using Microsoft.Data.SqlClient;
using BrightPAS.Setup.Install;

namespace BrightPAS.Setup.Tests;

/// <summary>0.78.0 (ADR 0095): the Galactica Vault – sealed, write-once capsules the live system cannot open, tamper-evident, restorable without a database.</summary>
public class GalacticaVaultTests
{
    [SqlServerFact]
    public async Task Vault_capsules_are_sealed_tamper_evident_and_restore_without_a_database()
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        var db = "BrightPASVault_" + Guid.NewGuid().ToString("N")[..8];
        var o = new InstallOptions { SqlServer = src.DataSource.Replace(',', ':'), Database = db, IntegratedSecurity = false, SqlUser = src.UserID, SqlPassword = src.Password, TrustServerCertificate = true };
        var folder = Path.Combine(Path.GetTempPath(), "gv-" + Guid.NewGuid().ToString("N")[..8]);
        await using (var c = new SqlConnection(o.ConnectionString("master"))) { await c.OpenAsync(); await new SqlCommand($"CREATE DATABASE [{db}]", c).ExecuteNonQueryAsync(); }
        try
        {
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                await new SqlCommand("""
                    EXEC('CREATE SCHEMA core'); EXEC('CREATE SCHEMA patients'); EXEC('CREATE SCHEMA [identity]'); EXEC('CREATE SCHEMA billing');
                    CREATE TABLE core.Settings ([Key] nvarchar(200) PRIMARY KEY, [Value] nvarchar(max) NULL, UpdatedAt datetimeoffset NOT NULL, UpdatedBy nvarchar(100) NOT NULL);
                    CREATE TABLE patients.Patients (Id uniqueidentifier PRIMARY KEY, FamilyName nvarchar(100), GivenNames nvarchar(100), Nhi nvarchar(10), DateOfBirth date, Photo varbinary(max));
                    INSERT patients.Patients VALUES (NEWID(), N'Thrace', N'Kara', N'ZZZ0016', '1980-02-29', 0x01), (NEWID(), N'Adama', N'William', N'ZZZ0024', '1950-01-01', NULL);
                    CREATE TABLE billing.Invoices (Id int PRIMARY KEY, Total decimal(12,2), Note nvarchar(200)); INSERT billing.Invoices VALUES (1, 1234.50, N'=cmd|calc'), (2, 99.95, N'Paid, thank you');
                    CREATE TABLE [identity].AspNetUsers (Id int PRIMARY KEY, UserName nvarchar(50), PasswordHash nvarchar(200), SecurityStamp nvarchar(200)); INSERT [identity].AspNetUsers VALUES (1, N'nurse', N'AQAAAAIAAYagSECRETHASH', N'STAMP');
                    CREATE TABLE core.KeyEscrow (Id int PRIMARY KEY, Blob nvarchar(max)); INSERT core.KeyEscrow VALUES (1, N'MASTERKEY');
                    """, c).ExecuteNonQueryAsync();
            }
            var (pub, priv) = GalacticaVault.CreateKeys("correct horse battery staple vault");
            Assert.Contains("ENCRYPTED PRIVATE KEY", priv, StringComparison.Ordinal);
            var vault = new GalacticaVault(o, new InstallLog(null, false, console: false), TimeProvider.System);
            Assert.Equal(StepOutcome.Done, (await vault.WriteCapsuleAsync(folder, pub)).Outcome);
            await Task.Delay(1100); // capsule names are per second
            Assert.Equal(StepOutcome.Done, (await vault.WriteCapsuleAsync(folder, pub)).Outcome);
            var capsules = Directory.GetFiles(folder, "GV-*.gvault").Order(StringComparer.Ordinal).ToArray();
            Assert.Equal(2, capsules.Length);
            Assert.True(File.GetAttributes(capsules[0]).HasFlag(FileAttributes.ReadOnly));

            // Sealed: no patient name, NHI, amount or secret readable in the file; secrets and keys never even go in.
            var raw = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(capsules[0]));
            foreach (var leak in new[] { "Thrace", "Kara", "ZZZ0016", "1234.5", "SECRETHASH", "MASTERKEY" }) Assert.DoesNotContain(leak, raw, StringComparison.Ordinal);
            var (ok, problems, count) = GalacticaVault.Verify(folder);
            Assert.True(ok, string.Join("; ", problems));
            Assert.Equal(2, count);

            // Opened with the private key on another machine: plain files, no database needed.
            var outDir = Path.Combine(folder, "restored");
            Assert.Equal(StepOutcome.Failed, (await GalacticaVault.RestoreAsync(capsules[1], priv, "wrong passphrase entirely", outDir)).Outcome);
            var restored = await GalacticaVault.RestoreAsync(capsules[1], priv, "correct horse battery staple vault", outDir);
            Assert.Equal(StepOutcome.Done, restored.Outcome);
            var patients = await File.ReadAllTextAsync(Path.Combine(outDir, "patients.Patients.csv"));
            Assert.Contains("Thrace", patients, StringComparison.Ordinal);
            Assert.Contains("ZZZ0024", patients, StringComparison.Ordinal);
            Assert.DoesNotContain("Photo", patients, StringComparison.Ordinal);
            Assert.Contains("\"'=cmd|calc\"", await File.ReadAllTextAsync(Path.Combine(outDir, "billing.Invoices.csv")), StringComparison.Ordinal); // no spreadsheet formula
            var users = await File.ReadAllTextAsync(Path.Combine(outDir, "identity.AspNetUsers.csv"));
            Assert.DoesNotContain("SECRETHASH", users, StringComparison.Ordinal);
            Assert.False(File.Exists(Path.Combine(outDir, "core.KeyEscrow.csv")));
            Assert.True(File.Exists(Path.Combine(outDir, "index.html")));

            // Decryption attack: one byte changed inside the sealed data – the capsule refuses to open rather than give wrong data.
            var bent = Path.Combine(Path.GetTempPath(), "gv-bent-" + Guid.NewGuid().ToString("N")[..8] + ".gvault");
            var bentBytes = await File.ReadAllBytesAsync(capsules[1]);
            bentBytes[^40] ^= 0x01;
            await File.WriteAllBytesAsync(bent, bentBytes);
            try { Assert.Equal(StepOutcome.Failed, (await GalacticaVault.RestoreAsync(bent, priv, "correct horse battery staple vault", Path.Combine(folder, "bent"))).Outcome); }
            finally { File.Delete(bent); }
            // Brute force: the private key's passphrase is stretched (PBKDF2, 600,000 rounds), so guessing is slow.
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var guess in new[] { "password", "Galactica", "vault" })
                Assert.Equal(StepOutcome.Failed, (await GalacticaVault.RestoreAsync(capsules[1], priv, guess, Path.Combine(folder, "g"))).Outcome);
            Assert.True(sw.ElapsedMilliseconds > 150, $"Three passphrase guesses took only {sw.ElapsedMilliseconds} ms.");
            // A different vault key cannot open it.
            var (_, otherPriv) = GalacticaVault.CreateKeys("another vault passphrase here");
            Assert.Equal(StepOutcome.Failed, (await GalacticaVault.RestoreAsync(capsules[1], otherPriv, "another vault passphrase here", Path.Combine(folder, "x"))).Outcome);

            // Ransomware attack: a capsule encrypted in place, one deleted, a fake one dropped in – all caught without any key.
            File.SetAttributes(capsules[0], FileAttributes.Normal);
            var bytes = await File.ReadAllBytesAsync(capsules[0]);
            bytes[^10] ^= 0xFF;
            await File.WriteAllBytesAsync(capsules[0], bytes);
            File.SetAttributes(capsules[1], FileAttributes.Normal);
            File.Delete(capsules[1]);
            await File.WriteAllTextAsync(Path.Combine(folder, "GV-20990101T000000Z.gvault"), "pay us");
            (ok, problems, _) = GalacticaVault.Verify(folder);
            Assert.False(ok);
            Assert.Contains(problems, p => p.Contains("changed since it was sealed", StringComparison.Ordinal));
            Assert.Contains(problems, p => p.Contains("missing", StringComparison.Ordinal));
            Assert.Contains(problems, p => p.Contains("not in the chain", StringComparison.Ordinal));

            // The live system only knows that it worked – not where the vault is.
            await using var s = new SqlConnection(o.ConnectionString());
            await s.OpenAsync();
            Assert.Equal("ok", await new SqlCommand("SELECT [Value] FROM core.Settings WHERE [Key] = 'vault.lastResult'", s).ExecuteScalarAsync());
            Assert.Equal(0, await new SqlCommand($"SELECT COUNT(*) FROM core.Settings WHERE [Value] LIKE N'%{folder.Replace("'", "''", StringComparison.Ordinal)}%'", s).ExecuteScalarAsync());
        }
        finally
        {
            foreach (var f in Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories) : []) File.SetAttributes(f, FileAttributes.Normal);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            SqlConnection.ClearAllPools();
            await using var c = new SqlConnection(o.ConnectionString("master"));
            await c.OpenAsync();
            await new SqlCommand($"ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db}]", c).ExecuteNonQueryAsync();
        }
    }
}
