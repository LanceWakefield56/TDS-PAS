using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.AgedCare;

// Aged care and rehabilitation (0.91.0, ADR 0108). Two licences: "agedcare" (residents, interRAI due dates and results, care plans) and
// "rehab" (episodes, goals with goal attainment scaling, therapy, team meetings, outcomes).
// interRAI instruments and the FIM are licensed works: BrightPAS holds no questions, item wording, item codes or scoring. It keeps the
// dates, who assessed, and the results that the licensed system worked out.

/// <summary>The Aged care module. Residents and their level of care, when each interRAI assessment is due, results brought in from the licensed interRAI system, and care plans with reviews.</summary>
public sealed class AgedCareModule : IPasModule
{
    public const string Id = "agedcare";
    public ModuleManifest Manifest { get; } = new(Id, "Aged care", typeof(AgedCareModule).Assembly.GetName().Version ?? new Version(0, 0), AgeDbContext.Schema, [],
        "Residents and their level of care, when each interRAI assessment is due, results brought in from the licensed interRAI system, and care plans with reviews.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AgeDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, AgeDbContext.Schema));
        services.AddScoped<AgedCareService>();
    }
}

/// <summary>The Rehabilitation module. Rehabilitation episodes, the patient's own goals scored with goal attainment scaling, therapy sessions, outcome measures, team meetings and an outcomes report.</summary>
public sealed class RehabModule : IPasModule
{
    public const string Id = "rehab";
    public ModuleManifest Manifest { get; } = new(Id, "Rehabilitation", typeof(RehabModule).Assembly.GetName().Version ?? new Version(0, 0), RehDbContext.Schema, [],
        "Rehabilitation episodes, the patient's own goals scored with goal attainment scaling, therapy sessions, outcome measures, team meetings and an outcomes report.");
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RehDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RehDbContext.Schema));
        services.AddScoped<RehabService>();
    }
}

// ------------------------------------------------------------------ aged care
/// <summary>Choices for Resident.Level, LevelChange.From, LevelChange.To and others.</summary>
public enum CareLevel { RestHome = 1, Hospital = 2, Dementia = 3, Psychogeriatric = 4, ShortStay = 5 }
/// <summary>Choices for Resident.Funding and ResidentEdit.Funding.</summary>
public enum ResidentFunding { Subsidised = 1, Private = 2, Acc = 3, YoungerDisabled = 4, Respite = 5, Other = 6 }
/// <summary>Choices for Resident.Status.</summary>
public enum ResidentStatus { Current = 1, Left = 2 }
/// <summary>Choices for Resident.LeftReason and LeaveEdit.Reason.</summary>
public enum LeftReason { Home = 1, OtherFacility = 2, PublicHospital = 3, Died = 4, Other = 5 }
/// <summary>Which interRAI instrument was used (names only). LTCF is the one used in long-term care.</summary>
public enum InterRaiKind { LongTermCare = 1, HomeCare = 2, ContactAssessment = 3, CommunityHealth = 4, PalliativeCare = 5 }
/// <summary>Choices for Assessment.Reason and AssessmentEdit.Reason.</summary>
public enum AssessmentReason { Admission = 1, Routine = 2, ChangeInCondition = 3, Leaving = 4, BeforeAdmission = 5 }
/// <summary>Choices for CarePlan.Status.</summary>
public enum PlanStatus { Draft = 1, Active = 2, Replaced = 3 }
/// <summary>Choices for CarePlan.Kind and PlanEdit.Kind.</summary>
public enum PlanKind { Initial = 1, LongTerm = 2 }

