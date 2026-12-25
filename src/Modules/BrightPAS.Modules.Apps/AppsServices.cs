using System.Globalization;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Apps;

/// <summary>Request body for POST /api/staffapp/conversations.</summary>
public sealed record ConversationInput(string Subject, Guid? PatientId, List<string>? Members, string Text);
/// <summary>Returned by StaffAppService.MineAsync.</summary>
public sealed record ConversationRow(Guid Id, string Subject, Guid? PatientId, IReadOnlyList<string> Members, DateTimeOffset LastAt, int Unread);
/// <summary>Request body for POST /api/staffapp/oncall.</summary>
public sealed record OnCallInput(string Team, DateOnly Date, string UserName, string? Backup);
/// <summary>Request body for POST /api/staffapp/pages.</summary>
public sealed record PageInput(string Team, PagePriority Priority, string Message, Guid? PatientId, string? CallBack);
/// <summary>Request body for POST /api/kiosk/places.</summary>
public sealed record PlaceInput(Guid? Id, string Name, string Directions, string? Match, bool IsActive);
/// <summary>Request body for POST /api/kiosk/interpreters.</summary>
public sealed record InterpreterInput(Guid? Id, Guid PatientId, string Language, DateTimeOffset NeededAt, int Minutes, string For, bool InPerson, InterpreterStatus Status, string? Interpreter);
/// <summary>Request body for POST /api/nursecall/calls.</summary>
public sealed record CallInput(string Location, CallKind Kind, DateTimeOffset? At);
/// <summary>Request body for POST /api/nursecall/tags.</summary>
public sealed record TagInput(Guid? Id, string Code, TagKind Kind, string Label, Guid? PatientId, bool IsActive);
/// <summary>Request body for POST /api/nursecall/readings.</summary>
public sealed record ReadingInput(Guid PatientId, string Kind, decimal Value, DateTimeOffset? At, string? Device);
/// <summary>Returned by NurseCallService.StatsAsync.</summary>
public sealed record CallStats(int Calls, int Answered, int Open, double? AverageMinutes, double? LongestMinutes, IReadOnlyDictionary<string, int> ByKind);

/// <summary>Small text helpers for this project: trims what users type to the length a column allows.</summary>
internal static class Txt
{
    public static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}

