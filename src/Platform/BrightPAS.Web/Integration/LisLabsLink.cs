using BrightPAS.Licensing;
using BrightPAS.Modules.Labs;
using BrightPAS.Modules.Lis;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>Laboratory (LIS) → Laboratory results (0.59.0, ADR 0076), only when both are licensed: an authorised (or amended) order files into the
/// results inbox as one report, so the requesting clinician sees and acknowledges it with results from outside laboratories.</summary>
public sealed class LisLabsLink(LicenceCache licence, IServiceProvider sp)
{
    public const string Laboratory = "Hospital laboratory";

    public async Task<Guid?> AfterAuthorisedAsync(Guid orderId, string user, bool corrected = false, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(LisModule.Id) != ModuleAccess.Full || licence.Status.AccessTo(LabsModule.Id) != ModuleAccess.Full) return null;
        var lis = sp.GetRequiredService<LisService>();
        var row = await lis.RowAsync(orderId, ct);
        if (row is null || row.Status != nameof(LisStatus.Authorised)) return null;
        var comment = string.Join("\n", new[] { row.Comment, row.Critical ? $"Critical result phoned to {row.CriticalToldTo}." : null, row.Amendments }.Where(x => x is not null));
        var id = await sp.GetRequiredService<LabService>().FileLocalAsync(new LocalLabReport(row.PatientId, Laboratory, row.Number, row.Tests.Length > 50 ? row.Tests[..50] : row.Tests,
            string.Join(", ", row.Results.Select(r => r.Name)), row.Requester ?? row.RequestedBy, row.CollectedAt, row.AuthorisedAt, corrected, comment.Length == 0 ? null : comment,
            [.. row.Results.Select(r => new LocalObservation(r.Code, r.Name, !r.IsText, r.Display ?? "", r.Unit, r.Range, r.Flag))]), user, ct);
        await lis.SetFiledAsync(orderId, id, ct);
        return id;
    }
}
