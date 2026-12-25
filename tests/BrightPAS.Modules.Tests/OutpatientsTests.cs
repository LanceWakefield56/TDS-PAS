using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Outpatients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.56.0 Outpatients and telehealth: clinics and sessions, free times, booking rules, video links, arrive → start → outcome,
/// did-not-attend, cancelling a session, follow-ups due, figures, settings and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class OutpatientsTests
{
    private static readonly DateOnly Today = new(2026, 11, 9);

    private static async Task<(Clinic Clinic, ClinicSession Today, ClinicSession Later)> SetUpAsync(OutpatientService svc)
    {
        var (c, e) = await svc.SaveClinicAsync(new(null, "gsurg", "General surgery clinic", "General surgery", "Dr Hall", "Room 1", null, VisitMode.InPerson, 30, 15, true), "admin");
        Assert.Empty(e);
        var (t, e2) = await svc.AddSessionAsync(new(c!.Id, Today, new(9, 0), new(11, 0), null), "admin");
        Assert.Empty(e2);
        var (l, e3) = await svc.AddSessionAsync(new(c.Id, Today.AddDays(7), new(13, 0), new(14, 0), "Dr Locum"), "admin");
        Assert.Empty(e3);
        return (c, t!, l!);
    }

    [Fact]
    public async Task Booking_follows_the_session_times_and_a_visit_goes_from_arrival_to_outcome()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<OutpatientService>();
        var (clinic, today, later) = await SetUpAsync(svc);
        Assert.Equal("GSURG", clinic.Code);
        Assert.Equal(("Dr Hall", "Dr Locum"), (today.Clinician, later.Clinician));
        Assert.Contains("already has a session", (await svc.AddSessionAsync(new(clinic.Id, Today, new(10, 0), new(12, 0), null), "admin")).Errors.Single());
        Assert.Contains("end after it starts", (await svc.AddSessionAsync(new(clinic.Id, Today.AddDays(1), new(10, 0), new(9, 0), null), "admin")).Errors.Single());

        Assert.Equal(7, (await svc.FreeTimesAsync(today.Id, VisitKind.New)).Count); // 09:00 … 10:30 in 15-minute steps for a 30-minute visit
        var (a, errors) = await svc.BookAsync(new(today.Id, p.Id, new(9, 0), VisitKind.New, null, "Gallstones"), "rec");
        Assert.Empty(errors);
        Assert.Equal(("OP000001", 30, VisitMode.InPerson, (string?)null), (a!.Number, a.Minutes, a.Mode, a.VideoRoom));
        Assert.Equal(NzTime.FromLocal(Today, new TimeOnly(9, 0)), a.StartsAt);
        Assert.Equal("That time is already booked.", (await svc.BookAsync(new(today.Id, p2.Id, new(9, 15), VisitKind.FollowUp, null, null), "rec")).Errors.Single());
        Assert.Contains("Choose a time between", (await svc.BookAsync(new(today.Id, p2.Id, new(10, 45), VisitKind.New, null, null), "rec")).Errors.Single());
        var other = (await svc.SaveClinicAsync(new(null, "ORTHO", "Orthopaedic clinic", "Orthopaedics", null, null, null, VisitMode.InPerson, 30, 15, true), "admin")).Clinic!;
        var otherSession = (await svc.AddSessionAsync(new(other.Id, Today, new(9, 0), new(10, 0), null), "admin")).Session!;
        Assert.Contains("already has an appointment", (await svc.BookAsync(new(otherSession.Id, p.Id, new(9, 15), VisitKind.FollowUp, null, null), "rec")).Errors.Single());
        Assert.DoesNotContain(new TimeOnly(9, 15), await svc.FreeTimesAsync(today.Id, VisitKind.FollowUp));

        Assert.Equal("Mark the patient arrived first.", await svc.StartAsync(a.Id, "dr"));
        Assert.Equal("The appointment time has not come yet.", await svc.DidNotAttendAsync((await svc.BookAsync(new(later.Id, p2.Id, new(13, 0), VisitKind.FollowUp, null, null), "rec")).Appointment!.Id, "rec"));
        Assert.Null(await svc.ArriveAsync(a.Id, "rec"));
        h.Clock.Advance(TimeSpan.FromMinutes(20));
        Assert.Equal(20, (await svc.DayAsync(Today, clinic.Id)).Single().Appointments.Single().WaitingMinutes);
        Assert.Null(await svc.StartAsync(a.Id, "dr"));
        Assert.Equal("Say in how many weeks to follow up (1 to 104).", await svc.CompleteAsync(a.Id, new(VisitOutcome.FollowUp, null, null), "dr"));
        Assert.Contains("Add a note", await svc.CompleteAsync(a.Id, new(VisitOutcome.ReferredOn, null, null), "dr"));
        Assert.Null(await svc.CompleteAsync(a.Id, new(VisitOutcome.FollowUp, 6, "Scan first"), "dr"));
        var done = (await svc.GetAsync(a.Id))!;
        Assert.Equal((AppointmentStatus.Completed, 6, "dr"), (done.Status, done.FollowUpWeeks!.Value, done.SeenBy));

        // Follow-up is due in 6 weeks; it shows once within the look-ahead, and goes when the next visit in that clinic is booked.
        Assert.Empty(await svc.FollowUpsDueAsync());
        Assert.Empty(await svc.SaveSettingsAsync(new(null, 60), "admin"));
        var due = Assert.Single(await svc.FollowUpsDueAsync());
        Assert.Equal((Today.AddDays(42), false), (due.Due, due.Overdue));
        await svc.AddSessionAsync(new(clinic.Id, Today.AddDays(40), new(9, 0), new(10, 0), null), "admin");
        var s40 = (await svc.DayAsync(Today.AddDays(40))).Single();
        Assert.Empty((await svc.BookAsync(new(s40.Id, p.Id, new(9, 0), VisitKind.FollowUp, null, null), "rec")).Errors);
        Assert.Empty(await svc.FollowUpsDueAsync());
    }

    [Fact]
    public async Task Video_visits_get_a_private_link_and_phone_visits_start_without_arriving()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<OutpatientService>();
        var (_, today, _) = await SetUpAsync(svc);
        var v = (await svc.BookAsync(new(today.Id, p.Id, new(9, 30), VisitKind.FollowUp, VisitMode.Video, null), "rec")).Appointment!;
        var ph = (await svc.BookAsync(new(today.Id, p2.Id, new(9, 45), VisitKind.FollowUp, VisitMode.Phone, null), "rec")).Appointment!;
        Assert.Matches("^bp-[0-9a-f]{24}$", v.VideoRoom!);
        Assert.Null(await svc.VideoLinkAsync(v.Id)); // no video service set yet
        Assert.Contains(await svc.SaveSettingsAsync(new("http://video.example.org/{room}", 28), "admin"), e => e.Contains("https://", StringComparison.Ordinal));
        Assert.Contains(await svc.SaveSettingsAsync(new("https://video.example.org/room", 28), "admin"), e => e.Contains("{room}", StringComparison.Ordinal));
        Assert.Empty(await svc.SaveSettingsAsync(new("https://video.example.org/{room}", 28), "admin"));
        Assert.Equal("https://video.example.org/" + v.VideoRoom, await svc.VideoLinkAsync(v.Id));
        Assert.Null(await svc.VideoLinkAsync(ph.Id));
        Assert.True((await svc.DayAsync(Today)).Single().Appointments.Single(a => a.Id == v.Id).HasVideoLink);

        Assert.Contains("start without arriving", await svc.ArriveAsync(ph.Id, "rec"));
        Assert.Null(await svc.StartAsync(ph.Id, "dr"));
        Assert.Null(await svc.CompleteAsync(ph.Id, new(VisitOutcome.Discharged, null, null), "dr"));
    }

    [Fact]
    public async Task Did_not_attend_cancellations_figures_and_merge()
    {
        await using var h = new ModulesHost();
        var p1 = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        var p3 = await h.PatientAsync("Brown", "Sam", null);
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<OutpatientService>();
        var (_, today, later) = await SetUpAsync(svc);
        var a1 = (await svc.BookAsync(new(today.Id, p1.Id, new(9, 0), VisitKind.New, null, null), "rec")).Appointment!;
        var a2 = (await svc.BookAsync(new(today.Id, p2.Id, new(9, 30), VisitKind.FollowUp, VisitMode.Video, null), "rec")).Appointment!;
        var a3 = (await svc.BookAsync(new(today.Id, p3.Id, new(10, 0), VisitKind.FollowUp, null, null), "rec")).Appointment!;
        h.Clock.Advance(TimeSpan.FromMinutes(45));
        Assert.Null(await svc.DidNotAttendAsync(a1.Id, "rec"));
        Assert.Null(await svc.StartAsync(a2.Id, "dr"));
        Assert.Null(await svc.CompleteAsync(a2.Id, new(VisitOutcome.AdmissionRequested, null, "Needs IV antibiotics"), "dr"));
        Assert.Equal("Say why (e.g. patient asked, clinician away).", await svc.CancelAsync(a3.Id, " ", "rec"));
        Assert.Null(await svc.CancelAsync(a3.Id, "Patient asked", "rec"));

        var s = await svc.StatsAsync(Today, Today);
        Assert.Equal((2, 1, 1, 50, 1, 1, 1, 1), (s.Booked, s.Attended, s.DidNotAttend, s.DnaPercent, s.Cancelled, s.New, s.FollowUp, s.Video));
        Assert.Equal("AdmissionRequested", Assert.Single(s.ByOutcome).Key);

        // Cancelling a session cancels its booked appointments; not once patients have been seen.
        Assert.Equal("Patients have already been seen in this session.", (await svc.CancelSessionAsync(today.Id, "Clinician sick", "admin")).Error);
        var b = (await svc.BookAsync(new(later.Id, p3.Id, new(13, 0), VisitKind.FollowUp, null, null), "rec")).Appointment!;
        Assert.Equal((1, (string?)null), await svc.CancelSessionAsync(later.Id, "Clinician sick", "admin"));
        Assert.Equal(("Cancelled", "Clinic cancelled: Clinician sick"), ((await svc.GetAsync(b.Id))!.Status.ToString(), (await svc.GetAsync(b.Id))!.CancelReason));
        Assert.Empty(await svc.FreeTimesAsync(later.Id, VisitKind.FollowUp));

        Assert.Equal(1, await svc.MergeAsync(p1.Id, p2.Id));
        Assert.Equal(2, (await svc.ForPatientAsync(p1.Id)).Count);
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<OpdDbContext>().Appointments.CountAsync(a => a.PatientId == p2.Id));
    }
}
