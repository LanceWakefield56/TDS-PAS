using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Medicine;

/// <summary>Request body for POST /api/renal/patients.</summary>
public sealed record RenalInput(Guid PatientId, DialysisModality Modality, string Access, decimal DryWeightKg, string Days, string? Shift, string? Chair, string? Notes, RenalStatus Status);
/// <summary>Request body for POST /api/renal/patients/{id:guid}/sessions.</summary>
public sealed record SessionInput(DateOnly Date, string? Chair, decimal PreWeightKg, decimal PostWeightKg, int Minutes, int? PreSystolic, int? PostSystolic, decimal? PreUrea, decimal? PostUrea, string? Complications);
/// <summary>Request body for POST /api/bloodbank/groups.</summary>
public sealed record GroupInput(Guid PatientId, string BloodGroup, bool AntibodiesFound, string? Antibodies, DateTimeOffset SampleAt, string? SpecialRequirements);
/// <summary>Request body for POST /api/bloodbank/units.</summary>
public sealed record UnitInput(string UnitNumber, BloodProduct Product, string BloodGroup, DateOnly Expires);
/// <summary>Request body for POST /api/bloodbank/issue.</summary>
public sealed record IssueInput(Guid PatientId, Guid UnitId, string Indication);
/// <summary>Request body for POST /api/bloodbank/transfusions/{id:guid}/start.</summary>
public sealed record CheckInput(string SecondChecker, string PatientNumberRead, string UnitNumberRead);
/// <summary>Request body for POST /api/bloodbank/transfusions/{id:guid}/observations.</summary>
public sealed record ObsInput(string Stage, decimal? Temperature, int? Pulse, int? Systolic, int? RespRate);
/// <summary>Request body for POST /api/bloodbank/transfusions/{id:guid}/finish.</summary>
public sealed record FinishInput(bool Completed, int? VolumeMl, string? Reaction, string? Note);
/// <summary>Request body for POST /api/cardiology/procedures.</summary>
public sealed record ProcedureInput(Guid PatientId, CardTestKind Kind, DateOnly Date, string? Rhythm, int? Lvef, string Findings, string? Operator);
/// <summary>Request body for POST /api/cardiology/devices.</summary>
public sealed record DeviceInput(Guid? Id, Guid PatientId, string Kind, string Maker, string Model, string Serial, DateOnly Implanted, bool MriConditional, int CheckMonths, DateOnly? LastCheck, bool IsActive, string? Note);
/// <summary>Request body for POST /api/cardiology/scores and POST /api/medscores/scores.</summary>
public sealed record ScoreInput(Guid PatientId, string Kind, Dictionary<string, string> Answers);

