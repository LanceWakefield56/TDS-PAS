using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Modules.Medicines;
using BrightPAS.Modules.Patients;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

namespace BrightPAS.Web.Pdf;

/// <summary>What goes on a reaction report. Patient holds the record it came from; the PDF decides how much of it is shown.</summary>
public sealed record ReactionPdfModel(ReactionReport Report, Patient Patient, string Site, DateTimeOffset Now);

/// <summary>
/// The suspected adverse reaction report for Medsafe (0.93.0, ADR 0110). Our own layout, with the questions of Medsafe's form for health
/// professionals in the same order. The patient shows as initials, age and sex; the NHI and date of birth only when the reporter ticked it.
/// </summary>
public static class ReactionPdf
{
    private static CultureInfo Nz => Regional.Culture;
    private static string D(DateOnly? d) => d?.ToString("d MMM yyyy", Nz) ?? "—";
    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : s;

    /// <summary>Plain words for a stored choice: "NotRecovered" → "Not recovered".</summary>
    public static string Words(Enum e) => e switch
    {
        ReactionOutcome.RecoveredWithSequelae => "Recovered, with lasting effects",
        ReactionSeriousness.LifeThreatening => "Life-threatening",
        ReactionSeriousness.Hospital => "Caused or prolonged a hospital stay",
        ReactionSeriousness.Disabling => "Disabling or incapacitating",
        ReactionSeriousness.BirthDefect => "Birth defect",
        ReactionSeriousness.OtherImportant => "Other medically important condition",
        ReactionOutcome.NotRecovered => "Not recovered",
        _ => e.ToString(),
    };

