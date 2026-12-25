using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Medicine;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.71.0 Medical specialties 2: renal sums, blood compatibility, cardiology and medicine scores, and the services.</summary>
public sealed class MedicineTests
{
    [Fact]
    public void Renal_blood_and_scores_maths()
    {
        Assert.Equal(68.2m, MedicineMaths.Urr(24.5m, 7.8m));
        Assert.Equal(1.33m, MedicineMaths.KtV(24.5m, 7.8m, 240, 2.0m, 72.6m));
        Assert.Equal(0m, MedicineMaths.KtV(0, 5, 240, 2, 70));
        Assert.Equal(["Weight gain between sessions over 4%", "URR under 65%", "Kt/V under 1.2", "High blood pressure before dialysis", "Low blood pressure after dialysis"],
            MedicineMaths.SessionWarnings(72.5m, 72.6m, 76.1m, 73.0m, 58m, 1.0m, 184, 86));
        Assert.Contains("Finished more than 1 kg below dry weight – review dry weight", MedicineMaths.SessionWarnings(72.5m, null, 73m, 71m, null, null, null, null));

        Assert.Null(MedicineMaths.ParseGroup("C Pos"));
        Assert.True(MedicineMaths.Compatible(BloodProduct.RedCells, "AB Pos", "O Neg"));
        Assert.True(MedicineMaths.Compatible(BloodProduct.RedCells, "A Pos", "A Neg"));
        Assert.False(MedicineMaths.Compatible(BloodProduct.RedCells, "A Neg", "A Pos")); // RhD
        Assert.False(MedicineMaths.Compatible(BloodProduct.RedCells, "O Pos", "A Pos"));
        Assert.False(MedicineMaths.Compatible(BloodProduct.RedCells, "B Pos", "AB Pos"));
        Assert.True(MedicineMaths.Compatible(BloodProduct.Plasma, "O Pos", "A Neg"));
        Assert.True(MedicineMaths.Compatible(BloodProduct.Plasma, "AB Neg", "AB Pos"));
        Assert.False(MedicineMaths.Compatible(BloodProduct.Plasma, "A Pos", "O Pos"));
        Assert.False(MedicineMaths.Compatible(BloodProduct.Platelets, "O Neg", "O Pos"));
        Assert.True(MedicineMaths.Compatible(BloodProduct.Platelets, "O Pos", "A Neg"));
        Assert.Equal(["Temperature rise – possible reaction: stop and check", "Pulse up 30 or more", "Blood pressure fall", "Fast breathing"],
            MedicineMaths.ReactionSigns(36.8m, 80, 125, 38.4m, 112, 92, 32));
        Assert.Empty(MedicineMaths.ReactionSigns(36.8m, 80, 125, 37.1m, 88, 120, 16));

        Assert.Equal(3, MedicineMaths.Cha2ds2Vasc(true, true, 70, false, false, false, false).Score);
        Assert.Contains("not usually", MedicineMaths.Cha2ds2Vasc(false, false, 50, false, false, false, true).Advice, StringComparison.Ordinal); // female alone
        Assert.Equal(9, MedicineMaths.Cha2ds2Vasc(true, true, 80, true, true, true, true).Score);
        Assert.Equal(3, MedicineMaths.HasBled(true, false, false, false, true, false, 70, false, false).Score);
        Assert.Equal((5, "Moderate risk: admit for observation and testing."), (MedicineMaths.Heart(1, 1, 50, 1, 1).Score, MedicineMaths.Heart(1, 1, 50, 1, 1).Advice));
        Assert.Contains("ICD", MedicineMaths.ProcedureWarnings(CardTestKind.Echo, 30, null)[0], StringComparison.Ordinal);

        Assert.Equal(3m, MedicineMaths.Curb65(true, 8, 32, 120, 80, 50).Value);
        Assert.Equal(6m, MedicineMaths.Abcd2(70, 150, 85, true, false, 90, false).Value);
        var cp = MedicineMaths.ChildPugh(40, 30, 1.9m, 1, 0);
        Assert.Equal((9m, "Class B"), (cp.Value, cp.Result));
        Assert.Equal(5m, MedicineMaths.ChildPugh(20, 40, 1.0m, 0, 0).Value);
        Assert.Equal(86m, MedicineMaths.Egfr(88.4m, 60, false).Value); // creatinine 1.0 mg/dL, man of 60
        Assert.Equal(6m, MedicineMaths.Egfr(612, 70, true).Value);
        Assert.Equal(4.5m, MedicineMaths.WellsPe(true, false, true, false, false, false, false).Value);
    }

