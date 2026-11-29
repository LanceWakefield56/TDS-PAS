using BrightHMS.Core.Modules;
using BrightHMS.Licensing;
using BrightHMS.Modules.Consent;
using BrightHMS.Web.Licensing;

namespace BrightHMS.Web.Integration;

/// <summary>Optional (off by default): a theatre booking cannot be confirmed until the patient's consent is signed (Consent › Settings).</summary>
public sealed class ConsentBookingGate(LicenceCache licence, ConsentDbContext db) : IBookingConfirmGate
{
    public Task<string?> CheckAsync(Guid bookingId, Guid patientId, string procedure, CancellationToken ct) =>
        licence.Status.AccessTo(ConsentModule.Id) == ModuleAccess.Full ? ConsentService.GateAsync(db, bookingId, ct) : Task.FromResult<string?>(null);
}
