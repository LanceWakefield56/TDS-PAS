using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Modules.Engagement;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Portal;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Pdf;
using BrightPAS.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>Who opened the portal: the patient's own link, or (0.81.0) a family member / carer with a proxy link limited to some areas.</summary>
public sealed record PortalViewer(PortalAccess? Access, Patient? Patient, PortalOpenError Error, Guid? ProxyId, string? ProxyName, IReadOnlySet<string>? Scopes)
{
    public bool IsProxy => ProxyId is not null;
    public bool Can(string scope) => Scopes is null || Scopes.Contains(scope);
    public string By => ProxyName is null ? "patient-portal" : $"proxy:{ProxyName}";
}

/// <summary>
/// Patient engagement (0.81.0, ADR 0098): /api/esign, /api/contact, /api/proxy, /api/medcerts, /api/recordreq, the signing link /api/s/{token}
/// and the portal additions under /api/my/{token} (chat, signing, certificates).
/// </summary>
public static class EngagementEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static string DisplayName(ClaimsPrincipal u) => u.FindFirst(PasClaimsFactory.DisplayNameClaim)?.Value is { Length: > 0 } n ? n : Me(u);
    private static bool Can(ClaimsPrincipal u, string p) => u.HasClaim(Permissions.ClaimType, p);
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Bad(string e) => Results.BadRequest(new { errors = new[] { e } });
    internal static bool Licensed(IServiceProvider sp, string module) => sp.GetRequiredService<LicenceCache>().Status.AccessTo(module) != BrightPAS.Licensing.ModuleAccess.None;

    /// <summary>Request body for POST /api/esign/requests/{id:guid}/cancel, POST /api/proxy/grants/{id:guid}/revoke and others.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/medcerts/certificates/{id:guid}/pdf and POST /api/recordreq/requests/{id:guid}/pack.</summary>
    public sealed record DownloadBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/contact/chats/{id:guid}/reply.</summary>
    public sealed record ChatText(string? Text);
    /// <summary>Request body for POST /api/contact/campaigns.</summary>
    public sealed record CampaignBody(string? Name, CampaignChannel Channel, string? Message, DateOnly? AppointmentsOn, IReadOnlyList<Guid>? PatientIds);
    /// <summary>Request body for POST /api/recordreq/requests/{id:guid}/items.</summary>
    public sealed record ItemsBody(IReadOnlyList<RecordItemEdit>? Items);
    /// <summary>Request body for POST /api/s/{token}/open, POST /api/s/{token}/document and others.</summary>
    public sealed record DobBody(DateOnly DateOfBirth);
    /// <summary>Request body for POST /api/s/{token}/sign and POST /api/my/{token}/sign/{signerId:guid}.</summary>
    public sealed record SignBody(DateOnly DateOfBirth, string? TypedName, string? SignaturePngBase64, bool Agree);
    /// <summary>Request body for POST /api/my/{token}/chat.</summary>
    public sealed record PortalChatBody(DateOnly DateOfBirth, Guid? ThreadId, string? Topic, string? Text);

    private static async Task<Dictionary<Guid, (string Name, string? Mrn)>> NamesAsync(PatientsDbContext patients, IEnumerable<Guid> ids)
    {
        var set = ids.Distinct().ToList();
        return await patients.Patients.AsNoTracking().Where(p => set.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => (p.FamilyName.ToUpperInvariant() + ", " + p.GivenNames, (string?)p.Mrn));
    }

    // ------------------------------------------------------------------ portal: patient or proxy
    /// <summary>Opens the portal for the patient's own link or, when the Family and carer access licence is on, a proxy link.</summary>
    public static async Task<PortalViewer> OpenAnyAsync(string token, DateOnly dateOfBirth, HttpContext http, IServiceProvider sp)
    {
        var ip = AuthEndpoints.Workstation(http);
        var (access, p, error) = await sp.GetRequiredService<PortalService>().OpenAsync(token, dateOfBirth, ip);
        if (access is not null && p is not null) return new(access, p, PortalOpenError.None, null, null, null);
        if (error != PortalOpenError.NotFound || !Licensed(sp, ProxyModule.Id)) return new(null, null, error, null, null, null);
        var (g, locked, wrong) = await sp.GetRequiredService<ProxyService>().OpenAsync(token, dateOfBirth, ip);
        if (g is null) return new(null, null, locked ? PortalOpenError.Locked : wrong ? PortalOpenError.WrongDetails : PortalOpenError.NotFound, null, null, null);
        var patient = await sp.GetRequiredService<PatientsDbContext>().Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == g.PatientId);
        if (patient is null) return new(null, null, PortalOpenError.NotFound, null, null, null);
        return new(null, patient, PortalOpenError.None, g.Id, g.Name, g.Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal));
    }

    /// <summary>Extra portal sections from the engagement licences, filtered by what a proxy may see.</summary>
    public static async Task<object> PortalExtrasAsync(IServiceProvider sp, PortalViewer v)
    {
        var p = v.Patient!;
        object? chats = null, signing = null, certificates = null;
        if (Licensed(sp, ContactCentreModule.Id) && v.Can(ProxyScopes.Messages))
            chats = (await sp.GetRequiredService<ContactCentreService>().PatientChatsAsync(p.Id)).Select(c => new { c.Id, c.Topic, status = c.Status.ToString(), c.LastAt });
        if (Licensed(sp, ESignModule.Id) && v.Can(ProxyScopes.Forms))
        {
            var esign = sp.GetRequiredService<ESignService>();
            var list = new List<object>();
            foreach (var r in await esign.ListAsync(p.Id, true))
                foreach (var s in (await esign.SignersAsync(r.Id)).Where(s => s.Via == SignVia.Portal && s.SignedAt is null && (v.IsProxy ? s.Role == SignerRole.Guardian : s.Role == SignerRole.Patient)))
                    list.Add(new { signerId = s.Id, r.Number, r.Title, s.Name, role = s.Role.ToString() });
            signing = list;
        }
        if (Licensed(sp, MedCertsModule.Id) && v.Can(ProxyScopes.Documents))
            certificates = (await sp.GetRequiredService<MedCertService>().PortalAsync(p.Id)).Select(c => new { c.Id, c.Number, kind = MedCertService.KindText(c.Kind), c.From, c.To });
        return new { chats, signing, certificates };
    }

    /// <summary>When every person has signed: builds the signed copy (original pages + signing certificate), files it on the patient record and closes the request.</summary>
    public static async Task<string?> FinishSigningAsync(IServiceProvider sp, Guid requestId, string user)
    {
        var esign = sp.GetRequiredService<ESignService>();
        var r = await esign.GetAsync(requestId);
        if (r is null) return "Not found.";
        var docs = sp.GetRequiredService<DocumentService>();
        var original = await docs.OpenAsync(r.DocumentId, user, null);
        if (original is null) return "The original document could not be opened.";
        var p = await sp.GetRequiredService<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(x => x.Id == r.PatientId);
        var site = await sp.GetRequiredService<BrightPAS.Core.Organisation.OrganisationService>().MainSiteAsync();
        var pdf = EngagementPdf.SignedCopy(original.Value.Bytes, r, await esign.SignersAsync(r.Id), $"{p.GivenNames} {p.FamilyName}", site?.Org.Name ?? "BrightPAS");
        if (pdf is null) return "The original PDF could not be read (it may be password protected).";
        var (row, errors) = await docs.AddAsync(new NewPatientDocument(r.PatientId, original.Value.Meta.BookingId, original.Value.Meta.Category, $"{r.Title} (signed {r.Number})",
            $"{r.Number}-signed.pdf", Convert.ToBase64String(pdf), DocumentSource.Upload), "esign", maxMegabytes: 40);
        if (row is null) return string.Join(" ", errors);
        await esign.CompleteAsync(r.Id, row.Id);
        return null;
    }

    public static void MapEngagementEndpoints(this IEndpointRouteBuilder app)
    {
        MapESign(app);
        MapContact(app);
        MapProxy(app);
        MapMedCerts(app);
        MapRecordRequests(app);
        MapPatientSide(app);
    }

    // ------------------------------------------------------------------ e-signature
    private static void MapESign(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/esign").RequireModule(ESignModule.Id);
        g.MapGet("/requests", async (Guid? patientId, bool? open, ESignService svc, PatientsDbContext patients) =>
        {
            var list = await svc.ListAsync(patientId, open == true);
            var names = await NamesAsync(patients, list.Select(r => r.PatientId));
            return Results.Ok(list.Select(r => new { r.Id, r.Number, r.PatientId, patient = names.GetValueOrDefault(r.PatientId).Name, r.Title, status = r.Status.ToString(), r.CreatedAt, r.CreatedBy, r.CompletedAt, r.SignedDocumentId, r.CancelReason }));
        }).RequireAuthorization(Permissions.EsgAny);
        g.MapGet("/requests/{id:guid}", async (Guid id, ESignService svc) =>
        {
            var r = await svc.GetAsync(id);
            if (r is null) return Results.NotFound();
            var signers = await svc.SignersAsync(id);
            return Results.Ok(new
            {
                r.Id,
                r.Number,
                r.PatientId,
                r.DocumentId,
                r.Title,
                status = r.Status.ToString(),
                r.DocumentSha256,
                r.SignedDocumentId,
                r.CreatedAt,
                r.CreatedBy,
                r.CancelReason,
                signers = signers.Select(s => new { s.Id, s.Order, s.Name, role = s.Role.ToString(), via = s.Via.ToString(), s.SignedAt, s.TypedName, s.RecordedBy, linkExpires = s.TokenHash is null ? null : s.TokenExpiresAt })
            });
        }).RequireAuthorization(Permissions.EsgAny);
        g.MapPost("/requests", async (SignRequestEdit e, ClaimsPrincipal u, HttpContext http, ESignService svc) =>
        {
            var (r, links, errors) = await svc.CreateAsync(e, Me(u));
            if (r is null) return Results.BadRequest(new { errors });
            var baseUrl = await PatientLinks.BaseAsync(http);
            return Results.Ok(new { r.Id, r.Number, links = links.Select(l => new { l.SignerId, url = $"{baseUrl}/s/{l.Token}" }) });
        }).RequireAuthorization(Permissions.EsgSend);
        g.MapGet("/requests/{id:guid}/document", async (Guid id, ClaimsPrincipal u, HttpContext http, ESignService svc, DocumentService docs) =>
        {
            var r = await svc.GetAsync(id);
            if (r is null) return Results.NotFound();
            var f = await docs.OpenAsync(r.DocumentId, Me(u), AuthEndpoints.Workstation(http));
            return f is null ? Results.NotFound() : Results.File(f.Value.Bytes, "application/pdf");
        }).RequireAuthorization(Permissions.EsgAny);
        // In person: the staff member at the screen hands the device to the signer, and is recorded as the witness of the signing.
        g.MapPost("/signers/{id:guid}/sign", async (Guid id, SignatureInput i, ClaimsPrincipal u, HttpContext http, ESignService svc, IServiceProvider sp, EsgDbContext db) =>
        {
            var s = await db.Signers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
            if (s is null) return Results.NotFound();
            var (complete, error) = await svc.SignAsync(id, i, Me(u), AuthEndpoints.Workstation(http));
            if (error is not null) return Bad(error);
            var finish = complete ? await FinishSigningAsync(sp, s.RequestId, Me(u)) : null;
            return Results.Ok(new { complete, warning = finish });
        }).RequireAuthorization(Permissions.EsgSend);
        g.MapPost("/signers/{id:guid}/link", async (Guid id, ClaimsPrincipal u, HttpContext http, ESignService svc) =>
        {
            var (t, error) = await svc.NewLinkAsync(id, Me(u));
            return t is null ? Bad(error!) : Results.Ok(new { url = $"{await PatientLinks.BaseAsync(http)}/s/{t}" });
        }).RequireAuthorization(Permissions.EsgSend);
        g.MapPost("/requests/{id:guid}/cancel", async (Guid id, ReasonBody b, ClaimsPrincipal u, ESignService svc) =>
        {
            var r = await svc.GetAsync(id);
            if (r is null) return Results.NotFound();
            if (!Can(u, Permissions.EsgManage) && !string.Equals(r.CreatedBy, Me(u), StringComparison.OrdinalIgnoreCase)) return Bad("Only the sender or a manager can cancel.");
            return Done(await svc.CancelAsync(id, b.Reason, Me(u)));
        }).RequireAuthorization(Permissions.EsgAny);
    }

    // ------------------------------------------------------------------ contact centre
    private static void MapContact(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/contact").RequireModule(ContactCentreModule.Id);
        g.MapGet("/summary", async (ContactCentreService svc) => Results.Ok(await svc.SummaryAsync())).RequireAuthorization(Permissions.CcAny);
        g.MapGet("/calls", async (bool? callBacks, DateOnly? day, ContactCentreService svc, PatientsDbContext patients) =>
        {
            var list = await svc.CallsAsync(callBacks == true, day);
            var names = await NamesAsync(patients, list.Where(c => c.PatientId is not null).Select(c => c.PatientId!.Value));
            return Results.Ok(list.Select(c => new
            {
                c.Id,
                c.Number,
                direction = c.Direction.ToString(),
                c.PatientId,
                patient = c.PatientId is { } pid ? names.GetValueOrDefault(pid).Name : null,
                c.CallerName,
                c.Phone,
                reason = c.Reason.ToString(),
                c.Notes,
                status = c.Status.ToString(),
                c.CallBackBy,
                c.AssignedTo,
                c.Seconds,
                c.At,
                c.TakenBy,
                c.Outcome
            }));
        }).RequireAuthorization(Permissions.CcAny);
        g.MapPost("/calls", async (CallEdit e, ClaimsPrincipal u, ContactCentreService svc) =>
        {
            var (c, errors) = await svc.LogCallAsync(e, Me(u));
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id, c.Number });
        }).RequireAuthorization(Permissions.CcWork);
        g.MapPost("/calls/{id:guid}/close", async (Guid id, CallClose c, ClaimsPrincipal u, ContactCentreService svc) => Done(await svc.CloseCallAsync(id, c, Me(u)))).RequireAuthorization(Permissions.CcWork);
        g.MapGet("/chats", async (bool? all, ContactCentreService svc, PatientsDbContext patients) =>
        {
            var list = await svc.ChatsAsync(all != true);
            var names = await NamesAsync(patients, list.Select(c => c.PatientId));
            return Results.Ok(list.Select(c => new { c.Id, c.PatientId, patient = names.GetValueOrDefault(c.PatientId).Name, c.Topic, c.StartedBy, status = c.Status.ToString(), c.AssignedTo, c.StartedAt, c.LastAt }));
        }).RequireAuthorization(Permissions.CcAny);
        g.MapGet("/chats/{id:guid}", async (Guid id, ClaimsPrincipal u, ContactCentreService svc, BrightPAS.Core.Audit.AuditWriter audit) =>
        {
            var c = await svc.ChatAsync(id);
            if (c is null) return Results.NotFound();
            await audit.WriteAsync(Me(u), "View", "Chat", id.ToString(), c.PatientId.ToString());
            return Results.Ok(new { c.Id, c.PatientId, c.Topic, c.StartedBy, status = c.Status.ToString(), c.AssignedTo, messages = (await svc.MessagesAsync(id)).Select(m => new { m.FromPatient, m.By, m.Text, m.At }) });
        }).RequireAuthorization(Permissions.CcAny);
        g.MapPost("/chats/{id:guid}/reply", async (Guid id, ChatText b, ClaimsPrincipal u, ContactCentreService svc) => Done(await svc.StaffWriteAsync(id, b.Text, Me(u), DisplayName(u)))).RequireAuthorization(Permissions.CcWork);
        g.MapPost("/chats/{id:guid}/close", async (Guid id, ClaimsPrincipal u, ContactCentreService svc) => Done(await svc.CloseChatAsync(id, Me(u)))).RequireAuthorization(Permissions.CcWork);
        g.MapGet("/campaigns", async (ContactCentreService svc) => Results.Ok((await svc.CampaignsAsync()).Select(c => new
        { c.Id, c.Name, channel = c.Channel.ToString(), c.Message, c.Audience, status = c.Status.ToString(), c.Targets, c.Sent, c.Skipped, c.CreatedAt, c.CreatedBy, c.SentAt, c.SentBy }))).RequireAuthorization(Permissions.CcManage);
        g.MapGet("/campaigns/{id:guid}/targets", async (Guid id, ContactCentreService svc, PatientsDbContext patients) =>
        {
            var list = await svc.TargetsAsync(id);
            var names = await NamesAsync(patients, list.Select(t => t.PatientId));
            return Results.Ok(list.Select(t => new { t.PatientId, patient = names.GetValueOrDefault(t.PatientId).Name, t.To, t.Status, t.At }));
        }).RequireAuthorization(Permissions.CcManage);
        g.MapPost("/campaigns", async (CampaignBody b, ClaimsPrincipal u, ContactCentreService svc, PatientsDbContext patients, IServiceProvider sp) =>
        {
            var ids = new List<Guid>(b.PatientIds ?? []);
            string audience;
            if (b.AppointmentsOn is { } day)
            {
                var theatre = sp.GetRequiredService<BrightPAS.Modules.Theatre.TheatreDbContext>();
                ids.AddRange(await theatre.Appointments.AsNoTracking().Where(a => a.Date == day && a.Status != BrightPAS.Modules.Theatre.AppointmentStatus.Cancelled).Select(a => a.PatientId).ToListAsync());
                audience = $"Appointments on {day:d MMM yyyy}" + (b.PatientIds is { Count: > 0 } ? $" + {b.PatientIds.Count} chosen" : "");
            }
            else audience = $"{ids.Count} chosen patient(s)";
            ids = ids.Distinct().ToList();
            var rows = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id) && p.MergedIntoId == null)
                .Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.MobilePhone, p.Email }).ToListAsync();
            var opted = new HashSet<string>(StringComparer.Ordinal);
            if (Licensed(sp, BrightPAS.Modules.Reminders.RemindersModule.Id))
                opted = (await sp.GetRequiredService<BrightPAS.Modules.Reminders.RemindersDbContext>().OptOuts.AsNoTracking()
                    .Where(o => o.Channel == (b.Channel == CampaignChannel.Email ? BrightPAS.Modules.Reminders.Channel.Email : BrightPAS.Modules.Reminders.Channel.Sms)).Select(o => o.Address).ToListAsync()).ToHashSet(StringComparer.Ordinal);
            var targets = rows.Select(p =>
            {
                var mobile = BrightPAS.Modules.Reminders.Addresses.ToE164(p.MobilePhone);
                var email = BrightPAS.Modules.Reminders.Addresses.NormaliseEmail(p.Email);
                var addr = b.Channel == CampaignChannel.Email ? email : mobile;
                return new CampaignTargetRow(p.Id, $"{p.GivenNames} {p.FamilyName}", mobile, email, addr is not null && opted.Contains(addr));
            }).ToList();
            var (c, errors) = await svc.CreateCampaignAsync(new CampaignEdit(b.Name, b.Channel, b.Message, audience, b.AppointmentsOn, ids), targets, Me(u));
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id, c.Targets });
        }).RequireAuthorization(Permissions.CcManage);
        g.MapPost("/campaigns/{id:guid}/send", async (Guid id, ClaimsPrincipal u, ContactCentreService svc, PatientsDbContext patients, IServiceProvider sp) =>
        {
            if (!Licensed(sp, BrightPAS.Modules.Reminders.RemindersModule.Id)) return Bad("Campaigns are sent through the Reminders module (text and email). Switch it on first.");
            var reminders = sp.GetRequiredService<BrightPAS.Modules.Reminders.ReminderService>();
            var campaign = (await svc.CampaignsAsync()).FirstOrDefault(c => c.Id == id);
            if (campaign is null) return Results.NotFound();
            var channel = campaign.Channel == CampaignChannel.Email ? BrightPAS.Modules.Reminders.Channel.Email : BrightPAS.Modules.Reminders.Channel.Sms;
            var (sent, skipped, error) = await svc.SendCampaignAsync(id,
                async (t, text) => await reminders.QueueCampaignAsync(t.PatientId, channel, text, campaign.Name, $"campaign:{id}:{t.PatientId}", Me(u)) is { Status: BrightPAS.Modules.Reminders.MessageStatus.Queued },
                async pid => await patients.Patients.AsNoTracking().Where(p => p.Id == pid).Select(p => p.PreferredName ?? p.GivenNames).SingleOrDefaultAsync() is { } n ? n.Split(' ')[0] : "",
                Me(u));
            return error is null ? Results.Ok(new { queued = sent, skipped }) : Bad(error);
        }).RequireAuthorization(Permissions.CcManage);
    }

    // ------------------------------------------------------------------ proxy access
    private static void MapProxy(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/proxy").RequireModule(ProxyModule.Id);
        g.MapGet("/grants", async (Guid? patientId, ProxyService svc, PatientsDbContext patients) =>
        {
            var list = await svc.ListAsync(patientId);
            var names = await NamesAsync(patients, list.Select(x => x.PatientId));
            return Results.Ok(list.Select(x => new
            {
                x.Id,
                x.PatientId,
                patient = names.GetValueOrDefault(x.PatientId).Name,
                x.Name,
                x.Relationship,
                x.Mobile,
                x.Email,
                authority = x.Authority.ToString(),
                x.Evidence,
                scopes = x.Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries),
                x.ExpiresOn,
                status = x.Status.ToString(),
                x.CreatedAt,
                x.CreatedBy,
                x.LastUsedAt,
                x.Uses,
                x.RevokeReason
            }));
        }).RequireAuthorization(Permissions.PrxAny);
        g.MapGet("/scopes", () => Results.Ok(ProxyScopes.All)).RequireAuthorization(Permissions.PrxAny);
        g.MapPost("/grants", async (ProxyEdit e, ClaimsPrincipal u, HttpContext http, ProxyService svc) =>
        {
            var (gr, token, errors) = await svc.GrantAsync(e, Me(u));
            return gr is null ? Results.BadRequest(new { errors }) : Results.Ok(new { gr.Id, url = $"{await PatientLinks.BaseAsync(http)}/my/{token}" });
        }).RequireAuthorization(Permissions.PrxManage);
        g.MapPost("/grants/{id:guid}/link", async (Guid id, ClaimsPrincipal u, HttpContext http, ProxyService svc) =>
        {
            var (t, error) = await svc.NewLinkAsync(id, Me(u));
            return t is null ? Bad(error!) : Results.Ok(new { url = $"{await PatientLinks.BaseAsync(http)}/my/{t}" });
        }).RequireAuthorization(Permissions.PrxManage);
        g.MapPost("/grants/{id:guid}/revoke", async (Guid id, ReasonBody b, ClaimsPrincipal u, ProxyService svc) => Done(await svc.RevokeAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.PrxManage);
    }

    // ------------------------------------------------------------------ medical certificates
    private static void MapMedCerts(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/medcerts").RequireModule(MedCertsModule.Id);
        g.MapGet("/certificates", async (Guid? patientId, MedCertService svc, PatientsDbContext patients) =>
        {
            var list = await svc.ListAsync(patientId);
            var names = await NamesAsync(patients, list.Select(x => x.PatientId));
            return Results.Ok(list.Select(c => new
            {
                c.Id,
                c.Number,
                c.PatientId,
                patient = names.GetValueOrDefault(c.PatientId).Name,
                kind = c.Kind.ToString(),
                kindText = MedCertService.KindText(c.Kind),
                c.From,
                c.To,
                c.Reason,
                c.ShowReason,
                c.Restrictions,
                c.CaringFor,
                c.ClinicianName,
                c.Registration,
                c.SharedToPortal,
                c.IssuedAt,
                c.IssuedBy,
                c.VoidedAt,
                c.VoidReason
            }));
        }).RequireAuthorization(Permissions.McAny);
        g.MapPost("/certificates", async (CertEdit e, ClaimsPrincipal u, MedCertService svc) =>
        {
            var (c, errors) = await svc.IssueAsync(e with { ClinicianName = string.IsNullOrWhiteSpace(e.ClinicianName) ? DisplayName(u) : e.ClinicianName }, Me(u));
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id, c.Number });
        }).RequireAuthorization(Permissions.McIssue);
        g.MapPost("/certificates/{id:guid}/void", async (Guid id, ReasonBody b, ClaimsPrincipal u, MedCertService svc) => Done(await svc.VoidAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.McIssue);
        g.MapPost("/certificates/{id:guid}/pdf", async (Guid id, DownloadBody b, ClaimsPrincipal u, MedCertService svc, PatientsDbContext patients, BrightPAS.Core.Organisation.OrganisationService org, SecureExportService export) =>
        {
            var c = await svc.GetAsync(id);
            if (c is null) return Results.NotFound();
            var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == c.PatientId);
            var site = await org.MainSiteAsync();
            return await export.ExportPdfAsync((b.Export ?? new(true, null)) with { Format = "pdf" }, $"Medical-certificate-{c.Number}", pw => EngagementPdf.MedicalCertificate(c, p, site?.Org.Name ?? "BrightPAS", pw), Me(u), "MedicalCertificate", c.PatientId.ToString());
        }).RequireAuthorization(Permissions.McAny);
    }

    // ------------------------------------------------------------------ record requests
    private static void MapRecordRequests(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/recordreq").RequireModule(RecordRequestsModule.Id);
        g.MapGet("/requests", async (bool? all, RecordRequestService svc, PatientsDbContext patients, TimeProvider clock) =>
        {
            var list = await svc.ListAsync(all != true);
            var names = await NamesAsync(patients, list.Select(x => x.PatientId));
            var today = BrightPAS.Core.NzTime.Today(clock);
            return Results.Ok(list.Select(r => new
            {
                r.Id,
                r.Number,
                r.PatientId,
                patient = names.GetValueOrDefault(r.PatientId).Name,
                requesterType = r.RequesterType.ToString(),
                r.RequesterName,
                r.Organisation,
                authority = r.Authority.ToString(),
                r.ReceivedOn,
                r.DueOn,
                overdue = r.Status < RecordRequestStatus.Released && r.DueOn < today,
                status = r.Status.ToString(),
                r.Fee,
                r.FeePaid,
                r.CreatedBy,
                r.CheckedBy,
                r.ReleasedAt
            }));
        }).RequireAuthorization(Permissions.RrAny);
        g.MapGet("/requests/{id:guid}", async (Guid id, RecordRequestService svc, DocumentService docs) =>
        {
            var r = await svc.GetAsync(id);
            if (r is null) return Results.NotFound();
            var items = await svc.ItemsAsync(id);
            var all = await docs.ListAsync(r.PatientId);
            return Results.Ok(new
            {
                request = new
                {
                    r.Id,
                    r.Number,
                    r.PatientId,
                    requesterType = r.RequesterType.ToString(),
                    r.RequesterName,
                    r.Organisation,
                    r.Contact,
                    authority = r.Authority.ToString(),
                    r.AuthorityRef,
                    r.Scope,
                    r.ReceivedOn,
                    r.DueOn,
                    status = r.Status.ToString(),
                    r.Fee,
                    r.FeePaid,
                    r.PaidOn,
                    r.RefusalReason,
                    r.CreatedBy,
                    r.CheckedBy,
                    r.ReleasedAt,
                    r.ReleasedBy
                },
                documents = all.Select(d => new { d.Id, d.Title, d.Category, d.ContentType, d.UploadedAt, chosen = items.FirstOrDefault(i => i.DocumentId == d.Id) is { } i ? new { i.Include, i.WithholdPages, i.WithholdReason } : null }),
            });
        }).RequireAuthorization(Permissions.RrAny);
        g.MapPost("/requests", async (RecordRequestEdit e, ClaimsPrincipal u, RecordRequestService svc) =>
        {
            var (r, errors) = await svc.CreateAsync(e, Me(u));
            return r is null ? Results.BadRequest(new { errors }) : Results.Ok(new { r.Id, r.Number, r.DueOn });
        }).RequireAuthorization(Permissions.RrWork);
        g.MapPost("/requests/{id:guid}/items", async (Guid id, ItemsBody b, ClaimsPrincipal u, RecordRequestService svc) => Done(await svc.SetItemsAsync(id, b.Items ?? [], Me(u)))).RequireAuthorization(Permissions.RrWork);
        g.MapPost("/requests/{id:guid}/decide", async (Guid id, RecordDecision d, ClaimsPrincipal u, RecordRequestService svc) =>
        {
            if (d.Status == RecordRequestStatus.Ready && !Can(u, Permissions.RrRelease)) return Bad("Your role can't do the release check.");
            return Done(await svc.DecideAsync(id, d, Me(u)));
        }).RequireAuthorization(Permissions.RrAny);
        // The release pack is always password protected: it leaves the organisation.
        g.MapPost("/requests/{id:guid}/pack", async (Guid id, DownloadBody b, ClaimsPrincipal u, HttpContext http, RecordRequestService svc, DocumentService docs, PatientsDbContext patients,
            BrightPAS.Core.Organisation.OrganisationService org, SecureExportService export) =>
        {
            var r = await svc.GetAsync(id);
            if (r is not { Status: RecordRequestStatus.Ready or RecordRequestStatus.Released }) return Bad("The request must pass the second-person check (Ready) first.");
            if (b.Export is not { Protect: true, Password.Length: > 0 }) return Bad("Records released to someone outside need a password. Tell them the password by phone, not in the same email.");
            var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == r.PatientId);
            var items = new List<EngagementPdf.PackItem>();
            foreach (var i in (await svc.ItemsAsync(id)).Where(i => i.Include))
            {
                var f = await docs.OpenAsync(i.DocumentId, Me(u), AuthEndpoints.Workstation(http));
                var isPdf = f is not null && string.Equals(f.Value.Meta.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase);
                items.Add(new(i.Title, isPdf ? f!.Value.Bytes : null, RecordRequestService.ParsePages(i.WithholdPages), i.WithholdReason));
            }
            var site = await org.MainSiteAsync();
            var result = await export.ExportPdfAsync(b.Export with { Format = "pdf" }, $"Records-release-{r.Number}", pw => EngagementPdf.ReleasePack(r, p, items, site?.Org.Name ?? "BrightPAS", pw), Me(u), "RecordRelease", r.PatientId.ToString());
            await svc.MarkReleasedAsync(id, Me(u));
            return result;
        }).RequireAuthorization(Permissions.RrRelease);
    }

    // ------------------------------------------------------------------ patient side (public links)
    private static void MapPatientSide(IEndpointRouteBuilder app)
    {
        // The signing link: secret link + the patient's date of birth; 5 wrong dates lock it for 30 minutes.
        var s = app.MapGroup("/api/s/{token}").RequireModule(ESignModule.Id).RequireRateLimiting("patient-links").AllowAnonymous();
        s.MapPost("/open", async (string token, DobBody b, HttpContext http, ESignService svc) =>
        {
            var (signer, r, error) = await svc.OpenByTokenAsync(token, b.DateOfBirth, AuthEndpoints.Workstation(http));
            if (signer is null || r is null) return error is null ? Results.NotFound() : Bad(error);
            return Results.Ok(new { r.Number, r.Title, signer = signer.Name, role = signer.Role.ToString() });
        });
        s.MapPost("/document", async (string token, DobBody b, HttpContext http, ESignService svc, DocumentService docs) =>
        {
            var (signer, r, error) = await svc.OpenByTokenAsync(token, b.DateOfBirth, AuthEndpoints.Workstation(http));
            if (signer is null || r is null) return error is null ? Results.NotFound() : Bad(error);
            var f = await docs.OpenAsync(r.DocumentId, "patient-portal", AuthEndpoints.Workstation(http));
            return f is null ? Results.NotFound() : Results.File(f.Value.Bytes, "application/pdf");
        });
        s.MapPost("/sign", async (string token, SignBody b, HttpContext http, ESignService svc, IServiceProvider sp) =>
        {
            var (signer, r, error) = await svc.OpenByTokenAsync(token, b.DateOfBirth, AuthEndpoints.Workstation(http));
            if (signer is null || r is null) return error is null ? Results.NotFound() : Bad(error);
            var (complete, e) = await svc.SignAsync(signer.Id, new SignatureInput(b.TypedName, b.SignaturePngBase64, b.Agree), null, AuthEndpoints.Workstation(http));
            if (e is not null) return Bad(e);
            if (complete) await FinishSigningAsync(sp, r.Id, "esign");
            return Results.Ok(new { complete });
        });

        // Portal additions (patient or proxy): web chat, signing, certificates.
        var my = app.MapGroup("/api/my/{token}").RequireModule(PortalModule.Id).RequireRateLimiting("patient-portal").AllowAnonymous();
        my.MapPost("/chat", async (string token, PortalChatBody b, HttpContext http, IServiceProvider sp) =>
        {
            var v = await OpenAnyAsync(token, b.DateOfBirth, http, sp);
            if (v.Patient is null) return PortalEndpoints.OpenError(v.Error);
            if (!Licensed(sp, ContactCentreModule.Id) || !v.Can(ProxyScopes.Messages)) return Bad("Messages are not available – please phone us.");
            var cc = sp.GetRequiredService<ContactCentreService>();
            if (b.Text is null && b.ThreadId is { } id)
            {
                var t = await cc.ChatAsync(id);
                if (t is null || t.PatientId != v.Patient.Id) return Results.NotFound();
                return Results.Ok(new { t.Id, t.Topic, status = t.Status.ToString(), messages = (await cc.MessagesAsync(id)).Select(m => new { m.FromPatient, m.By, m.Text, m.At }) });
            }
            var (thread, error) = await cc.PatientWriteAsync(v.Patient.Id, v.ProxyName ?? "Patient", b.ThreadId, b.Topic, b.Text);
            return thread is null ? Bad(error!) : Results.Ok(new { thread.Id });
        });
        my.MapPost("/sign/{signerId:guid}/document", async (string token, Guid signerId, DobBody b, HttpContext http, IServiceProvider sp) =>
        {
            var v = await OpenAnyAsync(token, b.DateOfBirth, http, sp);
            if (v.Patient is null) return PortalEndpoints.OpenError(v.Error);
            var r = await PortalSignerAsync(sp, v, signerId);
            if (r is null) return Results.NotFound();
            var f = await sp.GetRequiredService<DocumentService>().OpenAsync(r.DocumentId, v.By, AuthEndpoints.Workstation(http));
            return f is null ? Results.NotFound() : Results.File(f.Value.Bytes, "application/pdf");
        });
        my.MapPost("/sign/{signerId:guid}", async (string token, Guid signerId, SignBody b, HttpContext http, IServiceProvider sp) =>
        {
            var v = await OpenAnyAsync(token, b.DateOfBirth, http, sp);
            if (v.Patient is null) return PortalEndpoints.OpenError(v.Error);
            var r = await PortalSignerAsync(sp, v, signerId);
            if (r is null) return Results.NotFound();
            var (complete, e) = await sp.GetRequiredService<ESignService>().SignAsync(signerId, new SignatureInput(b.TypedName, b.SignaturePngBase64, b.Agree), null, AuthEndpoints.Workstation(http));
            if (e is not null) return Bad(e);
            if (complete) await FinishSigningAsync(sp, r.Id, "esign");
            return Results.Ok(new { complete });
        });
        my.MapPost("/certificates/{id:guid}", async (string token, Guid id, DobBody b, HttpContext http, IServiceProvider sp) =>
        {
            var v = await OpenAnyAsync(token, b.DateOfBirth, http, sp);
            if (v.Patient is null) return PortalEndpoints.OpenError(v.Error);
            if (!Licensed(sp, MedCertsModule.Id) || !v.Can(ProxyScopes.Documents)) return Results.NotFound();
            var c = (await sp.GetRequiredService<MedCertService>().PortalAsync(v.Patient.Id)).FirstOrDefault(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var site = await sp.GetRequiredService<BrightPAS.Core.Organisation.OrganisationService>().MainSiteAsync();
            await sp.GetRequiredService<BrightPAS.Core.Audit.AuditWriter>().WriteAsync(v.By, "Download", "MedicalCertificate", c.Id.ToString(), c.PatientId.ToString(), workstation: AuthEndpoints.Workstation(http));
            return Results.File(EngagementPdf.MedicalCertificate(c, v.Patient, site?.Org.Name ?? "BrightPAS", null), "application/pdf", $"Medical-certificate-{c.Number}.pdf");
        });
    }

    /// <summary>The waiting portal signer this viewer may sign as: the patient signs as Patient; a proxy only as Guardian (and needs the forms area).</summary>
    private static async Task<SignRequest?> PortalSignerAsync(IServiceProvider sp, PortalViewer v, Guid signerId)
    {
        if (!Licensed(sp, ESignModule.Id) || !v.Can(ProxyScopes.Forms)) return null;
        var db = sp.GetRequiredService<EsgDbContext>();
        var s = await db.Signers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == signerId);
        if (s is null || s.Via != SignVia.Portal || s.SignedAt is not null || (v.IsProxy ? s.Role != SignerRole.Guardian : s.Role != SignerRole.Patient)) return null;
        var r = await db.Requests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == s.RequestId);
        return r is { Status: SignStatus.Waiting } && r.PatientId == v.Patient!.Id ? r : null;
    }
}
