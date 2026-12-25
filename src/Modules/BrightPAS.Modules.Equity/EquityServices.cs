using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Equity;

/// <summary>Small helpers for this project: trimmed text, reference numbers and money.</summary>
internal static class Eq
{
    public static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
    public static string Num(string prefix, int n) => prefix + n.ToString("D6", CultureInfo.InvariantCulture);
    public static string Money(decimal d) => d.ToString("0.00", CultureInfo.InvariantCulture);
}

// ================================================================== funding eligibility
/// <summary>Request body for POST /api/eligibility/checks.</summary>
public sealed record EligibilityEdit(Guid PatientId, EligibilityBasis Basis, string? Evidence, string? DocumentNumber, DateOnly? VisaExpires, bool TwoYears, bool PreviouslyEligible, string? Notes);
/// <summary>Request body for POST /api/eligibility/accounts.</summary>
public sealed record NonResidentEdit(Guid PatientId, string? Treatment, string? Country, string? Insurer, string? PolicyNumber, string? InsurerContact, decimal Estimate, decimal? Deposit, bool AccCovered, string? Notes);
/// <summary>Request body for POST /api/eligibility/accounts/{id:guid}/step.</summary>
public sealed record AccountStep(string Step, decimal? Amount, string? Reference);

/// <summary>
/// Funding eligibility (0.82.0, ADR 0099). The rules follow the NZ Health and Disability Services Eligibility Direction 2011: who is eligible
/// for publicly funded care, who gets only immediately necessary care under a reciprocal agreement, and who pays. BrightPAS suggests the
/// outcome from the category and the evidence seen; staff decide. Accident injuries are covered by ACC whatever the person's residency.
/// </summary>
public sealed class EligibilityService(EligDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static (EligibilityOutcome Outcome, string Why) Decide(EligibilityBasis basis, string? evidence, bool twoYears, bool previouslyEligible)
    {
        if (string.IsNullOrWhiteSpace(evidence) && basis is not (EligibilityBasis.NotEligible or EligibilityBasis.Unknown))
            return (EligibilityOutcome.NeedsEvidence, "Record the document you saw (passport, birth certificate, visa).");
        return basis switch
        {
            EligibilityBasis.Citizen or EligibilityBasis.ResidentVisa or EligibilityBasis.RefugeeOrProtected or EligibilityBasis.TraffickingVictim
                or EligibilityBasis.ChildOfEligible or EligibilityBasis.ScholarshipStudent => (EligibilityOutcome.Eligible, "Eligible under the Eligibility Direction."),
            EligibilityBasis.AustralianResident => twoYears ? (EligibilityOutcome.Eligible, "Australian citizen or resident who has lived, or means to live, in New Zealand for 2 years or more.")
                : (EligibilityOutcome.ImmediatelyNecessaryOnly, "Australian visitor: immediately necessary care only under the reciprocal agreement."),
            EligibilityBasis.WorkVisaTwoYears => twoYears ? (EligibilityOutcome.Eligible, "Work visa that lets them be in New Zealand for 2 years or more (time already here counts).")
                : (EligibilityOutcome.NotEligible, "Work visa for less than 2 years: not eligible."),
            EligibilityBasis.InterimVisa => previouslyEligible ? (EligibilityOutcome.Eligible, "Interim visa after being eligible on the visa before it.")
                : (EligibilityOutcome.NotEligible, "Interim visa without being eligible before: not eligible."),
            EligibilityBasis.ReciprocalUk or EligibilityBasis.ReciprocalAustralia => (EligibilityOutcome.ImmediatelyNecessaryOnly, "Reciprocal agreement: immediately necessary care only; planned care is paid for."),
            EligibilityBasis.NotEligible => (EligibilityOutcome.NotEligible, "Not eligible: the patient (or their insurer) pays. Accidents are still covered by ACC."),
            _ => (EligibilityOutcome.NeedsEvidence, "Not known yet: ask for evidence."),
        };
    }

    public static bool IsVisaBased(EligibilityBasis b) => b is EligibilityBasis.WorkVisaTwoYears or EligibilityBasis.InterimVisa or EligibilityBasis.AustralianResident or EligibilityBasis.ScholarshipStudent;

    public async Task<(EligibilityCheck? Check, IReadOnlyList<string> Errors)> CheckAsync(EligibilityEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(e.Basis)) errors.Add("Choose the category.");
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        var today = NzTime.Today(clock);
        if (IsVisaBased(e.Basis) && e.Basis != EligibilityBasis.AustralianResident && e.VisaExpires is null) errors.Add("Give the visa expiry date.");
        if (e.VisaExpires is { } v && v < today) errors.Add("The visa has already expired.");
        if (errors.Count > 0) return (null, errors);
        var (outcome, why) = Decide(e.Basis, e.Evidence, e.TwoYears, e.PreviouslyEligible);
        var c = new EligibilityCheck
        {
            PatientId = e.PatientId,
            Basis = e.Basis,
            Outcome = outcome,
            Evidence = Eq.Trim(e.Evidence, 200) ?? "None seen",
            DocumentNumber = Eq.Trim(e.DocumentNumber, 40),
            VisaExpires = e.VisaExpires,
            CheckedOn = today,
            ValidUntil = e.VisaExpires,
            Notes = Eq.Trim(string.Join(" ", new[] { why, e.Notes }.Where(x => !string.IsNullOrWhiteSpace(x))), 1000),
            CheckedBy = user,
            At = clock.GetUtcNow(),
        };
        db.Checks.Add(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Check", "Eligibility", c.Id.ToString(), c.PatientId.ToString(), reason: $"{c.Basis}: {c.Outcome}", ct: ct);
        return (c, []);
    }

    /// <summary>The latest check that has not run out, or null when the patient needs checking.</summary>
    public async Task<EligibilityCheck?> CurrentAsync(Guid patientId, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        return await db.Checks.AsNoTracking().Where(c => c.PatientId == patientId && (c.ValidUntil == null || c.ValidUntil >= today))
            .OrderByDescending(c => c.At).FirstOrDefaultAsync(ct);
    }

    public Task<List<EligibilityCheck>> HistoryAsync(Guid patientId, CancellationToken ct = default) =>
        db.Checks.AsNoTracking().Where(c => c.PatientId == patientId).OrderByDescending(c => c.At).ToListAsync(ct);

    /// <summary>Checks that run out in the next <paramref name="days"/> days (visa expiries), so the patient can be asked again.</summary>
    public Task<List<EligibilityCheck>> ExpiringAsync(int days, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var until = today.AddDays(days);
        return db.Checks.AsNoTracking().Where(c => c.ValidUntil != null && c.ValidUntil <= until).OrderBy(c => c.ValidUntil).Take(200).ToListAsync(ct);
    }

    // ------------------------------------------------------------------ non-resident accounts
    public static bool Cleared(NonResidentAccount a) => a.AccCovered || a.Status is NonResidentStatus.Guaranteed or NonResidentStatus.Invoiced or NonResidentStatus.Paid || a.DepositPaid >= a.Deposit && a.Status != NonResidentStatus.Cancelled;

    /// <summary>Opens an account for a patient who is not eligible for public funding, with estimate and deposit.</summary>
    public async Task<(NonResidentAccount? Account, IReadOnlyList<string> Errors)> OpenAccountAsync(NonResidentEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Treatment)) errors.Add("Say what treatment the account is for.");
        if (e.Estimate < 0 || e.Deposit < 0) errors.Add("Amounts can't be negative.");
        if (e.Deposit > e.Estimate) errors.Add("The deposit can't be more than the estimate.");
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var a = new NonResidentAccount
            {
                Number = Eq.Num("NR", c.Next++),
                PatientId = e.PatientId,
                Treatment = e.Treatment!.Trim(),
                Country = Eq.Trim(e.Country, 60),
                Insurer = Eq.Trim(e.Insurer, 120),
                PolicyNumber = Eq.Trim(e.PolicyNumber, 60),
                InsurerContact = Eq.Trim(e.InsurerContact, 200),
                Estimate = e.Estimate,
                Deposit = e.Deposit ?? e.Estimate,
                AccCovered = e.AccCovered,
                Notes = Eq.Trim(e.Notes, 1000),
                CreatedAt = clock.GetUtcNow(),
                CreatedBy = user,
                Status = string.IsNullOrWhiteSpace(e.Insurer) ? NonResidentStatus.Quote : NonResidentStatus.AwaitingGuarantee,
            };
            db.Accounts.Add(a);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Create", "NonResidentAccount", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} estimate {Eq.Money(a.Estimate)}", ct: ct);
            return ((NonResidentAccount?)a, (IReadOnlyList<string>)[]);
        });
    }

    /// <summary>Moves an account on: guarantee (insurer reference), deposit, invoice, payment or cancel.</summary>
    public async Task<string?> StepAsync(Guid id, AccountStep s, string user, CancellationToken ct = default)
    {
        var a = await db.Accounts.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return "Account not found.";
        if (a.Status is NonResidentStatus.Cancelled or NonResidentStatus.Paid) return "This account is closed.";
        var amount = s.Amount ?? 0;
        if (amount < 0) return "Amounts can't be negative.";
        switch (s.Step)
        {
            case "guarantee":
                if (string.IsNullOrWhiteSpace(a.Insurer)) return "Add the insurer first.";
                if (string.IsNullOrWhiteSpace(s.Reference)) return "Give the insurer's guarantee reference.";
                a.GuaranteeRef = Eq.Trim(s.Reference, 60); a.Status = NonResidentStatus.Guaranteed; break;
            case "deposit":
                if (amount <= 0) return "Give the amount paid.";
                a.DepositPaid += amount; if (a.DepositPaid >= a.Deposit && a.Status is NonResidentStatus.Quote or NonResidentStatus.AwaitingGuarantee) a.Status = NonResidentStatus.DepositPaid; break;
            case "invoice":
                if (amount <= 0) return "Give the invoice amount.";
                a.Invoiced = amount; a.Status = NonResidentStatus.Invoiced; break;
            case "payment":
                if (amount <= 0) return "Give the amount paid.";
                if (a.Invoiced <= 0) return "Invoice the account first.";
                a.Paid += amount; if (a.Paid + a.DepositPaid >= a.Invoiced) a.Status = NonResidentStatus.Paid; break;
            case "cancel":
                if (string.IsNullOrWhiteSpace(s.Reference)) return "Give a reason.";
                a.Status = NonResidentStatus.Cancelled; a.Notes = Eq.Trim($"{a.Notes} Cancelled: {s.Reference}", 1000); break;
            default: return "Unknown step.";
        }
        a.UpdatedAt = clock.GetUtcNow(); a.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "NonResidentAccount", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {s.Step} {Eq.Money(amount)}", ct: ct);
        return null;
    }

    public Task<List<NonResidentAccount>> AccountsAsync(bool open, Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Accounts.AsNoTracking();
        if (patientId is { } pid) q = q.Where(a => a.PatientId == pid);
        if (open) q = q.Where(a => a.Status != NonResidentStatus.Paid && a.Status != NonResidentStatus.Cancelled);
        return q.OrderByDescending(a => a.CreatedAt).Take(300).ToListAsync(ct);
    }
}

