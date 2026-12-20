using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Studies;
using BrightPAS.Modules.Theatre;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Tests;

/// <summary>0.89.0 Research 2. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class Research2Tests
{
    static readonly DateOnly Today = new(2026, 11, 9);

    static async Task<(Guid Study, Guid Participant)> EnrolledAsync(ModulesHost h, IServiceProvider sp, Patient p, bool futureUse = false)
    {
        var svc = sp.GetRequiredService<StudyService>();
        var (id, e) = await svc.SaveAsync(new(null, "BOWEL", "Bowel preparation trial", TrialRegistry.Anzctr, "ACTRN12626000123456", StudyKind.Interventional, "4", "Gut Trust", "Dr Lindqvist",
            null, StudyStatus.SettingUp, 50, "v1", null, null, StudySex.Any, null, null, false, null, null, null), "research");
        Assert.Empty(e);
        Assert.Empty(await svc.SaveApprovalAsync(new(null, id!.Value, ApprovalKind.Ethics, "HDEC", "E1", null, null, Today.AddDays(-30), Today.AddDays(300), ApprovalStatus.Approved, null), "research"));
        Assert.Empty(await svc.SaveApprovalAsync(new(null, id.Value, ApprovalKind.Locality, "Office", "L1", null, null, Today.AddDays(-20), null, ApprovalStatus.Approved, null), "research"));
        var (_, e2) = await svc.SaveAsync(new(id, "BOWEL", "Bowel preparation trial", TrialRegistry.Anzctr, "ACTRN12626000123456", StudyKind.Interventional, "4", "Gut Trust", "Dr Lindqvist",
            null, StudyStatus.Recruiting, 50, "v1", null, null, StudySex.Any, null, null, false, null, null, null), "research");
        Assert.Empty(e2);
        var (pid, e3) = await svc.EnrolAsync(new(id.Value, p.Id, "v1", Today, ConsentMethod.Written, null, true, futureUse, "A"), "research");
        Assert.Empty(e3);
        _ = h;
        return (id.Value, pid!.Value);
    }

    [Fact]
    public async Task Susar_gets_sponsor_and_regulator_clocks_and_overdue_flags()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var (study, part) = await EnrolledAsync(h, scope.ServiceProvider, p);
        var svc = scope.ServiceProvider.GetRequiredService<AdverseEventService>();

        var (mild, e1) = await svc.RecordAsync(new(part, "Nausea", null, Today, null, AeSeverity.Mild, false, null, Causality.Probable, true, null, null), "nurse");
        Assert.Empty(e1);
        Assert.Contains("why", (await svc.RecordAsync(new(part, "Low BP", null, Today, null, AeSeverity.Severe, true, null, Causality.Possible, false, null, null), "nurse")).Errors[0], StringComparison.OrdinalIgnoreCase);
        var (susar, e2) = await svc.RecordAsync(new(part, "Anaphylaxis", null, Today, null, AeSeverity.LifeThreatening, false, null, Causality.Probable, false, null, Regulator.Medsafe), "nurse");
        Assert.Empty(e2);

        var rows = await svc.ListAsync(study, false);
        var m = rows.Single(r => r.Id == mild);
        Assert.False(m.Serious);
        Assert.Null(m.SponsorDue);
        var s = rows.Single(r => r.Id == susar);
        Assert.True(s.Serious && s.Susar);
        Assert.Equal(h.Clock.GetUtcNow().AddHours(24), s.SponsorDue);
        Assert.Equal(h.Clock.GetUtcNow().AddDays(7), s.RegulatorDue); // life-threatening: 7 days
        Assert.Empty(s.Overdue);

        h.Clock.Advance(TimeSpan.FromHours(25));
        Assert.Contains("Sponsor", (await svc.ListAsync(study, false)).Single(r => r.Id == susar).Overdue[0], StringComparison.Ordinal);
        Assert.Empty(await svc.ReportAsync(susar!.Value, new(ReportTo.Sponsor, false, null, "S-1"), "research"));
        Assert.Empty((await svc.ListAsync(study, false)).Single(r => r.Id == susar).Overdue);
        Assert.Contains("SUSAR", (await svc.ReportTextAsync(susar.Value))!, StringComparison.Ordinal);

        Assert.Empty(await svc.OutcomeAsync(mild!.Value, new(AeOutcome.Recovered, Today, null), "nurse"));
        Assert.DoesNotContain(await svc.ListAsync(study, true), r => r.Id == mild);
    }

    [Fact]
    public async Task Trial_kits_are_blinded_dispensed_once_quarantined_and_unblinding_is_logged()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var (study, part) = await EnrolledAsync(h, scope.ServiceProvider, p);
        var svc = scope.ServiceProvider.GetRequiredService<TrialMedService>();

        var (added, errors) = await svc.ReceiveAsync(new(study, ["K1", "K2", "K3"], "Active drug", "L1", Today.AddDays(100), 2, "Fridge"), "pharmacist");
        Assert.Empty(errors);
        Assert.Equal(3, added);
        Assert.NotEmpty((await svc.ReceiveAsync(new(study, ["K1"], "Active drug", null, null, 1, "Fridge"), "pharmacist")).Errors); // duplicate kit number
        var kits = await svc.KitsAsync(study);
        Assert.DoesNotContain(kits, k => k.BlindedLabel.Contains("Active", StringComparison.Ordinal));

        var k1 = kits.Single(k => k.KitNumber == "K1").Id;
        Assert.Empty(await svc.DispenseAsync(k1, part, "pharmacist"));
        Assert.NotEmpty(await svc.DispenseAsync(k1, part, "pharmacist"));
        Assert.Empty(await svc.ReturnAsync(k1, 1, null, "pharmacist"));

        var (q, qe) = await svc.ExcursionAsync(new(study, "Fridge", h.Clock.GetUtcNow().AddHours(-3), h.Clock.GetUtcNow().AddHours(-1), 14m), "pharmacist");
        Assert.Empty(qe);
        Assert.Equal(2, q);
        Assert.NotEmpty(await svc.DispenseAsync(kits.Single(k => k.KitNumber == "K2").Id, part, "pharmacist"));
        Assert.Equal(2, (await svc.ReleaseAsync(study, "Fridge", true, "Sponsor: still usable (ref 7)", "pharmacist")).Kits);

        Assert.NotEmpty((await svc.UnblindAsync(k1, "why", "surgeon")).Errors);
        var (treatment, ue) = await svc.UnblindAsync(k1, "Severe reaction, need to know the drug", "surgeon");
        Assert.Empty(ue);
        Assert.Equal("Active drug", treatment);
        Assert.Single(await svc.UnblindingsAsync(study));
        var acc = await svc.AccountabilityAsync(study);
        Assert.Equal(3, acc.Received);
        Assert.Equal(2, acc.InStock);
        Assert.Equal(1, acc.Returned);
        Assert.Equal(1, acc.UnitsReturned);
    }

    [Fact]
    public async Task Samples_need_future_use_consent_one_per_position_and_withdrawal_flags_them()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var (_, part) = await EnrolledAsync(h, scope.ServiceProvider, p, futureUse: false);
        var svc = scope.ServiceProvider.GetRequiredService<BiobankService>();

        Assert.Contains("future", (await svc.CollectAsync(new(part, SampleKind.Serum, 2m, "mL", null, true, "F1", "R1", "B1", "A1", null), "research")).Errors[0], StringComparison.Ordinal);
        var (s1, e1) = await svc.CollectAsync(new(part, SampleKind.Serum, 2m, "mL", null, false, "F1", "R1", "B1", "A1", null), "research");
        Assert.Empty(e1);
        Assert.Contains("already holds", (await svc.CollectAsync(new(part, SampleKind.Plasma, 2m, "mL", null, false, "F1", "R1", "B1", "A1", null), "research")).Errors[0], StringComparison.Ordinal);
        Assert.NotEmpty(await svc.MoveAsync(s1!.Value, new(SampleStatus.Shipped, null, null, null, null, null, null), "research")); // needs where
        Assert.Empty(await svc.MoveAsync(s1.Value, new(SampleStatus.Stored, null, null, "F2", "R1", "B1", "A1"), "research"));

        var studies = scope.ServiceProvider.GetRequiredService<StudyService>();
        Assert.Empty((await studies.EndAsync(part, new(ParticipantStatus.Withdrawn, Today, WithdrawScope.RemoveAll, "Changed mind"), "research")).Errors);
        Assert.Equal(1, await svc.ConsentCheckAsync("research"));
        Assert.Contains("destroyed", (await svc.MoveAsync(s1.Value, new(SampleStatus.Stored, null, null, "F3", null, null, "A1"), "research"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.MoveAsync(s1.Value, new(SampleStatus.Destroyed, null, "Consent withdrawn", null, null, null, null), "research"));
        Assert.Equal(4, (await svc.HistoryAsync(s1.Value)).Count);
    }

    [Fact]
    public async Task Sponsor_invoice_bills_each_item_once_and_research_data_keeps_small_numbers_hidden()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var studies = sp.GetRequiredService<StudyService>();
        var visits = sp.GetRequiredService<StudyVisitService>();
        var svc0 = sp.GetRequiredService<StudyService>();
        _ = svc0;
        var (study, part) = await EnrolledAsync(h, sp, p);
        Assert.Empty(await visits.SaveScheduleAsync(new(null, study, "Baseline", 0, 0, 0, [new("Questionnaire", PaidBy.Sponsor, 80m), new("Colonoscopy", PaidBy.Hospital, 1450m)]), "research"));
        await visits.MakeVisitsAsync(part, "research");
        var baseline = (await visits.VisitsAsync(null, p.Id, null, null)).Single();
        Assert.Empty(await visits.RecordAsync(baseline.Id, new(VisitStatus.Done, Today, baseline.Items.Select(i => i.Id).ToList(), null), "nurse"));

        var fin = sp.GetRequiredService<ResearchFinanceService>();
        Assert.Empty(await fin.SaveLineAsync(new(null, study, "Per participant", BudgetKind.PerParticipant, 900m, 50, null), "research"));
        Assert.Empty(await fin.SaveLineAsync(new(null, study, "Nurse time", BudgetKind.Fixed, 10000m, 1, "HRC grant"), "research"));
        var (inv, ie) = await fin.InvoiceAsync(study, Today.AddDays(-7), Today, "research");
        Assert.Empty(ie);
        Assert.Equal(80m, (await fin.InvoiceByIdAsync(inv!.Value))!.Total);
        Assert.Contains("Nothing new", (await fin.InvoiceAsync(study, Today.AddDays(-7), Today, "research")).Errors[0], StringComparison.Ordinal);
        var sum = (await fin.SummaryAsync(study))!;
        Assert.Equal(55000m, sum.Budget);
        Assert.Equal(80m, sum.Invoiced);
        Assert.Equal(0m, sum.NotYetInvoiced);
        Assert.Equal(2, sum.Funders.Count);

        var rd = sp.GetRequiredService<ResearchDataService>();
        Assert.Empty(await rd.GrantAsync(new(study, "monitor", "CRO", Today.AddDays(30)), "privacy"));
        var view = (await rd.MonitorAsync("monitor", study))!;
        var mp = Assert.Single(view.Participants);
        Assert.Equal(2, mp.Initials.Length);
        Assert.Null(await rd.MonitorAsync("someone", study));
        h.Clock.Advance(TimeSpan.FromDays(31));
        Assert.Null(await rd.MonitorAsync("monitor", study));

        var redcap = (await rd.RedcapAsync(study, true, "research"))!;
        var csv = System.Text.Encoding.UTF8.GetString(redcap.Bytes);
        Assert.DoesNotContain(p.FamilyName, csv, StringComparison.Ordinal);
        Assert.Contains("ODM", System.Text.Encoding.UTF8.GetString((await rd.OdmAsync(study, false, "research"))!.Bytes), StringComparison.Ordinal);

        var (proj, pe) = await rd.RequestAsync(new("Counts", "Plan recruitment", null, study), "research");
        Assert.Empty(pe);
        Assert.NotEmpty(await rd.DecideAsync(proj!.Value, true, Today.AddDays(200), "research")); // not your own
        Assert.NotEmpty((await rd.QueryAsync(proj.Value, new("study", ["sex"], null, null), "research")).Errors); // not approved yet
        Assert.Empty(await rd.DecideAsync(proj.Value, true, Today.AddDays(200), "privacy"));
        Assert.NotEmpty((await rd.QueryAsync(proj.Value, new("study", ["sex"], null, null), "privacy")).Errors); // only the researcher
        var (res, qe) = await rd.QueryAsync(proj.Value, new("study", ["sex"], Today.AddDays(-60), null), "research");
        Assert.Empty(qe);
        Assert.Equal("<5", Assert.Single(res!.Rows)[^1]);
        Assert.Equal(1, res.Suppressed);
        _ = studies;
    }

    [Fact]
    public async Task Omop_export_leaves_out_test_patients()
    {
        await using var h = new ModulesHost();
        var real = await h.PatientAsync("Real", "Rita", null);
        var test = await h.PatientAsync("Test", "Tom", null);
        await using var scope = h.Scope();
        var pdb = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        (await pdb.Patients.FindAsync(test.Id))!.IsTestPatient = true;
        await pdb.SaveChangesAsync();
        var th = scope.ServiceProvider.GetRequiredService<TheatreDbContext>();
        var list = new TheatreSession { Date = Today.AddDays(-3), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(12, 0), LocationId = Guid.NewGuid(), SurgeonId = Guid.NewGuid() };
        th.Sessions.Add(list);
        th.Bookings.AddRange(
            new TheatreBooking { SessionId = list.Id, PatientId = real.Id, Order = 1, Procedure = "Colonoscopy", DurationMinutes = 30, Status = BookingStatus.Discharged },
            new TheatreBooking { SessionId = list.Id, PatientId = test.Id, Order = 2, Procedure = "Colonoscopy", DurationMinutes = 30, Status = BookingStatus.Discharged });
        await th.SaveChangesAsync();
        var files = await scope.ServiceProvider.GetRequiredService<ResearchDataService>().OmopAsync(Today.AddDays(-7), Today, "privacy");
        var person = System.Text.Encoding.UTF8.GetString(files.Single(f => f.Name.StartsWith("person", StringComparison.Ordinal)).Bytes);
        Assert.Equal(2, person.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length); // header + one person
        Assert.Contains(files, f => f.Name.StartsWith("procedure_occurrence", StringComparison.Ordinal));
    }
}