/// <summary>Helpers that read the answers of a clinical form: text, yes/no and numbers.</summary>
internal static class T
{
    public static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
    public static bool Flag(Dictionary<string, string> a, string k) => a.TryGetValue(k, out var v) && v == "true";
    public static decimal? Num(Dictionary<string, string> a, string k) =>
        a.TryGetValue(k, out var v) && decimal.TryParse(v, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
}

/// <summary>Renal dialysis (0.71.0): dialysis patients, schedules and sessions with URR, Kt/V and warnings.</summary>
public sealed class RenalService(RenDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public async Task<(RenPatient? Patient, IReadOnlyList<string> Errors)> SaveAsync(RenalInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (!Enum.IsDefined(r.Modality)) e.Add("Choose the dialysis type.");
        if (string.IsNullOrWhiteSpace(r.Access)) e.Add("Give the dialysis access (e.g. left arm fistula).");
        if (r.DryWeightKg is < 20 or > 300) e.Add("Dry weight is 20 to 300 kg.");
        var days = (r.Days ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (days.Any(d => !Weekdays.Contains(d))) e.Add("Days are Mon, Tue, Wed, Thu, Fri, Sat or Sun, separated by commas.");
        if (r.Modality != DialysisModality.Peritoneal && days.Length == 0) e.Add("Give the dialysis days.");
        if (e.Count > 0) return (null, e);
        var p = await db.Patients.SingleOrDefaultAsync(x => x.PatientId == r.PatientId, ct);
        if (p is null) db.Patients.Add(p = new RenPatient { PatientId = r.PatientId });
        p.Modality = r.Modality; p.Access = T.Trim(r.Access, 100)!; p.DryWeightKg = r.DryWeightKg; p.Days = string.Join(",", Weekdays.Where(days.Contains));
        p.Shift = T.Trim(r.Shift, 20); p.Chair = T.Trim(r.Chair, 20); p.Notes = T.Trim(r.Notes, 1000); p.Status = Enum.IsDefined(r.Status) ? r.Status : RenalStatus.Active;
        p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RenalPatientSaved", "RenPatient", p.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (p, []);
    }

    /// <summary>Records a dialysis session and works out how well it cleaned the blood, with warnings.</summary>
    public async Task<(RenSession? Session, IReadOnlyList<string> Errors)> SessionAsync(Guid renalId, SessionInput r, string user, CancellationToken ct = default)
    {
        var p = await db.Patients.SingleOrDefaultAsync(x => x.Id == renalId, ct);
        if (p is null) return (null, ["Dialysis patient not found."]);
        var e = new List<string>();
        if (p.Status != RenalStatus.Active) e.Add("This patient is not on dialysis now.");
        if (r.Date > NzTime.Today(clock)) e.Add("The session date can't be in the future.");
        if (r.PreWeightKg is < 20 or > 300 || r.PostWeightKg is < 20 or > 300) e.Add("Check the weights (kg).");
        if (r.Minutes is < 30 or > 600) e.Add("Session length is 30 to 600 minutes.");
        if (r.PreUrea is not null != r.PostUrea is not null) e.Add("Give both urea results, or neither.");
        if (r.PreUrea is <= 0 || r.PostUrea is <= 0 || r.PostUrea >= r.PreUrea) e.Add("Post-dialysis urea must be lower than pre-dialysis urea.");
        if (await db.Sessions.AnyAsync(s => s.RenalPatientId == renalId && s.Date == r.Date, ct)) e.Add("A session is already recorded for that day.");
        if (e.Count > 0) return (null, e);
        var last = await db.Sessions.AsNoTracking().Where(s => s.RenalPatientId == renalId && s.Date < r.Date).OrderByDescending(s => s.Date).Select(s => (decimal?)s.PostWeightKg).FirstOrDefaultAsync(ct);
        decimal? urr = r.PreUrea is { } pre && r.PostUrea is { } post ? MedicineMaths.Urr(pre, post) : null;
        decimal? ktv = r.PreUrea is { } pre2 && r.PostUrea is { } post2 ? MedicineMaths.KtV(pre2, post2, r.Minutes, r.PreWeightKg - r.PostWeightKg, r.PostWeightKg) : null;
        var warn = MedicineMaths.SessionWarnings(p.DryWeightKg, last, r.PreWeightKg, r.PostWeightKg, urr, ktv, r.PreSystolic, r.PostSystolic);
        var s = new RenSession
        {
            RenalPatientId = renalId,
            Date = r.Date,
            Chair = T.Trim(r.Chair, 20) ?? p.Chair,
            PreWeightKg = r.PreWeightKg,
            PostWeightKg = r.PostWeightKg,
            Minutes = r.Minutes,
            PreSystolic = r.PreSystolic,
            PostSystolic = r.PostSystolic,
            PreUrea = r.PreUrea,
            PostUrea = r.PostUrea,
            Urr = urr,
            KtV = ktv,
            Complications = T.Trim(r.Complications, 500),
            Warnings = warn.Count == 0 ? null : string.Join("; ", warn),
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Sessions.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "DialysisSession", "RenSession", s.Id.ToString(), patientId: p.PatientId.ToString(), ct: ct);
        return (s, []);
    }

    /// <summary>Active patients due on this weekday, with today's session if recorded.</summary>
    public async Task<IReadOnlyList<(RenPatient Patient, RenSession? Session)>> DayAsync(DateOnly day, CancellationToken ct = default)
    {
        var wd = Weekdays[((int)day.DayOfWeek + 6) % 7];
        var list = await db.Patients.AsNoTracking().Include(p => p.Sessions.Where(s => s.Date == day)).Where(p => p.Status == RenalStatus.Active).ToListAsync(ct);
        return [.. list.Where(p => p.Days.Split(',').Contains(wd) || p.Sessions.Count > 0).OrderBy(p => p.Shift).ThenBy(p => p.Chair).Select(p => (p, p.Sessions.FirstOrDefault()))];
    }

    public async Task<IReadOnlyList<RenPatient>> AllAsync(CancellationToken ct = default) =>
        await db.Patients.AsNoTracking().OrderBy(p => p.Status).ThenBy(p => p.Chair).ToListAsync(ct);

    public async Task<RenPatient?> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Patients.AsNoTracking().Include(p => p.Sessions.OrderByDescending(s => s.Date).Take(30)).SingleOrDefaultAsync(p => p.PatientId == patientId, ct);
}

/// <summary>Blood bank and transfusion (0.71.0): group and screen, stock, compatible issue, bedside check, observations, reactions.</summary>
public sealed class BloodBankService(BbDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<(BbGroup? Group, IReadOnlyList<string> Errors)> GroupAsync(GroupInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (MedicineMaths.ParseGroup(r.BloodGroup) is null) e.Add("Blood group is one of O, A, B or AB with Pos or Neg (e.g. O Neg).");
        if (r.SampleAt > clock.GetUtcNow().AddMinutes(5)) e.Add("The sample time can't be in the future.");
        if (r.AntibodiesFound && string.IsNullOrWhiteSpace(r.Antibodies)) e.Add("Name the antibodies found.");
        if (e.Count > 0) return (null, e);
        var g = new BbGroup
        {
            PatientId = r.PatientId,
            BloodGroup = r.BloodGroup.Trim(),
            AntibodiesFound = r.AntibodiesFound,
            Antibodies = T.Trim(r.Antibodies, 200),
            SampleAt = r.SampleAt,
            ValidUntil = r.SampleAt.AddHours(72),
            SpecialRequirements = T.Trim(r.SpecialRequirements, 200),
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Groups.Add(g);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "GroupAndScreen", "BbGroup", g.Id.ToString(), patientId: r.PatientId.ToString(), reason: g.BloodGroup, ct: ct);
        return (g, []);
    }

    /// <summary>The latest group; a different historic group is a wrong-blood-in-tube warning.</summary>
    public async Task<(BbGroup? Current, string? Warning)> CurrentGroupAsync(Guid patientId, CancellationToken ct = default)
    {
        var all = await db.Groups.AsNoTracking().Where(g => g.PatientId == patientId).OrderByDescending(g => g.SampleAt).ToListAsync(ct);
        var cur = all.FirstOrDefault();
        var clash = cur is not null && all.Any(g => g.BloodGroup != cur.BloodGroup);
        return (cur, clash ? "Blood group differs from an earlier sample – take a new sample before issuing." : null);
    }

    public async Task<(BbUnit? Unit, IReadOnlyList<string> Errors)> ReceiveAsync(UnitInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var number = (r.UnitNumber ?? "").Trim().ToUpperInvariant();
        if (number.Length is < 5 or > 30) e.Add("Give the unit number from the label.");
        if (!Enum.IsDefined(r.Product)) e.Add("Choose the product.");
        if (MedicineMaths.ParseGroup(r.BloodGroup) is null) e.Add("Blood group is one of O, A, B or AB with Pos or Neg (e.g. O Neg).");
        if (r.Expires < NzTime.Today(clock)) e.Add("This unit has expired.");
        if (await db.Units.AnyAsync(u => u.UnitNumber == number, ct)) e.Add("This unit number is already in stock records.");
        if (e.Count > 0) return (null, e);
        var u = new BbUnit { UnitNumber = number, Product = r.Product, BloodGroup = r.BloodGroup.Trim(), Expires = r.Expires, ReceivedAt = clock.GetUtcNow(), ReceivedBy = user };
        db.Units.Add(u);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BloodUnitReceived", "BbUnit", u.Id.ToString(), reason: $"{u.UnitNumber} {u.Product} {u.BloodGroup}", ct: ct);
        return (u, []);
    }

    public async Task<IReadOnlyList<BbUnit>> StockAsync(CancellationToken ct = default) =>
        await db.Units.AsNoTracking().Where(u => u.Status == UnitStatus.Available || u.Status == UnitStatus.Reserved).OrderBy(u => u.Product).ThenBy(u => u.Expires).ToListAsync(ct);

    /// <summary>Available units compatible with the patient's current, valid group.</summary>
    public async Task<(IReadOnlyList<BbUnit> Units, string? Problem)> CompatibleAsync(Guid patientId, BloodProduct product, CancellationToken ct = default)
    {
        var (g, warn) = await CurrentGroupAsync(patientId, ct);
        if (g is null) return ([], "No group and screen for this patient.");
        if (warn is not null) return ([], warn);
        if (product == BloodProduct.RedCells && g.ValidUntil < clock.GetUtcNow()) return ([], "The group and screen sample has expired (72 hours) – take a new sample.");
        var today = NzTime.Today(clock);
        var units = await db.Units.AsNoTracking().Where(u => u.Status == UnitStatus.Available && u.Product == product && u.Expires >= today).OrderBy(u => u.Expires).ToListAsync(ct);
        return ([.. units.Where(u => MedicineMaths.Compatible(product, g.BloodGroup, u.BloodGroup))], null);
    }

    public async Task<(BbTransfusion? Transfusion, IReadOnlyList<string> Errors)> IssueAsync(IssueInput r, string user, CancellationToken ct = default)
    {
        var u = await db.Units.SingleOrDefaultAsync(x => x.Id == r.UnitId, ct);
        if (u is null) return (null, ["Unit not found."]);
        if (string.IsNullOrWhiteSpace(r.Indication)) return (null, ["Give the reason for the transfusion."]);
        if (u.Status != UnitStatus.Available) return (null, ["This unit is not available."]);
        var (ok, problem) = await CompatibleAsync(r.PatientId, u.Product, ct);
        if (problem is not null) return (null, [problem]);
        if (!ok.Any(x => x.Id == u.Id)) return (null, ["This unit is not compatible with the patient's blood group."]);
        u.Status = UnitStatus.Issued; u.PatientId = r.PatientId;
        var t = new BbTransfusion { PatientId = r.PatientId, UnitId = u.Id, UnitNumber = u.UnitNumber, Product = u.Product, Indication = T.Trim(r.Indication, 300)!, IssuedAt = clock.GetUtcNow(), IssuedBy = user };
        db.Transfusions.Add(t);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BloodIssued", "BbTransfusion", t.Id.ToString(), patientId: r.PatientId.ToString(), reason: u.UnitNumber, ct: ct);
        return (t, []);
    }

    /// <summary>Bedside check by two different people: the patient's NHI/MRN and the unit number are read from the wristband and the bag.</summary>
    public async Task<IReadOnlyList<string>> StartAsync(Guid id, CheckInput r, string user, CancellationToken ct = default)
    {
        var t = await db.Transfusions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return ["Transfusion not found."];
        if (t.Status != TransfusionStatus.Issued) return ["This transfusion has already started or ended."];
        if (string.IsNullOrWhiteSpace(r.SecondChecker) || string.Equals(r.SecondChecker.Trim(), user, StringComparison.OrdinalIgnoreCase)) return ["A second person must do the bedside check."];
        var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == t.PatientId, ct);
        var read = (r.PatientNumberRead ?? "").Trim();
        if (read.Length == 0 || (!string.Equals(read, p.Nhi, StringComparison.OrdinalIgnoreCase) && !string.Equals(read, p.Mrn, StringComparison.OrdinalIgnoreCase))) return ["The patient number read does not match this patient – stop and check."];
        if (!string.Equals((r.UnitNumberRead ?? "").Trim(), t.UnitNumber, StringComparison.OrdinalIgnoreCase)) return ["The unit number read does not match the issued unit – stop and check."];
        t.Status = TransfusionStatus.Started; t.StartedAt = clock.GetUtcNow(); t.CheckedBy = user; t.SecondCheckBy = T.Trim(r.SecondChecker, 100);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "TransfusionStarted", "BbTransfusion", t.Id.ToString(), patientId: t.PatientId.ToString(), reason: $"checked with {t.SecondCheckBy}", ct: ct);
        return [];
    }

