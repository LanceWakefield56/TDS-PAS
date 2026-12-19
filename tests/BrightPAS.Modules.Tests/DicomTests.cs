using FellowOakDicom;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Dicom;
using BrightPAS.Modules.Pacs;

namespace BrightPAS.Modules.Tests;

/// <summary>0.67.0 DICOM services: node settings and nodes, MPPS, queries over the archive (filed studies only), worklist, SR and de-identified copies.</summary>
public sealed class DicomTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "brightpas-dicom-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }
    private static readonly DateOnly Dob = new(1980, 5, 17);
    private static DemoDicom.Patient Who(string id) => new(id, "NGATAI^Aroha Mere", Dob, "F");

    [Fact]
    public async Task Settings_and_nodes_are_checked_and_mpps_steps_end_once()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<DicomNodeService>();
        var s = await svc.SettingsAsync();
        Assert.False(s.Enabled);
        Assert.Equal(11113, s.Port);
        var bad = await svc.SaveSettingsAsync(new(true, "BAD\\AE", 0, true, null, false, "CR,TOOLONG"), "admin");
        Assert.Equal(4, bad.Count);
        Assert.Empty(await svc.SaveSettingsAsync(new(true, "brightpas", 11113, false, null, true, "cr, dx"), "admin"));
        Assert.Equal(("BRIGHTPAS", "CR,DX"), ((await svc.SettingsAsync()).AeTitle, (await svc.SettingsAsync()).WorklistModalities));

        Assert.Contains("That is BrightPAS's own AE title.", (await svc.SaveNodeAsync(new(null, "Me", "BRIGHTPAS", "127.0.0.1", 104, false, true, true, false, true), "admin")).Errors);
        Assert.Contains("Give the node's IP address or host name.", (await svc.SaveNodeAsync(new(null, "X", "XRAY1", "not a host!", 104, false, true, true, false, true), "admin")).Errors);
        var (n, e) = await svc.SaveNodeAsync(new(null, "X-ray room", "xray1", "10.0.0.5", 104, false, true, true, false, true), "admin");
        Assert.Empty(e);
        Assert.Equal("XRAY1", n!.AeTitle);
        Assert.Contains("Another node already has that AE title.", (await svc.SaveNodeAsync(new(null, "Copy", "XRAY1", "10.0.0.6", 104, false, true, true, false, true), "admin")).Errors);
        Assert.NotNull(await svc.NodeByAeAsync("xray1"));

        Assert.True((await svc.MppsCreateAsync(new("1.2.3", "XRAY1", "ACC1", null, "DX", "ZSC21TN", "Chest"), null)).Ok);
        Assert.False((await svc.MppsCreateAsync(new("1.2.3", "XRAY1", "ACC1", null, "DX", "ZSC21TN", "Chest"), null)).Ok);
        var (ok, _, step) = await svc.MppsSetAsync("1.2.3", "COMPLETED", 3, null);
        Assert.True(ok);
        Assert.Equal((MppsStatus.Completed, 3), (step!.Status, step.Images));
        Assert.Equal("this performed step has already ended", (await svc.MppsSetAsync("1.2.3", "DISCONTINUED", 0, "x")).Error);
        Assert.Equal("no such performed step", (await svc.MppsSetAsync("9.9", "COMPLETED", 0, null)).Error);

        await svc.LogAsync(DcmDirection.In, "C-ECHO", "XRAY1 10.0.0.5", true);
        Assert.Single(await svc.ActivityAsync());
    }

    [Fact]
    public void Criteria_read_ranges_wildcards_and_names()
    {
        Assert.Equal((new DateOnly(2026, 1, 2), new DateOnly(2026, 1, 2)), DicomCriteria.Range("20260102"));
        Assert.Equal((new DateOnly(2026, 1, 2), (DateOnly?)null), DicomCriteria.Range("20260102-"));
        Assert.Equal(((DateOnly?)null, new DateOnly(2026, 2, 3)), DicomCriteria.Range("-20260203"));
        Assert.Equal((new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 13)), DicomCriteria.Range("2026-12-13"));
        Assert.True(DicomCriteria.Match("NGA*", "NGATAI"));
        Assert.True(DicomCriteria.Match("ZSC2?TN", "zsc21tn"));
        Assert.False(DicomCriteria.Match("SMITH", "SMITHERS"));
        Assert.True(DicomCriteria.Match(DicomCriteria.NameKey("NGATAI^Aroha*"), DicomCriteria.NameKey("NGATAI^Aroha Mere")));
        var ds = new DicomDataset().NotValidated();
        ds.Add(DicomTag.QueryRetrieveLevel, "SERIES"); ds.Add(DicomTag.StudyInstanceUID, "1.2", "1.3"); ds.Add(DicomTag.PatientID, "*");
        var c = DicomCriteria.FromDataset(ds);
        Assert.Equal(("SERIES", 2, (string?)null), (c.Level, c.StudyUids!.Count, c.PatientId));
    }

    [Fact]
    public async Task Finds_filed_studies_serves_worklist_writes_sr_and_deidentifies()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var imaging = sp.GetRequiredService<ImagingService>();
        Assert.Empty(await imaging.SaveSettingsAsync(new(_dir, null, true), "admin"));
        var p = await h.PatientAsync();
        var study = ImagingDicom.NewUid();
        var series = ImagingDicom.NewUid();
        for (var i = 1; i <= 2; i++)
            Assert.True((await imaging.StoreAsync(DemoDicom.Xray(Who("ZSC21TN"), study, series, "ACC-67", new DateOnly(2026, 11, 17), "DX", "KNEE", "Left knee", i, i, 32, 24), ImageSource.Network, "test")).Filed);
        // Not matched to anyone: stays inside BrightPAS.
        Assert.False((await imaging.StoreAsync(DemoDicom.Xray(Who("EXT-1"), ImagingDicom.NewUid(), ImagingDicom.NewUid(), null, new DateOnly(2026, 11, 17), "CR", "CHEST", "Chest", 1, 1, 32, 24), ImageSource.Network, "test")).Filed);

        var q = sp.GetRequiredService<DicomQuery>();
        var studies = await q.FindAsync(new DicomCriteria("STUDY", DateFrom: new DateOnly(2026, 11, 1)), "BRIGHTPAS");
        var st = Assert.Single(studies);
        Assert.Equal(("ZSC21TN", "ACC-67", "2"), (st.GetString(DicomTag.PatientID), st.GetString(DicomTag.AccessionNumber), st.GetString(DicomTag.NumberOfStudyRelatedInstances)));
        Assert.Single(await q.FindAsync(new DicomCriteria("PATIENT", PatientName: "NG*TAI^Aroha*"), "BRIGHTPAS"));
        Assert.Single(await q.FindAsync(new DicomCriteria("SERIES", StudyUids: [study]), "BRIGHTPAS"));
        Assert.Equal(2, (await q.FindAsync(new DicomCriteria("IMAGE", StudyUids: [study]), "BRIGHTPAS")).Count);
        Assert.Empty(await q.FindAsync(new DicomCriteria("STUDY", PatientId: "EXT-1"), "BRIGHTPAS"));
        var (items, pid) = await q.InstancesAsync(new DicomCriteria("IMAGE", StudyUids: [study]));
        Assert.Equal((2, (Guid?)p.Id), (items.Count, pid));

        // Worklist from imaging requests.
        var (req, errs) = await imaging.CreateRequestAsync(new(p.Id, null, "CR", "Chest PA", "chest", null, new DateOnly(2026, 11, 18)), "nurse");
        Assert.Empty(errs);
        var wlq = new DicomDataset();
        wlq.Add(new DicomSequence(DicomTag.ScheduledProcedureStepSequence, new DicomDataset { { DicomTag.Modality, "CR" }, { DicomTag.ScheduledProcedureStepStartDate, "20261118" } }));
        var wl = Assert.Single(await q.WorklistAsync(wlq, "XRAY1", [], new DateOnly(2026, 11, 18)));
        Assert.Equal(req!.AccessionNumber, wl.GetString(DicomTag.AccessionNumber));
        Assert.Empty(await q.WorklistAsync(wlq, "XRAY1", ["US"], new DateOnly(2026, 11, 18)));
        Assert.Equal(req.Id, await q.RequestIdAsync(req.AccessionNumber));

        // Report as SR: joins the study and reads back.
        var patient = await sp.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.FindAsync(p.Id);
        var sr = DicomSr.BasicText(study, "ACC-67", patient!, "ZSC21TN", "No fracture.", "Dr Ana Ruiz", DateTimeOffset.UtcNow, "BrightPAS");
        Assert.Contains("No fracture.", DicomSr.Text(sr.Dataset));
        using var ms = new MemoryStream();
        await sr.SaveAsync(ms);
        Assert.True((await imaging.StoreAsync(ms.ToArray(), ImageSource.Upload, "test")).Filed);
        Assert.Equal(3, (await q.InstancesAsync(new DicomCriteria("IMAGE", StudyUids: [study]))).Items.Count);

        // De-identified copy: no name or NHI, new consistent UIDs.
        var d = new DicomDeidentifier("TEACH-001");
        var a = ImagingDicom.Open(d.Deidentify((await q.ReadAsync(items[0].Image))!)).Dataset;
        var b = ImagingDicom.Open(d.Deidentify((await q.ReadAsync(items[1].Image))!)).Dataset;
        Assert.Equal(("TEACH-001", "TEACH-001", "YES"), (a.GetString(DicomTag.PatientName), a.GetString(DicomTag.PatientID), a.GetString(DicomTag.PatientIdentityRemoved)));
        Assert.NotEqual(study, a.GetString(DicomTag.StudyInstanceUID));
        Assert.Equal(a.GetString(DicomTag.StudyInstanceUID), b.GetString(DicomTag.StudyInstanceUID));
        Assert.False(a.TryGetString(DicomTag.PatientBirthDate, out var dob) && dob.Length > 0);
    }
}