// ================================================================== equity
/// <summary>Request body for POST /api/equity/whanau.</summary>
public sealed record WhanauEdit(Guid PatientId, string? Name, string? Relationship, WhanauRole Role, string? Phone, string? Email, string? Iwi, bool IsPrimary, string? Notes);
/// <summary>Input to EquityService.SetIwiAsync.</summary>
public sealed record IwiEdit(string? Iwi, string? Hapu, string? Marae);
/// <summary>Returned by EquityService.CheckCode, and passed to EquityService.PatientEquity.</summary>
public sealed record EthnicityCheckResult(string Code, string Group, bool Valid, bool Residual);

/// <summary>
/// Māori and Pacific health equity (0.82.0, ADR 0099): whānau contacts with their role in care, iwi affiliation, a HISO 10001 ethnicity
/// quality check and prioritised ethnicity for equity reporting (Māori, Pacific, Asian, MELAA, Other, European).
/// </summary>
public sealed class EquityService(EqDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const string Maori = "Māori", Pacific = "Pacific peoples", Asian = "Asian", Melaa = "Middle Eastern, Latin American and African", Other = "Other ethnicity", European = "European", NotStated = "Not stated";
    public static readonly string[] Groups = [Maori, Pacific, Asian, Melaa, Other, European, NotStated];

    /// <summary>Residual codes (HISO 10001): don't know, refused, response unidentifiable, not stated.</summary>
    public static readonly string[] ResidualCodes = ["94444", "95555", "97777", "99999"];

    public static string Group(string code) => code.Length == 0 ? NotStated : code[0] switch
    {
        '2' => Maori,
        '3' => Pacific,
        '4' => Asian,
        '5' => Melaa,
        '6' => Other,
        '1' => European,
        _ => NotStated,
    };

    public static EthnicityCheckResult CheckCode(string code)
    {
        var c = code.Trim();
        var valid = c.Length == 5 && c.All(char.IsAsciiDigit) && c[0] is '1' or '2' or '3' or '4' or '5' or '6' or '9';
        return new(c, valid ? Group(c) : NotStated, valid, ResidualCodes.Contains(c, StringComparer.Ordinal));
    }

    /// <summary>Prioritised ethnicity: the highest group in the order Māori, Pacific, Asian, MELAA, Other, European.</summary>
    public static string Prioritised(IEnumerable<string> codes)
    {
        var groups = codes.Select(CheckCode).Where(c => c.Valid && !c.Residual).Select(c => c.Group).ToHashSet(StringComparer.Ordinal);
        return Groups.FirstOrDefault(groups.Contains) ?? NotStated;
    }

    /// <summary>Problems with a patient's recorded ethnicity, for the data quality list.</summary>
    public static IReadOnlyList<string> Problems(IReadOnlyList<string> codes, bool reviewed)
    {
        var list = new List<string>();
        if (codes.Count == 0) list.Add("No ethnicity recorded.");
        if (codes.Count > 6) list.Add("More than six ethnicities.");
        foreach (var c in codes.Select(CheckCode))
        {
            if (!c.Valid) list.Add($"{c.Code} is not a HISO 10001 level-4 code.");
            else if (c.Residual) list.Add($"{c.Code} is a residual code (not stated, refused or don't know): ask again when you can.");
        }
        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Count) list.Add("The same code is recorded twice.");
        if (!reviewed) list.Add("Not confirmed with the patient (ethnicity is self-identified).");
        return list;
    }

    public async Task<(WhanauContact? Contact, IReadOnlyList<string> Errors)> AddWhanauAsync(WhanauEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Name)) errors.Add("Give their name.");
        if (string.IsNullOrWhiteSpace(e.Relationship)) errors.Add("Give the relationship (for example mother, aunty, partner, kaumātua).");
        if (!Enum.IsDefined(e.Role)) errors.Add("Choose their role.");
        if (string.IsNullOrWhiteSpace(e.Phone) && string.IsNullOrWhiteSpace(e.Email)) errors.Add("Give a phone number or email.");
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        if (e.IsPrimary) await db.Whanau.Where(w => w.PatientId == e.PatientId && w.IsPrimary).ExecuteUpdateAsync(s => s.SetProperty(w => w.IsPrimary, false), ct);
        var w = new WhanauContact
        {
            PatientId = e.PatientId,
            Name = e.Name!.Trim(),
            Relationship = e.Relationship!.Trim(),
            Role = e.Role,
            Phone = Eq.Trim(e.Phone, 40),
            Email = Eq.Trim(e.Email, 200),
            Iwi = Eq.Trim(e.Iwi, 100),
            IsPrimary = e.IsPrimary,
            Notes = Eq.Trim(e.Notes, 1000),
            UpdatedAt = clock.GetUtcNow(),
            UpdatedBy = user,
        };
        db.Whanau.Add(w);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Add", "WhanauContact", w.Id.ToString(), w.PatientId.ToString(), reason: $"{w.Role}", ct: ct);
        return (w, []);
    }

    public async Task<string?> RemoveWhanauAsync(Guid id, string user, CancellationToken ct = default)
    {
        var w = await db.Whanau.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return "Not found.";
        w.IsActive = false; w.IsPrimary = false; w.UpdatedAt = clock.GetUtcNow(); w.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Remove", "WhanauContact", w.Id.ToString(), w.PatientId.ToString(), ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<string>> SetIwiAsync(Guid patientId, IReadOnlyList<IwiEdit> list, string user, CancellationToken ct = default)
    {
        var items = list.Where(i => !string.IsNullOrWhiteSpace(i.Iwi)).ToList();
        if (items.Count > 5) return ["Record up to five iwi."];
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId, ct)) return ["Choose a patient."];
        await db.Iwi.Where(i => i.PatientId == patientId).ExecuteDeleteAsync(ct);
        var n = 0;
        foreach (var i in items) db.Iwi.Add(new IwiAffiliation { PatientId = patientId, Iwi = i.Iwi!.Trim(), Hapu = Eq.Trim(i.Hapu, 100), Marae = Eq.Trim(i.Marae, 100), Order = ++n, UpdatedAt = clock.GetUtcNow(), UpdatedBy = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "IwiAffiliation", patientId.ToString(), patientId.ToString(), reason: $"{items.Count} iwi", ct: ct);
        return [];
    }

    public async Task<string?> ReviewEthnicityAsync(Guid patientId, bool selfIdentified, string? method, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(method)) return "Say how it was asked (in person, form, phone, portal).";
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId, ct)) return "Choose a patient.";
        db.Reviews.Add(new EthnicityReview { PatientId = patientId, SelfIdentified = selfIdentified, Method = method.Trim(), ReviewedOn = NzTime.Today(clock), By = user });
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Returned by EquityService.ForPatientAsync.</summary>
    public sealed record PatientEquity(IReadOnlyList<WhanauContact> Whanau, IReadOnlyList<IwiAffiliation> Iwi, EthnicityReview? Review, IReadOnlyList<EthnicityCheckResult> Codes, string Prioritised, IReadOnlyList<string> Problems);

    public async Task<PatientEquity?> ForPatientAsync(Guid patientId, CancellationToken ct = default)
    {
        var p = await patients.Patients.AsNoTracking().Include(x => x.Ethnicities).SingleOrDefaultAsync(x => x.Id == patientId, ct);
        if (p is null) return null;
        var codes = p.Ethnicities.OrderBy(x => x.Order).Select(x => x.Code).ToList();
        var review = await db.Reviews.AsNoTracking().Where(r => r.PatientId == patientId).OrderByDescending(r => r.ReviewedOn).FirstOrDefaultAsync(ct);
        return new(await db.Whanau.AsNoTracking().Where(w => w.PatientId == patientId && w.IsActive).OrderByDescending(w => w.IsPrimary).ThenBy(w => w.Name).ToListAsync(ct),
            await db.Iwi.AsNoTracking().Where(i => i.PatientId == patientId).OrderBy(i => i.Order).ToListAsync(ct), review,
            codes.Select(CheckCode).ToList(), Prioritised(codes), Problems(codes, review is { SelfIdentified: true }));
    }

    /// <summary>Input to EquityService.QualitySummary.</summary>
    public sealed record QualityRow(Guid PatientId, string Name, string? Nhi, IReadOnlyList<string> Problems);
    /// <summary>Returned by EquityService.QualityAsync.</summary>
    public sealed record QualitySummary(int Patients, int Recorded, int Residual, int Reviewed, IReadOnlyList<QualityRow> Rows);

    /// <summary>Ethnicity data quality across non-test patients: recorded, residual codes, confirmed with the patient; and the first problems to fix.</summary>
    public async Task<QualitySummary> QualityAsync(CancellationToken ct = default)
    {
        var list = await patients.Patients.AsNoTracking().Where(p => !p.IsTestPatient && p.MergedIntoId == null).Include(p => p.Ethnicities)
            .Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Nhi, Codes = p.Ethnicities.OrderBy(e => e.Order).Select(e => e.Code).ToList() }).ToListAsync(ct);
        var reviewed = (await db.Reviews.AsNoTracking().Where(r => r.SelfIdentified).Select(r => r.PatientId).Distinct().ToListAsync(ct)).ToHashSet();
        var rows = new List<QualityRow>();
        int recorded = 0, residual = 0;
        foreach (var p in list)
        {
            if (p.Codes.Count > 0) recorded++;
            if (p.Codes.Any(c => ResidualCodes.Contains(c, StringComparer.Ordinal))) residual++;
            var probs = Problems(p.Codes, reviewed.Contains(p.Id));
            if (probs.Count > 0 && rows.Count < 200) rows.Add(new(p.Id, p.FamilyName.ToUpperInvariant() + ", " + p.GivenNames, p.Nhi, probs));
        }
        return new(list.Count, recorded, residual, list.Count(p => reviewed.Contains(p.Id)), rows);
    }
}

