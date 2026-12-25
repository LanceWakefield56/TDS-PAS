using FellowOakDicom;
using FellowOakDicom.Network;
using FellowOakDicom.Network.Client;

namespace BrightPAS.Modules.Dicom;

/// <summary>BrightPAS calling another DICOM node (0.67.0): echo, send (C-STORE), query (C-FIND, study root) and retrieve (C-MOVE to BrightPAS).</summary>
public static class DicomScu
{
    private static IDicomClient Client(DcmNode node, string ourAe)
    {
        var c = DicomClientFactory.Create(node.Host, node.Port, node.UseTls, ourAe, node.AeTitle);
        c.ClientOptions.AssociationRequestTimeoutInMs = 15000;
        c.ClientOptions.ConnectionTimeoutInMs = 10000;
        return c;
    }

    private static string Why(Exception ex) => ex switch
    {
        DicomAssociationRejectedException r => $"the node refused the connection ({r.RejectReason}) – check that it knows BrightPAS's AE title and address",
        OperationCanceledException => "no answer in time",
        _ => ex.Message,
    };

    public static async Task<(bool Ok, string Message)> EchoAsync(DcmNode node, string ourAe, CancellationToken ct = default)
    {
        var status = DicomStatus.Pending;
        try
        {
            var c = Client(node, ourAe);
            await c.AddRequestAsync(new DicomCEchoRequest { OnResponseReceived = (_, r) => status = r.Status });
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(30));
            await c.SendAsync(cts.Token, DicomClientCancellationMode.ImmediatelyAbortAssociation);
        }
        catch (Exception ex) when (ex is DicomNetworkException or DicomAssociationRejectedException or DicomAssociationAbortedException or System.Net.Sockets.SocketException or IOException or OperationCanceledException or DicomRequestTimedOutException)
        {
            return (false, Why(ex));
        }
        return status == DicomStatus.Success ? (true, "Echo answered.") : (false, $"No echo answer ({status}).");
    }

    public static async Task<(int Sent, int Failed, string? Error)> SendAsync(DcmNode node, string ourAe, IEnumerable<byte[]> files, CancellationToken ct = default)
    {
        int sent = 0, failed = 0;
        try
        {
            var c = Client(node, ourAe);
            foreach (var bytes in files)
            {
                using var ms = new MemoryStream(bytes, writable: false);
                var f = await DicomFile.OpenAsync(ms, FileReadOption.ReadAll);
                await c.AddRequestAsync(new DicomCStoreRequest(f) { OnResponseReceived = (_, r) => { if (r.Status.State == DicomState.Success || r.Status.State == DicomState.Warning) sent++; else failed++; } });
            }
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromMinutes(10));
            await c.SendAsync(cts.Token, DicomClientCancellationMode.ImmediatelyAbortAssociation);
        }
        catch (Exception ex) when (ex is DicomNetworkException or DicomAssociationRejectedException or DicomAssociationAbortedException or System.Net.Sockets.SocketException or IOException or OperationCanceledException or DicomRequestTimedOutException or DicomFileException)
        {
            return (sent, failed, Why(ex));
        }
        return (sent, failed, null);
    }

    /// <summary>Returned by DicomScu.QueryAsync.</summary>
    public sealed record RemoteStudy(string StudyUid, string PatientId, string PatientName, string? BirthDate, string? StudyDate, string? Accession, string? Description, string? Modalities, int? Images);

    /// <summary>Asks another imaging system which studies it has for a patient (C-FIND).</summary>
    public static async Task<(IReadOnlyList<RemoteStudy> Studies, string? Error)> QueryAsync(DcmNode node, string ourAe, string? patientId, string? patientName, string? dates, string? accession, CancellationToken ct = default)
    {
        var found = new List<RemoteStudy>();
        string? error = null;
        try
        {
            var c = Client(node, ourAe);
            var req = DicomCFindRequest.CreateStudyQuery(patientId: patientId, patientName: patientName, studyDateTime: null, accession: accession);
            if (!string.IsNullOrWhiteSpace(dates)) req.Dataset.AddOrUpdate(DicomTag.StudyDate, dates.Trim());
            req.Dataset.AddOrUpdate(DicomTag.ModalitiesInStudy, "");
            req.Dataset.AddOrUpdate(DicomTag.NumberOfStudyRelatedInstances, "");
            req.Dataset.AddOrUpdate(DicomTag.PatientBirthDate, "");
            req.OnResponseReceived = (_, r) =>
            {
                if (r.Status == DicomStatus.Pending && r.HasDataset && found.Count < 500)
                {
                    var d = r.Dataset;
                    string? S(DicomTag t) => d.TryGetString(t, out var v) && v.Length > 0 ? v.Trim() : null;
                    found.Add(new RemoteStudy(S(DicomTag.StudyInstanceUID) ?? "", S(DicomTag.PatientID) ?? "", (S(DicomTag.PatientName) ?? "").Replace('^', ' '), S(DicomTag.PatientBirthDate),
                        S(DicomTag.StudyDate), S(DicomTag.AccessionNumber), S(DicomTag.StudyDescription),
                        d.TryGetValues<string>(DicomTag.ModalitiesInStudy, out var m) ? string.Join(',', m) : null,
                        int.TryParse(S(DicomTag.NumberOfStudyRelatedInstances), System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null));
                }
                else if (r.Status.State == DicomState.Failure) error = $"The node answered {r.Status}.";
            };
            await c.AddRequestAsync(req);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(60));
            await c.SendAsync(cts.Token, DicomClientCancellationMode.ImmediatelyAbortAssociation);
        }
        catch (Exception ex) when (ex is DicomNetworkException or DicomAssociationRejectedException or DicomAssociationAbortedException or System.Net.Sockets.SocketException or IOException or OperationCanceledException or DicomRequestTimedOutException)
        {
            return (found, Why(ex));
        }
        return (found.Where(s => s.StudyUid.Length > 0).ToList(), error);
    }

    /// <summary>Asks the node to send a study to BrightPAS (C-MOVE with BrightPAS as the destination). The pictures arrive through BrightPAS's own node.</summary>
    public static async Task<(int Completed, int Failed, string? Error)> RetrieveAsync(DcmNode node, string ourAe, string studyUid, CancellationToken ct = default)
    {
        int completed = 0, failed = 0;
        string? error = null;
        try
        {
            var c = Client(node, ourAe);
            var req = new DicomCMoveRequest(ourAe, studyUid);
            req.OnResponseReceived = (_, r) =>
            {
                if (r.Status.State is DicomState.Success or DicomState.Warning or DicomState.Failure && r.Command.Contains(DicomTag.NumberOfCompletedSuboperations))
                {
                    completed = r.Command.GetSingleValueOrDefault(DicomTag.NumberOfCompletedSuboperations, 0);
                    failed = r.Command.GetSingleValueOrDefault(DicomTag.NumberOfFailedSuboperations, 0);
                }
                if (r.Status.State == DicomState.Failure) error = $"The node answered {r.Status}.";
            };
            await c.AddRequestAsync(req);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromMinutes(10));
            await c.SendAsync(cts.Token, DicomClientCancellationMode.ImmediatelyAbortAssociation);
        }
        catch (Exception ex) when (ex is DicomNetworkException or DicomAssociationRejectedException or DicomAssociationAbortedException or System.Net.Sockets.SocketException or IOException or OperationCanceledException or DicomRequestTimedOutException)
        {
            return (completed, failed, Why(ex));
        }
        return (completed, failed, error);
    }
}
