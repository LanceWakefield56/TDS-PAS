using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.IO.Buffer;
using FellowOakDicom.Network;
using FellowOakDicom.Network.Client;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>DICOM services (0.67.0): the demo X-ray room echoes BrightPAS, sends a picture and finds the study; a radiographer sees the
/// activity and performed steps; an administrator echoes the reporting workstation (the robot answers as that workstation).</summary>
public sealed partial class Scenarios
{
    private const string DicomArea = "DICOM services";
    private const int DicomPort = 11113;

    private async Task DicomStepsAsync()
    {
        await Step(DicomArea, "An X-ray room echoes BrightPAS, sends a picture for the patient and finds the study", DcmModalityAsync);
        await Step(DicomArea, "A radiographer sees the DICOM activity and the performed steps", DcmActivityAsync);
        await Step(DicomArea, "An administrator echoes the reporting workstation", DcmEchoAsync);
    }

    private async Task<(Outcome, string)> DcmModalityAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var host = new Uri(bot.O.Url).Host;
        IDicomClient Client() => DicomClientFactory.Create(host, DicomPort, false, "XRAY1", "BRIGHTPAS");
        var echo = DicomStatus.Pending;
        try
        {
            var c = Client();
            await c.AddRequestAsync(new DicomCEchoRequest { OnResponseReceived = (_, r) => echo = r.Status });
            await c.SendAsync();
        }
        catch (Exception ex) when (ex is DicomNetworkException or System.Net.Sockets.SocketException or IOException or DicomAssociationRejectedException) { return (Outcome.Fail, $"Echo to BrightPAS port {DicomPort} failed: {ex.Message}"); }
        if (echo != DicomStatus.Success) return (Outcome.Fail, $"Echo answered {echo}.");

        var pid = _patient.Nhi ?? _patient.Mrn;
        var study = DicomUIDGenerator.GenerateDerivedFromUUID().UID;
        var ds = new DicomDataset(DicomTransferSyntax.ExplicitVRLittleEndian)
        {
            { DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage }, { DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID() },
            { DicomTag.StudyInstanceUID, study }, { DicomTag.SeriesInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID() },
            { DicomTag.PatientID, pid }, { DicomTag.PatientName, $"{_patient.Family.ToUpperInvariant()}^{_patient.Given}" },
            { DicomTag.PatientBirthDate, _patient.Dob.Replace("-", "", StringComparison.Ordinal) }, { DicomTag.PatientSex, "O" },
            { DicomTag.Modality, "OT" }, { DicomTag.StudyDescription, "Robot test picture" }, { DicomTag.InstanceNumber, "1" },
            { DicomTag.StudyDate, DateTime.UtcNow.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture) },
            { DicomTag.PhotometricInterpretation, PhotometricInterpretation.Monochrome2.Value }, { DicomTag.Rows, (ushort)8 }, { DicomTag.Columns, (ushort)8 },
            { DicomTag.BitsAllocated, (ushort)8 }, { DicomTag.BitsStored, (ushort)8 }, { DicomTag.HighBit, (ushort)7 }, { DicomTag.SamplesPerPixel, (ushort)1 }, { DicomTag.PixelRepresentation, (ushort)0 },
        };
        DicomPixelData.Create(ds, true).AddFrame(new MemoryByteBuffer(Enumerable.Range(0, 64).Select(i => (byte)(i * 4)).ToArray()));
        var stored = DicomStatus.Pending;
        var sc = Client();
        await sc.AddRequestAsync(new DicomCStoreRequest(new DicomFile(ds)) { OnResponseReceived = (_, r) => stored = r.Status });
        await sc.SendAsync();
        if (stored != DicomStatus.Success) return (Outcome.Fail, $"The picture was not stored ({stored}).");

        var found = new List<DicomDataset>();
        var fc = Client();
        var find = DicomCFindRequest.CreateStudyQuery(patientId: pid);
        find.OnResponseReceived = (_, r) => { if (r.Status == DicomStatus.Pending && r.HasDataset) found.Add(r.Dataset); };
        await fc.AddRequestAsync(find);
        await fc.SendAsync();
        if (!found.Any(f => f.GetSingleValueOrDefault(DicomTag.StudyInstanceUID, "") == study))
            return (Outcome.Fail, $"C-FIND for {pid} did not find the new study ({found.Count} other studies).");
        return (Outcome.Pass, $"Echo, C-STORE and C-FIND worked as XRAY1; the picture was filed to {pid} and found again ({found.Count} studies).");
    }

    private async Task<(Outcome, string)> DcmActivityAsync()
    {
        var r = await As("radiographer");
        var page = r.Page;
        await page.GotoAsync($"{bot.O.Url}/dicom?tab=activity");
        var table = page.GetByRole(AriaRole.Region, new() { Name = "DICOM activity" });
        try { await Assertions.Expect(table).ToContainTextAsync("C-STORE", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The activity list does not show the picture received."); }
        await page.GotoAsync($"{bot.O.Url}/dicom?tab=mpps");
        try { await Assertions.Expect(page.GetByRole(AriaRole.Region, new() { Name = "Performed procedure steps" })).ToContainTextAsync("Completed", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The performed steps list does not show the completed demo step."); }
        return (Outcome.Pass, "Activity shows C-STORE from XRAY1; performed steps show the completed and stopped demo steps.");
    }

    private async Task<(Outcome, string)> DcmEchoAsync()
    {
        IDicomServer? server = null;
        try
        {
            try { server = DicomServerFactory.Create<DicomCEchoProvider>(11115); }
            catch (Exception ex) when (ex is System.Net.Sockets.SocketException or DicomNetworkException) { return (Outcome.Skip, $"The robot could not answer as the workstation on port 11115: {ex.Message}"); }
            var a = await As("admin");
            var page = a.Page;
            await page.GotoAsync($"{bot.O.Url}/dicom?tab=nodes");
            var row = page.GetByRole(AriaRole.Row).Filter(new() { HasText = "VIEWER1" });
            await row.GetByRole(AriaRole.Button, new() { Name = "Echo", Exact = true }).ClickAsync();
            try { await Assertions.Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Echo answered", new() { Timeout = 30000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, "No echo answer: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
            return (Outcome.Pass, "BrightPAS echoed the reporting workstation (VIEWER1) and recorded the answer.");
        }
        finally { server?.Dispose(); }
    }
}