// ================================================================== Australian private billing
/// <summary>Request body for POST /api/aubilling/items.</summary>
public sealed record PlItemEdit(string? BillingCode, string? Name, string? Sponsor, string? Group, decimal Benefit);
/// <summary>Request body for POST /api/aubilling/uses.</summary>
public sealed record PlUseEdit(Guid PatientId, Guid ItemId, int Quantity, string? Serial, string? Surgeon, DateOnly? UsedOn);
/// <summary>Request body for POST /api/aubilling/claims.</summary>
public sealed record TerminalClaimEdit(Guid PatientId, FundTerminal Terminal, string? Fund, string? MemberNumber, string? MemberRef, string? Items, decimal Fee);
/// <summary>Request body for POST /api/aubilling/claims/{id:guid}/answer.</summary>
public sealed record TerminalAnswer(bool Approved, decimal Benefit, string? ResponseCode, string? ResponseText, string? TerminalRef);
/// <summary>Request body for POST /api/aubilling/pbs.</summary>
public sealed record PbsEdit(Guid PatientId, string? PbsCode, string? Medicine, int Quantity, int Repeats, bool Concessional, bool SafetyNet, decimal Dpmq);

/// <summary>
/// Australian private billing (0.82.0, ADR 0099). Prescribed List items used in theatre with their benefit; health fund claims on HICAPS or
/// Tyro terminals – the terminal's answer is typed in or imported from the terminal's export file (BrightPAS does not drive the terminal);
/// and PBS dispensing with the patient co-payment (amounts are settings – check them each 1 January).
/// </summary>
public sealed class AuBillingService(AubDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly IReadOnlyDictionary<string, string> Defaults = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["pbs.general"] = "25.00",
        ["pbs.concessional"] = "7.70",
        ["pbs.safetynet.general"] = "1748.20",
        ["pbs.safetynet.concessional"] = "277.20",
    };

    public async Task<Dictionary<string, decimal>> SettingsAsync(CancellationToken ct = default)
    {
        var rows = await db.Settings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        return Defaults.ToDictionary(d => d.Key, d => decimal.Parse(rows.GetValueOrDefault(d.Key, d.Value), CultureInfo.InvariantCulture), StringComparer.Ordinal);
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(IReadOnlyDictionary<string, decimal> values, string user, CancellationToken ct = default)
    {
        var errors = values.Where(v => !Defaults.ContainsKey(v.Key)).Select(v => $"Unknown setting {v.Key}.").ToList();
        if (values.Any(v => v.Value < 0 || v.Value > 100000)) errors.Add("Amounts must be between 0 and 100,000.");
        if (errors.Count > 0) return errors;
        foreach (var (k, v) in values)
        {
            var row = await db.Settings.SingleOrDefaultAsync(s => s.Key == k, ct);
            if (row is null) db.Settings.Add(new AubSetting { Key = k, Value = Eq.Money(v) }); else row.Value = Eq.Money(v);
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "AuBillingSettings", "pbs", reason: string.Join(", ", values.Select(v => $"{v.Key}={Eq.Money(v.Value)}")), ct: ct);
        return [];
    }

    public Task<List<PlItem>> ItemsAsync(string? q, CancellationToken ct = default)
    {
        var x = db.Items.AsNoTracking().Where(i => i.IsActive);
        if (!string.IsNullOrWhiteSpace(q)) x = x.Where(i => i.BillingCode.Contains(q) || i.Name.Contains(q) || i.Sponsor.Contains(q));
        return x.OrderBy(i => i.Group).ThenBy(i => i.Name).Take(300).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> AddItemAsync(PlItemEdit e, bool isDemo, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.BillingCode) || e.BillingCode.Trim().Length > 20) errors.Add("Give the billing code (up to 20 characters).");
        if (string.IsNullOrWhiteSpace(e.Name)) errors.Add("Give the item name.");
        if (e.Benefit < 0) errors.Add("The benefit can't be negative.");
        if (errors.Count > 0) return errors;
        var code = e.BillingCode!.Trim().ToUpperInvariant();
        var row = await db.Items.SingleOrDefaultAsync(i => i.BillingCode == code, ct);
        if (row is null) db.Items.Add(new PlItem { BillingCode = code, Name = e.Name!.Trim(), Sponsor = Eq.Trim(e.Sponsor, 120) ?? "-", Group = Eq.Trim(e.Group, 80) ?? "General", Benefit = e.Benefit, IsDemo = isDemo });
        else { row.Name = e.Name!.Trim(); row.Sponsor = Eq.Trim(e.Sponsor, 120) ?? row.Sponsor; row.Group = Eq.Trim(e.Group, 80) ?? row.Group; row.Benefit = e.Benefit; row.IsActive = true; row.IsDemo = isDemo && row.IsDemo; }
        await db.SaveChangesAsync(ct);
        return [];
    }

    /// <summary>Imports the Prescribed List from CSV: billing code, name, sponsor, group, benefit (a header row is skipped).</summary>
    public async Task<(int Added, IReadOnlyList<string> Errors)> ImportItemsAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var added = 0;
        var lines = csv.Replace("\r", "", StringComparison.Ordinal).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var (line, i) in lines.Select((l, i) => (l, i + 1)))
        {
            var f = line.Split(',').Select(x => x.Trim().Trim('"')).ToArray();
            if (i == 1 && f.Length > 0 && f[0].Contains("code", StringComparison.OrdinalIgnoreCase)) continue;
            if (f.Length < 5 || !decimal.TryParse(f[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var benefit)) { errors.Add($"Line {i}: needs code, name, sponsor, group, benefit."); continue; }
            var r = await AddItemAsync(new(f[0], f[1], f[2], f[3], benefit), false, ct);
            if (r.Count > 0) errors.Add($"Line {i}: {r[0]}"); else added++;
            if (errors.Count > 50) break;
        }
        await audit.WriteAsync(user, "Import", "PrescribedList", "csv", reason: $"{added} items, {errors.Count} problems", ct: ct);
        return (added, errors);
    }

    public async Task<(PlUse? Use, IReadOnlyList<string> Errors)> RecordUseAsync(PlUseEdit e, string user, CancellationToken ct = default)
    {
        var item = await db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Id == e.ItemId && i.IsActive, ct);
        var errors = new List<string>();
        if (item is null) errors.Add("Choose an item from the Prescribed List.");
        if (e.Quantity is < 1 or > 50) errors.Add("Quantity must be 1 to 50.");
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        var u = new PlUse
        {
            PatientId = e.PatientId,
            ItemId = item!.Id,
            BillingCode = item.BillingCode,
            UsedOn = e.UsedOn ?? NzTime.Today(clock),
            Quantity = e.Quantity,
            Serial = Eq.Trim(e.Serial, 60),
            Surgeon = Eq.Trim(e.Surgeon, 120),
            Benefit = item.Benefit * e.Quantity,
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Uses.Add(u);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Add", "PrescribedListUse", u.Id.ToString(), u.PatientId.ToString(), reason: $"{u.BillingCode} x{u.Quantity}", ct: ct);
        return (u, []);
    }

    public Task<List<PlUse>> UsesAsync(Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Uses.AsNoTracking();
        if (patientId is { } p) q = q.Where(u => u.PatientId == p);
        return q.OrderByDescending(u => u.At).Take(300).ToListAsync(ct);
    }

    /// <summary>Records a health fund claim to be sent on the terminal.</summary>
    public async Task<(TerminalClaim? Claim, IReadOnlyList<string> Errors)> NewClaimAsync(TerminalClaimEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(e.Terminal)) errors.Add("Choose HICAPS, Tyro or Medicare Easyclaim.");
        if (string.IsNullOrWhiteSpace(e.Fund)) errors.Add("Give the health fund.");
        if (string.IsNullOrWhiteSpace(e.MemberNumber)) errors.Add("Give the member number.");
        if (string.IsNullOrWhiteSpace(e.Items)) errors.Add("Give the item numbers.");
        if (e.Fee <= 0) errors.Add("Give the fee.");
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var claim = new TerminalClaim
            {
                Number = Eq.Num("HC", c.Next++),
                PatientId = e.PatientId,
                Terminal = e.Terminal,
                Fund = e.Fund!.Trim(),
                MemberNumber = e.MemberNumber!.Trim(),
                MemberRef = Eq.Trim(e.MemberRef, 4),
                Items = e.Items!.Trim(),
                Fee = e.Fee,
                Gap = e.Fee,
                Status = TerminalStatus.Pending,
                At = clock.GetUtcNow(),
                By = user,
            };
            db.Claims.Add(claim);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Create", "TerminalClaim", claim.Id.ToString(), claim.PatientId.ToString(), reason: $"{claim.Number} {claim.Terminal} {Eq.Money(claim.Fee)}", ct: ct);
            return ((TerminalClaim?)claim, (IReadOnlyList<string>)[]);
        });
    }

    public async Task<string?> AnswerAsync(Guid id, TerminalAnswer a, string user, CancellationToken ct = default)
    {
        var c = await db.Claims.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Claim not found.";
        return await ApplyAnswerAsync(c, a, user, ct);
    }

    private async Task<string?> ApplyAnswerAsync(TerminalClaim c, TerminalAnswer a, string user, CancellationToken ct)
    {
        if (c.Status != TerminalStatus.Pending) return $"{c.Number} has already been answered.";
        if (a.Benefit < 0 || a.Benefit > c.Fee) return $"{c.Number}: the benefit must be between 0 and the fee.";
        c.Status = a.Approved ? TerminalStatus.Approved : TerminalStatus.Declined;
        c.Benefit = a.Approved ? a.Benefit : 0; c.Gap = c.Fee - c.Benefit;
        c.ResponseCode = Eq.Trim(a.ResponseCode, 10); c.ResponseText = Eq.Trim(a.ResponseText, 200); c.TerminalRef = Eq.Trim(a.TerminalRef, 40); c.AnsweredAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Answer", "TerminalClaim", c.Id.ToString(), c.PatientId.ToString(), reason: $"{c.Number} {c.Status} benefit {Eq.Money(c.Benefit)}", ct: ct);
        return null;
    }

    /// <summary>Reads the terminal's export: claim number, approved/declined, benefit, response code, response text, terminal reference.</summary>
    public async Task<(int Answered, IReadOnlyList<string> Errors)> ImportAnswersAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var n = 0;
        foreach (var (line, i) in csv.Replace("\r", "", StringComparison.Ordinal).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select((l, i) => (l, i + 1)))
        {
            var f = line.Split(',').Select(x => x.Trim().Trim('"')).ToArray();
            if (i == 1 && f[0].Contains("claim", StringComparison.OrdinalIgnoreCase)) continue;
            if (f.Length < 3 || !decimal.TryParse(f[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var benefit)) { errors.Add($"Line {i}: needs claim number, status, benefit."); continue; }
            var c = await db.Claims.SingleOrDefaultAsync(x => x.Number == f[0], ct);
            if (c is null) { errors.Add($"Line {i}: claim {f[0]} not found."); continue; }
            var approved = f[1].StartsWith("A", StringComparison.OrdinalIgnoreCase);
            var r = await ApplyAnswerAsync(c, new(approved, benefit, f.ElementAtOrDefault(3), f.ElementAtOrDefault(4), f.ElementAtOrDefault(5)), user, ct);
            if (r is null) n++; else errors.Add($"Line {i}: {r}");
        }
        return (n, errors);
    }

    public async Task<string?> CancelClaimAsync(Guid id, string user, CancellationToken ct = default)
    {
        var c = await db.Claims.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Claim not found.";
        if (c.Status != TerminalStatus.Pending) return "Only a claim waiting for the terminal can be cancelled.";
        c.Status = TerminalStatus.Cancelled; c.AnsweredAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "TerminalClaim", c.Id.ToString(), c.PatientId.ToString(), ct: ct);
        return null;
    }

    public Task<List<TerminalClaim>> ClaimsAsync(bool pending, CancellationToken ct = default)
    {
        var q = db.Claims.AsNoTracking();
        if (pending) q = q.Where(c => c.Status == TerminalStatus.Pending);
        return q.OrderByDescending(c => c.At).Take(300).ToListAsync(ct);
    }

    /// <summary>The patient's charge for one PBS supply: the co-payment (concessional or general; lower after the safety net), never more than the price.</summary>
    public static decimal PatientCharge(decimal dpmq, bool concessional, bool safetyNet, IReadOnlyDictionary<string, decimal> s)
    {
        var copay = concessional ? (safetyNet ? 0 : s["pbs.concessional"]) : (safetyNet ? s["pbs.concessional"] : s["pbs.general"]);
        return Math.Min(dpmq, copay);
    }

    /// <summary>Records a PBS item and splits the price between patient and government.</summary>
    public async Task<(PbsDispense? Dispense, IReadOnlyList<string> Errors)> DispenseAsync(PbsEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.PbsCode) || e.PbsCode.Trim().Length > 10) errors.Add("Give the PBS item code.");
        if (string.IsNullOrWhiteSpace(e.Medicine)) errors.Add("Give the medicine.");
        if (e.Quantity < 1) errors.Add("Give the quantity.");
        if (e.Repeats is < 0 or > 12) errors.Add("Repeats must be 0 to 12.");
        if (e.Dpmq <= 0) errors.Add("Give the PBS price (dispensed price for maximum quantity).");
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        var charge = PatientCharge(e.Dpmq, e.Concessional, e.SafetyNet, s);
        var d = new PbsDispense
        {
            PatientId = e.PatientId,
            PbsCode = e.PbsCode!.Trim().ToUpperInvariant(),
            Medicine = e.Medicine!.Trim(),
            Quantity = e.Quantity,
            Repeats = e.Repeats,
            Concessional = e.Concessional,
            SafetyNet = e.SafetyNet,
            Dpmq = e.Dpmq,
            PatientCharge = charge,
            Government = e.Dpmq - charge,
            DispensedOn = NzTime.Today(clock),
            By = user,
        };
        db.Pbs.Add(d);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Dispense", "Pbs", d.Id.ToString(), d.PatientId.ToString(), reason: $"{d.PbsCode} charge {Eq.Money(charge)}", ct: ct);
        return (d, []);
    }

    /// <summary>Returned by AuBillingService.TallyAsync.</summary>
    public sealed record SafetyNetTally(decimal Spent, decimal Threshold, bool Reached);

    /// <summary>What this patient has paid this calendar year at this hospital towards the safety net (their family's other pharmacies are not known).</summary>
    public async Task<SafetyNetTally> TallyAsync(Guid patientId, bool concessional, CancellationToken ct = default)
    {
        var year = NzTime.Today(clock).Year;
        var jan1 = new DateOnly(year, 1, 1);
        var spent = (await db.Pbs.AsNoTracking().Where(d => d.PatientId == patientId && d.DispensedOn >= jan1).Select(d => d.PatientCharge).ToListAsync(ct)).Sum();
        var s = await SettingsAsync(ct);
        var threshold = concessional ? s["pbs.safetynet.concessional"] : s["pbs.safetynet.general"];
        return new(spent, threshold, spent >= threshold);
    }

    public Task<List<PbsDispense>> DispensesAsync(Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Pbs.AsNoTracking();
        if (patientId is { } p) q = q.Where(d => d.PatientId == p);
        return q.OrderByDescending(d => d.DispensedOn).Take(300).ToListAsync(ct);
    }
}

