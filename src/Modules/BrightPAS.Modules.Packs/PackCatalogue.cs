using System.Globalization;
using System.Text.Json.Serialization;

namespace BrightPAS.Modules.Packs;

/// <summary>A field on a pack form. Type is number, select, check or text. Options are [value, label] pairs.</summary>
public sealed record PackField(string Key, string Label, string Type, IReadOnlyList<string[]>? Options = null, decimal? Min = null, decimal? Max = null, bool Required = true);

/// <summary>What a form works out: an optional score, a one-line result, warning signs and (rarely) errors in the answers.</summary>
public sealed record PackOutcome(decimal? Score, string Result, IReadOnlyList<string> Warnings, IReadOnlyList<string>? Errors = null);

/// <summary>What a form knows about the patient.</summary>
public sealed record PackPatient(int AgeYears, int AgeMonths);

/// <summary>Input to PackCatalogue.Check.</summary>
public sealed record PackForm(string Code, string Name, string Help, IReadOnlyList<PackField> Fields, [property: JsonIgnore] Func<Answers, PackPatient, PackOutcome> Work);

/// <summary>Returned by PackCatalogue.Find.</summary>
public sealed record PackDef(string Code, string Name, string Specialty, IReadOnlyList<PackForm> Forms);

/// <summary>Read helpers over the answers (already checked against the fields).</summary>
public sealed class Answers(IReadOnlyDictionary<string, string> a)
{
    public decimal N(string k) => decimal.Parse(a[k], NumberStyles.Number, CultureInfo.InvariantCulture);
    public decimal? Opt(string k) => a.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v) ? decimal.Parse(v, NumberStyles.Number, CultureInfo.InvariantCulture) : null;
    public int I(string k) => (int)N(k);
    public string S(string k) => a.TryGetValue(k, out var v) ? v.Trim() : "";
    public bool Flag(string k) => a.TryGetValue(k, out var v) && v == "true";
    public int Sum(IEnumerable<string> keys) => keys.Sum(I);
}

