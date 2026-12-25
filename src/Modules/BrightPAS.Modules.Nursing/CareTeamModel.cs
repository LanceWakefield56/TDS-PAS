namespace BrightPAS.Modules.Nursing;

// ------------------------------------------------------------------ allied health and specialist nurse registers (0.39.0)
/// <summary>Choices for CareService.Discipline and CareServiceInput.Discipline.</summary>
public enum CareDiscipline { AlliedHealth = 1, SpecialistNurse = 2 }
/// <summary>Choices for CareReferral.Priority and ReferralInput.Priority.</summary>
public enum CarePriority { Routine = 1, Soon = 2, Urgent = 3 }
/// <summary>Choices for CareReferral.Status.</summary>
public enum CareReferralStatus { Waiting = 1, Seeing = 2, Closed = 3, Declined = 4 }

/// <summary>A service patients are referred to: physiotherapy, occupational therapy, dietitian, social work (allied health); stoma, wound care,
/// pain, diabetes, infection prevention (specialist nurses). <see cref="SiteId"/> blank = every campus.</summary>
public sealed class CareService
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public CareDiscipline Discipline { get; set; }
    /// <summary>Kinds of contact recorded, comma separated (e.g. "Assessment,Treatment,Education,Review,Group session").</summary>
    public string? Activities { get; set; }
    public Guid? SiteId { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A patient referred to a service (optionally for one episode). Waiting → being seen → closed (or declined with a reason).</summary>
public sealed class CareReferral
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public CarePriority Priority { get; set; } = CarePriority.Routine;
    public string Reason { get; set; } = "";
    public DateTimeOffset ReferredAt { get; set; }
    public string ReferredBy { get; set; } = "";
    public CareReferralStatus Status { get; set; } = CareReferralStatus.Waiting;
    public string? AssignedTo { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
    public string? Outcome { get; set; }
}

/// <summary>One contact (intervention): who, what, how long, consumables used, or why it could not be done. A group session has no single patient.</summary>
public sealed class CareIntervention
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceId { get; set; }
    public Guid? ReferralId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? SiteId { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>What was done.</summary>
    public string Activity { get; set; } = "";
    public int Minutes { get; set; }
    /// <summary>Patients seen together.</summary>
    public int GroupSize { get; set; } = 1;
    /// <summary>True when it was done.</summary>
    public bool Completed { get; set; } = true;
    /// <summary>Why it was not done.</summary>
    public string? NotDoneReason { get; set; }
    /// <summary>Items used.</summary>
    public string? Consumables { get; set; }
    /// <summary>Cost of the items used.</summary>
    public decimal? ConsumablesCost { get; set; }
    public string? Notes { get; set; }
    public string Clinician { get; set; } = "";
    public DateTimeOffset RecordedAt { get; set; }
}