/// <summary>A person living in aged residential care, with the level of care and who pays.</summary>
public sealed class Resident
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Room name or number.</summary>
    public string? Room { get; set; }
    /// <summary>Level of care; see the values.</summary>
    public CareLevel Level { get; set; }
    /// <summary>Who pays; see the values.</summary>
    public ResidentFunding Funding { get; set; }
    /// <summary>Reference from the needs assessment service (NASC).</summary>
    public string? NascReference { get; set; }
    public DateOnly AdmittedOn { get; set; }
    /// <summary>Date the admission agreement was signed.</summary>
    public DateOnly? AgreementSignedOn { get; set; }
    /// <summary>Usual doctor.</summary>
    public string? Doctor { get; set; }
    /// <summary>Enduring power of attorney or welfare guardian, and whether it is in force.</summary>
    public string? Attorney { get; set; }
    /// <summary>True when the enduring power of attorney is in force.</summary>
    public bool AttorneyActive { get; set; }
    public ResidentStatus Status { get; set; } = ResidentStatus.Current;
    public DateOnly? LeftOn { get; set; }
    /// <summary>Why the resident left.</summary>
    public LeftReason? LeftReason { get; set; }
    /// <summary>A significant change in condition, waiting for a new assessment.</summary>
    public DateOnly? ChangeOn { get; set; }
    public string? ChangeNote { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A resident's move from one level of care to another.</summary>
public sealed class LevelChange
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ResidentId { get; set; }
    public CareLevel From { get; set; }
    public CareLevel To { get; set; }
    public DateOnly On { get; set; }
    /// <summary>Reference from the needs assessment service (NASC).</summary>
    public string? NascReference { get; set; }
    public required string Reason { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>One interRAI assessment of a resident: date, assessor and the results reported by the licensed system. No interRAI questions or scoring are stored.</summary>
public sealed class Assessment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ResidentId { get; set; }
    public InterRaiKind Kind { get; set; }
    public AssessmentReason Reason { get; set; }
    public DateOnly AssessedOn { get; set; }
    /// <summary>Person who did the assessment.</summary>
    public required string Assessor { get; set; }
    /// <summary>The assessment's own reference in the licensed interRAI system.</summary>
    public string? Reference { get; set; }
    /// <summary>Short summary written by the assessor.</summary>
    public string? Summary { get; set; }
    /// <summary>True when it came from a file, false when typed.</summary>
    public bool Imported { get; set; }
    public List<AssessmentResult> Results { get; set; } = [];
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>One result as the licensed system reported it: a scale and its score, or an area flagged for the care plan.</summary>
public sealed class AssessmentResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssessmentId { get; set; }
    public required string Name { get; set; }
    /// <summary>Score exactly as the licensed system reported it.</summary>
    public string? Score { get; set; }
    /// <summary>The licensed system flagged this area, so the care plan should cover it.</summary>
    public bool Flagged { get; set; }
}

/// <summary>A version of a resident's care plan. A new version replaces the signed one; signed versions are never edited.</summary>
public sealed class CarePlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ResidentId { get; set; }
    public PlanKind Kind { get; set; }
    public int Version { get; set; }
    public PlanStatus Status { get; set; } = PlanStatus.Draft;
    /// <summary>The assessment the plan is based on.</summary>
    public Guid? AssessmentId { get; set; }
    /// <summary>What matters to the resident, in their words.</summary>
    public string? AboutMe { get; set; }
    /// <summary>Family or whānau who took part.</summary>
    public string? FamilyInvolved { get; set; }
    public DateOnly? SignedOn { get; set; }
    public string? SignedBy { get; set; }
    public DateOnly? ReviewDue { get; set; }
    public List<CarePlanItem> Items { get; set; } = [];
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>One need in a resident's care plan with its goal and the support to give.</summary>
public sealed class CarePlanItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlanId { get; set; }
    public int Order { get; set; }
    /// <summary>What the resident needs.</summary>
    public required string Need { get; set; }
    /// <summary>What the plan aims for.</summary>
    public required string Goal { get; set; }
    /// <summary>What staff do to help.</summary>
    public required string Support { get; set; }
    /// <summary>The flagged assessment result this answers, if any.</summary>
    public string? FromResult { get; set; }
}

