using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Safety;
using BrightPAS.Modules.Theatre;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Tests;

/// <summary>0.84.0 Clinical safety. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class SafetyTests
{
    [Fact]
    public async Task Reconciliation_needs_a_decision_for_every_home_medicine_and_discharge_updates_the_list()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<MedRecService>();
        Assert.Empty(await svc.SaveHomeMedAsync(new(null, p.Id, "Metformin", "500 mg", "oral", "twice daily", MedSource.Patient, new DateOnly(2026, 11, 8), null), "nurse"));
        Assert.Empty(await svc.SaveHomeMedAsync(new(null, p.Id, "Aspirin", "100 mg", "oral", "daily", MedSource.GeneralPractice, null, null), "nurse"));
        Assert.Contains("future", (await svc.SaveHomeMedAsync(new(null, p.Id, "Cilazapril", null, null, null, MedSource.Patient, new DateOnly(2026, 11, 20), null), "nurse"))[0], StringComparison.Ordinal);
        var import = await svc.ImportAsync("patient,medicine,dose,route,frequency,source,last taken\nZSC21TN,Atorvastatin,40 mg,oral,night,Pharmacy,2026-11-07\nZZZ0000,Nothing,,,,,\nZSC21TN,Metformin,500 mg,,,,", "pharmacist");
        Assert.Equal(1, import.Added);
        Assert.Single(import.Errors);

        var view = await svc.ViewAsync(p.Id);
        Assert.Equal(3, view!.HomeMeds.Count);
        Assert.Contains("Not yet reconciled on admission.", view.Gaps);

        var meds = view.HomeMeds;
        var metformin = meds.Single(m => m.Medicine == "Metformin"); var aspirin = meds.Single(m => m.Medicine == "Aspirin"); var statin = meds.Single(m => m.Medicine == "Atorvastatin");
        var (none, errors) = await svc.CompleteAsync(new(p.Id, RecStage.Admission, [], null,
            [new(metformin.Id, "Metformin", null, RecDecision.Withhold, null), new(aspirin.Id, "Aspirin", null, RecDecision.Continue, null)]), "drjones");
        Assert.Null(none);
        Assert.Contains(errors, e => e.Contains("source", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.StartsWith("Atorvastatin", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("reason to withhold", StringComparison.Ordinal));

        var (id, ok) = await svc.CompleteAsync(new(p.Id, RecStage.Admission, ["Patient", "GP practice"], null,
            [new(metformin.Id, "Metformin", null, RecDecision.Withhold, "Fasting for surgery"), new(aspirin.Id, "Aspirin", null, RecDecision.Continue, null), new(statin.Id, "Atorvastatin", null, RecDecision.Continue, null)]), "drjones");
        Assert.Empty(ok);
        Assert.NotNull(id);

        // Gaps against the chart are shown, not fixed.
        var adm = await scope.ServiceProvider.GetRequiredService<MrecDbContext>().Reconciliations.Include(r => r.Items).AsNoTracking().SingleAsync();
        var gaps = MedRecService.Gaps((await svc.HomeMedsAsync(p.Id)).ToList(), ["Aspirin 100 mg", "Metformin 500 mg", "Paracetamol 1 g"], adm);
        Assert.Contains("Atorvastatin: to continue, but not charted.", gaps);
        Assert.Contains("Paracetamol 1 g: charted but not on the home list – new medicine?", gaps);
        Assert.Contains("Metformin: marked withhold, but still charted.", gaps);

        var (_, dis) = await svc.CompleteAsync(new(p.Id, RecStage.Discharge, ["Patient"], null,
            [new(metformin.Id, "Metformin", "1 g", RecDecision.Change, "HbA1c high"), new(aspirin.Id, "Aspirin", null, RecDecision.Stop, "Bleeding risk"), new(statin.Id, "Atorvastatin", null, RecDecision.Continue, null),
             new(null, "Paracetamol", "1 g four times a day", RecDecision.New, null)]), "drjones");
        Assert.Empty(dis);
        var after = await svc.HomeMedsAsync(p.Id);
        Assert.False(after.Single(m => m.Medicine == "Aspirin").IsActive);
        Assert.Equal("1 g", after.Single(m => m.Medicine == "Metformin").Dose);
        Assert.Contains(after, m => m.Medicine == "Paracetamol" && m.IsActive);
        var list = await svc.DischargeListAsync(p.Id);
        Assert.Equal("Keep taking: Atorvastatin 40 mg", list[0]);
        Assert.Contains("Stopped: Aspirin 100 mg – Bleeding risk", list);
        var report = await svc.ReportAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        Assert.Equal((1, 1, 1, 1, 1, 1, 1), (report.Admissions, report.Discharges, report.Changed, report.Stopped, report.Withheld, report.New, report.SingleSource));
    }

    [Fact]
    public async Task Screening_is_private_and_high_risk_needs_a_referral()
    {
        Assert.Contains(SafeguardingService.Validate(new(Guid.Empty, ScreenKind.FamilyViolence, false, null, false, RiskLevel.None, null, null)), e => e.Contains("why it wasn't asked", StringComparison.Ordinal));
        Assert.Contains(SafeguardingService.Validate(new(Guid.Empty, ScreenKind.FamilyViolence, true, null, true, RiskLevel.High, ["Safety plan"], null)), e => e.Contains("referral", StringComparison.Ordinal));
        Assert.Contains(SafeguardingService.Validate(new(Guid.Empty, ScreenKind.FamilyViolence, true, null, false, RiskLevel.Low, null, null)), e => e.Contains("only recorded", StringComparison.Ordinal));
        Assert.Empty(SafeguardingService.Validate(new(Guid.Empty, ScreenKind.ChildProtection, true, null, true, RiskLevel.High, ["Oranga Tamariki"], "x")));

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<SafeguardingService>();
        var (id, errors) = await svc.RecordAsync(new(p.Id, ScreenKind.FamilyViolence, true, null, true, RiskLevel.Medium, ["Safety plan", "Social work"], "Partner controls money."), "nurse");
        Assert.Empty(errors);
        var cipherText = (await scope.ServiceProvider.GetRequiredService<SgDbContext>().Screenings.AsNoTracking().SingleAsync()).NotesCipher!;
        Assert.DoesNotContain("money", System.Text.Encoding.UTF8.GetString(cipherText), StringComparison.Ordinal);
        Assert.Equal("Partner controls money.", (await svc.ForPatientAsync(p.Id, "lead")).Single().Notes);
        var alert = await scope.ServiceProvider.GetRequiredService<PatientsDbContext>().Alerts.AsNoTracking().SingleAsync(a => a.PatientId == p.Id);
        Assert.Equal(SafeguardingService.AlertText, alert.Description);
        Assert.DoesNotContain("violence", alert.Description, StringComparison.OrdinalIgnoreCase);
        var report = await svc.ReportAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        Assert.Equal((1, 0, 1), (report.Screened, report.NotAsked, report.Disclosed));
    }

    [Fact]
    public async Task Restraint_needs_less_restrictive_options_timed_checks_and_a_debrief()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<RestraintService>();
        var (none, errors) = await svc.StartAsync(new(p.Id, RestraintKind.Physical, "Surgical ward", "Pulling at lines", "", ""), "nurse");
        Assert.Null(none);
        Assert.Equal(2, errors.Count);
        var (id, ok) = await svc.StartAsync(new(p.Id, RestraintKind.Physical, "Surgical ward", "Pulling at lines after anaesthetic", "Reassurance, whānau at bedside", "Dr Hall"), "nurse");
        Assert.Empty(ok);
        Assert.Contains("already has an open event", (await svc.StartAsync(new(p.Id, RestraintKind.Physical, "Surgical ward", "x", "y", "z"), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Contains("isn't right", (await svc.CheckAsync(id!.Value, new(true, false, true, null), "nurse"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.CheckAsync(id.Value, new(true, true, true, null), "nurse"));
        h.Clock.Advance(TimeSpan.FromMinutes(20));
        Assert.True((await svc.ListAsync(true, null, null)).Single().CheckOverdue);
        Assert.Contains("after the event ends", (await svc.DebriefAsync(id.Value, "x", "nurse"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.EndAsync(id.Value, new("Settled", false), "nurse"));
        var ended = (await svc.ListAsync(true, null, null)).Single();
        Assert.True(ended.DebriefDue);
        Assert.Equal(20, ended.Minutes);
        Assert.Empty(await svc.DebriefAsync(id.Value, "Patient remembers little; family glad to stay.", "charge"));
        Assert.Empty(await svc.ListAsync(true, null, null));
        var r = await svc.ReportAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        Assert.Equal((1, 20, 0), (r.Events, r.TotalMinutes, r.DebriefsMissing));
    }

    [Fact]
    public async Task Photos_lose_location_data_are_encrypted_and_are_only_withdrawn()
    {
        // A tiny JPEG with an EXIF (APP1) block that holds "GPS".
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46, 0xFF, 0xE1, 0x00, 0x07, (byte)'G', (byte)'P', (byte)'S', 0x00, 0x00, 0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0xFF, 0xD9];
        var clean = ClinicalPhotoService.StripJpeg(jpeg)!;
        Assert.DoesNotContain("GPS", System.Text.Encoding.ASCII.GetString(clean), StringComparison.Ordinal);
        Assert.Equal(jpeg.Length - 9, clean.Length);
        Assert.Null(ClinicalPhotoService.Sniff("GIF89a..."u8.ToArray()));

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<ClinicalPhotoService>();
        var (wound, we) = await svc.SaveWoundAsync(new(null, p.Id, PhotoKind.PressureInjury, "Sacrum", "Stage 2", new DateOnly(2026, 11, 2), null), "nurse");
        Assert.Empty(we);
        Assert.Contains("Only JPEG or PNG", (await svc.UploadAsync(new(p.Id, wound, PhotoKind.PressureInjury, "Sacrum", PhotoConsent.Verbal, 30, 20, 2, null), "GIF89a..."u8.ToArray(), "nurse")).Errors[0], StringComparison.Ordinal);
        var (first, fe) = await svc.UploadAsync(new(p.Id, wound, PhotoKind.PressureInjury, "Sacrum", PhotoConsent.Verbal, 30, 20, 2, null), jpeg, "nurse");
        Assert.Empty(fe);
        h.Clock.Advance(TimeSpan.FromDays(7));
        Assert.Empty((await svc.UploadAsync(new(p.Id, wound, PhotoKind.PressureInjury, "Sacrum", PhotoConsent.Verbal, 20, 15, 1, null), jpeg, "nurse")).Errors);
        var stored = await scope.ServiceProvider.GetRequiredService<CphDbContext>().Photos.AsNoTracking().FirstAsync(x => x.Id == first);
        Assert.NotEqual(clean, stored.Cipher);
        Assert.Equal(clean, (await svc.OpenAsync(first!.Value, "drjones"))!.Value.Data);
        var all = await svc.ForPatientAsync(p.Id);
        Assert.Equal("Getting smaller", all.Wounds.Single().Trend);
        Assert.Equal(600m, all.Photos.Single(x => x.Id == first).AreaMm2);
        Assert.Contains("reason", (await svc.WithdrawAsync(first.Value, null, "admin"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.WithdrawAsync(first.Value, "Wrong patient", "admin"));
        Assert.Null(await svc.OpenAsync(first.Value, "drjones"));
        Assert.Equal(2, (await svc.ForPatientAsync(p.Id)).Photos.Count);
    }

    [Fact]
    public async Task Utilisation_measures_lists_and_suggests_an_order()
    {
        var s = new TheatreSession { Date = new DateOnly(2026, 11, 2), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(12, 0) };
        TheatreBooking Case(int order, int mins, TimeOnly? i, TimeOnly? o, BookingStatus st = BookingStatus.Discharged) =>
            new() { SessionId = s.Id, Order = order, DurationMinutes = mins, TheatreIn = i, TheatreOut = o, Status = st, StatusAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.FromHours(13)) };
        var use = TheatreUtilService.Measure(s, "Theatre 1", "Dr Hall", [Case(1, 60, new(8, 25), new(9, 25)), Case(2, 90, new(9, 45), new(11, 15)), Case(3, 60, new(11, 30), new(12, 20)), Case(4, 30, null, null, BookingStatus.Cancelled)], 15, 10);
        Assert.Equal((240, 210, 180, 75), (use.Scheduled, use.Booked, use.Used, use.Percent));
        Assert.Equal((15, 20, 60, 18, 3, 1), (use.LateStart, use.Overrun, use.Unused, use.AverageTurnaround, use.Cases, use.CancelledOnDay));

        Assert.Equal(0, TheatreUtilService.Rank(40, [new PatientAlert { Description = "Latex allergy", RecordedBy = "x", Type = AlertType.Allergy }], AnaestheticType.General).Rank);
        Assert.Equal(90, TheatreUtilService.Rank(8, [new PatientAlert { Description = "MRSA", RecordedBy = "x", Type = AlertType.Infection }], AnaestheticType.General).Rank);
        Assert.Equal(10, TheatreUtilService.Rank(8, [], AnaestheticType.Local).Rank);

        await using var h = new ModulesHost();
        var adult = await h.PatientAsync();
        var child = await h.PatientAsync("Tane", "Rewi", null, new DateOnly(2018, 3, 1));
        await using var scope = h.Scope();
        var th = scope.ServiceProvider.GetRequiredService<TheatreDbContext>();
        var list = new TheatreSession { Date = new DateOnly(2026, 11, 10), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0), LocationId = Guid.NewGuid(), SurgeonId = Guid.NewGuid() };
        th.Sessions.Add(list);
        var b1 = new TheatreBooking { SessionId = list.Id, PatientId = adult.Id, Order = 1, Procedure = "Gastroscopy", DurationMinutes = 20, Anaesthetic = AnaestheticType.Sedation };
        var b2 = new TheatreBooking { SessionId = list.Id, PatientId = child.Id, Order = 2, Procedure = "Grommets", DurationMinutes = 30, Anaesthetic = AnaestheticType.General };
        th.Bookings.AddRange(b1, b2);
        await th.SaveChangesAsync();
        var svc = scope.ServiceProvider.GetRequiredService<TheatreUtilService>();
        var sug = (await svc.SuggestAsync(list.Id))!;
        Assert.True(sug.Changed);
        Assert.Equal(b2.Id, sug.Cases[0].BookingId);
        Assert.StartsWith("Child", sug.Cases[0].Reason, StringComparison.Ordinal);
        Assert.Equal(5, sug.PredictedOverrun); // 30 + 20 + 15 turnaround = 65 min in a 60 min list
        Assert.Contains("every case", (await svc.ApplyOrderAsync(list.Id, [b2.Id], "manager"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.ApplyOrderAsync(list.Id, [b2.Id, b1.Id], "manager"));
        Assert.False((await svc.SuggestAsync(list.Id))!.Changed);
        Assert.Contains("Say what", (await svc.RecordDelayAsync(new(list.Id, null, 10, DelayReason.Other, null), "nurse"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.RecordDelayAsync(new(list.Id, b2.Id, 10, DelayReason.PatientNotReady, null), "nurse"));
    }
}