// ================================================================== ward audits
/// <summary>Part of AuditTemplate.Questions.</summary>
public sealed record AuditQuestion(string Key, string Text);
/// <summary>Returned by AuditCatalogue.Find.</summary>
public sealed record AuditTemplate(string Key, string Name, string Description, bool HandHygiene, IReadOnlyList<AuditQuestion> Questions);
/// <summary>Input to WardAuditService.FinishAsync.</summary>
public sealed record ResponseEdit(string Key, AuditAnswer Answer, string? Comment);
/// <summary>Input to WardAuditService.FinishAsync.</summary>
public sealed record ObservationEdit(int Moment, HhRole Role, HhAction Action, bool Gloves);
/// <summary>Input to WardAuditService.FinishAsync.</summary>
public sealed record ActionEdit(string? Text, string? Owner, DateOnly? DueOn);

/// <summary>Ward audits (0.82.0, ADR 0099): the built-in audit forms and their scoring.</summary>
public static class AuditCatalogue
{
    public static readonly string[] Moments =
    [
        "", "1. Before touching a patient", "2. Before a procedure", "3. After a procedure or body fluid exposure risk", "4. After touching a patient", "5. After touching a patient's surroundings",
    ];

    public static readonly IReadOnlyList<AuditTemplate> All =
    [
        new("handhygiene", "Hand hygiene (5 moments)", "Watch staff for a session and record each moment: hand rub, hand wash or missed.", true, []),
        new("chart", "Chart audit", "Check one patient's chart.", false,
        [
            new("allergies", "Allergies and reactions recorded"), new("ids", "Name and NHI on every page"), new("ews", "Observations and early warning score done, and escalated when needed"),
            new("meds", "Medicine chart signed and legible, with times given"), new("falls", "Falls risk assessed"), new("pressure", "Pressure injury risk assessed"),
            new("consent", "Consent form signed and filed"), new("discharge", "Discharge plan started"),
        ]),
        new("environment", "Ward environment", "Walk the ward.", false,
        [
            new("clean", "Bed spaces clean and tidy"), new("sharps", "Sharps bins below the fill line and closed when full"), new("separation", "Clean and dirty items kept apart"),
            new("ppe", "Gloves, aprons and masks stocked"), new("rub", "Hand rub at every bed space"), new("fridge", "Medicine fridge temperatures recorded today"),
            new("exits", "Fire exits and corridors clear"), new("isolation", "Isolation signs up where needed"),
        ]),
    ];

