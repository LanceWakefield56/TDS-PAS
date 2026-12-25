using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.LabRequests;
using BrightPAS.Modules.Lis;
using BrightPAS.Modules.Outpatients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.80.0 Blood tests and booking: LIS ranges by age and sex, delta checks and panels; lab requests (sheets, validation, HL7 order file,
/// tube labels, result copies, release, standing orders); online booking and the short-notice list. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class LabRequestsTests
{
    private static readonly DateOnly Today = new(2026, 11, 9);

    [Fact]
    public async Task Lis_uses_the_patients_own_range_checks_deltas_and_orders_panels()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync(); // female, born 1980
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<LisService>();
        var (hb, e) = await svc.SaveTestAsync(new(null, "HB", "Haemoglobin", "Haematology", "Blood", "EDTA", false, "g/L", 0, 115, 165, 70, 200, 2, true), "admin");
        Assert.Empty(e);
        Assert.Contains("'to' after 'from'", (await svc.SaveRangesAsync(hb!.Id, [new("F", 40, 20, 100, 120, null, null)], "admin")).Single());
        Assert.Empty(await svc.SaveRangesAsync(hb.Id, [new("F", 16, 0, 120, 150, 70, null), new("M", 16, 0, 130, 175, null, null), new(null, 0, 16, 105, 140, null, null)], "admin"));
        var ranges = await svc.RangesAsync(hb.Id);
        Assert.Equal(120m, LisService.RangeFor(ranges, "F", 46)!.Low);
        Assert.Equal(130m, LisService.RangeFor(ranges, "M", 46)!.Low);
        Assert.Equal(105m, LisService.RangeFor(ranges, "F", 10)!.Low);
        Assert.Null(LisService.RangeFor(ranges, "F", null));

        Assert.Equal("Give a percentage from 1 to 1000, or leave it blank for no check.", await svc.SetDeltaAsync(hb.Id, 0, "admin"));
        Assert.Null(await svc.SetDeltaAsync(hb.Id, 20, "admin"));
        var t = (await svc.TestsAsync()).Single();
        Assert.Equal("+30% since 1 Nov 2026", LisService.DeltaFor(t, 130, 100, new DateTimeOffset(2026, 11, 1, 9, 0, 0, TimeSpan.FromHours(13))));
        Assert.Null(LisService.DeltaFor(t, 110, 100, null));

        Assert.Contains("Not tests in use: XX.", (await svc.SavePanelAsync(new(null, "FBC", "Full blood count", "HB,XX", true), "admin")).Single());
        Assert.Empty(await svc.SavePanelAsync(new(null, "FBC", "Full blood count", "hb", true), "admin"));
        var panel = (await svc.PanelsAsync()).Single();
        var (o, oe) = await svc.OrderAsync(new(p.Id, [], LisPriority.Routine, LisSource.Outpatient, null, "Dr Reid", [panel.Id]), "dr");
        Assert.Empty(oe);
        Assert.Single(o!.Results);
        Assert.Null(await svc.CollectAsync(o.Id, "nurse"));
        Assert.Null(await svc.ReceiveAsync(o.Id, "sci"));
        Assert.Null(await svc.EnterAsync(o.Id, [new(hb.Id, 155, null)], "sci"));
        Assert.Equal("H", (await svc.RowAsync(o.Id))!.Results.Single().Flag); // above her own range (120–150), inside the test's default (115–165)
    }

    private static async Task<(LabRequestService Svc, LabDestination Lab, string Folder)> LabAsync(IServiceScope scope)
    {
        var svc = scope.ServiceProvider.GetRequiredService<LabRequestService>();
        var folder = Path.Combine(Path.GetTempPath(), "brightpas-lreq-" + Guid.NewGuid().ToString("N"));
        Assert.Contains("Give the folder the order files are written to.", (await svc.SaveDestinationAsync(new(null, "awanui", "Awanui Labs", DestinationKind.Hl7File, null, null, null, true), "admin")).Errors);
        Assert.Contains("Give a plain folder path (no \"..\").", (await svc.SaveDestinationAsync(new(null, "awanui", "Awanui Labs", DestinationKind.Hl7File, folder + "/../x", null, null, true), "admin")).Errors);
        var (lab, e) = await svc.SaveDestinationAsync(new(null, "awanui", "Awanui Labs", DestinationKind.Hl7File, folder, "DELPHIC", "AWANUI", true), "admin");
        Assert.Empty(e);
        Assert.Equal("AWANUI", lab!.Code);
        Assert.Empty(await svc.SaveSettingsAsync(new("TDS-EDI", lab.Id, 3, null), "admin"));
        return (svc, lab, folder);
    }

    [Fact]
    public async Task A_request_is_checked_sent_as_an_HL7_order_and_labelled_by_tube()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var (svc, lab, folder) = await LabAsync(scope);
        try
        {
            RequestInput R(IReadOnlyList<string> codes, RequestFunding f = RequestFunding.Public, string? acc = null, string? hpi = "12ABC") =>
                new(p.Id, null, null, codes, RequestPriority.Urgent, true, f, acc, null, "Glucose 14 | check", "Dr Hall", hpi, [new("Dr Gee", "34XYZ", "Nelson Medical", "nelsonmed")]);
            Assert.Contains("Tick 1 to 40 tests.", (await svc.CreateAsync(R([]), "dr")).Errors);
            Assert.Contains("Tick tests from the request sheet.", (await svc.CreateAsync(R(["CBC", "NOPE"]), "dr")).Errors);
            Assert.Contains("Give the ACC claim number (letters and numbers, up to 12).", (await svc.CreateAsync(R(["CBC"], RequestFunding.Acc), "dr")).Errors);
            Assert.Contains("The HPI number (CPN) is five characters, like 12ABC.", (await svc.CreateAsync(R(["CBC"], hpi: "1234"), "dr")).Errors);

            var (req, errors) = await svc.CreateAsync(R(["cbc", "HBA1C", "ELEC", "LIPID"], RequestFunding.Acc, "ab12345"), "dr");
            Assert.Empty(errors);
            Assert.Equal(("RQ000001", "AB12345", lab.Id), (req!.Number, req.AccClaim, req.DestinationId)); // default laboratory
            var row = (await svc.GetAsync(req.Id))!;
            Assert.Equal([("EDTA (purple)", 2), ("Gel (gold)", 2)], row.Tubes.Select(t => (t.Tube, t.Codes.Count)));

            Assert.Null(await svc.SendAsync(req.Id, "dr"));
            row = (await svc.GetAsync(req.Id))!;
            Assert.Equal("Sent", row.Status);
            var text = await File.ReadAllTextAsync(Path.Combine(folder, row.SentFile!));
            var segs = text.Split('\r', StringSplitOptions.RemoveEmptyEntries);
            Assert.StartsWith("MSH|^~\\&|BRIGHTPAS|TDS-EDI|DELPHIC|AWANUI|", segs[0]);
            Assert.Contains("|ORM^O01|", segs[0]);
            Assert.StartsWith("PID|1||ZSC21TN^^^NHI^NI||Ngātai^Aroha Mere||19800517|F", segs[1]);
            Assert.Equal(4, segs.Count(s => s.StartsWith("OBR|", StringComparison.Ordinal)));
            Assert.Contains("|CBC^Complete blood count^L|S|", segs.First(s => s.StartsWith("OBR|1|RQ000001", StringComparison.Ordinal)));
            Assert.Contains("Glucose 14 \\F\\ check", text); // HL7 escaping
            Assert.Contains("34XYZ^Dr Gee", text);
            Assert.EndsWith("NTE|1|P|Funding: ACC AB12345; patient fasting", segs[^1]);

            var zpl = LabRequestService.TubeLabelsZpl(req, (await scope.ServiceProvider.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.SingleAsync(x => x.Id == p.Id)));
            Assert.Equal(2, zpl.Split("^XA").Length - 1);
            Assert.Contains("^FDRQ000001^FS", zpl);
            Assert.Contains("NHI ZSC21TN  DOB 17/05/1980", zpl);

            Assert.Equal("Say why the request is cancelled.", await svc.CancelAsync(req.Id, " ", "dr"));
            Assert.Null(await svc.CancelAsync(req.Id, "Wrong patient", "dr"));
            Assert.Equal("This request was cancelled.", await svc.SendAsync(req.Id, "dr"));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Fact]
    public async Task Sheets_import_from_a_list_and_results_make_copies_and_can_be_released()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var (svc, lab, folder) = await LabAsync(scope);
        try
        {
            var (items, perr) = LabRequestService.ParseSheet("Section,Code,Name,Tube\r\nHaematology,FBC,\"Full blood count, with film\",EDTA\nChemistry;GLU;Glucose;Fluoride\nbad line\n");
            Assert.Equal(["Line 4: give section, code, name and tube."], perr);
            Assert.Equal(2, items.Count);
            Assert.Equal("Full blood count, with film", items[0].Name);
            Assert.Contains("Each test code can appear only once.", (await svc.SaveSheetAsync(new(null, "Awanui form", lab.Id, [.. items, items[0]], true), "admin")).Errors);
            var (sheet, se) = await svc.SaveSheetAsync(new(null, "Awanui form", lab.Id, items, true, "awanui.csv"), "admin");
            Assert.Empty(se);
            Assert.Contains("Tick tests from the request sheet.", (await svc.CreateAsync(new(p.Id, null, sheet!.Id, ["CBC"], RequestPriority.Routine, false, RequestFunding.Public, null, null, null, "Dr Hall", null, null), "dr")).Errors);
            var (req, re) = await svc.CreateAsync(new(p.Id, null, sheet.Id, ["FBC", "GLU"], RequestPriority.Routine, false, RequestFunding.Private, null, null, null, "Dr Hall", null,
                [new("Dr Gee", "34XYZ", null, "nelsonmed"), new("Dr Nil", null, null, null)]), "dr");
            Assert.Empty(re);

            var report = Guid.NewGuid();
            Assert.Equal(0, await svc.ResultArrivedAsync(new(report, req!.Number, Guid.NewGuid()))); // matched to someone else – left for a person
            Assert.Equal(2, await svc.ResultArrivedAsync(new(report, req.Number.ToLowerInvariant(), p.Id)));
            Assert.Equal(0, await svc.ResultArrivedAsync(new(report, req.Number, p.Id))); // safe to repeat
            Assert.Equal("Resulted", (await svc.GetAsync(req.Id))!.Status);

            Assert.Equal((0, 2), await svc.SendCopiesAsync((_, _) => Task.FromResult<string?>("MSH|x"))); // no copies folder yet → both to print
            var copies = await svc.CopiesAsync(CopyStatus.Print);
            Assert.Null(await svc.MarkCopyPrintedAsync(copies[0].Id, "clerk"));
            Assert.Equal("This copy was already sent.", await svc.MarkCopyPrintedAsync(copies[0].Id, "clerk"));

            var report2 = Guid.NewGuid();
            Assert.Empty(await svc.SaveSettingsAsync(new("TDS-EDI", lab.Id, 3, folder), "admin"));
            await svc.ResultArrivedAsync(new(report2, req.Number, p.Id));
            Assert.Equal((1, 1), await svc.SendCopiesAsync((_, to) => Task.FromResult<string?>($"MSH|to {to.Edi}")));
            var sent = (await svc.CopiesAsync(CopyStatus.Sent)).Single(c => c.ReportId == report2);
            Assert.Equal("MSH|to nelsonmed", await File.ReadAllTextAsync(Path.Combine(folder, sent.FileName!)));

            Assert.Equal("This result is not released.", await svc.UnreleaseAsync(report, "dr"));
            Assert.Null(await svc.ReleaseAsync(report, p.Id, "All normal – no action needed.", "dr"));
            Assert.Equal("All normal – no action needed.", (await svc.ReleasesAsync(p.Id)).Single().Note);
            Assert.Null(await svc.UnreleaseAsync(report, "dr"));
            Assert.Empty(await svc.ReleasesAsync(p.Id));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Fact]
    public async Task Standing_orders_make_the_next_request_ahead_of_time_and_stop_at_the_end()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var (svc, _, folder) = await LabAsync(scope);
        Assert.Contains("Give how many times or an end date.", (await svc.CreateStandingAsync(new(p.Id, "Monthly INR", ["INR"], null, 28, 0, Today, null, null, "Dr Hall", null), "dr")).Errors);
        Assert.Contains("Tick the tests to repeat.", (await svc.CreateStandingAsync(new(p.Id, "Monthly INR", ["ZZZ"], null, 28, 2, Today, null, null, "Dr Hall", null), "dr")).Errors);
        var (o, e) = await svc.CreateStandingAsync(new(p.Id, "Monthly INR", ["INR"], null, 28, 2, Today.AddDays(2), null, "Warfarin", "Dr Hall", "12ABC"), "dr");
        Assert.Empty(e);
        var row = (await svc.StandingAsync(p.Id, true)).Single();
        Assert.True(row.Due); // within 3 days
        Assert.False(row.Overdue);

        Assert.Equal(1, await svc.MakeDueAsync());
        Assert.Equal(0, await svc.MakeDueAsync()); // next one is 4 weeks away
        var made = (await svc.ListAsync(null, p.Id)).Single();
        Assert.True(made.Standing);
        Assert.Equal(["INR"], made.Tests.Select(t => t.Code));
        Assert.Contains("Standing order: Monthly INR – Warfarin", made.ClinicalNotes);

        h.Clock.Advance(TimeSpan.FromDays(28));
        Assert.Equal(1, await svc.MakeDueAsync());
        row = (await svc.StandingAsync(p.Id, false)).Single();
        Assert.False(row.Active); // twice, then stopped
        Assert.Equal("This standing order has already stopped.", await svc.StopStandingAsync(o!.Id, "dr"));
        Assert.False(Directory.Exists(folder)); // printed/standing requests write no files
    }

    [Fact]
    public async Task Online_booking_offers_only_opened_clinics_and_the_short_notice_list_fills_a_cancelled_time()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        await using var scope = h.Scope();
        var opd = scope.ServiceProvider.GetRequiredService<OutpatientService>();
        var sb = scope.ServiceProvider.GetRequiredService<SelfBookService>();
        var (c, _) = await opd.SaveClinicAsync(new(null, "GSURG", "General surgery clinic", "General surgery", "Dr Hall", "Room 1", null, VisitMode.InPerson, 30, 15, true), "admin");
        var tomorrow = (await opd.AddSessionAsync(new(c!.Id, Today.AddDays(1), new(9, 0), new(10, 0), null), "admin")).Session!;
        var nextWeek = (await opd.AddSessionAsync(new(c.Id, Today.AddDays(7), new(9, 0), new(10, 0), null), "admin")).Session!;

        Assert.Empty(await sb.SlotsAsync("patient", null, VisitKind.FollowUp)); // off by default
        await sb.SaveSettingsAsync(new(true, false), "admin");
        Assert.Empty(await sb.SlotsAsync("patient", null, VisitKind.FollowUp)); // no clinic opened yet
        Assert.Contains("Show times 1 to 180 days ahead.", await sb.SaveOnlineClinicAsync(new(c.Id, true, false, false, 0, 24, null), "admin"));
        Assert.Empty(await sb.SaveOnlineClinicAsync(new(c.Id, true, false, false, 14, 36, null), "admin"));
        var slots = await sb.SlotsAsync("patient", null, VisitKind.FollowUp);
        Assert.All(slots, s => Assert.Equal(nextWeek.Id, s.SessionId)); // tomorrow is inside the 36-hour notice
        Assert.Equal(4, slots.Count);
        Assert.Empty(await sb.SlotsAsync("patient", null, VisitKind.New)); // new patients not allowed online
        Assert.Empty(await sb.SlotsAsync("rooms", null, VisitKind.FollowUp)); // rooms off

        Assert.Contains("no longer available", (await sb.BookAsync("patient", p.Id, tomorrow.Id, new(9, 0), VisitKind.FollowUp, null, "patient-portal")).Errors.Single());
        var (a, be) = await sb.BookAsync("patient", p.Id, nextWeek.Id, new(9, 15), VisitKind.FollowUp, null, "patient-portal");
        Assert.Empty(be);
        Assert.Equal("Booked online by the patient", a!.Reason);
        Assert.Single(await sb.RecentBookingsAsync(7));
        Assert.Equal(3, (await sb.SlotsAsync("patient", null, VisitKind.FollowUp)).Count);

        // Short-notice list: p2 can come any weekday with 12 hours' notice.
        Assert.Contains("Tick the days the patient can come.", (await sb.AddShortNoticeAsync(new(p2.Id, ShortNoticeKind.Clinic, c.Id, null, null, 15, 12, "9", null), "rec")).Errors);
        var (entry, ee) = await sb.AddShortNoticeAsync(new(p2.Id, ShortNoticeKind.Clinic, c.Id, null, null, 15, 12, "52341", "Keen"), "rec");
        Assert.Empty(ee);
        Assert.Equal("12345", entry!.Days);
        Assert.Contains("already on the short-notice list", (await sb.AddShortNoticeAsync(new(p2.Id, ShortNoticeKind.Clinic, c.Id, null, null, 15, 12, "1", null), "rec")).Errors.Single());

        var early = (await opd.BookAsync(new(tomorrow.Id, p.Id, new(9, 0), VisitKind.FollowUp, null, null), "rec")).Appointment!;
        Assert.Null(await opd.CancelAsync(early.Id, "Unwell", "rec"));
        var freed = (await sb.FreedSlotsAsync(7)).Single();
        Assert.Equal((tomorrow.Id, new TimeOnly(9, 0), 1), (freed.SessionId, freed.Time, freed.Candidates));
        var cand = (await sb.CandidatesAsync(ShortNoticeKind.Clinic, c.Id, freed.StartsAt, 15)).Single();
        Assert.Equal(p2.Id, cand.PatientId);
        var saturday = NzTime.FromLocal(new DateOnly(2026, 11, 14), new TimeOnly(9, 0));
        Assert.Empty(ShortNoticeService_Match(entry, c.Id, saturday, h.Clock.GetUtcNow()));

        Assert.Equal("Choose the clinic time offered.", (await sb.OfferAsync(entry.Id, "Tomorrow 9:00", null, null, "rec")).Error);
        var (offer, oe) = await sb.OfferAsync(entry.Id, "Tomorrow 9:00", tomorrow.Id, new(9, 0), "rec");
        Assert.Null(oe);
        Assert.Null(await sb.AnswerAsync(offer!.Id, OfferOutcome.Accepted, "rec"));
        Assert.Equal("Booked", (await sb.ShortNoticeAsync(false)).Single().Status);
        Assert.NotNull((await sb.OffersAsync(entry.Id)).Single().AppointmentId);
        Assert.Empty(await sb.FreedSlotsAsync(7)); // filled
    }

    [Fact]
    public async Task HealthLink_orders_are_checked_and_acknowledgements_mark_them_accepted_or_rejected()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<LabRequestService>();
        var root = Path.Combine(Path.GetTempPath(), "brightpas-hl-" + Guid.NewGuid().ToString("N"));
        var (outbox, inbox) = (Path.Combine(root, "out"), Path.Combine(root, "in"));
        try
        {
            Assert.Contains("HealthLink needs the laboratory's receiving application and its HealthLink EDI account (receiving facility).",
                (await svc.SaveDestinationAsync(new(null, "medlab", "Medlab", DestinationKind.HealthLink, outbox, null, null, true), "admin")).Errors);
            var (lab, e) = await svc.SaveDestinationAsync(new(null, "medlab", "Medlab", DestinationKind.HealthLink, outbox, "MEDLAB", "medlabcn", true, inbox), "admin");
            Assert.Empty(e);
            Assert.Equal(inbox, lab!.AckFolder);
            Assert.Empty(await svc.SaveSettingsAsync(new("TDSNELSON", lab.Id, 3, null), "admin"));
            var (req, errors) = await svc.CreateAsync(new(p.Id, null, null, ["CBC"], RequestPriority.Routine, false, RequestFunding.Public, null, null, null, "Dr Hall", null, null), "dr");
            Assert.Empty(errors);

            var check = (await svc.PreviewOrderAsync(req!.Id))!;
            Assert.Empty(check.Problems);
            Assert.Contains(check.Warnings, w => w.Contains("no HPI number", StringComparison.Ordinal));
            Assert.Contains("|ORM^O01|RQ000001-1|P|2.4|", check.Message);
            Assert.Contains("|^Dr Hall^^^^^^^|", check.Message); // XCN, no CPN so no NZMC authority

            var bad = "MSH|^~\\&|BRIGHTPAS||||20261225||ORM^O01|" + new string('X', 21) + "|P|2.3\rPID|1||NOPE1^^^NHI^NI||^A||1980|F\rORC|XO|\rOBR|1|RQ1||\r";
            var c = LabRequestService.CheckOrder(bad, DestinationKind.HealthLink);
            Assert.Contains("The HL7 version is not 2.4.", c.Problems);
            Assert.Contains("The message control id must be 1 to 20 characters.", c.Problems);
            Assert.Contains("The laboratory's receiving application and HealthLink EDI account are missing.", c.Problems);
            Assert.Contains("The patient's NHI number is not valid.", c.Problems);
            Assert.Contains("ORC-1 must be NW (new order).", c.Problems);
            Assert.Contains("Test 1 has no code.", c.Problems);

            Assert.Null(await svc.SendAsync(req.Id, "dr"));
            Assert.Equal("This request has already been sent.", await svc.SendAsync(req.Id, "dr"));
            var sent = await File.ReadAllTextAsync(Directory.GetFiles(outbox).Single());
            Assert.StartsWith("MSH|^~\\&|BRIGHTPAS|TDSNELSON|MEDLAB|medlabcn|", sent);

            // The laboratory rejects it (v2.4 ERR with code&text), then we fix and send again; the second order is accepted.
            Directory.CreateDirectory(inbox);
            await File.WriteAllTextAsync(Path.Combine(inbox, "a1.hl7"), "MSH|^~\\&|MEDLAB|medlabcn|BRIGHTPAS|TDSNELSON|20261225||ACK^O01|M1|P|2.4\rMSA|AR|RQ000001-1|Unknown test code\rERR|OBR^1^4^203&Unknown test CBC\r");
            await File.WriteAllTextAsync(Path.Combine(inbox, "stray.ack"), "MSH|^~\\&|X|Y|||20261225||ACK|M2|P|2.4\rMSA|AA|NOT-OURS\r");
            Assert.Equal(1, await svc.ReadAcksAsync());
            var row = (await svc.GetAsync(req.Id))!;
            Assert.Equal(("Rejected", "Unknown test code; Unknown test CBC"), (row.Ack, row.AckText));
            Assert.True(File.Exists(Path.Combine(inbox, "done", "a1.hl7")));
            Assert.True(File.Exists(Path.Combine(inbox, "unmatched", "stray.ack")));
            Assert.Equal(0, await svc.ReadAcksAsync()); // each file read once

            Assert.Null(await svc.SendAsync(req.Id, "dr")); // send again after a rejection
            Assert.Equal(2, Directory.GetFiles(outbox).Length);
            await File.WriteAllTextAsync(Path.Combine(inbox, "a2.hl7"), "MSH|^~\\&|MEDLAB|medlabcn|BRIGHTPAS|TDSNELSON|20261225||ORR^O02|M3|P|2.4\nMSA|AA|RQ000001-2\n");
            Assert.Equal(1, await svc.ReadAcksAsync());
            row = (await svc.GetAsync(req.Id))!;
            Assert.Equal(("Accepted", (string?)null), (row.Ack, row.AckText));
            Assert.Null(LabRequestService.ParseAck("MSH|^~\\&|X\rMSA|ZZ|RQ1\r"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static IReadOnlyList<ShortNoticeEntry> ShortNoticeService_Match(ShortNoticeEntry e, Guid clinicId, DateTimeOffset at, DateTimeOffset now) =>
        SelfBookService.Match([e], ShortNoticeKind.Clinic, clinicId, at, 15, now);
}