/// <summary>The staff app (0.73.0): secure messages between staff, on-call rotas, and pages that must be acknowledged (escalated to the backup if not).</summary>
public sealed class StaffAppService(SappDbContext db, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Minutes before an unacknowledged page goes to the backup.</summary>
    public static int EscalateAfter(PagePriority p) => p switch { PagePriority.Emergency => 2, PagePriority.Urgent => 5, _ => 15 };

    public async Task<(Conversation? Conversation, IReadOnlyList<string> Errors)> StartAsync(ConversationInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var members = (r.Members ?? []).Select(m => m.Trim()).Where(m => m.Length > 0 && !string.Equals(m, user, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (string.IsNullOrWhiteSpace(r.Subject)) e.Add("Give a subject.");
        if (members.Count == 0) e.Add("Add at least one other person.");
        if (members.Count > 50) e.Add("A conversation can have up to 50 people.");
        if (string.IsNullOrWhiteSpace(r.Text)) e.Add("Write a message.");
        if (e.Count > 0) return (null, e);
        var now = clock.GetUtcNow();
        var c = new Conversation { Subject = Txt.Trim(r.Subject, 200)!, PatientId = r.PatientId, CreatedAt = now, CreatedBy = user, LastAt = now };
        c.Members.Add(new ConversationMember { UserName = user, LastReadAt = now });
        c.Members.AddRange(members.Select(m => new ConversationMember { UserName = m }));
        db.Conversations.Add(c);
        db.Messages.Add(new StaffMessage { ConversationId = c.Id, At = now, By = user, Text = Txt.Trim(r.Text, 2000)! });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "StaffConversationStarted", "Conversation", c.Id.ToString(), patientId: r.PatientId?.ToString(), ct: ct);
        return (c, []);
    }

    public async Task<IReadOnlyList<string>> PostAsync(Guid conversationId, string text, string user, CancellationToken ct = default)
    {
        var c = await db.Conversations.Include(x => x.Members).SingleOrDefaultAsync(x => x.Id == conversationId, ct);
        var me = c?.Members.FirstOrDefault(m => string.Equals(m.UserName, user, StringComparison.OrdinalIgnoreCase));
        if (c is null || me is null) return ["Conversation not found."];
        if (string.IsNullOrWhiteSpace(text)) return ["Write a message."];
        var now = clock.GetUtcNow();
        db.Messages.Add(new StaffMessage { ConversationId = c.Id, At = now, By = user, Text = Txt.Trim(text, 2000)! });
        c.LastAt = now; me.LastReadAt = now;
        await db.SaveChangesAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<ConversationRow>> MineAsync(string user, CancellationToken ct = default)
    {
        var mine = await db.Conversations.AsNoTracking().Include(c => c.Members).Where(c => c.Members.Any(m => m.UserName == user)).OrderByDescending(c => c.LastAt).Take(100).ToListAsync(ct);
        var ids = mine.Select(c => c.Id).ToList();
        var msgs = await db.Messages.AsNoTracking().Where(m => ids.Contains(m.ConversationId) && m.By != user).Select(m => new { m.ConversationId, m.At }).ToListAsync(ct);
        return [.. mine.Select(c =>
        {
            var read = c.Members.First(m => m.UserName == user).LastReadAt;
            return new ConversationRow(c.Id, c.Subject, c.PatientId, [.. c.Members.Select(m => m.UserName)], c.LastAt, msgs.Count(m => m.ConversationId == c.Id && (read is null || m.At > read)));
        })];
    }

    /// <summary>The conversation's messages, marked read for this user; null if they are not in it.</summary>
    public async Task<IReadOnlyList<StaffMessage>?> ReadAsync(Guid conversationId, string user, CancellationToken ct = default)
    {
        var me = await db.Members.SingleOrDefaultAsync(m => m.ConversationId == conversationId && m.UserName == user, ct);
        if (me is null) return null;
        me.LastReadAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return await db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId).OrderBy(m => m.At).Take(500).ToListAsync(ct);
    }

    public async Task<int> UnreadAsync(string user, CancellationToken ct = default) => (await MineAsync(user, ct)).Sum(c => c.Unread);

    public async Task<(OnCall? OnCall, IReadOnlyList<string> Errors)> SetOnCallAsync(OnCallInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(r.Team)) e.Add("Give the team (e.g. General surgery registrar).");
        if (string.IsNullOrWhiteSpace(r.UserName)) e.Add("Choose who is on call.");
        if (r.Backup is { } b && string.Equals(b.Trim(), r.UserName?.Trim(), StringComparison.OrdinalIgnoreCase)) e.Add("The backup must be someone else.");
        if (r.Date < NzTime.Today(clock).AddDays(-1)) e.Add("The date is in the past.");
        if (e.Count > 0) return (null, e);
        var team = Txt.Trim(r.Team, 60)!;
        var row = await db.OnCall.SingleOrDefaultAsync(x => x.Team == team && x.Date == r.Date, ct);
        if (row is null) db.OnCall.Add(row = new OnCall { Team = team, Date = r.Date });
        row.UserName = r.UserName!.Trim(); row.Backup = Txt.Trim(r.Backup, 100); row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return (row, []);
    }

    public async Task<IReadOnlyList<OnCall>> RotaAsync(DateOnly from, int days, CancellationToken ct = default)
    {
        var to = from.AddDays(Math.Clamp(days, 1, 62));
        return await db.OnCall.AsNoTracking().Where(x => x.Date >= from && x.Date < to).OrderBy(x => x.Date).ThenBy(x => x.Team).ToListAsync(ct);
    }

    public async Task<(Page? Page, IReadOnlyList<string> Errors)> PageAsync(PageInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!Enum.IsDefined(r.Priority)) e.Add("Choose the priority.");
        if (string.IsNullOrWhiteSpace(r.Message)) e.Add("Write the page message.");
        var team = (r.Team ?? "").Trim();
        var on = await db.OnCall.AsNoTracking().SingleOrDefaultAsync(x => x.Team == team && x.Date == NzTime.Today(clock), ct);
        if (on is null) e.Add($"Nobody is on call for {(team.Length == 0 ? "that team" : team)} today.");
        if (e.Count > 0) return (null, e);
        var p = new Page { Team = team, To = on!.UserName, Priority = r.Priority, Message = Txt.Trim(r.Message, 500)!, PatientId = r.PatientId, CallBack = Txt.Trim(r.CallBack, 40), SentAt = clock.GetUtcNow(), SentBy = user };
        db.Pages.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PageSent", "Page", p.Id.ToString(), patientId: r.PatientId?.ToString(), ct: ct);
        return (p, []);
    }

    public async Task<string?> AckAsync(Guid id, string user, CancellationToken ct = default)
    {
        var p = await db.Pages.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p is null || !(string.Equals(p.To, user, StringComparison.OrdinalIgnoreCase) || string.Equals(p.EscalatedTo, user, StringComparison.OrdinalIgnoreCase))) return "Page not found.";
        if (p.Status is PageStatus.Acknowledged or PageStatus.Cancelled) return "This page is already closed.";
        p.Status = PageStatus.Acknowledged; p.AckAt = clock.GetUtcNow(); p.AckBy = user;
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Sends unacknowledged pages to the on-call backup once their time is up. Returns how many were escalated.</summary>
    public async Task<int> EscalateDueAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var open = await db.Pages.Where(x => x.Status == PageStatus.Sent && x.SentAt <= now.AddMinutes(-2)).ToListAsync(ct);
        var n = 0;
        foreach (var p in open.Where(p => p.SentAt.AddMinutes(EscalateAfter(p.Priority)) <= now))
        {
            var backup = await db.OnCall.AsNoTracking().Where(x => x.Team == p.Team && x.Date == p.SentAt.NzDate()).Select(x => x.Backup).SingleOrDefaultAsync(ct);
            if (backup is null) continue;
            p.Status = PageStatus.Escalated; p.EscalatedTo = backup; p.EscalatedAt = now; n++;
        }
        if (n > 0) await db.SaveChangesAsync(ct);
        return n;
    }

    public async Task<IReadOnlyList<Page>> MyPagesAsync(string user, CancellationToken ct = default) =>
        await db.Pages.AsNoTracking().Where(p => p.To == user || p.EscalatedTo == user || p.SentBy == user).OrderByDescending(p => p.SentAt).Take(50).ToListAsync(ct);

    /// <summary>Pages over the last day for the switchboard, open ones first.</summary>
    public async Task<IReadOnlyList<Page>> RecentPagesAsync(CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-1);
        return await db.Pages.AsNoTracking().Where(p => p.SentAt >= since).OrderBy(p => p.Status == PageStatus.Acknowledged).ThenByDescending(p => p.SentAt).Take(200).ToListAsync(ct);
    }
}

