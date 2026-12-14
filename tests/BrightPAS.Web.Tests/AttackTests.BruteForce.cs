using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using BrightPAS.Identity;
using BrightPAS.Web.Security;
using ICSharpCode.SharpZipLib.Zip;

namespace BrightPAS.Web.Tests;

/// <summary>0.79.0 (ADR 0096): heavier brute-force and decryption attacks.</summary>
public partial class AttackTests
{
    [SqlServerFact]
    public async Task Guessing_the_six_digit_code_locks_the_account()
    {
        await LicenceEverythingAsync();
        // Enrol a victim and keep the authenticator key (an attacker who has the password but not the phone).
        using (var setup = await SignInAsync("atk.codes", DefaultRoles.Nurse)) await setup.PostAsJsonAsync("/api/auth/logout", new { });
        using var c = Client("10.98.0.2");
        Assert.Equal("mfa", (await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "atk.codes", password = Pw })).Json()).GetProperty("next").GetString());
        var outcomes = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            var r = await c.PostAsJsonAsync("/api/auth/mfa", new { code = (100000 + (i * 7919)).ToString(System.Globalization.CultureInfo.InvariantCulture) });
            if (r.StatusCode == HttpStatusCode.Unauthorized) { outcomes.Add("signed out"); break; }
            outcomes.Add((await r.Json()).GetProperty("next").GetString()!);
        }
        Assert.DoesNotContain("done", outcomes);
        Assert.Contains(outcomes, o => o is "locked" or "signed out");
        // After the lock even the right password is refused, so the attacker cannot start again.
        using var again = Client("10.98.0.3");
        Assert.Equal("locked", (await (await again.PostAsJsonAsync("/api/auth/login", new { userName = "atk.codes", password = Pw })).Json()).GetProperty("next").GetString());
    }

    [SqlServerFact]
    public async Task Forged_and_altered_session_cookies_never_get_in()
    {
        await LicenceEverythingAsync();
        using var raw = factory.Server.CreateClient();
        raw.BaseAddress = new Uri("https://localhost");
        raw.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
        var tries = 0;
        foreach (var size in new[] { 16, 64, 256, 1024 })
            for (var i = 0; i < 50; i++, tries++)
            {
                var forged = Convert.ToBase64String(RandomNumberGenerator.GetBytes(size)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
                using var m = new HttpRequestMessage(HttpMethod.Get, i % 2 == 0 ? "/api/me" : "/api/patients?search=a");
                m.Headers.Add("Cookie", $"__Host-brightpas={forged}; __Host-brightpas-pending={forged}");
                var r = await raw.SendAsync(m);
                Assert.True(r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest, $"Forged cookie got {(int)r.StatusCode}");
            }
        Assert.Equal(200, tries);
    }

    [Fact]
    public void Protected_exports_cannot_be_opened_or_guessed()
    {
        var secret = "Patient Thrace, NHI ZZZ0016, owes $1234.50";
        var files = new[] { new SecureExportService.ExportFile("list.csv", System.Text.Encoding.UTF8.GetBytes(secret)) };
        const string password = "Kereru-Tui-2026!";
        var zip = SecureExportService.Zip(files, password);
        var text = System.Text.Encoding.Latin1.GetString(zip);
        Assert.DoesNotContain("Thrace", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ZZZ0016", text, StringComparison.Ordinal);
        using (var z = new ZipFile(new MemoryStream(zip)))
        {
            var entry = z.GetEntry("list.csv");
            Assert.True(entry.IsCrypted);
            Assert.Equal(256, entry.AESKeySize);
        }
        // A dictionary attack with common passwords opens nothing.
        foreach (var guess in new[] { "", "password", "Password1", "123456", "brightpas", "BrightPAS2026", "Summer2026!", "Kereru-Tui-2025!", "kereru-tui-2026!" })
        {
            using var z = new ZipFile(new MemoryStream(zip)) { Password = guess };
            Assert.ThrowsAny<Exception>(() => { using var s = z.GetInputStream(z.GetEntry("list.csv")); using var rd = new StreamReader(s); return rd.ReadToEnd(); });
        }
        using (var z = new ZipFile(new MemoryStream(zip)) { Password = password })
        {
            using var rd = new StreamReader(z.GetInputStream(z.GetEntry("list.csv")));
            Assert.Equal(secret, rd.ReadToEnd());
        }
        // Weak export passwords are refused before anything is written.
        foreach (var weak in new[] { "", "1234", "aaaaaaaaaaaaaaaa", "abababababababab", new string('x', 200) })
            Assert.NotNull(SecureExportService.PasswordProblem(weak, 12));
    }
}
