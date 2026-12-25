using System.Globalization;

namespace BrightPAS.Modules.Orders;

/// <summary>One question on an assessment: a tick box (yes/no) or a number.</summary>
public sealed record Question(string Key, string Text, bool IsNumber = false, bool Bleeding = false);

/// <summary>Returned by DecisionRules.Score.</summary>
public sealed record RuleResult(int Score, RiskLevel Level, string Advice, bool Alert);

/// <summary>
/// The scored assessments (0.69.0, ADR 0086). Simplified from published tools – NICE NG89 VTE risk, the NICE CG161 multifactorial falls
/// screen, NICE NG51 / qSOFA sepsis red flags and the LACE readmission index – so each organisation must check them against its own
/// policy before use. They suggest; the clinician decides.
/// </summary>
public static class DecisionRules
{
    public static readonly IReadOnlyDictionary<AssessmentKind, IReadOnlyList<Question>> Questions = new Dictionary<AssessmentKind, IReadOnlyList<Question>>
    {
        [AssessmentKind.Vte] =
        [
            new("age60", "Aged 60 or over"), new("cancer", "Active cancer or cancer treatment"), new("obese", "BMI over 30"),
            new("previousVte", "Previous VTE, or VTE in a first-degree relative"), new("thrombophilia", "Known thrombophilia"),
            new("oestrogen", "Oestrogen therapy, pregnancy or up to 6 weeks after birth"), new("longSurgery", "Surgery over 90 minutes (or over 60 minutes on the pelvis or leg)"),
            new("immobile", "Mobility reduced for 3 days or more"), new("comorbidity", "Serious illness (heart, lung, inflammatory, metabolic)"),
            new("dehydrated", "Dehydrated"), new("varicose", "Varicose veins with phlebitis"),
            new("activeBleeding", "Active bleeding", Bleeding: true), new("anticoagulated", "Already on anticoagulants", Bleeding: true),
            new("lowPlatelets", "Platelets under 75", Bleeding: true), new("stroke", "Acute stroke", Bleeding: true),
            new("hypertension", "Uncontrolled high blood pressure (230/120 or higher)", Bleeding: true),
        ],
        [AssessmentKind.Falls] =
        [
            new("age65", "Aged 65 or over"), new("fallen", "Fallen in the last 12 months"), new("unsteady", "Unsteady, or needs a walking aid or help"),
            new("confused", "Confused or delirious"), new("sedatives", "Takes sedatives, sleeping tablets or other psychotropic medicines"),
            new("toilet", "Needs the toilet urgently or often"), new("vision", "Poor eyesight"), new("anaesthetic", "Had an anaesthetic or sedation today"),
        ],
        [AssessmentKind.Sepsis] =
        [
            new("infection", "Could this be an infection?"), new("respRate", "Breathing rate (per minute)", IsNumber: true),
            new("systolic", "Systolic blood pressure (mmHg)", IsNumber: true), new("heartRate", "Heart rate (per minute)", IsNumber: true),
            new("temperature", "Temperature (°C)", IsNumber: true), new("spo2", "Oxygen saturation (%)", IsNumber: true),
            new("confused", "New confusion or drowsiness"), new("rash", "Non-blanching rash or mottled skin"), new("noUrine", "No urine for 18 hours"),
            new("lactate", "Lactate (mmol/L), if known", IsNumber: true),
        ],
        [AssessmentKind.Readmission] =
        [
            new("days", "Length of stay (days)", IsNumber: true), new("acute", "Came in as an emergency"),
            new("charlson", "Charlson comorbidity score", IsNumber: true), new("edVisits", "ED visits in the last 6 months", IsNumber: true),
        ],
    };

