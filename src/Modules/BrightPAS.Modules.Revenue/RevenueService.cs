using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Revenue;

/// <summary>Request body for POST /api/revenue/payers.</summary>
public sealed record PayerInput(Guid? Id, string Code, string Name, string Country, PayerKind Kind, ClaimFormat Format, string? PayerNumber, int TimelyFilingDays, bool MemberIsNationalId, bool IsActive);
/// <summary>Request body for POST /api/revenue/fees.</summary>
public sealed record FeeInput(Guid? Id, string Country, string CodeSystem, string Code, string Description, decimal Amount, string Currency, bool IsActive);
/// <summary>Request body for POST /api/revenue/charges.</summary>
public sealed record ChargeInput(Guid PatientId, Guid PayerId, Guid FeeId, DateOnly ServiceDate, int Units, string? Diagnoses, string? Clinician, string? ProviderNumber, string? MemberNumber);
/// <summary>Request body for PUT /api/revenue/settings.</summary>
public sealed record RcmSettingsInput(string? BillingName, string? BillingNumber, string? TaxId, int FilingWarnDays);
/// <summary>Request body for POST /api/revenue/claims/{id:guid}/resubmit.</summary>
public sealed record ResubmitInput(string? MemberNumber, string? Diagnoses, string? Note);

/// <summary>Returned by RevenueService.ChargesAsync.</summary>
public sealed record ChargeRow(Guid Id, Guid PatientId, string Patient, string Payer, string Country, string Code, string Description, DateOnly ServiceDate, int Units, decimal Amount,
    string Currency, string? Diagnoses, string? Clinician, string? ProviderNumber, string Status, string? Claim, int FilingDaysLeft, bool FilingWarning);
/// <summary>Returned by RevenueService.ClaimsAsync.</summary>
public sealed record ClaimRow(Guid Id, string Number, Guid PatientId, string Patient, Guid PayerId, string Payer, string Country, string Format, string Status, decimal Total, decimal Paid,
    decimal Adjusted, decimal Outstanding, string Currency, string? MemberNumber, DateTimeOffset CreatedAt, DateTimeOffset? SubmittedAt, string? DenialCode, string? DenialText, string? Notes,
    int Submissions, IReadOnlyList<string> Problems, IReadOnlyList<string> Lines);
/// <summary>Returned by RevenueService.BatchesAsync and RevenueService.ToBatch.</summary>
public sealed record BatchRow(Guid Id, string Number, string Payer, string Format, int Claims, decimal Total, string FileName, DateTimeOffset CreatedAt, string CreatedBy);
/// <summary>Returned by RevenueService.SubmitAsync.</summary>
public sealed record SubmitResult(BatchRow? Batch, int Held, IReadOnlyList<string> Problems);
/// <summary>Returned by RevenueService.RemittanceAsync.</summary>
public sealed record RemitResult(int Paid, int PartPaid, int Denied, IReadOnlyList<string> Problems);
/// <summary>Part of RcmStats.Ageing.</summary>
public sealed record AgeingRow(string Payer, string Currency, decimal Days0To30, decimal Days31To60, decimal Days61To90, decimal Over90, decimal Total);
/// <summary>Returned by RevenueService.StatsAsync.</summary>
public sealed record RcmStats(int Charges, int ClaimsSubmitted, decimal Billed, decimal Collected, decimal Outstanding, int Denied, decimal? DenialRate, int? MedianDaysToPay,
    IReadOnlyList<KeyValuePair<string, int>> TopDenials, IReadOnlyList<AgeingRow> Ageing);

