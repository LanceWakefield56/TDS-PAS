using System.Security.Cryptography;
using BrightPAS.Licensing;

namespace BrightPAS.Licensing.Tests;

/// <summary>0.78.0 (ADR 0095): the signed list of program files catches planted, patched and swapped files.</summary>
public class IntegrityManifestTests
{
    [Fact]
    public void Signed_file_list_catches_changed_missing_and_planted_files()
    {
        var dir = Path.Combine(Path.GetTempPath(), "integrity-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Combine(dir, "wwwroot", "assets"));
        File.WriteAllText(Path.Combine(dir, "BrightPAS.Web.dll"), "program");
        File.WriteAllText(Path.Combine(dir, "BrightPAS.Licensing.dll"), "licence check");
        File.WriteAllText(Path.Combine(dir, "wwwroot", "assets", "index.js"), "screens");
        File.WriteAllText(Path.Combine(dir, "appsettings.Production.json"), "{}");
        try
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var keys = new[] { new TrustedKey("test", key, true) };
            var signed = LicenceCodec.SignIntegrity(IntegrityManifest.Build(dir, "0.78.0", DateTimeOffset.UtcNow), key);
            var m = LicenceCodec.VerifyIntegrity(signed, keys).Value!;
            Assert.Equal(3, m.Files.Count); // settings are not in the list
            Assert.Empty(m.Check(dir));
            File.WriteAllText(Path.Combine(dir, "appsettings.Production.json"), "{\"changed\":true}");
            Assert.Empty(m.Check(dir)); // each server's own settings may change

            File.WriteAllText(Path.Combine(dir, "BrightPAS.Licensing.dll"), "cracked licence check");
            File.Delete(Path.Combine(dir, "wwwroot", "assets", "index.js"));
            File.WriteAllText(Path.Combine(dir, "backdoor.dll"), "evil");
            var p = m.Check(dir);
            Assert.Contains("changed: BrightPAS.Licensing.dll", p);
            Assert.Contains("missing: wwwroot/assets/index.js", p);
            Assert.Contains("added: backdoor.dll", p);

            // Re-writing the list to match the attacker's files breaks the signature.
            var forged = signed.Replace(signed.Split('\n')[2][..10], "AAAAAAAAAA", StringComparison.Ordinal);
            Assert.Null(LicenceCodec.VerifyIntegrity(forged, keys).Value);
            using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            Assert.Null(LicenceCodec.VerifyIntegrity(LicenceCodec.SignIntegrity(IntegrityManifest.Build(dir, "0.78.0", DateTimeOffset.UtcNow), other), keys).Value);
        }
        finally { Directory.Delete(dir, true); }
    }
}
