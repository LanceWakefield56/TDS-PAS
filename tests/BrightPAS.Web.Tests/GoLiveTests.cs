using System.Net;
using System.Net.Http.Json;
using System.Xml.Linq;
using BrightPAS.Shared;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Web.Tests;

/// <summary>0.41.0 (ADR 0058): key recovery and the System health page.</summary>
public class KeyEscrowFormatTests
{
    [Fact]
    public void Sealed_keys_open_only_with_the_right_recovery_file_and_passphrase()
    {
        var (pub, priv, fp) = KeyEscrow.NewRecoveryKey("seven blue horses on a hill");
        var sealedCopy = KeyEscrow.Seal(pub, "<keyRing><key id=\"1\"/></keyRing>", 1, DateTimeOffset.UtcNow);
        Assert.DoesNotContain("keyRing", sealedCopy, StringComparison.Ordinal);
        Assert.Equal(fp, KeyEscrow.Read(sealedCopy).Fingerprint);
        Assert.Equal("<keyRing><key id=\"1\"/></keyRing>", KeyEscrow.Open(sealedCopy, priv, "seven blue horses on a hill"));
        Assert.Throws<System.Security.Cryptography.CryptographicException>(() => KeyEscrow.Open(sealedCopy, priv, "wrong passphrase entirely"));
        var (_, otherPriv, _) = KeyEscrow.NewRecoveryKey("another long passphrase here");
        Assert.Throws<System.Security.Cryptography.CryptographicException>(() => KeyEscrow.Open(sealedCopy, otherPriv, "another long passphrase here"));
        Assert.Throws<ArgumentException>(() => KeyEscrow.NewRecoveryKey("short"));
        Assert.StartsWith("-----BEGIN ENCRYPTED PRIVATE KEY-----", priv, StringComparison.Ordinal);
    }
}

public class SystemHealthTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<BrightPAS.Identity.PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new BrightPAS.Identity.PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, role);
            }
        }
        var c = factory.NewClient();
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var done = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", done.GetProperty("next").GetString());
        return c;
    }

    [SqlServerFact]
    public async Task Recovered_keys_open_what_the_server_encrypted()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dp = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("test.recovery");
        var secret = dp.Protect("referral letter for ZZZ0016");
        var svc = scope.ServiceProvider.GetRequiredService<KeyRecoveryService>();
        var (pem, fp) = await svc.SetUpAsync("correct horse battery staple", "admin");
        await svc.SealIfChangedAsync();
        var row = await svc.CurrentAsync();
        Assert.Equal(fp, row!.Fingerprint);
        Assert.NotNull(row.Sealed);
        Assert.True(row.KeyCount >= 1);

        // A replacement server: write the recovered keys into an empty folder and read the old secret with them.
        var xml = KeyEscrow.Open(row.Sealed!, pem, "correct horse battery staple");
        var folder = Directory.CreateTempSubdirectory("bhms-keys-");
        foreach (var key in XElement.Parse(xml).Elements("key"))
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, $"key-{(string)key.Attribute("id")!}.xml"), key.ToString());
        var replacement = DataProtectionProvider.Create(folder, b => b.SetApplicationName("BrightPAS"));
        var app = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataProtectionOptions>>().Value.ApplicationDiscriminator;
        var restored = (app == "BrightPAS" ? replacement : DataProtectionProvider.Create(folder, b => b.SetApplicationName(app!))).CreateProtector("test.recovery");
        Assert.Equal("referral letter for ZZZ0016", restored.Unprotect(secret));
        folder.Delete(recursive: true);

        // Unchanged key ring: nothing new written.
        Assert.False(await svc.SealIfChangedAsync());
    }

    [SqlServerFact]
    public async Task Health_page_flags_missing_backups_and_only_administrators_see_it()
    {
        using var admin = await SignInAsync("health.admin", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        var r = await admin.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/admin/health");
        var items = r.GetProperty("items").EnumerateArray().ToList();
        var backup = items.Single(i => i.GetProperty("name").GetString() == "Nightly backup");
        Assert.Equal("fail", backup.GetProperty("level").GetString()); // never backed up in the test database
        Assert.Contains("Setup", backup.GetProperty("fix").GetString(), StringComparison.Ordinal);
        Assert.Contains(items, i => i.GetProperty("name").GetString() == "Key recovery");
        Assert.Equal("fail", r.GetProperty("worst").GetString());

        var bad = await admin.PostAsJsonAsync("/api/admin/health/key-recovery", new { passphrase = "too short", confirm = "too short" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var mismatch = await admin.PostAsJsonAsync("/api/admin/health/key-recovery", new { passphrase = "a long enough passphrase", confirm = "something else entirely" });
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);

        using var nurse = await SignInAsync("health.nurse", BrightPAS.Identity.DefaultRoles.Nurse);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/admin/health")).StatusCode);
    }
}