/// <summary>Revenue cycle by country (0.60.0, ADR 0077).</summary>
public sealed class RevenueService(RcmDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Countries = ["NZ", "AU", "GB", "US"];
    public static readonly string[] CodeSystems = ["NZ", "MBS", "CPT", "HCPCS", "GB", "LOCAL"];

    // ------------------------------------------------------------------ settings
    public async Task<RcmSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new RcmSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(RcmSettingsInput r, string user, CancellationToken ct = default)
    {
        if (r.FilingWarnDays is < 1 or > 90) return ["Warn 1 to 90 days before the filing limit."];
        var s = await SettingsAsync(ct);
        (s.BillingNumber, s.BillingName, s.TaxId, s.FilingWarnDays, s.UpdatedAt, s.UpdatedBy) = (Trim(r.BillingNumber, 20), Trim(r.BillingName, 150), Trim(r.TaxId, 20), r.FilingWarnDays, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "RcmSettings", "1", reason: $"billing {s.BillingNumber}; warn {r.FilingWarnDays} d", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ payers and fees
    public async Task<IReadOnlyList<RcmPayer>> PayersAsync(CancellationToken ct = default) => await db.Payers.AsNoTracking().OrderBy(p => p.Country).ThenBy(p => p.Name).ToListAsync(ct);
    public async Task<IReadOnlyList<RcmFee>> FeesAsync(CancellationToken ct = default) => await db.Fees.AsNoTracking().OrderBy(f => f.Country).ThenBy(f => f.CodeSystem).ThenBy(f => f.Code).ToListAsync(ct);

    public async Task<(RcmPayer? Payer, IReadOnlyList<string> Errors)> SavePayerAsync(PayerInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the payer.");
        if (Trim(r.Name, 150) is not { Length: >= 2 }) errors.Add("Enter the payer's name.");
        if (!Countries.Contains(r.Country, StringComparer.Ordinal)) errors.Add("Choose the country.");
        if (!Enum.IsDefined(r.Kind)) errors.Add("Choose the kind of payer.");
        if (!Enum.IsDefined(r.Format)) errors.Add("Choose the claim file format.");
        if (r.Format == ClaimFormat.UsX12837P && r.Country != "US") errors.Add("The 837P file is for United States payers.");
        if (r.Format == ClaimFormat.AuMedicare && r.Country != "AU") errors.Add("The Medicare claim file is for Australian payers.");
        if (r.Format == ClaimFormat.UsX12837P && Trim(r.PayerNumber, 40) is null) errors.Add("Enter the payer ID used in claim files.");
        if (r.TimelyFilingDays is < 7 or > 730) errors.Add("The filing limit must be 7 to 730 days.");
        if (errors.Count == 0 && await db.Payers.AnyAsync(x => x.Code == code && x.Id != r.Id, ct)) errors.Add($"Another payer already uses the code {code}.");
        RcmPayer? p = null;
        if (r.Id is { } id && (p = await db.Payers.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Payer not found.");
        if (errors.Count > 0) return (null, errors);
        if (p is null) db.Payers.Add(p = new RcmPayer { Code = code, Name = "", Country = r.Country });
        (p.Code, p.Name, p.Country, p.Kind, p.Format, p.PayerNumber, p.TimelyFilingDays, p.MemberIsNationalId, p.IsActive) =
            (code, Trim(r.Name, 150)!, r.Country, r.Kind, r.Format, Trim(r.PayerNumber, 40), r.TimelyFilingDays, r.MemberIsNationalId, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "RcmPayer", p.Id.ToString(), reason: $"{code} {p.Name} {p.Country} {p.Format}", ct: ct);
        return (p, []);
    }

    public async Task<(RcmFee? Fee, IReadOnlyList<string> Errors)> SaveFeeAsync(FeeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var currency = (r.Currency ?? "").Trim().ToUpperInvariant();
        if (!Countries.Contains(r.Country, StringComparer.Ordinal)) errors.Add("Choose the country.");
        if (!CodeSystems.Contains(r.CodeSystem, StringComparer.Ordinal)) errors.Add("Choose the code system.");
        if (code.Length is < 1 or > 20) errors.Add("Enter the item code.");
        if (Trim(r.Description, 200) is not { Length: >= 2 }) errors.Add("Enter a description.");
        if (r.Amount is < 0 or > 10000000) errors.Add("The amount must be 0 or more.");
        if (!Regional.Currencies.ContainsKey(currency)) errors.Add("Choose a currency.");
        if (errors.Count == 0 && await db.Fees.AnyAsync(x => x.Country == r.Country && x.CodeSystem == r.CodeSystem && x.Code == code && x.Id != r.Id, ct)) errors.Add($"{r.CodeSystem} {code} is already in the fee schedule.");
        RcmFee? f = null;
        if (r.Id is { } id && (f = await db.Fees.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Fee not found.");
        if (errors.Count > 0) return (null, errors);
        if (f is null) db.Fees.Add(f = new RcmFee { Country = r.Country, CodeSystem = r.CodeSystem, Code = code, Description = "", Currency = currency });
        (f.Country, f.CodeSystem, f.Code, f.Description, f.Amount, f.Currency, f.IsActive) = (r.Country, r.CodeSystem, code, Trim(r.Description, 200)!, r.Amount, currency, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "RcmFee", f.Id.ToString(), reason: $"{f.Country} {f.CodeSystem} {code} {r.Amount} {currency}", ct: ct);
        return (f, []);
    }

    // ------------------------------------------------------------------ charges
    public async Task<(RcmCharge? Charge, IReadOnlyList<string> Errors)> AddChargeAsync(ChargeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        var payer = await db.Payers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PayerId, ct);
        var fee = await db.Fees.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.FeeId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        if (payer is null || !payer.IsActive) errors.Add("Choose a payer in use.");
        if (fee is null || !fee.IsActive) errors.Add("Choose a fee item in use.");
        if (payer is not null && fee is not null && payer.Country != fee.Country) errors.Add($"That fee item is for {fee.Country}; the payer is in {payer.Country}.");
        if (r.Units is < 1 or > 99) errors.Add("Units must be 1 to 99.");
        if (r.ServiceDate > NzTime.Today(clock)) errors.Add("The service date cannot be in the future.");
        var dx = Codes(r.Diagnoses);
        if (dx.Count > 4) errors.Add("Up to 4 diagnosis codes.");
        foreach (var d in dx.Where(d => !ClaimFiles.IsIcd10(d))) errors.Add($"{d} is not an ICD-10 code.");
        if (errors.Count > 0) return (null, errors);
        var c = new RcmCharge
        {
            PatientId = r.PatientId,
            PayerId = r.PayerId,
            FeeId = r.FeeId,
            ServiceDate = r.ServiceDate,
            Units = r.Units,
            Amount = fee!.Amount * r.Units,
            Diagnoses = dx.Count == 0 ? null : string.Join(',', dx),
            Clinician = Trim(r.Clinician, 150),
            ProviderNumber = Trim(r.ProviderNumber, 20)?.ToUpperInvariant(),
            MemberNumber = Trim(r.MemberNumber, 40),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user
        };
        db.Charges.Add(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "RcmCharge", c.Id.ToString(), c.PatientId.ToString(), reason: $"{payer!.Code} {fee.CodeSystem} {fee.Code} x{r.Units} {c.Amount} {fee.Currency}", ct: ct);
        return (c, []);
    }

    public async Task<string?> RemoveChargeAsync(Guid id, string user, CancellationToken ct = default)
    {
        var c = await db.Charges.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Charge not found.";
        if (c.Status != ChargeStatus.Open) return "Only a charge not yet on a claim can be removed.";
        db.Charges.Remove(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delete", "RcmCharge", c.Id.ToString(), c.PatientId.ToString(), ct: ct);
        return null;
    }

    /// <summary>Open charges, oldest first, with the days left before each payer's filing limit.</summary>
    public async Task<IReadOnlyList<ChargeRow>> ChargesAsync(bool openOnly, Guid? patientId = null, CancellationToken ct = default)
    {
        var q = db.Charges.AsNoTracking();
        if (openOnly) q = q.Where(c => c.Status == ChargeStatus.Open);
        if (patientId is { } pid) q = q.Where(c => c.PatientId == pid);
        var list = await q.OrderBy(c => c.ServiceDate).Take(500).ToListAsync(ct);
        var s = await SettingsAsync(ct);
        var payers = await db.Payers.AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        var fees = await db.Fees.AsNoTracking().ToDictionaryAsync(f => f.Id, ct);
        var claimIds = list.Where(c => c.ClaimId != null).Select(c => c.ClaimId!.Value).Distinct().ToList();
        var claims = await db.Claims.AsNoTracking().Where(c => claimIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Number, ct);
        var names = await NamesAsync(list.Select(c => c.PatientId), ct);
        var today = NzTime.Today(clock);
        return [.. list.Select(c =>
        {
            var p = payers[c.PayerId]; var f = fees[c.FeeId];
            var left = c.ServiceDate.AddDays(p.TimelyFilingDays).DayNumber - today.DayNumber;
            return new ChargeRow(c.Id, c.PatientId, names.GetValueOrDefault(c.PatientId, "?"), p.Name, p.Country, f.Code, f.Description, c.ServiceDate, c.Units, c.Amount, f.Currency, c.Diagnoses,
                c.Clinician, c.ProviderNumber, c.Status.ToString(), c.ClaimId is { } cid ? claims.GetValueOrDefault(cid) : null, left, c.Status == ChargeStatus.Open && left <= s.FilingWarnDays);
        })];
    }

    // ------------------------------------------------------------------ claims
    /// <summary>Puts each patient's open charges for a payer onto one draft claim.</summary>
    public async Task<int> MakeClaimsAsync(Guid? payerId, string user, CancellationToken ct = default)
    {
        var q = db.Charges.Where(c => c.Status == ChargeStatus.Open);
        if (payerId is { } pid) q = q.Where(c => c.PayerId == pid);
        var open = await q.ToListAsync(ct);
        if (open.Count == 0) return 0;
        var s = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        var made = new List<RcmClaim>();
        foreach (var g in open.GroupBy(c => (c.PatientId, c.PayerId)))
        {
            var claim = new RcmClaim
            {
                Number = $"CL{s.NextClaim++:000000}",
                PatientId = g.Key.PatientId,
                PayerId = g.Key.PayerId,
                Total = g.Sum(c => c.Amount),
                MemberNumber = g.Select(c => c.MemberNumber).FirstOrDefault(m => m is not null),
                CreatedAt = now
            };
            db.Claims.Add(claim);
            foreach (var c in g) (c.ClaimId, c.Status) = (claim.Id, ChargeStatus.Claimed);
            made.Add(claim);
        }
        await db.SaveChangesAsync(ct);
        foreach (var c in made) await audit.WriteAsync(user, "Create", "RcmClaim", c.Id.ToString(), c.PatientId.ToString(), reason: $"{c.Number} {c.Total}", ct: ct);
        return made.Count;
    }

    /// <summary>Checks each draft claim for the payer against the country's rules and writes the ones that pass into one claim file. Claims with problems stay as drafts.</summary>
    public async Task<SubmitResult> SubmitAsync(Guid payerId, string user, CancellationToken ct = default)
    {
        var payer = await db.Payers.AsNoTracking().SingleOrDefaultAsync(p => p.Id == payerId, ct);
        if (payer is null) return new(null, 0, ["Payer not found."]);
        var s = await SettingsAsync(ct);
        if (payer.Format == ClaimFormat.UsX12837P)
        {
            var org = new List<string>();
            if (!ClaimFiles.IsNpi(s.BillingNumber)) org.Add("Settings: the organisation's billing NPI is missing or fails its check.");
            if (s.TaxId is null || s.TaxId.Count(char.IsAsciiDigit) != 9) org.Add("Settings: the organisation's tax ID (EIN, 9 digits) is missing.");
            if (s.BillingName is null) org.Add("Settings: the billing name is missing.");
            if (org.Count > 0) return new(null, 0, org);
        }
        var drafts = await db.Claims.Where(c => c.PayerId == payerId && c.Status == ClaimStatus.Draft).OrderBy(c => c.Number).ToListAsync(ct);
        if (drafts.Count == 0) return new(null, 0, ["No draft claims for this payer."]);
        var problems = new List<string>();
        var ok = new List<(RcmClaim Claim, FileClaim File)>();
        var fees = await db.Fees.AsNoTracking().ToDictionaryAsync(f => f.Id, ct);
        foreach (var c in drafts)
        {
            var (file, issues) = await BuildAsync(c, payer, fees, ct);
            if (issues.Count > 0) problems.AddRange(issues.Select(i => $"{c.Number}: {i}"));
            else ok.Add((c, file!));
        }
        if (ok.Count == 0) return new(null, drafts.Count, problems);
        var now = clock.GetUtcNow();
        var number = $"B{s.NextBatch++:000000}";
        var content = ClaimFiles.Write(payer.Format, number, payer, s, [.. ok.Select(x => x.File)], now);
        var batch = new RcmBatch { Number = number, PayerId = payer.Id, Format = payer.Format, Claims = ok.Count, Total = ok.Sum(x => x.Claim.Total), FileName = ClaimFiles.FileName(payer.Format, number), Content = content, CreatedAt = now, CreatedBy = user };
        db.Batches.Add(batch);
        foreach (var (c, _) in ok) (c.Status, c.BatchId, c.SubmittedAt, c.Submissions) = (ClaimStatus.Submitted, batch.Id, now, c.Submissions + 1);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Submit", "RcmBatch", batch.Id.ToString(), reason: $"{number} {payer.Code} {ok.Count} claim(s) {batch.Total}", ct: ct);
        return new(ToBatch(batch, payer.Name), drafts.Count - ok.Count, problems);
    }

    private async Task<(FileClaim? File, List<string> Problems)> BuildAsync(RcmClaim c, RcmPayer payer, Dictionary<Guid, RcmFee> fees, CancellationToken ct)
    {
        var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == c.PatientId, ct);
        var charges = await db.Charges.AsNoTracking().Where(x => x.ClaimId == c.Id).OrderBy(x => x.ServiceDate).ToListAsync(ct);
        var dx = charges.SelectMany(x => Codes(x.Diagnoses)).Distinct(StringComparer.Ordinal).ToList();
        var problems = ClaimFiles.Check(payer, c.MemberNumber, dx, charges.Select(x => (fees[x.FeeId], x.ProviderNumber)));
        if (charges.Count == 0) problems.Add("The claim has no charges.");
        if (problems.Count > 0) return (null, problems);
        return (new FileClaim(c.Number, c.MemberNumber!, p.FamilyName, p.GivenNames, p.DateOfBirth, p.Sex.ToString(), dx, c.Total,
            [.. charges.Select(x => { var f = fees[x.FeeId]; return new FileLine(f.Code, f.CodeSystem, f.Description, x.ServiceDate, x.Units, x.Amount, x.ProviderNumber, x.Clinician); })]), []);
    }

    /// <summary>Reads a remittance (X12 835 or CSV) and settles the claims in it.</summary>
    public async Task<RemitResult> RemittanceAsync(string? text, string user, CancellationToken ct = default)
    {
        var (items, problems) = ClaimFiles.ReadRemittance(text);
        int paid = 0, part = 0, denied = 0;
        var now = clock.GetUtcNow();
        foreach (var r in items)
        {
            var c = await db.Claims.SingleOrDefaultAsync(x => x.Number == r.ClaimNumber, ct);
            if (c is null) { problems.Add($"{r.ClaimNumber}: claim not found."); continue; }
            if (c.Status is not (ClaimStatus.Submitted or ClaimStatus.Appealed or ClaimStatus.PartPaid)) { problems.Add($"{r.ClaimNumber}: not waiting for payment ({c.Status})."); continue; }
            var charges = await db.Charges.Where(x => x.ClaimId == c.Id).ToListAsync(ct);
            c.Paid += r.Paid;
            c.Adjusted += r.Adjusted;
            c.SettledAt = now;
            if (r.Denied || (r.Paid == 0 && r.DenialCode is not null))
            {
                (c.Status, c.DenialCode, c.DenialText) = (ClaimStatus.Denied, r.DenialCode, Trim(ClaimFiles.DenialText(r.DenialCode) ?? r.DenialCode, 300));
                foreach (var x in charges) x.Status = ChargeStatus.Denied;
                denied++;
            }
            else if (c.Paid + c.Adjusted >= c.Total)
            {
                (c.Status, c.DenialCode, c.DenialText) = (ClaimStatus.Paid, null, null);
                foreach (var x in charges) x.Status = ChargeStatus.Paid;
                paid++;
            }
            else
            {
                c.Status = ClaimStatus.PartPaid;
                if (r.DenialCode is not null) (c.DenialCode, c.DenialText) = (r.DenialCode, Trim(ClaimFiles.DenialText(r.DenialCode) ?? r.DenialCode, 300));
                part++;
            }
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(user, "Remittance", "RcmClaim", c.Id.ToString(), c.PatientId.ToString(), reason: $"{c.Number} paid {r.Paid}{(r.DenialCode is null ? "" : " " + r.DenialCode)} → {c.Status}", ct: ct);
        }
        return new(paid, part, denied, problems);
    }

    /// <summary>Corrects a denied claim and puts it back as a draft for the next file.</summary>
    public async Task<string?> ResubmitAsync(Guid id, ResubmitInput r, string user, CancellationToken ct = default)
    {
        var c = await db.Claims.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Claim not found.";
        if (c.Status != ClaimStatus.Denied) return "Only a denied claim can be corrected and sent again.";
        var charges = await db.Charges.Where(x => x.ClaimId == c.Id).ToListAsync(ct);
        var dx = Codes(r.Diagnoses);
        if (dx.Count > 4) return "Up to 4 diagnosis codes.";
        if (dx.FirstOrDefault(d => !ClaimFiles.IsIcd10(d)) is { } bad) return $"{bad} is not an ICD-10 code.";
        if (Trim(r.MemberNumber, 40) is { } m) c.MemberNumber = m;
        if (dx.Count > 0) foreach (var x in charges) x.Diagnoses = string.Join(',', dx);
        foreach (var x in charges) x.Status = ChargeStatus.Claimed;
        (c.Status, c.Paid, c.Adjusted, c.DenialCode, c.DenialText) = (ClaimStatus.Draft, 0, 0, null, null);
        AddNote(c, user, $"Corrected and sent again{(Trim(r.Note, 500) is { } n ? ": " + n : "")}");
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Resubmit", "RcmClaim", c.Id.ToString(), c.PatientId.ToString(), reason: c.Number, ct: ct);
        return null;
    }

    public async Task<string?> AppealAsync(Guid id, string? note, string user, CancellationToken ct = default)
    {
        var c = await db.Claims.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Claim not found.";
        if (c.Status is not (ClaimStatus.Denied or ClaimStatus.PartPaid)) return "Only a denied or part-paid claim can be appealed.";
        if (Trim(note, 1000) is not { } n) return "Say why the decision is wrong (the appeal letter's main point).";
        c.Status = ClaimStatus.Appealed;
        AddNote(c, user, "Appealed: " + n);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Appeal", "RcmClaim", c.Id.ToString(), c.PatientId.ToString(), reason: c.Number, ct: ct);
        return null;
    }

    /// <summary>Closes the balance: write it off, or move it to the patient to pay.</summary>
    public async Task<string?> CloseAsync(Guid id, bool patientPays, string? reason, string user, CancellationToken ct = default)
    {
        var c = await db.Claims.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Claim not found.";
        if (c.Status is not (ClaimStatus.Denied or ClaimStatus.PartPaid or ClaimStatus.Appealed)) return "Only a denied, part-paid or appealed claim can be closed this way.";
        if (Trim(reason, 300) is not { } why) return patientPays ? "Say why the patient pays (e.g. not covered, deductible)." : "Say why the balance is written off.";
        var charges = await db.Charges.Where(x => x.ClaimId == c.Id).ToListAsync(ct);
        c.Status = patientPays ? ClaimStatus.PatientPays : ClaimStatus.WrittenOff;
        foreach (var x in charges.Where(x => x.Status != ChargeStatus.Paid)) x.Status = patientPays ? ChargeStatus.PatientPays : ChargeStatus.WrittenOff;
        AddNote(c, user, (patientPays ? "Moved to the patient: " : "Written off: ") + why + $" ({c.Total - c.Paid - c.Adjusted:0.00})");
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, patientPays ? "PatientPays" : "WriteOff", "RcmClaim", c.Id.ToString(), c.PatientId.ToString(), reason: $"{c.Number} {why}", ct: ct);
        return null;
    }

    // ------------------------------------------------------------------ views
    /// <summary>Claims in a view: "draft", "submitted" (waiting for payment), "denied", "closed", "all".</summary>
    public async Task<IReadOnlyList<ClaimRow>> ClaimsAsync(string? view, Guid? patientId = null, CancellationToken ct = default)
    {
        IQueryable<RcmClaim> q = db.Claims.AsNoTracking();
        if (patientId is { } pid) q = q.Where(c => c.PatientId == pid);
        q = view switch
        {
            "draft" => q.Where(c => c.Status == ClaimStatus.Draft),
            "submitted" => q.Where(c => c.Status == ClaimStatus.Submitted || c.Status == ClaimStatus.PartPaid || c.Status == ClaimStatus.Appealed),
            "denied" => q.Where(c => c.Status == ClaimStatus.Denied),
            "closed" => q.Where(c => c.Status == ClaimStatus.Paid || c.Status == ClaimStatus.WrittenOff || c.Status == ClaimStatus.PatientPays),
            _ => q
        };
        var list = await q.OrderByDescending(c => c.CreatedAt).Take(500).ToListAsync(ct);
        var payers = await db.Payers.AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        var fees = await db.Fees.AsNoTracking().ToDictionaryAsync(f => f.Id, ct);
        var ids = list.Select(c => c.Id).ToList();
        var charges = (await db.Charges.AsNoTracking().Where(x => x.ClaimId != null && ids.Contains(x.ClaimId.Value)).ToListAsync(ct)).ToLookup(x => x.ClaimId!.Value);
        var names = await NamesAsync(list.Select(c => c.PatientId), ct);
        var rows = new List<ClaimRow>();
        foreach (var c in list)
        {
            var p = payers[c.PayerId];
            var cs = charges[c.Id].ToList();
            var problems = c.Status == ClaimStatus.Draft
                ? ClaimFiles.Check(p, c.MemberNumber, [.. cs.SelectMany(x => Codes(x.Diagnoses)).Distinct(StringComparer.Ordinal)], cs.Select(x => (fees[x.FeeId], x.ProviderNumber)))
                : [];
            var currency = cs.Count > 0 ? fees[cs[0].FeeId].Currency : Regional.Currency;
            var open = c.Status is ClaimStatus.Paid or ClaimStatus.WrittenOff or ClaimStatus.PatientPays ? 0 : c.Total - c.Paid - c.Adjusted;
            rows.Add(new ClaimRow(c.Id, c.Number, c.PatientId, names.GetValueOrDefault(c.PatientId, "?"), p.Id, p.Name, p.Country, p.Format.ToString(), c.Status.ToString(), c.Total, c.Paid, c.Adjusted,
                open, currency, c.MemberNumber, c.CreatedAt, c.SubmittedAt, c.DenialCode, c.DenialText, c.Notes, c.Submissions, problems,
                [.. cs.Select(x => { var f = fees[x.FeeId]; return $"{x.ServiceDate:dd/MM/yyyy} {f.CodeSystem} {f.Code} ×{x.Units} {x.Amount:0.00}"; })]));
        }
        return view == "denied" ? [.. rows.OrderBy(r => r.SubmittedAt)] : rows;
    }

    public async Task<IReadOnlyList<BatchRow>> BatchesAsync(CancellationToken ct = default)
    {
        var payers = await db.Payers.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        return [.. (await db.Batches.AsNoTracking().OrderByDescending(b => b.CreatedAt).Take(200).ToListAsync(ct)).Select(b => ToBatch(b, payers.GetValueOrDefault(b.PayerId, "?")))];
    }

    public async Task<RcmBatch?> BatchFileAsync(Guid id, CancellationToken ct = default) => await db.Batches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id, ct);

    public async Task<RcmStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var charges = await db.Charges.AsNoTracking().CountAsync(c => c.CreatedAt >= start && c.CreatedAt < end, ct);
        var claims = await db.Claims.AsNoTracking().Where(c => c.SubmittedAt >= start && c.SubmittedAt < end).ToListAsync(ct);
        var payers = await db.Payers.AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        var currency = await db.Fees.AsNoTracking().GroupBy(f => f.Country).Select(g => new { g.Key, C = g.Select(f => f.Currency).First() }).ToDictionaryAsync(x => x.Key, x => x.C, ct);
        var settled = claims.Where(c => c.SettledAt != null && c.Paid > 0).Select(c => (c.SettledAt!.Value - c.SubmittedAt!.Value).Days).Order().ToList();
        var denied = claims.Count(c => c.DenialCode != null);
        var outstandingClaims = await db.Claims.AsNoTracking().Where(c => c.Status == ClaimStatus.Submitted || c.Status == ClaimStatus.PartPaid || c.Status == ClaimStatus.Denied || c.Status == ClaimStatus.Appealed).ToListAsync(ct);
        var today = NzTime.Today(clock);
        var ageing = outstandingClaims.GroupBy(c => c.PayerId).Select(g =>
        {
            var p = payers[g.Key];
            decimal B(int lo, int hi) => g.Where(c => (today.DayNumber - (c.SubmittedAt ?? c.CreatedAt).NzDate().DayNumber) is var d && d >= lo && d <= hi).Sum(c => c.Total - c.Paid - c.Adjusted);
            return new AgeingRow(p.Name, currency.GetValueOrDefault(p.Country, Regional.Currency), B(0, 30), B(31, 60), B(61, 90), B(91, int.MaxValue), g.Sum(c => c.Total - c.Paid - c.Adjusted));
        }).OrderByDescending(a => a.Total).ToList();
        return new RcmStats(charges, claims.Count, claims.Sum(c => c.Total), claims.Sum(c => c.Paid), outstandingClaims.Sum(c => c.Total - c.Paid - c.Adjusted), denied,
            claims.Count == 0 ? null : Math.Round(100m * denied / claims.Count, 1), settled.Count == 0 ? null : settled[settled.Count / 2],
            [.. claims.Where(c => c.DenialCode != null).GroupBy(c => c.DenialCode!).OrderByDescending(g => g.Count()).Take(10).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))], ageing);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Charges.Where(c => c.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(c => c.PatientId, survivorId), ct)
        + await db.Claims.Where(c => c.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(c => c.PatientId, survivorId), ct);

    // ------------------------------------------------------------------ helpers
    private static BatchRow ToBatch(RcmBatch b, string payer) => new(b.Id, b.Number, payer, b.Format.ToString(), b.Claims, b.Total, b.FileName, b.CreatedAt, b.CreatedBy);

    private async Task<Dictionary<Guid, string>> NamesAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return (await patients.Patients.AsNoTracking().Where(p => list.Contains(p.Id)).Select(p => new { p.Id, p.FamilyName, p.GivenNames }).ToListAsync(ct))
            .ToDictionary(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
    }

    private void AddNote(RcmClaim c, string user, string text)
    {
        var line = $"[{clock.GetUtcNow().ToNz():dd/MM/yyyy HH\\:mm} {user}] {text}";
        var all = c.Notes is null ? line : c.Notes + "\n" + line;
        c.Notes = all.Length > 4000 ? all[^4000..] : all;
    }

    public static List<string> Codes(string? v) =>
        [.. (v ?? "").Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => x.ToUpperInvariant()).Distinct(StringComparer.Ordinal)];

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