/// <summary>A review of a care plan and when the next is due.</summary>
public sealed class PlanReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlanId { get; set; }
    public DateOnly On { get; set; }
    public required string Outcome { get; set; }
    /// <summary>Family or whānau who took part.</summary>
    public string? FamilyInvolved { get; set; }
    public DateOnly NextDue { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>One setting of the Aged care module: a name and its value.</summary>
public sealed class AgeSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }
/// <summary>The next reference number of the Aged care module (one row).</summary>
public sealed class AgeCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Aged care module and how they are stored (keys, lengths, indexes).</summary>
public sealed class AgeDbContext(DbContextOptions<AgeDbContext> options) : DbContext(options)
{
    public const string Schema = "age";
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<LevelChange> LevelChanges => Set<LevelChange>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<AssessmentResult> Results => Set<AssessmentResult>();
    public DbSet<CarePlan> Plans => Set<CarePlan>();
    public DbSet<CarePlanItem> PlanItems => Set<CarePlanItem>();
    public DbSet<PlanReview> Reviews => Set<PlanReview>();
    public DbSet<AgeSetting> Settings => Set<AgeSetting>();
    public DbSet<AgeCounter> Counter => Set<AgeCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AcDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Resident>(e =>
        {
            e.ToTable("Residents"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => x.Status);
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.Room).HasMaxLength(40); e.Property(x => x.NascReference).HasMaxLength(60);
            e.Property(x => x.ChangeNote).HasMaxLength(500);
        });
        b.Entity<LevelChange>(e =>
        {
            e.ToTable("LevelChanges"); e.HasIndex(x => x.ResidentId); e.Property(x => x.Reason).HasMaxLength(500); e.Property(x => x.NascReference).HasMaxLength(60);
            e.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Assessment>(e =>
        {
            e.ToTable("Assessments"); e.HasIndex(x => new { x.ResidentId, x.AssessedOn }); e.Property(x => x.Reference).HasMaxLength(60); e.Property(x => x.Summary).HasMaxLength(2000);
            e.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Results).WithOne().HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<AssessmentResult>(e => { e.ToTable("AssessmentResults"); e.Property(x => x.Name).HasMaxLength(120); e.Property(x => x.Score).HasMaxLength(40); });
        b.Entity<CarePlan>(e =>
        {
            e.ToTable("CarePlans"); e.HasIndex(x => new { x.ResidentId, x.Version }).IsUnique(); e.Property(x => x.AboutMe).HasMaxLength(2000); e.Property(x => x.FamilyInvolved).HasMaxLength(500);
            e.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<CarePlanItem>(e =>
        {
            e.ToTable("CarePlanItems"); e.Property(x => x.Need).HasMaxLength(500); e.Property(x => x.Goal).HasMaxLength(500); e.Property(x => x.Support).HasMaxLength(2000);
            e.Property(x => x.FromResult).HasMaxLength(120);
        });
        b.Entity<PlanReview>(e =>
        {
            e.ToTable("PlanReviews"); e.HasIndex(x => x.PlanId); e.Property(x => x.Outcome).HasMaxLength(2000); e.Property(x => x.FamilyInvolved).HasMaxLength(500);
            e.HasOne<CarePlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<AgeSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); e.Property(x => x.Value).HasMaxLength(500); });
        b.Entity<AgeCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new AgeCounter { Id = 1, Next = 1 }); });
    }
}

