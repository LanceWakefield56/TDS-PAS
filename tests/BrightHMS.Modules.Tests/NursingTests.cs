using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightHMS.Core;
using BrightHMS.Core.Data;
using BrightHMS.Core.Organisation;
using BrightHMS.Modules.Emr;
using BrightHMS.Modules.Nursing;
using BrightHMS.Modules.Patients;
using BrightHMS.Modules.Rostering;
using BrightHMS.Modules.Theatre;

namespace BrightHMS.Modules.Tests;

/// <summary>0.39.0 Nursing workforce and ward care: staffing numbers from the lists against the roster (leave, skills, out-of-date records), handover
/// rules, food orders and the kitchen sheet, discharge delays and capacity, pathway versions/approval/marking/variance, staff records with leap-year
/// expiry, audited staff health, equipment loans and patient merge.</summary>
public sealed class NursingTests
{
    private static readonly DateOnly Day = new(2026, 11, 10); // a Tuesday; nothing depends on the weekday

    private static async Task<(Guid Session, Guid Booking)> ListAsync(IServiceProvider sp, Guid patientId, DateOnly date, AnaestheticType anaesthetic, int minutes = 60,
        SessionType type = SessionType.Surgical, bool anaesthetist = true, string procedure = "Arthroscopy left knee", Guid? sessionId = null)
    {
        var th = sp.GetRequiredService<TheatreService>();
        if (sessionId is null)
        {
            var loc = await sp.GetRequiredService<PasDbContext>().Locations.FirstAsync(l => l.Code == "TH1");
            var (session, err) = await th.CreateSessionAsync(new(loc.Id, date, new(8, 0), new(12, 0), type, Doc.Id("Dr Ben Hall"), anaesthetist ? Doc.Id("Dr Kate Ford") : null, null), "rec");
            Assert.Null(err);
            sessionId = session!.Id;
        }
        var b = await th.BookAsync(new(sessionId.Value, patientId, procedure, Laterality.Left, minutes, anaesthetic, null, true, PaymentType.SelfFunded), "rec");
        Assert.True(b.Booking is not null, string.Join("; ", b.Errors));
        return (sessionId.Value, b.Booking!.Id);
    }

    private static async Task<Guid> StaffAsync(IServiceProvider sp, string name, StaffRole role, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var db = sp.GetRequiredService<RosterDbContext>();
        var m = new StaffMember { Name = name, Role = role, ContractedHours = 32 };
        db.Staff.Add(m);
        db.Shifts.Add(new Shift { StaffId = m.Id, Date = date, Start = start, End = end, CreatedBy = "rm" });
        await db.SaveChangesAsync();
        return m.Id;
    }

    [Fact]
    public async Task Staffing_works_out_nurses_needed_from_the_list_and_compares_with_the_roster()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await h.PatientAsync();
        var (_, booking) = await ListAsync(sp, p.Id, Day, AnaestheticType.General);
        var svc = sp.GetRequiredService<StaffingService>();

        var plan = Assert.Single(await svc.PlansAsync(Day));
        // Admit 60 min before 08:00; theatre 08:00–09:00; stage 1 45 min; stage 2 90 min → expected home 11:15.
        Assert.Equal((new TimeOnly(7, 0), new TimeOnly(8, 0), new TimeOnly(9, 0), new TimeOnly(9, 45), new TimeOnly(11, 15)),
            (plan.Admit, plan.TheatreStart, plan.TheatreEnd, plan.Stage1End, plan.ExpectedDischarge));
        Assert.Equal(46, plan.Age);

        // Nobody rostered: short all day and told so.
        var day = await svc.DayAsync(Day);
        Assert.Contains(day.Warnings, w => w.Contains("No one is rostered", StringComparison.Ordinal));
        var eight = day.Slots.Single(s => s.Start == new TimeOnly(8, 0));
        Assert.Equal((2m, 2, 0, 1), (eight.TheatreNurses, eight.NursesNeeded, eight.NursesRostered, eight.TechniciansNeeded));
        var recovery = day.Slots.Single(s => s.Start == new TimeOnly(9, 0));
        Assert.Equal(1m, recovery.RecoveryNurses); // 1:1 after a general anaesthetic
        Assert.Equal(3, recovery.NursesNeeded);    // theatre still running (session to 12:00) + recovery

