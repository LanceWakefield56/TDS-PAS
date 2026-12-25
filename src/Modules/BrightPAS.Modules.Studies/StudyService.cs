using System.Globalization;
using System.Text.RegularExpressions;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Studies;

/// <summary>Small helpers for the study register: trimmed text, patient names and the shape of trial registry numbers.</summary>
internal static partial class St
{
    public static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
    public static string Name(Patient p) => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}";
    /// <summary>HISO 10001 level-4 codes starting 21 are Māori.</summary>
    public static bool IsMaori(string code) => code.StartsWith("21", StringComparison.Ordinal);

    [GeneratedRegex(@"^ACTRN\d{14}$")] public static partial Regex Anzctr();
    [GeneratedRegex(@"^NCT\d{8}$")] public static partial Regex Nct();
    [GeneratedRegex(@"^(\d{4}-\d{6}-\d{2}(-\d{2})?|\d{4}-5\d{5}-\d{2}-\d{2})$")] public static partial Regex EuCt();
    [GeneratedRegex(@"^ISRCTN\d{8}$")] public static partial Regex Isrctn();
    [GeneratedRegex(@"^10\.\d{4,9}/\S+$")] public static partial Regex Doi();

    /// <summary>The registry entry's public address, so staff can check what the sponsor registered.</summary>
    public static string? RegistryUrl(TrialRegistry r, string? id) => string.IsNullOrWhiteSpace(id) ? null : r switch
    {
        TrialRegistry.Anzctr => "https://www.anzctr.org.au/ACTRN" + id[5..] + ".aspx",
        TrialRegistry.ClinicalTrialsGov => "https://clinicaltrials.gov/study/" + id,
        TrialRegistry.EuCtr => "https://euclinicaltrials.eu/search-for-clinical-trials/?lang=en&EUCT=" + id,
        TrialRegistry.Isrctn => "https://www.isrctn.com/" + id,
        _ => null,
    };
}

/// <summary>Request body for POST /api/studies/.</summary>
public sealed record StudyEdit(Guid? Id, string ShortTitle, string Title, TrialRegistry Registry, string? RegistryId, StudyKind Kind, string? Phase, string Sponsor,
    string PrincipalInvestigator, string? CoordinatorContact, StudyStatus Status, int TargetRecruits, string ConsentVersion, int? MinAge, int? MaxAge, StudySex Sex,
    string? ProcedureContains, string? Exclusions, bool MaoriData, string? CareStatement, string? DataGovernanceGroup, string? BannerNote);
/// <summary>Request body for POST /api/studies/approvals.</summary>
public sealed record ApprovalEdit(Guid? Id, Guid StudyId, ApprovalKind Kind, string Committee, string? Reference, string? Version, DateOnly? SubmittedOn, DateOnly? DecidedOn,
    DateOnly? ExpiresOn, ApprovalStatus Status, string? Notes);
/// <summary>Request body for POST /api/studies/enrol.</summary>
public sealed record EnrolSubmit(Guid StudyId, Guid PatientId, string ConsentVersion, DateOnly ConsentedOn, ConsentMethod Method, string? ConsentTakenBy, bool FutureContact,
    bool SamplesForFutureUse, string? Arm);
/// <summary>Request body for POST /api/studies/participants/{id:guid}/reconsent.</summary>
public sealed record ReconsentSubmit(string ConsentVersion, DateOnly ConsentedOn, ConsentMethod Method, string? ConsentTakenBy);
/// <summary>Request body for POST /api/studies/participants/{id:guid}/end.</summary>
public sealed record EndSubmit(ParticipantStatus Status, DateOnly On, WithdrawScope? Scope, string? Reason);
/// <summary>Request body for POST /api/studies/contact.</summary>
public sealed record ContactEdit(Guid PatientId, bool Happy, string? Note);
/// <summary>Request body for POST /api/studies/publications.</summary>
public sealed record PublicationEdit(Guid? Id, Guid StudyId, string Title, string? Journal, int Year, string? Doi, bool MaoriAcknowledged, bool SharedWithParticipants,
    bool SharedWithCommunity, string? Notes);

/// <summary>Returned by StudyService.ListAsync.</summary>
public sealed record StudyRow(Guid Id, string Number, string ShortTitle, string Title, string Status, string Registry, string? RegistryId, string? RegistryUrl, string Sponsor,
    string PrincipalInvestigator, int TargetRecruits, int Enrolled, int NeedReconsent, bool MaoriData, IReadOnlyList<string> Blockers, IReadOnlyList<string> Warnings);
/// <summary>Returned by StudyService.Row.</summary>
public sealed record ApprovalRow(Guid Id, string Kind, string Committee, string? Reference, string? Version, DateOnly? SubmittedOn, DateOnly? DecidedOn, DateOnly? ExpiresOn,
    string Status, bool Current, int? DaysLeft, string? Notes);
