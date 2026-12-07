using BrightPAS.Core.Modules;
using BrightPAS.Licensing;
using BrightPAS.Modules.Consent;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Optional (both off by default, Consent › Settings): a theatre booking cannot be confirmed until the pre-admission consent is signed, and
/// (0.53.0) the patient cannot go into theatre until the consent is confirmed on admission.
/// </summary>
public sealed class ConsentBookingGate(LicenceCache licence, ConsentDbContext db) : IBookingConfirmGate
{
    public Task<string?> CheckAsync(Guid bookingId, Guid patientId, string procedure, CancellationToken ct) =>
        licence.Status.AccessTo(ConsentModule.Id) == ModuleAccess.Full ? ConsentService.GateAsync(db, bookingId, ct) : Task.FromResult<string?>(null);

    public Task<string?> CheckBeforeTheatreAsync(Guid bookingId, Guid patientId, CancellationToken ct) =>
        licence.Status.AccessTo(ConsentModule.Id) == ModuleAccess.Full ? ConsentService.TheatreGateAsync(db, bookingId, ct) : Task.FromResult<string?>(null);
}
