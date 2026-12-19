using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core;
using BrightPAS.Modules.Apps;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.73.0 Apps and devices: staff messages and paging with escalation, kiosk check-in matching and places, nurse call imports and wearable limits.</summary>
public sealed class AppsTests
{
    private static async Task<Patient> PatientAsync(IServiceProvider sp, string family, DateOnly dob) =>
        (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration(family, "Test Anne", dob, BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!;

    [Fact]
    public async Task Staff_messages_pages_and_escalation()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<StaffAppService>();
        Assert.Contains("Add at least one other person.", (await svc.StartAsync(new("Hi", null, ["nurse"], "x"), "nurse")).Errors);
        var (c, e) = await svc.StartAsync(new("Bed 4", null, ["drsmith", "DRSMITH"], "Please review"), "nurse");
        Assert.Empty(e);
        Assert.Equal(2, c!.Members.Count);
        Assert.Equal(1, await svc.UnreadAsync("drsmith"));
        Assert.Equal(0, await svc.UnreadAsync("nurse"));
        Assert.Single((await svc.ReadAsync(c.Id, "drsmith"))!);
        Assert.Equal(0, await svc.UnreadAsync("drsmith"));
        Assert.Null(await svc.ReadAsync(c.Id, "stranger"));
        Assert.Contains("Conversation not found.", await svc.PostAsync(c.Id, "hello", "stranger"));
        h.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Empty(await svc.PostAsync(c.Id, "On my way", "drsmith"));
        Assert.Equal(1, await svc.UnreadAsync("nurse"));

        var today = NzTime.Today(h.Clock);
        Assert.Contains("Nobody is on call for Surgery today.", (await svc.PageAsync(new("Surgery", PagePriority.Urgent, "Review", null, null), "nurse")).Errors);
        Assert.Contains("The backup must be someone else.", (await svc.SetOnCallAsync(new("Surgery", today, "drsmith", "DrSmith"), "roster")).Errors);
        Assert.Empty((await svc.SetOnCallAsync(new("Surgery", today, "drsmith", "drjones"), "roster")).Errors);
        Assert.Empty((await svc.SetOnCallAsync(new("Surgery", today, "drbrown", "drjones"), "roster")).Errors); // replaces
        Assert.Single(await svc.RotaAsync(today, 7));
        var (p, pe) = await svc.PageAsync(new("Surgery", PagePriority.Urgent, "Review bed 4", null, "ext 1"), "nurse");
        Assert.Empty(pe);
        Assert.Equal("drbrown", p!.To);
        var (r, _) = await svc.PageAsync(new("Surgery", PagePriority.Routine, "Sign letter", null, null), "nurse");
        Assert.Equal("Page not found.", await svc.AckAsync(p.Id, "nurse"));
        h.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal(1, await svc.EscalateDueAsync()); // urgent after 5 minutes; routine waits 15
        Assert.Contains(await svc.MyPagesAsync("drjones"), x => x.Id == p.Id && x.Status == PageStatus.Escalated);
        Assert.Null(await svc.AckAsync(p.Id, "drjones"));
        Assert.Equal("This page is already closed.", await svc.AckAsync(p.Id, "drbrown"));
        Assert.Null(await svc.AckAsync(r!.Id, "drbrown"));
        Assert.Equal(0, await svc.EscalateDueAsync());
    }

    [Fact]
    public async Task Kiosk_finds_one_patient_and_sends_them_to_the_right_place()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var k = sp.GetRequiredService<KioskService>();
        var dob = new DateOnly(1971, 3, 4);
        var p = await PatientAsync(sp, "Kioskova", dob);
        Assert.Equal(p.Id, (await k.FindAsync(" kioskova ", dob))!.Id);
        Assert.Null(await k.FindAsync("Kioskova", dob.AddDays(1)));
        await PatientAsync(sp, "Twinset", dob);
        await PatientAsync(sp, "Twinset", dob);
        Assert.Null(await k.FindAsync("Twinset", dob)); // two matches: see reception
        Assert.Empty((await k.SavePlaceAsync(new(null, "Reception", "Straight ahead.", null, true), "admin")).Errors);
        Assert.Empty((await k.SavePlaceAsync(new(null, "Clinic waiting room", "Turn left.", "clinic", true), "admin")).Errors);
        Assert.Contains("There is already a place with that name.", (await k.SavePlaceAsync(new(null, "Reception", "x", null, true), "admin")).Errors);
        var (c1, place1) = await k.RecordAsync(p.Id, "kiosk1", "General surgery clinic 10:00", true, "General surgery clinic");
        Assert.Equal("Clinic waiting room", place1!.Name);
        var (_, place2) = await k.RecordAsync(p.Id, "kiosk1", "No appointment", false, null);
        Assert.Equal("Reception", place2!.Name);
        Assert.Equal(2, (await k.TodayAsync()).Count);
        Assert.Contains("Give the interpreter's name when booked.", (await k.InterpreterAsync(new(null, p.Id, "Samoan", h.Clock.GetUtcNow().AddDays(1), 60, "Clinic", true, InterpreterStatus.Booked, null), "reception")).Errors);
        Assert.Empty((await k.InterpreterAsync(new(null, p.Id, "Samoan", h.Clock.GetUtcNow().AddDays(1), 60, "Clinic", true, InterpreterStatus.Requested, null), "reception")).Errors);
        Assert.Single(await k.InterpretersAsync());
        Assert.Equal(c1.PatientId, p.Id);
    }

