using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Specialties;

namespace BrightPAS.Modules.Tests;

/// <summary>0.70.0 Medical specialties 1: the clinical maths and the maternity, ICU, oncology and mental health services.</summary>
public sealed class SpecialtiesTests
{
    [Fact]
    public void Clinical_maths_gestation_warnings_sofa_dose_and_honos()
    {
        var lmp = new DateOnly(2027, 1, 1);
        var due = ClinicalMaths.DueFromLastPeriod(lmp);
        Assert.Equal(new DateOnly(2027, 10, 8), due);
        Assert.Equal(0, ClinicalMaths.GestationDays(due, lmp));
        Assert.Equal("28+3", ClinicalMaths.Gestation(ClinicalMaths.GestationDays(due, lmp.AddDays(199))));

        var w = ClinicalMaths.VisitWarnings(28 * 7, 146, 94, 2, 170, 33, true);
        Assert.Equal(["High blood pressure", "Possible pre-eclampsia (high blood pressure with protein)", "Fetal heart rate outside 110–160",
            "Fundal height not as expected for dates – consider a growth scan", "Reduced fetal movements – same-day assessment"], w);
        Assert.Contains("Severe high blood pressure – urgent obstetric review", ClinicalMaths.VisitWarnings(30 * 7, 165, 100, 0, 140, null, false));
        Assert.Empty(ClinicalMaths.VisitWarnings(12 * 7, 118, 72, 1, 150, 20, true)); // protein/fundal/movements only count later
        Assert.Equal(["Major postpartum haemorrhage (1000 mL or more)", "Preterm birth", "Low birth weight", "Apgar under 7 at 5 minutes – paediatric review"],
            ClinicalMaths.BirthWarnings(34 * 7, 2100, 6, 1200));
        Assert.Empty(ClinicalMaths.BirthWarnings(39 * 7, 3400, 9, 300));

        var s = ClinicalMaths.Sofa(220, true, 140, 22, 65, 2, 13, 150, 900);
        Assert.Equal((2, 1, 1, 3, 1, 1, 9), (s.Respiration, s.Coagulation, s.Liver, s.Cardiovascular, s.Neurological, s.Renal, s.Total));
        Assert.Equal(4, ClinicalMaths.Sofa(90, true, null, null, null, 0, null, null, null).Respiration);
        Assert.Equal(2, ClinicalMaths.Sofa(90, false, null, null, null, 0, null, null, null).Respiration); // 3–4 need ventilation
        Assert.Equal(4, ClinicalMaths.Sofa(null, false, null, null, null, 0, null, 120, 150).Renal); // urine wins
        Assert.Equal(0, ClinicalMaths.Sofa(null, false, null, null, null, 0, null, null, null).Total);

        Assert.Equal(1.97m, ClinicalMaths.Mosteller(172, 81.5m));
        Assert.Equal(167.4m, ClinicalMaths.Dose(85, true, 1.97m)); // 167.45 rounds to even
        Assert.Equal(187.0m, ClinicalMaths.Dose(85, true, 2.5m)); // BSA capped at 2.2
        Assert.Equal(350m, ClinicalMaths.Dose(350, false, 1.97m));
        Assert.Equal(134.0m, ClinicalMaths.Dose(85, true, 1.97m, 80));

        Assert.Equal(20, ClinicalMaths.Honos([2, 3, 1, 0, 1, 2, 3, 2, 2, 1, 1, 2]));
        Assert.Equal(18, ClinicalMaths.Honos([9, 3, 1, 0, 1, 2, 3, 2, 2, 1, 1, 2])); // 9 = not known
        Assert.Null(ClinicalMaths.Honos([5, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]));
        Assert.Null(ClinicalMaths.Honos([0, 0]));
    }

