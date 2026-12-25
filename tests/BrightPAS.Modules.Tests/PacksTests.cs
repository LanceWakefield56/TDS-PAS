using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Packs;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.72.0 Surgical and clinic packs: the scoring sums, answer checks, packs turned off, and records kept.</summary>
public sealed class PacksTests
{
    [Fact]
    public void Pack_sums_and_bands()
    {
        Assert.Equal("severe arthritis", PackCatalogue.OxfordBand(19));
        Assert.Equal("moderate to severe arthritis", PackCatalogue.OxfordBand(20));
        Assert.Equal("mild to moderate arthritis", PackCatalogue.OxfordBand(39));
        Assert.Equal("satisfactory joint function", PackCatalogue.OxfordBand(40));
        Assert.Equal(["normal", "mild", "moderate", "severe"], new[] { 7, 8, 50, 51 }.Select(PackCatalogue.SnotBand));
        Assert.Equal(0.94m, PackCatalogue.Abpi(134, 142));
        Assert.Equal(0.63m, PackCatalogue.Abpi(90, 142));
        Assert.Equal("normal", PackCatalogue.AbpiBand(0.94m));
        Assert.StartsWith("moderate", PackCatalogue.AbpiBand(0.63m), StringComparison.Ordinal);
        Assert.StartsWith("severe", PackCatalogue.AbpiBand(0.45m), StringComparison.Ordinal);
        Assert.StartsWith("non-compressible", PackCatalogue.AbpiBand(1.4m), StringComparison.Ordinal);
        Assert.Equal(180m, PackCatalogue.PaedsDose("Paracetamol", 12));
        Assert.Equal(1000m, PackCatalogue.PaedsDose("Paracetamol", 80));
        Assert.Equal(120m, PackCatalogue.PaedsDose("Ibuprofen", 12));
        Assert.Equal(400m, PackCatalogue.PaedsDose("Ibuprofen", 50));
        Assert.Equal([16, 26], PackCatalogue.Teeth("16, 26 16", "Decayed").Teeth);
        Assert.NotNull(PackCatalogue.Teeth("19", "Decayed").Error);
        Assert.NotNull(PackCatalogue.Teeth("51", "Decayed").Error); // baby tooth numbers are not in the permanent chart
        Assert.Equal(12, PackCatalogue.Packs.Count);
        Assert.All(PackCatalogue.Packs.SelectMany(p => p.Forms).SelectMany(f => f.Fields).Where(f => f.Type == "select"), f => Assert.NotEmpty(f.Options!));
    }

    [Fact]
    public async Task Pack_forms_are_checked_scored_and_kept()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var pid = (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Packtest", "Ana", new DateOnly(1950, 5, 6), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
        var svc = sp.GetRequiredService<PackService>();

        var (bbps, e1) = await svc.SaveAsync(new(pid, "endoscopy", "Bbps", new() { ["right"] = "1", ["transverse"] = "2", ["left"] = "2", ["caecum"] = "true", ["withdrawal"] = "5" }, null), "dr");
        Assert.Empty(e1);
        Assert.Equal(5m, bbps!.Score);
        Assert.Contains("not adequate", bbps.Warnings, StringComparison.Ordinal);
        Assert.Contains("Withdrawal time under 6 minutes", bbps.Warnings, StringComparison.Ordinal);

        var ipss = Enumerable.Range(1, 7).ToDictionary(i => $"q{i}", _ => "3", StringComparer.Ordinal);
        Assert.Contains("Give: Quality of life with symptoms as they are.", (await svc.SaveAsync(new(pid, "urology", "Ipss", ipss, null), "dr")).Errors);
        ipss["qol"] = "4";
        var (ip, _) = await svc.SaveAsync(new(pid, "urology", "Ipss", ipss, null), "dr");
        Assert.Equal(21m, ip!.Score);
        Assert.StartsWith("IPSS 21 – severe", ip.Result, StringComparison.Ordinal);
        Assert.Contains("Choose Right colon from the list.", (await svc.SaveAsync(new(pid, "endoscopy", "Bbps", new() { ["right"] = "7", ["transverse"] = "2", ["left"] = "2" }, null), "dr")).Errors);
        Assert.Contains("Pain now (0–10) is 0 to 10.", (await svc.SaveAsync(new(pid, "physio", "PhysioReview", new() { ["pain"] = "12" }, null), "dr")).Errors);

        var (eye, _) = await svc.SaveAsync(new(pid, "eye", "EyeCheck", new() { ["vaRight"] = "6/18", ["vaLeft"] = "6/24", ["iopRight"] = "32", ["iopLeft"] = "19" }, null), "dr");
        Assert.Contains("below the driving standard", eye!.Warnings, StringComparison.Ordinal);
        Assert.Contains("very high", eye.Warnings, StringComparison.Ordinal);

        Assert.Contains("A tooth can only be in one list: 16.", (await svc.SaveAsync(new(pid, "dental", "ToothChart", new() { ["decayed"] = "16", ["filled"] = "16" }, null), "dr")).Errors);
        var (dm, _) = await svc.SaveAsync(new(pid, "dental", "ToothChart", new() { ["decayed"] = "16,26", ["missing"] = "36" }, null), "dr");
        Assert.Equal(3m, dm!.Score);

        var (adult, _) = await svc.SaveAsync(new(pid, "paeds", "PaedsDose", new() { ["weight"] = "70", ["medicine"] = "Paracetamol" }, null), "dr");
        Assert.Contains("adult dosing", adult!.Warnings, StringComparison.Ordinal);
        var baby = (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Packbaby", "Mia", NzTime.Today(h.Clock).AddMonths(-2), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
        var (ib, _) = await svc.SaveAsync(new(baby, "paeds", "PaedsDose", new() { ["weight"] = "5.2", ["medicine"] = "Ibuprofen" }, null), "dr");
        Assert.Equal(52m, ib!.Score);
        Assert.Contains("under 3 months", ib.Warnings, StringComparison.Ordinal);

        Assert.Contains("Say why a pregnancy test isn't needed.", (await svc.SaveAsync(new(pid, "gynae", "PregnancyCheck", new() { ["test"] = "NotNeeded" }, null), "dr")).Errors);
        Assert.Empty(await svc.SetAsync("gynae", false, "admin"));
        Assert.False((await svc.CatalogueAsync()).Single(p => p.Code == "gynae").IsOn);
        Assert.Contains("The Gynaecology pack is turned off.", (await svc.SaveAsync(new(pid, "gynae", "PregnancyCheck", new() { ["test"] = "Negative" }, null), "dr")).Errors);
        Assert.Contains("Pack not found.", await svc.SetAsync("nope", true, "admin"));

        Assert.Equal(5, (await svc.ForPatientAsync(pid, null)).Count);
        Assert.Single(await svc.ForPatientAsync(pid, "urology"));
        Assert.Single(await svc.RecentAsync("dental", 14));
    }
}