// ------------------------------------------------------------------ rehabilitation
/// <summary>Choices for RehabEpisode.Setting and EpisodeEdit.Setting.</summary>
public enum RehabSetting { Inpatient = 1, DayProgramme = 2, Community = 3 }
/// <summary>Choices for RehabEpisode.Condition and EpisodeEdit.Condition.</summary>
public enum RehabCondition { Stroke = 1, BrainInjury = 2, SpinalCord = 3, Neurological = 4, Amputation = 5, Fracture = 6, JointReplacement = 7, Cardiac = 8, Respiratory = 9, Pain = 10, Reconditioning = 11, Other = 12 }
/// <summary>Choices for RehabEpisode.Funder and EpisodeEdit.Funder.</summary>
public enum RehabFunder { HealthNz = 1, Acc = 2, Insurer = 3, Private = 4, Other = 5 }
/// <summary>Choices for RehabEpisode.LivedBefore, RehabEpisode.WentTo, EpisodeEdit.LivedBefore and others.</summary>
public enum LivingPlace { OwnHome = 1, WithFamily = 2, RetirementVillage = 3, RestHome = 4, AgedCareHospital = 5, OtherHospital = 6, Other = 7, Died = 8 }
/// <summary>Choices for RehabEpisode.Status.</summary>
public enum EpisodeStatus { Active = 1, Ended = 2 }
/// <summary>Choices for RehabGoal.Lead, TherapySession.Discipline, GoalEdit.Lead and others.</summary>
public enum Discipline { Physiotherapy = 1, OccupationalTherapy = 2, SpeechLanguage = 3, Nursing = 4, Medical = 5, SocialWork = 6, Psychology = 7, Dietetics = 8, Prosthetics = 9, KaiawhinaOrAide = 10 }
/// <summary>Choices for RehabGoal.Area and GoalEdit.Area.</summary>
public enum GoalArea { Moving = 1, SelfCare = 2, Communication = 3, ThinkingAndMemory = 4, HomeAndCommunity = 5, WorkOrStudy = 6, WellbeingAndCulture = 7, Other = 8 }
/// <summary>Choices for TherapySession.Outcome and SessionEdit.Outcome.</summary>
public enum SessionOutcome { Done = 1, PatientUnwell = 2, PatientDeclined = 3, NoTherapist = 4, Other = 5 }
/// <summary>Choices for RehabMeasure.Point and MeasureEdit.Point.</summary>
public enum MeasurePoint { Start = 1, Progress = 2, End = 3 }
/// <summary>Outcome measures kept as a single number. The two FIM totals are typed in from an accredited assessor's own score sheet.</summary>
public enum MeasureKind { FimMotorTotal = 1, FimCognitiveTotal = 2, TimedUpAndGo = 3, TenMetreWalk = 4, SixMinuteWalk = 5, GripStrength = 6, PainScore = 7 }

/// <summary>A period of rehabilitation from start to outcome.</summary>
public sealed class RehabEpisode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Number { get; set; }
    public Guid PatientId { get; set; }
    /// <summary>Inpatient, day or home; see the values.</summary>
    public RehabSetting Setting { get; set; }
    /// <summary>Main reason for rehabilitation.</summary>
    public RehabCondition Condition { get; set; }
    /// <summary>Diagnosis.</summary>
    public string? Diagnosis { get; set; }
    /// <summary>Date the illness or injury happened.</summary>
    public DateOnly? OnsetOn { get; set; }
    public DateOnly? ReferredOn { get; set; }
    public DateOnly StartedOn { get; set; }
    /// <summary>Planned end date.</summary>
    public DateOnly? PlannedEnd { get; set; }
    /// <summary>Clinician in charge.</summary>
    public required string LeadClinician { get; set; }
    /// <summary>Who pays; see the values.</summary>
    public RehabFunder Funder { get; set; }
    /// <summary>The funder's reference.</summary>
    public string? FunderReference { get; set; }
    /// <summary>Where the patient lived before.</summary>
    public LivingPlace LivedBefore { get; set; }
    /// <summary>Therapy minutes planned for a week, all disciplines together (0 = no target).</summary>
    public int WeeklyMinutes { get; set; }
    public EpisodeStatus Status { get; set; } = EpisodeStatus.Active;
    public DateOnly? EndedOn { get; set; }
    /// <summary>Where the patient went afterwards.</summary>
    public LivingPlace? WentTo { get; set; }
    /// <summary>Summary at the end.</summary>
    public string? EndSummary { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A goal the patient set, scored with goal attainment scaling.</summary>
public sealed class RehabGoal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    /// <summary>Part of life it is about.</summary>
    public GoalArea Area { get; set; }
    /// <summary>What matters, in the patient's own words.</summary>
    public required string OwnWords { get; set; }
    /// <summary>The goal the team agreed: specific, measurable and dated.</summary>
    public required string Goal { get; set; }
    /// <summary>Date to reach it by.</summary>
    public DateOnly TargetOn { get; set; }
    /// <summary>Therapist responsible.</summary>
    public Discipline Lead { get; set; }
    /// <summary>0 to 3. Weight = importance × difficulty; when either is 0 the goal counts as 1.</summary>
    public int Importance { get; set; }
    /// <summary>How hard it is, used as a weight.</summary>
    public int Difficulty { get; set; }
    /// <summary>Goal attainment scale: −2 (much less than expected) to +2 (much more than expected); 0 is the expected level.</summary>
    public int Baseline { get; set; }
    /// <summary>Latest score.</summary>
    public int? Current { get; set; }
    public DateOnly? ScoredOn { get; set; }
    /// <summary>True when the goal was given up.</summary>
    public bool Stopped { get; set; }
    /// <summary>Why it was given up.</summary>
    public string? StopReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}