/// <summary>The packs and their forms (0.72.0). Scores follow the published methods; questionnaire wording may need the authors' licence.</summary>
public static class PackCatalogue
{
    private static string[] O(string v, string l) => [v, l];
    private static PackField Num(string k, string label, decimal min, decimal max, bool required = true) => new(k, label, "number", null, min, max, required);
    private static PackField Pick(string k, string label, params string[][] options) => new(k, label, "select", options);
    private static PackField Scale(string k, string label, int max, string low, string high) =>
        new(k, label, "select", Enumerable.Range(0, max + 1).Select(i => O(i.ToString(CultureInfo.InvariantCulture), i == 0 ? $"0 – {low}" : i == max ? $"{max} – {high}" : i.ToString(CultureInfo.InvariantCulture))).ToList());
    private static PackField Text(string k, string label, bool required = false) => new(k, label, "text", Required: required);
    private static PackField Check(string k, string label) => new(k, label, "check", Required: false);
    private static string F(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    // ---------- Gynaecology ----------
    private static PackOutcome PregnancyCheck(Answers a, PackPatient p)
    {
        var test = a.S("test");
        if (test == "NotNeeded" && a.S("reason").Length == 0) return new(null, "", [], ["Say why a pregnancy test isn't needed."]);
        var w = test == "Positive" ? new[] { "Positive pregnancy test – tell the surgeon and anaesthetist before theatre." } : [];
        return new(null, test switch { "Positive" => "Pregnancy test positive", "Negative" => "Pregnancy test negative", _ => $"Test not needed: {a.S("reason")}" }, w);
    }

    private static PackOutcome Prolapse(Answers a, PackPatient p)
    {
        var s = a.I("stage");
        return new(s, $"POP-Q stage {s}", s >= 3 ? ["Stage 3 or 4 prolapse – check for urinary retention."] : []);
    }

    // ---------- General surgery ----------
    private static readonly string[][] ClavienGrades =
    [
        O("I", "I – any deviation without drugs or intervention"), O("II", "II – needed drugs, blood or feeding"),
        O("IIIa", "IIIa – intervention without general anaesthetic"), O("IIIb", "IIIb – intervention under general anaesthetic"),
        O("IVa", "IVa – single organ failure (intensive care)"), O("IVb", "IVb – multi-organ failure (intensive care)"), O("V", "V – death"),
    ];

    private static PackOutcome Clavien(Answers a, PackPatient p)
    {
        var g = a.S("grade");
        decimal score = g switch { "I" => 1, "II" => 2, "IIIa" => 3, "IIIb" => 3.5m, "IVa" => 4, "IVb" => 4.5m, _ => 5 };
        var w = score >= 3 ? new[] { "Major complication (Clavien-Dindo III or worse) – include in the morbidity and mortality review." } : [];
        return new(score, $"Clavien-Dindo grade {g}: {a.S("what")}", w);
    }

    // ---------- Endoscopy ----------
    private static PackOutcome Bbps(Answers a, PackPatient p)
    {
        int r = a.I("right"), t = a.I("transverse"), l = a.I("left");
        var total = r + t + l;
        var adequate = total >= 6 && r >= 2 && t >= 2 && l >= 2;
        var w = new List<string>();
        if (!adequate) w.Add("Bowel preparation not adequate (needs 6 or more and every segment 2 or more) – consider an earlier repeat.");
        if (!a.Flag("caecum")) w.Add("Caecum not reached – incomplete colonoscopy.");
        if (a.Opt("withdrawal") is { } m && m < 6) w.Add("Withdrawal time under 6 minutes.");
        return new(total, $"Boston bowel prep score {total} (R{r} T{t} L{l}) – {(adequate ? "adequate" : "not adequate")}", w);
    }

    // ---------- Urology ----------
    private static readonly string[] IpssQuestions =
        ["Not emptying fully", "Passing urine again within 2 hours", "Stopping and starting", "Urgency", "Weak stream", "Pushing or straining", "Getting up at night to pass urine"];

    private static PackOutcome Ipss(Answers a, PackPatient p)
    {
        var total = a.Sum(Enumerable.Range(1, 7).Select(i => $"q{i}"));
        var band = total <= 7 ? "mild" : total <= 19 ? "moderate" : "severe";
        return new(total, $"IPSS {total} – {band} symptoms; quality of life {a.I("qol")}/6", total >= 20 ? ["Severe urinary symptoms."] : []);
    }

    // ---------- Orthopaedics ----------
    private static readonly string[] KneeItems =
        ["Usual knee pain", "Washing and drying yourself", "Getting in and out of a car or bus", "Walking before pain is severe", "Pain standing up from a chair", "Limping",
         "Kneeling and getting up", "Knee pain in bed at night", "Pain interfering with usual work", "Knee giving way", "Doing household shopping alone", "Walking down stairs"];
    private static readonly string[] HipItems =
        ["Usual hip pain", "Washing and drying yourself", "Getting in and out of a car or bus", "Putting on socks or stockings", "Doing household shopping alone", "Walking before pain is severe",
         "Climbing a flight of stairs", "Pain standing up from a chair", "Limping", "Sudden severe pain from the hip", "Pain interfering with usual work", "Hip pain in bed at night"];

    public static string OxfordBand(int total) => total <= 19 ? "severe arthritis" : total <= 29 ? "moderate to severe arthritis" : total <= 39 ? "mild to moderate arthritis" : "satisfactory joint function";

    private static Func<Answers, PackPatient, PackOutcome> Oxford(string joint) => (a, p) =>
    {
        var total = a.Sum(Enumerable.Range(1, 12).Select(i => $"q{i}"));
        return new(total, $"Oxford {joint} score {total}/48 – {OxfordBand(total)}", total <= 19 ? ["Severe – consider referral for joint replacement assessment."] : []);
    };

    // ---------- ENT ----------
    private static readonly string[] SnotItems =
        ["Need to blow nose", "Nasal blockage", "Sneezing", "Runny nose", "Cough", "Post-nasal discharge", "Thick nasal discharge", "Ear fullness", "Dizziness", "Ear pain",
         "Facial pain or pressure", "Decreased sense of smell or taste", "Difficulty falling asleep", "Waking up at night", "Lack of a good night's sleep", "Waking up tired",
         "Fatigue during the day", "Reduced productivity", "Reduced concentration", "Frustrated, restless or irritable", "Sad", "Embarrassed"];

    public static string SnotBand(int total) => total <= 7 ? "normal" : total <= 20 ? "mild" : total <= 50 ? "moderate" : "severe";

    private static PackOutcome Snot22(Answers a, PackPatient p)
    {
        var total = a.Sum(Enumerable.Range(1, 22).Select(i => $"q{i}"));
        return new(total, $"SNOT-22 {total}/110 – {SnotBand(total)}", []);
    }

    // ---------- Eye ----------
    public static readonly string[] Snellen = ["6/5", "6/6", "6/9", "6/12", "6/18", "6/24", "6/36", "6/60", "CF", "HM", "PL", "NPL"];

    private static PackOutcome EyeCheck(Answers a, PackPatient p)
    {
        var w = new List<string>();
        var parts = new List<string> { $"VA R {a.S("vaRight")}, L {a.S("vaLeft")}" };
        var worse = (string v) => Array.IndexOf(Snellen, v) > Array.IndexOf(Snellen, "6/12");
        if (worse(a.S("vaRight")) && worse(a.S("vaLeft"))) w.Add("Vision worse than 6/12 in both eyes – below the driving standard; give driving advice.");
        foreach (var (k, side) in new[] { ("iopRight", "right"), ("iopLeft", "left") })
            if (a.Opt(k) is { } iop)
            {
                if (iop >= 30) w.Add($"Eye pressure {F(iop)} mmHg in the {side} eye – very high, same-day review.");
                else if (iop > 21) w.Add($"Eye pressure {F(iop)} mmHg in the {side} eye – raised (over 21).");
            }
        if (a.Opt("iopRight") is { } r && a.Opt("iopLeft") is { } l) parts.Add($"IOP {F(r)}/{F(l)} mmHg");
        decimal? score = new[] { a.Opt("iopRight"), a.Opt("iopLeft") }.Max();
        return new(score, string.Join("; ", parts), w);
    }

    // ---------- Plastics ----------
    private static PackOutcome FlapCheck(Answers a, PackPatient p)
    {
        var w = new List<string>();
        if (a.S("colour") != "Pink") w.Add($"Flap colour {a.S("colour").ToLowerInvariant()}.");
        var cr = a.N("capRefill");
        if (cr < 1) w.Add("Capillary refill under 1 second (congested).");
        else if (cr > 2) w.Add("Capillary refill over 2 seconds (poor inflow).");
        if (a.S("temperature") != "Warm") w.Add("Flap cool.");
        if (a.S("turgor") != "Normal") w.Add($"Flap {a.S("turgor").ToLowerInvariant()}.");
        if (!a.Flag("doppler")) w.Add("No Doppler signal.");
        if (w.Count > 0) w.Insert(0, "Possible flap failure – call the plastics team now.");
        return new(null, w.Count == 0 ? "Flap looks healthy" : "Flap concern", w);
    }

    // ---------- Vascular ----------
    public static decimal Abpi(decimal ankle, decimal brachial) => brachial <= 0 ? 0 : Math.Round(ankle / brachial, 2, MidpointRounding.AwayFromZero);

    public static string AbpiBand(decimal v) => v > 1.3m ? "non-compressible – vessels may be calcified, use toe pressures"
        : v >= 0.9m ? "normal" : v >= 0.8m ? "mild arterial disease" : v >= 0.5m ? "moderate arterial disease – no full compression" : "severe arterial disease – urgent vascular referral";

    private static PackOutcome AbpiForm(Answers a, PackPatient p)
    {
        var brachial = Math.Max(a.N("brachialRight"), a.N("brachialLeft"));
        if (brachial <= 0) return new(null, "", [], ["Give at least one arm pressure."]);
        var right = Abpi(Math.Max(a.N("rightDp"), a.N("rightPt")), brachial);
        var left = Abpi(Math.Max(a.N("leftDp"), a.N("leftPt")), brachial);
        var w = new List<string>();
        foreach (var (v, side) in new[] { (right, "Right"), (left, "Left") })
            if (v < 0.8m || v > 1.3m) w.Add($"{side} leg ABPI {F(v)}: {AbpiBand(v)}.");
        return new(Math.Min(right, left), $"ABPI right {F(right)} ({AbpiBand(right)}), left {F(left)} ({AbpiBand(left)})", w);
    }

    // ---------- Paediatrics ----------
    /// <summary>Weight-based dose per dose: paracetamol 15 mg/kg (max 1 g), ibuprofen 10 mg/kg (max 400 mg).</summary>
    public static decimal PaedsDose(string medicine, decimal weightKg) => medicine switch
    {
        "Paracetamol" => Math.Min(Math.Round(15 * weightKg, 1, MidpointRounding.AwayFromZero), 1000),
        "Ibuprofen" => Math.Min(Math.Round(10 * weightKg, 1, MidpointRounding.AwayFromZero), 400),
        _ => 0,
    };

    private static PackOutcome PaedsDoseForm(Answers a, PackPatient p)
    {
        var med = a.S("medicine");
        var kg = a.N("weight");
        var dose = PaedsDose(med, kg);
        var w = new List<string>();
        if (med == "Ibuprofen" && p.AgeMonths < 3) w.Add("Ibuprofen isn't usually given under 3 months of age.");
        if (kg < 5) w.Add("Under 5 kg – check the dose with a paediatrician or pharmacist.");
        if (p.AgeYears >= 16) w.Add("Patient is 16 or over – use adult dosing.");
        var how = med == "Paracetamol" ? "every 4–6 hours, no more than 4 doses in 24 hours" : "every 6–8 hours, no more than 3 doses in 24 hours";
        return new(dose, $"{med} {F(dose)} mg per dose ({(med == "Paracetamol" ? 15 : 10)} mg/kg at {F(kg)} kg), {how}", w);
    }

    // ---------- Dental ----------
    public static bool IsPermanentTooth(int fdi) => fdi / 10 is >= 1 and <= 4 && fdi % 10 is >= 1 and <= 8;

    public static (List<int> Teeth, string? Error) Teeth(string list, string what)
    {
        var teeth = new List<int>();
        foreach (var part in list.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var t) || !IsPermanentTooth(t)) return ([], $"{what}: '{part}' isn't a permanent tooth number (FDI 11–48).");
            if (!teeth.Contains(t)) teeth.Add(t);
        }
        return (teeth, null);
    }

    private static PackOutcome ToothChart(Answers a, PackPatient p)
    {
        var (d, e1) = Teeth(a.S("decayed"), "Decayed");
        var (m, e2) = Teeth(a.S("missing"), "Missing");
        var (f, e3) = Teeth(a.S("filled"), "Filled");
        var errors = new[] { e1, e2, e3 }.OfType<string>().ToList();
        var twice = d.Concat(m).Concat(f).GroupBy(t => t).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (twice.Count > 0) errors.Add($"A tooth can only be in one list: {string.Join(", ", twice)}.");
        if (errors.Count > 0) return new(null, "", [], errors);
        var dmft = d.Count + m.Count + f.Count;
        var w = d.Count > 0 ? new[] { $"Treatment needed for decayed teeth: {string.Join(", ", d.Order())}." } : [];
        return new(dmft, $"DMFT {dmft} (D {d.Count}, M {m.Count}, F {f.Count})", w);
    }

    // ---------- Physiotherapy ----------
    private static PackOutcome Physio(Answers a, PackPatient p)
    {
        var pain = a.I("pain");
        var parts = new List<string> { $"Pain {pain}/10" };
        var w = new List<string>();
        if (pain >= 7) w.Add("Severe pain – review pain relief.");
        if (a.Opt("tug") is { } tug)
        {
            parts.Add($"Timed Up and Go {F(tug)} s");
            if (tug > 13.5m) w.Add("Timed Up and Go over 13.5 seconds – higher falls risk.");
        }
        if (a.Opt("kneeFlexion") is { } k)
        {
            parts.Add($"knee bend {F(k)}°");
            if (k < 90) w.Add("Knee bends less than 90°.");
        }
        return new(pain, string.Join("; ", parts), w);
    }

    private static readonly string[][] Ipss05 =
        [O("0", "0 – not at all"), O("1", "1 – less than 1 time in 5"), O("2", "2 – less than half the time"), O("3", "3 – about half the time"), O("4", "4 – more than half the time"), O("5", "5 – almost always")];
    private static readonly string[][] Nocturia = [O("0", "0 – none"), O("1", "1 – once"), O("2", "2 – twice"), O("3", "3 – 3 times"), O("4", "4 – 4 times"), O("5", "5 – 5 or more times")];

    public static readonly IReadOnlyList<PackDef> Packs =
    [
        new("gynae", "Gynaecology", "Gynaecology",
        [
            new("PregnancyCheck", "Pre-op pregnancy check", "For anyone who could be pregnant, before theatre.",
                [Pick("test", "Pregnancy test", O("Negative", "Negative"), O("Positive", "Positive"), O("NotNeeded", "Not needed")), Text("reason", "Reason if not needed")], PregnancyCheck),
            new("Prolapse", "Prolapse stage (POP-Q)", "Pelvic organ prolapse quantification stage.",
                [Pick("stage", "POP-Q stage", O("0", "0 – no prolapse"), O("1", "1"), O("2", "2"), O("3", "3"), O("4", "4 – complete"))], Prolapse),
        ]),
        new("gensurg", "General surgery", "General surgery",
        [
            new("ClavienDindo", "Complication grade (Clavien-Dindo)", "Grade a complication after surgery by the treatment it needed.",
                [Pick("grade", "Grade", ClavienGrades), Text("what", "What happened", true)], Clavien),
        ]),
        new("endoscopy", "Endoscopy", "Endoscopy",
        [
            new("Bbps", "Bowel prep and withdrawal (BBPS)", "Boston Bowel Preparation Scale for each segment, caecum reached and withdrawal time.",
                [Scale("right", "Right colon", 3, "unprepared", "excellent"), Scale("transverse", "Transverse colon", 3, "unprepared", "excellent"), Scale("left", "Left colon", 3, "unprepared", "excellent"),
                 Check("caecum", "Caecum reached"), Num("withdrawal", "Withdrawal time (minutes)", 0, 120, false)], Bbps),
        ]),
        new("urology", "Urology", "Urology",
        [
            new("Ipss", "Prostate symptom score (IPSS)", "Over the last month.",
                [.. IpssQuestions.Select((q, i) => i == 6 ? Pick($"q{i + 1}", q, Nocturia) : Pick($"q{i + 1}", q, Ipss05)), Scale("qol", "Quality of life with symptoms as they are", 6, "delighted", "terrible")], Ipss),
        ]),
        new("ortho", "Orthopaedics", "Orthopaedics",
        [
            new("OxfordKnee", "Oxford knee score", "Over the last 4 weeks; 0 is worst and 4 is best for each.", [.. KneeItems.Select((q, i) => Scale($"q{i + 1}", q, 4, "worst", "best"))], Oxford("knee")),
            new("OxfordHip", "Oxford hip score", "Over the last 4 weeks; 0 is worst and 4 is best for each.", [.. HipItems.Select((q, i) => Scale($"q{i + 1}", q, 4, "worst", "best"))], Oxford("hip")),
        ]),
        new("ent", "Ear, nose and throat", "ENT",
        [
            new("Snot22", "Sino-nasal outcome (SNOT-22)", "Over the last 2 weeks; 0 is no problem and 5 is as bad as it can be.", [.. SnotItems.Select((q, i) => Scale($"q{i + 1}", q, 5, "no problem", "as bad as it can be"))], Snot22),
        ]),
        new("eye", "Eye", "Ophthalmology",
        [
            new("EyeCheck", "Vision and eye pressure", "Visual acuity with glasses or pinhole, and eye pressure.",
                [Pick("vaRight", "Vision right (Snellen)", [.. Snellen.Select(s => O(s, s))]), Pick("vaLeft", "Vision left (Snellen)", [.. Snellen.Select(s => O(s, s))]),
                 Num("iopRight", "Eye pressure right (mmHg)", 0, 80, false), Num("iopLeft", "Eye pressure left (mmHg)", 0, 80, false)], EyeCheck),
        ]),
        new("plastics", "Plastic surgery", "Plastics",
        [
            new("FlapCheck", "Flap check", "Free or pedicled flap observations.",
                [Pick("colour", "Colour", O("Pink", "Pink"), O("Pale", "Pale"), O("Blue", "Blue or purple"), O("Mottled", "Mottled")), Num("capRefill", "Capillary refill (seconds)", 0, 10),
                 Pick("temperature", "Temperature", O("Warm", "Warm"), O("Cool", "Cool")), Pick("turgor", "Turgor", O("Normal", "Normal"), O("Soft", "Soft"), O("Tense", "Tense")), Check("doppler", "Doppler signal present")], FlapCheck),
        ]),
        new("vascular", "Vascular surgery", "Vascular",
        [
            new("Abpi", "Ankle brachial pressure index (ABPI)", "Doppler pressures in mmHg; the higher arm pressure is used for both legs.",
                [Num("brachialRight", "Right arm", 0, 300), Num("brachialLeft", "Left arm", 0, 300), Num("rightDp", "Right ankle – dorsalis pedis", 0, 300), Num("rightPt", "Right ankle – posterior tibial", 0, 300),
                 Num("leftDp", "Left ankle – dorsalis pedis", 0, 300), Num("leftPt", "Left ankle – posterior tibial", 0, 300)], AbpiForm),
        ]),
        new("paeds", "Paediatrics", "Paediatrics",
        [
            new("PaedsDose", "Weight-based pain relief dose", "Paracetamol 15 mg/kg (most 1 g) or ibuprofen 10 mg/kg (most 400 mg) per dose. The prescriber decides.",
                [Num("weight", "Weight (kg)", 0.5m, 150), Pick("medicine", "Medicine", O("Paracetamol", "Paracetamol"), O("Ibuprofen", "Ibuprofen"))], PaedsDoseForm),
        ]),
        new("dental", "Dental", "Dental",
        [
            new("ToothChart", "Tooth chart (DMFT)", "Permanent teeth by FDI number (11–48), separated by commas.",
                [Text("decayed", "Decayed teeth"), Text("missing", "Missing teeth"), Text("filled", "Filled teeth")], ToothChart),
        ]),
        new("physio", "Physiotherapy", "Physiotherapy",
        [
            new("PhysioReview", "Physiotherapy review", "Pain, Timed Up and Go and knee bend.",
                [Num("pain", "Pain now (0–10)", 0, 10), Num("tug", "Timed Up and Go (seconds)", 0, 300, false), Num("kneeFlexion", "Knee bend (degrees)", 0, 160, false)], Physio),
        ]),
    ];

    public static PackDef? Find(string code) => Packs.FirstOrDefault(p => string.Equals(p.Code, code, StringComparison.Ordinal));

    /// <summary>Checks the answers against the form's fields: required ones given, numbers in range, choices from the list.</summary>
    public static List<string> Check(PackForm form, IReadOnlyDictionary<string, string> a)
    {
        var e = new List<string>();
        foreach (var f in form.Fields)
        {
            var v = a.TryGetValue(f.Key, out var x) ? x?.Trim() ?? "" : "";
            if (v.Length == 0)
            {
                if (f.Required && f.Type is "number" or "select" or "text") e.Add($"Give: {f.Label}.");
                continue;
            }
            switch (f.Type)
            {
                case "number":
                    if (!decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)) e.Add($"{f.Label} must be a number.");
                    else if (d < f.Min || d > f.Max) e.Add($"{f.Label} is {F(f.Min ?? 0)} to {F(f.Max ?? 0)}.");
                    break;
                case "select":
                    if (!f.Options!.Any(o => o[0] == v)) e.Add($"Choose {f.Label} from the list.");
                    break;
                case "text":
                    if (v.Length > 200) e.Add($"{f.Label} is too long.");
                    break;
            }
        }
        return e;
    }
}