    public static AuditTemplate? Find(string key) => All.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.Ordinal));
}

/// <summary>Hand hygiene and ward audits: starts them, records answers, scores them and follows up actions.</summary>
public sealed class WardAuditService(WaDbContext db, AuditWriter audit, TimeProvider clock)
{
    public async Task<(AuditRun? Run, IReadOnlyList<string> Errors)> StartAsync(string templateKey, string? ward, string user, CancellationToken ct = default)
    {
        if (AuditCatalogue.Find(templateKey) is null) return (null, ["Choose an audit."]);
        if (string.IsNullOrWhiteSpace(ward)) return (null, ["Choose the ward."]);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var r = new AuditRun { Number = Eq.Num("WA", c.Next++), TemplateKey = templateKey, Ward = ward.Trim(), Auditor = user, StartedAt = clock.GetUtcNow() };
            db.Runs.Add(r);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return ((AuditRun?)r, (IReadOnlyList<string>)[]);
        });
    }

    /// <summary>Saves the answers (forms) or observations (hand hygiene) and finishes the audit with its score. "No" answers can raise actions.</summary>
    public async Task<IReadOnlyList<string>> FinishAsync(Guid id, IReadOnlyList<ResponseEdit>? responses, IReadOnlyList<ObservationEdit>? observations, IReadOnlyList<ActionEdit>? actions, string? notes, string user, CancellationToken ct = default)
    {
        var r = await db.Runs.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Audit not found."];
        if (r.FinishedAt is not null) return ["This audit is already finished."];
        var t = AuditCatalogue.Find(r.TemplateKey)!;
        var errors = new List<string>();
        if (t.HandHygiene)
        {
            var obs = observations ?? [];
            if (obs.Count == 0) errors.Add("Record at least one moment.");
            if (obs.Count > 200) errors.Add("Up to 200 moments in one audit.");
            if (obs.Any(o => o.Moment is < 1 or > 5 || !Enum.IsDefined(o.Role) || !Enum.IsDefined(o.Action))) errors.Add("Each moment needs a moment 1–5, a role and what they did.");
            if (errors.Count > 0) return errors;
            foreach (var o in obs) db.Observations.Add(new HhObservation { RunId = r.Id, Moment = o.Moment, Role = o.Role, Action = o.Action, Gloves = o.Gloves });
            r.Possible = obs.Count; r.Score = obs.Count(o => o.Action != HhAction.Missed);
        }
        else
        {
            var resp = (responses ?? []).ToList();
            var keys = t.Questions.Select(q => q.Key).ToHashSet(StringComparer.Ordinal);
            if (resp.Count != keys.Count || resp.Any(x => !keys.Contains(x.Key) || !Enum.IsDefined(x.Answer)) || resp.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() != keys.Count)
                return ["Answer every question once (yes, no or not applicable)."];
            foreach (var x in resp) db.Responses.Add(new AuditResponse { RunId = r.Id, QuestionKey = x.Key, Answer = x.Answer, Comment = Eq.Trim(x.Comment, 300) });
            r.Possible = resp.Count(x => x.Answer != AuditAnswer.NotApplicable); r.Score = resp.Count(x => x.Answer == AuditAnswer.Yes);
        }
        var today = NzTime.Today(clock);
        foreach (var a in (actions ?? []).Where(a => !string.IsNullOrWhiteSpace(a.Text)))
        {
            if (string.IsNullOrWhiteSpace(a.Owner)) return ["Each action needs someone to own it."];
            db.Actions.Add(new AuditAction { RunId = r.Id, Text = a.Text!.Trim(), Owner = a.Owner.Trim(), DueOn = a.DueOn ?? today.AddDays(14) });
        }
        r.Notes = Eq.Trim(notes, 1000); r.FinishedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Finish", "WardAudit", r.Id.ToString(), reason: $"{r.Number} {r.TemplateKey} {r.Ward} {r.Score}/{r.Possible}", ct: ct);
        return [];
    }

    public async Task<string?> DoneActionAsync(Guid actionId, string user, CancellationToken ct = default)
    {
        var a = await db.Actions.SingleOrDefaultAsync(x => x.Id == actionId, ct);
        if (a is null) return "Action not found.";
        if (a.DoneAt is not null) return "Already done.";
        a.DoneAt = clock.GetUtcNow(); a.DoneBy = user;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public Task<List<AuditRun>> RunsAsync(string? ward, CancellationToken ct = default)
    {
        var q = db.Runs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(ward)) q = q.Where(r => r.Ward == ward);
        return q.OrderByDescending(r => r.StartedAt).Take(200).ToListAsync(ct);
    }

    /// <summary>Returned by WardAuditService.DetailAsync.</summary>
    public sealed record RunDetail(AuditRun Run, IReadOnlyList<AuditResponse> Responses, IReadOnlyList<HhObservation> Observations, IReadOnlyList<AuditAction> Actions);

    public async Task<RunDetail?> DetailAsync(Guid id, CancellationToken ct = default)
    {
        var r = await db.Runs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return null;
        return new(r, await db.Responses.AsNoTracking().Where(x => x.RunId == id).ToListAsync(ct), await db.Observations.AsNoTracking().Where(x => x.RunId == id).ToListAsync(ct),
            await db.Actions.AsNoTracking().Where(x => x.RunId == id).OrderBy(x => x.DueOn).ToListAsync(ct));
    }

    public Task<List<AuditAction>> OpenActionsAsync(CancellationToken ct = default) =>
        db.Actions.AsNoTracking().Where(a => a.DoneAt == null).OrderBy(a => a.DueOn).Take(300).ToListAsync(ct);

    /// <summary>Returned by WardAuditService.SummaryAsync.</summary>
    public sealed record SummaryRow(string Ward, string Month, string Audit, int Audits, int Score, int Possible, int Percent);

    /// <summary>Scores by ward, month and audit for the last <paramref name="months"/> months (NZ time).</summary>
    public async Task<IReadOnlyList<SummaryRow>> SummaryAsync(int months, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var since = NzTime.StartOfDay(new DateOnly(today.Year, today.Month, 1).AddMonths(-(months - 1)));
        var runs = await db.Runs.AsNoTracking().Where(r => r.FinishedAt != null && r.StartedAt >= since).ToListAsync(ct);
        return runs.GroupBy(r => (r.Ward, Month: r.StartedAt.NzDate().ToString("yyyy-MM", CultureInfo.InvariantCulture), r.TemplateKey))
            .Select(g => new SummaryRow(g.Key.Ward, g.Key.Month, AuditCatalogue.Find(g.Key.TemplateKey)?.Name ?? g.Key.TemplateKey, g.Count(), g.Sum(r => r.Score), g.Sum(r => r.Possible),
                g.Sum(r => r.Possible) == 0 ? 0 : (int)Math.Round(100.0 * g.Sum(r => r.Score) / g.Sum(r => r.Possible))))
            .OrderByDescending(x => x.Month).ThenBy(x => x.Ward).ThenBy(x => x.Audit).ToList();
    }

    /// <summary>Hand hygiene moments by ward and moment between two dates, as CSV for national reporting.</summary>
    public async Task<string> HandHygieneCsvAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        var runs = await db.Runs.AsNoTracking().Where(r => r.TemplateKey == "handhygiene" && r.FinishedAt != null && r.StartedAt >= start && r.StartedAt < end).Select(r => new { r.Id, r.Ward }).ToListAsync(ct);
        var ids = runs.Select(r => r.Id).ToList();
        var wards = runs.ToDictionary(r => r.Id, r => r.Ward);
        var obs = await db.Observations.AsNoTracking().Where(o => ids.Contains(o.RunId)).ToListAsync(ct);
        var sb = new System.Text.StringBuilder("Ward,Moment,Role,Opportunities,Compliant,Percent\n");
        foreach (var g in obs.GroupBy(o => (Ward: wards[o.RunId], o.Moment, o.Role)).OrderBy(g => g.Key.Ward, StringComparer.Ordinal).ThenBy(g => g.Key.Moment).ThenBy(g => g.Key.Role))
        {
            var ok = g.Count(o => o.Action != HhAction.Missed);
            sb.Append(CultureInfo.InvariantCulture, $"\"{g.Key.Ward.Replace("\"", "'", StringComparison.Ordinal)}\",{g.Key.Moment},{g.Key.Role},{g.Count()},{ok},{Math.Round(100.0 * ok / g.Count())}\n");
        }
        return sb.ToString();
    }
}