    public async Task<(BbObservation? Obs, IReadOnlyList<string> Errors)> ObserveAsync(Guid id, ObsInput r, string user, CancellationToken ct = default)
    {
        var t = await db.Transfusions.Include(x => x.Observations).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return (null, ["Transfusion not found."]);
        if (r.Stage is not ("Before" or "15 minutes" or "Hourly" or "End")) return (null, ["Stage is Before, 15 minutes, Hourly or End."]);
        if (t.Status is not (TransfusionStatus.Issued or TransfusionStatus.Started)) return (null, ["This transfusion has ended."]);
        if (r.Temperature is < 30 or > 43 || r.Pulse is < 20 or > 250 || r.Systolic is < 40 or > 260 || r.RespRate is < 4 or > 70) return (null, ["Check the observations."]);
        var base0 = t.Observations.Where(o => o.Stage == "Before").OrderBy(o => o.At).FirstOrDefault();
        var warn = r.Stage == "Before" ? [] : MedicineMaths.ReactionSigns(base0?.Temperature, base0?.Pulse, base0?.Systolic, r.Temperature, r.Pulse, r.Systolic, r.RespRate);
        var o = new BbObservation { TransfusionId = id, At = clock.GetUtcNow(), Stage = r.Stage, Temperature = r.Temperature, Pulse = r.Pulse, Systolic = r.Systolic, RespRate = r.RespRate, Warnings = warn.Count == 0 ? null : string.Join("; ", warn), By = user };
        db.Observations.Add(o);
        await db.SaveChangesAsync(ct);
        return (o, []);
    }