        // Two nurses and a technician rostered; one more nurse is on approved leave and is not counted.
        await StaffAsync(sp, "Nurse A", StaffRole.Nurse, Day, new(7, 0), new(15, 30));
        await StaffAsync(sp, "Nurse B", StaffRole.Nurse, Day, new(7, 0), new(15, 30));
        await StaffAsync(sp, "AT C", StaffRole.AnaestheticTechnician, Day, new(7, 30), new(12, 30));
        var away = await StaffAsync(sp, "Nurse D", StaffRole.Nurse, Day, new(7, 0), new(15, 30));
        var roster = sp.GetRequiredService<RosterDbContext>();
        roster.Leave.Add(new Leave { StaffId = away, From = Day, To = Day, Type = LeaveType.Annual, Status = LeaveStatus.Approved, RequestedBy = "d" });
        await roster.SaveChangesAsync();
        day = await svc.DayAsync(Day);
        Assert.Equal(2, day.Slots.Single(s => s.Start == new TimeOnly(8, 0)).NursesRostered);
        Assert.False(day.Slots.Single(s => s.Start == new TimeOnly(8, 0)).Short);
        Assert.True(day.Slots.Single(s => s.Start == new TimeOnly(9, 0)).Short);
        Assert.Contains(day.Warnings, w => w.StartsWith("Short of nurses 09:00–", StringComparison.Ordinal));
        Assert.DoesNotContain(day.Staff, s => s.Name == "Nurse D");