// ================================================================== visitors
/// <summary>Request body for PUT /api/visitors/rules.</summary>
public sealed record VisitRuleEdit(string? Ward, TimeOnly OpenFrom, TimeOnly OpenTo, int MaxPerPatient, int MaxOnWard, int OutbreakMaxPerPatient, bool OutbreakOn, bool Screening, string? Note);
/// <summary>Request body for POST /api/visitors/visits.</summary>
public sealed record SignInEdit(string? Ward, Guid? PatientId, string? VisitorName, string? Phone, string? Relationship, bool Unwell, bool CloseContact, string? ExceptionReason);

/// <summary>Wards in an active outbreak (from infection control, when that module is licensed).</summary>
public interface IActiveOutbreaks { Task<IReadOnlySet<string>> WardsAsync(CancellationToken ct = default); }
/// <summary>Used when infection control is not installed: no ward has an outbreak.</summary>
public sealed class NoOutbreaks : IActiveOutbreaks { public Task<IReadOnlySet<string>> WardsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlySet<string>>(new HashSet<string>()); }

/// <summary>
/// Visitor sign-in (0.82.0, ADR 0099). Each ward has visiting hours, a limit per patient and per ward, and a stricter per-patient limit during
/// an outbreak (switched on by hand or by an open outbreak in infection control that names the ward). Visitors who are unwell or a close
/// contact are refused. A visit outside hours or over the limit needs a reason (for example end of life), recorded with who allowed it.
/// </summary>
public sealed class VisitorService(VisDbContext db, IActiveOutbreaks outbreaks, AuditWriter audit, TimeProvider clock)
{
    public async Task<IReadOnlyList<string>> SaveRuleAsync(VisitRuleEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Ward)) errors.Add("Give the ward.");
        if (e.OpenTo <= e.OpenFrom) errors.Add("Visiting must end after it starts.");
        if (e.MaxPerPatient is < 1 or > 20 || e.MaxOnWard is < 1 or > 500) errors.Add("Limits must be at least 1.");
        if (e.OutbreakMaxPerPatient < 0 || e.OutbreakMaxPerPatient > e.MaxPerPatient) errors.Add("The outbreak limit must be between 0 and the normal limit.");
        if (errors.Count > 0) return errors;
        var ward = e.Ward!.Trim();
        var r = await db.Rules.SingleOrDefaultAsync(x => x.Ward == ward, ct);
        if (r is null) { r = new VisitRule { Ward = ward, UpdatedBy = user }; db.Rules.Add(r); }
        r.OpenFrom = e.OpenFrom; r.OpenTo = e.OpenTo; r.MaxPerPatient = e.MaxPerPatient; r.MaxOnWard = e.MaxOnWard; r.OutbreakMaxPerPatient = e.OutbreakMaxPerPatient;
        r.OutbreakOn = e.OutbreakOn; r.Screening = e.Screening; r.Note = Eq.Trim(e.Note, 500); r.UpdatedAt = clock.GetUtcNow(); r.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "VisitRule", r.Id.ToString(), reason: $"{r.Ward}: {r.MaxPerPatient}/patient, outbreak {(r.OutbreakOn ? "on" : "off")}", ct: ct);
        return [];
    }

    /// <summary>Returned by VisitorService.WardsAsync.</summary>
    public sealed record WardState(VisitRule Rule, bool Outbreak, bool OutbreakFromInfectionControl, int OnWard, int Limit);

    public async Task<IReadOnlyList<WardState>> WardsAsync(CancellationToken ct = default)
    {
        var rules = await db.Rules.AsNoTracking().OrderBy(r => r.Ward).ToListAsync(ct);
        var ob = await outbreaks.WardsAsync(ct);
        var counts = await db.Visits.AsNoTracking().Where(v => v.Allowed && v.Out == null).GroupBy(v => v.Ward).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        return rules.Select(r =>
        {
            var fromIc = ob.Contains(r.Ward);
            var on = r.OutbreakOn || fromIc;
            return new WardState(r, on, fromIc, counts.GetValueOrDefault(r.Ward), on ? r.OutbreakMaxPerPatient : r.MaxPerPatient);
        }).ToList();
    }

    /// <summary>Signs a visitor in. Unwell visitors and close contacts are refused; a visit outside hours or over the limit needs a reason.</summary>
    public async Task<(Visit? Visit, string? Refused, IReadOnlyList<string> Errors)> SignInAsync(SignInEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.VisitorName)) errors.Add("Give the visitor's name.");
        if (string.IsNullOrWhiteSpace(e.Phone)) errors.Add("Give a phone number (needed for contact tracing).");
        var ward = e.Ward?.Trim();
        var rule = string.IsNullOrEmpty(ward) ? null : await db.Rules.AsNoTracking().SingleOrDefaultAsync(r => r.Ward == ward, ct);
        if (rule is null) errors.Add("Choose a ward with visiting rules.");
        if (errors.Count > 0) return (null, null, errors);
        var now = clock.GetUtcNow();
        var local = TimeOnly.FromDateTime(now.ToNz().DateTime);
        var outbreak = rule!.OutbreakOn || (await outbreaks.WardsAsync(ct)).Contains(rule.Ward);
        var limit = outbreak ? rule.OutbreakMaxPerPatient : rule.MaxPerPatient;
        var exception = Eq.Trim(e.ExceptionReason, 300);
        string? refused = null;
        if (rule.Screening && (e.Unwell || e.CloseContact)) refused = "Unwell or a close contact of an infection: please don't visit today. Staff can arrange a phone or video call.";
        else
        {
            var outside = local < rule.OpenFrom || local >= rule.OpenTo;
            var withPatient = e.PatientId is { } pid ? await db.Visits.CountAsync(v => v.Ward == rule.Ward && v.PatientId == pid && v.Allowed && v.Out == null, ct) : 0;
            var onWard = await db.Visits.CountAsync(v => v.Ward == rule.Ward && v.Allowed && v.Out == null, ct);
            string? reason = null;
            if (outside) reason = $"Outside visiting hours ({rule.OpenFrom:HH\\:mm}–{rule.OpenTo:HH\\:mm}).";
            else if (e.PatientId is not null && withPatient >= limit) reason = outbreak ? $"Outbreak limit reached: {limit} visitor(s) per patient." : $"Limit reached: {limit} visitor(s) per patient.";
            else if (onWard >= rule.MaxOnWard) reason = $"The ward has {onWard} visitors, its limit.";
            if (reason is not null && exception is null) refused = reason + " Staff can allow it with a reason (for example end of life).";
            if (reason is not null && exception is not null) exception = $"{reason} Allowed: {exception}";
        }
        var v = new Visit
        {
            Ward = rule.Ward,
            PatientId = e.PatientId,
            VisitorName = e.VisitorName!.Trim(),
            Phone = Eq.Trim(e.Phone, 40),
            Relationship = Eq.Trim(e.Relationship, 60),
            In = now,
            Out = refused is null ? null : now,
            Screened = rule.Screening,
            Allowed = refused is null,
            RefusedReason = refused ?? exception,
            OutsideHours = local < rule.OpenFrom || local >= rule.OpenTo,
            By = user,
        };
        db.Visits.Add(v);
        await db.SaveChangesAsync(ct);
        if (exception is not null && refused is null) await audit.WriteAsync(user, "Allow", "Visit", v.Id.ToString(), v.PatientId?.ToString(), reason: exception, ct: ct);
        return (v, refused, []);
    }

    public async Task<string?> SignOutAsync(Guid id, CancellationToken ct = default)
    {
        var v = await db.Visits.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return "Visit not found.";
        if (v.Out is not null) return "Already signed out.";
        v.Out = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return null;
    }

    public Task<List<Visit>> CurrentAsync(string? ward, CancellationToken ct = default)
    {
        var q = db.Visits.AsNoTracking().Where(v => v.Allowed && v.Out == null);
        if (!string.IsNullOrWhiteSpace(ward)) q = q.Where(v => v.Ward == ward);
        return q.OrderBy(v => v.In).Take(500).ToListAsync(ct);
    }

    /// <summary>Everyone who visited a ward between two dates (allowed visits), for contact tracing.</summary>
    public Task<List<Visit>> TraceAsync(string ward, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        return db.Visits.AsNoTracking().Where(v => v.Ward == ward && v.Allowed && v.In < end && (v.Out == null || v.Out >= start)).OrderBy(v => v.In).Take(5000).ToListAsync(ct);
    }
}

