namespace BrightPAS.Modules.Medicine;

/// <summary>Scores and sums for 0.71.0 (ADR 0088). Pure code, unit tested. Simplified from published tools: check against local guidance.</summary>
public static class MedicineMaths
{
    // ---- Renal ----
    /// <summary>Urea reduction ratio, percent, 1 decimal.</summary>
    public static decimal Urr(decimal pre, decimal post) => pre <= 0 ? 0 : Math.Round((pre - post) / pre * 100m, 1);

    /// <summary>Single-pool Kt/V, Daugirdas second generation: −ln(R − 0.008t) + (4 − 3.5R) × UF / W. t in hours, UF and W in kg.</summary>
    public static decimal KtV(decimal preUrea, decimal postUrea, int minutes, decimal ufKg, decimal postWeightKg)
    {
        if (preUrea <= 0 || postUrea <= 0 || postWeightKg <= 0) return 0;
        var r = (double)(postUrea / preUrea);
        var t = minutes / 60.0;
        var inner = r - 0.008 * t;
        if (inner <= 0) return 0;
        return Math.Round((decimal)(-Math.Log(inner) + (4 - 3.5 * r) * (double)ufKg / (double)postWeightKg), 2);
    }

    public static IReadOnlyList<string> SessionWarnings(decimal dryWeight, decimal? lastPostWeight, decimal pre, decimal post, decimal? urr, decimal? ktv, int? preSys, int? postSys)
    {
        var w = new List<string>();
        if (lastPostWeight is { } last && last > 0 && (pre - last) / last > 0.04m) w.Add("Weight gain between sessions over 4%");
        if (post - dryWeight > 1m) w.Add("Finished more than 1 kg above dry weight");
        if (dryWeight - post > 1m) w.Add("Finished more than 1 kg below dry weight – review dry weight");
        if (urr is < 65m) w.Add("URR under 65%");
        if (ktv is < 1.2m) w.Add("Kt/V under 1.2");
        if (preSys >= 180) w.Add("High blood pressure before dialysis");
        if (postSys is < 90) w.Add("Low blood pressure after dialysis");
        return w;
    }

