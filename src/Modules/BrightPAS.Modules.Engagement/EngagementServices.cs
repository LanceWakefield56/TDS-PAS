using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Privacy;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Engagement;

/// <summary>Small helpers for this project: secret links (made at random, stored only as a hash), trimmed text and reference numbers.</summary>
internal static class Eng
{
    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public static string Token() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    public static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
    public static string Num(string prefix, int n) => prefix + n.ToString("D6", CultureInfo.InvariantCulture);
}

// ================================================================== e-signature
/// <summary>Part of SignRequestEdit.Signers.</summary>
public sealed record SignerEdit(string? Name, SignerRole Role, SignVia Via);
/// <summary>Request body for POST /api/esign/requests.</summary>
public sealed record SignRequestEdit(Guid PatientId, Guid DocumentId, string? Title, IReadOnlyList<SignerEdit>? Signers);
/// <summary>Request body for POST /api/esign/signers/{id:guid}/sign.</summary>
public sealed record SignatureInput(string? TypedName, string? SignaturePngBase64, bool Agree);

/// <summary>
/// E-signature (0.81.0, ADR 0098): any PDF in the patient's documents can be sent for signing – patient, staff, witness, interpreter or guardian,
/// in person on a tablet or from a one-off portal link. Each signature records the drawn image, the typed name, the time, the workstation and
/// a fingerprint of the document; signing is refused if the document has changed since the request. When everyone has signed, the caller
/// adds the signed copy (document + signing certificate page) back into the patient's documents.
/// </summary>
public sealed class ESignService(EsgDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const int MaxSignatureBytes = 200_000;
    public const int LinkDays = 14;

    /// <summary>Asks one or more people to sign a filed PDF, in order. The document's hash is kept so a change would be noticed.</summary>
    public async Task<(SignRequest? Request, IReadOnlyList<(Guid SignerId, string Token)> Links, IReadOnlyList<string> Errors)> CreateAsync(SignRequestEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var doc = await patients.Documents.AsNoTracking().Where(d => d.Id == e.DocumentId && d.PatientId == e.PatientId && !d.IsDeleted)
            .Select(d => new { d.Id, d.Title, d.ContentType, d.Sha256 }).SingleOrDefaultAsync(ct);
        if (doc is null) errors.Add("Choose one of the patient's documents.");
        else if (!string.Equals(doc.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)) errors.Add("Only PDF documents can be signed.");
        var signers = (e.Signers ?? []).Where(s => !string.IsNullOrWhiteSpace(s.Name)).ToList();
        if (signers.Count is 0 or > 6) errors.Add("Add 1 to 6 people to sign.");
        if (signers.Any(s => !Enum.IsDefined(s.Role) || !Enum.IsDefined(s.Via))) errors.Add("Unknown signer role or way of signing.");
        if (signers.Any(s => s.Via == SignVia.Portal && s.Role is not (SignerRole.Patient or SignerRole.Guardian))) errors.Add("Only the patient or a guardian can sign from a link; staff, witnesses and interpreters sign in person.");
        if (errors.Count > 0) return (null, [], errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var now = clock.GetUtcNow();
            var r = new SignRequest { Number = Eng.Num("ES", c.Next++), PatientId = e.PatientId, DocumentId = doc!.Id, Title = Eng.Trim(e.Title, 200) ?? doc.Title, DocumentSha256 = doc.Sha256, Status = SignStatus.Waiting, CreatedAt = now, CreatedBy = user };
            db.Requests.Add(r);
            var links = new List<(Guid, string)>();
            var order = 0;
            foreach (var s in signers)
            {
                var row = new Signer { RequestId = r.Id, Order = ++order, Name = s.Name!.Trim()[..Math.Min(s.Name.Trim().Length, 150)], Role = s.Role, Via = s.Via };
                if (s.Via == SignVia.Portal) { var t = Eng.Token(); row.TokenHash = Eng.Hash(t); row.TokenExpiresAt = now.AddDays(LinkDays); links.Add((row.Id, t)); }
                db.Signers.Add(row);
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Create", "SignRequest", r.Id.ToString(), r.PatientId.ToString(), reason: $"{r.Number} {signers.Count} signer(s)", ct: ct);
            return ((SignRequest?)r, (IReadOnlyList<(Guid, string)>)links, (IReadOnlyList<string>)[]);
        });
    }

    public Task<List<SignRequest>> ListAsync(Guid? patientId, bool openOnly, CancellationToken ct = default) =>
        db.Requests.AsNoTracking().Where(r => (patientId == null || r.PatientId == patientId) && (!openOnly || r.Status == SignStatus.Waiting)).OrderByDescending(r => r.CreatedAt).Take(300).ToListAsync(ct);

    public Task<SignRequest?> GetAsync(Guid id, CancellationToken ct = default) => db.Requests.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);
    public Task<List<Signer>> SignersAsync(Guid requestId, CancellationToken ct = default) => db.Signers.AsNoTracking().Where(s => s.RequestId == requestId).OrderBy(s => s.Order).ToListAsync(ct);

    public async Task<(Signer? Signer, SignRequest? Request)> ByTokenAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return (null, null);
        var hash = Eng.Hash(token);
        var s = await db.Signers.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (s is null || s.TokenExpiresAt <= clock.GetUtcNow()) return (null, null);
        var r = await GetAsync(s.RequestId, ct);
        return r is { Status: SignStatus.Waiting } ? (s, r) : (null, null);
    }

    /// <summary>Opens a signing link: the patient's date of birth must match; 5 wrong dates lock the link for 30 minutes.</summary>
    public async Task<(Signer? Signer, SignRequest? Request, string? Error)> OpenByTokenAsync(string token, DateOnly dateOfBirth, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return (null, null, null);
        var hash = Eng.Hash(token);
        var s = await db.Signers.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        var now = clock.GetUtcNow();
        if (s is null) return (null, null, null);
        if (s.TokenExpiresAt <= now) return (null, null, "This signing link has expired. Please phone us for a new one.");
        if (s.LockedUntil > now) return (null, null, "Too many attempts. Please try again in 30 minutes, or phone us.");
        var r = await db.Requests.AsNoTracking().SingleAsync(x => x.Id == s.RequestId, ct);
        if (r.Status != SignStatus.Waiting) return (null, null, "This signing request is closed.");
        var dob = await patients.Patients.AsNoTracking().Where(x => x.Id == r.PatientId).Select(x => x.DateOfBirth).SingleOrDefaultAsync(ct);
        if (dob != dateOfBirth)
        {
            s.FailedAttempts++;
            if (s.FailedAttempts >= 5) { s.LockedUntil = now.AddMinutes(30); s.FailedAttempts = 0; }
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync("patient-portal", "SignOpenFailed", "SignRequest", r.Id.ToString(), r.PatientId.ToString(), reason: "Wrong date of birth", workstation: ip, ct: ct);
            return (null, null, "The date of birth does not match our records.");
        }
        if (s.FailedAttempts != 0) { s.FailedAttempts = 0; await db.SaveChangesAsync(ct); }
        return (s, r, null);
    }

    /// <summary>Records one signature. In person: recordedBy is the staff member at the screen. From the portal: recordedBy is null.</summary>
    public async Task<(bool Complete, string? Error)> SignAsync(Guid signerId, SignatureInput i, string? recordedBy, string? workstation, CancellationToken ct = default)
    {
        if (!i.Agree) return (false, "Tick to confirm you have read the document and agree to sign it.");
        var typed = Eng.Trim(i.TypedName, 150);
        if (typed is null) return (false, "Type your full name.");
        byte[] png;
        try { png = Convert.FromBase64String((i.SignaturePngBase64 ?? "").Replace("data:image/png;base64,", "", StringComparison.Ordinal)); }
        catch (FormatException) { return (false, "The signature could not be read – please sign again."); }
        if (png.Length is < 100 or > MaxSignatureBytes || png[0] != 0x89 || png[1] != 0x50 || png[2] != 0x4E || png[3] != 0x47) return (false, "Draw your signature in the box.");
        var s = await db.Signers.SingleOrDefaultAsync(x => x.Id == signerId, ct);
        if (s is null || s.SignedAt is not null) return (false, "This signature is already done.");
        var r = await db.Requests.SingleAsync(x => x.Id == s.RequestId, ct);
        if (r.Status != SignStatus.Waiting) return (false, "This signing request is closed.");
        var doc = await patients.Documents.AsNoTracking().Where(d => d.Id == r.DocumentId).Select(d => new { d.Sha256, d.IsDeleted }).SingleOrDefaultAsync(ct);
        if (doc is null || doc.IsDeleted || !string.Equals(doc.Sha256, r.DocumentSha256, StringComparison.Ordinal)) return (false, "The document has changed since it was sent for signing. Ask for a new request.");
        s.TypedName = typed; s.SignaturePng = png; s.SignatureSha256 = Convert.ToHexStringLower(SHA256.HashData(png)); s.SignedAt = clock.GetUtcNow();
        s.Workstation = Eng.Trim(workstation, 100); s.RecordedBy = recordedBy; s.TokenHash = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(recordedBy ?? "patient-portal", "Sign", "SignRequest", r.Id.ToString(), r.PatientId.ToString(), reason: $"{r.Number}: {s.Role} {s.Name}", workstation: workstation, ct: ct);
        var left = await db.Signers.CountAsync(x => x.RequestId == r.Id && x.SignedAt == null, ct);
        return (left == 0, null);
    }

    public async Task CompleteAsync(Guid requestId, Guid signedDocumentId, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleAsync(x => x.Id == requestId, ct);
        r.Status = SignStatus.Signed; r.SignedDocumentId = signedDocumentId; r.CompletedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Not found.";
        if (r.Status != SignStatus.Waiting) return "Only a waiting request can be cancelled.";
        if (Eng.Trim(reason, 300) is not { } why) return "Give a reason.";
        r.Status = SignStatus.Cancelled; r.CancelReason = why;
        foreach (var s in await db.Signers.Where(x => x.RequestId == id).ToListAsync(ct)) s.TokenHash = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "SignRequest", id.ToString(), r.PatientId.ToString(), reason: why, ct: ct);
        return null;
    }

    /// <summary>A new one-off portal link for a signer (the old one stops working).</summary>
    public async Task<(string? Token, string? Error)> NewLinkAsync(Guid signerId, string user, CancellationToken ct = default)
    {
        var s = await db.Signers.SingleOrDefaultAsync(x => x.Id == signerId, ct);
        if (s is null || s.Via != SignVia.Portal || s.SignedAt is not null) return (null, "Only a portal signer who hasn't signed yet can get a new link.");
        var t = Eng.Token(); s.TokenHash = Eng.Hash(t); s.TokenExpiresAt = clock.GetUtcNow().AddDays(LinkDays);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "NewLink", "SignRequest", s.RequestId.ToString(), ct: ct);
        return (t, null);
    }
}

