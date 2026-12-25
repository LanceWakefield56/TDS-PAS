using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Modules.Studies;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

namespace BrightPAS.Web.Pdf;

/// <summary>What goes on a CIOMS I form: the event, the study, and the participant by study number, age and sex only (no name or NHI).</summary>
public sealed record CiomsModel(AdverseEvent Event, Study Study, string StudyNumber, int? Age, string Sex, string Site, string? Country, DateTimeOffset Now, bool FollowUp);

/// <summary>
/// The CIOMS I suspect adverse reaction report (0.90.0, ADR 0107): the international form Medsafe (CARM), sponsors and most regulators accept.
/// The participant is shown by study number, age and sex only. Boxes follow the CIOMS I numbering (1–25).
/// </summary>
public static class CiomsPdf
{
    private static CultureInfo Nz => Regional.Culture;
    private static string D(DateOnly? d) => d?.ToString("dd MMM yyyy", Nz) ?? "—";
    private static string Box(bool on) => on ? "[X]" : "[  ]";

    private static string YesNo(YesNoNa v) => v switch { YesNoNa.Yes => "[X] Yes  [  ] No  [  ] N/A", YesNoNa.No => "[  ] Yes  [X] No  [  ] N/A", YesNoNa.NotApplicable => "[  ] Yes  [  ] No  [X] N/A", _ => "[  ] Yes  [  ] No  [  ] N/A  (not known)" };

