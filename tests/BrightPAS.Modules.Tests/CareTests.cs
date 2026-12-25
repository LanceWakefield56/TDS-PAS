using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Care;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.74.0 Flow, community and care: escalation suggestion, home readings and contacts, resuscitation and death rules, mortuary, volunteers and feedback.</summary>
public sealed class CareTests
{
    private static async Task<Patient> PatientAsync(IServiceProvider sp, string family) =>
        (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration(family, "Test Anne", new DateOnly(1950, 3, 4), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!;

    [Fact]
    public async Task Flow_and_home_care()
    {
        Assert.Equal(FlowLevel.Normal, FlowService.Suggest(70, 0, 0));
        Assert.Equal(FlowLevel.Busy, FlowService.Suggest(86, 0, 0));
        Assert.Equal(FlowLevel.Pressure, FlowService.Suggest(80, 3, 0));
        Assert.Equal(FlowLevel.Critical, FlowService.Suggest(100, 6, 8));

        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var flow = sp.GetRequiredService<FlowService>();
        Assert.Null(await flow.CurrentAsync());
        Assert.NotEmpty((await flow.SetAsync(new(FlowLevel.Busy, " ", null), "nurse")).Errors);
        Assert.Empty((await flow.SetAsync(new(FlowLevel.Busy, "Full wards", "Discharge round"), "nurse")).Errors);
        h.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Empty((await flow.SetAsync(new(FlowLevel.Normal, "Better", null), "nurse")).Errors);
        Assert.Equal(FlowLevel.Normal, (await flow.CurrentAsync())!.Level);
        Assert.Equal(2, (await flow.HistoryAsync(1)).Count);

        var p = await PatientAsync(sp, "Homecare");
        var comm = sp.GetRequiredService<CommunityService>();
        var (en, e) = await comm.EnrolAsync(new(p.Id, CareKind.VirtualWard, "Respiratory", NzTime.Today(h.Clock), "Sats twice a day", null, null), "nurse");
        Assert.Empty(e);
        Assert.Contains("The patient is already on a programme.", (await comm.EnrolAsync(new(p.Id, CareKind.HomeCare, "Other", NzTime.Today(h.Clock), "x", null, null), "nurse")).Errors);
        Assert.Equal("Oxygen saturation under 92%", (await comm.ReadingAsync(en!.Id, new("SpO2", 90, null), "nurse")).Reading!.Warning);
        Assert.Null((await comm.ReadingAsync(en.Id, new("HeartRate", 80, null), "nurse")).Reading!.Warning);
        Assert.NotEmpty((await comm.ReadingAsync(en.Id, new("HeartRate", 300, null), "nurse")).Errors);
        Assert.NotEmpty((await comm.ReadingAsync(en.Id, new("Mood", 3, null), "nurse")).Errors);
        Assert.NotEmpty((await comm.ReadingAsync(en.Id, new("SpO2", 95, h.Clock.GetUtcNow().AddHours(1)), "nurse")).Errors);
        Assert.Single(await comm.WarningsAsync(24));
        var (c, _) = await comm.PlanContactAsync(en.Id, new(ContactKind.Phone, h.Clock.GetUtcNow().AddHours(1)));
        Assert.Single(await comm.DueAsync());
        Assert.Null(await comm.ContactDoneAsync(c!.Id, "All well", "nurse"));
        Assert.Equal("Already done.", await comm.ContactDoneAsync(c.Id, null, "nurse"));
        Assert.Empty(await comm.DueAsync());
        Assert.Null(await comm.StatusAsync(en.Id, EnrolmentStatus.Discharged, "nurse"));
        Assert.Empty(await comm.ActiveAsync());
        Assert.NotEmpty((await comm.ReadingAsync(en.Id, new("SpO2", 95, null), "nurse")).Errors);
    }

    [Fact]
    public async Task End_of_life_and_pastoral()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await PatientAsync(sp, "Endoflife");
        var eol = sp.GetRequiredService<EndOfLifeService>();
        var today = NzTime.Today(h.Clock);
        Assert.NotEmpty((await eol.PlanAsync(new(p.Id, "Comfort", null, null, null, today.AddDays(1)), "dr")).Errors);
        Assert.Empty((await eol.PlanAsync(new(p.Id, "Comfort", "Home", null, null, today), "dr")).Errors);
        Assert.Empty((await eol.PlanAsync(new(p.Id, "Comfort and home", "Home", null, null, today), "dr")).Errors); // updates, one per patient
        Assert.Contains("Give the clinical reason.", (await eol.ResusAsync(new(p.Id, ResusDecision.NotForCpr, null, " ", "Patient", null), "dr")).Errors);
        var (o1, _) = await eol.ResusAsync(new(p.Id, ResusDecision.ForCpr, null, "Well", "Patient", today.AddDays(2)), "dr");
        h.Clock.Advance(TimeSpan.FromMinutes(1));
        var (o2, _) = await eol.ResusAsync(new(p.Id, ResusDecision.NotForCpr, null, "Frail", "Patient and son", today.AddDays(30)), "dr");
        var s = await eol.SummaryAsync(p.Id);
        Assert.Equal(o2!.Id, s.Resus!.Id);
        Assert.Equal(o1!.Id, Assert.Single(s.PastResus).Id);
        Assert.Equal("Comfort and home", s.Plan!.Wishes);
        Assert.Empty(await eol.ReviewsDueAsync(7));
        Assert.Single(await eol.ReviewsDueAsync(31));

        var now = h.Clock.GetUtcNow();
        Assert.Contains("Death is verified after the time of death.", (await eol.DeathAsync(new(p.Id, now.AddMinutes(-10), "Ward 2", true, now.AddMinutes(-20), false, null), "nurse")).Errors);
        var (d, de) = await eol.DeathAsync(new(p.Id, now.AddMinutes(-30), "Ward 2", true, now.AddMinutes(-10), true, null), "nurse");
        Assert.Empty(de);
        Assert.Contains("A death is already recorded for this patient.", (await eol.DeathAsync(new(p.Id, now.AddMinutes(-30), "Ward 2", true, now.AddMinutes(-10), false, null), "nurse")).Errors);
        Assert.Null((await eol.SummaryAsync(p.Id)).Resus); // ended by the death
        Assert.Contains("A death is recorded for this patient.", (await eol.ResusAsync(new(p.Id, ResusDecision.ForCpr, null, "x", "y", null), "dr")).Errors);
        Assert.Empty(await eol.MortuaryAsync(d!.Id, new(now, "Bay 1", null, null, null), "porter"));
        Assert.NotEmpty(await eol.MortuaryAsync(d.Id, new(null, null, null, now.AddHours(1), null), "porter")); // released to whom?
        Assert.Contains("A coroner's case needs the coroner's release (put who released it under Certified by).", await eol.MortuaryAsync(d.Id, new(null, null, null, now.AddHours(1), "Funeral home"), "porter"));
        Assert.Empty(await eol.MortuaryAsync(d.Id, new(null, null, "Coroner Smith", now.AddHours(1), "Funeral home"), "porter"));
        Assert.Single(await eol.RegisterAsync());
        var (dn, _) = await eol.DonationAsync(new(null, p.Id, DonationKind.Tissue, null, DonationOutcome.Pending, null), "nurse");
        Assert.Empty((await eol.DonationAsync(new(dn!.Id, p.Id, DonationKind.Tissue, "Coord", DonationOutcome.Proceeded, null), "nurse")).Errors);
        Assert.Equal(DonationOutcome.Proceeded, Assert.Single(await eol.DonationsAsync()).Outcome);

        var past = sp.GetRequiredService<PastoralService>();
        Assert.Empty((await past.RequestAsync(new(p.Id, "Catholic", "Last rites", true), "nurse")).Errors);
        var req = Assert.Single(await past.OpenRequestsAsync());
        Assert.Null(await past.VisitedAsync(req.Id, "Visited", true, "chaplain"));
        Assert.Empty(await past.OpenRequestsAsync());
        var (v, _) = await past.VolunteerAsync(new(null, "Margaret", null, "Guide", today.AddYears(-3), today.AddDays(-1), true), "coord");
        Assert.Contains("This volunteer's safety check has expired or is missing – renew it first.", await past.ShiftAsync(v!.Id, new(today, 3, "Entrance"), "coord"));
        Assert.Empty((await past.VolunteerAsync(new(v.Id, "Margaret", null, "Guide", today, today.AddYears(3), true), "coord")).Errors);
        Assert.Empty(await past.ShiftAsync(v.Id, new(today, 3, "Entrance"), "coord"));
        Assert.Equal(3m, Assert.Single(await past.VolunteersAsync()).HoursThisYear);
        Assert.NotEmpty((await past.FeedbackAsync(new(FeedbackKind.Survey, "Ward", 6, null, null, null, null), "reception")).Errors);
        Assert.Empty((await past.FeedbackAsync(new(FeedbackKind.Survey, "Ward", 4, true, null, null, null), "reception")).Errors);
        Assert.Empty((await past.FeedbackAsync(new(FeedbackKind.Compliment, "Ward", 2, false, "ok", null, null), "reception")).Errors);
        var st = await past.StatsAsync(30);
        Assert.Equal(2, st.Responses);
        Assert.Equal(1, st.Compliments);
        Assert.Equal(3m, st.AverageRating);
        Assert.Equal(50, st.RecommendPercent);
    }
}
