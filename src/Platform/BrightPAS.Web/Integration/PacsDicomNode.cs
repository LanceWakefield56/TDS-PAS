using System.Net;
using System.Net.Sockets;
using System.Text;
using FellowOakDicom;
using FellowOakDicom.Network;
using BrightPAS.Licensing;
using BrightPAS.Modules.Dicom;
using BrightPAS.Modules.Pacs;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>Input to PacsDicomHost.Update.</summary>
public sealed record PacsNodeStatus(bool Enabled, bool Listening, int Port, string AeTitle, bool Tls, string? Error, DateTimeOffset? LastActivity, int Stored, int Queries, int Retrieved);

/// <summary>
/// The imaging archive's DICOM node (0.67.0, ADR 0084): Verification, Storage, Query/Retrieve (patient and study root C-FIND, C-MOVE,
/// C-GET), Modality Worklist and MPPS, optionally over TLS. Only registered, active nodes calling from their own address are served, and
/// each may only do what its row allows. Runs when the "dicom" module is licensed (with Imaging) and switched on in its settings.
/// </summary>
public sealed class PacsDicomHost(IServiceScopeFactory scopes, ILogger<PacsDicomHost> log, TimeProvider clock) : BackgroundService
{
    private readonly object _gate = new();
    private IDicomServer? _server;
    private PacsNodeStatus _status = new(false, false, 0, "", false, null, null, 0, 0, 0);
    private readonly SemaphoreSlim _reload = new(0);
    private string _signature = "";
    public PacsNodeStatus Status { get { lock (_gate) return _status; } }
    internal void Update(Func<PacsNodeStatus, PacsNodeStatus> f) { lock (_gate) _status = f(_status); }
    public void Reload() => _reload.Release();

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromSeconds(2), ct).ContinueWith(_ => { }, CancellationToken.None);
        var nextPrune = DateTimeOffset.MinValue;
        while (!ct.IsCancellationRequested)
        {
            try { await ConfigureAsync(ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Imaging DICOM node could not be configured."); }
            if (clock.GetUtcNow() > nextPrune)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    if (scope.ServiceProvider.GetRequiredService<LicenceCache>().Status.AccessTo(DicomModule.Id) != ModuleAccess.None)
                        await scope.ServiceProvider.GetRequiredService<DicomNodeService>().PruneAsync(ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "DICOM activity clean-up failed."); }
                nextPrune = clock.GetUtcNow().AddHours(12);
            }
            await _reload.WaitAsync(TimeSpan.FromMinutes(1), ct).ContinueWith(_ => { }, CancellationToken.None);
        }
        Stop();
    }

    /// <summary>Builds what the listener needs: our AE title, the registered nodes and their addresses.</summary>
    public static async Task<PacsScpContext> ContextAsync(IServiceProvider sp, IServiceScopeFactory scopes, PacsDicomHost? host, ILogger log, CancellationToken ct = default)
    {
        var svc = sp.GetRequiredService<DicomNodeService>();
        var s = await svc.SettingsAsync(ct);
        var nodes = new List<(DcmNode, IPAddress[])>();
        foreach (var n in (await svc.NodesAsync(ct)).Where(n => n.IsActive))
        {
            IPAddress[] ips;
            if (IPAddress.TryParse(n.Host, out var ip)) ips = [ip.MapToIPv4()];
            else
            {
                try { ips = (await Dns.GetHostAddressesAsync(n.Host, ct)).Select(a => a.MapToIPv4()).ToArray(); }
                catch (SocketException) { ips = []; log.LogWarning("DICOM node {Ae}: host {Host} not found.", n.AeTitle, n.Host); }
            }
            nodes.Add((n, ips));
        }
        var mods = (s.WorklistModalities ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        return new PacsScpContext(s.AeTitle, nodes, mods, scopes, host, log);
    }

    private async Task ConfigureAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var lic = sp.GetRequiredService<LicenceCache>().Status;
        var licensed = lic.AccessTo(DicomModule.Id) == ModuleAccess.Full && lic.AccessTo(ImagingModule.Id) == ModuleAccess.Full;
        var s = await sp.GetRequiredService<DicomNodeService>().SettingsAsync(ct);
        var nodes = await sp.GetRequiredService<DicomNodeService>().NodesAsync(ct);
        var on = licensed && s.Enabled;
        var sig = $"{on}|{s.AeTitle}|{s.Port}|{s.Tls}|{s.Certificate}|{s.WorklistModalities}|{string.Join(',', nodes.Select(n => $"{n.Id}:{n.UpdatedAt.Ticks}"))}";
        if (sig == _signature && (_server is not null || !on)) return;
        Stop();
        _signature = sig;
        Update(x => x with { Enabled = on, Listening = false, Port = s.Port, AeTitle = s.AeTitle, Tls = s.Tls, Error = null });
        if (!on) return;
        try
        {
            var ctx = await ContextAsync(sp, scopes, this, log, ct);
            FellowOakDicom.Network.Tls.ITlsAcceptor? tls = s.Tls
                ? new FellowOakDicom.Network.Tls.DefaultTlsAcceptor(BrightPAS.Modules.Messaging.TlsSupport.Find(s.Certificate) ?? throw new InvalidOperationException("the TLS certificate was not found in the certificate store"))
                { Protocols = BrightPAS.Modules.Messaging.TlsSupport.Protocols }
                : null;
            var server = DicomServerFactory.Create<PacsDicomScp>(s.Port, tls, userState: ctx);
            if (server.Exception is { } ex) throw ex;
            lock (_gate) _server = server;
            Update(x => x with { Listening = true });
            log.LogInformation("Imaging DICOM node {Ae} listening on port {Port}{Tls} for {Nodes} node(s).", s.AeTitle, s.Port, s.Tls ? " (TLS)" : "", ctx.Nodes.Count);
        }
        catch (Exception ex) when (ex is SocketException or DicomNetworkException or InvalidOperationException)
        {
            Update(x => x with { Error = $"Could not listen on port {s.Port}: {ex.Message} (another DICOM listener in BrightPAS or another program may be using this port – choose another)." });
            log.LogError(ex, "Imaging DICOM node could not start.");
        }
    }

    private void Stop()
    {
        lock (_gate) { _server?.Dispose(); _server = null; }
        Update(x => x with { Listening = false });
    }

    public override void Dispose() { Stop(); _reload.Dispose(); base.Dispose(); }
}