// ================================================================== staff health
/// <summary>Request body for POST /api/staffhealth/vaccinations.</summary>
public sealed record VaccinationEdit(string? StaffKey, string? StaffName, Vaccine Vaccine, string? Dose, DateOnly? GivenOn, bool Immune, bool Declined, string? DeclineReason, string? Evidence, DateOnly? NextDueOn);
/// <summary>Request body for POST /api/staffhealth/exposures.</summary>
public sealed record ExposureEdit(string? StaffKey, string? StaffName, DateTimeOffset? HappenedAt, ExposureKind Kind, string? Location, string? Description, Guid? SourcePatientId, bool SourceKnown, bool FirstAidDone, string? AccClaim);
/// <summary>Request body for POST /api/staffhealth/fittests.</summary>
public sealed record FitTestEdit(string? StaffKey, string? StaffName, string? Mask, string? Size, string? Method, FitResult Result, int? FitFactor, DateOnly? TestedOn);
/// <summary>Returned by StaffHealthService.DueAsync, and passed to StaffHealthService.StaffRecord.</summary>
public sealed record DueItem(string Kind, string StaffKey, string StaffName, string What, DateOnly DueOn, bool Overdue, Guid Id);

/// <summary>
/// Staff health (0.82.0, ADR 0099): occupational health records kept apart from patient records and from managers. Vaccinations and immunity
/// (flu due again after 12 months), blood and body fluid exposures with follow-up blood tests (baseline, 6 weeks, 3 months, and 6 months
/// when the source is unknown), and mask fit tests (due again after 12 months, or straight away after a fail). Staff can see their own.
/// </summary>
public sealed class StaffHealthService(ShDbContext db, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Records a staff vaccination, proof of immunity or refusal.</summary>
    public async Task<(StaffVaccination? Row, IReadOnlyList<string> Errors)> AddVaccinationAsync(VaccinationEdit e, string user, CancellationToken ct = default)
    {
        var errors = Staff(e.StaffKey, e.StaffName);
        if (!Enum.IsDefined(e.Vaccine)) errors.Add("Choose the vaccine.");
        if (e.Declined && string.IsNullOrWhiteSpace(e.DeclineReason)) errors.Add("Give the reason it was declined.");
        if (!e.Declined && !e.Immune && e.GivenOn is null) errors.Add("Give the date it was given (or mark immune or declined).");
        var today = NzTime.Today(clock);
        if (e.GivenOn > today) errors.Add("The date given can't be in the future.");
        if (errors.Count > 0) return (null, errors);
        var due = e.NextDueOn ?? (e.Vaccine == Vaccine.Influenza && e.GivenOn is { } g ? g.AddMonths(12) : e.Declined ? today.AddMonths(12) : null);
        var v = new StaffVaccination
        {
            StaffKey = e.StaffKey!.Trim(),
            StaffName = e.StaffName!.Trim(),
            Vaccine = e.Vaccine,
            Dose = Eq.Trim(e.Dose, 40),
            GivenOn = e.GivenOn,
            Immune = e.Immune,
            Declined = e.Declined,
            DeclineReason = Eq.Trim(e.DeclineReason, 200),
            Evidence = Eq.Trim(e.Evidence, 200),
            NextDueOn = due,
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Vaccinations.Add(v);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Add", "StaffVaccination", v.Id.ToString(), reason: $"{v.StaffKey} {v.Vaccine}", ct: ct);
        return (v, []);
    }

    /// <summary>Records a needlestick or other exposure and lists the follow-up steps with their dates.</summary>
    public async Task<(Exposure? Row, IReadOnlyList<string> Errors)> ReportExposureAsync(ExposureEdit e, string user, CancellationToken ct = default)
    {
        var errors = Staff(e.StaffKey, e.StaffName);
        if (!Enum.IsDefined(e.Kind)) errors.Add("Choose what happened.");
        if (string.IsNullOrWhiteSpace(e.Location)) errors.Add("Say where it happened.");
        if (string.IsNullOrWhiteSpace(e.Description)) errors.Add("Describe what happened.");
        var now = clock.GetUtcNow();
        var at = e.HappenedAt ?? now;
        if (at > now.AddMinutes(5)) errors.Add("It can't have happened in the future.");
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var x = new Exposure
            {
                Number = Eq.Num("EX", c.Next++),
                StaffKey = e.StaffKey!.Trim(),
                StaffName = e.StaffName!.Trim(),
                HappenedAt = at,
                Kind = e.Kind,
                Location = e.Location!.Trim(),
                Description = Eq.Trim(e.Description, 2000)!,
                SourcePatientId = e.SourcePatientId,
                SourceKnown = e.SourceKnown || e.SourcePatientId is not null,
                FirstAidDone = e.FirstAidDone,
                AccClaim = Eq.Trim(e.AccClaim, 30),
                At = now,
                By = user,
            };
            db.Exposures.Add(x);
            var day = at.NzDate();
            db.FollowUps.Add(new ExposureFollowUp { ExposureId = x.Id, Step = "Baseline bloods (staff member, and source patient with consent)", DueOn = day });
            db.FollowUps.Add(new ExposureFollowUp { ExposureId = x.Id, Step = "6 weeks", DueOn = day.AddDays(42) });
            db.FollowUps.Add(new ExposureFollowUp { ExposureId = x.Id, Step = "3 months", DueOn = day.AddMonths(3) });
            if (!x.SourceKnown) db.FollowUps.Add(new ExposureFollowUp { ExposureId = x.Id, Step = "6 months (source unknown)", DueOn = day.AddMonths(6) });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Report", "StaffExposure", x.Id.ToString(), x.SourcePatientId?.ToString(), reason: $"{x.Number} {x.Kind}", ct: ct);
            return ((Exposure?)x, (IReadOnlyList<string>)[]);
        });
    }

    public async Task<string?> FollowUpDoneAsync(Guid followUpId, string? result, string user, CancellationToken ct = default)
    {
        var f = await db.FollowUps.SingleOrDefaultAsync(x => x.Id == followUpId, ct);
        if (f is null) return "Follow-up not found.";
        if (string.IsNullOrWhiteSpace(result)) return "Record the result.";
        f.DoneOn = NzTime.Today(clock); f.Result = Eq.Trim(result, 200);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "FollowUp", "StaffExposure", f.ExposureId.ToString(), reason: f.Step, ct: ct);
        return null;
    }

    public async Task<string?> CloseExposureAsync(Guid id, string user, CancellationToken ct = default)
    {
        var x = await db.Exposures.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (x is null) return "Not found.";
        if (await db.FollowUps.AnyAsync(f => f.ExposureId == id && f.DoneOn == null, ct)) return "Finish every follow-up first.";
        x.Closed = true;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Close", "StaffExposure", x.Id.ToString(), ct: ct);
        return null;
    }

    public async Task<(FitTest? Row, IReadOnlyList<string> Errors)> AddFitTestAsync(FitTestEdit e, string user, CancellationToken ct = default)
    {
        var errors = Staff(e.StaffKey, e.StaffName);
        if (string.IsNullOrWhiteSpace(e.Mask)) errors.Add("Give the mask make and model.");
        if (e.Method is not ("Qualitative" or "Quantitative")) errors.Add("Choose qualitative or quantitative.");
        if (!Enum.IsDefined(e.Result)) errors.Add("Choose pass or fail.");
        if (e.Method == "Quantitative" && e.FitFactor is null) errors.Add("Give the fit factor for a quantitative test.");
        var today = NzTime.Today(clock);
        var tested = e.TestedOn ?? today;
        if (tested > today) errors.Add("The test date can't be in the future.");
        if (errors.Count > 0) return (null, errors);
        var f = new FitTest
        {
            StaffKey = e.StaffKey!.Trim(),
            StaffName = e.StaffName!.Trim(),
            Mask = e.Mask!.Trim(),
            Size = Eq.Trim(e.Size, 20),
            Method = e.Method!,
            Result = e.Result,
            FitFactor = e.FitFactor,
            TestedOn = tested,
            DueOn = e.Result == FitResult.Pass ? tested.AddMonths(12) : tested,
            Tester = user,
        };
        db.FitTests.Add(f);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Add", "FitTest", f.Id.ToString(), reason: $"{f.StaffKey} {f.Mask} {f.Result}", ct: ct);
        return (f, []);
    }

    /// <summary>What is due in the next <paramref name="days"/> days or overdue: vaccinations, fit tests (latest per person and mask) and exposure follow-ups.</summary>
    public async Task<IReadOnlyList<DueItem>> DueAsync(int days, string? staffKey = null, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var until = today.AddDays(days);
        var vq = db.Vaccinations.AsNoTracking().Where(v => v.NextDueOn != null);
        var fq = db.FitTests.AsNoTracking();
        if (staffKey is not null) { vq = vq.Where(v => v.StaffKey == staffKey); fq = fq.Where(f => f.StaffKey == staffKey); }
        var vac = (await vq.ToListAsync(ct)).GroupBy(v => (v.StaffKey, v.Vaccine)).Select(g => g.OrderByDescending(v => v.At).First()).Where(v => v.NextDueOn <= until)
            .Select(v => new DueItem("Vaccination", v.StaffKey, v.StaffName, v.Vaccine.ToString(), v.NextDueOn!.Value, v.NextDueOn < today, v.Id));
        var fit = (await fq.ToListAsync(ct)).GroupBy(f => (f.StaffKey, f.Mask)).Select(g => g.OrderByDescending(f => f.TestedOn).First()).Where(f => f.DueOn <= until)
            .Select(f => new DueItem("Fit test", f.StaffKey, f.StaffName, f.Mask + (f.Result == FitResult.Fail ? " (failed – try another mask)" : ""), f.DueOn, f.DueOn < today, f.Id));
        var xq = from f in db.FollowUps.AsNoTracking() join x in db.Exposures.AsNoTracking() on f.ExposureId equals x.Id where f.DoneOn == null && f.DueOn <= until select new { f, x };
        if (staffKey is not null) xq = xq.Where(r => r.x.StaffKey == staffKey);
        var fol = (await xq.ToListAsync(ct)).Select(r => new DueItem("Exposure follow-up", r.x.StaffKey, r.x.StaffName, $"{r.x.Number}: {r.f.Step}", r.f.DueOn, r.f.DueOn < today, r.f.Id));
        return vac.Concat(fit).Concat(fol).OrderBy(d => d.DueOn).ThenBy(d => d.StaffName, StringComparer.Ordinal).ToList();
    }

    /// <summary>Returned by StaffHealthService.RecordAsync.</summary>
    public sealed record StaffRecord(string StaffKey, IReadOnlyList<StaffVaccination> Vaccinations, IReadOnlyList<Exposure> Exposures, IReadOnlyList<ExposureFollowUp> FollowUps, IReadOnlyList<FitTest> FitTests, IReadOnlyList<DueItem> Due);

    public async Task<StaffRecord> RecordAsync(string staffKey, CancellationToken ct = default)
    {
        var ex = await db.Exposures.AsNoTracking().Where(x => x.StaffKey == staffKey).OrderByDescending(x => x.HappenedAt).ToListAsync(ct);
        var ids = ex.Select(x => x.Id).ToList();
        return new(staffKey, await db.Vaccinations.AsNoTracking().Where(v => v.StaffKey == staffKey).OrderByDescending(v => v.At).ToListAsync(ct), ex,
            await db.FollowUps.AsNoTracking().Where(f => ids.Contains(f.ExposureId)).OrderBy(f => f.DueOn).ToListAsync(ct),
            await db.FitTests.AsNoTracking().Where(f => f.StaffKey == staffKey).OrderByDescending(f => f.TestedOn).ToListAsync(ct), await DueAsync(60, staffKey, ct));
    }

    /// <summary>Returned by StaffHealthService.StaffAsync.</summary>
    public sealed record StaffRow(string StaffKey, string StaffName, int Vaccinations, int OpenExposures, DateOnly? FitDue);

    public async Task<IReadOnlyList<StaffRow>> StaffAsync(CancellationToken ct = default)
    {
        var v = await db.Vaccinations.AsNoTracking().Select(x => new { x.StaffKey, x.StaffName }).ToListAsync(ct);
        var e = await db.Exposures.AsNoTracking().Select(x => new { x.StaffKey, x.StaffName, x.Closed }).ToListAsync(ct);
        var f = await db.FitTests.AsNoTracking().Select(x => new { x.StaffKey, x.StaffName, x.DueOn }).ToListAsync(ct);
        var names = v.Select(x => (x.StaffKey, x.StaffName)).Concat(e.Select(x => (x.StaffKey, x.StaffName))).Concat(f.Select(x => (x.StaffKey, x.StaffName)))
            .GroupBy(x => x.StaffKey, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last().StaffName, StringComparer.Ordinal);
        return names.Select(n => new StaffRow(n.Key, n.Value, v.Count(x => x.StaffKey == n.Key), e.Count(x => x.StaffKey == n.Key && !x.Closed),
            f.Where(x => x.StaffKey == n.Key).Select(x => (DateOnly?)x.DueOn).Max())).OrderBy(r => r.StaffName, StringComparer.Ordinal).ToList();
    }

    private static List<string> Staff(string? key, string? name)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(key)) errors.Add("Choose the staff member.");
        if (string.IsNullOrWhiteSpace(name)) errors.Add("Give the staff member's name.");
        return errors;
    }
}