/// <summary>The patient kiosk (0.73.0): check-in by family name and date of birth, directions, interpreter bookings.</summary>
public sealed class KioskService(KioskDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    /// <summary>The one active patient with this family name and date of birth, or null (none or more than one – send them to reception).</summary>
    public async Task<Patient?> FindAsync(string familyName, DateOnly dateOfBirth, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(familyName)) return null;
        var key = PatientService.SearchKey(familyName);
        var found = await patients.Patients.AsNoTracking().Where(p => p.FamilyNameSearch == key && p.DateOfBirth == dateOfBirth && p.MergedIntoId == null).Take(2).ToListAsync(ct);
        return found.Count == 1 ? found[0] : null;
    }

    /// <summary>Keeps the check-in and finds where to send the patient: the first active place whose Match is in the clinic name, else the place called Reception.</summary>
    public async Task<(CheckIn CheckIn, Place? Place)> RecordAsync(Guid patientId, string kiosk, string detail, bool arrived, string? clinic, CancellationToken ct = default)
    {
        var places = await db.Places.AsNoTracking().Where(p => p.IsActive).ToListAsync(ct);
        var place = clinic is null ? null : places.FirstOrDefault(p => p.Match is { Length: > 0 } m && clinic.Contains(m, StringComparison.OrdinalIgnoreCase));
        place ??= places.FirstOrDefault(p => string.Equals(p.Name, "Reception", StringComparison.OrdinalIgnoreCase));
        var c = new CheckIn { PatientId = patientId, At = clock.GetUtcNow(), Kiosk = Txt.Trim(kiosk, 100) ?? "kiosk", Detail = Txt.Trim(detail, 300) ?? "", Arrived = arrived, PlaceName = place?.Name };
        db.CheckIns.Add(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(kiosk, "KioskCheckIn", "CheckIn", c.Id.ToString(), patientId: patientId.ToString(), ct: ct);
        return (c, place);
    }

    public async Task<IReadOnlyList<CheckIn>> TodayAsync(CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(NzTime.Today(clock));
        return await db.CheckIns.AsNoTracking().Where(c => c.At >= start).OrderByDescending(c => c.At).Take(500).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Place>> PlacesAsync(CancellationToken ct = default) => await db.Places.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);

    public async Task<(Place? Place, IReadOnlyList<string> Errors)> SavePlaceAsync(PlaceInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(r.Name)) e.Add("Give the place name.");
        if (string.IsNullOrWhiteSpace(r.Directions)) e.Add("Give directions in plain words.");
        var name = Txt.Trim(r.Name, 100) ?? "";
        if (await db.Places.AnyAsync(p => p.Name == name && p.Id != r.Id, ct)) e.Add("There is already a place with that name.");
        if (e.Count > 0) return (null, e);
        var p = r.Id is { } id ? await db.Places.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && p is null) return (null, ["Place not found."]);
        if (p is null) db.Places.Add(p = new Place());
        p.Name = name; p.Directions = Txt.Trim(r.Directions, 500)!; p.Match = Txt.Trim(r.Match, 100); p.IsActive = r.IsActive; p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return (p, []);
    }

    public async Task<(InterpreterBooking? Booking, IReadOnlyList<string> Errors)> InterpreterAsync(InterpreterInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (string.IsNullOrWhiteSpace(r.Language)) e.Add("Give the language (e.g. Samoan, Mandarin, NZ Sign Language).");
        if (r.Minutes is < 15 or > 480) e.Add("Time needed is 15 to 480 minutes.");
        if (string.IsNullOrWhiteSpace(r.For)) e.Add("Say what it is for (e.g. clinic appointment).");
        if (!Enum.IsDefined(r.Status)) e.Add("Choose the status.");
        if (r.Status == InterpreterStatus.Booked && string.IsNullOrWhiteSpace(r.Interpreter)) e.Add("Give the interpreter's name when booked.");
        if (r.Id is null && r.NeededAt < clock.GetUtcNow().AddHours(-1)) e.Add("The time needed is in the past.");
        if (e.Count > 0) return (null, e);
        var b = r.Id is { } id ? await db.Interpreters.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && b is null) return (null, ["Booking not found."]);
        if (b is null) db.Interpreters.Add(b = new InterpreterBooking { PatientId = r.PatientId });
        b.Language = Txt.Trim(r.Language, 60)!; b.NeededAt = r.NeededAt; b.Minutes = r.Minutes; b.For = Txt.Trim(r.For, 200)!; b.InPerson = r.InPerson; b.Status = r.Status;
        b.Interpreter = Txt.Trim(r.Interpreter, 100); b.UpdatedAt = clock.GetUtcNow(); b.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "InterpreterBookingSaved", "InterpreterBooking", b.Id.ToString(), patientId: b.PatientId.ToString(), ct: ct);
        return (b, []);
    }

    /// <summary>Interpreter bookings from today on (and any still waiting to be booked).</summary>
    public async Task<IReadOnlyList<InterpreterBooking>> InterpretersAsync(CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(NzTime.Today(clock));
        return await db.Interpreters.AsNoTracking().Where(b => b.NeededAt >= start || b.Status == InterpreterStatus.Requested).OrderBy(b => b.NeededAt).Take(300).ToListAsync(ct);
    }
}

