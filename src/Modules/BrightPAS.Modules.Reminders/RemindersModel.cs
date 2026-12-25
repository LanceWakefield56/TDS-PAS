using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Modules;

namespace BrightPAS.Modules.Reminders;

/// <summary>The SMS &amp; email reminders module. Booking confirmations, reminders, questionnaire links and two-way SMS replies.</summary>
public sealed class RemindersModule : IPasModule
{
    public const string Id = "reminders";
    public ModuleManifest Manifest { get; } = new(Id, "SMS & email reminders", typeof(RemindersModule).Assembly.GetName().Version ?? new Version(0, 0),
        RemindersDbContext.Schema, ["patients", "theatre"], "Booking confirmations, reminders, questionnaire links and two-way SMS replies.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<RemindersDbContext>((sp, o) => sp.GetRequiredService<PasDatabaseOptions>().Configure(o, RemindersDbContext.Schema));
        services.AddHttpClient(ModicaGateway.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient(GenericHttpGateway.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddScoped<ISmsGateway, ModicaGateway>();
        services.AddScoped<ISmsGateway, GenericHttpGateway>();
        services.AddScoped<ISmsGateway, TestSmsGateway>();
        services.AddScoped<IEmailGateway, SmtpEmailGateway>();
        services.AddScoped<IEmailGateway, TestEmailGateway>();
        services.AddScoped<ReminderService>();
    }
}

/// <summary>SMS vendor. Modica is the TDS default (spec 6); others can be chosen in Setup or on the settings screen without code changes.</summary>
public enum SmsProvider { Modica = 1, GenericHttp = 2, TestOutbox = 3, Off = 4 }
/// <summary>Choices for SmtpEmailGateway.Provider, TestEmailGateway.Provider, ReminderDefaults.EmailProvider and others.</summary>
public enum EmailProvider { Smtp = 1, TestOutbox = 2, Off = 3 }
/// <summary>Choices for MessageTemplate.Channel, OptOut.Channel, OutboundMessage.Channel.</summary>
public enum Channel { Sms = 1, Email = 2 }
/// <summary>Choices for MessageTemplate.Kind and OutboundMessage.Kind.</summary>
public enum MessageKind { BookingConfirmation = 1, DayBeforeReminder = 2, FormLink = 3, ReplyConfirmed = 4, ReplyCancelRequested = 5, OptOutConfirmed = 6, Test = 7, PortalLink = 8, FollowUpCheckIn = 9, ConsentLink = 10, PaymentLink = 11, Statement = 12, OverdueReminder = 13, PlanInstalment = 14, Campaign = 15 }
/// <summary>Choices for OutboundMessage.Status.</summary>
public enum MessageStatus { Queued = 1, Sending = 2, Sent = 3, Delivered = 4, Failed = 5, Cancelled = 6, Suppressed = 7 }
/// <summary>Choices for InboundMessage.Meaning.</summary>
public enum ReplyMeaning { Confirm = 1, Cancel = 2, OptOut = 3, OptIn = 4, Unknown = 5 }
/// <summary>Choices for InboundMessage.Status.</summary>
public enum ReplyStatus { New = 1, Handled = 2 }

/// <summary>Single settings row (Id 1). Secrets are stored encrypted with <see cref="ISecretProtector"/> and never returned to the browser.</summary>
public sealed class ReminderSettings
{
    public int Id { get; set; } = 1;
    /// <summary>Service that sends SMS.</summary>
    public SmsProvider SmsProvider { get; set; } = SmsProvider.Modica;
    /// <summary>Service that sends email.</summary>
    public EmailProvider EmailProvider { get; set; } = EmailProvider.Smtp;
    /// <summary>True when bookings are confirmed.</summary>
    public bool SendBookingConfirmation { get; set; } = true;
    /// <summary>Seconds a message sent by a person waits in the outbox (undo possible). Spec 7.19.1 default 2 minutes.</summary>
    public int HoldSeconds { get; set; } = 120;
    /// <summary>Seconds bulk reminders (confirmations, day-before) wait before release. Default 10 minutes.</summary>
    public int BulkHoldSeconds { get; set; } = 600;
    /// <summary>Message kinds (comma separated) that a second person must release before they go.</summary>
    public string? ReviewKinds { get; set; }
    /// <summary>True when a reminder goes out the day before.</summary>
    public bool SendDayBeforeReminder { get; set; } = true;
    /// <summary>True when an email copy is sent too.</summary>
    public bool SendEmailCopies { get; set; } = true;
    /// <summary>Local hour (0–23) from which next-day reminders are sent.</summary>
    public int DayBeforeHour { get; set; } = 14;
    /// <summary>Arrival time shown to patients = planned start minus this many minutes.</summary>
    public int ArrivalLeadMinutes { get; set; } = 60;
    /// <summary>No messages are sent after this time.</summary>
    public TimeOnly QuietStart { get; set; } = new(20, 0);
    /// <summary>Messages start again at this time.</summary>
    public TimeOnly QuietEnd { get; set; } = new(8, 0);
    /// <summary>Name used in messages.</summary>
    public string ClinicName { get; set; } = "Tasman Day Surgery";
    /// <summary>Phone number used in messages.</summary>
    public string ClinicPhone { get; set; } = "";
    /// <summary>Only bookings created after this moment get automatic confirmations (so switching on does not message every existing booking).</summary>
    public DateTimeOffset ConfirmationsFrom { get; set; }

    // Modica REST gateway (default vendor)
    /// <summary>Web address of Modica.</summary>
    public string ModicaBaseUrl { get; set; } = ModicaGateway.DefaultBaseUrl;
    /// <summary>Modica application name.</summary>
    public string? ModicaApplication { get; set; }
    /// <summary>Modica password, encrypted.</summary>
    public string? ModicaPasswordProtected { get; set; }
    /// <summary>Sender name shown on the SMS.</summary>
    public string? ModicaMask { get; set; }

    // Any other HTTP SMS vendor: POST JSON built from a template.
    /// <summary>Web address of another SMS service.</summary>
    public string? GenericUrl { get; set; }
    /// <summary>Name of the sign-in header.</summary>
    public string? GenericAuthHeader { get; set; } = "Authorization";
    /// <summary>Value of the sign-in header, encrypted.</summary>
    public string? GenericAuthValueProtected { get; set; }
    /// <summary>Shape of the request to the service.</summary>
    public string GenericBodyTemplate { get; set; } = """{"to":"{to}","message":"{message}"}""";

    // Email (SMTP relay, e.g. Microsoft 365)
    /// <summary>Mail server.</summary>
    public string? SmtpHost { get; set; }
    /// <summary>Mail server port.</summary>
    public int SmtpPort { get; set; } = 587;
    /// <summary>True when the mail link is encrypted.</summary>
    public bool SmtpStartTls { get; set; } = true;
    /// <summary>Mail server user.</summary>
    public string? SmtpUser { get; set; }
    /// <summary>Mail server password, encrypted.</summary>
    public string? SmtpPasswordProtected { get; set; }
    /// <summary>Sender email address.</summary>
    public string? FromAddress { get; set; }
    /// <summary>Sender name.</summary>
    public string FromName { get; set; } = "Tasman Day Surgery";

    /// <summary>Secret part of the vendor callback URLs (replies and delivery receipts).</summary>
    public string? WebhookKeyProtected { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>The wording of a kind of message.</summary>
public sealed class MessageTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public MessageKind Kind { get; set; }
    public Channel Channel { get; set; }
    /// <summary>"en" or "mi". Te reo Māori templates are written and checked by TDS before they are switched on.</summary>
    public string Language { get; set; } = "en";
    public string? Subject { get; set; }
    public string Body { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Per-patient communication preferences. No row means: SMS and email allowed, English.</summary>
public sealed class ContactPreference
{
    public Guid PatientId { get; set; }
    /// <summary>True when the patient agrees to SMS.</summary>
    public bool AllowSms { get; set; } = true;
    /// <summary>True when the patient agrees to email.</summary>
    public bool AllowEmail { get; set; } = true;
    public string Language { get; set; } = "en";
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>An address (mobile number or email) that must not be messaged (UEMA 2007 unsubscribe).</summary>
public sealed class OptOut
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>SMS or email.</summary>
    public Channel Channel { get; set; }
    public string Address { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string Source { get; set; } = "";
}

/// <summary>An SMS or email to a patient or staff member.</summary>
public sealed class OutboundMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The patient the message is about; null for test messages sent from the settings page (0.12.3).</summary>
    public Guid? PatientId { get; set; }
    public Guid? BookingId { get; set; }
    /// <summary>Date of the appointment it is about.</summary>
    public DateOnly? AppointmentDate { get; set; }
    public MessageKind Kind { get; set; }
    /// <summary>SMS or email.</summary>
    public Channel Channel { get; set; }
    public string Address { get; set; } = "";
    public string? Subject { get; set; }
    public string Body { get; set; } = "";
    /// <summary>Questionnaire links are secrets: removed from the stored text once sent.</summary>
    public string? SecretLink { get; set; }
    public MessageStatus Status { get; set; } = MessageStatus.Queued;
    /// <summary>Staff-triggered messages go straight away; automatic ones wait for the end of quiet hours.</summary>
    public bool IgnoreQuietHours { get; set; }
    /// <summary>Service used to send it.</summary>
    public string? Provider { get; set; }
    /// <summary>The service's message id.</summary>
    public string? ProviderMessageId { get; set; }
    public int Attempts { get; set; }
    /// <summary>When it is tried again.</summary>
    public DateTimeOffset NextAttemptAt { get; set; }
    public string? LastError { get; set; }
    public string? DedupeKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    // 0.25.0 send safety (spec 7.19/7.20): second-person release, recall while held, wrong-recipient correction.
    /// <summary>True when staff must release it first.</summary>
    public bool RequiresRelease { get; set; }
    public string? ReleasedBy { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public string? RecalledBy { get; set; }
    public DateTimeOffset? RecalledAt { get; set; }
    /// <summary>Why it was recalled.</summary>
    public string? RecallReason { get; set; }
    /// <summary>When it was reported as sent to the wrong person.</summary>
    public DateTimeOffset? WrongRecipientAt { get; set; }
    public Guid? CorrectionForId { get; set; }
}

/// <summary>A reply received from a patient.</summary>
public sealed class InboundMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string From { get; set; } = "";
    /// <summary>Text of the reply.</summary>
    public string Body { get; set; } = "";
    public DateTimeOffset ReceivedAt { get; set; }
    /// <summary>Service that received it.</summary>
    public string Provider { get; set; } = "";
    /// <summary>The service's message id.</summary>
    public string? ProviderMessageId { get; set; }
    /// <summary>Id of the message it answers.</summary>
    public string? ReplyToProviderId { get; set; }
    public Guid? MatchedMessageId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? BookingId { get; set; }
    public ReplyMeaning Meaning { get; set; }
    /// <summary>What BrightPAS did with it.</summary>
    public string ActionTaken { get; set; } = "";
    public ReplyStatus Status { get; set; } = ReplyStatus.New;
    public string? HandledBy { get; set; }
    public DateTimeOffset? HandledAt { get; set; }
    public string? Note { get; set; }
}

/// <summary>Database tables of the SMS &amp; email reminders module and how they are stored (keys, lengths, indexes).</summary>
public sealed class RemindersDbContext(DbContextOptions<RemindersDbContext> options) : DbContext(options)
{
    public const string Schema = "reminders";
    public DbSet<ReminderSettings> Settings => Set<ReminderSettings>();
    public DbSet<MessageTemplate> Templates => Set<MessageTemplate>();
    public DbSet<ContactPreference> Preferences => Set<ContactPreference>();
    public DbSet<OptOut> OptOuts => Set<OptOut>();
    public DbSet<OutboundMessage> Messages => Set<OutboundMessage>();
    public DbSet<InboundMessage> Replies => Set<InboundMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            c.Properties<DateTimeOffset>().HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        // 0.10.1: indexes on lookup columns and referential integrity within the schema.
        b.Entity<OutboundMessage>().HasIndex(x => x.BookingId);
        b.Entity<InboundMessage>().HasIndex(x => x.BookingId);
        b.Entity<InboundMessage>().HasIndex(x => x.PatientId);
        b.Entity<InboundMessage>().HasOne<OutboundMessage>().WithMany().HasForeignKey(x => x.MatchedMessageId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<ReminderSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.SmsProvider).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.EmailProvider).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ClinicName).HasMaxLength(100);
            e.Property(x => x.ClinicPhone).HasMaxLength(30);
            e.Property(x => x.ModicaBaseUrl).HasMaxLength(200);
            e.Property(x => x.ModicaApplication).HasMaxLength(100);
            e.Property(x => x.ModicaPasswordProtected).HasMaxLength(1000);
            e.Property(x => x.ModicaMask).HasMaxLength(20);
            e.Property(x => x.GenericUrl).HasMaxLength(300);
            e.Property(x => x.GenericAuthHeader).HasMaxLength(100);
            e.Property(x => x.GenericAuthValueProtected).HasMaxLength(1000);
            e.Property(x => x.GenericBodyTemplate).HasMaxLength(2000);
            e.Property(x => x.SmtpHost).HasMaxLength(200);
            e.Property(x => x.SmtpUser).HasMaxLength(200);
            e.Property(x => x.SmtpPasswordProtected).HasMaxLength(1000);
            e.Property(x => x.FromAddress).HasMaxLength(200);
            e.Property(x => x.FromName).HasMaxLength(100);
            e.Property(x => x.WebhookKeyProtected).HasMaxLength(1000);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.Property(x => x.ReviewKinds).HasMaxLength(300);
        });
        b.Entity<MessageTemplate>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Language).HasMaxLength(5);
            e.Property(x => x.Subject).HasMaxLength(200);
            e.Property(x => x.Body).HasMaxLength(4000);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasIndex(x => new { x.Kind, x.Channel, x.Language }).IsUnique();
        });
        b.Entity<ContactPreference>(e =>
        {
            e.HasKey(x => x.PatientId);
            e.Property(x => x.Language).HasMaxLength(5);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
        });
        b.Entity<OptOut>(e =>
        {
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Address).HasMaxLength(200);
            e.Property(x => x.Source).HasMaxLength(100);
            e.HasIndex(x => new { x.Channel, x.Address }).IsUnique();
        });
        b.Entity<OutboundMessage>(e =>
        {
            e.Property(x => x.ReleasedBy).HasMaxLength(100); e.Property(x => x.RecalledBy).HasMaxLength(100); e.Property(x => x.RecallReason).HasMaxLength(500);
            e.HasIndex(x => x.CorrectionForId);
            e.HasOne<OutboundMessage>().WithMany().HasForeignKey(x => x.CorrectionForId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Address).HasMaxLength(200);
            e.Property(x => x.Subject).HasMaxLength(200);
            e.Property(x => x.Body).HasMaxLength(4000);
            e.Property(x => x.SecretLink).HasMaxLength(500);
            e.Property(x => x.Provider).HasMaxLength(30);
            e.Property(x => x.ProviderMessageId).HasMaxLength(100);
            e.Property(x => x.LastError).HasMaxLength(1000);
            e.Property(x => x.DedupeKey).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.HasIndex(x => x.DedupeKey).IsUnique().HasFilter("[DedupeKey] IS NOT NULL");
            e.HasIndex(x => new { x.Status, x.NextAttemptAt });
            e.HasIndex(x => x.PatientId);
            e.HasIndex(x => x.ProviderMessageId);
            e.HasIndex(x => new { x.Address, x.CreatedAt });
        });
        b.Entity<InboundMessage>(e =>
        {
            e.Property(x => x.From).HasMaxLength(200);
            e.Property(x => x.Body).HasMaxLength(2000);
            e.Property(x => x.Provider).HasMaxLength(30);
            e.Property(x => x.ProviderMessageId).HasMaxLength(100);
            e.Property(x => x.ReplyToProviderId).HasMaxLength(100);
            e.Property(x => x.Meaning).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ActionTaken).HasMaxLength(300);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.HandledBy).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.Status, x.ReceivedAt });
            e.HasIndex(x => x.ProviderMessageId);
        });
    }
}

/// <summary>Lets the dotnet ef tool create RemindersDbContext when a migration is made. Not used when BrightPAS runs.</summary>
public sealed class RemindersDbContextFactory : IDesignTimeDbContextFactory<RemindersDbContext>
{
    public RemindersDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<RemindersDbContext>()
        .UseSqlServer("Server=localhost;Database=BrightPAS;Integrated Security=true;TrustServerCertificate=true",
            s => s.MigrationsHistoryTable("__EFMigrationsHistory", RemindersDbContext.Schema)).Options);
}

/// <summary>Encrypts vendor passwords at rest. The web host implements it with ASP.NET Core Data Protection (DPAPI-protected keys).</summary>
public interface ISecretProtector
{
    string Protect(string plain);
    string? Unprotect(string? protectedValue);
}