// ================================================================== contact centre
/// <summary>Request body for POST /api/contact/calls.</summary>
public sealed record CallEdit(CallDirection Direction, Guid? PatientId, string? CallerName, string? Phone, CallReason Reason, string? Notes, bool CallBack, DateTimeOffset? CallBackBy, string? AssignedTo, int? Seconds);
/// <summary>Request body for POST /api/contact/calls/{id:guid}/close.</summary>
public sealed record CallClose(string? Outcome);
/// <summary>Input to ContactCentreService.CreateCampaignAsync.</summary>
public sealed record CampaignEdit(string? Name, CampaignChannel Channel, string? Message, string? Audience, DateOnly? AppointmentsOn, IReadOnlyList<Guid>? PatientIds);
/// <summary>Input to ContactCentreService.CreateCampaignAsync.</summary>
public sealed record CampaignTargetRow(Guid PatientId, string Name, string? Mobile, string? Email, bool OptedOut);

/// <summary>Contact centre (0.81.0, ADR 0098): calls with call-backs, web chat from the portal, and reminder campaigns.</summary>
public sealed class ContactCentreService(CcDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const int MaxChatText = 2000;

    /// <summary>Records a phone call and, when needed, a call back with a time and a person.</summary>
    public async Task<(Call? Call, IReadOnlyList<string> Errors)> LogCallAsync(CallEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(e.Direction) || !Enum.IsDefined(e.Reason)) errors.Add("Choose in or out, and the reason.");
        if (e.PatientId is null && Eng.Trim(e.CallerName, 150) is null) errors.Add("Choose the patient or type the caller's name.");
        if ((e.Notes?.Length ?? 0) > 2000) errors.Add("Notes: up to 2,000 characters.");
        if (e.Seconds is < 0 or > 86400) errors.Add("Call length is out of range.");
        if (e.CallBack && e.CallBackBy is { } by && by < clock.GetUtcNow().AddMinutes(-5)) errors.Add("The call-back time is in the past.");
        string name = Eng.Trim(e.CallerName, 150) ?? "";
        if (e.PatientId is { } pid)
        {
            var p = await patients.Patients.AsNoTracking().Where(x => x.Id == pid).Select(x => new { x.FamilyName, x.GivenNames }).SingleOrDefaultAsync(ct);
            if (p is null) errors.Add("Patient not found.");
            else if (name.Length == 0) name = $"{p.GivenNames} {p.FamilyName}";
        }
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var now = clock.GetUtcNow();
            var call = new Call
            {
                Number = Eng.Num("CL", c.Next++),
                Direction = e.Direction,
                PatientId = e.PatientId,
                CallerName = name,
                Phone = Eng.Trim(e.Phone, 30),
                Reason = e.Reason,
                Notes = e.Notes?.Trim() ?? "",
                Status = e.CallBack ? CallStatus.CallBack : CallStatus.Done,
                CallBackBy = e.CallBack ? e.CallBackBy ?? now.AddHours(4) : null,
                AssignedTo = Eng.Trim(e.AssignedTo, 100),
                Seconds = e.Seconds,
                At = now,
                TakenBy = user,
                ClosedAt = e.CallBack ? null : now,
                ClosedBy = e.CallBack ? null : user,
            };
            db.Calls.Add(call);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Create", "Call", call.Id.ToString(), e.PatientId?.ToString(), reason: $"{call.Number} {call.Direction} {call.Reason}", ct: ct);
            return ((Call?)call, (IReadOnlyList<string>)[]);
        });
    }

    public Task<List<Call>> CallsAsync(bool callBacksOnly, DateOnly? day, CancellationToken ct = default)
    {
        var q = db.Calls.AsNoTracking();
        if (callBacksOnly) q = q.Where(c => c.Status == CallStatus.CallBack);
        if (day is { } d) { var from = NzTime.StartOfDay(d); var to = NzTime.StartOfDay(d.AddDays(1)); q = q.Where(c => c.At >= from && c.At < to); }
        return q.OrderBy(c => callBacksOnly ? c.CallBackBy : null).ThenByDescending(c => c.At).Take(500).ToListAsync(ct);
    }

    public async Task<string?> CloseCallAsync(Guid id, CallClose c, string user, CancellationToken ct = default)
    {
        var call = await db.Calls.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (call is null) return "Not found.";
        if (call.Status == CallStatus.Done) return "This call is already done.";
        if (Eng.Trim(c.Outcome, 500) is not { } outcome) return "Say what happened on the call-back.";
        call.Status = CallStatus.Done; call.Outcome = outcome; call.ClosedAt = clock.GetUtcNow(); call.ClosedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Close", "Call", id.ToString(), call.PatientId?.ToString(), ct: ct);
        return null;
    }

    public async Task<object> SummaryAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var start = NzTime.StartOfDay(NzTime.Today(clock));
        var today = await db.Calls.AsNoTracking().Where(c => c.At >= start).Select(c => new { c.Direction, c.Seconds }).ToListAsync(ct);
        return new
        {
            callsToday = today.Count,
            inbound = today.Count(c => c.Direction == CallDirection.Inbound),
            averageSeconds = today.Where(c => c.Seconds > 0).Select(c => c.Seconds!.Value).DefaultIfEmpty().Average(),
            callBacks = await db.Calls.CountAsync(c => c.Status == CallStatus.CallBack, ct),
            callBacksLate = await db.Calls.CountAsync(c => c.Status == CallStatus.CallBack && c.CallBackBy < now, ct),
            chatsWaiting = await db.Chats.CountAsync(c => c.Status == ChatStatus.Waiting, ct),
            chatsOpen = await db.Chats.CountAsync(c => c.Status == ChatStatus.Open, ct),
        };
    }

    // ---------- web chat
    public async Task<(ChatThread? Thread, string? Error)> PatientWriteAsync(Guid patientId, string by, Guid? threadId, string? topic, string? text, CancellationToken ct = default)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > MaxChatText) return (null, "Type a message (up to 2,000 characters).");
        var now = clock.GetUtcNow();
        ChatThread? t;
        if (threadId is { } tid)
        {
            t = await db.Chats.SingleOrDefaultAsync(x => x.Id == tid && x.PatientId == patientId, ct);
            if (t is null) return (null, "Conversation not found.");
            if (t.Status == ChatStatus.Closed) return (null, "This conversation is closed – start a new one.");
            if (await db.ChatMessages.CountAsync(m => m.ThreadId == tid, ct) >= 200) return (null, "This conversation is long – please start a new one or phone us.");
        }
        else
        {
            if (await db.Chats.CountAsync(x => x.PatientId == patientId && x.Status != ChatStatus.Closed, ct) >= 3) return (null, "You have 3 open conversations – please carry on in one of them.");
            t = new ChatThread { PatientId = patientId, StartedBy = by, Topic = Eng.Trim(topic, 150) ?? "Question", Status = ChatStatus.Waiting, StartedAt = now };
            db.Chats.Add(t);
        }
        t.LastAt = now;
        if (t.Status == ChatStatus.Open && t.AssignedTo is not null) { /* stays open with the same person */ }
        db.ChatMessages.Add(new ChatMessage { ThreadId = t.Id, FromPatient = true, By = by, Text = text, At = now });
        await db.SaveChangesAsync(ct);
        return (t, null);
    }

    public async Task<string?> StaffWriteAsync(Guid threadId, string? text, string user, string displayName, CancellationToken ct = default)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > MaxChatText) return "Type a message (up to 2,000 characters).";
        var t = await db.Chats.SingleOrDefaultAsync(x => x.Id == threadId, ct);
        if (t is null) return "Not found.";
        if (t.Status == ChatStatus.Closed) return "This conversation is closed.";
        var now = clock.GetUtcNow();
        t.Status = ChatStatus.Open; t.AssignedTo ??= user; t.LastAt = now;
        db.ChatMessages.Add(new ChatMessage { ThreadId = t.Id, FromPatient = false, By = displayName, Text = text, At = now });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Reply", "Chat", t.Id.ToString(), t.PatientId.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> CloseChatAsync(Guid threadId, string user, CancellationToken ct = default)
    {
        var t = await db.Chats.SingleOrDefaultAsync(x => x.Id == threadId, ct);
        if (t is null) return "Not found.";
        t.Status = ChatStatus.Closed; t.ClosedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Close", "Chat", t.Id.ToString(), t.PatientId.ToString(), ct: ct);
        return null;
    }

    public Task<List<ChatThread>> ChatsAsync(bool openOnly, CancellationToken ct = default) =>
        db.Chats.AsNoTracking().Where(c => !openOnly || c.Status != ChatStatus.Closed).OrderBy(c => c.Status).ThenByDescending(c => c.LastAt).Take(300).ToListAsync(ct);

    public Task<List<ChatThread>> PatientChatsAsync(Guid patientId, CancellationToken ct = default) =>
        db.Chats.AsNoTracking().Where(c => c.PatientId == patientId).OrderByDescending(c => c.LastAt).Take(20).ToListAsync(ct);

    public Task<ChatThread?> ChatAsync(Guid id, CancellationToken ct = default) => db.Chats.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
    public Task<List<ChatMessage>> MessagesAsync(Guid threadId, CancellationToken ct = default) => db.ChatMessages.AsNoTracking().Where(m => m.ThreadId == threadId).OrderBy(m => m.At).ToListAsync(ct);

    // ---------- campaigns
    /// <summary>Who a campaign goes to: patients with a clinic appointment on a day (from the caller), or a chosen list.</summary>
    public async Task<(Campaign? Campaign, IReadOnlyList<string> Errors)> CreateCampaignAsync(CampaignEdit e, IReadOnlyList<CampaignTargetRow> targets, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (Eng.Trim(e.Name, 150) is null) errors.Add("Give the campaign a name.");
        if (!Enum.IsDefined(e.Channel)) errors.Add("Choose text or email.");
        var msg = e.Message?.Trim() ?? "";
        if (msg.Length is < 10 or > 1000) errors.Add("Write the message (10 to 1,000 characters).");
        if (e.Channel == CampaignChannel.Sms && msg.Length > 459) errors.Add("A text message can be up to 459 characters (3 parts).");
        if (Regex.IsMatch(msg, @"https?://", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))) errors.Add("Don't put web links in campaign messages – patients are taught not to trust links. Ask them to phone or use their portal.");
        if (targets.Count is 0 or > 5000) errors.Add("The campaign needs 1 to 5,000 patients.");
        if (errors.Count > 0) return (null, errors);
        var c = new Campaign { Name = e.Name!.Trim(), Channel = e.Channel, Message = msg, Audience = Eng.Trim(e.Audience, 500) ?? "", Status = CampaignStatus.Draft, Targets = targets.Count, CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        db.Campaigns.Add(c);
        foreach (var t in targets.DistinctBy(t => t.PatientId))
        {
            var to = e.Channel == CampaignChannel.Sms ? t.Mobile : t.Email;
            db.Targets.Add(new CampaignTarget { CampaignId = c.Id, PatientId = t.PatientId, To = to, Status = t.OptedOut ? "OptedOut" : string.IsNullOrWhiteSpace(to) ? "NoContact" : "Waiting" });
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "Campaign", c.Id.ToString(), reason: $"{c.Name}: {targets.Count} patients", ct: ct);
        return (c, []);
    }

    public Task<List<Campaign>> CampaignsAsync(CancellationToken ct = default) => db.Campaigns.AsNoTracking().OrderByDescending(c => c.CreatedAt).Take(200).ToListAsync(ct);
    public Task<List<CampaignTarget>> TargetsAsync(Guid campaignId, CancellationToken ct = default) => db.Targets.AsNoTracking().Where(t => t.CampaignId == campaignId).ToListAsync(ct);

    public static string Personalise(string message, string firstName) => message.Replace("{name}", firstName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Sends a draft campaign through the caller's sender (text or email); each target is marked Sent or Failed.</summary>
    public async Task<(int Sent, int Skipped, string? Error)> SendCampaignAsync(Guid id, Func<CampaignTarget, string, Task<bool>> send, Func<Guid, Task<string>> firstName, string user, CancellationToken ct = default)
    {
        var c = await db.Campaigns.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return (0, 0, "Not found.");
        if (c.Status != CampaignStatus.Draft) return (0, 0, "This campaign has already been sent.");
        c.Status = CampaignStatus.Sent; c.SentAt = clock.GetUtcNow(); c.SentBy = user;
        await db.SaveChangesAsync(ct);
        int sent = 0, skipped = 0;
        foreach (var t in await db.Targets.Where(x => x.CampaignId == id).ToListAsync(ct))
        {
            if (t.Status != "Waiting") { skipped++; continue; }
            var ok = await send(t, Personalise(c.Message, await firstName(t.PatientId)));
            t.Status = ok ? "Sent" : "Failed"; t.At = clock.GetUtcNow();
            if (ok) sent++; else skipped++;
        }
        c.Sent = sent; c.Skipped = skipped;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Send", "Campaign", c.Id.ToString(), reason: $"{sent} sent, {skipped} skipped", ct: ct);
        return (sent, skipped, null);
    }
}

