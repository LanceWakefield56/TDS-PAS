using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Empi;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.62.0 Master patient index: match scores, automatic linking (off by default), review, not-the-same remembered, linking by hand,
/// unlinking, identity files, duplicate scan into the merge request, cross-reference, figures and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class EmpiTests
{
    [Fact]
    public void Matcher_weighs_agreement_and_disagreement()
    {
        Assert.Equal("R163", Matcher.Soundex("Robert"));
        Assert.Equal(Matcher.Soundex("Rupert"), Matcher.Soundex("Robert"));
        Assert.Equal(Matcher.Soundex("Harpret"), Matcher.Soundex("Harpreet"));
        var a = new Person("Ngātai", "Aroha Mere", new DateOnly(1980, 5, 17), "F", "ZSC21TN", "7010", "021 555 1234");
        var exact = Matcher.Score(a, a with { FamilyName = "Ngatai", Phone = "+64 21 555 1234" });
        Assert.Equal(Matcher.Max, exact.Score);
        Assert.Contains("health number same +10", exact.Text, StringComparison.Ordinal);
        var noId = Matcher.Score(a with { HealthId = null }, a with { HealthId = null });
        Assert.Equal(16, noId.Score);
        Assert.Equal(-10 + 16, Matcher.Score(a, a with { HealthId = "ZZZ0016" }).Score);
        var swapped = Matcher.Score(a with { HealthId = null, Postcode = null, Phone = null, DateOfBirth = new DateOnly(1980, 5, 7) },
            new Person("Aroha", "Ngatai", new DateOnly(1980, 7, 5), "F", null, null, null));
        Assert.Equal(2 + 5 + 1, swapped.Score);
        Assert.Contains("family and given names swapped", swapped.Text, StringComparison.Ordinal);
        var other = Matcher.Score(a, new Person("Smith", "John", new DateOnly(1950, 1, 1), "M", null, null, null));
        Assert.Equal(-5 - 3 - 2 - 2, other.Score);
    }

    [Fact]
    public async Task Identities_link_review_and_duplicates_go_to_the_merge_check()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var q = await h.PatientAsync("Robinson", "Gary", nhi: null, dob: new DateOnly(1971, 3, 9));
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<EmpiService>();
        Assert.Equal(2, (await svc.SaveSourceAsync(new(null, "bad code!", "", null, true), "admin")).Errors.Count);
        var (lab, _) = await svc.SaveSourceAsync(new(null, "lab", "Community lab", "urn:demo:lab", true), "admin");
        Assert.Equal("LAB", lab!.Code);
        await svc.SaveSourceAsync(new(null, "NORTH", "North PAS", null, true), "admin");
        Assert.False((await svc.SettingsAsync()).AutoLink);
        Assert.Contains("at least 17", (await svc.SaveSettingsAsync(new(true, 12, 8), "admin")).Single());

        var dob = new DateOnly(1980, 5, 17);
        var r1 = await svc.ReceiveAsync(new("LAB", "L1", "Ngatai", "Aroha", dob, "female", "zsc21tn", null, null), "feed");
        Assert.Equal(("Review", (Guid?)null), (r1.State, r1.PatientId));
        Assert.Empty(await svc.SaveSettingsAsync(new(true, 18, 8), "admin"));
        var r2 = await svc.ReceiveAsync(new("NORTH", "N1", "Ngātai", "Aroha Mere", dob, "F", "ZSC21TN", null, null), "feed");
        Assert.Equal(("AutoLinked", p.Id), (r2.State, r2.PatientId));
        Assert.Contains("not set up", (await svc.ReceiveAsync(new("XX", "1", "A", "B", null, null, null, null, null), "feed")).Errors.Single());

        var open = await svc.CandidatesAsync(true);
        var c1 = open.Single();
        Assert.Equal(("identity", "Community lab", p.Id), (c1.Kind, c1.LeftSource, c1.Right.PatientId));
        Assert.Empty(await svc.DecideAsync(c1.Id, true, "Checked DOB with lab", "privacy"));
        Assert.Contains("already been dealt with", (await svc.DecideAsync(c1.Id, true, null, "privacy")).Single());
        var x = await svc.XrefAsync("lab", "L1", null);
        Assert.Equal((p.Id, 2), (x!.PatientId, x.Identities.Count));
        Assert.Contains(x.Identities, i => i.Authority == "urn:demo:lab");

        // Not the same person is remembered: receiving the identity again does not offer that patient again.
        var r3 = await svc.ReceiveAsync(new("LAB", "L2", "Robinson", "Garry", new DateOnly(1971, 3, 9), "F", null, null, null), "feed");
        Assert.Equal("Review", r3.State);
        var c3 = (await svc.CandidatesAsync(true)).Single();
        Assert.Empty(await svc.DecideAsync(c3.Id, false, "Different person – lab confirmed", "privacy"));
        Assert.Equal("Unlinked", (await svc.ReceiveAsync(new("LAB", "L2", "Robinson", "Garry", new DateOnly(1971, 3, 9), "F", null, null, null), "feed")).State);
        Assert.Empty(await svc.CandidatesAsync(true));

        // By hand: refused when the health numbers differ; unlink needs a reason.
        var r4 = await svc.ReceiveAsync(new("NORTH", "N2", "Somebody", "Else", new DateOnly(1999, 1, 1), "M", "ZZZ0016", null, null), "feed");
        Assert.Equal("Unlinked", r4.State);
        Assert.Contains("health numbers are different", (await svc.LinkAsync(r4.IdentityId!.Value, p.Id, "privacy")).Single());
        Assert.Empty(await svc.LinkAsync(r3.IdentityId!.Value, q.Id, "privacy"));
        Assert.Contains("Say why", (await svc.UnlinkAsync(r3.IdentityId!.Value, null, "privacy")).Single());
        Assert.Empty(await svc.UnlinkAsync(r3.IdentityId!.Value, "Wrong Gary – checked address", "privacy"));

        var imp = await svc.ImportAsync("system,number,family,given,dob,sex,health\nLAB,L9,Ngatai,Aroha Mere,1980-05-17,F,ZSC21TN\nLAB,L10,Nobody,Here,1940-01-01,M\nLAB,L11,X,Y,17/05/1980,F\nshort", "admin");
        Assert.Equal((1, 0, 1, 2), (imp.Linked, imp.Review, imp.Unlinked, imp.Problems.Count));

        // Duplicate scan: a second registration with a different spelling is found once and goes to the merge request.
        var dup = await h.PatientAsync("Robinson", "Garry", nhi: null, dob: new DateOnly(1971, 3, 9));
        Assert.Equal(1, await svc.ScanAsync("privacy"));
        Assert.Equal(0, await svc.ScanAsync("privacy"));
        var d = (await svc.CandidatesAsync(true)).Single(c => c.Kind == "duplicate");
        Assert.Contains("Give the reason", (await svc.DecideAsync(d.Id, true, null, "privacy")).Single());
        Assert.Empty(await svc.DecideAsync(d.Id, true, "Same mobile and address", "privacy"));
        var merges = await scope.ServiceProvider.GetRequiredService<IdentityService>().MergesAsync(true);
        Assert.Equal((q.Id, dup.Id), (merges.Single().SurvivorId, merges.Single().DuplicateId));
        Assert.Equal(0, await svc.ScanAsync("privacy"));

        var stats = await svc.StatsAsync();
        Assert.Equal((6, 3, 0, 3), (stats.Identities, stats.Linked, stats.Review, stats.Unlinked));
        Assert.Equal(1, stats.MergesRequested);
        Assert.Equal(3, stats.Sources.Single(s => s.Code == "LAB").Linked + stats.Sources.Single(s => s.Code == "NORTH").Linked);

        var other = await h.PatientAsync("Second", "Person", nhi: null);
        Assert.True(await svc.MergeAsync(other.Id, p.Id) >= 3);
        Assert.Equal(other.Id, (await svc.XrefAsync("NORTH", "N1", null))!.PatientId);
    }
}