        // Extra care (nurse marks it) makes the ward time count 1.5 times; the nurse's expected time overrides the worked-out one.
        var ward = sp.GetRequiredService<WardService>();
        Assert.Empty(await ward.SaveDischargeAsync(new(booking, new TimeOnly(12, 0), true, null, null), "rn"));
        plan = Assert.Single(await svc.PlansAsync(Day));
        Assert.True(plan.ExtraCare && plan.ExpectedSet);
        Assert.Equal(new TimeOnly(12, 0), plan.ExpectedDischarge);
        day = await svc.DayAsync(Day);
        Assert.Equal(Math.Round(1.5m / 4m, 2), day.Slots.Single(s => s.Start == new TimeOnly(10, 0)).WardNurses);
    }

    private static async Task<Guid> ListSessionAsync(IServiceProvider sp, Guid bookingId) =>
        await sp.GetRequiredService<TheatreDbContext>().Bookings.Where(b => b.Id == bookingId).Select(b => b.SessionId).SingleAsync();

    [Fact]
    public async Task Staffing_checks_skills_and_out_of_date_records_of_people_rostered()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await h.PatientAsync();
        await ListAsync(sp, p.Id, Day, AnaestheticType.Sedation, 30, SessionType.Endoscopy, anaesthetist: false, procedure: "Colonoscopy");
        var a = await StaffAsync(sp, "Nurse A", StaffRole.Nurse, Day, new(7, 0), new(15, 30));
        var records = sp.GetRequiredService<StaffRecordsService>();
        var (bls, e1) = await records.SaveTypeAsync(new(null, "BLS", StaffItemCategory.Training, 12, "Nurse,AnaestheticTechnician", "Resuscitation", true), "rm");
        Assert.Empty(e1);
        var (sed, _) = await records.SaveTypeAsync(new(null, "Sedation competency", StaffItemCategory.Competency, 24, null, "Sedation", true), "rm");
        Assert.Contains("Unknown roster role", (await records.SaveTypeAsync(new(null, "X", StaffItemCategory.Other, null, "Pilot", null, true), "rm")).Errors.Single(), StringComparison.Ordinal);

        var day = await sp.GetRequiredService<StaffingService>().DayAsync(Day);
        Assert.Contains(day.Warnings, w => w == "No one rostered has a current Sedation record.");
        Assert.Contains(day.Warnings, w => w == "Nurse A: no BLS.");

        // BLS done 29 Feb 2024 expires 28 Feb 2025 (leap year) – out of date on the day; a current sedation competency clears that warning.
        var (old, errs) = await records.AddItemAsync(new(a, bls!.Id, new DateOnly(2024, 2, 29), null, "Course 1", 4, 120, null), "rm");
        Assert.Empty(errs);
        Assert.Equal(new DateOnly(2025, 2, 28), old!.ExpiresOn);
        Assert.Empty((await records.AddItemAsync(new(a, sed!.Id, new DateOnly(2026, 1, 15), null, null, null, null, null), "rm")).Errors);
        day = await sp.GetRequiredService<StaffingService>().DayAsync(Day);
        Assert.DoesNotContain(day.Warnings, w => w.Contains("Sedation", StringComparison.Ordinal));
        Assert.Contains(day.Warnings, w => w == "Nurse A: BLS expired 28 Feb 2025.");
        Assert.Equal(["Sedation"], day.Staff.Single().Skills);
        Assert.Equal("Nurse A", Assert.Single(await records.SkillOnShiftAsync(Day, "Sedation")).Name);

        var due = await records.DueAsync(true);
        Assert.Equal(("Nurse A", "BLS", "Overdue"), (due.Single().Staff, due.Single().Item, due.Single().State));
        Assert.NotNull((await records.AddItemAsync(new(a, bls.Id, new DateOnly(2026, 12, 1), null, null, null, null, null), "rm")).Errors.SingleOrDefault(e => e.Contains("future", StringComparison.Ordinal)));
        Assert.Empty((await records.AddItemAsync(new(a, bls.Id, new DateOnly(2026, 1, 20), null, null, 4, 150, null), "rm")).Errors);
        Assert.Empty(await records.DueAsync(true)); // expires 20 Jan 2027: 72 days away, more than the 60-day "due soon"
        h.Clock.Advance(TimeSpan.FromDays(20));
        Assert.Equal("DueSoon", (await records.DueAsync(true)).Single().State);
    }

    [Fact]
    public async Task Handover_entries_are_kept_acknowledged_by_someone_else_and_ongoing_ones_carry_forward()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await h.PatientAsync();
        var (_, booking) = await ListAsync(sp, p.Id, Day, AnaestheticType.General);
        var ward = sp.GetRequiredService<WardService>();
        Assert.Contains("Choose a patient", (await ward.AddHandoverAsync(new(null, null, Day, HandoverArea.Recovery, HandoverPriority.Routine, "x", null, null, null, false), "rn")).Errors.Single(), StringComparison.Ordinal);
        var (note, errors) = await ward.AddHandoverAsync(new(null, booking, Day, HandoverArea.Recovery, HandoverPriority.Urgent, "PONV, given ondansetron", "Knee scope", "Settling", "Review 15 min", true), "rn.amy");
        Assert.Empty(errors);
        Assert.Equal(p.Id, note!.PatientId); // patient taken from the booking
        Assert.Empty((await ward.AddHandoverAsync(new(null, null, Day, HandoverArea.Shift, HandoverPriority.Routine, "Recliner 4 broken", null, null, null, false), "rn.amy")).Errors);

        var sheet = await ward.SheetAsync(Day, "rn.ben");
        Assert.Equal(2, sheet.Unacknowledged);
        Assert.Single(sheet.ShiftNotes);
        Assert.Contains(sheet.Warnings, w => w.Contains("urgent", StringComparison.Ordinal));
        Assert.Equal("The nurse taking over acknowledges the handover, not the writer.", await ward.AcknowledgeAsync(note.Id, "rn.amy"));
        Assert.Null(await ward.AcknowledgeAsync(note.Id, "rn.ben"));
        sheet = await ward.SheetAsync(Day, "rn.ben");
        Assert.Equal(1, sheet.Unacknowledged);

        // Ongoing entry shows on a later sheet for the same patient until ended.
        await ListAsync(sp, p.Id, Day.AddDays(7), AnaestheticType.Local);
        Assert.Single((await ward.SheetAsync(Day.AddDays(7), "rn")).Patients.Single().Notes);
        Assert.Null(await ward.EndOngoingAsync(note.Id, "rn"));
        Assert.Empty((await ward.SheetAsync(Day.AddDays(7), "rn")).Patients.Single().Notes);
        Assert.Single(await ward.PatientHandoverAsync(p.Id));
    }

    [Fact]
    public async Task Food_orders_kitchen_sheet_allergies_and_previous_order_suggestion()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await h.PatientAsync();
        var patients = sp.GetRequiredService<PatientsDbContext>();
        patients.Alerts.Add(new PatientAlert { PatientId = p.Id, Type = AlertType.Allergy, Severity = AlertSeverity.Critical, Description = "Peanut – anaphylaxis", RecordedBy = "rn" });
        await patients.SaveChangesAsync();
        var (_, first) = await ListAsync(sp, p.Id, Day, AnaestheticType.General);
        var ward = sp.GetRequiredService<WardService>();
        Assert.Contains("Choose a diet from the list.", await ward.SaveDietAsync(new(first, "Pizza", null, null, false, null), "rn"));
        Assert.Contains("Unknown extra need \"Keto\" – put it in the notes.", await ward.SaveDietAsync(new(first, "Normal", ["Keto"], null, false, null), "rn"));
        Assert.Empty(await ward.SaveDietAsync(new(first, "Vegetarian", ["Gluten free", "Nut free"], "Tea, milk", true, null), "rn"));
        Assert.Equal("The patient is nil by mouth – clear that on the order first.", await ward.ServedAsync(first, "hca"));
        Assert.Empty(await ward.SaveDietAsync(new(first, "Vegetarian", ["Gluten free", "Nut free"], "Tea, milk", false, null), "rn"));
        Assert.Null(await ward.ServedAsync(first, "hca"));
        var row = Assert.Single(await ward.KitchenAsync(Day));
        Assert.Equal(("Vegetarian", "Gluten free, Nut free", true), (row.Diet, row.Extras, row.Served));
        Assert.Equal(["Peanut – anaphylaxis"], row.Allergies);

        // Next visit: no order yet, the last one is suggested; with the gate on, the handover sheet warns.
        await ListAsync(sp, p.Id, Day.AddDays(14), AnaestheticType.Local);
        var next = Assert.Single(await ward.KitchenAsync(Day.AddDays(14)));
        Assert.Null(next.Diet);
        Assert.Equal("Vegetarian, Gluten free,Nut free", next.PreviousDiet);
        var staffing = sp.GetRequiredService<StaffingService>();
        var s = await staffing.SettingsAsync();
        Assert.Empty(await staffing.SaveSettingsAsync(Input(s) with { DietOrderRequired = true }, "admin"));
        Assert.Contains((await ward.SheetAsync(Day.AddDays(14), "rn")).Warnings, w => w.StartsWith("No food and drink order", StringComparison.Ordinal));
        Assert.Contains("Ward places must be 1 to 100.", await staffing.SaveSettingsAsync(Input(s) with { WardPlaces = 0 }, "admin"));
    }

    private static SettingsInput Input(NursingSettings s) => new(s.TheatreNurses, s.AnaestheticTechnicians, s.Stage1PatientsPerNurse, s.SedationPatientsPerNurse, s.WardPatientsPerNurse,
        s.AdmitMinutesBefore, s.Stage1MinutesGeneral, s.Stage1MinutesRegional, s.Stage1MinutesSedation, s.Stage1MinutesLocal, s.Stage2MinutesGeneral, s.Stage2MinutesRegional,
        s.Stage2MinutesSedation, s.Stage2MinutesLocal, s.ExtraCareAge, s.ExtraCareFactor, s.MinimumNurses, s.WardPlaces, s.LateDischargeMinutes, s.DietOrderRequired, s.DueSoonDays);

    [Fact]
    public async Task Late_discharges_with_reasons_show_in_the_capacity_report_across_daylight_saving()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await h.PatientAsync();
        var q = await h.PatientAsync("Smith", "Jo", null, new DateOnly(1940, 1, 2));
        // 27 Sep 2026 is the day NZ daylight saving starts – expected and actual times are local and still compare correctly.
        var dst = new DateOnly(2026, 9, 27);
        var (_, b1) = await ListAsync(sp, p.Id, dst, AnaestheticType.General);
        var session = await ListSessionAsync(sp, b1);
        var (_, b2) = await ListAsync(sp, q.Id, dst, AnaestheticType.Sedation, 30, sessionId: session);
        var emr = sp.GetRequiredService<EmrDbContext>();
        emr.Episodes.Add(new Episode { BookingId = b1, PatientId = p.Id, Stage = EpisodeStage.Discharged, AdmittedAt = NzTime.FromLocal(dst, new(7, 0)), DischargedAt = NzTime.FromLocal(dst, new(12, 30)) });
        emr.Episodes.Add(new Episode { BookingId = b2, PatientId = q.Id, Stage = EpisodeStage.Discharged, AdmittedAt = NzTime.FromLocal(dst, new(7, 0)), DischargedAt = NzTime.FromLocal(dst, new(10, 0)) });
        await emr.SaveChangesAsync();
        var ward = sp.GetRequiredService<WardService>();
        Assert.Contains("Choose a delay reason from the list.", await ward.SaveDischargeAsync(new(b1, null, false, "Lunch", null), "rn"));
        Assert.Empty(await ward.SaveDischargeAsync(new(b1, null, false, "Escort or carer late", "Daughter stuck in traffic"), "rn"));

        var plans = await sp.GetRequiredService<StaffingService>().PlansAsync(dst);
        var late = plans.Single(x => x.BookingId == b1);
        Assert.Equal((new TimeOnly(11, 15), new TimeOnly(12, 30), 75), (late.ExpectedDischarge, late.DischargedAt!.Value, late.LateMinutes!.Value));
        var other = plans.Single(x => x.BookingId == b2);
        Assert.True(other.ExtraCare); // aged 86: 80 or over counts as extra care
        Assert.Equal((new TimeOnly(9, 0), new TimeOnly(10, 35), (int?)null), (other.TheatreStart, other.ExpectedDischarge, other.LateMinutes));

        var report = await ward.CapacityAsync(dst, dst);
        var d = Assert.Single(report.Days);
        Assert.Equal((2, 1, 1), (d.Patients, d.Late, d.OnTime));
        Assert.Equal(("Escort or carer late", 1), (report.LateReasons.Single().Reason, report.LateReasons.Single().Count));
        Assert.Equal(("Dr Ben Hall", 2, 1, 75), (report.BySurgeon.Single().Surgeon, report.BySurgeon.Single().Discharges, report.BySurgeon.Single().Late, report.BySurgeon.Single().AverageLateMinutes));
    }

    [Fact]
    public async Task Pathways_version_approve_by_a_second_person_mark_with_variance_and_report_unmarked()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var svc = sp.GetRequiredService<PathwayService>();
        var steps = new List<StepInput>
        {
            new(PathwayPhase.Admission, "Check fasting and escort", true, "Please don't eat for 6 hours", null),
            new(PathwayPhase.Recovery, "Pain score under 4 before stage 2", true, null, "https://policies.tds.local/pain"),
            new(PathwayPhase.Discharge, "Give written instructions", true, "You'll go home with written instructions", null),
        };
        Assert.Contains("Add at least one step.", (await svc.CreateTemplateAsync(new("Knee arthroscopy", "arthroscopy,knee", null, []), "cnm")).Errors);
        Assert.Contains("Step 1: the policy link must be a full web or file address.", (await svc.CreateTemplateAsync(new("Bad", null, null, [new(PathwayPhase.Ward, "x", true, null, "javascript:alert(1)")]), "cnm")).Errors);
        var (id, errs) = await svc.CreateTemplateAsync(new("Knee arthroscopy", "arthroscopy,knee", null, steps), "cnm");
        Assert.Empty(errs);
        Assert.Equal("Another person approves a pathway – not the one who wrote it.", await svc.ApproveAsync(id!.Value, "cnm"));
        Assert.Null(await svc.ApproveAsync(id.Value, "dir"));
        Assert.Equal(["Only a draft can be changed – make a new version."], await svc.UpdateDraftAsync(id.Value, new("Knee arthroscopy", null, null, steps), "cnm"));

        var p = await h.PatientAsync();
        var (_, booking) = await ListAsync(sp, p.Id, Day, AnaestheticType.General);
        Assert.Equal("Knee arthroscopy", (await svc.SuggestAsync("Arthroscopy left knee"))[0].Name);
        var (pw, e2) = await svc.StartAsync(new(booking, id.Value), "rn");
        Assert.Null(e2);
        Assert.Equal("A pathway is already running for this episode – stop it first to change pathway.", (await svc.StartAsync(new(booking, id.Value), "rn")).Error);

        // New version 2 approved later: the running pathway keeps version 1.
        var (v2, _) = await svc.NewVersionAsync(id.Value, "cnm");
        Assert.Equal("There is already a draft of this pathway.", (await svc.NewVersionAsync(id.Value, "cnm")).Error);
        Assert.Null(await svc.ApproveAsync(v2!.Value, "dir"));
        Assert.Equal("Retired", (await svc.TemplatesAsync(true)).Single(t => t.Id == id).Status);

        var view = (await svc.PathwayAsync(pw!.Value))!;
        Assert.Equal((1, 3), (view.Version, view.Outstanding));
        Assert.Contains("Choose why it was not done (variance cause).", await svc.MarkAsync(pw.Value, new(view.Steps[1].StepId, null, StepOutcome.NotDone, null, null), "rn"));
        Assert.Empty(await svc.MarkAsync(pw.Value, new(view.Steps[0].StepId, null, StepOutcome.Done, null, null), "rn"));
        Assert.Empty(await svc.MarkAsync(pw.Value, new(view.Steps[1].StepId, null, StepOutcome.NotDone, "Patient condition", "Pain 6, IV fentanyl"), "rn"));
        Assert.Empty(await svc.MarkAsync(pw.Value, new(null, "Ice pack applied", StepOutcome.Done, null, null), "rn"));
        Assert.Equal("1 required step is not marked yet.", await svc.EndAsync(pw.Value, false, null, "rn"));
        var copy = (await svc.PatientCopyAsync(pw.Value))!;
        Assert.Equal(2, copy.Steps.Count);

        // Patient goes home with one required step unmarked → on the audit list; variance by cause counted once (latest mark).
        h.Clock.SetUtcNow(NzTime.FromLocal(Day.AddDays(1), new(9, 0)));
        var report = await svc.VarianceAsync(Day.AddDays(-30), Day.AddDays(1));
        Assert.Equal(("Patient condition", 1), (report.ByCause.Single().Cause, report.ByCause.Single().Count));
        Assert.Equal(1, Assert.Single(report.Unmarked).Outstanding);
        Assert.Empty(await svc.MarkAsync(pw.Value, new(view.Steps[2].StepId, null, StepOutcome.Done, null, null), "rn"));
        Assert.Null(await svc.EndAsync(pw.Value, false, null, "rn"));
        Assert.Equal("Completed", (await svc.PathwayAsync(pw.Value))!.Status);
    }

    [Fact]
    public async Task Staff_health_is_audited_and_loans_track_items_and_merge_moves_ward_records()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var staffId = await StaffAsync(sp, "Nurse A", StaffRole.Nurse, Day, new(7, 0), new(15, 0));
        var records = sp.GetRequiredService<StaffRecordsService>();
        Assert.Empty((await records.AddHealthAsync(new(staffId, StaffHealthKind.Exposure, new DateOnly(2026, 11, 2), "Needlestick, source low risk", new DateOnly(2026, 12, 2)), "rm")).Errors);
        var open = Assert.Single(await records.HealthAsync(null, "rm"));
        Assert.Equal("Exposure", open.Kind);
        Assert.True(await sp.GetRequiredService<PasDbContext>().AuditEvents.AnyAsync(a => a.EntityType == "StaffHealth" && a.Action == "View"));
        Assert.Null(await records.CloseHealthAsync(open.Id, "rm"));
        Assert.Empty(await records.HealthAsync(null, "rm"));

        var loans = sp.GetRequiredService<LoanService>();
        var (item, e1) = await loans.SaveItemAsync(new(null, "Crutches (pair)", "Mobility", "cr-01", null), "rn");
        Assert.Empty(e1);
        Assert.Equal("CR-01", item!.AssetTag);
        Assert.Contains("Asset tag CR-01 is already used.", (await loans.SaveItemAsync(new(null, "Crutches", "Mobility", "CR-01", null), "rn")).Errors);
        var p = await h.PatientAsync();
        var dup = await h.PatientAsync("Ngatai", "Aroha", null);
        Assert.Empty(await loans.LendAsync(new(item.Id, dup.Id, null, new DateOnly(2026, 11, 20), null), "rn"));
        Assert.Contains("Crutches (pair) (CR-01) is already on loan.", await loans.LendAsync(new(item.Id, p.Id, null, null, null), "rn"));
        h.Clock.SetUtcNow(NzTime.FromLocal(new DateOnly(2026, 11, 25), new(9, 0)));
        Assert.True(Assert.Single(await loans.ItemsAsync("overdue")).Overdue);
        Assert.Equal("The item is on loan – take it back first.", await loans.WithdrawAsync(item.Id, "Cracked", "rn"));

        // Merge: the duplicate's loan moves to the kept patient.
        Assert.Equal(1, await sp.GetRequiredService<WardService>().MergeAsync(p.Id, dup.Id));
        var loan = Assert.Single(await loans.LoansAsync(p.Id));
        Assert.Empty(await loans.ReturnAsync(loan.Id, new("Rubber foot worn", true, "Rubber foot worn – replace"), "rn"));
        Assert.Equal("Withdrawn", Assert.Single(await loans.ItemsAsync("withdrawn")).Status);
        Assert.Null(await loans.RestoreAsync(item.Id, "cnm"));
        Assert.Single(await loans.ItemsAsync("available"));
    }

    [Fact]
    public async Task Allied_health_and_specialist_nurse_registers_refer_record_contacts_and_report_workload()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var p = await h.PatientAsync();
        var q = await h.PatientAsync("Smith", "Jo", null, new DateOnly(1960, 5, 5));
        var svc = sp.GetRequiredService<CareTeamService>();
        var today = NzTime.Today(h.Clock);

        var (physio, e1) = await svc.SaveServiceAsync(new(null, "Physiotherapy", CareDiscipline.AlliedHealth, "Assessment, Treatment, Group session", null, true), "admin");
        Assert.Empty(e1);
        var (stoma, _) = await svc.SaveServiceAsync(new(null, "Stoma nurse", CareDiscipline.SpecialistNurse, null, null, true), "admin");
        Assert.Contains("There is already a service with that name.", (await svc.SaveServiceAsync(new(null, "Physiotherapy", CareDiscipline.AlliedHealth, null, null, true), "admin")).Errors);
        Assert.Equal(CareTeamService.DefaultActivities, CareTeamService.ActivitiesOf(stoma!));

        // Refer: reason needed; one open referral per service and patient.
        Assert.Contains("Say why the patient is being referred (up to 1000 characters).", (await svc.ReferAsync(new(physio!.Id, p.Id, null, CarePriority.Soon, " "), "nurse")).Errors);
        var (r1, _) = await svc.ReferAsync(new(physio.Id, p.Id, null, CarePriority.Routine, "Mobilise after knee arthroscopy; crutch training"), "nurse");
        Assert.Contains("The patient already has an open referral to Physiotherapy.", (await svc.ReferAsync(new(physio.Id, p.Id, null, CarePriority.Urgent, "Again"), "nurse")).Errors);
        var (r2, _) = await svc.ReferAsync(new(physio.Id, q.Id, null, CarePriority.Urgent, "Falls risk"), "nurse");
        var (r3, _) = await svc.ReferAsync(new(stoma!.Id, q.Id, null, CarePriority.Routine, "New stoma teaching"), "nurse");

        // Worklist: urgent first; filter by discipline.
        var work = await svc.WorklistAsync(null, CareDiscipline.AlliedHealth, null, null);
        Assert.Equal([r2!.Id, r1!.Id], work.Select(x => x.Id).ToArray());
        Assert.Single(await svc.WorklistAsync(null, CareDiscipline.SpecialistNurse, null, null));

        // Contacts: activity from the service's list; not done needs a reason; group sessions need no patient; future dates refused.
        Assert.Contains("Choose an activity from the list.", (await svc.RecordAsync(new(physio.Id, r1.Id, null, null, null, today, "Education", 30, 1, true, null, null, null, null), "physio")).Errors);
        Assert.Contains("Say why it could not be done.", (await svc.RecordAsync(new(physio.Id, r1.Id, null, null, null, today, "Treatment", 0, 1, false, null, null, null, null), "physio")).Errors);
        Assert.Contains("The date cannot be in the future.", (await svc.RecordAsync(new(physio.Id, r1.Id, null, null, null, today.AddDays(1), "Treatment", 20, 1, true, null, null, null, null), "physio")).Errors);
        Assert.Contains("Choose the patient (only a group session can be recorded without one).", (await svc.RecordAsync(new(physio.Id, null, null, null, null, today, "Treatment", 20, 1, true, null, null, null, null), "physio")).Errors);
        var (c1, ce) = await svc.RecordAsync(new(physio.Id, r1.Id, null, null, null, today, "Assessment", 40, 1, true, null, "Crutches", 12.50m, null), "physio");
        Assert.Empty(ce);
        Assert.Equal(p.Id, c1!.PatientId); // patient taken from the referral
        Assert.Empty((await svc.RecordAsync(new(physio.Id, r2.Id, null, null, null, today, "Treatment", 0, 1, false, CareTeamService.NotDoneReasons[0], null, null, null), "physio")).Errors);
        Assert.Empty((await svc.RecordAsync(new(physio.Id, null, null, null, null, today, "Group session", 60, 5, true, null, null, null, "Pre-op knee class"), "physio")).Errors);
        Assert.Empty((await svc.RecordAsync(new(stoma.Id, r3!.Id, null, null, null, today, "Education", 45, 1, true, null, "Stoma bags", 30m, null), "stomanurse")).Errors);

        var seeing = (await svc.WorklistAsync(physio.Id, null, null, null)).Single(x => x.Id == r1.Id);
        Assert.Equal(("Seeing", "physio", 1), (seeing.Status, seeing.AssignedTo, seeing.Contacts));
        Assert.Equal("Waiting", (await svc.WorklistAsync(physio.Id, null, null, null)).Single(x => x.Id == r2.Id).Status); // not-done contact does not start care
        Assert.Null(await svc.TakeAsync(r2.Id, "physio2"));
        Assert.Single(await svc.WorklistAsync(null, null, null, "physio2"));

        Assert.Equal("Say why the referral is declined.", await svc.CloseAsync(r3.Id, true, null, "stomanurse"));
        Assert.Null(await svc.CloseAsync(r3.Id, false, "Independent with stoma care", "stomanurse"));
        Assert.Contains("The referral is closed.", (await svc.RecordAsync(new(stoma.Id, r3.Id, q.Id, null, null, today, "Review", 15, 1, true, null, null, null, null), "stomanurse")).Errors);

        var w = await svc.WorkloadAsync(today.AddDays(-7), today, null, null);
        Assert.Equal((3, 1, 2, 0.0), (w.NewReferrals, w.Closed, w.WaitingNow, w.AverageDaysToFirstContact));
        var line = w.ByService.Single(x => x.Name == "Physiotherapy");
        Assert.Equal((2, 100, 1, 12.50m), (line.Contacts, line.Minutes, line.NotCompleted, line.Cost));
        Assert.Equal(7, line.Patients); // two patients plus a group of five
        Assert.Equal(CareTeamService.NotDoneReasons[0], Assert.Single(w.NotDone).Reason);
        Assert.Single((await svc.WorkloadAsync(today.AddDays(-7), today, CareDiscipline.SpecialistNurse, null)).ByService);

        var (refs, contacts) = await svc.PatientAsync(q.Id);
        Assert.Equal(2, refs.Count);
        Assert.Equal(2, contacts.Count);
        Assert.Equal(4, await svc.MergeAsync(p.Id, q.Id));
        Assert.Empty((await svc.PatientAsync(q.Id)).Referrals);
    }

    [Fact]
    public async Task Each_campus_has_its_own_lists_roster_rules_and_shift_notes()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var core = sp.GetRequiredService<PasDbContext>();
        var org = await core.Organisations.FirstAsync();
        var north = new Site { OrganisationId = org.Id, Name = "North campus" };
        var fac = new Facility { SiteId = north.Id, Name = "North theatres", Type = FacilityType.SurgicalSuite };
        var loc = new Location { FacilityId = fac.Id, Code = "N1", Name = "North theatre 1", Type = LocationType.Theatre };
        core.Sites.Add(north); core.Facilities.Add(fac); core.Locations.Add(loc);
        await core.SaveChangesAsync();
        var main = (await core.Sites.FirstAsync(x => x.Id != north.Id)).Id;

        var p = await h.PatientAsync();
        var q = await h.PatientAsync("Smith", "Jo", null, new DateOnly(1960, 5, 5));
        await ListAsync(sp, p.Id, Day, AnaestheticType.General);
        var th = sp.GetRequiredService<TheatreService>();
        var (ns, err) = await th.CreateSessionAsync(new(loc.Id, Day, new(8, 0), new(12, 0), SessionType.Surgical, Doc.Id("Dr Ben Hall"), null, null), "rec");
        Assert.Null(err);
        await ListAsync(sp, q.Id, Day, AnaestheticType.Local, sessionId: ns!.Id);

        var staffing = sp.GetRequiredService<StaffingService>();
        Assert.Equal(2, (await staffing.PlansAsync(Day)).Count);
        Assert.Equal(p.Id, Assert.Single(await staffing.PlansAsync(Day, main)).PatientId);
        Assert.Equal(q.Id, Assert.Single(await staffing.PlansAsync(Day, north.Id)).PatientId);

        // Roster: a shift at North counts only there; a shift with no campus counts everywhere (with a warning when there are campuses).
        var roster = sp.GetRequiredService<RosterDbContext>();
        var a = await StaffAsync(sp, "Ana North", StaffRole.Nurse, Day, new(7, 0), new(15, 0));
        (await roster.Shifts.SingleAsync(x => x.StaffId == a)).SiteId = north.Id;
        await roster.SaveChangesAsync();
        await StaffAsync(sp, "Bo Anywhere", StaffRole.Nurse, Day, new(7, 0), new(15, 0));
        var northDay = await staffing.DayAsync(Day, north.Id);
        Assert.Equal(2, northDay.Staff.Count);
        var mainDay = await staffing.DayAsync(Day, main);
        Assert.Equal("Bo Anywhere", Assert.Single(mainDay.Staff).Name);
        Assert.Contains(mainDay.Warnings, w => w.Contains("have no campus", StringComparison.Ordinal));

        // Rules: North has its own; the main campus keeps the default.
        var s = await staffing.SettingsAsync();
        Assert.Empty(await staffing.SaveSettingsAsync(Input(s), "admin"));
        Assert.Empty(await staffing.SaveSettingsAsync(Input(s) with { WardPlaces = 20 }, "admin", north.Id));
        Assert.Equal((20, s.WardPlaces), ((await staffing.SettingsAsync(north.Id)).WardPlaces, (await staffing.SettingsAsync(main)).WardPlaces));
        Assert.Equal(["Campus not found."], await staffing.SaveSettingsAsync(Input(s), "admin", Guid.NewGuid()));

        // Shift notes for the unit belong to their campus.
        var ward = sp.GetRequiredService<WardService>();
        Assert.Empty((await ward.AddHandoverAsync(new(null, null, Day, HandoverArea.Shift, HandoverPriority.Routine, "North lift out of order", null, null, null, false, north.Id), "nurse")).Errors);
        Assert.Single((await ward.SheetAsync(Day, "nurse", north.Id)).ShiftNotes);
        Assert.Empty((await ward.SheetAsync(Day, "nurse", main)).ShiftNotes);
        Assert.Single((await ward.SheetAsync(Day, "nurse")).ShiftNotes);
    }
}