// ================================================================== proxy access
/// <summary>Request body for POST /api/proxy/grants.</summary>
public sealed record ProxyEdit(Guid PatientId, string? Name, string? Relationship, string? Mobile, string? Email, ProxyAuthority Authority, string? Evidence, IReadOnlyList<string>? Scopes, DateOnly? ExpiresOn);

/// <summary>
/// Family and carer portal access (0.81.0, ADR 0098). A proxy gets their own portal link for the patient; they open it with the patient's
/// date of birth, like the patient. Their view is limited to the scopes granted; it expires (at most 12 months; parents of a child until the
/// child turns 16 – then the young person decides) and can be revoked at any time. Every opening is audited under the proxy's name.
/// </summary>
public sealed class ProxyService(PrxDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const int MaxFailedAttempts = 5;

    /// <summary>Lets another person use a patient's portal, for named parts and a limited time. The secret link is shown once and stored only as a hash.</summary>
    public async Task<(ProxyGrant? Grant, string? Token, IReadOnlyList<string> Errors)> GrantAsync(ProxyEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var p = await patients.Patients.AsNoTracking().Where(x => x.Id == e.PatientId).Select(x => new { x.DateOfBirth }).SingleOrDefaultAsync(ct);
        if (p is null) errors.Add("Patient not found.");
        if (Eng.Trim(e.Name, 150) is null) errors.Add("Give the family member or carer's name.");
        if (Eng.Trim(e.Relationship, 60) is null) errors.Add("Say how they are related (for example daughter, husband, carer).");
        if (!Enum.IsDefined(e.Authority)) errors.Add("Choose the authority.");
        if (Eng.Trim(e.Evidence, 500) is null) errors.Add("Record what you saw (signed consent, EPA document, birth certificate…).");
        var scopes = (e.Scopes ?? []).Select(s => s.Trim().ToLowerInvariant()).Where(s => ProxyScopes.All.Contains(s, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal).ToList();
        if (scopes.Count == 0) errors.Add("Choose at least one thing they may see.");
        var today = NzTime.Today(clock);
        var maxEnd = today.AddMonths(12);
        if (p is not null && e.Authority == ProxyAuthority.Parent)
        {
            var sixteen = p.DateOfBirth.AddYears(16);
            if (sixteen <= today) errors.Add("The patient is 16 or older – they must agree themselves (choose Patient consent).");
            else if (sixteen < maxEnd) maxEnd = sixteen;
        }
        var expires = e.ExpiresOn ?? maxEnd;
        if (expires <= today || expires > maxEnd) errors.Add($"Access can last until {maxEnd:d MMM yyyy} at most.");
        if (errors.Count > 0) return (null, null, errors);
        var token = Eng.Token();
        var g = new ProxyGrant
        {
            PatientId = e.PatientId,
            Name = e.Name!.Trim(),
            Relationship = e.Relationship!.Trim(),
            Mobile = Eng.Trim(e.Mobile, 30),
            Email = Eng.Trim(e.Email, 200),
            Authority = e.Authority,
            Evidence = e.Evidence!.Trim(),
            Scopes = string.Join(',', scopes),
            ExpiresOn = expires,
            Status = ProxyStatus.Active,
            TokenHash = Eng.Hash(token),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Grants.Add(g);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Grant", "ProxyAccess", g.Id.ToString(), g.PatientId.ToString(), reason: $"{g.Name} ({g.Relationship}), {g.Authority}: {g.Scopes} until {g.ExpiresOn:yyyy-MM-dd}", ct: ct);
        return (g, token, []);
    }

    public Task<List<ProxyGrant>> ListAsync(Guid? patientId, CancellationToken ct = default) =>
        db.Grants.AsNoTracking().Where(g => patientId == null || g.PatientId == patientId).OrderBy(g => g.Status).ThenByDescending(g => g.CreatedAt).Take(500).ToListAsync(ct);

    public async Task<string?> RevokeAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var g = await db.Grants.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return "Not found.";
        if (g.Status == ProxyStatus.Revoked) return "Already stopped.";
        if (Eng.Trim(reason, 300) is not { } why) return "Give a reason.";
        g.Status = ProxyStatus.Revoked; g.RevokedAt = clock.GetUtcNow(); g.RevokedBy = user; g.RevokeReason = why;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Revoke", "ProxyAccess", g.Id.ToString(), g.PatientId.ToString(), reason: why, ct: ct);
        return null;
    }

    public async Task<(string? Token, string? Error)> NewLinkAsync(Guid id, string user, CancellationToken ct = default)
    {
        var g = await db.Grants.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (g is not { Status: ProxyStatus.Active }) return (null, "Only active access can get a new link.");
        var token = Eng.Token(); g.TokenHash = Eng.Hash(token); g.FailedAttempts = 0; g.LockedUntil = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "NewLink", "ProxyAccess", g.Id.ToString(), g.PatientId.ToString(), ct: ct);
        return (token, null);
    }

    /// <summary>Checks a proxy link and the patient's date of birth. Null grant = not a proxy link (or not valid).</summary>
    public async Task<(ProxyGrant? Grant, bool Locked, bool WrongDetails)> OpenAsync(string token, DateOnly dateOfBirth, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return (null, false, false);
        var hash = Eng.Hash(token);
        var g = await db.Grants.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (g is null || g.Status != ProxyStatus.Active || g.ExpiresOn < NzTime.Today(clock)) return (null, false, false);
        var now = clock.GetUtcNow();
        if (g.LockedUntil > now) return (null, true, false);
        var dob = await patients.Patients.AsNoTracking().Where(x => x.Id == g.PatientId).Select(x => x.DateOfBirth).SingleOrDefaultAsync(ct);
        if (dob != dateOfBirth)
        {
            g.FailedAttempts++;
            if (g.FailedAttempts >= MaxFailedAttempts) { g.LockedUntil = now.AddMinutes(30); g.FailedAttempts = 0; }
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync("patient-portal", "ProxyOpenFailed", "ProxyAccess", g.Id.ToString(), g.PatientId.ToString(), reason: "Wrong date of birth", workstation: ip, ct: ct);
            return (null, g.LockedUntil > now, true);
        }
        g.FailedAttempts = 0; g.LastUsedAt = now; g.Uses++;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync($"proxy:{g.Name}", "ProxyOpened", "ProxyAccess", g.Id.ToString(), g.PatientId.ToString(), reason: g.Scopes, workstation: ip, ct: ct);
        return (g, false, false);
    }
}

