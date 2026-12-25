using Microsoft.EntityFrameworkCore;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Web.Integration;

// Each module moves its own records from a duplicate patient to the surviving record (patient merge, 0.10.0).
// Updates are idempotent (WHERE PatientId = duplicate), so an interrupted merge can simply be run again.

public sealed class TheatreMerge(BrightPAS.Modules.Theatre.TheatreDbContext db) : IPatientMergeParticipant
{
    public string Name => "Theatre & appointments";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Bookings.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Appointments.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class FormsMerge(BrightPAS.Modules.Forms.FormsDbContext db) : IPatientMergeParticipant
{
    public string Name => "Pre-admission forms";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Requests.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class BillingMerge(BrightPAS.Modules.Billing.BillingDbContext db) : IPatientMergeParticipant
{
    public string Name => "Estimates & invoices";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Documents.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class LabsMerge(BrightPAS.Modules.Labs.LabsDbContext db) : IPatientMergeParticipant
{
    public string Name => "Lab results";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Reports.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class MessagingMerge(BrightPAS.Modules.Messaging.MsgDbContext db) : IPatientMergeParticipant
{
    public string Name => "Interface messages";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Messages.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct);
}

public sealed class ReferralsMerge(BrightPAS.Modules.Referrals.ReferralsDbContext db) : IPatientMergeParticipant
{
    public string Name => "Referrals & waitlist";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Referrals.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Waitlist.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class LettersMerge(BrightPAS.Modules.Letters.LettersDbContext db) : IPatientMergeParticipant
{
    public string Name => "Letters";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Letters.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class RemindersMerge(BrightPAS.Modules.Reminders.RemindersDbContext db) : IPatientMergeParticipant
{
    public string Name => "SMS & email";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct)
    {
        var n = await db.Messages.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct)
            + await db.Replies.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct);
        // Contact preferences are keyed by patient: keep the survivor's; otherwise carry the duplicate's across.
        var dup = await db.Preferences.SingleOrDefaultAsync(x => x.PatientId == from, ct);
        if (dup is not null)
        {
            if (!await db.Preferences.AnyAsync(x => x.PatientId == to, ct))
            {
                var copy = db.Entry(dup).CurrentValues.Clone().ToObject() as BrightPAS.Modules.Reminders.ContactPreference;
                copy!.PatientId = to;
                db.Preferences.Add(copy);
            }
            db.Preferences.Remove(dup);
            await db.SaveChangesAsync(ct);
            n++;
        }
        return n;
    }
}

public sealed class PortalMerge(BrightPAS.Modules.Portal.PortalDbContext db) : IPatientMergeParticipant
{
    public string Name => "Portal";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Requests.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Access.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class AssetsMerge(BrightPAS.Modules.Assets.AssetsDbContext db) : IPatientMergeParticipant
{
    public string Name => "Sterile items, scopes, stock used and implants";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Issues.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct)
        + await db.ScopeEvents.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct)
        + await db.Movements.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct)
        + await db.Implants.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class EmrMerge(BrightPAS.Modules.Emr.EmrDbContext db) : IPatientMergeParticipant
{
    public string Name => "Clinical record (episodes, controlled drug register)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Episodes.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.CdRegister.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct);
}

public sealed class EndoscopyMerge(BrightPAS.Modules.Endoscopy.EndoDbContext db) : IPatientMergeParticipant
{
    public string Name => "Endoscopy (procedures, pictures and videos)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Procedures.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Media.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct);
}

public sealed class ScribeMerge(BrightPAS.Modules.Scribe.ScribeDbContext db) : IPatientMergeParticipant
{
    public string Name => "Scribe (sessions and AI-recording consent)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Sessions.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Consents.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class QualityMerge(BrightPAS.Modules.Quality.QualityDbContext db) : IPatientMergeParticipant
{
    public string Name => "Quality (incidents, complaints)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Incidents.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Complaints.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class DevicesMerge(BrightPAS.Modules.Devices.DevicesDbContext db) : IPatientMergeParticipant
{
    public string Name => "Devices & SaferSleep (monitor connections, anaesthetic records)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Associations.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Records.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class CodingMerge(BrightPAS.Modules.Coding.CodingDbContext db) : IPatientMergeParticipant
{
    public string Name => "Coding & statutory reporting (coded events, NBRS entries)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Episodes.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.NbrsEntries.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class EstimatesMerge(BrightPAS.Modules.Estimates.EstDbContext db) : IPatientMergeParticipant
{
    public string Name => "Procedure estimates";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Estimates.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (Guid?)to), ct);
}

public sealed class TriageMerge(BrightPAS.Modules.Triage.TriageDbContext db) : IPatientMergeParticipant
{
    public string Name => "Triage";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => db.Assessments.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class EBookingsMerge(BrightPAS.Modules.EBookings.EBookingService svc) : IPatientMergeParticipant
{
    public string Name => "Booking requests from rooms";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MergeAsync(to, from, ct);
}

public sealed class MedicinesMerge(BrightPAS.Modules.Medicines.MedicineSafetyService svc) : IPatientMergeParticipant
{
    public string Name => "Medicine checks";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MergeAsync(from, to, ct);
}

public sealed class FollowUpMerge(BrightPAS.Modules.FollowUp.FollowUpDbContext db) : IPatientMergeParticipant
{
    public string Name => "Follow-up";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Contacts.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.SsiCases.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class ClaimsMerge(BrightPAS.Modules.Claims.ClaimsDbContext db) : IPatientMergeParticipant
{
    public string Name => "Claims";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Claims.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Approvals.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class ConsentMerge(BrightPAS.Modules.Consent.ConsentService svc) : IPatientMergeParticipant
{
    public string Name => "Consents";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MergeAsync(to, from, ct);
}

public sealed class PrescribingMerge(BrightPAS.Modules.Prescribing.OrderService svc) : IPatientMergeParticipant
{
    public string Name => "Medicine orders and prescriptions";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MergeAsync(to, from, ct);
}

public sealed class PaymentsMerge(BrightPAS.Modules.Payments.PaymentLinkService svc) : IPatientMergeParticipant
{
    public string Name => "Online payments and statements";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MergeAsync(to, from, ct);
}

public sealed class ImagingMerge(BrightPAS.Modules.Pacs.ImagingService svc) : IPatientMergeParticipant
{
    public string Name => "Imaging (PACS)";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MergeAsync(to, from, ct);
}

/// <summary>0.39.0: handover entries, food orders, discharge plans, pathways, equipment loans and allied health / specialist nurse referrals and contacts move to the kept record.</summary>
public sealed class NursingMerge(BrightPAS.Modules.Nursing.WardService svc, BrightPAS.Modules.Nursing.CareTeamService care) : IPatientMergeParticipant
{
    public string Name => "Nursing and ward care";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct) + await care.MergeAsync(to, from, ct);
}

public sealed class EdMerge(BrightPAS.Modules.Ed.EdService svc) : IPatientMergeParticipant
{
    public string Name => "Emergency department";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class BedsMerge(BrightPAS.Modules.Beds.BedService svc) : IPatientMergeParticipant
{
    public string Name => "Bed management and admissions";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class EmpiMerge(BrightPAS.Modules.Empi.EmpiDbContext db) : IPatientMergeParticipant
{
    public string Name => "Master patient index";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await BrightPAS.Modules.Empi.EmpiService.MergeAsync(db, to, from, ct);
}

public sealed class DrgMerge(BrightPAS.Modules.Drg.DrgService svc) : IPatientMergeParticipant
{
    public string Name => "DRG groupers and casemix";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class RevenueMerge(BrightPAS.Modules.Revenue.RevenueService svc) : IPatientMergeParticipant
{
    public string Name => "Revenue cycle";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class LisMerge(BrightPAS.Modules.Lis.LisService svc) : IPatientMergeParticipant
{
    public string Name => "Laboratory (LIS)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class RadiologyMerge(BrightPAS.Modules.Radiology.RadiologyService svc) : IPatientMergeParticipant
{
    public string Name => "Radiology (RIS)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class PharmacyMerge(BrightPAS.Modules.Pharmacy.PharmacyService svc) : IPatientMergeParticipant
{
    public string Name => "Pharmacy";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class OutpatientsMerge(BrightPAS.Modules.Outpatients.OutpatientService svc) : IPatientMergeParticipant
{
    public string Name => "Outpatients and telehealth";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await svc.MergeAsync(to, from, ct);
}

public sealed class PublicHealthMerge(BrightPAS.Modules.PublicHealth.PhDbContext db) : IPatientMergeParticipant
{
    public string Name => "Public health, infection control and immunisation";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await BrightPAS.Modules.PublicHealth.PublicHealthService.MergeAsync(db, to, from, ct);
}

public sealed class ServicesMerge(BrightPAS.Modules.Services.SvcDbContext db) : IPatientMergeParticipant
{
    public string Name => "Supply and support services";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await BrightPAS.Modules.Services.TransportService.MergeAsync(db, to, from, ct);
}

public sealed class RecordsMerge(BrightPAS.Modules.Records.RecDbContext db) : IPatientMergeParticipant
{
    public string Name => "Records and continuity";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct)
    {
        var n = await db.CoverSheets.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
        n += await db.ScanItems.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
        n += await db.RecoveryItems.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
        n += await db.Reviews.Where(x => x.PatientId == from).ExecuteDeleteAsync(ct); // worked out again for the survivor at the next review
        return n;
    }
}

public sealed class PopulationMerge(BrightPAS.Modules.Performance.PopDbContext db) : IPatientMergeParticipant
{
    public string Name => "Population health";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await BrightPAS.Modules.Performance.PopulationHealthService.MergeAsync(db, to, from, ct);
}

/// <summary>0.79.0: data migration rows follow the surviving patient (a merged patient can then never be removed by undoing an import).</summary>
public sealed class MigrationMerge(BrightPAS.Modules.Adoption.MigDbContext db) : IPatientMergeParticipant
{
    public string Name => "Data migration";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Rows.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>0.80.0: lab requests, standing orders, released results, the short-notice list and online bookings follow the surviving patient.</summary>
public sealed class LabRequestsMerge(BrightPAS.Modules.LabRequests.LreqDbContext db) : IPatientMergeParticipant
{
    public string Name => "Lab requests";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Requests.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Standing.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Releases.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class SelfBookMerge(BrightPAS.Modules.LabRequests.SbkDbContext db) : IPatientMergeParticipant
{
    public string Name => "Online booking and short-notice list";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.ShortNotice.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Bookings.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>0.81.0: signing requests, calls and chats, campaign targets, proxy access, medical certificates and record requests follow the surviving patient.</summary>
public sealed class ESignMerge(BrightPAS.Modules.Engagement.EsgDbContext db) : IPatientMergeParticipant
{
    public string Name => "E-signature";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Requests.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class ContactMerge(BrightPAS.Modules.Engagement.CcDbContext db) : IPatientMergeParticipant
{
    public string Name => "Patient contact centre";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Calls.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Chats.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Targets.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class ProxyMerge(BrightPAS.Modules.Engagement.PrxDbContext db) : IPatientMergeParticipant
{
    public string Name => "Family and carer portal access";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Grants.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class MedCertsMerge(BrightPAS.Modules.Engagement.McDbContext db) : IPatientMergeParticipant
{
    public string Name => "Medical certificates";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Certificates.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class RecordRequestsMerge(BrightPAS.Modules.Engagement.RrDbContext db) : IPatientMergeParticipant
{
    public string Name => "Third-party record requests";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Requests.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

// 0.82.0 equity, funding and workplace
public sealed class EligibilityMerge(BrightPAS.Modules.Equity.EligDbContext db) : IPatientMergeParticipant
{
    public string Name => "Funding eligibility";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Checks.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Accounts.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class EquityMerge(BrightPAS.Modules.Equity.EqDbContext db) : IPatientMergeParticipant
{
    public string Name => "Whānau, iwi and ethnicity reviews";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Whanau.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to).SetProperty(x => x.IsPrimary, false), ct)
        + await db.Iwi.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Reviews.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class AuBillingMerge(BrightPAS.Modules.Equity.AubDbContext db) : IPatientMergeParticipant
{
    public string Name => "Australian billing";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Uses.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Claims.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Pbs.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class VisitorsMerge(BrightPAS.Modules.Equity.VisDbContext db) : IPatientMergeParticipant
{
    public string Name => "Visitors";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Visits.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

public sealed class StaffHealthMerge(BrightPAS.Modules.Equity.ShDbContext db) : IPatientMergeParticipant
{
    public string Name => "Staff exposures (source patient)";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Exposures.Where(x => x.SourcePatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.SourcePatientId, to), ct);
}

/// <summary>Wards named in open infection control outbreaks (0.82.0): visitor limits tighten there automatically.</summary>
public sealed class InfectionControlOutbreaks(IServiceProvider sp) : BrightPAS.Modules.Equity.IActiveOutbreaks
{
    public async Task<IReadOnlySet<string>> WardsAsync(CancellationToken ct = default)
    {
        if (!BrightPAS.Web.Api.EngagementEndpoints.Licensed(sp, "publichealth")) return new HashSet<string>();
        var db = sp.GetRequiredService<BrightPAS.Modules.PublicHealth.PhDbContext>();
        var lists = await db.Outbreaks.AsNoTracking().Where(o => o.ClosedAt == null && o.Wards != null).Select(o => o.Wards!).ToListAsync(ct);
        return lists.SelectMany(w => w.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
