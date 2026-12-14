using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.PublicHealth;

namespace BrightPAS.Modules.Tests;

/// <summary>0.64.0 Public health, infection control and immunisation. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class PublicHealthTests
{
    [Fact]
    public async Task Notifications_are_due_by_urgency_sent_acknowledged_withdrawn_and_filed()
    {
        await using var h = new ModulesHost();
        var real = await h.PatientAsync("Clarke", "Barbara", nhi: null, dob: new DateOnly(1960, 2, 3));
        var test = await h.PatientAsync();
        await using var scope = h.Scope();
        var ph = scope.ServiceProvider.GetRequiredService<PublicHealthService>();
        Assert.Equal(16, await ph.LoadStarterAsync("NZ", "admin"));
        Assert.Equal(0, await ph.LoadStarterAsync("NZ", "admin"));
        Assert.Equal(0, await ph.LoadStarterAsync("AU", "admin")); // every Australian starter code is already in the NZ list
        var cond = (await ph.ConditionsAsync()).ToDictionary(c => c.Code, c => c);
        Assert.Equal(Urgency.Immediate, cond["MEASLES"].Urgency);

        Assert.Equal(3, (await ph.NotifyAsync(new(Guid.NewGuid(), Guid.NewGuid(), "maybe", null, null), "nurse")).Errors.Count);
        Assert.Single((await ph.NotifyAsync(new(real.Id, cond["PERT"].Id, "Probable", new DateOnly(2026, 11, 10), null), "nurse")).Errors);
        var (n1, _) = await ph.NotifyAsync(new(real.Id, cond["PERT"].Id, "probable", new DateOnly(2026, 11, 2), "Cough"), "nurse");
        Assert.NotNull(n1);
        Assert.Equal("PH-000001", n1.Number);
        Assert.Equal("Probable", n1.Certainty);
        Assert.Equal(h.Clock.GetUtcNow().AddHours(24), n1.DueBy);
        var (n2, _) = await ph.NotifyAsync(new(test.Id, cond["MEASLES"].Id, "Suspected", null, null), "nurse");
        Assert.Equal(h.Clock.GetUtcNow().AddHours(1), n2!.DueBy);

        h.Clock.Advance(TimeSpan.FromHours(2));
        var overdue = await ph.NotificationsAsync("overdue");
        Assert.Equal("PH-000002", Assert.Single(overdue).Number);

        // Phone needs the person spoken to; sent → acknowledged; withdraw needs a reason.
        Assert.Single(await ph.MarkSentAsync(n2.Id, new("Phone", null), "nurse"));
        Assert.Single(await ph.MarkSentAsync(n2.Id, new("Pigeon", "x"), "nurse"));
        Assert.Empty(await ph.MarkSentAsync(n2.Id, new("phone", "Dr Smith, MOH"), "nurse"));
        Assert.Single(await ph.MarkSentAsync(n2.Id, new("Phone", "again"), "nurse"));
        Assert.Empty(await ph.AcknowledgeAsync(n2.Id, "MOH-123", "nurse"));
        Assert.Single(await ph.WithdrawAsync(n2.Id, " ", "nurse"));
        Assert.Empty(await ph.WithdrawAsync(n2.Id, "Measles IgM negative", "nurse"));
        Assert.Equal("Withdrawn", (await ph.NotificationsAsync("all")).Single(x => x.Number == "PH-000002").Status);

        // The file holds drafts for real patients only and marks them sent by file.
        var (_, _) = await ph.NotifyAsync(new(test.Id, cond["SALM"].Id, "Confirmed", null, null), "nurse");
        var (csv, count) = await ph.NotificationFileAsync("nurse");
        Assert.Equal(1, count);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(PublicHealthService.FileHeader, lines[0]);
        Assert.StartsWith("PH-000001,PERT,Pertussis (whooping cough),Probable,2026-11-02,", lines[1], StringComparison.Ordinal);
        Assert.Contains(",Clarke,Barbara,1960-02-03,", lines[1], StringComparison.Ordinal);
        Assert.Equal(2, lines.Length);
        var all = await ph.NotificationsAsync("all");
        Assert.Equal("Sent", all.Single(x => x.Number == "PH-000001").Status);
        Assert.Equal("File", all.Single(x => x.Number == "PH-000001").SentHow);
        Assert.Equal("Draft", all.Single(x => x.Number == "PH-000003").Status);
    }

    [Fact]
    public async Task Infections_isolation_alerts_outbreaks_contacts_and_merge()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var q = await h.PatientAsync("Robinson", "Gary", nhi: null, dob: new DateOnly(1971, 3, 9));
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var ic = sp.GetRequiredService<InfectionService>();
        var pats = sp.GetRequiredService<PatientsDbContext>();
        var db = sp.GetRequiredService<PhDbContext>();

        Assert.Equal(2, (await ic.RecordAsync(new(Guid.NewGuid(), " ", InfectionKind.Colonised, false, null, null, Precaution.Standard, false), "ipc")).Errors.Count);
        Assert.Single((await ic.RecordAsync(new(p.Id, "MRSA", InfectionKind.Colonised, false, null, null, Precaution.Standard, true), "ipc")).Errors);
        var (i, _) = await ic.RecordAsync(new(p.Id, "MRSA", InfectionKind.Colonised, true, "Nose", "Ward 3", Precaution.Contact, true), "ipc");
        Assert.NotNull(i);
        var alert = await pats.Alerts.SingleAsync(a => a.PatientId == p.Id);
        Assert.True(alert.IsActive);
        Assert.Equal(AlertType.Infection, alert.Type);
        Assert.Equal("Isolation – contact precautions (MRSA)", alert.Description);
        Assert.Single(await ic.IsolateAsync(i.Id, Precaution.Contact, "ipc"));
        Assert.Single((await ic.InfectionsAsync("isolated")));

        Assert.Empty(await ic.EndIsolationAsync(i.Id, "ipc"));
        await pats.Entry(alert).ReloadAsync();
        Assert.False(alert.IsActive);
        Assert.Empty(await ic.InfectionsAsync("isolated"));
        Assert.Single(await ic.EndIsolationAsync(i.Id, "ipc"));

        // Outbreak with the case linked; closed outbreaks can't take cases.
        var (o, _) = await ic.SaveOutbreakAsync(new(null, "Ward 3 MRSA", "MRSA", "Ward 3", null), "ipc");
        Assert.Empty(await ic.LinkToOutbreakAsync(i.Id, o!.Id, "ipc"));
        Assert.Equal(1, (await ic.OutbreaksAsync()).Single().Cases);

        // Contacts: the patient themself and repeats are skipped.
        var t = h.Clock.GetUtcNow();
        var (added, _) = await ic.AddContactsAsync(i.Id, [new(q.Id, "Ward 3", t.AddDays(-2), t.AddDays(-1)), new(q.Id, "Ward 3", t.AddDays(-3), t.AddDays(-2)), new(p.Id, "Ward 3", t, t)], "ipc");
        Assert.Equal(1, added);
        Assert.Equal(0, (await ic.AddContactsAsync(i.Id, [new(q.Id, "Ward 3", t, t)], "ipc")).Added);
        var c = Assert.Single(await ic.ContactsAsync(i.Id));
        Assert.Equal("ToScreen", c.Status);
        var stats = await ic.StatsAsync();
        Assert.Equal((0, 1, 1, 1, 1), (stats.Isolated, stats.ActiveCases, stats.HospitalAcquired30Days, stats.OpenOutbreaks, stats.ContactsToScreen));
        Assert.Empty(await ic.SetContactAsync(c.Id, ContactStatus.Negative, "ipc"));
        Assert.Empty(await ic.ContactsAsync(null));

        // Clearing needs a reason and ends isolation and the alert.
        Assert.Empty(await ic.IsolateAsync(i.Id, Precaution.Droplet, "ipc"));
        Assert.Single(await ic.ClearAsync(i.Id, "", "ipc"));
        Assert.Empty(await ic.ClearAsync(i.Id, "Three negative screens", "ipc"));
        Assert.Empty(await ic.InfectionsAsync("active"));
        Assert.False(await pats.Alerts.AnyAsync(a => a.PatientId == p.Id && a.IsActive));
        Assert.Empty(await ic.CloseOutbreakAsync(o.Id, "ipc"));
        Assert.Single(await ic.LinkToOutbreakAsync(i.Id, o.Id, "ipc"));

        // Merge: q's own contact record of p's infection moves to p only if p isn't the case.
        Assert.True(await PublicHealthService.MergeAsync(db, p.Id, q.Id, CancellationToken.None) >= 0);
        Assert.Empty(await db.Contacts.Where(x => x.PatientId == q.Id).ToListAsync());
        Assert.Empty(await db.Contacts.ToListAsync());
    }

    [Fact]
    public async Task Immunisations_are_checked_filed_answered_and_corrected()
    {
        await using var h = new ModulesHost();
        var real = await h.PatientAsync("Clarke", "Barbara", nhi: null, dob: new DateOnly(1960, 2, 3));
        var test = await h.PatientAsync();
        await using var scope = h.Scope();
        var imm = scope.ServiceProvider.GetRequiredService<ImmunisationService>();
        Assert.Equal(10, await imm.LoadStarterAsync("admin"));
        var v = (await imm.VaccinesAsync()).ToDictionary(x => x.Code, x => x);
        Assert.Equal(4, (await imm.SaveVaccineAsync(new(null, "", "", "", 0, true), "admin")).Errors.Count);
        Assert.Single((await imm.SaveVaccineAsync(new(null, "flu", "Another flu", "Influenza", 1, true), "admin")).Errors);

        var today = new DateOnly(2026, 11, 9);
        Assert.Equal(2, (await imm.RecordAsync(new(real.Id, v["FLU"].Id, 2, today.AddDays(1), "B1", null, null, true, null, null), "nurse")).Errors.Count);
        Assert.Single((await imm.RecordAsync(new(real.Id, v["FLU"].Id, 1, today, null, null, "Left arm", true, null, null), "nurse")).Errors);
        Assert.Single((await imm.RecordAsync(new(real.Id, v["FLU"].Id, 1, today, "B1", today.AddDays(-1), "Left arm", true, null, null), "nurse")).Errors);
        Assert.Single((await imm.RecordAsync(new(real.Id, v["FLU"].Id, 1, today, "B1", null, "Bottom", true, null, null), "nurse")).Errors);
        Assert.Single((await imm.RecordAsync(new(real.Id, v["FLU"].Id, 1, new DateOnly(1950, 1, 1), null, null, null, false, null, null), "nurse")).Errors);
        var (flu, e) = await imm.RecordAsync(new(real.Id, v["FLU"].Id, 1, today, "B1", today.AddMonths(6), "Left arm", true, null, null), "nurse");
        Assert.Empty(e);
        Assert.Equal("nurse", flu!.GivenBy);
        Assert.Equal(RegisterStatus.NotSent, flu.Register);
        Assert.Single((await imm.RecordAsync(new(real.Id, v["FLU"].Id, 1, today, "B1", null, "Left arm", true, null, null), "nurse")).Errors);
        var (hist, _) = await imm.RecordAsync(new(real.Id, v["HEPB"].Id, 2, new DateOnly(2010, 5, 1), null, null, null, false, null, "GP record"), "nurse");
        Assert.Equal(RegisterStatus.NotForRegister, hist!.Register);
        var (tst, _) = await imm.RecordAsync(new(test.Id, v["FLU"].Id, 1, today, "B1", null, "Right arm", true, null, null), "nurse");
        Assert.Equal(RegisterStatus.NotForRegister, tst!.Register);

        var (csv, count) = await imm.RegisterFileAsync(false, "admin");
        Assert.Equal(1, count);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(ImmunisationService.RegisterHeader, lines[0]);
        Assert.StartsWith($"{flu.Id},,,Clarke,Barbara,1960-02-03,", lines[1], StringComparison.Ordinal);
        Assert.EndsWith(",FLU,1,2026-11-09,B1,2027-05-09,Left arm,nurse", lines[1], StringComparison.Ordinal);
        Assert.Equal(0, (await imm.RegisterFileAsync(false, "admin")).Count);

        var r = await imm.ReadResponseAsync($"{ImmunisationService.ResponseHeader}\n{flu.Id},rejected,,Batch not known\n{Guid.NewGuid()},accepted,X\nnope,accepted\n{hist.Id},accepted,Y\n{flu.Id},maybe", "admin");
        Assert.Equal((0, 1, 4), (r.Accepted, r.Rejected, r.Problems.Count));
        var rej = Assert.Single(await imm.RecordsAsync("rejected"));
        Assert.Equal("Batch not known", rej.RegisterMessage);
        Assert.Single(await imm.CorrectAsync(hist.Id, "X", null, null, "nurse"));
        Assert.Empty(await imm.CorrectAsync(flu.Id, "FLU-2026-A", null, null, "nurse"));
        Assert.Single(await imm.RecordsAsync("tosend"));
        Assert.Equal(1, (await imm.RegisterFileAsync(false, "admin")).Count);
        r = await imm.ReadResponseAsync($"{flu.Id},accepted,NIR-777,", "admin");
        Assert.Equal(1, r.Accepted);
        Assert.Equal("NIR-777", (await imm.RecordsAsync("all", real.Id)).Single(x => x.Id == flu.Id).RegisterReference);
        Assert.Equal(2, (await imm.RecordsAsync("all", real.Id)).Count);
    }
    [Fact]
    public async Task Lab_results_draft_notifications_once_and_send_as_hl7_or_fhir()
    {
        await using var h = new ModulesHost();
        var real = await h.PatientAsync("Clarke", "Barbara", nhi: null, dob: new DateOnly(1960, 2, 3));
        await using var scope = h.Scope();
        var ph = scope.ServiceProvider.GetRequiredService<PublicHealthService>();
        var eph = scope.ServiceProvider.GetRequiredService<ElectronicReportingService>();
        await ph.LoadStarterAsync("NZ", "admin");
        var cond = await ph.ConditionsAsync();
        Assert.Equal(["SALM"], ElectronicReportingService.Match(cond, "Faeces culture", "Salmonella enteritidis isolated").Select(c => c.Code));
        Assert.Equal(["TYPHOID"], ElectronicReportingService.Match(cond, "Blood culture", "Salmonella Typhi").Select(c => c.Code));
        Assert.Empty(ElectronicReportingService.Match(cond, "Faeces culture", "No Salmonella, Shigella or Campylobacter isolated"));
        Assert.Empty(ElectronicReportingService.Match(cond, "Full blood count", "Normal"));

        var at = h.Clock.GetUtcNow().AddHours(-3);
        LabFinding[] found = [new(real.Id, "LB000001/FCUL", "Faeces culture", "Campylobacter jejuni isolated", at), new(real.Id, "LB000002/FBC", "Full blood count", "Normal", at)];
        Assert.Equal(1, await eph.FromLabsAsync(found, "system"));
        Assert.Equal(0, await eph.FromLabsAsync(found, "system")); // same result never twice
        var n = (await ph.NotificationsAsync("open")).Single();
        Assert.Equal(("CAMPY", "Confirmed", "Lab"), (n.ConditionCode, n.Certainty, n.Source));
        Assert.Equal(at, n.DiagnosedAt);
        Assert.NotNull((await ph.SettingsAsync()).LabsScannedAt);

        var (hl7, ext, count) = await eph.SendAsync("HL7v2", "TDS", "nurse");
        Assert.Equal(("hl7", 1), (ext, count));
        Assert.StartsWith("MSH|^~\\&|BrightPAS|TDS|", hl7, StringComparison.Ordinal);
        Assert.Contains("|CLARKE", hl7.ToUpperInvariant(), StringComparison.Ordinal);
        Assert.Contains("OBX|1|CWE|CAMPY^Campylobacteriosis^L||Confirmed", hl7, StringComparison.Ordinal);
        Assert.Equal("Electronic", (await ph.NotificationsAsync("all")).Single().SentHow);
        Assert.Equal(0, (await eph.SendAsync("FHIR", "TDS", "nurse")).Count);

        await eph.FromLabsAsync([new(real.Id, "LB000003/RESP", "Respiratory PCR", "Bordetella pertussis DETECTED", at)], "system");
        var (json, ext2, _) = await eph.SendAsync("FHIR", "TDS", "nurse");
        Assert.Equal("json", ext2);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var res = doc.RootElement.GetProperty("entry").EnumerateArray().Select(e => e.GetProperty("resource").GetProperty("resourceType").GetString()).ToList();
        Assert.Equal(["Patient", "Condition"], res);

        Assert.Single(await ph.SaveSettingsAsync(new("MOH", null, null, "NIR", true, true, "XML"), "admin"));
        Assert.Empty(await ph.SaveSettingsAsync(new("MOH", null, null, "NIR", true, true, "fhir"), "admin"));
        Assert.Equal(("FHIR", true), ((await ph.SettingsAsync()).ElectronicFormat, (await ph.SettingsAsync()).AutoFromLabs));
    }
}