// ================================================================== medical certificates
/// <summary>Request body for POST /api/medcerts/certificates.</summary>
public sealed record CertEdit(Guid PatientId, CertKind Kind, DateOnly From, DateOnly To, string? Reason, bool ShowReason, string? Restrictions, string? CaringFor, string? ClinicianName, string? Registration, bool ShareToPortal);

/// <summary>Medical certificates and sick notes (0.81.0, ADR 0098): numbered, issued by a clinician with their registration number.</summary>
public sealed class MedCertService(McDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static string KindText(CertKind k) => k switch
    {
        CertKind.UnfitForWork => "unfit for work",
        CertKind.LightDuties => "fit for light or modified duties only",
        CertKind.FitToReturn => "fit to return to normal duties",
        CertKind.UnfitForStudy => "unfit to attend school or study",
        CertKind.CarersLeave => "needed to care for a dependant",
        CertKind.FitToFly => "fit to fly",
        _ => k.ToString(),
    };

    /// <summary>Issues a medical certificate after checking its dates. An issued certificate is never edited, only made void.</summary>
    public async Task<(MedCertificate? Cert, IReadOnlyList<string> Errors)> IssueAsync(CertEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Patient not found.");
        if (!Enum.IsDefined(e.Kind)) errors.Add("Choose the kind of certificate.");
        if (e.To < e.From) errors.Add("The end date is before the start date.");
        if (e.To.DayNumber - e.From.DayNumber > 92) errors.Add("A certificate can cover up to 3 months – write a new one after a review.");
        if (e.From < NzTime.Today(clock).AddDays(-14)) errors.Add("A certificate can be backdated by up to 14 days.");
        if (Eng.Trim(e.Reason, 500) is null) errors.Add("Record the reason (it is printed only if the patient agrees).");
        if (e.Kind == CertKind.LightDuties && Eng.Trim(e.Restrictions, 500) is null) errors.Add("Say what the light duties are (for example no lifting over 5 kg).");
        if (e.Kind == CertKind.CarersLeave && Eng.Trim(e.CaringFor, 150) is null) errors.Add("Say who the patient is caring for.");
        if (Eng.Trim(e.ClinicianName, 150) is null) errors.Add("Give the clinician's name.");
        if (Eng.Trim(e.Registration, 30) is null) errors.Add("Give the clinician's registration number (MCNZ or Nursing Council).");
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var cert = new MedCertificate
            {
                Number = Eng.Num("MC", c.Next++),
                PatientId = e.PatientId,
                Kind = e.Kind,
                From = e.From,
                To = e.To,
                Reason = e.Reason!.Trim(),
                ShowReason = e.ShowReason,
                Restrictions = Eng.Trim(e.Restrictions, 500),
                CaringFor = Eng.Trim(e.CaringFor, 150),
                ClinicianName = e.ClinicianName!.Trim(),
                Registration = e.Registration!.Trim(),
                SharedToPortal = e.ShareToPortal,
                IssuedAt = clock.GetUtcNow(),
                IssuedBy = user,
            };
            db.Certificates.Add(cert);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Issue", "MedicalCertificate", cert.Id.ToString(), cert.PatientId.ToString(), reason: $"{cert.Number} {cert.Kind} {cert.From:yyyy-MM-dd}–{cert.To:yyyy-MM-dd}", ct: ct);
            return ((MedCertificate?)cert, (IReadOnlyList<string>)[]);
        });
    }

    public Task<List<MedCertificate>> ListAsync(Guid? patientId, CancellationToken ct = default) =>
        db.Certificates.AsNoTracking().Where(c => patientId == null || c.PatientId == patientId).OrderByDescending(c => c.IssuedAt).Take(300).ToListAsync(ct);

    public Task<MedCertificate?> GetAsync(Guid id, CancellationToken ct = default) => db.Certificates.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<List<MedCertificate>> PortalAsync(Guid patientId, CancellationToken ct = default) =>
        db.Certificates.AsNoTracking().Where(c => c.PatientId == patientId && c.SharedToPortal && c.VoidedAt == null).OrderByDescending(c => c.IssuedAt).Take(20).ToListAsync(ct);

    public async Task<string?> VoidAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var c = await db.Certificates.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Not found.";
        if (c.VoidedAt is not null) return "Already cancelled.";
        if (Eng.Trim(reason, 300) is not { } why) return "Give a reason.";
        c.VoidedAt = clock.GetUtcNow(); c.VoidedBy = user; c.VoidReason = why;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Void", "MedicalCertificate", c.Id.ToString(), c.PatientId.ToString(), reason: why, ct: ct);
        return null;
    }
}

