using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Specialties;

/// <summary>Request body for POST /api/maternity/pregnancies.</summary>
public sealed record PregnancyInput(Guid PatientId, DateOnly? LastPeriod, DateOnly? DueDate, int Gravida, int Parity, string? Carer, string? RiskFactors);
/// <summary>Request body for POST /api/maternity/pregnancies/{id:guid}/visits.</summary>
public sealed record VisitInput(DateOnly Date, int? Systolic, int? Diastolic, int? FundalHeightCm, int? FetalHeartRate, int? UrineProtein, bool ReducedMovements, string? Note);
/// <summary>Request body for POST /api/maternity/pregnancies/{id:guid}/births.</summary>
public sealed record BirthInput(DateTimeOffset BornAt, BirthMode Mode, string BabySex, int WeightGrams, int Apgar1, int Apgar5, int BloodLossMl, string? Note);
/// <summary>Request body for POST /api/icu/stays.</summary>
public sealed record IcuAdmitInput(Guid PatientId, string Bed, string Reason);
/// <summary>Request body for POST /api/icu/stays/{id:guid}/scores.</summary>
public sealed record SofaInput(DateOnly Day, int? PaO2FiO2, bool Ventilated, int? Platelets, int? Bilirubin, int? MeanArterialPressure, int Vasopressors, int? Gcs, int? Creatinine, int? UrineMlPerDay);
/// <summary>Request body for POST /api/icu/stays/{id:guid}/fluids.</summary>
public sealed record FluidInput(int Ml, string What);
/// <summary>Part of RegimenInput.Drugs.</summary>
public sealed record RegimenDrugInput(string Drug, decimal Dose, bool PerSquareMetre, string Route, string Days);
/// <summary>Request body for POST /api/oncology/regimens.</summary>
public sealed record RegimenInput(Guid? Id, string Name, string? Tumour, int Cycles, int IntervalDays, bool IsActive, IReadOnlyList<RegimenDrugInput> Drugs);
/// <summary>Request body for POST /api/oncology/plans.</summary>
public sealed record PlanInput(Guid PatientId, Guid RegimenId, string? Intent, int HeightCm, decimal WeightKg, DateOnly StartOn);
/// <summary>Request body for POST /api/oncology/plans/{id:guid}/cycles.</summary>
public sealed record CycleInput(int Number, DateOnly Date, CycleStatus Status, int DosePercent, int ToxicityGrade, string? Toxicity, string? Note);
/// <summary>Request body for POST /api/oncology/mdts.</summary>
public sealed record MdtInput(Guid PatientId, DateOnly Date, string Tumour, string Question, string? Outcome, string? Attendees);
/// <summary>Request body for POST /api/mentalhealth/episodes.</summary>
public sealed record EpisodeInput(Guid PatientId, DateOnly StartedOn, string Team, string LegalStatus, DateOnly? LegalReviewDue, ObservationLevel Observation, string? KeyWorker);
/// <summary>Request body for PUT /api/mentalhealth/episodes/{id:guid}.</summary>
public sealed record EpisodeUpdate(string LegalStatus, DateOnly? LegalReviewDue, ObservationLevel Observation, string? KeyWorker);
/// <summary>Request body for POST /api/mentalhealth/episodes/{id:guid}/risk.</summary>
public sealed record RiskInput(string SelfHarm, string Others, string Vulnerability, string? Plan, DateOnly ReviewBy);
/// <summary>Request body for POST /api/mentalhealth/episodes/{id:guid}/honos.</summary>
public sealed record HonosInput(IReadOnlyList<int> Items, string Stage);
/// <summary>Request body for POST /api/mentalhealth/episodes/{id:guid}/leave.</summary>
public sealed record LeaveInput(DateTimeOffset From, DateTimeOffset Until, string Conditions);

/// <summary>Small text helpers for this project: trims what users type to the length a column allows.</summary>
internal static class Txt
{
    public static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}