    public async Task<IReadOnlyList<string>> FinishAsync(Guid id, FinishInput r, string user, CancellationToken ct = default)
    {
        var t = await db.Transfusions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return ["Transfusion not found."];
        var u = await db.Units.SingleAsync(x => x.Id == t.UnitId, ct);
        if (t.Status == TransfusionStatus.Issued && !r.Completed)
        {
            t.Status = TransfusionStatus.Returned; u.Status = UnitStatus.Returned; u.PatientId = null; t.EndedAt = clock.GetUtcNow(); t.Note = T.Trim(r.Note, 500);
        }
        else
        {
            if (t.Status != TransfusionStatus.Started) return ["The transfusion has not started."];
            if (!r.Completed && string.IsNullOrWhiteSpace(r.Reaction) && string.IsNullOrWhiteSpace(r.Note)) return ["Say why the transfusion was stopped."];
            if (r.VolumeMl is < 0 or > 1000) return ["Volume given is 0 to 1000 mL."];
            t.Status = r.Completed ? TransfusionStatus.Completed : TransfusionStatus.Stopped; t.EndedAt = clock.GetUtcNow(); t.VolumeMl = r.VolumeMl;
            t.Reaction = T.Trim(r.Reaction, 500); t.Note = T.Trim(r.Note, 500); u.Status = UnitStatus.Transfused;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "TransfusionEnded", "BbTransfusion", t.Id.ToString(), patientId: t.PatientId.ToString(), reason: t.Status + (t.Reaction is null ? "" : " reaction: " + t.Reaction), ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> DiscardAsync(Guid unitId, string reason, string user, CancellationToken ct = default)
    {
        var u = await db.Units.SingleOrDefaultAsync(x => x.Id == unitId, ct);
        if (u is null) return ["Unit not found."];
        if (u.Status is not (UnitStatus.Available or UnitStatus.Returned or UnitStatus.Reserved)) return ["Only units in stock can be discarded."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason (expired, damaged, not returned in time)."];
        u.Status = UnitStatus.Discarded; u.Note = T.Trim(reason, 300);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BloodUnitDiscarded", "BbUnit", u.Id.ToString(), reason: $"{u.UnitNumber}: {u.Note}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<BbTransfusion>> ActiveAsync(CancellationToken ct = default) =>
        await db.Transfusions.AsNoTracking().Include(t => t.Observations.OrderBy(o => o.At)).Where(t => t.Status == TransfusionStatus.Issued || t.Status == TransfusionStatus.Started).OrderBy(t => t.IssuedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<BbTransfusion>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Transfusions.AsNoTracking().Include(t => t.Observations.OrderBy(o => o.At)).Where(t => t.PatientId == patientId).OrderByDescending(t => t.IssuedAt).ToListAsync(ct);
}

/// <summary>Cardiology (0.71.0): tests and procedures, implanted devices with checks due, and stroke/bleeding/chest pain scores.</summary>
public sealed class CardiologyService(CardDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] ScoreKinds = ["Cha2ds2Vasc", "HasBled", "Heart"];

    public async Task<(CardProcedure? Procedure, IReadOnlyList<string> Errors)> ProcedureAsync(ProcedureInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (!Enum.IsDefined(r.Kind)) e.Add("Choose the test or procedure.");
        if (r.Date > NzTime.Today(clock)) e.Add("The date can't be in the future.");
        if (r.Lvef is < 5 or > 85) e.Add("LVEF is 5 to 85%.");
        if (string.IsNullOrWhiteSpace(r.Findings)) e.Add("Give the findings.");
        if (e.Count > 0) return (null, e);
        var w = MedicineMaths.ProcedureWarnings(r.Kind, r.Lvef, r.Rhythm);
        var p = new CardProcedure
        {
            PatientId = r.PatientId,
            Kind = r.Kind,
            Date = r.Date,
            Rhythm = T.Trim(r.Rhythm, 60),
            Lvef = r.Lvef,
            Findings = T.Trim(r.Findings, 2000)!,
            Operator = T.Trim(r.Operator, 100),
            Warnings = w.Count == 0 ? null : string.Join("; ", w),
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Procedures.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "CardiacProcedure", "CardProcedure", p.Id.ToString(), patientId: r.PatientId.ToString(), reason: r.Kind.ToString(), ct: ct);
        return (p, []);
    }

    public async Task<(CardDevice? Device, IReadOnlyList<string> Errors)> DeviceAsync(DeviceInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (string.IsNullOrWhiteSpace(r.Kind) || string.IsNullOrWhiteSpace(r.Maker) || string.IsNullOrWhiteSpace(r.Model) || string.IsNullOrWhiteSpace(r.Serial)) e.Add("Give the device type, maker, model and serial number.");
        if (r.CheckMonths is < 1 or > 36) e.Add("Checks are every 1 to 36 months.");
        if (r.Implanted > NzTime.Today(clock)) e.Add("The implant date can't be in the future.");
        CardDevice? d = null;
        if (r.Id is { } id && (d = await db.Devices.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) e.Add("Device not found.");
        if (e.Count > 0) return (null, e);
        if (d is null) db.Devices.Add(d = new CardDevice());
        d.PatientId = r.PatientId; d.Kind = T.Trim(r.Kind, 30)!; d.Maker = T.Trim(r.Maker, 60)!; d.Model = T.Trim(r.Model, 60)!; d.Serial = T.Trim(r.Serial, 40)!;
        d.Implanted = r.Implanted; d.MriConditional = r.MriConditional; d.CheckMonths = r.CheckMonths; d.LastCheck = r.LastCheck; d.IsActive = r.IsActive; d.Note = T.Trim(r.Note, 500);
        d.NextCheck = (r.LastCheck ?? r.Implanted).AddMonths(r.CheckMonths); d.UpdatedAt = clock.GetUtcNow(); d.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "CardiacDeviceSaved", "CardDevice", d.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (d, []);
    }

    public async Task<IReadOnlyList<string>> CheckedAsync(Guid id, DateOnly on, string user, CancellationToken ct = default)
    {
        var d = await db.Devices.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return ["Device not found."];
        if (on > NzTime.Today(clock)) return ["The check date can't be in the future."];
        d.LastCheck = on; d.NextCheck = on.AddMonths(d.CheckMonths); d.UpdatedAt = clock.GetUtcNow(); d.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<CardDevice>> DevicesDueAsync(int days, CancellationToken ct = default)
    {
        var until = NzTime.Today(clock).AddDays(days);
        return await db.Devices.AsNoTracking().Where(d => d.IsActive && d.NextCheck <= until).OrderBy(d => d.NextCheck).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CardProcedure>> RecentAsync(int days, CancellationToken ct = default)
    {
        var since = NzTime.Today(clock).AddDays(-days);
        return await db.Procedures.AsNoTracking().Where(p => p.Date >= since).OrderByDescending(p => p.Date).ThenByDescending(p => p.At).Take(200).ToListAsync(ct);
    }

    public async Task<(CardScore? Score, IReadOnlyList<string> Errors)> ScoreAsync(ScoreInput r, string user, CancellationToken ct = default)
    {
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null) return (null, ["Patient not found."]);
        var a = r.Answers ?? [];
        var age = NzTime.Age(p.DateOfBirth, NzTime.Today(clock));
        MedicineMaths.ScoreResult? s = r.Kind switch
        {
            "Cha2ds2Vasc" => MedicineMaths.Cha2ds2Vasc(T.Flag(a, "chf"), T.Flag(a, "hypertension"), age, T.Flag(a, "diabetes"), T.Flag(a, "stroke"), T.Flag(a, "vascular"), p.Sex == BirthSex.Female),
            "HasBled" => MedicineMaths.HasBled(T.Flag(a, "hypertension"), T.Flag(a, "renal"), T.Flag(a, "liver"), T.Flag(a, "stroke"), T.Flag(a, "bleeding"), T.Flag(a, "labileInr"), age, T.Flag(a, "drugs"), T.Flag(a, "alcohol")),
            "Heart" => MedicineMaths.Heart((int)(T.Num(a, "history") ?? 0), (int)(T.Num(a, "ecg") ?? 0), age, (int)(T.Num(a, "riskFactors") ?? 0), (int)(T.Num(a, "troponin") ?? 0)),
            _ => null,
        };
        if (s is null) return (null, ["Choose CHA₂DS₂-VASc, HAS-BLED or HEART."]);
        var row = new CardScore { PatientId = r.PatientId, Kind = r.Kind, Answers = JsonSerializer.Serialize(a, JsonSerializerOptions.Web), Score = s.Score, Advice = s.Advice, At = clock.GetUtcNow(), By = user };
        db.Scores.Add(row);
        await db.SaveChangesAsync(ct);
        return (row, []);
    }

    public async Task<(IReadOnlyList<CardProcedure> Procedures, IReadOnlyList<CardDevice> Devices, IReadOnlyList<CardScore> Scores)> ForPatientAsync(Guid patientId, CancellationToken ct = default) => (
        await db.Procedures.AsNoTracking().Where(p => p.PatientId == patientId).OrderByDescending(p => p.Date).ToListAsync(ct),
        await db.Devices.AsNoTracking().Where(d => d.PatientId == patientId).OrderByDescending(d => d.Implanted).ToListAsync(ct),
        await db.Scores.AsNoTracking().Where(s => s.PatientId == patientId).OrderByDescending(s => s.At).Take(50).ToListAsync(ct));
}

/// <summary>General medicine scores (0.71.0): CURB-65, ABCD², Child-Pugh, eGFR, Wells PE, kept in the patient's record.</summary>
public sealed class MedicineScoreService(MedDbContext db, PatientsDbContext patients, TimeProvider clock)
{
    public static readonly string[] Kinds = ["Curb65", "Abcd2", "ChildPugh", "Egfr", "WellsPe"];

    /// <summary>Works out a clinical score and stores the answers with it, so it can be checked later.</summary>
    public async Task<(MedScore? Score, IReadOnlyList<string> Errors)> ScoreAsync(ScoreInput r, string user, CancellationToken ct = default)
    {
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null) return (null, ["Patient not found."]);
        var a = r.Answers ?? [];
        var age = NzTime.Age(p.DateOfBirth, NzTime.Today(clock));
        decimal N(string k) => T.Num(a, k) ?? 0;
        var missing = (string[] keys) => keys.Where(k => T.Num(a, k) is null).ToList();
        IReadOnlyList<string> need = r.Kind switch
        {
            "Curb65" => missing(["urea", "resp", "systolic", "diastolic"]),
            "Abcd2" => missing(["systolic", "diastolic", "minutes"]),
            "ChildPugh" => missing(["bilirubin", "albumin", "inr"]),
            "Egfr" => missing(["creatinine"]),
            _ => [],
        };
        if (need.Count > 0) return (null, [$"Give: {string.Join(", ", need)}."]);
        if (r.Kind == "Egfr" && N("creatinine") is < 10 or > 3000) return (null, ["Creatinine is 10 to 3000 µmol/L."]);
        MedicineMaths.MedResult? s = r.Kind switch
        {
            "Curb65" => MedicineMaths.Curb65(T.Flag(a, "confusion"), N("urea"), (int)N("resp"), (int)N("systolic"), (int)N("diastolic"), age),
            "Abcd2" => MedicineMaths.Abcd2(age, (int)N("systolic"), (int)N("diastolic"), T.Flag(a, "weakness"), T.Flag(a, "speechOnly"), (int)N("minutes"), T.Flag(a, "diabetes")),
            "ChildPugh" => MedicineMaths.ChildPugh(N("bilirubin"), N("albumin"), N("inr"), (int)N("ascites"), (int)N("encephalopathy")),
            "Egfr" => MedicineMaths.Egfr(N("creatinine"), age, p.Sex == BirthSex.Female),
            "WellsPe" => MedicineMaths.WellsPe(T.Flag(a, "dvtSigns"), T.Flag(a, "peMostLikely"), T.Flag(a, "hr100"), T.Flag(a, "immobile"), T.Flag(a, "previous"), T.Flag(a, "haemoptysis"), T.Flag(a, "cancer")),
            _ => null,
        };
        if (s is null) return (null, ["Choose a score."]);
        var row = new MedScore { PatientId = r.PatientId, Kind = r.Kind, Answers = JsonSerializer.Serialize(a, JsonSerializerOptions.Web), Value = s.Value, Result = s.Result, Advice = s.Advice, At = clock.GetUtcNow(), By = user };
        db.Scores.Add(row);
        await db.SaveChangesAsync(ct);
        return (row, []);
    }

    public async Task<IReadOnlyList<MedScore>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Scores.AsNoTracking().Where(s => s.PatientId == patientId).OrderByDescending(s => s.At).Take(100).ToListAsync(ct);
}