/// <summary>Input to StudyService.StudyDetail.</summary>
public sealed record ParticipantRow(Guid Id, Guid PatientId, string Mrn, string Name, string StudyNumber, string Status, string? Arm, string? ConsentVersion,
    DateOnly? ConsentedOn, string? Method, bool NeedsReconsent, bool FutureContact, bool SamplesForFutureUse, DateOnly? EnrolledOn, DateOnly? EndedOn, string? Scope, string? EndReason);
/// <summary>Returned by StudyService.GetAsync.</summary>
public sealed record StudyDetail(Study Study, string? RegistryUrl, IReadOnlyList<string> Blockers, IReadOnlyList<string> Warnings, IReadOnlyList<ApprovalRow> Approvals,
    IReadOnlyList<ParticipantRow> Participants, IReadOnlyList<Publication> Publications);
/// <summary>Returned by StudyService.RemindersAsync.</summary>
public sealed record Reminder(Guid StudyId, string Study, string Kind, string Committee, string? Reference, DateOnly ExpiresOn, int DaysLeft);
/// <summary>Part of CandidateResult.Candidates.</summary>
public sealed record Candidate(Guid PatientId, string Mrn, string Name, int Age, string Sex, string Procedure, DateOnly Date, string Contact, bool TestPatient);
/// <summary>Returned by StudyService.CandidatesAsync.</summary>
public sealed record CandidateResult(int Searched, int Excluded, int NoContact, IReadOnlyList<Candidate> Candidates);
/// <summary>Input to StudyService.Banner.</summary>
public sealed record BannerStudy(Guid StudyId, string Study, string Title, string StudyNumber, string Status, string PrincipalInvestigator, string? Contact, string? Note,
    bool NeedsReconsent, string? Arm);
/// <summary>Returned by StudyService.BannerAsync.</summary>
public sealed record Banner(Guid PatientId, IReadOnlyList<BannerStudy> Studies, bool? HappyToBeContacted);
/// <summary>Returned by StudyService.SovereigntyAsync.</summary>
public sealed record SovereigntyRow(Guid StudyId, string Number, string ShortTitle, bool MaoriConsultation, bool CareStatement, string? DataGovernanceGroup, int Participants,
    int MaoriParticipants, int Publications, int PublicationsAcknowledging, int SharedWithCommunity, IReadOnlyList<string> Gaps);

/// <summary>
/// Research studies (0.88.0, ADR 0105). A study can only recruit with current ethics and locality approvals (and Māori consultation and a CARE
/// statement when it uses Māori data). Consent is recorded against the study's consent version: when the version changes, every enrolled
/// participant is flagged for re-consent. The eligible-patient search only suggests: it skips current participants and anyone who said no
/// to research contact (test patients are marked), and each search is audited. Clinicians decide who is approached.
/// </summary>
public sealed class StudyService(StdDbContext db, PatientsDbContext patients, TheatreDbContext theatre, AuditWriter audit, TimeProvider clock)
{
    public const int ReminderDays = 60;

    // ------------------------------------------------------------ studies
    public async Task<IReadOnlyList<StudyRow>> ListAsync(bool includeClosed = true, CancellationToken ct = default)
    {
        var studies = await db.Studies.AsNoTracking().OrderBy(s => s.Number).ToListAsync(ct);
        if (!includeClosed) studies = studies.Where(s => s.Status is not (StudyStatus.Completed or StudyStatus.Stopped)).ToList();
        var approvals = await db.Approvals.AsNoTracking().ToListAsync(ct);
        var parts = await db.Participants.AsNoTracking().Where(p => p.Status == ParticipantStatus.Enrolled).Select(p => new { p.StudyId, p.ConsentVersion }).ToListAsync(ct);
        var today = NzTime.Today(clock);
        return studies.Select(s =>
        {
            var mine = approvals.Where(a => a.StudyId == s.Id).ToList();
            var enrolled = parts.Where(p => p.StudyId == s.Id).ToList();
            return new StudyRow(s.Id, s.Number, s.ShortTitle, s.Title, s.Status.ToString(), s.Registry.ToString(), s.RegistryId, St.RegistryUrl(s.Registry, s.RegistryId), s.Sponsor,
                s.PrincipalInvestigator, s.TargetRecruits, enrolled.Count, enrolled.Count(p => p.ConsentVersion != s.ConsentVersion), s.MaoriData,
                Blockers(s, mine, today), Warnings(s, mine, today));
        }).ToList();
    }