    // ---- Blood bank ----
    /// <summary>"O Pos" → ("O", true). Null when not a valid ABO RhD group.</summary>
    public static (string Abo, bool RhD)? ParseGroup(string? group)
    {
        var p = (group ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (p.Length != 2 || p[0] is not ("O" or "A" or "B" or "AB") || p[1] is not ("Pos" or "Neg")) return null;
        return (p[0], p[1] == "Pos");
    }

    public static readonly IReadOnlyList<string> Groups = ["O Neg", "O Pos", "A Neg", "A Pos", "B Neg", "B Pos", "AB Neg", "AB Pos"];

    /// <summary>
    /// ABO/RhD compatibility of a unit for a patient. Red cells: the unit's A/B antigens must be in the patient's group; RhD-positive red cells only
    /// to RhD-positive patients. Plasma and cryo: the reverse (the patient's antigens must be in the unit's group; AB plasma suits all). Platelets:
    /// any ABO, RhD-negative patients get RhD-negative platelets (prefer group-specific).
    /// </summary>
    public static bool Compatible(BloodProduct product, string patientGroup, string unitGroup)
    {
        if (ParseGroup(patientGroup) is not { } p || ParseGroup(unitGroup) is not { } u) return false;
        static bool Has(string abo, char a) => abo.Contains(a, StringComparison.Ordinal);
        bool Within(string antigens, string group) => antigens.Where(c => c is 'A' or 'B').All(c => Has(group, c));
        return product switch
        {
            BloodProduct.RedCells => Within(u.Abo, p.Abo) && (p.RhD || !u.RhD),
            BloodProduct.Plasma or BloodProduct.Cryoprecipitate => Within(p.Abo, u.Abo),
            BloodProduct.Platelets => p.RhD || !u.RhD,
            _ => false,
        };
    }

    /// <summary>Transfusion reaction signs against the before-transfusion observations (SHOT/ANZSBT style).</summary>
    public static IReadOnlyList<string> ReactionSigns(decimal? baseTemp, int? basePulse, int? baseSys, decimal? temp, int? pulse, int? sys, int? resp)
    {
        var w = new List<string>();
        if (temp is { } t && (t >= 39m || (baseTemp is { } bt && t - bt >= 1.5m))) w.Add("Temperature rise – possible reaction: stop and check");
        if (pulse is { } hr && basePulse is { } bp && hr - bp >= 30) w.Add("Pulse up 30 or more");
        if (sys is { } s && ((baseSys is { } bs && bs - s >= 30) || s < 90)) w.Add("Blood pressure fall");
        if (resp >= 30) w.Add("Fast breathing");
        return w;
    }

    // ---- Cardiology ----
    /// <summary>Returned by MedicineMaths.Cha2ds2Vasc, MedicineMaths.HasBled and others.</summary>
    public sealed record ScoreResult(int Score, string Advice);

    /// <summary>CHA₂DS₂-VASc: heart failure, hypertension, age ≥75 (2), diabetes, stroke/TIA (2), vascular disease, age 65–74, female.</summary>
    public static ScoreResult Cha2ds2Vasc(bool chf, bool hypertension, int age, bool diabetes, bool strokeTia, bool vascular, bool female)
    {
        var s = (chf ? 1 : 0) + (hypertension ? 1 : 0) + (age >= 75 ? 2 : age >= 65 ? 1 : 0) + (diabetes ? 1 : 0) + (strokeTia ? 2 : 0) + (vascular ? 1 : 0) + (female ? 1 : 0);
        var risk = s - (female ? 1 : 0);
        return new(s, risk >= 2 ? "Anticoagulation recommended unless contraindicated." : risk == 1 ? "Consider anticoagulation." : "Anticoagulation not usually needed.");
    }

    /// <summary>HAS-BLED: hypertension, abnormal renal, abnormal liver, stroke, bleeding, labile INR, elderly (&gt;65), drugs, alcohol. ≥3 high risk.</summary>
    public static ScoreResult HasBled(bool hypertension, bool renal, bool liver, bool stroke, bool bleeding, bool labileInr, int age, bool drugs, bool alcohol)
    {
        var s = new[] { hypertension, renal, liver, stroke, bleeding, labileInr, age > 65, drugs, alcohol }.Count(x => x);
        return new(s, s >= 3 ? "High bleeding risk: fix what can be fixed and review often (not a reason on its own to withhold anticoagulation)." : "Lower bleeding risk.");
    }

    /// <summary>HEART score for chest pain (each 0–2): history, ECG, age, risk factors, troponin.</summary>
    public static ScoreResult Heart(int history, int ecg, int age, int riskFactors, int troponin)
    {
        int Age(int a) => a >= 65 ? 2 : a >= 45 ? 1 : 0;
        var s = Math.Clamp(history, 0, 2) + Math.Clamp(ecg, 0, 2) + Age(age) + Math.Clamp(riskFactors, 0, 2) + Math.Clamp(troponin, 0, 2);
        return new(s, s >= 7 ? "High risk: early invasive strategy." : s >= 4 ? "Moderate risk: admit for observation and testing." : "Low risk: consider early discharge.");
    }

    public static IReadOnlyList<string> ProcedureWarnings(CardTestKind kind, int? lvef, string? rhythm)
    {
        var w = new List<string>();
        if (lvef is < 35) w.Add("LVEF under 35% – consider heart failure therapy and ICD assessment");
        else if (lvef is < 50) w.Add("Reduced LVEF");
        if (rhythm is not null && rhythm.Contains("fibrillation", StringComparison.OrdinalIgnoreCase)) w.Add("Atrial fibrillation – work out CHA₂DS₂-VASc");
        _ = kind;
        return w;
    }

    // ---- General medicine ----
    /// <summary>Returned by MedicineMaths.Curb65, MedicineMaths.Abcd2 and others.</summary>
    public sealed record MedResult(decimal Value, string Result, string Advice);

    /// <summary>CURB-65 for pneumonia: confusion, urea &gt;7, resp ≥30, SBP &lt;90 or DBP ≤60, age ≥65.</summary>
    public static MedResult Curb65(bool confusion, decimal urea, int resp, int sys, int dia, int age)
    {
        var s = (confusion ? 1 : 0) + (urea > 7m ? 1 : 0) + (resp >= 30 ? 1 : 0) + (sys < 90 || dia <= 60 ? 1 : 0) + (age >= 65 ? 1 : 0);
        return new(s, s >= 3 ? "High severity" : s == 2 ? "Moderate severity" : "Low severity",
            s >= 3 ? "Hospital care; consider intensive care if 4–5." : s == 2 ? "Consider hospital care." : "Consider home treatment.");
    }

    /// <summary>ABCD² after TIA: age ≥60, BP ≥140/90, unilateral weakness (2) or speech only (1), duration ≥60 (2) or 10–59 (1), diabetes.</summary>
    public static MedResult Abcd2(int age, int sys, int dia, bool weakness, bool speechOnly, int minutes, bool diabetes)
    {
        var s = (age >= 60 ? 1 : 0) + (sys >= 140 || dia >= 90 ? 1 : 0) + (weakness ? 2 : speechOnly ? 1 : 0) + (minutes >= 60 ? 2 : minutes >= 10 ? 1 : 0) + (diabetes ? 1 : 0);
        return new(s, s >= 4 ? "Higher risk" : "Lower risk", "Specialist assessment within 24 hours for any suspected TIA (current guidance does not rely on the score alone).");
    }

    /// <summary>Child-Pugh: bilirubin µmol/L, albumin g/L, INR, ascites and encephalopathy (0 none, 1 mild, 2 moderate–severe).</summary>
    public static MedResult ChildPugh(decimal bilirubin, decimal albumin, decimal inr, int ascites, int encephalopathy)
    {
        var s = (bilirubin < 34 ? 1 : bilirubin <= 50 ? 2 : 3) + (albumin > 35 ? 1 : albumin >= 28 ? 2 : 3) + (inr < 1.7m ? 1 : inr <= 2.3m ? 2 : 3)
            + 1 + Math.Clamp(ascites, 0, 2) + 1 + Math.Clamp(encephalopathy, 0, 2);
        var c = s <= 6 ? "A" : s <= 9 ? "B" : "C";
        return new(s, $"Class {c}", c == "A" ? "Well-compensated liver disease." : c == "B" ? "Significant functional compromise." : "Decompensated liver disease.");
    }

    /// <summary>eGFR by CKD-EPI 2021 (no race term), creatinine µmol/L.</summary>
    public static MedResult Egfr(decimal creatinine, int age, bool female)
    {
        var scr = (double)creatinine / 88.4;
        var k = female ? 0.7 : 0.9;
        var a = female ? -0.241 : -0.302;
        var v = 142 * Math.Pow(Math.Min(scr / k, 1), a) * Math.Pow(Math.Max(scr / k, 1), -1.200) * Math.Pow(0.9938, age) * (female ? 1.012 : 1);
        var g = (int)Math.Round(v);
        var stage = g >= 90 ? "G1" : g >= 60 ? "G2" : g >= 45 ? "G3a" : g >= 30 ? "G3b" : g >= 15 ? "G4" : "G5";
        return new(g, $"{g} mL/min/1.73m² ({stage})", g < 30 ? "Check medicine doses; refer to renal." : g < 60 ? "Check medicine doses; monitor kidney function." : "Normal or mildly reduced.");
    }

    /// <summary>Wells score for pulmonary embolism (two-level).</summary>
    public static MedResult WellsPe(bool dvtSigns, bool peMostLikely, bool hr100, bool immobileOrSurgery, bool previous, bool haemoptysis, bool cancer)
    {
        var s = (dvtSigns ? 3m : 0) + (peMostLikely ? 3m : 0) + (hr100 ? 1.5m : 0) + (immobileOrSurgery ? 1.5m : 0) + (previous ? 1.5m : 0) + (haemoptysis ? 1m : 0) + (cancer ? 1m : 0);
        return new(s, s > 4 ? "PE likely" : "PE unlikely", s > 4 ? "CT pulmonary angiogram (start anticoagulation if delayed)." : "D-dimer; scan if raised.");
    }
}
