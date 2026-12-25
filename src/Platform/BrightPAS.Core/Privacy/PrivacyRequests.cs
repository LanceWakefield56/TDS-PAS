namespace BrightPAS.Core.Privacy;

/// <summary>
/// 0.50.0 (ADR 0067): a request from a patient (or their representative) under privacy law – a copy of their information, a correction,
/// deletion, restriction or a complaint. Kept so the Privacy Officer can answer on time and show it later.
/// </summary>
public sealed class PrivacyRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Kind { get; set; } = "Access";
    public Guid? PatientId { get; set; }
    /// <summary>Who asked (the patient, or e.g. "Mary Smith (daughter, enduring power of attorney)").</summary>
    public string RequestedBy { get; set; } = "";
    public string Details { get; set; } = "";
    public DateOnly ReceivedOn { get; set; }
    public DateOnly DueOn { get; set; }
    /// <summary>New due date after an extension.</summary>
    public DateOnly? ExtendedTo { get; set; }
    /// <summary>Why more time is needed.</summary>
    public string? ExtensionReason { get; set; }
    public string Status { get; set; } = "Open";
    public string? Outcome { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

/// <summary>When a privacy request must be answered, by country (the organisation's Regional settings country).</summary>
public static class PrivacyDeadlines
{
    public static readonly string[] Kinds = ["Access", "Correction", "Deletion", "Restriction", "Complaint", "Other"];
    public static readonly string[] Statuses = ["Open", "Extended", "Completed", "Refused", "Withdrawn"];

    /// <summary>Plain words for the rule used, shown beside the due date.</summary>
    public static string Rule(string country) => country switch
    {
        "NZ" => "Privacy Act 2020: decide within 20 working days (weekends, 25 Dec–15 Jan and national holidays not counted; check Matariki and anniversary days).",
        "AU" => "Privacy Act 1988 (APP 12/13): respond within 30 days.",
        "GB" => "UK GDPR: respond within one month.",
        "US" => "HIPAA: act within 30 days (one 30-day extension allowed with written notice).",
        _ => "Respond within 30 days.",
    };

    public static DateOnly Due(string country, DateOnly received) => country switch
    {
        "NZ" => AddNzWorkingDays(received, 20),
        "GB" => received.AddMonths(1),
        _ => received.AddDays(30),
    };

    /// <summary>NZ "working day" (Privacy Act 2020 s 7): not a weekend, a national public holiday (Mondayised) or 25 Dec–15 Jan.</summary>
    public static bool IsNzWorkingDay(DateOnly d)
    {
        if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return false;
        if ((d.Month == 12 && d.Day >= 25) || (d.Month == 1 && d.Day <= 15)) return false;
        return !NzHolidays(d.Year).Contains(d);
    }

    public static DateOnly AddNzWorkingDays(DateOnly start, int days)
    {
        var d = start;
        while (days > 0) { d = d.AddDays(1); if (IsNzWorkingDay(d)) days--; }
        return d;
    }

    /// <summary>National public holidays that can fall outside 25 Dec–15 Jan (Matariki and regional anniversary days not included).</summary>
    public static HashSet<DateOnly> NzHolidays(int year)
    {
        static DateOnly Mondayise(DateOnly d) => d.DayOfWeek switch { DayOfWeek.Saturday => d.AddDays(2), DayOfWeek.Sunday => d.AddDays(1), _ => d };
        static DateOnly NthMonday(int y, int m, int n) { var d = new DateOnly(y, m, 1); while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1); return d.AddDays(7 * (n - 1)); }
        var easter = EasterSunday(year);
        return
        [
            Mondayise(new DateOnly(year, 2, 6)),   // Waitangi Day
            Mondayise(new DateOnly(year, 4, 25)),  // ANZAC Day
            easter.AddDays(-2), easter.AddDays(1), // Good Friday, Easter Monday
            NthMonday(year, 6, 1),                 // King's Birthday
            NthMonday(year, 10, 4),                // Labour Day
        ];
    }

    /// <summary>Western Easter Sunday (anonymous Gregorian algorithm).</summary>
    public static DateOnly EasterSunday(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = ((19 * a) + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + (2 * e) + (2 * i) - h - k) % 7, m = (a + (11 * h) + (22 * l)) / 451;
        var month = (h + l - (7 * m) + 114) / 31; var day = ((h + l - (7 * m) + 114) % 31) + 1;
        return new DateOnly(y, month, day);
    }
}