/// <summary>Nurse call, real-time locations and wearables (0.73.0). Systems send events through the import (the same lines as a file), so a file always works too.</summary>
public sealed class NurseCallService(NcallDbContext db, PatientsDbContext patients, TimeProvider clock)
{
    public static readonly string[] ReadingKinds = ["HeartRate", "SpO2", "Temperature", "RespRate"];

    /// <summary>A plain warning for a wearable reading outside the usual limits, or null. Also checks the value is believable.</summary>
    public static (string? Warning, string? Error) Check(string kind, decimal v) => kind switch
    {
        "HeartRate" => v is < 20 or > 250 ? (null, "Heart rate is 20 to 250.") : v < 40 ? ("Heart rate under 40", null) : v > 130 ? ("Heart rate over 130", null) : (null, null),
        "SpO2" => v is < 50 or > 100 ? (null, "Oxygen saturation is 50 to 100%.") : v < 92 ? ("Oxygen saturation under 92%", null) : (null, null),
        "Temperature" => v is < 30 or > 45 ? (null, "Temperature is 30 to 45 °C.") : v < 35 ? ("Temperature under 35 °C", null) : v >= 38.5m ? ("Temperature 38.5 °C or more", null) : (null, null),
        "RespRate" => v is < 2 or > 80 ? (null, "Breathing rate is 2 to 80.") : v < 8 ? ("Breathing rate under 8", null) : v > 25 ? ("Breathing rate over 25", null) : (null, null),
        _ => (null, "Reading kind is HeartRate, SpO2, Temperature or RespRate."),
    };