    public async Task<StudyDetail?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var s = await db.Studies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return null;
        var today = NzTime.Today(clock);
        var approvals = await db.Approvals.AsNoTracking().Where(a => a.StudyId == id).OrderBy(a => a.Kind).ThenByDescending(a => a.DecidedOn).ToListAsync(ct);
        var parts = await db.Participants.AsNoTracking().Where(p => p.StudyId == id).OrderBy(p => p.StudyNumber).ToListAsync(ct);
        var ids = parts.Select(p => p.PatientId).ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var pubs = await db.Publications.AsNoTracking().Where(p => p.StudyId == id).OrderByDescending(p => p.Year).ToListAsync(ct);
        return new StudyDetail(s, St.RegistryUrl(s.Registry, s.RegistryId), Blockers(s, approvals, today), Warnings(s, approvals, today),
            approvals.Select(a => Row(a, today)).ToList(),
            parts.Select(p =>
            {
                var who = people.GetValueOrDefault(p.PatientId);
                return new ParticipantRow(p.Id, p.PatientId, who?.Mrn ?? "?", who is null ? "(merged or removed)" : St.Name(who), p.StudyNumber, p.Status.ToString(), p.Arm,
                    p.ConsentVersion, p.ConsentedOn, p.Method?.ToString(), NeedsReconsent(s, p), p.FutureContact, p.SamplesForFutureUse, p.EnrolledOn, p.EndedOn,
                    p.Scope?.ToString(), p.EndReason);
            }).ToList(), pubs);
    }

    static bool NeedsReconsent(Study s, Participant p) => p.Status == ParticipantStatus.Enrolled && !string.Equals(p.ConsentVersion, s.ConsentVersion, StringComparison.Ordinal);

    static bool Current(Approval a, DateOnly today) => a.Status == ApprovalStatus.Approved && (a.ExpiresOn is null || a.ExpiresOn >= today);

    static ApprovalRow Row(Approval a, DateOnly today) => new(a.Id, a.Kind.ToString(), a.Committee, a.Reference, a.Version, a.SubmittedOn, a.DecidedOn, a.ExpiresOn,
        a.Status.ToString(), Current(a, today), a.ExpiresOn is { } e ? e.DayNumber - today.DayNumber : null, a.Notes);

    /// <summary>What stops a study recruiting today.</summary>
    public static IReadOnlyList<string> Blockers(Study s, IReadOnlyList<Approval> approvals, DateOnly today)
    {
        var list = new List<string>();
        if (!approvals.Any(a => a.Kind == ApprovalKind.Ethics && Current(a, today))) list.Add("No current ethics approval.");
        if (!approvals.Any(a => a.Kind == ApprovalKind.Locality && Current(a, today))) list.Add("No current locality (site) approval.");
        if (s.MaoriData)
        {
            if (!approvals.Any(a => a.Kind == ApprovalKind.MaoriConsultation && Current(a, today))) list.Add("Uses Māori data: Māori consultation is not recorded as approved.");
            if (string.IsNullOrWhiteSpace(s.CareStatement)) list.Add("Uses Māori data: add a CARE statement (collective benefit, authority to control, responsibility, ethics).");
        }
        return list;
    }

    static IReadOnlyList<string> Warnings(Study s, IReadOnlyList<Approval> approvals, DateOnly today)
    {
        var list = new List<string>();
        foreach (var a in approvals.Where(a => Current(a, today) && a.ExpiresOn is { } e && e.DayNumber - today.DayNumber <= ReminderDays))
            list.Add($"{Label(a.Kind)} approval {a.Reference} expires {a.ExpiresOn!.Value.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("en-NZ"))}.");
        foreach (var a in approvals.Where(a => a.Status == ApprovalStatus.Approved && a.ExpiresOn is { } e && e < today))
            list.Add($"{Label(a.Kind)} approval {a.Reference} has expired.");
        if (s.Registry == TrialRegistry.None && s.Kind == StudyKind.Interventional) list.Add("Interventional studies should be on a trial registry (ANZCTR, ClinicalTrials.gov or EU).");
        return list;
    }

    public static string Label(ApprovalKind k) => k switch
    {
        ApprovalKind.Ethics => "Ethics",
        ApprovalKind.Locality => "Locality",
        ApprovalKind.MaoriConsultation => "Māori consultation",
        ApprovalKind.Amendment => "Amendment",
        ApprovalKind.ProgressReport => "Progress report",
        _ => "Other",
    };

    /// <summary>Adds or changes a study in the register after checking its registry number, ages and dates.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveAsync(StudyEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.ShortTitle)) errors.Add("Give a short title.");
        if (string.IsNullOrWhiteSpace(e.Title)) errors.Add("Give the full title.");
        if (string.IsNullOrWhiteSpace(e.Sponsor)) errors.Add("Give the sponsor.");
        if (string.IsNullOrWhiteSpace(e.PrincipalInvestigator)) errors.Add("Give the principal investigator.");
        if (string.IsNullOrWhiteSpace(e.ConsentVersion)) errors.Add("Give the current consent form version.");
        if (e.TargetRecruits < 0) errors.Add("The recruitment target can't be negative.");
        if (e.MinAge is < 0 or > 130 || e.MaxAge is < 0 or > 130) errors.Add("Ages must be between 0 and 130.");
        if (e.MinAge is { } lo && e.MaxAge is { } hi && lo > hi) errors.Add("The youngest age is above the oldest.");
        var regId = St.Trim(e.RegistryId, 40)?.ToUpperInvariant().Replace(" ", "", StringComparison.Ordinal);
        if (e.Registry != TrialRegistry.None && regId is null) errors.Add("Give the registry number.");
        else if (regId is not null && !(e.Registry switch
        {
            TrialRegistry.Anzctr => St.Anzctr().IsMatch(regId),
            TrialRegistry.ClinicalTrialsGov => St.Nct().IsMatch(regId),
            TrialRegistry.EuCtr => St.EuCt().IsMatch(regId),
            TrialRegistry.Isrctn => St.Isrctn().IsMatch(regId),
            _ => true,
        }))
            errors.Add(e.Registry switch
            {
                TrialRegistry.Anzctr => "ANZCTR numbers look like ACTRN12625000123456.",
                TrialRegistry.ClinicalTrialsGov => "ClinicalTrials.gov numbers look like NCT01234567.",
                TrialRegistry.EuCtr => "EU trial numbers look like 2024-512345-12-00 (or EudraCT 2019-001234-56).",
                _ => "ISRCTN numbers look like ISRCTN12345678.",
            });
        if (errors.Count > 0) return (null, errors);

        var now = clock.GetUtcNow();
        var s = e.Id is { } id ? await db.Studies.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        if (e.Id is not null && s is null) return (null, ["That study no longer exists."]);
        if (e.Status == StudyStatus.Recruiting && (s is null || s.Status != StudyStatus.Recruiting))
        {
            var probe = new Study { Number = "", ShortTitle = "", Title = "", Sponsor = "", PrincipalInvestigator = "", ConsentVersion = "", CreatedBy = "", UpdatedBy = "", MaoriData = e.MaoriData, CareStatement = e.CareStatement };
            var approvals = s is null ? [] : await db.Approvals.AsNoTracking().Where(a => a.StudyId == s.Id).ToListAsync(ct);
            var blockers = Blockers(probe, approvals, NzTime.Today(clock));
            if (blockers.Count > 0) return (null, ["Can't open for recruiting yet. " + string.Join(" ", blockers)]);
        }
        var consentChanged = s is not null && !string.Equals(s.ConsentVersion, e.ConsentVersion.Trim(), StringComparison.Ordinal);
        if (s is null)
        {
            var counter = await db.Counter.SingleAsync(ct);
            s = new Study
            {
                Number = "ST" + counter.Next.ToString("D5", CultureInfo.InvariantCulture),
                ShortTitle = "",
                Title = "",
                Sponsor = "",
                PrincipalInvestigator = "",
                ConsentVersion = "",
                CreatedAt = now,
                CreatedBy = user,
                UpdatedBy = user
            };
            counter.Next++;
            db.Studies.Add(s);
        }
        s.ShortTitle = e.ShortTitle.Trim()[..Math.Min(e.ShortTitle.Trim().Length, 60)]; s.Title = e.Title.Trim()[..Math.Min(e.Title.Trim().Length, 400)];
        s.Registry = e.Registry; s.RegistryId = regId; s.Kind = e.Kind; s.Phase = St.Trim(e.Phase, 20); s.Sponsor = e.Sponsor.Trim(); s.PrincipalInvestigator = e.PrincipalInvestigator.Trim();
        s.CoordinatorContact = St.Trim(e.CoordinatorContact, 200); s.Status = e.Status; s.TargetRecruits = e.TargetRecruits; s.ConsentVersion = e.ConsentVersion.Trim()[..Math.Min(e.ConsentVersion.Trim().Length, 40)];
        s.MinAge = e.MinAge; s.MaxAge = e.MaxAge; s.Sex = e.Sex; s.ProcedureContains = St.Trim(e.ProcedureContains, 400); s.Exclusions = St.Trim(e.Exclusions, 1000);
        s.MaoriData = e.MaoriData; s.CareStatement = St.Trim(e.CareStatement, 2000); s.DataGovernanceGroup = St.Trim(e.DataGovernanceGroup, 200); s.BannerNote = St.Trim(e.BannerNote, 300);
        s.UpdatedAt = now; s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "Study", s.Id.ToString(), reason: s.Number + (consentChanged ? " consent version now " + s.ConsentVersion : ""), ct: ct);
        return (s.Id, []);
    }

    // ------------------------------------------------------------ approvals
    public async Task<IReadOnlyList<string>> SaveApprovalAsync(ApprovalEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Committee)) return ["Give the committee or group (for example HDEC Northern B, the hospital's research office or the Māori health advisor)."];
        if (!await db.Studies.AnyAsync(s => s.Id == e.StudyId, ct)) return ["Choose a study."];
        if (e.Status is ApprovalStatus.Approved or ApprovalStatus.Declined && e.DecidedOn is null) return ["Give the date of the decision."];
        if (e.DecidedOn is { } d && d > NzTime.Today(clock)) return ["The decision date can't be in the future."];
        if (e.ExpiresOn is { } x && e.DecidedOn is { } dd && x < dd) return ["The expiry date is before the decision date."];
        if (e.SubmittedOn is { } sub && e.DecidedOn is { } dec && dec < sub) return ["The decision date is before the date it was sent."];
        var a = e.Id is { } id ? await db.Approvals.FirstOrDefaultAsync(z => z.Id == id && z.StudyId == e.StudyId, ct) : null;
        if (e.Id is not null && a is null) return ["That approval no longer exists."];
        if (a is null) db.Approvals.Add(a = new Approval { StudyId = e.StudyId, Committee = "", RecordedBy = user });
        a.Kind = e.Kind; a.Committee = e.Committee.Trim(); a.Reference = St.Trim(e.Reference, 60); a.Version = St.Trim(e.Version, 40); a.SubmittedOn = e.SubmittedOn;
        a.DecidedOn = e.DecidedOn; a.ExpiresOn = e.ExpiresOn; a.Status = e.Status; a.Notes = St.Trim(e.Notes, 1000); a.RecordedAt = clock.GetUtcNow(); a.RecordedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "StudyApproval", a.Id.ToString(), reason: $"{Label(a.Kind)} {a.Status} {a.Reference}", ct: ct);
        return [];
    }

    /// <summary>Approvals that end within <see cref="ReminderDays"/> days (or have ended) on studies still running.</summary>
    public async Task<IReadOnlyList<Reminder>> RemindersAsync(CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var until = today.AddDays(ReminderDays);
        var rows = await (from a in db.Approvals.AsNoTracking()
                          join s in db.Studies.AsNoTracking() on a.StudyId equals s.Id
                          where a.Status == ApprovalStatus.Approved && a.ExpiresOn != null && a.ExpiresOn <= until
                                && s.Status != StudyStatus.Completed && s.Status != StudyStatus.Stopped
                          select new { s.Id, s.ShortTitle, a.Kind, a.Committee, a.Reference, a.ExpiresOn }).ToListAsync(ct);
        return rows.Select(r => new Reminder(r.Id, r.ShortTitle, Label(r.Kind), r.Committee, r.Reference, r.ExpiresOn!.Value, r.ExpiresOn.Value.DayNumber - today.DayNumber))
            .OrderBy(r => r.ExpiresOn).ToList();
    }

    // ------------------------------------------------------------ participants and consent
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> AddToScreeningAsync(Guid studyId, Guid patientId, string user, CancellationToken ct = default)
    {
        var s = await db.Studies.FirstOrDefaultAsync(x => x.Id == studyId, ct);
        if (s is null) return (null, ["Choose a study."]);
        if (s.Status != StudyStatus.Recruiting) return (null, ["This study is not recruiting."]);
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId && p.MergedIntoId == null, ct)) return (null, ["Choose a patient."]);
        if (await db.Participants.AnyAsync(p => p.StudyId == studyId && p.PatientId == patientId, ct)) return (null, ["This patient is already on this study's list."]);
        var p = new Participant { StudyId = studyId, PatientId = patientId, StudyNumber = await NextNumberAsync(s, ct), UpdatedAt = clock.GetUtcNow(), UpdatedBy = user };
        db.Participants.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Screen", "StudyParticipant", p.Id.ToString(), patientId.ToString(), s.Number, ct: ct);
        return (p.Id, []);
    }

    async Task<string> NextNumberAsync(Study s, CancellationToken ct)
    {
        var n = await db.Participants.CountAsync(p => p.StudyId == s.Id, ct) + 1;
        while (true)
        {
            var num = s.Number + "-" + n.ToString("D3", CultureInfo.InvariantCulture);
            if (!await db.Participants.AnyAsync(p => p.StudyNumber == num, ct)) return num;
            n++;
        }
    }

    /// <summary>Record consent and enrol (from screening, or straight in).</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> EnrolAsync(EnrolSubmit e, string user, CancellationToken ct = default)
    {
        var s = await db.Studies.FirstOrDefaultAsync(x => x.Id == e.StudyId, ct);
        if (s is null) return (null, ["Choose a study."]);
        var today = NzTime.Today(clock);
        if (s.Status != StudyStatus.Recruiting) return (null, ["This study is not recruiting."]);
        var blockers = Blockers(s, await db.Approvals.AsNoTracking().Where(a => a.StudyId == s.Id).ToListAsync(ct), today);
        if (blockers.Count > 0) return (null, ["Can't enrol: " + string.Join(" ", blockers)]);
        if (!string.Equals(e.ConsentVersion?.Trim(), s.ConsentVersion, StringComparison.Ordinal)) return (null, [$"Use the current consent form, version {s.ConsentVersion}."]);
        if (e.ConsentedOn > today) return (null, ["The consent date can't be in the future."]);
        if (e.Method == ConsentMethod.VerbalWitnessed && string.IsNullOrWhiteSpace(e.ConsentTakenBy)) return (null, ["Verbal consent needs the name of the witness or the person who took it."]);
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId && p.MergedIntoId == null, ct)) return (null, ["Choose a patient."]);
        var p = await db.Participants.FirstOrDefaultAsync(x => x.StudyId == e.StudyId && x.PatientId == e.PatientId, ct);
        if (p is not null && p.Status != ParticipantStatus.Screening) return (null, [$"This patient is already {p.Status.ToString().ToLowerInvariant()} on this study."]);
        if (p is null) db.Participants.Add(p = new Participant { StudyId = s.Id, PatientId = e.PatientId, StudyNumber = await NextNumberAsync(s, ct), UpdatedBy = user });
        p.Status = ParticipantStatus.Enrolled; p.ConsentVersion = s.ConsentVersion; p.ConsentedOn = e.ConsentedOn; p.Method = e.Method; p.ConsentTakenBy = St.Trim(e.ConsentTakenBy, 200) ?? user;
        p.FutureContact = e.FutureContact; p.SamplesForFutureUse = e.SamplesForFutureUse; p.Arm = St.Trim(e.Arm, 60); p.EnrolledOn = today; p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Enrol", "StudyParticipant", p.Id.ToString(), e.PatientId.ToString(), $"{s.Number} consent {s.ConsentVersion}", ct: ct);
        return (p.Id, []);
    }

    public async Task<IReadOnlyList<string>> ReconsentAsync(Guid participantId, ReconsentSubmit e, string user, CancellationToken ct = default)
    {
        var p = await db.Participants.FirstOrDefaultAsync(x => x.Id == participantId, ct);
        if (p is null) return ["That participant no longer exists."];
        var s = await db.Studies.AsNoTracking().FirstAsync(x => x.Id == p.StudyId, ct);
        if (p.Status != ParticipantStatus.Enrolled) return ["Only enrolled participants are re-consented."];
        if (!string.Equals(e.ConsentVersion?.Trim(), s.ConsentVersion, StringComparison.Ordinal)) return [$"Use the current consent form, version {s.ConsentVersion}."];
        if (e.ConsentedOn > NzTime.Today(clock)) return ["The consent date can't be in the future."];
        if (p.ConsentedOn is { } prev && e.ConsentedOn < prev) return ["Re-consent can't be before the first consent."];
        p.ConsentVersion = s.ConsentVersion; p.ConsentedOn = e.ConsentedOn; p.Method = e.Method; p.ConsentTakenBy = St.Trim(e.ConsentTakenBy, 200) ?? user;
        p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Reconsent", "StudyParticipant", p.Id.ToString(), p.PatientId.ToString(), $"{s.Number} consent {s.ConsentVersion}", ct: ct);
        return [];
    }

    /// <summary>Withdraw, complete or mark a screen failure. A withdrawal says how far it goes (visits only, no more data, or remove everything).</summary>
    public async Task<(Participant? Participant, IReadOnlyList<string> Errors)> EndAsync(Guid participantId, EndSubmit e, string user, CancellationToken ct = default)
    {
        var p = await db.Participants.FirstOrDefaultAsync(x => x.Id == participantId, ct);
        if (p is null) return (null, ["That participant no longer exists."]);
        if (e.Status is not (ParticipantStatus.Withdrawn or ParticipantStatus.Completed or ParticipantStatus.ScreenFailed)) return (null, ["Choose withdrawn, completed or screen failure."]);
        if (p.Status is ParticipantStatus.Withdrawn or ParticipantStatus.Completed or ParticipantStatus.ScreenFailed) return (null, ["This participant has already left the study."]);
        if (e.Status == ParticipantStatus.ScreenFailed && p.Status != ParticipantStatus.Screening) return (null, ["Only someone being screened can be a screen failure."]);
        if (e.Status == ParticipantStatus.Completed && p.Status != ParticipantStatus.Enrolled) return (null, ["Only enrolled participants complete a study."]);
        if (e.Status == ParticipantStatus.Withdrawn && e.Scope is null) return (null, ["Say how far the withdrawal goes."]);
        if (e.Status == ParticipantStatus.Withdrawn && string.IsNullOrWhiteSpace(e.Reason)) return (null, ["Give the reason (or 'No reason given')."]);
        if (e.On > NzTime.Today(clock)) return (null, ["The date can't be in the future."]);
        if (p.EnrolledOn is { } en && e.On < en) return (null, ["The date is before enrolment."]);
        p.Status = e.Status; p.EndedOn = e.On; p.Scope = e.Status == ParticipantStatus.Withdrawn ? e.Scope : null; p.EndReason = St.Trim(e.Reason, 500);
        if (e.Scope == WithdrawScope.RemoveAll) p.SamplesForFutureUse = false;
        p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Status.ToString(), "StudyParticipant", p.Id.ToString(), p.PatientId.ToString(), $"{p.StudyNumber} {p.Scope} {p.EndReason}", ct: ct);
        return (p, []);
    }

    public async Task<Participant?> ParticipantAsync(Guid id, CancellationToken ct = default) => await db.Participants.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);

    // ------------------------------------------------------------ contact preference
    public async Task<ContactPreference?> ContactAsync(Guid patientId, CancellationToken ct = default) =>
        await db.ContactPreferences.AsNoTracking().FirstOrDefaultAsync(c => c.PatientId == patientId, ct);

    public async Task<IReadOnlyList<string>> SetContactAsync(ContactEdit e, string user, CancellationToken ct = default)
    {
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) return ["Choose a patient."];
        var c = await db.ContactPreferences.FirstOrDefaultAsync(x => x.PatientId == e.PatientId, ct);
        if (c is null) db.ContactPreferences.Add(c = new ContactPreference { PatientId = e.PatientId, RecordedBy = user });
        c.Happy = e.Happy; c.Note = St.Trim(e.Note, 300); c.RecordedAt = clock.GetUtcNow(); c.RecordedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "ResearchContact", e.PatientId.ToString(), e.PatientId.ToString(), e.Happy ? "Happy to be contacted" : "Not to be contacted", ct: ct);
        return [];
    }

    // ------------------------------------------------------------ eligible patients
    /// <summary>
    /// Patients booked for theatre in the next <paramref name="days"/> days who match the study's age, sex and procedure words. People already
    /// on the study and people who said no to research contact are left out; test patients are listed last and marked. Every search is audited.
    /// </summary>
    public async Task<CandidateResult?> CandidatesAsync(Guid studyId, string user, int days = 90, CancellationToken ct = default)
    {
        var s = await db.Studies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == studyId, ct);
        if (s is null) return null;
        days = Math.Clamp(days, 1, 365);
        var today = NzTime.Today(clock);
        var until = today.AddDays(days);
        var bookings = await (from b in theatre.Bookings.AsNoTracking()
                              join se in theatre.Sessions.AsNoTracking() on b.SessionId equals se.Id
                              where se.Date >= today && se.Date <= until && b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.DidNotAttend
                              select new { b.PatientId, b.Procedure, se.Date }).ToListAsync(ct);
        var words = (s.ProcedureContains ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var matching = bookings.Where(b => words.Length == 0 || words.Any(w => b.Procedure.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .GroupBy(b => b.PatientId).Select(g => g.OrderBy(b => b.Date).First()).ToList();
        var ids = matching.Select(m => m.PatientId).ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id) && p.MergedIntoId == null).ToDictionaryAsync(p => p.Id, ct);
        var onStudy = (await db.Participants.AsNoTracking().Where(p => p.StudyId == studyId).Select(p => p.PatientId).ToListAsync(ct)).ToHashSet();
        var prefs = await db.ContactPreferences.AsNoTracking().Where(c => ids.Contains(c.PatientId)).ToDictionaryAsync(c => c.PatientId, c => c.Happy, ct);
        var list = new List<Candidate>(); var excluded = 0; var noContact = 0;
        foreach (var m in matching)
        {
            if (!people.TryGetValue(m.PatientId, out var p) || onStudy.Contains(p.Id)) { excluded++; continue; }
            var age = NzTime.Age(p.DateOfBirth, m.Date);
            if ((s.MinAge is { } lo && age < lo) || (s.MaxAge is { } hi && age > hi)) { excluded++; continue; }
            if ((s.Sex == StudySex.Female && p.Sex != BirthSex.Female) || (s.Sex == StudySex.Male && p.Sex != BirthSex.Male)) { excluded++; continue; }
            if (prefs.TryGetValue(p.Id, out var happy) && !happy) { noContact++; continue; }
            list.Add(new Candidate(p.Id, p.Mrn, St.Name(p), age, p.Sex.ToString(), m.Procedure, m.Date, prefs.ContainsKey(p.Id) ? "Happy to be contacted" : "Not asked", p.IsTestPatient));
        }
        await audit.WriteAsync(user, "Search", "StudyCandidates", s.Id.ToString(), reason: $"{s.Number}: {list.Count} possible, {noContact} not to be contacted", ct: ct);
        return new CandidateResult(matching.Count, excluded, noContact, list.OrderBy(c => c.TestPatient).ThenBy(c => c.Date).ThenBy(c => c.Name, StringComparer.Ordinal).Take(200).ToList());
    }

    // ------------------------------------------------------------ banner
    public async Task<Banner> BannerAsync(Guid patientId, CancellationToken ct = default)
    {
        var rows = await (from p in db.Participants.AsNoTracking()
                          join s in db.Studies.AsNoTracking() on p.StudyId equals s.Id
                          where p.PatientId == patientId && (p.Status == ParticipantStatus.Enrolled || p.Status == ParticipantStatus.Screening)
                          orderby s.Number
                          select new { p, s }).ToListAsync(ct);
        var pref = await ContactAsync(patientId, ct);
        return new Banner(patientId, rows.Select(r => new BannerStudy(r.s.Id, r.s.ShortTitle, r.s.Title, r.p.StudyNumber, r.p.Status.ToString(), r.s.PrincipalInvestigator,
            r.s.CoordinatorContact, r.s.BannerNote, NeedsReconsent(r.s, r.p), r.p.Arm)).ToList(), pref?.Happy);
    }

    // ------------------------------------------------------------ publications
    public async Task<IReadOnlyList<string>> SavePublicationAsync(PublicationEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Title)) return ["Give the title."];
        if (!await db.Studies.AnyAsync(s => s.Id == e.StudyId, ct)) return ["Choose a study."];
        if (e.Year < 1950 || e.Year > NzTime.Today(clock).Year + 1) return ["Give a sensible year."];
        var doi = St.Trim(e.Doi, 100);
        if (doi is not null)
        {
            foreach (var prefix in new[] { "https://doi.org/", "http://doi.org/", "doi:" })
                if (doi.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) doi = doi[prefix.Length..];
            if (!St.Doi().IsMatch(doi)) return ["A DOI looks like 10.1234/abcd.5678."];
        }
        var p = e.Id is { } id ? await db.Publications.FirstOrDefaultAsync(x => x.Id == id && x.StudyId == e.StudyId, ct) : null;
        if (e.Id is not null && p is null) return ["That publication no longer exists."];
        if (p is null) db.Publications.Add(p = new Publication { StudyId = e.StudyId, Title = "", RecordedBy = user });
        p.Title = e.Title.Trim()[..Math.Min(e.Title.Trim().Length, 400)]; p.Journal = St.Trim(e.Journal, 200); p.Year = e.Year; p.Doi = doi;
        p.MaoriAcknowledged = e.MaoriAcknowledged; p.SharedWithParticipants = e.SharedWithParticipants; p.SharedWithCommunity = e.SharedWithCommunity;
        p.Notes = St.Trim(e.Notes, 1000); p.RecordedAt = clock.GetUtcNow(); p.RecordedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "StudyPublication", p.Id.ToString(), reason: p.Title, ct: ct);
        return [];
    }

    // ------------------------------------------------------------ Māori data sovereignty
    /// <summary>For each study that uses Māori data: consultation, CARE statement, governance group, how many participants are Māori, and whether results went back.</summary>
    public async Task<IReadOnlyList<SovereigntyRow>> SovereigntyAsync(CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var studies = await db.Studies.AsNoTracking().Where(s => s.MaoriData).OrderBy(s => s.Number).ToListAsync(ct);
        var ids = studies.Select(s => s.Id).ToList();
        var approvals = await db.Approvals.AsNoTracking().Where(a => ids.Contains(a.StudyId) && a.Kind == ApprovalKind.MaoriConsultation).ToListAsync(ct);
        var parts = await db.Participants.AsNoTracking().Where(p => ids.Contains(p.StudyId) && (p.Status == ParticipantStatus.Enrolled || p.Status == ParticipantStatus.Completed || p.Status == ParticipantStatus.Withdrawn))
            .Select(p => new { p.StudyId, p.PatientId }).ToListAsync(ct);
        var pids = parts.Select(p => p.PatientId).Distinct().ToList();
        var maori = (await patients.Set<PatientEthnicity>().AsNoTracking().Where(e => pids.Contains(e.PatientId)).Select(e => new { e.PatientId, e.Code }).ToListAsync(ct))
            .Where(e => St.IsMaori(e.Code)).Select(e => e.PatientId).ToHashSet();
        var pubs = await db.Publications.AsNoTracking().Where(p => ids.Contains(p.StudyId)).ToListAsync(ct);
        return studies.Select(s =>
        {
            var consult = approvals.Any(a => a.StudyId == s.Id && Current(a, today));
            var mine = parts.Where(p => p.StudyId == s.Id).ToList();
            var myPubs = pubs.Where(p => p.StudyId == s.Id).ToList();
            var gaps = new List<string>();
            if (!consult) gaps.Add("Māori consultation not current.");
            if (string.IsNullOrWhiteSpace(s.CareStatement)) gaps.Add("No CARE statement.");
            if (string.IsNullOrWhiteSpace(s.DataGovernanceGroup)) gaps.Add("No data governance group named.");
            if (myPubs.Any(p => !p.MaoriAcknowledged)) gaps.Add("A publication does not acknowledge Māori participation.");
            if (myPubs.Count > 0 && !myPubs.Any(p => p.SharedWithCommunity)) gaps.Add("Results not yet shared back with iwi or the community.");
            return new SovereigntyRow(s.Id, s.Number, s.ShortTitle, consult, !string.IsNullOrWhiteSpace(s.CareStatement), s.DataGovernanceGroup, mine.Count,
                mine.Count(p => maori.Contains(p.PatientId)), myPubs.Count, myPubs.Count(p => p.MaoriAcknowledged), myPubs.Count(p => p.SharedWithCommunity), gaps);
        }).ToList();
    }

    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct)
    {
        var n = 0;
        // A participant row per study: if both records are on the same study, keep the surviving record's row.
        var target = (await db.Participants.Where(p => p.PatientId == to).Select(p => p.StudyId).ToListAsync(ct)).ToHashSet();
        foreach (var p in await db.Participants.Where(p => p.PatientId == from).ToListAsync(ct))
        {
            if (target.Contains(p.StudyId)) continue;
            p.PatientId = to; n++;
        }
        var fromPref = await db.ContactPreferences.FirstOrDefaultAsync(c => c.PatientId == from, ct);
        if (fromPref is not null)
        {
            var toPref = await db.ContactPreferences.FirstOrDefaultAsync(c => c.PatientId == to, ct);
            // A "no" on either record wins.
            if (toPref is null) db.ContactPreferences.Add(new ContactPreference { PatientId = to, Happy = fromPref.Happy, Note = fromPref.Note, RecordedAt = fromPref.RecordedAt, RecordedBy = fromPref.RecordedBy });
            else if (!fromPref.Happy) { toPref.Happy = false; toPref.Note = fromPref.Note ?? toPref.Note; }
            db.ContactPreferences.Remove(fromPref); n++;
        }
        await db.SaveChangesAsync(ct);
        return n;
    }
}