// ================================================================== third-party record requests
/// <summary>Request body for POST /api/recordreq/requests.</summary>
public sealed record RecordRequestEdit(Guid PatientId, RequesterType RequesterType, string? RequesterName, string? Organisation, string? Contact, RequestAuthority Authority, string? AuthorityRef, string? Scope, DateOnly? ReceivedOn, decimal Fee);
/// <summary>Input to RecordRequestService.SetItemsAsync.</summary>
public sealed record RecordItemEdit(Guid DocumentId, bool Include, string? WithholdPages, string? WithholdReason);
/// <summary>Request body for POST /api/recordreq/requests/{id:guid}/decide.</summary>
public sealed record RecordDecision(RecordRequestStatus Status, string? RefusalReason, bool FeePaid);

/// <summary>
/// Third-party record requests (0.81.0, ADR 0098): lawyers, police, insurers, ACC, coroners, other providers. The authority is recorded
/// (patient consent, warrant, statutory power, court order) and checked by a second person before release; the due date follows the
/// country's privacy rule; documents are chosen one by one with pages withheld and the reason; the release pack is a protected file.
/// </summary>
public sealed class RecordRequestService(RrDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Records a request for a patient's records and works out when the answer is due.</summary>
    public async Task<(RecordRequest? Request, IReadOnlyList<string> Errors)> CreateAsync(RecordRequestEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Patient not found.");
        if (!Enum.IsDefined(e.RequesterType) || !Enum.IsDefined(e.Authority)) errors.Add("Choose who is asking and their authority.");
        if (Eng.Trim(e.RequesterName, 150) is null) errors.Add("Give the requester's name.");
        if (Eng.Trim(e.Scope, 1000) is null) errors.Add("Say what records are asked for.");
        if (e.Authority is RequestAuthority.Warrant or RequestAuthority.CourtOrder or RequestAuthority.Statutory && Eng.Trim(e.AuthorityRef, 100) is null) errors.Add("Give the warrant, order or law reference.");
        if (e.Fee is < 0 or > 10000) errors.Add("Fee: 0 to 10,000.");
        var received = e.ReceivedOn ?? NzTime.Today(clock);
        if (received > NzTime.Today(clock)) errors.Add("The received date is in the future.");
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var r = new RecordRequest
            {
                Number = Eng.Num("RR", c.Next++),
                PatientId = e.PatientId,
                RequesterType = e.RequesterType,
                RequesterName = e.RequesterName!.Trim(),
                Organisation = Eng.Trim(e.Organisation, 150),
                Contact = Eng.Trim(e.Contact, 200),
                Authority = e.Authority,
                AuthorityRef = Eng.Trim(e.AuthorityRef, 100),
                Scope = e.Scope!.Trim(),
                ReceivedOn = received,
                DueOn = PrivacyDeadlines.Due(Regional.CountryCode, received),
                Status = e.Fee > 0 ? RecordRequestStatus.AwaitingFee : RecordRequestStatus.Received,
                Fee = e.Fee,
                CreatedAt = clock.GetUtcNow(),
                CreatedBy = user,
            };
            db.Requests.Add(r);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Create", "RecordRequest", r.Id.ToString(), r.PatientId.ToString(), reason: $"{r.Number} {r.RequesterType} {r.RequesterName}", ct: ct);
            return ((RecordRequest?)r, (IReadOnlyList<string>)[]);
        });
    }

    public Task<List<RecordRequest>> ListAsync(bool openOnly, CancellationToken ct = default) =>
        db.Requests.AsNoTracking().Where(r => !openOnly || r.Status < RecordRequestStatus.Released).OrderBy(r => r.DueOn).Take(300).ToListAsync(ct);

    public Task<RecordRequest?> GetAsync(Guid id, CancellationToken ct = default) => db.Requests.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);
    public Task<List<RecordItem>> ItemsAsync(Guid id, CancellationToken ct = default) => db.Items.AsNoTracking().Where(i => i.RequestId == id).OrderBy(i => i.Title).ToListAsync(ct);

    /// <summary>"2, 5-6" → pages {2,5,6}; null when the text can't be read. Pages count from 1.</summary>
    public static SortedSet<int>? ParsePages(string? text)
    {
        var set = new SortedSet<int>();
        if (string.IsNullOrWhiteSpace(text)) return set;
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bits = part.Split('-', StringSplitOptions.TrimEntries);
            if (bits.Length is < 1 or > 2 || !int.TryParse(bits[0], CultureInfo.InvariantCulture, out var a) || a < 1) return null;
            var b = a;
            if (bits.Length == 2 && (!int.TryParse(bits[1], CultureInfo.InvariantCulture, out b) || b < a || b - a > 2000)) return null;
            for (var i = a; i <= b; i++) set.Add(i);
        }
        return set;
    }

    public async Task<IReadOnlyList<string>> SetItemsAsync(Guid id, IReadOnlyList<RecordItemEdit> items, string user, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Not found."];
        if (r.Status >= RecordRequestStatus.Released) return ["This request is closed."];
        var docs = await patients.Documents.AsNoTracking().Where(d => d.PatientId == r.PatientId && !d.IsDeleted).Select(d => new { d.Id, d.Title }).ToListAsync(ct);
        var errors = new List<string>();
        foreach (var i in items)
        {
            var d = docs.FirstOrDefault(x => x.Id == i.DocumentId);
            if (d is null) { errors.Add("A chosen document is not this patient's."); continue; }
            if (ParsePages(i.WithholdPages) is null) errors.Add($"\"{d.Title}\": pages to withhold look like 2, 5-6.");
            else if (!string.IsNullOrWhiteSpace(i.WithholdPages) && Eng.Trim(i.WithholdReason, 500) is null) errors.Add($"\"{d.Title}\": give the reason for withholding pages.");
        }
        if (errors.Count > 0) return errors;
        db.Items.RemoveRange(await db.Items.Where(x => x.RequestId == id).ToListAsync(ct));
        foreach (var i in items.DistinctBy(i => i.DocumentId))
            db.Items.Add(new RecordItem { RequestId = id, DocumentId = i.DocumentId, Title = docs.First(d => d.Id == i.DocumentId).Title, Include = i.Include, WithholdPages = Eng.Trim(i.WithholdPages, 100), WithholdReason = Eng.Trim(i.WithholdReason, 500) });
        if (r.Status == RecordRequestStatus.Received) r.Status = RecordRequestStatus.Checking;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Items", "RecordRequest", id.ToString(), r.PatientId.ToString(), reason: $"{items.Count(i => i.Include)} document(s) chosen", ct: ct);
        return [];
    }

    /// <summary>Second-person check, fee, refusal or withdrawal. Ready needs someone other than the person who logged it.</summary>
    public async Task<string?> DecideAsync(Guid id, RecordDecision d, string user, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Not found.";
        if (r.Status >= RecordRequestStatus.Released) return "This request is closed.";
        if (d.FeePaid && !r.FeePaid) { r.FeePaid = true; r.PaidOn = NzTime.Today(clock); }
        switch (d.Status)
        {
            case RecordRequestStatus.Ready:
                if (string.Equals(r.CreatedBy, user, StringComparison.OrdinalIgnoreCase)) return "A second person checks the authority and the documents before release.";
                if (r.Fee > 0 && !r.FeePaid) return "The fee hasn't been paid.";
                if (!await db.Items.AnyAsync(i => i.RequestId == id && i.Include, ct)) return "Choose at least one document to release.";
                r.CheckedBy = user; r.Status = RecordRequestStatus.Ready; break;
            case RecordRequestStatus.Refused:
                if (Eng.Trim(d.RefusalReason, 1000) is not { } why) return "Give the reason for refusing (the law allows only certain reasons).";
                r.RefusalReason = why; r.Status = RecordRequestStatus.Refused; break;
            case RecordRequestStatus.Withdrawn:
                r.Status = RecordRequestStatus.Withdrawn; break;
            case RecordRequestStatus.AwaitingFee or RecordRequestStatus.Checking:
                r.Status = r.Fee > 0 && !r.FeePaid ? RecordRequestStatus.AwaitingFee : RecordRequestStatus.Checking; break;
            default: return "Choose a decision.";
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Decide", "RecordRequest", id.ToString(), r.PatientId.ToString(), reason: r.Status.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> MarkReleasedAsync(Guid id, string user, CancellationToken ct = default)
    {
        var r = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is not { Status: RecordRequestStatus.Ready or RecordRequestStatus.Released }) return "The request must be checked (Ready) before release.";
        if (r.Status == RecordRequestStatus.Ready) { r.Status = RecordRequestStatus.Released; r.ReleasedAt = clock.GetUtcNow(); r.ReleasedBy = user; await db.SaveChangesAsync(ct); }
        await audit.WriteAsync(user, "Release", "RecordRequest", id.ToString(), r.PatientId.ToString(), reason: r.Number, ct: ct);
        return null;
    }
}