    public async Task<(NurseCall? Call, IReadOnlyList<string> Errors)> RaiseAsync(CallInput r, string source, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Location)) return (null, ["Give the room or bed."]);
        if (!Enum.IsDefined(r.Kind)) return (null, ["Choose the call type."]);
        var c = new NurseCall { Location = Txt.Trim(r.Location, 60)!, Kind = r.Kind, RaisedAt = r.At ?? clock.GetUtcNow(), Source = Txt.Trim(source, 20) ?? "Manual" };
        db.Calls.Add(c);
        await db.SaveChangesAsync(ct);
        return (c, []);
    }

    public async Task<string?> AnswerAsync(Guid id, string user, DateTimeOffset? at = null, CancellationToken ct = default)
    {
        var c = await db.Calls.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Call not found.";
        if (c.AnsweredAt is not null) return "This call has already been answered.";
        var when = at ?? clock.GetUtcNow();
        c.AnsweredAt = when < c.RaisedAt ? c.RaisedAt : when; c.AnsweredBy = user;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<IReadOnlyList<NurseCall>> OpenAsync(CancellationToken ct = default) =>
        await db.Calls.AsNoTracking().Where(c => c.AnsweredAt == null).OrderByDescending(c => c.Kind == CallKind.Emergency).ThenBy(c => c.RaisedAt).Take(200).ToListAsync(ct);

    public async Task<CallStats> StatsAsync(int days, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 90));
        var calls = await db.Calls.AsNoTracking().Where(c => c.RaisedAt >= since).Select(c => new { c.Kind, c.RaisedAt, c.AnsweredAt }).ToListAsync(ct);
        var mins = calls.Where(c => c.AnsweredAt is not null).Select(c => (c.AnsweredAt!.Value - c.RaisedAt).TotalMinutes).ToList();
        return new(calls.Count, mins.Count, calls.Count - mins.Count, mins.Count == 0 ? null : Math.Round(mins.Average(), 1), mins.Count == 0 ? null : Math.Round(mins.Max(), 1),
            calls.GroupBy(c => c.Kind.ToString()).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal));
    }

    public async Task<(Tag? Tag, IReadOnlyList<string> Errors)> SaveTagAsync(TagInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var code = Txt.Trim(r.Code, 40)?.ToUpperInvariant() ?? "";
        if (code.Length == 0) e.Add("Give the tag code.");
        if (!Enum.IsDefined(r.Kind)) e.Add("Choose what the tag is on.");
        if (string.IsNullOrWhiteSpace(r.Label)) e.Add("Give a label (who or what wears it).");
        if (r.Kind == TagKind.Patient && r.PatientId is null) e.Add("Choose the patient.");
        if (r.PatientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid, ct)) e.Add("Patient not found.");
        if (await db.Tags.AnyAsync(t => t.Code == code && t.Id != r.Id, ct)) e.Add("That tag code is already in use.");
        if (e.Count > 0) return (null, e);
        var t = r.Id is { } id ? await db.Tags.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && t is null) return (null, ["Tag not found."]);
        if (t is null) db.Tags.Add(t = new Tag());
        t.Code = code; t.Kind = r.Kind; t.Label = Txt.Trim(r.Label, 100)!; t.PatientId = r.Kind == TagKind.Patient ? r.PatientId : null; t.IsActive = r.IsActive; t.UpdatedAt = clock.GetUtcNow(); t.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return (t, []);
    }

    public async Task<IReadOnlyList<Tag>> TagsAsync(string? find, CancellationToken ct = default)
    {
        var q = db.Tags.AsNoTracking().Where(t => t.IsActive);
        if (!string.IsNullOrWhiteSpace(find)) { var f = find.Trim(); q = q.Where(t => t.Label.Contains(f) || t.Code.Contains(f) || (t.Zone != null && t.Zone.Contains(f))); }
        return await q.OrderBy(t => t.Kind).ThenBy(t => t.Label).Take(300).ToListAsync(ct);
    }

    public async Task<string?> SeenAsync(string code, string zone, DateTimeOffset? at, CancellationToken ct = default)
    {
        var c = (code ?? "").Trim().ToUpperInvariant();
        var t = await db.Tags.SingleOrDefaultAsync(x => x.Code == c, ct);
        if (t is null) return $"Tag {c} is not registered.";
        if (string.IsNullOrWhiteSpace(zone)) return "Give the zone.";
        var when = at ?? clock.GetUtcNow();
        var z = Txt.Trim(zone, 60)!;
        db.Sightings.Add(new Sighting { TagId = t.Id, Zone = z, At = when });
        if (t.SeenAt is null || when >= t.SeenAt) { t.Zone = z; t.SeenAt = when; }
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<(Reading? Reading, IReadOnlyList<string> Errors)> ReadingAsync(ReadingInput r, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        var (warning, error) = Check(r.Kind ?? "", r.Value);
        if (error is not null) e.Add(error);
        if (e.Count > 0) return (null, e);
        var x = new Reading { PatientId = r.PatientId, Kind = r.Kind!, Value = r.Value, At = r.At ?? clock.GetUtcNow(), Device = Txt.Trim(r.Device, 60), Warning = warning };
        db.Readings.Add(x);
        await db.SaveChangesAsync(ct);
        return (x, []);
    }

    public async Task<IReadOnlyList<Reading>> ReadingsAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Readings.AsNoTracking().Where(r => r.PatientId == patientId).OrderByDescending(r => r.At).Take(200).ToListAsync(ct);

    /// <summary>Readings with a warning over the last hours, newest first.</summary>
    public async Task<IReadOnlyList<Reading>> AlertsAsync(int hours, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddHours(-Math.Clamp(hours, 1, 72));
        return await db.Readings.AsNoTracking().Where(r => r.Warning != null && r.At >= since).OrderByDescending(r => r.At).Take(200).ToListAsync(ct);
    }

    /// <summary>
    /// Reads event lines from a nurse call, location or wearable system, or a file: one per line, comma-separated, time optional (ISO, NZ time if no offset).
    /// call,Location,Kind[,time] · answer,Location[,time] · seen,TagCode,Zone[,time] · reading,MRN or NHI,Kind,Value[,time][,device]. Lines starting # are skipped.
    /// </summary>
    public async Task<(int Done, IReadOnlyList<string> Errors)> ImportAsync(string text, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var done = 0;
        var lines = (text ?? "").Replace("\r", "", StringComparison.Ordinal).Split('\n');
        if (lines.Length > 5000) return (0, ["Send up to 5,000 lines at a time."]);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var f = line.Split(',').Select(s => s.Trim()).ToArray();
            var err = await LineAsync(f, user, ct);
            if (err is null) done++; else errors.Add($"Line {i + 1}: {err}");
            if (errors.Count >= 50) { errors.Add("Stopped after 50 errors."); break; }
        }
        return (done, errors);
    }

    private async Task<string?> LineAsync(string[] f, string user, CancellationToken ct)
    {
        DateTimeOffset? Time(int i) => f.Length > i && f[i].Length > 0 ? ParseTime(f[i]) : null;
        bool BadTime(int i) => f.Length > i && f[i].Length > 0 && ParseTime(f[i]) is null;
        switch (f[0].ToLowerInvariant())
        {
            case "call":
                if (f.Length < 3 || !Enum.TryParse<CallKind>(f[2], true, out var kind) || !Enum.IsDefined(kind)) return "Expected call,Location,Kind (Call, Bathroom, StaffAssist or Emergency).";
                if (BadTime(3)) return "Time not understood.";
                var (c, e) = await RaiseAsync(new(f[1], kind, Time(3)), "Import", ct);
                return c is null ? string.Join(" ", e) : null;
            case "answer":
                if (f.Length < 2) return "Expected answer,Location.";
                if (BadTime(2)) return "Time not understood.";
                var loc = f[1];
                var open = await db.Calls.Where(x => x.Location == loc && x.AnsweredAt == null).OrderBy(x => x.RaisedAt).FirstOrDefaultAsync(ct);
                return open is null ? $"No open call at {loc}." : await AnswerAsync(open.Id, user, Time(2), ct);
            case "seen":
                if (f.Length < 3) return "Expected seen,TagCode,Zone.";
                if (BadTime(3)) return "Time not understood.";
                return await SeenAsync(f[1], f[2], Time(3), ct);
            case "reading":
                if (f.Length < 4 || !decimal.TryParse(f[3], NumberStyles.Number, CultureInfo.InvariantCulture, out var v)) return "Expected reading,MRN or NHI,Kind,Value.";
                if (BadTime(4)) return "Time not understood.";
                var id = f[1].ToUpperInvariant();
                var pid = await patients.Patients.AsNoTracking().Where(p => p.Mrn == id || p.Nhi == id).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
                if (pid is null) return $"No patient with number {id}.";
                var (r, re) = await ReadingAsync(new(pid.Value, ReadingKinds.FirstOrDefault(k => string.Equals(k, f[2], StringComparison.OrdinalIgnoreCase)) ?? f[2], v, Time(4), f.Length > 5 ? f[5] : null), ct);
                return r is null ? string.Join(" ", re) : null;
            default:
                return "Lines start with call, answer, seen or reading.";
        }
    }

    public static DateTimeOffset? ParseTime(string s)
    {
        var hasOffset = s.EndsWith('Z') || s.EndsWith('z') || (s.Length > 19 && (s[19..].Contains('+', StringComparison.Ordinal) || s[19..].Contains('-', StringComparison.Ordinal)));
        if (hasOffset) return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var o) ? o : null;
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? NzTime.FromLocal(d) : null;
    }
}