    /// <summary>Checks the answers: numbers must be numbers in a sensible range; unknown keys are refused.</summary>
    public static IReadOnlyList<string> Problems(AssessmentKind kind, IReadOnlyDictionary<string, string> answers)
    {
        var qs = Questions[kind];
        var e = new List<string>();
        foreach (var k in answers.Keys.Where(k => qs.All(q => q.Key != k))) e.Add($"Unknown question: {k}.");
        foreach (var q in qs.Where(q => q.IsNumber))
            if (answers.TryGetValue(q.Key, out var v) && !string.IsNullOrWhiteSpace(v) && (!decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) || n < 0 || n > 1000))
                e.Add($"{q.Text}: give a number.");
        return e;
    }

    /// <summary>Scores a risk assessment from its answers. The scoring rules are here: change them only with a test and clinical sign-off.</summary>
    public static RuleResult Score(AssessmentKind kind, IReadOnlyDictionary<string, string> answers)
    {
        bool Yes(string k) => answers.TryGetValue(k, out var v) && (v == "true" || v == "yes");
        decimal? Num(string k) => answers.TryGetValue(k, out var v) && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : null;
        var qs = Questions[kind];
        switch (kind)
        {
            case AssessmentKind.Vte:
                {
                    var risks = qs.Count(q => !q.Bleeding && Yes(q.Key));
                    var bleeding = qs.Where(q => q.Bleeding && Yes(q.Key)).Select(q => q.Text).ToList();
                    var level = risks >= 3 ? RiskLevel.High : risks >= 1 ? RiskLevel.Medium : RiskLevel.Low;
                    var advice = risks == 0 ? "Low VTE risk: encourage moving about and drinking; reassess if things change."
                        : bleeding.Count > 0 ? $"VTE risk with bleeding risk ({string.Join(", ", bleeding)}): consider mechanical prophylaxis only and ask a senior to review."
                        : "VTE risk: consider drug prophylaxis and stockings as local policy says, unless there is a reason not to.";
                    return new(risks, level, advice, level == RiskLevel.High);
                }
            case AssessmentKind.Falls:
                {
                    var n = qs.Count(q => Yes(q.Key));
                    var level = n >= 3 ? RiskLevel.High : n >= 1 ? RiskLevel.Medium : RiskLevel.Low;
                    var advice = level switch
                    {
                        RiskLevel.High => "High falls risk: falls care plan, bed low, call bell in reach, help to the toilet, review sedatives, non-slip footwear.",
                        RiskLevel.Medium => "Some falls risk: call bell in reach, footwear and walking aid checked, help when first up after anaesthetic.",
                        _ => "Low falls risk: usual care.",
                    };
                    return new(n, level, advice, level == RiskLevel.High);
                }
            case AssessmentKind.Sepsis:
                {
                    var rr = Num("respRate"); var sbp = Num("systolic"); var hr = Num("heartRate"); var t = Num("temperature"); var sat = Num("spo2"); var lac = Num("lactate");
                    var qsofa = (rr >= 22 ? 1 : 0) + (sbp is { } s1 && s1 <= 100 ? 1 : 0) + (Yes("confused") ? 1 : 0);
                    var red = new List<string>();
                    if (rr >= 25) red.Add("breathing 25 or more");
                    if (sbp is { } s2 && s2 <= 90) red.Add("systolic 90 or lower");
                    if (hr > 130) red.Add("heart rate over 130");
                    if (sat is { } o && o < 92) red.Add("oxygen under 92%");
                    if (Yes("rash")) red.Add("non-blanching rash or mottled skin");
                    if (Yes("noUrine")) red.Add("no urine for 18 hours");
                    if (Yes("confused")) red.Add("new confusion");
                    if (lac >= 2) red.Add("lactate 2 or more");
                    var amber = (hr is > 90 and <= 130 ? 1 : 0) + (t is { } tt && (tt < 36 || tt >= 38) ? 1 : 0) + (rr is >= 21 and < 25 ? 1 : 0) + (sbp is > 90 and <= 100 ? 1 : 0);
                    if (!Yes("infection")) return new(qsofa, RiskLevel.Low, "Infection not suspected: sepsis unlikely. Screen again if that changes.", false);
                    if (red.Count > 0 || qsofa >= 2)
                        return new(qsofa, RiskLevel.High, $"Sepsis red flag ({string.Join(", ", red.DefaultIfEmpty($"quick SOFA score {qsofa}"))}): senior review now and start the Sepsis Six within 1 hour.", true);
                    if (amber > 0 || qsofa == 1)
                        return new(qsofa, RiskLevel.Medium, "Amber: possible sepsis. Clinician review within 1 hour; repeat observations and check lactate.", true);
                    return new(qsofa, RiskLevel.Low, "No red or amber flags: treat the infection and keep observing.", false);
                }
            default:
                {
                    var days = (int)(Num("days") ?? 0); var ch = (int)(Num("charlson") ?? 0); var ed = (int)(Num("edVisits") ?? 0);
                    var l = days < 1 ? 0 : days <= 3 ? days : days <= 6 ? 4 : days <= 13 ? 5 : 7;
                    var a = Yes("acute") ? 3 : 0;
                    var c = ch >= 4 ? 5 : Math.Max(ch, 0);
                    var e = Math.Min(Math.Max(ed, 0), 4);
                    var lace = l + a + c + e;
                    var level = lace >= 10 ? RiskLevel.High : lace >= 5 ? RiskLevel.Medium : RiskLevel.Low;
                    var advice = level switch
                    {
                        RiskLevel.High => $"LACE {lace}: high chance of coming back. Follow-up call within 2 days, medicines reconciled, GP letter today, community services if needed.",
                        RiskLevel.Medium => $"LACE {lace}: moderate chance of coming back. Follow-up call and clear discharge advice.",
                        _ => $"LACE {lace}: low chance of coming back. Usual discharge.",
                    };
                    return new(lace, level, advice, level == RiskLevel.High);
                }
        }
    }
}