    private static async Task<Guid> PatientAsync(IServiceProvider sp, string family, BirthSex sex) =>
        (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration(family, "Test", new DateOnly(1990, 5, 6), sex, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;

    [Fact]
    public async Task Maternity_and_icu_record_and_warn()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var today = NzTime.Today(h.Clock);
        var mum = await PatientAsync(sp, "Mattest", BirthSex.Female);
        var mat = sp.GetRequiredService<MaternityService>();
        Assert.Contains("Give the first day of the last period or the due date.", (await mat.StartAsync(new(mum, null, null, 1, 0, null, null), "nurse")).Errors);
        Assert.Contains("Gravida is 1 or more and parity is less than gravida.", (await mat.StartAsync(new(mum, today.AddDays(-100), null, 1, 1, null, null), "nurse")).Errors);
        var (p, e) = await mat.StartAsync(new(mum, today.AddDays(-200), null, 2, 1, "Midwife", null), "nurse");
        Assert.Empty(e);
        Assert.Equal(today.AddDays(80), p!.DueDate);
        Assert.Contains("This patient already has a current pregnancy.", (await mat.StartAsync(new(mum, today.AddDays(-10), null, 3, 2, null, null), "nurse")).Errors);
        Assert.Contains("The visit date can't be in the future.", (await mat.VisitAsync(p.Id, new(today.AddDays(1), null, null, null, null, null, false, null), "nurse")).Errors);
        var (v, _) = await mat.VisitAsync(p.Id, new(today, 150, 95, null, 140, 1, false, null), "nurse");
        Assert.Contains("pre-eclampsia", v!.Warnings, StringComparison.Ordinal);
        Assert.Single(await mat.CaseloadAsync(), x => x.Id == p.Id);
        Assert.Contains("Choose the baby's sex (Female, Male or Unknown).", (await mat.BirthAsync(p.Id, new(h.Clock.GetUtcNow(), BirthMode.Vaginal, "F", 3000, 8, 9, 200, null), "nurse")).Errors);
        var (b, eb) = await mat.BirthAsync(p.Id, new(h.Clock.GetUtcNow(), BirthMode.Caesarean, "Male", 2300, 7, 8, 800, null), "nurse");
        Assert.Empty(eb);
        Assert.Contains("Preterm birth", b!.Warnings, StringComparison.Ordinal);
        Assert.DoesNotContain(await mat.CaseloadAsync(), x => x.Id == p.Id);
        Assert.Single(await mat.BirthsAsync(today.AddDays(-1), today));

        var pt = await PatientAsync(sp, "Icutest", BirthSex.Male);
        var icu = sp.GetRequiredService<IcuService>();
        var (stay, es) = await icu.AdmitAsync(new(pt, "ICU 9", "Pneumonia"), "anaes");
        Assert.Empty(es);
        Assert.Contains("This patient is already in ICU.", (await icu.AdmitAsync(new(pt, "ICU 8", "Again"), "anaes")).Errors);
        Assert.Contains("Bed ICU 9 is taken.", (await icu.AdmitAsync(new(mum, "ICU 9", "x"), "anaes")).Errors);
        var (score, _) = await icu.ScoreAsync(stay!.Id, new(today, 220, true, 140, 22, 65, 2, 13, 150, 900), "anaes");
        Assert.Equal(9, score!.Total);
        Assert.Contains("A score is already recorded for that day.", (await icu.ScoreAsync(stay.Id, new(today, null, false, null, null, null, 0, null, null, null), "anaes")).Errors);
        Assert.Contains("Give mL in (positive) or out (negative), up to 10 000.", await icu.FluidAsync(stay.Id, new(0, "x"), "nurse"));
        Assert.Empty(await icu.FluidAsync(stay.Id, new(1000, "IV fluids"), "nurse"));
        Assert.Empty(await icu.FluidAsync(stay.Id, new(-400, "Urine"), "nurse"));
        var row = Assert.Single(await icu.BoardAsync(), x => x.Stay.Id == stay.Id);
        Assert.Equal((9, 600), (row.Latest!.Total, row.BalanceToday));
        Assert.Contains("Say where the patient went (ward, hospital, home).", await icu.DischargeAsync(stay.Id, false, null, "anaes"));
        Assert.Empty(await icu.DischargeAsync(stay.Id, false, "Ward 4", "anaes"));
        Assert.DoesNotContain(await icu.BoardAsync(), x => x.Stay.Id == stay.Id);
    }

    [Fact]
    public async Task Oncology_needs_a_second_check_and_mental_health_tracks_reviews()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var today = NzTime.Today(h.Clock);
        var pt = await PatientAsync(sp, "Onctest", BirthSex.Female);
        var onc = sp.GetRequiredService<OncologyService>();
        Assert.Contains("A regimen has 1 to 12 drugs.", (await onc.SaveRegimenAsync(new(null, "Empty", null, 4, 21, true, []), "admin")).Errors);
        var (reg, er) = await onc.SaveRegimenAsync(new(null, "AC", "Breast", 4, 21, true, [new("Doxorubicin", 60, true, "IV", "1"), new("Cyclophosphamide", 600, true, "IV", "1")]), "admin");
        Assert.Empty(er);
        var (plan, ep) = await onc.PlanAsync(new(pt, reg!.Id, "Adjuvant", 165, 70m, today), "drone");
        Assert.Empty(ep);
        Assert.Equal(1.79m, plan!.BodySurfaceArea);
        Assert.Contains("A second clinician must check the plan before the first cycle.", await onc.CycleAsync(plan.Id, new(1, today, CycleStatus.Given, 100, 0, null, null), "nurse"));
        Assert.Contains("A second clinician must check the plan.", await onc.ApproveAsync(plan.Id, "DRONE"));
        Assert.Empty(await onc.ApproveAsync(plan.Id, "drtwo"));
        Assert.Contains("Say why the cycle was delayed, reduced or left out.", await onc.CycleAsync(plan.Id, new(1, today, CycleStatus.Reduced, 80, 2, "Neutropenia", null), "nurse"));
        Assert.Empty(await onc.CycleAsync(plan.Id, new(1, today, CycleStatus.Given, 100, 0, null, null), "nurse"));
        Assert.Contains("That cycle is already recorded.", await onc.CycleAsync(plan.Id, new(1, today, CycleStatus.Given, 100, 0, null, null), "nurse"));
        var due = Assert.Single(await onc.DueAsync(), x => x.Plan.Id == plan.Id);
        Assert.Equal((2, today.AddDays(21)), (due.Next, due.Due));
        Assert.Contains("Patients have plans on this regimen, so it can't change. Save it under a new name.",
            (await onc.SaveRegimenAsync(new(reg.Id, "AC", "Breast", 6, 21, true, [new("Doxorubicin", 60, true, "IV", "1")]), "admin")).Errors);
        Assert.Contains("Give the reason for stopping.", await onc.StopAsync(plan.Id, null, "drone"));
        Assert.Empty(await onc.StopAsync(plan.Id, "Patient choice", "drone"));
        Assert.Empty((await onc.MdtAsync(new(pt, today, "Breast", "Adjuvant treatment?", null, null), "drone")).Errors);
        Assert.Single(await onc.MdtsAsync(pt));

        var mh = sp.GetRequiredService<MentalHealthService>();
        var mp = await PatientAsync(sp, "Mhtest", BirthSex.Male);
        Assert.Contains("Compulsory status needs the date it must be reviewed by.", (await mh.OpenAsync(new(mp, today, "Acute", "Section 30", null, ObservationLevel.General, null), "nurse")).Errors);
        var (epi, ee) = await mh.OpenAsync(new(mp, today, "Acute", "Section 30", today.AddDays(3), ObservationLevel.Intermittent, "Key"), "nurse");
        Assert.Empty(ee);
        Assert.Contains("High risk needs a safety plan.", await mh.RiskAsync(epi!.Id, new("High", "Low", "Low", null, today.AddDays(7)), "nurse"));
        Assert.Empty(await mh.RiskAsync(epi.Id, new("High", "Low", "Low", "Observe hourly", today), "nurse"));
        Assert.Equal(20, (await mh.HonosAsync(epi.Id, new([2, 3, 1, 0, 1, 2, 3, 2, 2, 1, 1, 2], "Admission"), "nurse")).Total);
        Assert.Contains("Choose Admission, Review or Discharge.", (await mh.HonosAsync(epi.Id, new([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], "Later"), "nurse")).Errors);
        var now = h.Clock.GetUtcNow();
        Assert.Empty(await mh.LeaveAsync(epi.Id, new(now.AddHours(-5), now.AddHours(-1), "Escorted"), "nurse"));
        var row = Assert.Single(await mh.CaseloadAsync(), x => x.Episode.Id == epi.Id);
        Assert.Contains("Legal status review due this week", row.Due);
        Assert.Contains("Not back from leave on time", row.Due);
        Assert.Contains("Record the return from leave first.", await mh.CloseAsync(epi.Id, "Discharged", "nurse"));
        var leave = (await mh.ForPatientAsync(mp)).Single().Leave.Single();
        Assert.Empty(await mh.ReturnAsync(leave.Id, "Back", "nurse"));
        Assert.Empty(await mh.CloseAsync(epi.Id, "Discharged home", "nurse"));
        Assert.DoesNotContain(await mh.CaseloadAsync(), x => x.Episode.Id == epi.Id);
    }
}