/// <summary>Returned by PacsDicomHost.ContextAsync.</summary>
public sealed record PacsScpContext(string AeTitle, IReadOnlyList<(DcmNode Node, IPAddress[] Ips)> Nodes, IReadOnlySet<string> WorklistModalities,
    IServiceScopeFactory Scopes, PacsDicomHost? Host, ILogger Log);

/// <summary>Receives images and answers worklist and query requests over DICOM.</summary>
public sealed class PacsDicomScp(INetworkStream stream, Encoding fallbackEncoding, ILogger log, DicomServiceDependencies dependencies)
    : DicomService(stream, fallbackEncoding, log, dependencies), IDicomServiceProvider, IDicomCEchoProvider, IDicomCStoreProvider, IDicomCFindProvider,
      IDicomCMoveProvider, IDicomCGetProvider, IDicomNServiceProvider
{
    private PacsScpContext Ctx => (PacsScpContext)UserState;
    private DcmNode? _node;
    private string _party = "";
    private int _stored, _storeFailed;

    private static readonly DicomUID[] QueryClasses = [DicomUID.PatientRootQueryRetrieveInformationModelFind, DicomUID.StudyRootQueryRetrieveInformationModelFind];
    private static readonly DicomUID[] MoveClasses = [DicomUID.PatientRootQueryRetrieveInformationModelMove, DicomUID.StudyRootQueryRetrieveInformationModelMove];
    private static readonly DicomUID[] GetClasses = [DicomUID.PatientRootQueryRetrieveInformationModelGet, DicomUID.StudyRootQueryRetrieveInformationModelGet];

    private async Task LogAsync(DcmDirection dir, string op, bool ok, int count = 0, string? detail = null)
    {
        try
        {
            await using var scope = Ctx.Scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DicomNodeService>().LogAsync(dir, op, _party, ok, count, detail);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Microsoft.EntityFrameworkCore.DbUpdateException) { Ctx.Log.LogWarning(ex, "DICOM activity not logged."); }
        Ctx.Host?.Update(x => x with { LastActivity = DateTimeOffset.UtcNow });
    }

    /// <summary>Decides whether an imaging device may connect, by its name and address.</summary>
    public async Task OnReceiveAssociationRequestAsync(DicomAssociation association)
    {
        var ctx = Ctx;
        var ip = IPAddress.TryParse(association.RemoteHost, out var a) ? a.MapToIPv4() : null;
        var calling = (association.CallingAE ?? "").Trim().ToUpperInvariant();
        _party = $"{calling} {ip}";
        if (!string.Equals(association.CalledAE?.Trim(), ctx.AeTitle, StringComparison.OrdinalIgnoreCase))
        {
            await LogAsync(DcmDirection.In, "ASSOCIATE", false, 0, $"called {association.CalledAE} – not BrightPAS's AE title");
            await SendAssociationRejectAsync(DicomRejectResult.Permanent, DicomRejectSource.ServiceUser, DicomRejectReason.CalledAENotRecognized);
            return;
        }
        var match = ctx.Nodes.FirstOrDefault(n => string.Equals(n.Node.AeTitle, calling, StringComparison.Ordinal));
        if (match.Node is null || ip is null || !match.Ips.Any(x => x.Equals(ip)))
        {
            await LogAsync(DcmDirection.In, "ASSOCIATE", false, 0, match.Node is null ? "unknown AE title – register the node first" : "the call did not come from the node's address");
            await SendAssociationRejectAsync(DicomRejectResult.Permanent, DicomRejectSource.ServiceUser, DicomRejectReason.CallingAENotRecognized);
            return;
        }
        _node = match.Node;
        var n = _node;
        var plain = new[] { DicomTransferSyntax.ExplicitVRLittleEndian, DicomTransferSyntax.ImplicitVRLittleEndian };
        foreach (var pc in association.PresentationContexts)
        {
            var sop = pc.AbstractSyntax;
            if (sop == DicomUID.Verification) pc.AcceptTransferSyntaxes(plain);
            else if (sop == DicomUID.ModalityWorklistInformationModelFind || QueryClasses.Contains(sop)) { if (n.MayQuery) pc.AcceptTransferSyntaxes(plain); else pc.SetResult(DicomPresentationContextResult.RejectAbstractSyntaxNotSupported); }
            else if (MoveClasses.Contains(sop) || GetClasses.Contains(sop)) { if (n.MayRetrieve) pc.AcceptTransferSyntaxes(plain); else pc.SetResult(DicomPresentationContextResult.RejectAbstractSyntaxNotSupported); }
            else if (sop == DicomUID.ModalityPerformedProcedureStep) { if (n.MaySend) pc.AcceptTransferSyntaxes(plain); else pc.SetResult(DicomPresentationContextResult.RejectAbstractSyntaxNotSupported); }
            else if (sop.StorageCategory != DicomStorageCategory.None)
            {
                // Pictures sent to us (MaySend), or storage sub-operations of a C-GET back to the caller (MayRetrieve).
                if (n.MaySend || n.MayRetrieve) pc.AcceptTransferSyntaxes(pc.GetTransferSyntaxes().ToArray());
                else pc.SetResult(DicomPresentationContextResult.RejectAbstractSyntaxNotSupported);
            }
        }
        await SendAssociationAcceptAsync(association);
    }

    public async Task OnReceiveAssociationReleaseRequestAsync()
    {
        await FlushStoresAsync();
        await SendAssociationReleaseResponseAsync();
    }

    private async Task FlushStoresAsync()
    {
        if (_stored + _storeFailed == 0) return;
        var (ok, bad) = (_stored, _storeFailed);
        (_stored, _storeFailed) = (0, 0);
        await LogAsync(DcmDirection.In, "C-STORE", bad == 0, ok, bad > 0 ? $"{bad} not stored" : null);
    }

    public void OnReceiveAbort(DicomAbortSource source, DicomAbortReason reason) { }
    public void OnConnectionClosed(Exception exception) { _ = FlushStoresAsync(); }

    public async Task<DicomCEchoResponse> OnCEchoRequestAsync(DicomCEchoRequest request)
    {
        await LogAsync(DcmDirection.In, "C-ECHO", true);
        return new DicomCEchoResponse(request, DicomStatus.Success);
    }

    // ---------------------------------------------------------------- Storage
    public Task OnCStoreRequestExceptionAsync(string tempFileName, Exception e) { Ctx.Log.LogWarning(e, "Imaging DICOM store failed."); return Task.CompletedTask; }

    public async Task<DicomCStoreResponse> OnCStoreRequestAsync(DicomCStoreRequest request)
    {
        if (_node is not { MaySend: true }) { _storeFailed++; return new DicomCStoreResponse(request, DicomStatus.SOPClassNotSupported); }
        try
        {
            using var ms = new MemoryStream();
            await request.File.SaveAsync(ms);
            await using var scope = Ctx.Scopes.CreateAsyncScope();
            var r = await scope.ServiceProvider.GetRequiredService<ImagingService>().StoreAsync(ms.ToArray(), ImageSource.Network, $"DICOM {_node.AeTitle}");
            if (r.Error is not null && !r.Duplicate)
            {
                _storeFailed++;
                Ctx.Log.LogWarning("Imaging DICOM: {Uid} from {Ae} not stored: {Error}", request.SOPInstanceUID.UID, _node.AeTitle, r.Error);
                return new DicomCStoreResponse(request, r.NotUnderstood ? DicomStatus.StorageCannotUnderstand : DicomStatus.ProcessingFailure);
            }
            _stored++;
            Ctx.Host?.Update(x => x with { Stored = x.Stored + 1, LastActivity = DateTimeOffset.UtcNow });
            return new DicomCStoreResponse(request, DicomStatus.Success);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or DicomDataException or Microsoft.EntityFrameworkCore.DbUpdateException or ArgumentException)
        {
            _storeFailed++;
            Ctx.Log.LogError(ex, "Imaging DICOM: could not store {Uid}.", request.SOPInstanceUID.UID);
            return new DicomCStoreResponse(request, DicomStatus.ProcessingFailure);
        }
    }

    // ---------------------------------------------------------------- Query (C-FIND) and Modality Worklist
    public async IAsyncEnumerable<DicomCFindResponse> OnCFindRequestAsync(DicomCFindRequest request)
    {
        List<DicomDataset> items = [];
        string? problem = null;
        var mwl = request.SOPClassUID == DicomUID.ModalityWorklistInformationModelFind;
        if (_node is not { MayQuery: true }) problem = "not allowed to query";
        else
        {
            try
            {
                await using var scope = Ctx.Scopes.CreateAsyncScope();
                var sp = scope.ServiceProvider;
                var q = sp.GetRequiredService<DicomQuery>();
                if (mwl) items = await q.WorklistAsync(request.Dataset, _node.AeTitle, Ctx.WorklistModalities, BrightPAS.Core.NzTime.Today(sp.GetRequiredService<TimeProvider>()));
                else
                {
                    var c = DicomCriteria.FromDataset(request.Dataset);
                    if (c.Level is not ("PATIENT" or "STUDY" or "SERIES" or "IMAGE")) problem = $"unknown query level {c.Level}";
                    else if (request.SOPClassUID == DicomUID.StudyRootQueryRetrieveInformationModelFind && c.Level == "PATIENT") problem = "study root does not have a patient level";
                    else items = await q.FindAsync(c, Ctx.AeTitle);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Microsoft.EntityFrameworkCore.DbUpdateException or DicomDataException)
            {
                Ctx.Log.LogError(ex, "Imaging DICOM query failed.");
                problem = "query failed";
            }
        }
        await LogAsync(DcmDirection.In, mwl ? "WORKLIST" : "C-FIND", problem is null, items.Count, problem);
        Ctx.Host?.Update(x => x with { Queries = x.Queries + 1 });
        if (problem is not null)
        {
            yield return new DicomCFindResponse(request, DicomStatus.QueryRetrieveIdentifierDoesNotMatchSOPClass);
            yield break;
        }
        foreach (var ds in items) yield return new DicomCFindResponse(request, DicomStatus.Pending) { Dataset = ds };
        yield return new DicomCFindResponse(request, DicomStatus.Success);
    }

    private async Task<(List<(byte[] Bytes, DicomInstance Item)> Files, Guid? PatientId)> FilesAsync(DicomDataset id, string level)
    {
        await using var scope = Ctx.Scopes.CreateAsyncScope();
        var q = scope.ServiceProvider.GetRequiredService<DicomQuery>();
        var c = DicomCriteria.FromDataset(id, level);
        if (c.StudyUids is not { Count: > 0 } && c.PatientId is null) return ([], null); // never "everything"
        var (items, patientId) = await q.InstancesAsync(c);
        var files = new List<(byte[], DicomInstance)>();
        foreach (var i in items) if (await q.ReadAsync(i.Image) is { } b) files.Add((b, i));
        if (patientId is { } pid)
            await scope.ServiceProvider.GetRequiredService<BrightPAS.Core.Audit.AuditWriter>().WriteAsync($"DICOM {_node?.AeTitle}", "View", "Patient", pid.ToString(), reason: $"DICOM retrieve of {files.Count} image(s)");
        return (files, patientId);
    }

    // ---------------------------------------------------------------- Retrieve (C-MOVE to a registered node)
    public async IAsyncEnumerable<DicomCMoveResponse> OnCMoveRequestAsync(DicomCMoveRequest request)
    {
        var dest = Ctx.Nodes.FirstOrDefault(n => string.Equals(n.Node.AeTitle, (request.DestinationAE ?? "").Trim().ToUpperInvariant(), StringComparison.Ordinal)).Node;
        if (_node is not { MayRetrieve: true } || dest is null)
        {
            await LogAsync(DcmDirection.In, "C-MOVE", false, 0, dest is null ? $"destination {request.DestinationAE} is not a registered node" : "not allowed to retrieve");
            yield return new DicomCMoveResponse(request, dest is null ? DicomStatus.QueryRetrieveMoveDestinationUnknown : DicomStatus.QueryRetrieveUnableToPerformSuboperations);
            yield break;
        }
        var (files, _) = await FilesAsync(request.Dataset, request.Level.ToString().ToUpperInvariant());
        yield return new DicomCMoveResponse(request, DicomStatus.Pending) { Remaining = files.Count };
        var (sent, failed, error) = await DicomScu.SendAsync(dest, Ctx.AeTitle, files.Select(f => f.Bytes));
        failed = Math.Max(failed, files.Count - sent);
        await LogAsync(DcmDirection.In, "C-MOVE", failed == 0, sent, $"to {dest.AeTitle}{(error is null ? "" : ": " + error)}");
        Ctx.Host?.Update(x => x with { Retrieved = x.Retrieved + sent });
        yield return new DicomCMoveResponse(request, failed == 0 ? DicomStatus.Success : sent > 0 ? DicomStatus.QueryRetrieveSubOpsOneOrMoreFailures : DicomStatus.QueryRetrieveUnableToPerformSuboperations)
        { Completed = sent, Failures = failed, Remaining = 0 };
    }

    // ---------------------------------------------------------------- Retrieve (C-GET on the same connection)
    public async IAsyncEnumerable<DicomCGetResponse> OnCGetRequestAsync(DicomCGetRequest request)
    {
        if (_node is not { MayRetrieve: true })
        {
            await LogAsync(DcmDirection.In, "C-GET", false, 0, "not allowed to retrieve");
            yield return new DicomCGetResponse(request, DicomStatus.QueryRetrieveUnableToPerformSuboperations);
            yield break;
        }
        var (files, _) = await FilesAsync(request.Dataset, request.Level.ToString().ToUpperInvariant());
        int done = 0, failed = 0;
        foreach (var (bytes, _) in files)
        {
            using var ms = new MemoryStream(bytes, writable: false);
            var f = await DicomFile.OpenAsync(ms, FileReadOption.ReadAll);
            var store = new DicomCStoreRequest(f) { OnResponseReceived = (_, r) => { if (r.Status.State is DicomState.Success or DicomState.Warning) done++; else failed++; } };
            await SendRequestAsync(store);
        }
        // Sub-operation answers are read by the same connection after this handler returns, so only refusals already seen count as failures.
        done = files.Count - failed;
        await LogAsync(DcmDirection.In, "C-GET", failed == 0, done, failed > 0 ? $"{failed} not delivered" : null);
        Ctx.Host?.Update(x => x with { Retrieved = x.Retrieved + done });
        yield return new DicomCGetResponse(request, failed == 0 ? DicomStatus.Success : done > 0 ? DicomStatus.QueryRetrieveSubOpsOneOrMoreFailures : DicomStatus.QueryRetrieveUnableToPerformSuboperations) { Completed = done, Failures = failed, Remaining = 0 };
    }

    // ---------------------------------------------------------------- MPPS
    private static string Q(DicomDataset? ds, DicomTag tag) => ds?.GetSingleValueOrDefault(tag, "")?.Trim() ?? "";

    public async Task<DicomNCreateResponse> OnNCreateRequestAsync(DicomNCreateRequest request)
    {
        if (request.SOPClassUID != DicomUID.ModalityPerformedProcedureStep || _node is not { MaySend: true }) return new DicomNCreateResponse(request, DicomStatus.SOPClassNotSupported);
        var ds = request.Dataset;
        var ssa = ds.TryGetSequence(DicomTag.ScheduledStepAttributesSequence, out var seq) && seq.Items.Count > 0 ? seq.Items[0] : null;
        var uid = request.SOPInstanceUID?.UID ?? DicomUIDGenerator.GenerateDerivedFromUUID().UID;
        await using var scope = Ctx.Scopes.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var acc = Q(ssa, DicomTag.AccessionNumber);
        var (ok, error) = await sp.GetRequiredService<DicomNodeService>().MppsCreateAsync(new MppsInput(uid, _node.AeTitle, acc, Q(ssa, DicomTag.StudyInstanceUID),
            Q(ds, DicomTag.Modality), Q(ds, DicomTag.PatientID), Q(ds, DicomTag.PerformedProcedureStepDescription)), await sp.GetRequiredService<DicomQuery>().RequestIdAsync(acc));
        await LogAsync(DcmDirection.In, "MPPS", ok, 1, ok ? $"in progress {acc}" : error);
        return new DicomNCreateResponse(request, ok ? DicomStatus.Success : DicomStatus.DuplicateSOPInstance);
    }

    public async Task<DicomNSetResponse> OnNSetRequestAsync(DicomNSetRequest request)
    {
        if (request.SOPClassUID != DicomUID.ModalityPerformedProcedureStep || _node is not { MaySend: true }) return new DicomNSetResponse(request, DicomStatus.SOPClassNotSupported);
        var ds = request.Dataset;
        var images = 0;
        if (ds.TryGetSequence(DicomTag.PerformedSeriesSequence, out var series))
            foreach (var s in series.Items) if (s.TryGetSequence(DicomTag.ReferencedImageSequence, out var refs)) images += refs.Items.Count;
        var reason = ds.TryGetSequence(DicomTag.PerformedProcedureStepDiscontinuationReasonCodeSequence, out var r) && r.Items.Count > 0 ? Q(r.Items[0], DicomTag.CodeMeaning) : null;
        await using var scope = Ctx.Scopes.CreateAsyncScope();
        var status = Q(ds, DicomTag.PerformedProcedureStepStatus);
        var (ok, error, _) = await scope.ServiceProvider.GetRequiredService<DicomNodeService>().MppsSetAsync(request.SOPInstanceUID.UID, status, images, reason);
        await LogAsync(DcmDirection.In, "MPPS", ok, images, ok ? status.ToLowerInvariant() : error);
        return new DicomNSetResponse(request, ok ? DicomStatus.Success : error == "no such performed step" ? DicomStatus.NoSuchObjectInstance : DicomStatus.ProcessingFailure);
    }

    public Task<DicomNActionResponse> OnNActionRequestAsync(DicomNActionRequest request) => Task.FromResult(new DicomNActionResponse(request, DicomStatus.SOPClassNotSupported));
    public Task<DicomNDeleteResponse> OnNDeleteRequestAsync(DicomNDeleteRequest request) => Task.FromResult(new DicomNDeleteResponse(request, DicomStatus.SOPClassNotSupported));
    public Task<DicomNEventReportResponse> OnNEventReportRequestAsync(DicomNEventReportRequest request) => Task.FromResult(new DicomNEventReportResponse(request, DicomStatus.SOPClassNotSupported));
    public Task<DicomNGetResponse> OnNGetRequestAsync(DicomNGetRequest request) => Task.FromResult(new DicomNGetResponse(request, DicomStatus.SOPClassNotSupported));
}