    /// <summary>"Anne Marie" "Smith-Jones" → "A.M.S." – first letters only.</summary>
    public static string Initials(Patient p) =>
        string.Concat($"{p.GivenNames} {p.FamilyName}".Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpper(w[0], Nz) + "."));

    /// <summary>The broad HISO 10001 group (first digit of the code), which is what the report needs. The finer codes could identify someone.</summary>
    public static string Ethnicity(IEnumerable<PatientEthnicity> list)
    {
        var groups = list.OrderBy(e => e.Order).Select(e => e.Code.Length == 0 ? "" : e.Code[..1] switch { "1" => "European", "2" => "Māori", "3" => "Pacific peoples", "4" => "Asian", "5" => "Middle Eastern, Latin American or African", "6" => "Other", _ => "" })
            .Where(x => x.Length > 0).Distinct().ToList();
        return groups.Count == 0 ? "Not known" : string.Join(", ", groups);
    }

    /// <summary>What this paper is: the first report, a follow-up (changed since it was sent) or a copy of what was sent.</summary>
    public static string Kind(ReactionReport r) => r.Sends.Count == 0 ? "first report" : r.ChangedSinceSent ? "follow-up report" : "copy of the report sent";

    /// <summary>Draws the report. A test patient's report says so on top, so it can't be mistaken for a real one.</summary>
    public static byte[] Render(ReactionPdfModel m, string? password)
    {
        var r = m.Report;
        var p = m.Patient;
        var doc = PdfReports.NewDocument($"Reaction report {r.Number}");
        var sec = doc.LastSection;
        sec.PageSetup.TopMargin = Unit.FromCentimeter(1.5); sec.PageSetup.BottomMargin = Unit.FromCentimeter(1.5);
        if (p.IsTestPatient)
        {
            var test = sec.AddParagraph("TEST PATIENT – NOT A REAL REPORT – DO NOT SEND");
            test.Format.Font.Bold = true; test.Format.Font.Size = 12; test.Format.Font.Color = Colors.DarkRed; test.Format.Alignment = ParagraphAlignment.Center; test.Format.SpaceAfter = 4;
        }
        var title = sec.AddParagraph("REPORT OF A SUSPECTED ADVERSE REACTION");
        title.Format.Font.Size = 14; title.Format.Font.Bold = true; title.Format.Alignment = ParagraphAlignment.Center;
        var sentBefore = r.Sends.Count > 0;
        var sub = sec.AddParagraph($"To Medsafe (CARM) · {r.Number} · {Kind(r)}{(r.MedsafeReference is { } mr ? $" · Medsafe reference {mr}" : "")}" +
            $"{(sentBefore ? $" · first sent {r.Sends.Min(s => s.SentAt).NzDate().ToString("d MMM yyyy", Nz)}" : "")} · made {m.Now.ToNz().ToString("d MMM yyyy HH:mm", Nz)} by BrightPAS");
        sub.Format.Font.Size = 8; sub.Format.Alignment = ParagraphAlignment.Center; sub.Format.SpaceAfter = 6;

        Table NewTable(params double[] widths)
        {
            var t = sec.AddTable();
            t.Borders.Width = 0.5; t.Borders.Color = Colors.Gray; t.TopPadding = 2; t.BottomPadding = 3; t.Format.Font.Size = 9;
            foreach (var w in widths) t.AddColumn(Unit.FromCentimeter(w));
            return t;
        }
        void Heading(string text)
        {
            var h = sec.AddParagraph(text);
            h.Format.Font.Bold = true; h.Format.Font.Size = 10; h.Format.SpaceBefore = 8; h.Format.SpaceAfter = 2; h.Format.KeepWithNext = true;
        }
        void Cell(Row row, int i, string label, string value)
        {
            var l = row.Cells[i].AddParagraph(label); l.Format.Font.Size = 7; l.Format.Font.Color = Colors.DimGray;
            row.Cells[i].AddParagraph(value);
        }

        Heading("1. Patient");
        var t1 = NewTable(4.5, 4.5, 4, 4);
        var row = t1.AddRow();
        Cell(row, 0, r.IncludeNhi ? "Initials and NHI" : "Initials", r.IncludeNhi && p.Nhi is { } nhi ? $"{Initials(p)} · {nhi}" : Initials(p));
        var age = NzTime.Age(p.DateOfBirth, r.StartedOn);
        Cell(row, 1, r.IncludeNhi ? "Age at the reaction and date of birth" : "Age at the reaction", $"{age.ToString(CultureInfo.InvariantCulture)} years{(r.IncludeNhi ? " · " + D(p.DateOfBirth) : "")}");
        Cell(row, 2, "Sex", p.Sex switch { BirthSex.Female => "Female", BirthSex.Male => "Male", BirthSex.Indeterminate => "Indeterminate", _ => "Not known" });
        Cell(row, 3, "Ethnicity", Ethnicity(p.Ethnicities));
        row = t1.AddRow();
        Cell(row, 0, "Weight", r.WeightKg is { } kg ? kg.ToString("0.#", Nz) + " kg" : "—");
        Cell(row, 1, "Height", r.HeightCm is { } cm ? cm.ToString(Nz) + " cm" : "—");
        Cell(row, 2, "Pregnant", r.Pregnant switch { true => "Yes", false => "No", _ => "—" });
        Cell(row, 3, "Last period", D(r.LastPeriodOn));

        Heading("2. Medicines and vaccines");
        var t2 = NewTable(4.6, 2.2, 2.9, 1.7, 3.1, 2.5);
        var head = t2.AddRow(); head.HeadingFormat = true; head.Format.Font.Bold = true; head.Shading.Color = Colors.WhiteSmoke; head.Format.Font.Size = 8;
        foreach (var (text, i) in new[] { "Medicine (batch)", "Role", "Dose", "Route", "Taken from – to", "For" }.Select((x, i) => (x, i))) head.Cells[i].AddParagraph(text);
        foreach (var x in r.Medicines.OrderBy(x => x.Role == ReactionMedicineRole.Concomitant).ThenBy(x => x.Sequence))
        {
            var line = t2.AddRow(); line.Format.Font.Size = 8.5;
            line.Cells[0].AddParagraph(x.Name + (x.IsVaccine ? " (vaccine)" : "") + (x.Batch is { } b ? $"\nBatch {b}" : ""));
            line.Cells[1].AddParagraph(x.Role switch { ReactionMedicineRole.Suspect => "SUSPECT", ReactionMedicineRole.Interacting => "INTERACTING", _ => "Also taken" });
            line.Cells[2].AddParagraph(Or(x.Dose)); line.Cells[3].AddParagraph(Or(x.Route));
            line.Cells[4].AddParagraph(x.StartedOn is null && x.StoppedOn is null ? "—" : $"{D(x.StartedOn)} – {(x.StoppedOn is null ? "not stopped or not known" : D(x.StoppedOn))}");
            line.Cells[5].AddParagraph(Or(x.Indication));
        }

        Heading("3. Reaction");
        var t3 = NewTable(9, 4, 4);
        row = t3.AddRow();
        Cell(row, 0, "Reaction", r.Reaction); Cell(row, 1, "Started", D(r.StartedOn)); Cell(row, 2, "Stopped", D(r.StoppedOn));
        row = t3.AddRow(); row.Cells[0].MergeRight = 2;
        Cell(row, 0, "What happened, tests and treatment", Or(r.Description));
        row = t3.AddRow(); row.Cells[1].MergeRight = 1;
        Cell(row, 0, "Serious", r.Seriousness == ReactionSeriousness.None ? "No" : "Yes: " + string.Join("; ", ReactionService.Split(r.Seriousness).Select(s => Words(s))) + (r.SeriousOther is { } so ? $" ({so})" : ""));
        Cell(row, 1, "Outcome", Words(r.Outcome));

        Heading("4. Other information (allergies, other conditions, given again)");
        Cell(NewTable(17).AddRow(), 0, "", Or(r.OtherInformation));

        Heading("5. Reporter");
        var t5 = NewTable(6, 5.5, 5.5);
        row = t5.AddRow();
        Cell(row, 0, "Name and profession", r.ReporterName + (r.ReporterProfession.Length > 0 ? ", " + r.ReporterProfession : ""));
        Cell(row, 1, "Phone and email", string.Join("\n", new[] { r.ReporterPhone, r.ReporterEmail }.Where(x => !string.IsNullOrWhiteSpace(x))));
        Cell(row, 2, "Hospital", m.Site);
        return PdfReports.Render(doc, password);
    }
}
