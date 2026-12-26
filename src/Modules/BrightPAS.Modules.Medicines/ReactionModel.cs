namespace BrightPAS.Modules.Medicines;

// Reaction reports (0.93.0, ADR 0110): suspected adverse reactions to medicines and vaccines in ordinary care, reported to Medsafe (CARM).
// Trial participants are different: their events, clocks and CIOMS form are in Modules.Studies (trialsafety).

/// <summary>Draft: being written. Sent: at least one report has gone. Closed: decided not to report, with a reason.</summary>
public enum ReactionStatus { Draft = 1, Sent = 2, Closed = 3 }

/// <summary>How the patient is now, in the choices of the CARM form.</summary>
public enum ReactionOutcome { Unknown = 0, Recovered = 1, Recovering = 2, NotRecovered = 3, RecoveredWithSequelae = 4, Fatal = 5 }

/// <summary>Why the reaction is serious (several can apply), as on the CARM form. None = not serious. Stored as the sum of the values.</summary>
[Flags]
public enum ReactionSeriousness { None = 0, Death = 1, LifeThreatening = 2, Hospital = 4, Disabling = 8, BirthDefect = 16, OtherImportant = 32 }

/// <summary>What part a medicine played, in Medsafe's three roles.</summary>
public enum ReactionMedicineRole { Suspect = 1, Concomitant = 2, Interacting = 3 }

/// <summary>How a report went to Medsafe. Email is sent by BrightPAS; the others are recorded by the person who sent it.</summary>
public enum ReactionSendMethod { Email = 1, OwnEmail = 2, WebForm = 3, Post = 4 }

/// <summary>
/// A suspected reaction to a medicine or vaccine in one patient, and the report made from it. After the first report has gone it can still be
/// changed; <see cref="ChangedSinceSent"/> then shows that a follow-up report is due.
/// </summary>
public sealed class ReactionReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Our number, RR00001. It goes on the report so Medsafe can quote it back.</summary>
    public string Number { get; set; } = "";
    public Guid PatientId { get; set; }
    public ReactionStatus Status { get; set; } = ReactionStatus.Draft;
    /// <summary>The reaction in a few words, e.g. "Widespread itchy rash". Medsafe's web form takes 250 characters.</summary>
    public string Reaction { get; set; } = "";
    /// <summary>What happened, tests and treatment.</summary>
    public string? Description { get; set; }
    /// <summary>Day the reaction started.</summary>
    public DateOnly StartedOn { get; set; }
    /// <summary>Day the reaction stopped, when it has.</summary>
    public DateOnly? StoppedOn { get; set; }
    /// <summary>How the patient is now; see the values.</summary>
    public ReactionOutcome Outcome { get; set; }
    /// <summary>Why it is serious: the sum of the values, 0 = not serious.</summary>
    public ReactionSeriousness Seriousness { get; set; }
    /// <summary>The important medical condition, when "other" is ticked.</summary>
    public string? SeriousOther { get; set; }
    /// <summary>Pregnant at the time; empty = not known or does not apply.</summary>
    public bool? Pregnant { get; set; }
    /// <summary>First day of the last period, when pregnant.</summary>
    public DateOnly? LastPeriodOn { get; set; }
    /// <summary>Weight in kg.</summary>
    public decimal? WeightKg { get; set; }
    /// <summary>Height in cm.</summary>
    public int? HeightCm { get; set; }
    /// <summary>Allergies, other illnesses, kidney or liver disease, and what happened if the medicine was given again.</summary>
    public string? OtherInformation { get; set; }
    /// <summary>True puts the patient's NHI on the report. Otherwise it shows initials and our number only.</summary>
    public bool IncludeNhi { get; set; }
    /// <summary>Who is reporting: the person Medsafe can ask.</summary>
    public string ReporterName { get; set; } = "";
    /// <summary>Doctor, nurse, pharmacist and so on.</summary>
    public string ReporterProfession { get; set; } = "";
    /// <summary>Reporter's phone.</summary>
    public string? ReporterPhone { get; set; }
    /// <summary>Reporter's email. A phone or an email is needed before sending.</summary>
    public string? ReporterEmail { get; set; }
    /// <summary>The number Medsafe gave the report. Follow-up reports quote it.</summary>
    public string? MedsafeReference { get; set; }
    /// <summary>The allergy alert made from this report on the patient's record.</summary>
    public Guid? AlertId { get; set; }
    /// <summary>Why it was closed without a report.</summary>
    public string? ClosedReason { get; set; }
    /// <summary>True when something on the report changed after it was last sent: a follow-up report is due.</summary>
    public bool ChangedSinceSent { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public List<ReactionMedicine> Medicines { get; set; } = [];
    public List<ReactionSend> Sends { get; set; } = [];
}

/// <summary>A medicine or vaccine on a reaction report. At least one must be a suspect.</summary>
public sealed class ReactionMedicine
{
    public Guid ReportId { get; set; }
    public int Sequence { get; set; }
    /// <summary>Medicine or vaccine, with the brand when known.</summary>
    public string Name { get; set; } = "";
    /// <summary>True for a vaccine: Medsafe then needs the batch number.</summary>
    public bool IsVaccine { get; set; }
    /// <summary>What part it played; see the values.</summary>
    public ReactionMedicineRole Role { get; set; } = ReactionMedicineRole.Suspect;
    /// <summary>Batch number.</summary>
    public string? Batch { get; set; }
    /// <summary>Strength and how often.</summary>
    public string? Dose { get; set; }
    public string? Route { get; set; }
    /// <summary>First day it was taken.</summary>
    public DateOnly? StartedOn { get; set; }
    /// <summary>Last day it was taken; empty = still taking it or not known.</summary>
    public DateOnly? StoppedOn { get; set; }
    /// <summary>What it was for.</summary>
    public string? Indication { get; set; }
}

/// <summary>One report that went to Medsafe: the first or a follow-up. Rows are never changed or deleted.</summary>
public sealed class ReactionSend
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReportId { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public string SentBy { get; set; } = "";
    /// <summary>How it went; see the values.</summary>
    public ReactionSendMethod Method { get; set; }
    /// <summary>The address it was emailed to.</summary>
    public string? Recipient { get; set; }
    /// <summary>True for every report after the first.</summary>
    public bool FollowUp { get; set; }
}

/// <summary>The next reaction report number (one row).</summary>
public sealed class ReactionCounter
{
    public int Id { get; set; } = 1;
    /// <summary>The next number to give out.</summary>
    public int Next { get; set; } = 1;
}
