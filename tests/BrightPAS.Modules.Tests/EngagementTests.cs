using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Engagement;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.81.0 Patient engagement: e-signature, contact centre, family and carer access, medical certificates and record requests.
/// Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class EngagementTests
{
    private static readonly DateOnly Today = new(2026, 11, 9);
    private static readonly byte[] Pdf = "%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF"u8.ToArray();
    private static readonly string Png = Convert.ToBase64String([0x89, 0x50, 0x4E, 0x47, .. new byte[200]]);

    private static async Task<Guid> DocAsync(IServiceProvider sp, Guid patientId) =>
        (await sp.GetRequiredService<DocumentService>().AddAsync(new(patientId, null, DocumentCategory.Consent, "Agreement", "a.pdf", Convert.ToBase64String(Pdf), DocumentSource.Upload), "rec")).Document!.Id;

    [Fact]
    public async Task ESign_signs_in_person_and_by_link_refuses_changed_documents_and_locks_wrong_dates()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync(dob: new DateOnly(1980, 5, 1));
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var svc = sp.GetRequiredService<ESignService>();
        var doc = await DocAsync(sp, p.Id);

        var (_, _, bad) = await svc.CreateAsync(new(p.Id, doc, null, [new("Nurse", SignerRole.Witness, SignVia.Portal)]), "rec");
        Assert.Contains(bad, e => e.Contains("Only the patient or a guardian", StringComparison.Ordinal));

        var (r, links, errors) = await svc.CreateAsync(new(p.Id, doc, "Agreement", [new("Aroha", SignerRole.Patient, SignVia.Portal), new("Nurse Jo", SignerRole.Witness, SignVia.InPerson)]), "rec");
        Assert.Empty(errors);
        Assert.Equal("ES000001", r!.Number);
        var token = Assert.Single(links).Token;

        // Wrong date of birth five times locks the link.
        for (var i = 0; i < 4; i++) Assert.Contains("does not match", (await svc.OpenByTokenAsync(token, new DateOnly(1999, 1, 1), "1.2.3.4")).Error);
        Assert.Contains("does not match", (await svc.OpenByTokenAsync(token, new DateOnly(1999, 1, 1), "1.2.3.4")).Error);
        Assert.Contains("Too many attempts", (await svc.OpenByTokenAsync(token, p.DateOfBirth, "1.2.3.4")).Error);
        h.Clock.Advance(TimeSpan.FromMinutes(31));
        var (signer, req, err) = await svc.OpenByTokenAsync(token, p.DateOfBirth, "1.2.3.4");
        Assert.Null(err);
        Assert.Equal(r.Id, req!.Id);

        Assert.Contains("Tick", (await svc.SignAsync(signer!.Id, new("Aroha", Png, false), null, null)).Error);
        Assert.Contains("Draw", (await svc.SignAsync(signer.Id, new("Aroha", "aGVsbG8=", true), null, null)).Error);
        var first = await svc.SignAsync(signer.Id, new("Aroha Ngātai", Png, true), null, "1.2.3.4");
        Assert.Null(first.Error);
        Assert.False(first.Complete);
        Assert.Null((await svc.OpenByTokenAsync(token, p.DateOfBirth, null)).Signer); // link used up

        // The document changes before the witness signs: refused.
        var pdb = sp.GetRequiredService<PatientsDbContext>();
        await pdb.Documents.Where(d => d.Id == doc).ExecuteUpdateAsync(s => s.SetProperty(d => d.Sha256, "changed"));
        var witness = (await svc.SignersAsync(r.Id)).Single(s => s.Role == SignerRole.Witness);
        Assert.Contains("changed", (await svc.SignAsync(witness.Id, new("Jo", Png, true), "nurse", null)).Error);
    }

    [Fact]
    public async Task ContactCentre_logs_calls_limits_chats_and_refuses_links_in_campaigns()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<ContactCentreService>();
        var (call, e) = await svc.LogCallAsync(new(CallDirection.Inbound, p.Id, "Aroha", "021 555 0101", CallReason.Results, "Wants results", true, h.Clock.GetUtcNow().AddHours(1), "nurse", 120), "rec");
        Assert.Empty(e);
        Assert.Equal(CallStatus.CallBack, call!.Status);
        Assert.Contains("Say what happened", await svc.CloseCallAsync(call.Id, new(null), "nurse"));
        Assert.Null(await svc.CloseCallAsync(call.Id, new("Results explained"), "nurse"));

        for (var i = 0; i < 3; i++) Assert.Null((await svc.PatientWriteAsync(p.Id, "Patient", null, $"Q{i}", "Hello there")).Error);
        Assert.Contains("3 open conversations", (await svc.PatientWriteAsync(p.Id, "Patient", null, "Q4", "Hello")).Error);
        var t = (await svc.PatientChatsAsync(p.Id)).First();
        Assert.Null(await svc.StaffWriteAsync(t.Id, "Kia ora", "rec", "Reception"));
        Assert.Equal(ChatStatus.Open, (await svc.ChatAsync(t.Id))!.Status);

        var targets = new List<CampaignTargetRow> { new(p.Id, "Aroha", "+64215550101", null, false) };
        var (_, bad) = await svc.CreateCampaignAsync(new("Flu", CampaignChannel.Sms, "Book at https://evil.example now please", null, null, null), targets, "admin");
        Assert.Contains(bad, x => x.Contains("web links", StringComparison.Ordinal));
        var (c, ok) = await svc.CreateCampaignAsync(new("Flu", CampaignChannel.Sms, "Kia ora {name}, flu shots are here. Phone us.", "1 patient", null, null), targets, "admin");
        Assert.Empty(ok);
        string? sentText = null;
        var (sent, skipped, err) = await svc.SendCampaignAsync(c!.Id, (_, text) => { sentText = text; return Task.FromResult(true); }, _ => Task.FromResult("Aroha"), "admin");
        Assert.Null(err);
        Assert.Equal((1, 0), (sent, skipped));
        Assert.StartsWith("Kia ora Aroha,", sentText, StringComparison.Ordinal);
        Assert.Contains("already been sent", (await svc.SendCampaignAsync(c.Id, (_, _) => Task.FromResult(true), _ => Task.FromResult(""), "admin")).Error);
    }

    [Fact]
    public async Task Proxy_access_is_limited_in_time_and_by_age_and_checks_the_date_of_birth()
    {
        await using var h = new ModulesHost();
        var adult = await h.PatientAsync(dob: new DateOnly(1950, 3, 3));
        var child = await h.PatientAsync("Child", "Tama", "ZZZ9994", new DateOnly(2012, 2, 1)); // 16 on 1 Feb 2028
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<ProxyService>();
        ProxyEdit E(Guid id, ProxyAuthority a, DateOnly? until) => new(id, "Mere", "Daughter", "021 555 0123", null, a, "Signed form", [ProxyScopes.Appointments, "nonsense"], until);

        Assert.Contains((await svc.GrantAsync(E(adult.Id, ProxyAuthority.Parent, null), "rec")).Errors, x => x.Contains("16 or older", StringComparison.Ordinal));
        Assert.Contains((await svc.GrantAsync(E(adult.Id, ProxyAuthority.PatientConsent, Today.AddMonths(13)), "rec")).Errors, x => x.Contains("at most", StringComparison.Ordinal));
        var (cg, _, ce) = await svc.GrantAsync(E(child.Id, ProxyAuthority.Parent, null), "rec");
        Assert.Empty(ce);
        Assert.Equal(new DateOnly(2027, 11, 9), cg!.ExpiresOn); // 12 months, before the 16th birthday

        var (g, token, errors) = await svc.GrantAsync(E(adult.Id, ProxyAuthority.PatientConsent, null), "rec");
        Assert.Empty(errors);
        Assert.Equal(ProxyScopes.Appointments, g!.Scopes);
        Assert.True((await svc.OpenAsync(token!, new DateOnly(1950, 1, 1), null)).WrongDetails);
        Assert.NotNull((await svc.OpenAsync(token!, adult.DateOfBirth, null)).Grant);
        Assert.Null(await svc.RevokeAsync(g.Id, "Patient asked", "rec"));
        Assert.Null((await svc.OpenAsync(token!, adult.DateOfBirth, null)).Grant);
    }

    [Fact]
    public async Task MedCerts_need_a_registration_and_stay_within_limits()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<MedCertService>();
        CertEdit E(CertKind k, DateOnly from, DateOnly to, string? reg = "12345") => new(p.Id, k, from, to, "Surgery", false, null, null, "Dr Ben Hall", reg, true);
        Assert.Contains((await svc.IssueAsync(E(CertKind.UnfitForWork, Today, Today.AddDays(3), null), "dr")).Errors, x => x.Contains("registration", StringComparison.Ordinal));
        Assert.Contains((await svc.IssueAsync(E(CertKind.UnfitForWork, Today.AddDays(-20), Today), "dr")).Errors, x => x.Contains("14 days", StringComparison.Ordinal));
        Assert.Contains((await svc.IssueAsync(E(CertKind.UnfitForWork, Today, Today.AddDays(100)), "dr")).Errors, x => x.Contains("3 months", StringComparison.Ordinal));
        Assert.Contains((await svc.IssueAsync(E(CertKind.LightDuties, Today, Today.AddDays(7)), "dr")).Errors, x => x.Contains("light duties", StringComparison.Ordinal));
        var (c, e) = await svc.IssueAsync(E(CertKind.UnfitForWork, Today, Today.AddDays(5)), "dr");
        Assert.Empty(e);
        Assert.Equal("MC000001", c!.Number);
        Assert.Single(await svc.PortalAsync(p.Id));
        Assert.Null(await svc.VoidAsync(c.Id, "Wrong dates", "dr"));
        Assert.Empty(await svc.PortalAsync(p.Id));
    }

    [Fact]
    public async Task RecordRequests_need_a_second_person_a_paid_fee_and_valid_withheld_pages()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var svc = sp.GetRequiredService<RecordRequestService>();
        var doc = await DocAsync(sp, p.Id);
        Assert.Equal(new[] { 2, 5, 6 }, RecordRequestService.ParsePages("2, 5-6")!.ToArray());
        Assert.Null(RecordRequestService.ParsePages("6-2"));

        Assert.Contains((await svc.CreateAsync(new(p.Id, RequesterType.Police, "Det Smith", "Police", null, RequestAuthority.Warrant, null, "All records", Today, 0), "rec")).Errors,
            x => x.Contains("reference", StringComparison.Ordinal));
        var (r, e) = await svc.CreateAsync(new(p.Id, RequesterType.Lawyer, "A Lawyer", "Law Ltd", "law@example.nz", RequestAuthority.PatientConsent, null, "Operation notes", Today, 25m), "rec");
        Assert.Empty(e);
        Assert.Equal(RecordRequestStatus.AwaitingFee, r!.Status);
        Assert.True(r.DueOn > Today);

        Assert.Contains("look like", (await svc.SetItemsAsync(r.Id, [new(doc, true, "x", "harm")], "rec")).Single());
        Assert.Contains("reason", (await svc.SetItemsAsync(r.Id, [new(doc, true, "2", null)], "rec")).Single());
        Assert.Empty(await svc.SetItemsAsync(r.Id, [new(doc, true, "2", "Third party information")], "rec"));

        Assert.Contains("second person", await svc.DecideAsync(r.Id, new(RecordRequestStatus.Ready, null, false), "rec"));
        Assert.Contains("fee", await svc.DecideAsync(r.Id, new(RecordRequestStatus.Ready, null, false), "privacy"));
        Assert.Null(await svc.DecideAsync(r.Id, new(RecordRequestStatus.Ready, null, true), "privacy"));
        Assert.Null(await svc.MarkReleasedAsync(r.Id, "privacy"));
        Assert.Equal(RecordRequestStatus.Released, (await svc.GetAsync(r.Id))!.Status);
        Assert.Contains("closed", (await svc.SetItemsAsync(r.Id, [], "rec")).Single());
    }
}
