using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Pacs;
using BrightPAS.Modules.Radiology;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>Radiology (RIS) → Imaging (PACS) (0.58.0, ADR 0075), only when both are licensed: booking an order makes the matching imaging
/// request (on the modality worklist) so the images file to the patient by accession number. Done once per order.</summary>
public sealed class RisPacsLink(LicenceCache licence, IServiceProvider sp)
{
    public async Task<string?> AfterBookedAsync(Guid orderId, string user, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(RadiologyModule.Id) != ModuleAccess.Full || licence.Status.AccessTo(ImagingModule.Id) != ModuleAccess.Full) return null;
        var ris = sp.GetRequiredService<RadiologyService>();
        var row = await ris.RowAsync(orderId, ct);
        if (row is null || row.ImagingAccession is not null || row.BookedFor is not { } at) return row?.ImagingAccession;
        var exam = (await ris.ExamsAsync(ct)).Single(e => e.Id == row.ExamId);
        var modality = ImagingService.Modalities.Contains(exam.Modality, StringComparer.Ordinal) ? exam.Modality : "OT";
        var (req, _) = await sp.GetRequiredService<ImagingService>().CreateRequestAsync(
            new BrightPAS.Modules.Pacs.RequestInput(row.PatientId, null, modality, $"{exam.Name} ({row.Number})", exam.BodyPart, row.ClinicalQuestion, at.NzDate()), user, ct);
        if (req is null) return null;
        await ris.SetImagingAsync(orderId, req.AccessionNumber, ct);
        return req.AccessionNumber;
    }
}
