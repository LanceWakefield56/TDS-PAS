using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Equity;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.82.0 Equity, funding and workplace. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class EquityTests
{
    [Fact]
    public async Task Eligibility_follows_the_direction_and_non_resident_accounts_clear_with_a_guarantee_or_deposit()
    {
        Assert.Equal(EligibilityOutcome.NeedsEvidence, EligibilityService.Decide(EligibilityBasis.Citizen, null, false, false).Outcome);
        Assert.Equal(EligibilityOutcome.Eligible, EligibilityService.Decide(EligibilityBasis.Citizen, "NZ passport", false, false).Outcome);
        Assert.Equal(EligibilityOutcome.NotEligible, EligibilityService.Decide(EligibilityBasis.WorkVisaTwoYears, "Visa", false, false).Outcome);
        Assert.Equal(EligibilityOutcome.Eligible, EligibilityService.Decide(EligibilityBasis.WorkVisaTwoYears, "Visa", true, false).Outcome);
        Assert.Equal(EligibilityOutcome.ImmediatelyNecessaryOnly, EligibilityService.Decide(EligibilityBasis.ReciprocalUk, "UK passport", false, false).Outcome);
        Assert.Equal(EligibilityOutcome.ImmediatelyNecessaryOnly, EligibilityService.Decide(EligibilityBasis.AustralianResident, "AU passport", false, false).Outcome);

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<EligibilityService>();
        Assert.Contains("visa expiry", (await svc.CheckAsync(new(p.Id, EligibilityBasis.WorkVisaTwoYears, "Visa", null, null, true, false, null), "rec")).Errors[0], StringComparison.Ordinal);
        var (c, _) = await svc.CheckAsync(new(p.Id, EligibilityBasis.WorkVisaTwoYears, "Work visa sighted", "AB123", new DateOnly(2026, 12, 1), true, false, null), "rec");
        Assert.Equal(EligibilityOutcome.Eligible, c!.Outcome);
        Assert.Equal(c.Id, (await svc.CurrentAsync(p.Id))!.Id);
        Assert.Single(await svc.ExpiringAsync(30));
        h.Clock.Advance(TimeSpan.FromDays(30));
        Assert.Null(await svc.CurrentAsync(p.Id)); // visa ran out: check again

        var (a, errors) = await svc.OpenAccountAsync(new(p.Id, "Knee arthroscopy", "Germany", "Allianz Travel", "P-1", null, 6000, 3000, false, null), "fin");
        Assert.Empty(errors);
        Assert.Equal("NR000001", a!.Number);
        Assert.False(EligibilityService.Cleared(a));
        Assert.Equal("Give the insurer's guarantee reference.", await svc.StepAsync(a.Id, new("guarantee", null, null), "fin"));
        Assert.Null(await svc.StepAsync(a.Id, new("deposit", 3000, null), "fin"));
        Assert.True(EligibilityService.Cleared((await svc.AccountsAsync(true, p.Id)).Single()));
        Assert.Equal("Invoice the account first.", await svc.StepAsync(a.Id, new("payment", 10, null), "fin"));
        Assert.Null(await svc.StepAsync(a.Id, new("invoice", 5500, null), "fin"));
        Assert.Null(await svc.StepAsync(a.Id, new("payment", 2500, null), "fin"));
        Assert.Equal(NonResidentStatus.Paid, (await svc.AccountsAsync(false, p.Id)).Single().Status);
        Assert.Equal("This account is closed.", await svc.StepAsync(a.Id, new("payment", 1, null), "fin"));
    }

    [Fact]
    public async Task Equity_prioritises_ethnicity_flags_quality_problems_and_keeps_whanau()
    {
        Assert.Equal(EquityService.Maori, EquityService.Prioritised(["11111", "21111"]));
        Assert.Equal(EquityService.Pacific, EquityService.Prioritised(["11111", "31111", "42100"]));
        Assert.Equal(EquityService.European, EquityService.Prioritised(["11111", "99999"]));
        Assert.Equal(EquityService.NotStated, EquityService.Prioritised(["95555"]));
        Assert.Contains(EquityService.Problems(["1234"], true), x => x.Contains("not a HISO", StringComparison.Ordinal));
        Assert.Contains(EquityService.Problems(["99999"], true), x => x.Contains("residual", StringComparison.Ordinal));
        Assert.Contains(EquityService.Problems(["21111"], false), x => x.Contains("self-identified", StringComparison.Ordinal));

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<EquityService>();
        Assert.NotEmpty((await svc.AddWhanauAsync(new(p.Id, "Mere", "Aunty", WhanauRole.SupportPerson, null, null, null, false, null), "rec")).Errors);
        var (w1, _) = await svc.AddWhanauAsync(new(p.Id, "Mere Ngata", "Aunty", WhanauRole.SupportPerson, "021 555 111", null, "Ngāti Porou", true, null), "rec");
        var (w2, _) = await svc.AddWhanauAsync(new(p.Id, "Hemi Ngata", "Brother", WhanauRole.DecisionMaker, "021 555 222", null, null, true, null), "rec");
        Assert.Empty(await svc.SetIwiAsync(p.Id, [new("Ngāti Porou", null, null), new("Ngāi Tahu", null, null)], "rec"));
        Assert.Null(await svc.ReviewEthnicityAsync(p.Id, true, "In person", "rec"));
        var r = (await svc.ForPatientAsync(p.Id))!;
        Assert.Equal(2, r.Whanau.Count);
        Assert.Equal(w2!.Id, r.Whanau.Single(x => x.IsPrimary).Id); // only one primary
        Assert.Equal(["Ngāti Porou", "Ngāi Tahu"], r.Iwi.Select(i => i.Iwi));
        Assert.Null(await svc.RemoveWhanauAsync(w1!.Id, "rec"));
        Assert.Single((await svc.ForPatientAsync(p.Id))!.Whanau);
    }

    [Fact]
    public async Task AuBilling_records_items_answers_terminal_claims_and_works_out_pbs_charges()
    {
        var s = AuBillingService.Defaults.ToDictionary(d => d.Key, d => decimal.Parse(d.Value, System.Globalization.CultureInfo.InvariantCulture), StringComparer.Ordinal);
        Assert.Equal(25.00m, AuBillingService.PatientCharge(80m, false, false, s));
        Assert.Equal(7.70m, AuBillingService.PatientCharge(80m, false, true, s));
        Assert.Equal(0m, AuBillingService.PatientCharge(80m, true, true, s));
        Assert.Equal(12.00m, AuBillingService.PatientCharge(12m, false, false, s)); // never more than the price

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AuBillingService>();
        var (added, errs) = await svc.ImportItemsAsync("Billing code,Name,Sponsor,Group,Benefit\nXX001,Knee implant,Acme,Orthopaedic,4500.00\nbad line\n", "fin");
        Assert.Equal(1, added);
        Assert.Single(errs);
        var item = Assert.Single(await svc.ItemsAsync("Knee"));
        var (use, _) = await svc.RecordUseAsync(new(p.Id, item.Id, 2, "SN1", "Dr A", null), "nurse");
        Assert.Equal(9000m, use!.Benefit);

        var (c, e) = await svc.NewClaimAsync(new(p.Id, FundTerminal.Hicaps, "HCF", "123456", "01", "104, 105", 250m), "rec");
        Assert.Empty(e);
        Assert.Equal("HC000001", c!.Number);
        var (n, ie) = await svc.ImportAnswersAsync("Claim,Status,Benefit,Code,Text,Ref\nHC000001,Approved,180.00,00,Approved,T99\nHC000009,Approved,1,00,x,y\n", "fin");
        Assert.Equal(1, n);
        Assert.Single(ie);
        var after = Assert.Single(await svc.ClaimsAsync(false));
        Assert.Equal((TerminalStatus.Approved, 70m), (after.Status, after.Gap));
        Assert.Contains("already been answered", await svc.AnswerAsync(after.Id, new(false, 0, null, null, null), "rec"), StringComparison.Ordinal);

        var (d, _) = await svc.DispenseAsync(new(p.Id, "2622b", "Amoxicillin", 20, 0, false, false, 40m), "pharm");
        Assert.Equal((25m, 15m), (d!.PatientCharge, d.Government));
        Assert.Equal(25m, (await svc.TallyAsync(p.Id, false)).Spent);
        Assert.NotEmpty(await svc.SaveSettingsAsync(new Dictionary<string, decimal> { ["pbs.unknown"] = 1 }, "fin"));
    }

    [Fact]
    public async Task WardAudits_score_hand_hygiene_and_forms_and_summarise_by_ward()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<WardAuditService>();
        var (hh, _) = await svc.StartAsync("handhygiene", "Surgical ward", "nurse");
        Assert.NotEmpty(await svc.FinishAsync(hh!.Id, null, [], null, null, "nurse"));
        Assert.Empty(await svc.FinishAsync(hh.Id, null, [new(1, HhRole.Nurse, HhAction.Rub, false), new(4, HhRole.Doctor, HhAction.Missed, false), new(5, HhRole.Nurse, HhAction.Wash, true)], null, null, "nurse"));
        var (form, _) = await svc.StartAsync("environment", "Surgical ward", "nurse");
        var keys = AuditCatalogue.Find("environment")!.Questions.Select(q => q.Key).ToList();
        Assert.NotEmpty(await svc.FinishAsync(form!.Id, [new(keys[0], AuditAnswer.Yes, null)], null, null, null, "nurse"));
        var answers = keys.Select((k, i) => new ResponseEdit(k, i == 0 ? AuditAnswer.No : i == 1 ? AuditAnswer.NotApplicable : AuditAnswer.Yes, null)).ToList();
        Assert.Empty(await svc.FinishAsync(form.Id, answers, null, [new("Clean bed space 4", "Charge nurse", null)], null, "nurse"));
        var d = (await svc.DetailAsync(form.Id))!;
        Assert.Equal((6, 7), (d.Run.Score, d.Run.Possible));
        Assert.Single(await svc.OpenActionsAsync());
        var sum = await svc.SummaryAsync(3);
        Assert.Equal(67, sum.Single(x => x.Audit.StartsWith("Hand", StringComparison.Ordinal)).Percent);
        var csv = await svc.HandHygieneCsvAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        Assert.Contains("\"Surgical ward\",4,Doctor,1,0,0", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Visitors_respect_hours_limits_outbreaks_and_screening()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<VisitorService>();
        Assert.Empty(await svc.SaveRuleAsync(new("Medical ward", new TimeOnly(8, 0), new TimeOnly(20, 0), 2, 30, 1, false, true, null), "qm"));
        Assert.NotEmpty((await svc.SignInAsync(new("Medical ward", p.Id, "A", null, null, false, false, null), "rec")).Errors);
        var (v1, r1, _) = await svc.SignInAsync(new("Medical ward", p.Id, "Visitor One", "021 1", "Son", false, false, null), "rec");
        Assert.Null(r1);
        Assert.NotNull((await svc.SignInAsync(new("Medical ward", p.Id, "Sick Visitor", "021 2", null, true, false, null), "rec")).Refused);
        Assert.Null((await svc.SignInAsync(new("Medical ward", p.Id, "Visitor Two", "021 3", null, false, false, null), "rec")).Refused);
        var (_, full, _) = await svc.SignInAsync(new("Medical ward", p.Id, "Visitor Three", "021 4", null, false, false, null), "rec");
        Assert.Contains("Limit reached", full, StringComparison.Ordinal);
        var (allowed, none, _) = await svc.SignInAsync(new("Medical ward", p.Id, "Visitor Three", "021 4", null, false, false, "End of life"), "rec");
        Assert.Null(none);
        Assert.Contains("End of life", allowed!.RefusedReason, StringComparison.Ordinal);
        Assert.Equal(3, (await svc.CurrentAsync("Medical ward")).Count);
        Assert.Null(await svc.SignOutAsync(v1!.Id));

        // Outbreak: one visitor per patient.
        Assert.Empty(await svc.SaveRuleAsync(new("Medical ward", new TimeOnly(8, 0), new TimeOnly(20, 0), 2, 30, 1, true, true, null), "qm"));
        Assert.Contains("Outbreak limit", (await svc.SignInAsync(new("Medical ward", p.Id, "Visitor Four", "021 5", null, false, false, null), "rec")).Refused, StringComparison.Ordinal);
        Assert.Equal(1, (await svc.WardsAsync()).Single().Limit);

        h.Clock.Advance(TimeSpan.FromHours(12)); // 21:00
        Assert.Contains("Outside visiting hours", (await svc.SignInAsync(new("Medical ward", null, "Late", "021 6", null, false, false, null), "rec")).Refused, StringComparison.Ordinal);
        Assert.Equal(3, (await svc.TraceAsync("Medical ward", new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 9))).Count);
    }

    [Fact]
    public async Task StaffHealth_sets_follow_ups_due_dates_and_needs_them_done_before_closing()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<StaffHealthService>();
        var (flu, _) = await svc.AddVaccinationAsync(new("nurse", "Nurse Jo", Vaccine.Influenza, null, new DateOnly(2025, 11, 20), false, false, null, null, null), "occ");
        Assert.Equal(new DateOnly(2026, 11, 20), flu!.NextDueOn);
        Assert.NotEmpty((await svc.AddVaccinationAsync(new("nurse", "Nurse Jo", Vaccine.Mmr, null, null, false, true, null, null, null), "occ")).Errors);
        var (ex, _) = await svc.ReportExposureAsync(new("nurse", "Nurse Jo", null, ExposureKind.Needlestick, "Theatre 1", "Hollow needle after a block", null, false, true, null), "nurse");
        Assert.Equal("EX000001", ex!.Number);
        var rec = await svc.RecordAsync("nurse");
        Assert.Equal(4, rec.FollowUps.Count); // source unknown: 6 months too
        Assert.Equal("Finish every follow-up first.", await svc.CloseExposureAsync(ex.Id, "occ"));
        var (fit, _) = await svc.AddFitTestAsync(new("nurse", "Nurse Jo", "3M 1870+", "Regular", "Qualitative", FitResult.Fail, null, null), "occ");
        Assert.Equal(new DateOnly(2026, 11, 9), fit!.DueOn);
        var due = await svc.DueAsync(30);
        Assert.Contains(due, d => d.Kind == "Vaccination");
        Assert.Contains(due, d => d.Kind == "Fit test");
        Assert.Contains(due, d => d.Kind == "Exposure follow-up");
        foreach (var f in rec.FollowUps) Assert.Null(await svc.FollowUpDoneAsync(f.Id, "Negative", "occ"));
        Assert.Null(await svc.CloseExposureAsync(ex.Id, "occ"));
        Assert.Single(await svc.StaffAsync());
    }
}