    private static async Task<Guid> PatientAsync(IServiceProvider sp, string family, BirthSex sex) => (await PatientMrnAsync(sp, family, sex)).Id;

    private static async Task<(Guid Id, string Mrn)> PatientMrnAsync(IServiceProvider sp, string family, BirthSex sex)
    {
        var p = (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration(family, "Test", new DateOnly(1950, 5, 6), sex, ConfirmedNotDuplicate: true), "reception")).Patient!;
        return (p.Id, p.Mrn);
    }

    [Fact]
    public async Task Renal_and_blood_bank_services()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var today = NzTime.Today(h.Clock);
        var pid = await PatientAsync(sp, "Rentest", BirthSex.Male);
        var ren = sp.GetRequiredService<RenalService>();
        Assert.Contains("Days are Mon, Tue, Wed, Thu, Fri, Sat or Sun, separated by commas.", (await ren.SaveAsync(new(pid, DialysisModality.Haemodialysis, "Fistula", 70, "Monday", null, null, null, RenalStatus.Active), "nurse")).Errors);
        var (rp, e) = await ren.SaveAsync(new(pid, DialysisModality.Haemodialysis, "Fistula", 70, "Fri,Mon,Wed", "AM", "C1", null, RenalStatus.Active), "nurse");
        Assert.Empty(e);
        Assert.Equal("Mon,Wed,Fri", rp!.Days);
        Assert.Contains("Post-dialysis urea must be lower than pre-dialysis urea.", (await ren.SessionAsync(rp.Id, new(today, null, 72, 70, 240, null, null, 10, 12, null), "nurse")).Errors);
        var (s, es) = await ren.SessionAsync(rp.Id, new(today, null, 72, 70, 240, 130, 120, 24.5m, 7.8m, null), "nurse");
        Assert.Empty(es);
        Assert.Equal(68.2m, s!.Urr);
        Assert.Contains("A session is already recorded for that day.", (await ren.SessionAsync(rp.Id, new(today, null, 72, 70, 240, null, null, null, null, null), "nurse")).Errors);
        Assert.Single(await ren.DayAsync(today), x => x.Patient.Id == rp.Id); // has a session today whatever the weekday

        var bb = sp.GetRequiredService<BloodBankService>();
        var (bp, mrn) = await PatientMrnAsync(sp, "Bbtest", BirthSex.Female);
        var o = (await bb.ReceiveAsync(new("U-0001", BloodProduct.RedCells, "O Neg", today.AddDays(10)), "lab")).Unit!;
        var a = (await bb.ReceiveAsync(new("U-0002", BloodProduct.RedCells, "A Pos", today.AddDays(10)), "lab")).Unit!;
        Assert.Contains("This unit number is already in stock records.", (await bb.ReceiveAsync(new("u-0001", BloodProduct.RedCells, "O Neg", today.AddDays(10)), "lab")).Errors);
        Assert.Contains("No group and screen for this patient.", (await bb.IssueAsync(new(bp, o.Id, "Anaemia"), "lab")).Errors);
        Assert.Empty((await bb.GroupAsync(new(bp, "O Pos", false, null, h.Clock.GetUtcNow().AddHours(-1), null), "lab")).Errors);
        var (units, problem) = await bb.CompatibleAsync(bp, BloodProduct.RedCells);
        Assert.Null(problem);
        Assert.Equal([o.Id], units.Select(u => u.Id));
        Assert.Contains("This unit is not compatible with the patient's blood group.", (await bb.IssueAsync(new(bp, a.Id, "Anaemia"), "lab")).Errors);
        var (t, ei) = await bb.IssueAsync(new(bp, o.Id, "Anaemia"), "lab");
        Assert.Empty(ei);
        Assert.Contains("A second person must do the bedside check.", await bb.StartAsync(t!.Id, new("NURSE", mrn, "U-0001"), "nurse"));
        Assert.Contains("The patient number read does not match this patient – stop and check.", await bb.StartAsync(t.Id, new("nurse2", "ZZZ9999", "U-0001"), "nurse"));
        Assert.Contains("The unit number read does not match the issued unit – stop and check.", await bb.StartAsync(t.Id, new("nurse2", mrn.ToLowerInvariant(), "U-0002"), "nurse"));
        Assert.Empty(await bb.StartAsync(t.Id, new("nurse2", mrn.ToLowerInvariant(), "u-0001"), "nurse"));
        Assert.Empty((await bb.ObserveAsync(t.Id, new("Before", 36.8m, 80, 125, 16), "nurse")).Errors);
        var (obs, _) = await bb.ObserveAsync(t.Id, new("15 minutes", 38.6m, 115, 90, 24), "nurse");
        Assert.Contains("Temperature rise", obs!.Warnings, StringComparison.Ordinal);
        Assert.Contains("Say why the transfusion was stopped.", await bb.FinishAsync(t.Id, new(false, 60, null, null), "nurse"));
        Assert.Empty(await bb.FinishAsync(t.Id, new(false, 60, "Fever and rigors", "Stopped at 15 minutes; doctor informed"), "nurse"));
        Assert.Empty(await bb.ActiveAsync());
        // A later sample with another group blocks issue (wrong blood in tube).
        Assert.Empty((await bb.GroupAsync(new(bp, "A Pos", false, null, h.Clock.GetUtcNow(), null), "lab")).Errors);
        Assert.Contains("Blood group differs", (await bb.CompatibleAsync(bp, BloodProduct.RedCells)).Problem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cardiology_and_medicine_scores_are_kept()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var today = NzTime.Today(h.Clock);
        var pid = await PatientAsync(sp, "Cardtest", BirthSex.Female);
        var card = sp.GetRequiredService<CardiologyService>();
        var (p, e) = await card.ProcedureAsync(new(pid, CardTestKind.Ecg, today, "Atrial fibrillation", null, "AF 110", null), "dr");
        Assert.Empty(e);
        Assert.Contains("CHA₂DS₂-VASc", p!.Warnings, StringComparison.Ordinal);
        Assert.Contains("Give the findings.", (await card.ProcedureAsync(new(pid, CardTestKind.Echo, today, null, 40, " ", null), "dr")).Errors);
        var (d, ed) = await card.DeviceAsync(new(null, pid, "Pacemaker", "M", "X", "S1", today.AddMonths(-12).AddDays(5), true, 12, null, true, null), "dr");
        Assert.Empty(ed);
        Assert.Single(await card.DevicesDueAsync(30));
        Assert.Empty(await card.CheckedAsync(d!.Id, today, "dr"));
        Assert.Empty(await card.DevicesDueAsync(30));
        var (s, es) = await card.ScoreAsync(new(pid, "Cha2ds2Vasc", new() { ["chf"] = "true" }), "dr"); // age 76 at the test date → 2 + female 1 + chf 1
        Assert.Empty(es);
        Assert.Equal(4, s!.Score);
        Assert.Contains("Choose CHA₂DS₂-VASc, HAS-BLED or HEART.", (await card.ScoreAsync(new(pid, "Nope", []), "dr")).Errors);

        var med = sp.GetRequiredService<MedicineScoreService>();
        Assert.Contains("Give: creatinine.", (await med.ScoreAsync(new(pid, "Egfr", []), "dr")).Errors);
        var (m, em) = await med.ScoreAsync(new(pid, "Egfr", new() { ["creatinine"] = "150" }), "dr");
        Assert.Empty(em);
        Assert.StartsWith("G3", m!.Result.Split('(')[1], StringComparison.Ordinal);
        Assert.Single(await med.ForPatientAsync(pid));
    }
}
