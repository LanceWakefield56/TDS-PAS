using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Studies;
using BrightPAS.Modules.Theatre;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Tests;

/// <summary>0.88.0 Research 1. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class StudiesTests
{
    static readonly DateOnly Today = new(2026, 11, 9);

    static StudyEdit Edit(Guid? id = null, StudyStatus status = StudyStatus.SettingUp, string consent = "v1", bool maori = false, string? care = null,
        TrialRegistry reg = TrialRegistry.Anzctr, string? regId = "ACTRN12626000123456") =>
        new(id, "BOWEL", "Bowel preparation trial", reg, regId, StudyKind.Interventional, "4", "Gut Trust", "Dr Lindqvist", "ext 4410", status, 50, consent,
            40, 80, StudySex.Female, "colonoscopy, polypectomy", null, maori, care, null, "Check the arm");

    static async Task<Guid> RecruitingAsync(StudyService svc, bool maori = false)
    {
        var (id, e) = await svc.SaveAsync(Edit(maori: maori, care: maori ? "CARE statement" : null), "research");
        Assert.Empty(e);
        Assert.Empty(await svc.SaveApprovalAsync(new(null, id!.Value, ApprovalKind.Ethics, "HDEC", "2026 FULL 1", null, null, Today.AddDays(-30), Today.AddDays(30), ApprovalStatus.Approved, null), "research"));
        Assert.Empty(await svc.SaveApprovalAsync(new(null, id.Value, ApprovalKind.Locality, "Research office", "LA-1", null, null, Today.AddDays(-20), null, ApprovalStatus.Approved, null), "research"));
        if (maori) Assert.Empty(await svc.SaveApprovalAsync(new(null, id.Value, ApprovalKind.MaoriConsultation, "Māori health advisor", null, null, null, Today.AddDays(-25), null, ApprovalStatus.Approved, null), "research"));
        Assert.Empty((await svc.SaveAsync(Edit(id, StudyStatus.Recruiting, maori: maori, care: maori ? "CARE statement" : null), "research")).Errors);
        return id.Value;
    }

    [Fact]
    public async Task Registry_numbers_are_checked_and_recruiting_needs_current_approvals_and_Maori_consultation()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<StudyService>();
        Assert.Contains("ACTRN", (await svc.SaveAsync(Edit(regId: "12345"), "research")).Errors[0], StringComparison.Ordinal);
        Assert.Contains("NCT", (await svc.SaveAsync(Edit(reg: TrialRegistry.ClinicalTrialsGov, regId: "ACTRN12626000123456"), "research")).Errors[0], StringComparison.Ordinal);
        Assert.Empty((await svc.SaveAsync(Edit(reg: TrialRegistry.EuCtr, regId: "2024-512345-12-00"), "research")).Errors);

        var (id, _) = await svc.SaveAsync(Edit(maori: true), "research");
        var blocked = await svc.SaveAsync(Edit(id, StudyStatus.Recruiting, maori: true), "research");
        Assert.Contains("ethics", blocked.Errors[0], StringComparison.Ordinal);
        Assert.Contains("CARE", blocked.Errors[0], StringComparison.Ordinal);
        Assert.Contains("future", (await svc.SaveApprovalAsync(new(null, id!.Value, ApprovalKind.Ethics, "HDEC", null, null, null, Today.AddDays(1), null, ApprovalStatus.Approved, null), "research"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.SaveApprovalAsync(new(null, id.Value, ApprovalKind.Ethics, "HDEC", "E1", null, null, Today.AddDays(-400), Today.AddDays(-1), ApprovalStatus.Approved, null), "research"));
        var detail = (await svc.GetAsync(id.Value))!;
        Assert.Contains(detail.Blockers, b => b.Contains("ethics", StringComparison.Ordinal)); // expired yesterday
        Assert.Contains(detail.Warnings, w => w.Contains("expired", StringComparison.Ordinal));

        var ok = await RecruitingAsync(svc, maori: true);
        Assert.Empty((await svc.GetAsync(ok))!.Blockers);
        var reminders = await svc.RemindersAsync();
        Assert.Contains(reminders, r => r.StudyId == ok && r.DaysLeft == 30);
    }

    [Fact]
    public async Task Consent_version_change_flags_reconsent_and_withdrawal_cancels_visits()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<StudyService>();
        var visits = scope.ServiceProvider.GetRequiredService<StudyVisitService>();
        var id = await RecruitingAsync(svc);
        Assert.Empty(await visits.SaveScheduleAsync(new(null, id, "Baseline", 0, 0, 0, [new("Questionnaire", PaidBy.Sponsor, 80m), new("Colonoscopy", PaidBy.Hospital, 1450m)]), "research"));
        Assert.Empty(await visits.SaveScheduleAsync(new(null, id, "Day 30", 30, 3, 7, [new("Bloods", PaidBy.Sponsor, 35m)]), "research"));
        Assert.Contains("window", (await visits.SaveScheduleAsync(new(null, id, "Bad", 2, 5, 0, []), "research"))[0], StringComparison.Ordinal);

        Assert.Contains("v1", (await svc.EnrolAsync(new(id, p.Id, "v0", Today, ConsentMethod.Written, null, true, false, "A"), "research")).Errors[0], StringComparison.Ordinal);
        Assert.Contains("future", (await svc.EnrolAsync(new(id, p.Id, "v1", Today.AddDays(1), ConsentMethod.Written, null, true, false, "A"), "research")).Errors[0], StringComparison.Ordinal);
        var (pid, errors) = await svc.EnrolAsync(new(id, p.Id, "v1", Today, ConsentMethod.Written, null, true, false, "A"), "research");
        Assert.Empty(errors);
        Assert.Equal(2, await visits.MakeVisitsAsync(pid!.Value, "research"));
        Assert.Equal(0, await visits.MakeVisitsAsync(pid.Value, "research"));
        Assert.NotEmpty((await svc.EnrolAsync(new(id, p.Id, "v1", Today, ConsentMethod.Written, null, true, false, "A"), "research")).Errors);

        Assert.Empty((await svc.SaveAsync(Edit(id, StudyStatus.Recruiting, "v2"), "research")).Errors);
        var banner = await svc.BannerAsync(p.Id);
        Assert.True(Assert.Single(banner.Studies).NeedsReconsent);
        Assert.Equal("Check the arm", banner.Studies[0].Note);
        Assert.Empty(await svc.ReconsentAsync(pid.Value, new("v2", Today, ConsentMethod.Electronic, null), "research"));
        Assert.False((await svc.BannerAsync(p.Id)).Studies[0].NeedsReconsent);

        var list = await visits.VisitsAsync(null, p.Id, null, null);
        var baseline = list.Single(v => v.Name == "Baseline");
        Assert.Contains("deviation", (await visits.RecordAsync(baseline.Id, new(VisitStatus.Done, Today.AddDays(-1), [], null), "nurse"))[0], StringComparison.Ordinal);
        Assert.Empty(await visits.RecordAsync(baseline.Id, new(VisitStatus.Done, Today, baseline.Items.Select(i => i.Id).ToList(), null), "nurse"));
        var split = await visits.SplitAsync(Today.AddDays(-1), Today, null);
        Assert.Equal(80m, split.SponsorTotal);
        Assert.Equal(1450m, split.HospitalTotal);
        var who = await visits.WhoPaysAsync(p.Id, Today);
        Assert.Contains(who.Items, i => i.Item == "Questionnaire" && i.PaidBy == "Sponsor");
        Assert.Contains("sponsor", who.Advice, StringComparison.Ordinal);

        Assert.NotEmpty((await svc.EndAsync(pid.Value, new(ParticipantStatus.Withdrawn, Today, null, "Moving"), "research")).Errors);
        var (ended, e2) = await svc.EndAsync(pid.Value, new(ParticipantStatus.Withdrawn, Today, WithdrawScope.NoMoreVisits, "Moving"), "research");
        Assert.Empty(e2);
        Assert.Equal(1, await visits.CancelDueAsync(ended!.Id, "research"));
        Assert.Empty((await svc.BannerAsync(p.Id)).Studies);
    }

    [Fact]
    public async Task Candidate_search_skips_no_contact_wrong_sex_age_test_patients_and_participants()
    {
        await using var h = new ModulesHost();
        var a = await h.PatientAsync("Alpha", "Ann", null, new DateOnly(1970, 1, 1));
        var b = await h.PatientAsync("Bravo", "Bea", null, new DateOnly(1971, 1, 1));
        var young = await h.PatientAsync("Charlie", "Cat", null, new DateOnly(2000, 1, 1));
        var other = await h.PatientAsync("Delta", "Di", null, new DateOnly(1972, 1, 1));
        await using var scope = h.Scope();
        var th = scope.ServiceProvider.GetRequiredService<TheatreDbContext>();
        var list = new TheatreSession { Date = Today.AddDays(5), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(12, 0), LocationId = Guid.NewGuid(), SurgeonId = Guid.NewGuid() };
        th.Sessions.Add(list);
        th.Bookings.AddRange(
            new TheatreBooking { SessionId = list.Id, PatientId = a.Id, Order = 1, Procedure = "Colonoscopy", DurationMinutes = 30 },
            new TheatreBooking { SessionId = list.Id, PatientId = b.Id, Order = 2, Procedure = "Colonoscopy with polypectomy", DurationMinutes = 45 },
            new TheatreBooking { SessionId = list.Id, PatientId = young.Id, Order = 3, Procedure = "Colonoscopy", DurationMinutes = 30 },
            new TheatreBooking { SessionId = list.Id, PatientId = other.Id, Order = 4, Procedure = "Carpal tunnel release", DurationMinutes = 30 });
        await th.SaveChangesAsync();
        var svc = scope.ServiceProvider.GetRequiredService<StudyService>();
        var id = await RecruitingAsync(svc);
        Assert.Empty(await svc.SetContactAsync(new(b.Id, false, "No research"), "reception"));
        var r = (await svc.CandidatesAsync(id, "research"))!;
        var c = Assert.Single(r.Candidates);
        Assert.Equal(a.Id, c.PatientId);
        Assert.Equal(1, r.NoContact);
        Assert.Equal(1, r.Excluded); // too young

        Assert.Empty((await svc.AddToScreeningAsync(id, a.Id, "research")).Errors);
        Assert.Empty((await svc.CandidatesAsync(id, "research"))!.Candidates);
        Assert.Equal("Screening", Assert.Single((await svc.BannerAsync(a.Id)).Studies).Status);
        Assert.False((await svc.BannerAsync(b.Id)).HappyToBeContacted);
    }

    [Fact]
    public async Task Sovereignty_report_counts_Maori_participants_and_publication_gaps_and_merge_moves_records()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var dup = await h.PatientAsync("Ngātai", "Aroha", null);
        await using var scope = h.Scope();
        var pdb = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        pdb.Set<PatientEthnicity>().Add(new PatientEthnicity { PatientId = p.Id, Order = 1, Code = "21111" });
        await pdb.SaveChangesAsync();
        var svc = scope.ServiceProvider.GetRequiredService<StudyService>();
        var id = await RecruitingAsync(svc, maori: true);
        Assert.Empty((await svc.EnrolAsync(new(id, p.Id, "v1", Today, ConsentMethod.Written, null, false, false, null), "research")).Errors);
        Assert.Contains("DOI", (await svc.SavePublicationAsync(new(null, id, "Results", null, 2026, "not a doi", false, false, false, null), "research"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.SavePublicationAsync(new(null, id, "Results", "NZMJ", 2026, "https://doi.org/10.1234/abc.1", false, true, false, null), "research"));
        var row = Assert.Single(await svc.SovereigntyAsync());
        Assert.Equal(1, row.MaoriParticipants);
        Assert.Contains(row.Gaps, g => g.Contains("acknowledge", StringComparison.Ordinal));
        Assert.Contains(row.Gaps, g => g.Contains("shared back", StringComparison.Ordinal));
        Assert.Equal("10.1234/abc.1", (await svc.GetAsync(id))!.Publications[0].Doi);

        Assert.Empty(await svc.SetContactAsync(new(dup.Id, false, null), "reception"));
        Assert.Empty(await svc.SetContactAsync(new(p.Id, true, null), "reception"));
        Assert.True(await svc.MoveAsync(p.Id, dup.Id, CancellationToken.None) >= 2);
        Assert.Single((await svc.BannerAsync(dup.Id)).Studies);
        Assert.False((await svc.BannerAsync(dup.Id)).HappyToBeContacted);
        Assert.Null(await svc.ContactAsync(p.Id));
    }
}