/// <summary>A score of a goal at one point in time.</summary>
public sealed class GoalScore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GoalId { get; set; }
    public DateOnly On { get; set; }
    /// <summary>Goal attainment score, −2 to +2.</summary>
    public int Score { get; set; }
    public string? Note { get; set; }
    public required string ScoredBy { get; set; }
}

/// <summary>One therapy session.</summary>
public sealed class TherapySession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    public DateOnly On { get; set; }
    /// <summary>Profession; see the values.</summary>
    public Discipline Discipline { get; set; }
    public int Minutes { get; set; }
    public SessionOutcome Outcome { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>An outcome measure taken at one point in the episode. Totals only; licensed item wording is not stored.</summary>
public sealed class RehabMeasure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    public MeasureKind Kind { get; set; }
    /// <summary>Start, middle or end; see the values.</summary>
    public MeasurePoint Point { get; set; }
    public DateOnly On { get; set; }
    public decimal Value { get; set; }
    /// <summary>Person who did the measure.</summary>
    public required string Assessor { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>A rehabilitation team meeting.</summary>
public sealed class TeamMeeting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EpisodeId { get; set; }
    public DateOnly On { get; set; }
    /// <summary>True when family or whānau took part.</summary>
    public bool WithFamily { get; set; }
    /// <summary>Who was there.</summary>
    public required string Present { get; set; }
    public required string Notes { get; set; }
    /// <summary>Date of the next meeting.</summary>
    public DateOnly? NextOn { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>One setting of the Rehabilitation module: a name and its value.</summary>
public sealed class RehSetting { public required string Key { get; set; } public required string Value { get; set; } public DateTimeOffset UpdatedAt { get; set; } public string? UpdatedBy { get; set; } }
/// <summary>The next reference number of the Rehabilitation module (one row).</summary>
public sealed class RehCounter { public int Id { get; set; } = 1; public int Next { get; set; } = 1; }

/// <summary>Database tables of the Rehabilitation module and how they are stored (keys, lengths, indexes).</summary>
public sealed class RehDbContext(DbContextOptions<RehDbContext> options) : DbContext(options)
{
    public const string Schema = "reh";
    public DbSet<RehabEpisode> Episodes => Set<RehabEpisode>();
    public DbSet<RehabGoal> Goals => Set<RehabGoal>();
    public DbSet<GoalScore> Scores => Set<GoalScore>();
    public DbSet<TherapySession> Sessions => Set<TherapySession>();
    public DbSet<RehabMeasure> Measures => Set<RehabMeasure>();
    public DbSet<TeamMeeting> Meetings => Set<TeamMeeting>();
    public DbSet<RehSetting> Settings => Set<RehSetting>();
    public DbSet<RehCounter> Counter => Set<RehCounter>();
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => AcDb.Conventions(Database, c);
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<RehabEpisode>(e =>
        {
            e.ToTable("Episodes"); e.HasIndex(x => x.Number).IsUnique(); e.HasIndex(x => x.PatientId); e.HasIndex(x => new { x.Status, x.EndedOn });
            e.Property(x => x.Number).HasMaxLength(20); e.Property(x => x.FunderReference).HasMaxLength(60); e.Property(x => x.EndSummary).HasMaxLength(2000);
        });
        b.Entity<RehabGoal>(e =>
        {
            e.ToTable("Goals"); e.HasIndex(x => x.EpisodeId); e.Property(x => x.OwnWords).HasMaxLength(500); e.Property(x => x.Goal).HasMaxLength(500); e.Property(x => x.StopReason).HasMaxLength(500);
            e.HasOne<RehabEpisode>().WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<GoalScore>(e =>
        {
            e.ToTable("GoalScores"); e.HasIndex(x => new { x.GoalId, x.On }); e.Property(x => x.Note).HasMaxLength(500);
            e.HasOne<RehabGoal>().WithMany().HasForeignKey(x => x.GoalId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<TherapySession>(e =>
        {
            e.ToTable("Sessions"); e.HasIndex(x => new { x.EpisodeId, x.On }); e.Property(x => x.Note).HasMaxLength(1000);
            e.HasOne<RehabEpisode>().WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<RehabMeasure>(e =>
        {
            e.ToTable("Measures"); e.HasIndex(x => new { x.EpisodeId, x.Kind, x.On }); e.Property(x => x.Value).HasPrecision(8, 2);
            e.HasOne<RehabEpisode>().WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<TeamMeeting>(e =>
        {
            e.ToTable("Meetings"); e.HasIndex(x => new { x.EpisodeId, x.On }); e.Property(x => x.Present).HasMaxLength(500); e.Property(x => x.Notes).HasMaxLength(4000);
            e.HasOne<RehabEpisode>().WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<RehSetting>(e => { e.ToTable("Settings"); e.HasKey(x => x.Key); e.Property(x => x.Key).HasMaxLength(60); e.Property(x => x.Value).HasMaxLength(500); });
        b.Entity<RehCounter>(e => { e.ToTable("Counter"); e.Property(x => x.Id).ValueGeneratedNever(); e.HasData(new RehCounter { Id = 1, Next = 1 }); });
    }
}

/// <summary>Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server.</summary>
internal static class AcDb
{
    public static void Conventions(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db, ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(200);
        foreach (var t in new[] { typeof(CareLevel), typeof(ResidentFunding), typeof(ResidentStatus), typeof(LeftReason), typeof(InterRaiKind), typeof(AssessmentReason), typeof(PlanStatus),
            typeof(PlanKind), typeof(RehabSetting), typeof(RehabCondition), typeof(RehabFunder), typeof(LivingPlace), typeof(EpisodeStatus), typeof(Discipline), typeof(GoalArea),
            typeof(SessionOutcome), typeof(MeasurePoint), typeof(MeasureKind) })
            c.Properties(t).HaveConversion<string>().HaveMaxLength(30);
        if (db.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            c.Properties<decimal>().HaveConversion<double>();
        }
    }

    public static DbContextOptions<T> Design<T>(string schema) where T : DbContext => new DbContextOptionsBuilder<T>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true", s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
}

/// <summary>Lets the dotnet ef tool create AgeDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class AgeDbContextFactory : IDesignTimeDbContextFactory<AgeDbContext> { public AgeDbContext CreateDbContext(string[] args) => new(AcDb.Design<AgeDbContext>(AgeDbContext.Schema)); }
/// <summary>Lets the dotnet ef tool create RehDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RehDbContextFactory : IDesignTimeDbContextFactory<RehDbContext> { public RehDbContext CreateDbContext(string[] args) => new(AcDb.Design<RehDbContext>(RehDbContext.Schema)); }