    /// <summary>Draws the CIOMS I form. It shows study number, age and sex only, never the name.</summary>
    public static byte[] Render(CiomsModel m, string? password)
    {
        var e = m.Event;
        var doc = PdfReports.NewDocument($"CIOMS form {e.Number}");
        var sec = doc.LastSection;
        sec.PageSetup.TopMargin = Unit.FromCentimeter(1.5); sec.PageSetup.BottomMargin = Unit.FromCentimeter(1.5);
        var title = sec.AddParagraph("CIOMS FORM – SUSPECT ADVERSE REACTION REPORT");
        title.Format.Font.Size = 14; title.Format.Font.Bold = true; title.Format.Alignment = ParagraphAlignment.Center;
        var sub = sec.AddParagraph($"{e.Number}{(AdverseEventService.IsSusar(e) ? " · SUSAR" : e.Serious ? " · serious adverse event" : "")} · {(m.FollowUp ? "follow-up" : "initial")} report · made {m.Now.ToNz().ToString("d MMM yyyy HH:mm", Nz)} by BrightPAS");
        sub.Format.Font.Size = 8; sub.Format.Alignment = ParagraphAlignment.Center; sub.Format.SpaceAfter = 6;

        Table NewTable(params double[] widths)
        {
            var t = sec.AddTable();
            t.Borders.Width = 0.5; t.Borders.Color = Colors.Gray; t.TopPadding = 2; t.BottomPadding = 3; t.Format.Font.Size = 8.5;
            foreach (var w in widths) t.AddColumn(Unit.FromCentimeter(w));
            return t;
        }
        void Heading(string text)
        {
            var p = sec.AddParagraph(text);
            p.Format.Font.Bold = true; p.Format.Font.Size = 9.5; p.Format.SpaceBefore = 8; p.Format.SpaceAfter = 2; p.Format.Shading.Color = Colors.WhiteSmoke;
        }
        void Cell(Row r, int i, string label, string value, int mergeRight = 0)
        {
            var c = r.Cells[i];
            if (mergeRight > 0) c.MergeRight = mergeRight;
            var l = c.AddParagraph(label); l.Format.Font.Size = 6.5; l.Format.Font.Color = Colors.DimGray;
            c.AddParagraph(value);
        }

        Heading("I. REACTION INFORMATION");
        var t1 = NewTable(3.4, 2.6, 2.0, 2.0, 2.5, 4.5);
        var r = t1.AddRow();
        Cell(r, 0, "1. Patient (study number)", m.StudyNumber);
        Cell(r, 1, "1a. Country", m.Country ?? "New Zealand");
        Cell(r, 2, "2. Date of birth", "withheld");
        Cell(r, 3, "2a. Age", m.Age is { } a ? a.ToString(CultureInfo.InvariantCulture) + " years" : "—");
        Cell(r, 4, "3. Sex", m.Sex);
        Cell(r, 5, "4–6. Reaction onset", D(e.Onset));
        r = t1.AddRow();
        var died = e.Outcome == AeOutcome.Fatal || e.Severity == AeSeverity.Death;
        var reason = e.SeriousReason ?? "";
        bool Has(string word) => reason.Contains(word, StringComparison.OrdinalIgnoreCase);
        Cell(r, 0, "7 + 13. Describe reaction(s) (including relevant tests and lab data)",
            $"{e.Term}. {e.Description}\nSeverity {e.Severity}; causality (investigator) {e.Causality}; expected {(e.Expected ? "yes" : "no")} (reference safety information).\nOutcome {e.Outcome}{(e.ResolvedOn is { } rv ? " on " + D(rv) : "")}.", 3);
        Cell(r, 4, "8–12. Check all appropriate to the adverse reaction",
            $"{Box(died)} Patient died\n{Box(Has("hospital"))} Involved or prolonged inpatient hospitalisation\n{Box(Has("disab") || Has("incapac"))} Involved persistent or significant disability or incapacity\n" +
            $"{Box(e.Severity >= AeSeverity.LifeThreatening)} Life threatening\n{Box(Has("congenital"))} Congenital anomaly\n{Box(e.Serious && !died && e.Severity < AeSeverity.LifeThreatening && !Has("hospital") && !Has("disab") && !Has("congenital"))} Other medically important condition" +
            (reason.Length > 0 ? $"\nReason given: {reason}" : ""), 1);

        Heading("II. SUSPECT DRUG(S) INFORMATION");
        var t2 = NewTable(8.5, 8.5);
        r = t2.AddRow();
        Cell(r, 0, "14. Suspect drug(s) (include generic name)", e.SuspectDrug ?? $"Investigational product of study {m.Study.Number} (blinded unless stated)");
        Cell(r, 1, "20. Did reaction abate after stopping drug?", YesNo(e.Dechallenge));
        r = t2.AddRow();
        Cell(r, 0, "15. Daily dose(s)", e.Dose ?? "—");
        Cell(r, 1, "21. Did reaction reappear after reintroduction?", YesNo(e.Rechallenge));
        r = t2.AddRow();
        Cell(r, 0, "16. Route(s) of administration", e.Route ?? "—");
        Cell(r, 1, "17. Indication(s) for use", e.Indication ?? $"Clinical trial: {m.Study.ShortTitle}");
        r = t2.AddRow();
        Cell(r, 0, "18. Therapy dates (from / to)", $"{D(e.TherapyFrom)} / {(e.TherapyTo is null ? "continuing" : D(e.TherapyTo))}");
        var days = e.TherapyFrom is { } f ? (e.TherapyTo ?? NzTime.NzDate(m.Now)).DayNumber - f.DayNumber + 1 : (int?)null;
        Cell(r, 1, "19. Therapy duration", days is { } dd ? $"{dd} days" : "—");

        Heading("III. CONCOMITANT DRUG(S) AND HISTORY");
        var t3 = NewTable(17);
        Cell(t3.AddRow(), 0, "22. Concomitant drug(s) and dates of administration (exclude those used to treat reaction)", e.Concomitant ?? "None recorded");
        Cell(t3.AddRow(), 0, "23. Other relevant history (e.g. diagnostics, allergies, pregnancy with last month of period, etc.)", e.History ?? "None recorded");
        Cell(t3.AddRow(), 0, "Action taken", e.ActionTaken ?? "None recorded");

        Heading("IV. MANUFACTURER INFORMATION");
        var t4 = NewTable(8.5, 8.5);
        r = t4.AddRow();
        Cell(r, 0, "24a. Name and address of manufacturer / sponsor", m.Study.Sponsor);
        Cell(r, 1, "Study", $"{m.Study.Number} {m.Study.ShortTitle}{(m.Study.RegistryId is { } rid ? $" ({m.Study.Registry} {rid})" : "")}{(m.Study.Phase is { } ph ? $", phase {ph}" : "")}");
        r = t4.AddRow();
        Cell(r, 0, "24b. Report number (site)", e.Number);
        Cell(r, 1, "24c. Date the site became aware", e.AwareAt.ToNz().ToString("d MMM yyyy HH:mm", Nz));
        r = t4.AddRow();
        Cell(r, 0, "24d. Report source", "[X] Study   [  ] Literature   [X] Health professional");
        Cell(r, 1, "25a. Report type", $"{Box(!m.FollowUp)} Initial   {Box(m.FollowUp)} Follow-up");
        r = t4.AddRow();
        Cell(r, 0, "Reporting site and investigator", $"{m.Site}; principal investigator {m.Study.PrincipalInvestigator}", 1);

        var note = sec.AddParagraph("New Zealand: the sponsor reports suspected unexpected serious adverse reactions to Medsafe (CARM) – by the NZ adverse reaction web form with this form attached, by email to " +
            AdverseEventService.MedsafeCarmEmail + ", or through Ethics RM with the study's protocol number. Check the sponsor's safety plan for who sends what, and when.");
        note.Format.Font.Size = 7; note.Format.Font.Color = Colors.DimGray; note.Format.SpaceBefore = 8;
        return PdfReports.Render(doc, password);
    }
}
