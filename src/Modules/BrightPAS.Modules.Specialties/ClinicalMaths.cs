namespace BrightPAS.Modules.Specialties;

/// <summary>The sums behind the specialty screens (0.70.0, ADR 0087), kept in one place and unit tested. They prompt; clinicians decide.</summary>
public static class ClinicalMaths
{
    // ---- Maternity ----
    /// <summary>Naegele's rule: due date is 280 days after the first day of the last period.</summary>
    public static DateOnly DueFromLastPeriod(DateOnly lmp) => lmp.AddDays(280);

    /// <summary>Days of pregnancy on a date, counted from a due date (280 days at term).</summary>
    public static int GestationDays(DateOnly due, DateOnly on) => 280 - (due.DayNumber - on.DayNumber);

    /// <summary>e.g. 32+4 weeks.</summary>
    public static string Gestation(int days) => days < 0 ? "–" : $"{days / 7}+{days % 7}";

    public static IReadOnlyList<string> VisitWarnings(int gestationDays, int? sys, int? dia, int? protein, int? fhr, int? fundal, bool reducedMovements)
    {
        var w = new List<string>();
        var weeks = gestationDays / 7;
        if (sys >= 160 || dia >= 110) w.Add("Severe high blood pressure – urgent obstetric review");
        else if (sys >= 140 || dia >= 90) w.Add("High blood pressure");
        if ((sys >= 140 || dia >= 90) && protein >= 1 && weeks >= 20) w.Add("Possible pre-eclampsia (high blood pressure with protein)");
        if (fhr is { } h && (h < 110 || h > 160)) w.Add("Fetal heart rate outside 110–160");
        if (fundal is { } f && weeks >= 24 && Math.Abs(f - weeks) > 2) w.Add("Fundal height not as expected for dates – consider a growth scan");
        if (reducedMovements && weeks >= 24) w.Add("Reduced fetal movements – same-day assessment");
        return w;
    }

    public static IReadOnlyList<string> BirthWarnings(int gestationDays, int weightGrams, int apgar5, int bloodLossMl)
    {
        var w = new List<string>();
        if (bloodLossMl >= 1000) w.Add("Major postpartum haemorrhage (1000 mL or more)");
        else if (bloodLossMl >= 500) w.Add("Postpartum haemorrhage (500 mL or more)");
        if (gestationDays < 37 * 7) w.Add("Preterm birth");
        if (weightGrams < 2500) w.Add("Low birth weight");
        if (weightGrams > 4500) w.Add("High birth weight – check baby's blood sugar");
        if (apgar5 < 7) w.Add("Apgar under 7 at 5 minutes – paediatric review");
        return w;
    }

    // ---- ICU: SOFA ----
    /// <summary>The six organ scores that add up to the SOFA score.</summary>
    public sealed record SofaParts(int Respiration, int Coagulation, int Liver, int Cardiovascular, int Neurological, int Renal)
    {
        public int Total => Respiration + Coagulation + Liver + Cardiovascular + Neurological + Renal;
    }

    /// <summary>Sequential Organ Failure Assessment (Vincent 1996). PaO2/FiO2 in mmHg, platelets ×10⁹/L, bilirubin and creatinine µmol/L.</summary>
    public static SofaParts Sofa(int? pf, bool ventilated, int? platelets, int? bilirubin, int? map, int vasopressors, int? gcs, int? creatinine, int? urine)
    {
        var resp = pf switch { null => 0, < 100 when ventilated => 4, < 200 when ventilated => 3, < 300 => 2, < 400 => 1, _ => 0 };
        var coag = platelets switch { null => 0, < 20 => 4, < 50 => 3, < 100 => 2, < 150 => 1, _ => 0 };
        var liver = bilirubin switch { null => 0, >= 204 => 4, >= 102 => 3, >= 33 => 2, >= 20 => 1, _ => 0 };
        var cv = vasopressors > 0 ? Math.Min(vasopressors, 3) + 1 : map is < 70 ? 1 : 0;
        var cns = gcs switch { null => 0, < 6 => 4, < 10 => 3, < 13 => 2, < 15 => 1, _ => 0 };
        var renalCr = creatinine switch { null => 0, >= 440 => 4, >= 300 => 3, >= 171 => 2, >= 110 => 1, _ => 0 };
        var renalUo = urine switch { null => 0, < 200 => 4, < 500 => 3, _ => 0 };
        return new(resp, coag, liver, Math.Min(cv, 4), cns, Math.Max(renalCr, renalUo));
    }

    // ---- Oncology ----
    /// <summary>Body surface area by Mosteller: √(height cm × weight kg / 3600), to 2 decimals.</summary>
    public static decimal Mosteller(int heightCm, decimal weightKg) => Math.Round((decimal)Math.Sqrt((double)(heightCm * weightKg) / 3600.0), 2);

    /// <summary>The dose for this patient: per m² × BSA (BSA capped at 2.2 m² unless the clinician says otherwise), or the flat dose; then the % given.</summary>
    public static decimal Dose(decimal dose, bool perSquareMetre, decimal bsa, int percent = 100, decimal bsaCap = 2.2m) =>
        Math.Round((perSquareMetre ? dose * Math.Min(bsa, bsaCap) : dose) * percent / 100m, 1);

    // ---- Mental health: HoNOS ----
    public static readonly IReadOnlyList<string> HonosItems =
    [
        "Overactive, aggressive or agitated behaviour", "Non-accidental self-injury", "Problem drinking or drug use", "Cognitive problems",
        "Physical illness or disability", "Hallucinations and delusions", "Depressed mood", "Other mental and behavioural problems",
        "Relationships", "Activities of daily living", "Living conditions", "Occupation and activities",
    ];
    /// <summary>Total of the 12 HoNOS items (0–4 each; 9 = not known, not counted). Null when an item is out of range.</summary>
    public static int? Honos(IReadOnlyList<int> items) =>
        items.Count != 12 || items.Any(i => i is < 0 or > 4 and not 9) ? null : items.Where(i => i != 9).Sum();
}