    [Fact]
    public async Task Nurse_calls_locations_and_wearables_import()
    {
        Assert.Equal(("Heart rate over 130", null), NurseCallService.Check("HeartRate", 131));
        Assert.Equal((null, null), NurseCallService.Check("HeartRate", 130));
        Assert.Equal("Oxygen saturation under 92%", NurseCallService.Check("SpO2", 91).Warning);
        Assert.Equal("Temperature 38.5 °C or more", NurseCallService.Check("Temperature", 38.5m).Warning);
        Assert.NotNull(NurseCallService.Check("RespRate", 100).Error);
        Assert.NotNull(NurseCallService.Check("Glucose", 5).Error);
        Assert.Equal(new DateTimeOffset(2026, 7, 1, 9, 0, 0, TimeSpan.FromHours(12)), NurseCallService.ParseTime("2026-07-01T09:00")); // NZ winter
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.FromHours(13)), NurseCallService.ParseTime("2026-12-01 09:00")); // NZ summer
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero), NurseCallService.ParseTime("2026-12-01T09:00:00Z"));
        Assert.Null(NurseCallService.ParseTime("soon"));

        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var svc = sp.GetRequiredService<NurseCallService>();
        var p = await PatientAsync(sp, "Wearable", new DateOnly(1960, 1, 1));
        Assert.Empty((await svc.SaveTagAsync(new(null, "eq-1", TagKind.Equipment, "Bladder scanner", null, true), "it")).Errors);
        Assert.Contains("That tag code is already in use.", (await svc.SaveTagAsync(new(null, "EQ-1", TagKind.Staff, "x", null, true), "it")).Errors);
        Assert.Contains("Choose the patient.", (await svc.SaveTagAsync(new(null, "PT-1", TagKind.Patient, "x", null, true), "it")).Errors);
        var now = h.Clock.GetUtcNow();
        var text = string.Join("\n",
            "# test file", $"call,Room 1,Call,{now.AddMinutes(-10):O}", $"answer,Room 1,{now.AddMinutes(-6):O}", $"call,Room 2,emergency,{now.AddMinutes(-2):O}",
            $"seen,eq-1,Recovery,{now.AddMinutes(-5):O}", $"seen,EQ-1,Ward 2,{now.AddMinutes(-30):O}", "seen,NOPE,Ward 1",
            $"reading,{p.Mrn},heartrate,135", $"reading,{p.Mrn},SpO2,97", "reading,ZZZ0000,SpO2,97", "call,Room 3,Shout", "hello");
        var (done, errors) = await svc.ImportAsync(text, "feed");
        Assert.Equal(7, done);
        Assert.Equal(["Line 7: Tag NOPE is not registered.", "Line 10: No patient with number ZZZ0000.", "Line 11: Expected call,Location,Kind (Call, Bathroom, StaffAssist or Emergency).", "Line 12: Lines start with call, answer, seen or reading."], errors);
        var open = Assert.Single(await svc.OpenAsync());
        Assert.Equal(CallKind.Emergency, open.Kind);
        var stats = await svc.StatsAsync(7);
        Assert.Equal((2, 1, 4.0), (stats.Calls, stats.Answered, stats.AverageMinutes!.Value));
        Assert.Equal("Recovery", Assert.Single(await svc.TagsAsync("scanner")).Zone); // older sighting doesn't move it back
        Assert.Equal("Heart rate over 130", Assert.Single(await svc.AlertsAsync(12)).Warning);
        Assert.Equal(2, (await svc.ReadingsAsync(p.Id)).Count);
        Assert.Null(await svc.AnswerAsync(open.Id, "nurse"));
        Assert.Equal("This call has already been answered.", await svc.AnswerAsync(open.Id, "nurse"));
    }
}