/// <summary>Maternity (0.70.0): pregnancies, antenatal visits with warning signs, births.</summary>
public sealed class MaternityService(MatDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<(MatPregnancy? Pregnancy, IReadOnlyList<string> Errors)> StartAsync(PregnancyInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        var today = NzTime.Today(clock);
        var due = r.DueDate ?? (r.LastPeriod is { } l ? ClinicalMaths.DueFromLastPeriod(l) : (DateOnly?)null);
        if (due is null) e.Add("Give the first day of the last period or the due date.");
        else if (due < today.AddDays(-30) || due > today.AddDays(300)) e.Add("The due date must be within the next 43 weeks.");
        if (r.Gravida is < 1 or > 30 || r.Parity < 0 || r.Parity >= r.Gravida) e.Add("Gravida is 1 or more and parity is less than gravida.");
        if (await db.Pregnancies.AnyAsync(p => p.PatientId == r.PatientId && p.Status == PregnancyStatus.Antenatal, ct)) e.Add("This patient already has a current pregnancy.");
        if (e.Count > 0) return (null, e);
        var p = new MatPregnancy
        {
            PatientId = r.PatientId,
            LastPeriod = r.LastPeriod,
            DueDate = due!.Value,
            DatedByScan = r.DueDate is not null,
            Gravida = r.Gravida,
            Parity = r.Parity,
            Carer = Txt.Trim(r.Carer, 150),
            RiskFactors = Txt.Trim(r.RiskFactors, 1000),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Pregnancies.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PregnancyStarted", "MatPregnancy", p.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (p, []);
    }

    /// <summary>Records an antenatal visit and warns about findings that need a doctor.</summary>
    public async Task<(MatVisit? Visit, IReadOnlyList<string> Errors)> VisitAsync(Guid pregnancyId, VisitInput r, string user, CancellationToken ct = default)
    {
        var p = await db.Pregnancies.SingleOrDefaultAsync(x => x.Id == pregnancyId, ct);
        if (p is null) return (null, ["Pregnancy not found."]);
        var e = new List<string>();
        if (p.Status != PregnancyStatus.Antenatal) e.Add("This pregnancy has ended.");
        if (r.Date > NzTime.Today(clock)) e.Add("The visit date can't be in the future.");
        if (r.Systolic is < 50 or > 260 || r.Diastolic is < 20 or > 180) e.Add("Check the blood pressure.");
        if (r.FetalHeartRate is < 50 or > 240) e.Add("Check the fetal heart rate.");
        if (r.UrineProtein is < 0 or > 4) e.Add("Urine protein is 0 (none) to 4 (++++).");
        if (r.FundalHeightCm is < 5 or > 50) e.Add("Check the fundal height.");
        if (e.Count > 0) return (null, e);
        var g = ClinicalMaths.GestationDays(p.DueDate, r.Date);
        var warn = ClinicalMaths.VisitWarnings(g, r.Systolic, r.Diastolic, r.UrineProtein, r.FetalHeartRate, r.FundalHeightCm, r.ReducedMovements);
        var v = new MatVisit
        {
            PregnancyId = p.Id,
            Date = r.Date,
            GestationDays = g,
            Systolic = r.Systolic,
            Diastolic = r.Diastolic,
            FundalHeightCm = r.FundalHeightCm,
            FetalHeartRate = r.FetalHeartRate,
            UrineProtein = r.UrineProtein,
            ReducedMovements = r.ReducedMovements,
            Note = Txt.Trim(r.Note, 1000),
            Warnings = warn.Count == 0 ? null : string.Join("; ", warn),
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Visits.Add(v);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "AntenatalVisit", "MatPregnancy", p.Id.ToString(), patientId: p.PatientId.ToString(), reason: v.Warnings, ct: ct);
        return (v, []);
    }

    /// <summary>Records a birth, marks the pregnancy as delivered and keeps warnings about the baby and the blood loss.</summary>
    public async Task<(MatBirth? Birth, IReadOnlyList<string> Errors)> BirthAsync(Guid pregnancyId, BirthInput r, string user, CancellationToken ct = default)
    {
        var p = await db.Pregnancies.SingleOrDefaultAsync(x => x.Id == pregnancyId, ct);
        if (p is null) return (null, ["Pregnancy not found."]);
        var e = new List<string>();
        if (p.Status == PregnancyStatus.Ended) e.Add("This pregnancy has ended.");
        if (r.BornAt > clock.GetUtcNow().AddMinutes(5)) e.Add("The birth time can't be in the future.");
        if (!Enum.IsDefined(r.Mode)) e.Add("Choose how the baby was born.");
        if (r.BabySex is not ("Female" or "Male" or "Unknown")) e.Add("Choose the baby's sex (Female, Male or Unknown).");
        if (r.WeightGrams is < 200 or > 7000) e.Add("Check the baby's weight (grams).");
        if (r.Apgar1 is < 0 or > 10 || r.Apgar5 is < 0 or > 10) e.Add("Apgar scores are 0 to 10.");
        if (r.BloodLossMl is < 0 or > 10000) e.Add("Check the blood loss (mL).");
        if (e.Count > 0) return (null, e);
        var g = ClinicalMaths.GestationDays(p.DueDate, r.BornAt.NzDate());
        var warn = ClinicalMaths.BirthWarnings(g, r.WeightGrams, r.Apgar5, r.BloodLossMl);
        var b = new MatBirth
        {
            PregnancyId = p.Id,
            BornAt = r.BornAt,
            GestationDays = g,
            Mode = r.Mode,
            BabySex = r.BabySex,
            WeightGrams = r.WeightGrams,
            Apgar1 = r.Apgar1,
            Apgar5 = r.Apgar5,
            BloodLossMl = r.BloodLossMl,
            Note = Txt.Trim(r.Note, 1000),
            Warnings = warn.Count == 0 ? null : string.Join("; ", warn),
            RecordedAt = clock.GetUtcNow(),
            RecordedBy = user,
        };
        db.Births.Add(b);
        p.Status = PregnancyStatus.Delivered;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BirthRecorded", "MatPregnancy", p.Id.ToString(), patientId: p.PatientId.ToString(), reason: b.Warnings, ct: ct);
        return (b, []);
    }

    public async Task<IReadOnlyList<string>> EndAsync(Guid pregnancyId, string? reason, string user, CancellationToken ct = default)
    {
        var p = await db.Pregnancies.SingleOrDefaultAsync(x => x.Id == pregnancyId, ct);
        if (p is null) return ["Pregnancy not found."];
        if (p.Status == PregnancyStatus.Ended) return ["This pregnancy has already ended."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason (e.g. care transferred, postnatal care complete)."];
        p.Status = PregnancyStatus.Ended; p.EndReason = Txt.Trim(reason, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PregnancyEnded", "MatPregnancy", p.Id.ToString(), patientId: p.PatientId.ToString(), reason: p.EndReason, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<MatPregnancy>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Pregnancies.AsNoTracking().Include(p => p.Visits.OrderByDescending(v => v.Date)).Include(p => p.Births).Where(p => p.PatientId == patientId).OrderByDescending(p => p.DueDate).ToListAsync(ct);

    /// <summary>Current pregnancies by due date (the caseload), with the latest visit's warnings.</summary>
    public async Task<IReadOnlyList<MatPregnancy>> CaseloadAsync(CancellationToken ct = default) =>
        await db.Pregnancies.AsNoTracking().Include(p => p.Visits.OrderByDescending(v => v.Date).Take(1)).Where(p => p.Status == PregnancyStatus.Antenatal).OrderBy(p => p.DueDate).Take(500).ToListAsync(ct);

    public async Task<IReadOnlyList<MatBirth>> BirthsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        return await db.Births.AsNoTracking().Where(b => b.BornAt >= start && b.BornAt < end).OrderByDescending(b => b.BornAt).ToListAsync(ct);
    }
}

/// <summary>Intensive care (0.70.0): stays, daily SOFA, fluid balance.</summary>
public sealed class IcuService(IcuDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<(IcuStay? Stay, IReadOnlyList<string> Errors)> AdmitAsync(IcuAdmitInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var bed = r.Bed?.Trim().ToUpperInvariant() ?? "";
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (bed.Length is 0 or > 20) e.Add("Give the ICU bed.");
        if (string.IsNullOrWhiteSpace(r.Reason)) e.Add("Give the reason for admission.");
        if (await db.Stays.AnyAsync(s => s.PatientId == r.PatientId && s.Status == IcuStatus.Admitted, ct)) e.Add("This patient is already in ICU.");
        if (bed.Length > 0 && await db.Stays.AnyAsync(s => s.Bed == bed && s.Status == IcuStatus.Admitted, ct)) e.Add($"Bed {bed} is taken.");
        if (e.Count > 0) return (null, e);
        var s = new IcuStay { PatientId = r.PatientId, Bed = bed, Reason = Txt.Trim(r.Reason, 300)!, AdmittedAt = clock.GetUtcNow(), AdmittedBy = user };
        db.Stays.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "IcuAdmitted", "IcuStay", s.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (s, []);
    }

    /// <summary>Works out the SOFA score from the day's worst values.</summary>
    public async Task<(IcuScore? Score, IReadOnlyList<string> Errors)> ScoreAsync(Guid stayId, SofaInput r, string user, CancellationToken ct = default)
    {
        var s = await db.Stays.SingleOrDefaultAsync(x => x.Id == stayId, ct);
        if (s is null) return (null, ["ICU stay not found."]);
        var e = new List<string>();
        if (s.Status != IcuStatus.Admitted) e.Add("This patient has left ICU.");
        if (r.Day > NzTime.Today(clock) || r.Day < s.AdmittedAt.NzDate()) e.Add("The day must be during the stay.");
        if (r.Gcs is < 3 or > 15) e.Add("GCS is 3 to 15.");
        if (r.Vasopressors is < 0 or > 3) e.Add("Choose the vasopressor level (0–3).");
        if (r.PaO2FiO2 is < 20 or > 700 || r.Platelets is < 0 or > 2000 || r.Bilirubin is < 0 or > 1500 || r.Creatinine is < 0 or > 3000 || r.MeanArterialPressure is < 10 or > 200 || r.UrineMlPerDay is < 0 or > 20000)
            e.Add("Check the values.");
        if (await db.Scores.AnyAsync(x => x.StayId == stayId && x.Day == r.Day, ct)) e.Add("A score is already recorded for that day.");
        if (e.Count > 0) return (null, e);
        var p = ClinicalMaths.Sofa(r.PaO2FiO2, r.Ventilated, r.Platelets, r.Bilirubin, r.MeanArterialPressure, r.Vasopressors, r.Gcs, r.Creatinine, r.UrineMlPerDay);
        var sc = new IcuScore
        {
            StayId = stayId,
            Day = r.Day,
            PaO2FiO2 = r.PaO2FiO2,
            Ventilated = r.Ventilated,
            Platelets = r.Platelets,
            Bilirubin = r.Bilirubin,
            MeanArterialPressure = r.MeanArterialPressure,
            Vasopressors = r.Vasopressors,
            Gcs = r.Gcs,
            Creatinine = r.Creatinine,
            UrineMlPerDay = r.UrineMlPerDay,
            Respiration = p.Respiration,
            Coagulation = p.Coagulation,
            Liver = p.Liver,
            Cardiovascular = p.Cardiovascular,
            Neurological = p.Neurological,
            Renal = p.Renal,
            Total = p.Total,
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Scores.Add(sc);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "SofaScored", "IcuStay", stayId.ToString(), patientId: s.PatientId.ToString(), reason: $"SOFA {p.Total}", ct: ct);
        return (sc, []);
    }

    public async Task<IReadOnlyList<string>> FluidAsync(Guid stayId, FluidInput r, string user, CancellationToken ct = default)
    {
        var s = await db.Stays.SingleOrDefaultAsync(x => x.Id == stayId, ct);
        if (s is null) return ["ICU stay not found."];
        if (s.Status != IcuStatus.Admitted) return ["This patient has left ICU."];
        if (r.Ml == 0 || Math.Abs(r.Ml) > 10000) return ["Give mL in (positive) or out (negative), up to 10 000."];
        if (string.IsNullOrWhiteSpace(r.What)) return ["Say what it was (e.g. IV fluids, urine)."];
        db.Fluids.Add(new IcuFluid { StayId = stayId, At = clock.GetUtcNow(), Ml = r.Ml, What = Txt.Trim(r.What, 100)!, By = user });
        await db.SaveChangesAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> DischargeAsync(Guid stayId, bool died, string? destination, string user, CancellationToken ct = default)
    {
        var s = await db.Stays.SingleOrDefaultAsync(x => x.Id == stayId, ct);
        if (s is null) return ["ICU stay not found."];
        if (s.Status != IcuStatus.Admitted) return ["This patient has already left ICU."];
        if (!died && string.IsNullOrWhiteSpace(destination)) return ["Say where the patient went (ward, hospital, home)."];
        s.Status = died ? IcuStatus.Died : IcuStatus.Discharged; s.EndedAt = clock.GetUtcNow(); s.EndedBy = user; s.Destination = Txt.Trim(destination, 150);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, died ? "IcuDeath" : "IcuDischarged", "IcuStay", s.Id.ToString(), patientId: s.PatientId.ToString(), reason: s.Destination, ct: ct);
        return [];
    }

    /// <summary>Patients in ICU now with their latest SOFA and today's fluid balance (NZ day).</summary>
    public async Task<IReadOnlyList<(IcuStay Stay, IcuScore? Latest, int? Previous, int BalanceToday)>> BoardAsync(CancellationToken ct = default)
    {
        var stays = await db.Stays.AsNoTracking().Include(s => s.Scores).Where(s => s.Status == IcuStatus.Admitted).OrderBy(s => s.Bed).ToListAsync(ct);
        var ids = stays.Select(s => s.Id).ToList();
        var start = NzTime.StartOfDay(NzTime.Today(clock));
        var bal = await db.Fluids.AsNoTracking().Where(f => ids.Contains(f.StayId) && f.At >= start).GroupBy(f => f.StayId).Select(g => new { g.Key, ml = g.Sum(f => f.Ml) }).ToDictionaryAsync(x => x.Key, x => x.ml, ct);
        return [.. stays.Select(s =>
        {
            var ordered = s.Scores.OrderByDescending(x => x.Day).ToList();
            return (s, ordered.FirstOrDefault(), ordered.Skip(1).FirstOrDefault()?.Total, bal.GetValueOrDefault(s.Id));
        })];
    }

    public async Task<IReadOnlyList<IcuStay>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Stays.AsNoTracking().Include(s => s.Scores.OrderBy(x => x.Day)).Include(s => s.Fluids.OrderByDescending(f => f.At).Take(50)).Where(s => s.PatientId == patientId).OrderByDescending(s => s.AdmittedAt).ToListAsync(ct);
}

/// <summary>Oncology (0.70.0): regimens, plans with BSA doses (approved by a second clinician), cycles with toxicity, MDT.</summary>
public sealed class OncologyService(OncDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<IReadOnlyList<OncRegimen>> RegimensAsync(bool activeOnly, CancellationToken ct = default) =>
        await db.Regimens.AsNoTracking().Include(r => r.Drugs.OrderBy(d => d.Sort)).Where(r => !activeOnly || r.IsActive).OrderBy(r => r.Name).ToListAsync(ct);

    public async Task<(OncRegimen? Regimen, IReadOnlyList<string> Errors)> SaveRegimenAsync(RegimenInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var name = r.Name?.Trim() ?? "";
        if (r.Drugs is null || r.Drugs.Any(d => d is null)) return (null, ["A regimen has 1 to 12 drugs."]);
        if (name.Length is 0 or > 100) e.Add("Give the regimen a name.");
        if (r.Cycles is < 1 or > 52) e.Add("Cycles are 1 to 52.");
        if (r.IntervalDays is < 1 or > 90) e.Add("The cycle length is 1 to 90 days.");
        if (r.Drugs.Count is 0 or > 12) e.Add("A regimen has 1 to 12 drugs.");
        if (r.Drugs.Any(d => string.IsNullOrWhiteSpace(d.Drug) || d.Dose <= 0 || d.Dose > 100000 || !System.Text.RegularExpressions.Regex.IsMatch(d.Days ?? "", "^[0-9]{1,2}(,[0-9]{1,2})*$")))
            e.Add("Each drug needs a name, a dose above 0 and cycle days such as 1 or 1,8.");
        if (await db.Regimens.AnyAsync(x => x.Name == name && x.Id != (r.Id ?? Guid.Empty), ct)) e.Add("Another regimen has that name.");
        OncRegimen? reg = null;
        if (r.Id is { } id && (reg = await db.Regimens.Include(x => x.Drugs).SingleOrDefaultAsync(x => x.Id == id, ct)) is null) e.Add("Regimen not found.");
        if (reg is not null && await db.Plans.AnyAsync(p => p.RegimenId == reg.Id, ct)) e.Add("Patients have plans on this regimen, so it can't change. Save it under a new name.");
        if (e.Count > 0) return (null, e);
        if (reg is null) { reg = new OncRegimen { Name = name }; db.Regimens.Add(reg); }
        else db.RegimenDrugs.RemoveRange(reg.Drugs);
        reg.Name = name; reg.Tumour = Txt.Trim(r.Tumour, 100); reg.Cycles = r.Cycles; reg.IntervalDays = r.IntervalDays; reg.IsActive = r.IsActive; reg.UpdatedAt = clock.GetUtcNow(); reg.UpdatedBy = user;
        db.RegimenDrugs.AddRange(r.Drugs.Select((d, n) => new OncRegimenDrug { RegimenId = reg.Id, Drug = d.Drug.Trim(), Dose = d.Dose, PerSquareMetre = d.PerSquareMetre, Route = Txt.Trim(d.Route, 20) ?? "IV", Days = d.Days, Sort = n }));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RegimenSaved", "OncRegimen", reg.Id.ToString(), reason: name, ct: ct);
        return (reg, []);
    }

    /// <summary>Makes a chemotherapy plan from a regimen, with doses worked out from the patient's size.</summary>
    public async Task<(OncPlan? Plan, IReadOnlyList<string> Errors)> PlanAsync(PlanInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        var reg = await db.Regimens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.RegimenId && x.IsActive, ct);
        if (reg is null) e.Add("Regimen not found.");
        if (r.HeightCm is < 50 or > 250) e.Add("Height is 50 to 250 cm.");
        if (r.WeightKg is < 2 or > 400) e.Add("Weight is 2 to 400 kg.");
        if (r.StartOn < NzTime.Today(clock).AddDays(-7)) e.Add("The start date can't be more than a week ago.");
        if (e.Count > 0) return (null, e);
        var p = new OncPlan
        {
            PatientId = r.PatientId,
            RegimenId = reg!.Id,
            RegimenName = reg.Name,
            Intent = Txt.Trim(r.Intent, 50),
            HeightCm = r.HeightCm,
            WeightKg = r.WeightKg,
            BodySurfaceArea = ClinicalMaths.Mosteller(r.HeightCm, r.WeightKg),
            StartOn = r.StartOn,
            Cycles = reg.Cycles,
            IntervalDays = reg.IntervalDays,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Plans.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ChemoPlanned", "OncPlan", p.Id.ToString(), patientId: r.PatientId.ToString(), reason: $"{reg.Name} BSA {p.BodySurfaceArea}", ct: ct);
        return (p, []);
    }

    /// <summary>A second clinician checks the plan (doses, BSA) before the first cycle.</summary>
    public async Task<IReadOnlyList<string>> ApproveAsync(Guid planId, string user, CancellationToken ct = default)
    {
        var p = await db.Plans.SingleOrDefaultAsync(x => x.Id == planId, ct);
        if (p is null) return ["Plan not found."];
        if (p.ApprovedAt is not null) return ["This plan is already checked."];
        if (string.Equals(p.CreatedBy, user, StringComparison.OrdinalIgnoreCase)) return ["A second clinician must check the plan."];
        p.ApprovedAt = clock.GetUtcNow(); p.ApprovedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ChemoPlanChecked", "OncPlan", p.Id.ToString(), patientId: p.PatientId.ToString(), ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> CycleAsync(Guid planId, CycleInput r, string user, CancellationToken ct = default)
    {
        var p = await db.Plans.Include(x => x.Given).SingleOrDefaultAsync(x => x.Id == planId, ct);
        if (p is null) return ["Plan not found."];
        var e = new List<string>();
        if (p.Status != PlanStatus.Active) e.Add("This plan has ended.");
        if (p.ApprovedAt is null) e.Add("A second clinician must check the plan before the first cycle.");
        if (r.Number < 1 || r.Number > p.Cycles) e.Add($"Cycle is 1 to {p.Cycles}.");
        if (p.Given.Any(c => c.Number == r.Number)) e.Add("That cycle is already recorded.");
        if (r.DosePercent is < 0 or > 100) e.Add("Dose given is 0 to 100%.");
        if (r.ToxicityGrade is < 0 or > 5) e.Add("Toxicity grade is 0 to 5.");
        if (r.Status is CycleStatus.Delayed or CycleStatus.Reduced or CycleStatus.Omitted && string.IsNullOrWhiteSpace(r.Note)) e.Add("Say why the cycle was delayed, reduced or left out.");
        if (r.ToxicityGrade >= 3 && r.Status == CycleStatus.Given && r.DosePercent == 100 && string.IsNullOrWhiteSpace(r.Note)) e.Add("Grade 3 or worse toxicity: record why the full dose is still given.");
        if (e.Count > 0) return e;
        db.Cycles.Add(new OncCycle { PlanId = p.Id, Number = r.Number, Date = r.Date, Status = r.Status, DosePercent = r.Status == CycleStatus.Omitted ? 0 : r.DosePercent, ToxicityGrade = r.ToxicityGrade, Toxicity = Txt.Trim(r.Toxicity, 300), Note = Txt.Trim(r.Note, 500), At = clock.GetUtcNow(), By = user });
        if (r.Number == p.Cycles) p.Status = PlanStatus.Completed;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ChemoCycle", "OncPlan", p.Id.ToString(), patientId: p.PatientId.ToString(), reason: $"cycle {r.Number} {r.Status} {r.DosePercent}% tox {r.ToxicityGrade}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> StopAsync(Guid planId, string? reason, string user, CancellationToken ct = default)
    {
        var p = await db.Plans.SingleOrDefaultAsync(x => x.Id == planId, ct);
        if (p is null) return ["Plan not found."];
        if (p.Status != PlanStatus.Active) return ["This plan has already ended."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason for stopping."];
        p.Status = PlanStatus.Stopped; p.EndReason = Txt.Trim(reason, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ChemoStopped", "OncPlan", p.Id.ToString(), patientId: p.PatientId.ToString(), reason: p.EndReason, ct: ct);
        return [];
    }

    public async Task<(OncMdt? Mdt, IReadOnlyList<string> Errors)> MdtAsync(MdtInput r, string user, CancellationToken ct = default)
    {
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) return (null, ["Patient not found."]);
        if (string.IsNullOrWhiteSpace(r.Tumour) || string.IsNullOrWhiteSpace(r.Question)) return (null, ["Give the tumour group and the question for the meeting."]);
        var m = new OncMdt { PatientId = r.PatientId, Date = r.Date, Tumour = Txt.Trim(r.Tumour, 100)!, Question = Txt.Trim(r.Question, 500)!, Outcome = Txt.Trim(r.Outcome, 1000), Attendees = Txt.Trim(r.Attendees, 500), At = clock.GetUtcNow(), By = user };
        db.Mdts.Add(m);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MdtRecorded", "OncMdt", m.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (m, []);
    }

    public async Task<IReadOnlyList<OncPlan>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Plans.AsNoTracking().Include(p => p.Given.OrderBy(c => c.Number)).Where(p => p.PatientId == patientId).OrderByDescending(p => p.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<OncMdt>> MdtsAsync(Guid? patientId, CancellationToken ct = default) =>
        await db.Mdts.AsNoTracking().Where(m => patientId == null || m.PatientId == patientId).OrderByDescending(m => m.Date).Take(200).ToListAsync(ct);

    /// <summary>Active plans with the next cycle due (start + interval × cycles recorded).</summary>
    public async Task<IReadOnlyList<(OncPlan Plan, int Next, DateOnly Due)>> DueAsync(CancellationToken ct = default)
    {
        var plans = await db.Plans.AsNoTracking().Include(p => p.Given).Where(p => p.Status == PlanStatus.Active).ToListAsync(ct);
        return [.. plans.Select(p => (p, p.Given.Count + 1, p.StartOn.AddDays(p.IntervalDays * p.Given.Count))).OrderBy(x => x.Item3)];
    }
}

/// <summary>Mental health (0.70.0): episodes, legal status reviews, risk, HoNOS, observation and leave.</summary>
public sealed class MentalHealthService(MhDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    private static readonly string[] Levels = ["Low", "Medium", "High"];
    public static IReadOnlyList<string> RiskLevels => Levels;
    /// <summary>Common legal statuses (NZ Mental Health Act sections first); free text is allowed for other countries.</summary>
    public static readonly IReadOnlyList<string> LegalStatuses = ["Voluntary", "Assessment (s11)", "Assessment (s13)", "Compulsory treatment order – inpatient", "Compulsory treatment order – community", "Other"];

    public async Task<(MhEpisode? Episode, IReadOnlyList<string> Errors)> OpenAsync(EpisodeInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (string.IsNullOrWhiteSpace(r.Team)) e.Add("Give the team.");
        e.AddRange(LegalProblems(r.LegalStatus, r.LegalReviewDue, r.Observation));
        if (await db.Episodes.AnyAsync(x => x.PatientId == r.PatientId && x.Status == MhStatus.Open && x.Team == r.Team.Trim(), ct)) e.Add("This patient already has an open episode with that team.");
        if (e.Count > 0) return (null, e);
        var ep = new MhEpisode
        {
            PatientId = r.PatientId,
            StartedOn = r.StartedOn,
            Team = Txt.Trim(r.Team, 100)!,
            LegalStatus = r.LegalStatus.Trim(),
            LegalReviewDue = r.LegalReviewDue,
            Observation = r.Observation,
            KeyWorker = Txt.Trim(r.KeyWorker, 100),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Episodes.Add(ep);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MhEpisodeOpened", "MhEpisode", ep.Id.ToString(), patientId: r.PatientId.ToString(), reason: ep.LegalStatus, ct: ct);
        return (ep, []);
    }

    private static IEnumerable<string> LegalProblems(string legal, DateOnly? review, ObservationLevel obs)
    {
        if (string.IsNullOrWhiteSpace(legal) || legal.Trim().Length > 100) yield return "Give the legal status (Voluntary, or the section of the act).";
        else if (!legal.Trim().Equals("Voluntary", StringComparison.OrdinalIgnoreCase) && review is null) yield return "Compulsory status needs the date it must be reviewed by.";
        if (!Enum.IsDefined(obs)) yield return "Choose the observation level.";
    }

    public async Task<IReadOnlyList<string>> UpdateAsync(Guid id, EpisodeUpdate r, string user, CancellationToken ct = default)
    {
        var ep = await db.Episodes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ep is null) return ["Episode not found."];
        if (ep.Status != MhStatus.Open) return ["This episode is closed."];
        var e = LegalProblems(r.LegalStatus, r.LegalReviewDue, r.Observation).ToList();
        if (e.Count > 0) return e;
        var was = $"{ep.LegalStatus}/{ep.Observation}";
        ep.LegalStatus = r.LegalStatus.Trim(); ep.LegalReviewDue = r.LegalReviewDue; ep.Observation = r.Observation; ep.KeyWorker = Txt.Trim(r.KeyWorker, 100);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MhEpisodeChanged", "MhEpisode", ep.Id.ToString(), patientId: ep.PatientId.ToString(), reason: $"{was} -> {ep.LegalStatus}/{ep.Observation}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> RiskAsync(Guid id, RiskInput r, string user, CancellationToken ct = default)
    {
        var ep = await db.Episodes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ep is null) return ["Episode not found."];
        if (ep.Status != MhStatus.Open) return ["This episode is closed."];
        if (!Levels.Contains(r.SelfHarm) || !Levels.Contains(r.Others) || !Levels.Contains(r.Vulnerability)) return ["Choose Low, Medium or High for each risk."];
        var today = NzTime.Today(clock);
        if (r.ReviewBy < today || r.ReviewBy > today.AddDays(90)) return ["The review date is within the next 90 days."];
        if (new[] { r.SelfHarm, r.Others, r.Vulnerability }.Contains("High") && string.IsNullOrWhiteSpace(r.Plan)) return ["High risk needs a safety plan."];
        db.Risks.Add(new MhRisk { EpisodeId = id, SelfHarm = r.SelfHarm, Others = r.Others, Vulnerability = r.Vulnerability, Plan = Txt.Trim(r.Plan, 1000), ReviewBy = r.ReviewBy, At = clock.GetUtcNow(), By = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MhRiskAssessed", "MhEpisode", id.ToString(), patientId: ep.PatientId.ToString(), reason: $"self {r.SelfHarm} others {r.Others} vuln {r.Vulnerability}", ct: ct);
        return [];
    }

    public async Task<(int? Total, IReadOnlyList<string> Errors)> HonosAsync(Guid id, HonosInput r, string user, CancellationToken ct = default)
    {
        var ep = await db.Episodes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ep is null) return (null, ["Episode not found."]);
        var total = ClinicalMaths.Honos(r.Items);
        if (total is null) return (null, ["Score all 12 items 0 to 4 (9 if not known)."]);
        if (r.Stage is not ("Admission" or "Review" or "Discharge")) return (null, ["Choose Admission, Review or Discharge."]);
        db.Honos.Add(new MhHonos { EpisodeId = id, Items = string.Join(",", r.Items), Total = total.Value, Stage = r.Stage, At = clock.GetUtcNow(), By = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "HonosScored", "MhEpisode", id.ToString(), patientId: ep.PatientId.ToString(), reason: $"{r.Stage} {total}", ct: ct);
        return (total, []);
    }

    public async Task<IReadOnlyList<string>> LeaveAsync(Guid id, LeaveInput r, string user, CancellationToken ct = default)
    {
        var ep = await db.Episodes.Include(x => x.Leave).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ep is null) return ["Episode not found."];
        if (ep.Status != MhStatus.Open) return ["This episode is closed."];
        if (r.Until <= r.From || r.Until - r.From > TimeSpan.FromDays(28)) return ["Leave ends after it starts, up to 28 days."];
        if (string.IsNullOrWhiteSpace(r.Conditions)) return ["Give the leave conditions."];
        if (ep.Leave.Any(l => l.ReturnedAt is null)) return ["The patient is already on leave."];
        db.Leave.Add(new MhLeave { EpisodeId = id, From = r.From, Until = r.Until, Conditions = Txt.Trim(r.Conditions, 500)!, ApprovedBy = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MhLeaveGranted", "MhEpisode", id.ToString(), patientId: ep.PatientId.ToString(), reason: r.Conditions, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> ReturnAsync(Guid leaveId, string? note, string user, CancellationToken ct = default)
    {
        var l = await db.Leave.SingleOrDefaultAsync(x => x.Id == leaveId, ct);
        if (l is null) return ["Leave not found."];
        if (l.ReturnedAt is not null) return ["Already back from leave."];
        l.ReturnedAt = clock.GetUtcNow(); l.ReturnNote = Txt.Trim(note, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MhLeaveReturned", "MhLeave", l.Id.ToString(), reason: note, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> CloseAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var ep = await db.Episodes.Include(x => x.Leave).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ep is null) return ["Episode not found."];
        if (ep.Status != MhStatus.Open) return ["This episode is already closed."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason for closing."];
        if (ep.Leave.Any(l => l.ReturnedAt is null)) return ["Record the return from leave first."];
        ep.Status = MhStatus.Closed; ep.ClosedAt = clock.GetUtcNow(); ep.CloseReason = Txt.Trim(reason, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MhEpisodeClosed", "MhEpisode", ep.Id.ToString(), patientId: ep.PatientId.ToString(), reason: ep.CloseReason, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<MhEpisode>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Episodes.AsNoTracking().Include(e => e.Risks.OrderByDescending(r => r.At)).Include(e => e.Honos.OrderByDescending(h => h.At)).Include(e => e.Leave.OrderByDescending(l => l.From))
            .Where(e => e.PatientId == patientId).OrderByDescending(e => e.CreatedAt).ToListAsync(ct);

    /// <summary>Open episodes with what is due: legal review, risk review, overdue return from leave.</summary>
    public async Task<IReadOnlyList<(MhEpisode Episode, IReadOnlyList<string> Due)>> CaseloadAsync(CancellationToken ct = default)
    {
        var eps = await db.Episodes.AsNoTracking().Include(e => e.Risks).Include(e => e.Leave).Where(e => e.Status == MhStatus.Open).OrderBy(e => e.Team).ToListAsync(ct);
        var today = NzTime.Today(clock);
        var now = clock.GetUtcNow();
        return [.. eps.Select(ep =>
        {
            var due = new List<string>();
            if (ep.LegalReviewDue is { } lr && lr <= today.AddDays(7)) due.Add(lr < today ? "Legal status review overdue" : "Legal status review due this week");
            var risk = ep.Risks.OrderByDescending(r => r.At).FirstOrDefault();
            if (risk is null) due.Add("No risk assessment");
            else if (risk.ReviewBy < today) due.Add("Risk review overdue");
            if (ep.Leave.Any(l => l.ReturnedAt is null && l.Until < now)) due.Add("Not back from leave on time");
            return (ep, (IReadOnlyList<string>)due);
        })];
    }
}
