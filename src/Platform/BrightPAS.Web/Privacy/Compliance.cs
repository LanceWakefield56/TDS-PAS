using System.Globalization;
using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Data;
using BrightPAS.Core.Privacy;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Privacy;

/// <summary>One row of the controls map: what an assessor asks for, how BrightPAS meets it, and where it sits in each framework.</summary>
public sealed record ControlRow(string Id, string Title, string How, string Owner, string Iso27001, string Nzism, string Ism, string Dspt, string Hipaa, string Status, string Detail);

/// <summary>
/// 0.50.0 (ADR 0067): the compliance controls map – BrightPAS's security and privacy controls mapped to ISO/IEC 27001:2022 Annex A,
/// the NZ Information Security Manual, the Australian ISM, the NHS Data Security and Protection Toolkit (the ten data security
/// standards) and the HIPAA Security Rule, with the live state of each control read from this installation. It is a starting point for
/// the organisation's assessor, not a certificate: references are to the framework areas, to be checked against the current versions.
/// </summary>
public sealed class ComplianceService(SystemHealthService health, SettingsService settings, PasDbContext db, PasIdentityDbContext identity, TimeProvider clock)
{
    /// <summary>Input to ComplianceService.State.</summary>
    private sealed record Control(string Id, string Title, string How, string Owner, string Iso, string Nzism, string Ism, string Dspt, string Hipaa);

    private static readonly Control[] Controls =
    [
        new("AC-1", "Multi-factor sign-in for every staff member", "Every account needs a password and an authenticator code (or a trusted Microsoft 365 / single sign-on MFA). Codes work once; failed attempts lock the account.", "BrightPAS",
            "A.8.5 Secure authentication", "16.1 Identification, authentication and authorisation", "System hardening – authentication (MFA)", "4 Managing data access", "164.312(d) Person or entity authentication"),
        new("AC-2", "Least privilege by role", "Roles carry only the permissions they need; administrators edit roles; patient details on lists are limited by role; administration only on site or over VPN.", "Both",
            "A.5.15 Access control; A.5.18 Access rights; A.8.2 Privileged access rights", "16.2 Privileged access", "Access to systems and their resources", "4 Managing data access", "164.312(a)(1) Access control; 164.308(a)(4) Information access management"),
        new("AC-3", "Emergency (break-glass) access is reviewed", "Break-glass needs a reason, expires, alerts the Privacy Officer and must be reviewed.", "Both",
            "A.5.15 Access control; A.8.2 Privileged access rights", "16.1 Identification, authentication and authorisation", "Access to systems and their resources", "4 Managing data access", "164.312(a)(2)(ii) Emergency access procedure"),
        new("AC-4", "Joiners and leavers through the organisation's identity service", "Microsoft 365 or any OpenID Connect provider; accounts are never created by sign-in; deactivating stops access at once.", "Both",
            "A.5.16 Identity management; A.5.18 Access rights", "16.1 Identification, authentication and authorisation", "Access to systems and their resources", "4 Managing data access", "164.308(a)(3)(ii)(C) Termination procedures"),
        new("AC-5", "Automatic sign-out", "Idle sessions end and the sign-in cookie expires; shared computers can sign out quickly.", "BrightPAS",
            "A.8.5 Secure authentication", "16.1 Identification, authentication and authorisation", "System hardening – session management", "4 Managing data access", "164.312(a)(2)(iii) Automatic logoff"),
        new("LG-1", "Tamper-evident audit trail", "Every view, change, export and sign-in is recorded in a hash-chained audit log that cannot be edited; the chain can be checked on the Audit page.", "BrightPAS",
            "A.8.15 Logging", "16.6 Event logging and auditing", "Event logging and monitoring", "9 IT protection", "164.312(b) Audit controls; 164.312(c)(1) Integrity"),
        new("LG-2", "Audit copied to security monitoring (SIEM)", "Administration › Security › Audit copy sends every event once, in order, by syslog (TLS) or files.", "Both",
            "A.8.16 Monitoring activities", "16.6 Event logging and auditing", "Event logging and monitoring – centralised logging", "9 IT protection", "164.308(a)(1)(ii)(D) Information system activity review"),
        new("CR-1", "Encryption at rest", "Documents and stored secrets are encrypted by BrightPAS; the database and backups by SQL Server TDE (Setup → 8).", "Both",
            "A.8.24 Use of cryptography", "17 Cryptography", "Cryptography – data at rest", "9 IT protection", "164.312(a)(2)(iv) Encryption and decryption"),
        new("CR-2", "Encryption in transit", "HTTPS only (HSTS); interfaces offer TLS (MLLP, DICOM, syslog); exports are AES-256 encrypted ZIPs.", "Both",
            "A.8.24 Use of cryptography; A.5.14 Information transfer", "17 Cryptography", "Cryptography – data in transit", "9 IT protection", "164.312(e)(1) Transmission security"),
        new("CR-3", "Key recovery", "Encryption keys are sealed inside the database under a recovery key kept offline, so a backup can be restored on new hardware.", "Both",
            "A.8.24 Use of cryptography", "17 Cryptography", "Cryptography – key management", "7 Continuity planning", "164.308(a)(7)(ii)(B) Disaster recovery plan"),
        new("BC-1", "Backups and tested restores", "Nightly full and frequent log backups with a second copy; a restore is tested every week and shown on System health.", "Both",
            "A.8.13 Information backup; A.5.30 ICT readiness for business continuity", "6.4 Business continuity and disaster recovery", "Data backup and restoration", "7 Continuity planning", "164.308(a)(7)(ii)(A) Data backup plan"),
        new("BC-2", "Resilience", "Several web servers can share one database; background jobs move to another server if one stops.", "Both",
            "A.8.14 Redundancy of information processing facilities", "6.4 Business continuity and disaster recovery", "System management – availability", "7 Continuity planning", "164.308(a)(7) Contingency plan"),
        new("DP-1", "Controlled exports", "Every export can be (or must be, by policy) a password-protected encrypted file, and is audited.", "BrightPAS",
            "A.5.14 Information transfer; A.8.12 Data leakage prevention", "20 Data management", "Data transfers", "1 Personal confidential data", "164.312(e)(1) Transmission security"),
        new("DP-2", "Data residency and cloud services", "Administration › Data residency lists every outside connection; the strict switch keeps patient information in the country.", "Both",
            "A.5.23 Information security for use of cloud services", "22.1 Cloud computing", "Cloud services", "10 Accountable suppliers", "164.308(b)(1) Business associate contracts"),
        new("PR-1", "Patients' privacy requests answered on time", "Privacy requests register with due dates by country, and a patient's own copy (record + who viewed it) as an encrypted export.", "Both",
            "A.5.34 Privacy and protection of PII", "Privacy (HIPC rules 6 and 7)", "Privacy Act 1988 (APP 12, 13)", "1 Personal confidential data", "Privacy Rule 164.524 Access; 164.526 Amendment"),
        new("IR-1", "Incidents reported and followed up", "Incident register with actions and disclosure; break-glass and failed sign-ins in the audit log.", "Your organisation",
            "A.5.24–A.5.26 Incident management", "7 Information security incidents", "Cyber security incidents", "6 Responding to incidents", "164.308(a)(6) Security incident procedures"),
        new("VM-1", "Supported, patched software", "Each release lists its components (SBOM) and stops on known-vulnerable packages; the organisation patches Windows and SQL Server.", "Both",
            "A.8.8 Management of technical vulnerabilities", "12.4 Product patching and updating", "System management – patching", "8 Unsupported systems", "164.308(a)(1)(ii)(B) Risk management"),
    ];

    private static (string, string) FromHealth(IReadOnlyList<HealthItem> items, params string[] names)
    {
        var found = items.Where(i => names.Contains(i.Name, StringComparer.Ordinal)).ToList();
        if (found.Count == 0) return ("info", "Not recorded on this installation yet.");
        var worst = found.Any(i => i.Level == "fail") ? "fail" : found.Any(i => i.Level == "warn") ? "warn" : found.All(i => i.Level == "info") ? "info" : "ok";
        return (worst, string.Join(" ", found.Select(i => i.Detail)));
    }

    public async Task<IReadOnlyList<ControlRow>> MapAsync(CancellationToken ct = default)
    {
        var items = await health.CheckAsync(ct);
        var now = clock.GetUtcNow();
        var today = NzTime.NzDate(now);
        var forward = await settings.GetAsync(AuditForwarder.ModeKey, ct) ?? "off";
        var strict = await settings.GetAsync(DataResidency.StrictKey, ct) == "on";
        var sso = await settings.GetAsync(OidcSignInService.EnabledKey, ct) == "true" || await settings.GetAsync(MicrosoftSignInService.EnabledKey, ct) == "true";
        var exportPolicy = (await settings.SecurityAsync(ct)).ExportProtection;
        var unreviewed = await identity.BreakGlassGrants.CountAsync(g => g.ReviewStatus == BreakGlassReviewStatus.Pending && g.ExpiresAt < now, ct);
        var overdue = await db.PrivacyRequests.CountAsync(r => (r.Status == "Open" || r.Status == "Extended") && (r.ExtendedTo ?? r.DueOn) < today, ct);
        var open = await db.PrivacyRequests.CountAsync(r => r.Status == "Open" || r.Status == "Extended", ct);

        (string, string) State(Control c) => c.Id switch
        {
            "AC-1" => ("ok", "Built in: MFA is always required."),
            "AC-3" => unreviewed == 0 ? ("ok", "No break-glass use waiting for review.") : ("warn", $"{unreviewed} break-glass use(s) waiting for the Privacy Officer's review."),
            "AC-4" => sso ? ("ok", "Staff sign in with the organisation's identity service.") : ("info", "Staff use BrightPAS accounts. Optional: Microsoft 365 or single sign-on (Administration › Security)."),
            "LG-2" => forward != "off" ? FromForward(items) : ("warn", "Not set up. Administration › Security › Audit copy."),
            "CR-1" => FromHealth(items, "Database encrypted at rest (TDE)"),
            "CR-3" => FromHealth(items, "Key recovery"),
            "BC-1" => FromHealth(items, "Nightly backup", "Restore test", "Second copy"),
            "BC-2" => items.Count(i => i.Area == "Servers") > 1 ? ("ok", "Several web servers.") : ("info", "One web server. Optional for large sites: web farm (install guide H66)."),
            "DP-1" => exportPolicy == ExportProtection.Required ? ("ok", "Policy: every export must be password-protected.") : ("warn", "Staff may export without a password. Administration › Security › require protection."),
            "DP-2" => strict ? ("ok", "Patient information kept in the country (strict).") : ("info", "Review Administration › Data residency; switch strict on if your policy needs it."),
            "PR-1" => overdue > 0 ? ("fail", $"{overdue} privacy request(s) overdue.") : ("ok", open == 0 ? "No open privacy requests." : $"{open} open, none overdue."),
            _ => ("info", c.Owner == "Your organisation" ? "Your organisation's process; BrightPAS supports it." : "Built in."),
        };
        (string, string) FromForward(IReadOnlyList<HealthItem> _) => ("ok", $"Audit copy is on ({forward}).");

        return Controls.Select(c => { var (s, d) = State(c); return new ControlRow(c.Id, c.Title, c.How, c.Owner, c.Iso, c.Nzism, c.Ism, c.Dspt, c.Hipaa, s, d); }).ToList();
    }

    public static string Csv(IReadOnlyList<ControlRow> rows)
    {
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var sb = new StringBuilder("Id,Control,How BrightPAS meets it,Responsibility,ISO/IEC 27001:2022,NZISM,Australian ISM,NHS DSPT,HIPAA,Status,Detail\r\n");
        foreach (var r in rows)
            sb.Append(string.Join(',', new[] { r.Id, r.Title, r.How, r.Owner, r.Iso27001, r.Nzism, r.Ism, r.Dspt, r.Hipaa, r.Status, r.Detail }.Select(Q))).Append("\r\n");
        return sb.ToString();
    }
}

/// <summary>Request body for POST /api/privacy/requests/.</summary>
public sealed record PrivacyRequestNew(string Kind, Guid? PatientId, string RequestedBy, string? Details, DateOnly? ReceivedOn);
/// <summary>Request body for PUT /api/privacy/requests/{id:guid}.</summary>
public sealed record PrivacyRequestEdit(string Status, string? Outcome, DateOnly? ExtendedTo, string? ExtensionReason);

/// <summary>0.50.0: the privacy requests register (Privacy Officer) and the patient's own copy.</summary>
public sealed class PrivacyRequestService(PasDbContext db, BrightPAS.Core.Audit.AuditWriter audit, TimeProvider clock)
{
    public async Task<(PrivacyRequest? Request, IReadOnlyList<string> Errors)> AddAsync(PrivacyRequestNew n, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!PrivacyDeadlines.Kinds.Contains(n.Kind, StringComparer.Ordinal)) errors.Add("Choose the kind of request.");
        if (string.IsNullOrWhiteSpace(n.RequestedBy) || n.RequestedBy.Trim().Length > 200) errors.Add("Enter who made the request (up to 200 characters).");
        if (n.Details is { Length: > 2000 }) errors.Add("Details are up to 2000 characters.");
        var today = NzTime.NzDate(clock.GetUtcNow());
        var received = n.ReceivedOn ?? today;
        if (received > today || received < today.AddYears(-1)) errors.Add("The date received must be in the last year and not in the future.");
        if (errors.Count > 0) return (null, errors);
        var r = new PrivacyRequest
        {
            Kind = n.Kind,
            PatientId = n.PatientId,
            RequestedBy = n.RequestedBy.Trim(),
            Details = n.Details?.Trim() ?? "",
            ReceivedOn = received,
            DueOn = PrivacyDeadlines.Due(Regional.CountryCode, received),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.PrivacyRequests.Add(r);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PrivacyRequest", r.Id.ToString(), n.PatientId?.ToString(), $"{r.Kind} request received {received:yyyy-MM-dd}", ct: ct);
        return (r, errors);
    }

    public async Task<IReadOnlyList<string>> UpdateAsync(Guid id, PrivacyRequestEdit e, string user, CancellationToken ct = default)
    {
        var r = await db.PrivacyRequests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Not found."];
        var errors = new List<string>();
        if (!PrivacyDeadlines.Statuses.Contains(e.Status, StringComparer.Ordinal)) errors.Add("Choose a status.");
        if (e.Status == "Extended" && (e.ExtendedTo is null || e.ExtendedTo <= r.DueOn || string.IsNullOrWhiteSpace(e.ExtensionReason)))
            errors.Add("An extension needs a new date after the due date and the reason given to the requester.");
        if (e.Status is "Completed" or "Refused" && string.IsNullOrWhiteSpace(e.Outcome)) errors.Add("Record the outcome (what was given, corrected or refused, and why).");
        if (e.Outcome is { Length: > 2000 } || e.ExtensionReason is { Length: > 500 }) errors.Add("The text is too long.");
        if (errors.Count > 0) return errors;
        r.Status = e.Status; r.Outcome = e.Outcome?.Trim();
        if (e.Status == "Extended") { r.ExtendedTo = e.ExtendedTo; r.ExtensionReason = e.ExtensionReason!.Trim(); }
        if (e.Status is "Completed" or "Refused" or "Withdrawn") { r.ClosedAt = clock.GetUtcNow(); r.ClosedBy = user; } else { r.ClosedAt = null; r.ClosedBy = null; }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "PrivacyRequest", r.Id.ToString(), r.PatientId?.ToString(), $"Status {r.Status}", ct: ct);
        return errors;
    }

    /// <summary>Who has looked at or changed the patient's record (from the audit log) – part of the patient's own copy.</summary>
    public async Task<IReadOnlyList<object>> AccessLogAsync(Guid patientId, CancellationToken ct = default)
    {
        var pid = patientId.ToString();
        return await db.AuditEvents.AsNoTracking().Where(a => a.PatientId == pid).OrderByDescending(a => a.Sequence).Take(5000)
            .Select(a => (object)new { a.OccurredAt, a.UserId, a.Action, a.EntityType, a.Reason }).ToListAsync(ct);
    }
}

/// <summary>The compliance control map and privacy requests.</summary>
public static class ComplianceEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static readonly System.Text.Json.JsonSerializerOptions Indented = new(System.Text.Json.JsonSerializerOptions.Web) { WriteIndented = true };

    public static void MapCompliance(this IEndpointRouteBuilder app)
    {
        var c = app.MapGroup("/api/admin/compliance").RequireAuthorization(Permissions.AuditView);
        c.MapGet("/", async (ComplianceService svc) => Results.Ok(new { controls = await svc.MapAsync(), country = Regional.CountryCode }));
        c.MapPost("/export", async (ExportRequest r, ClaimsPrincipal u, ComplianceService svc, SecureExportService export, TimeProvider clock) =>
        {
            var name = $"brightpas-controls-{NzTime.NzDate(clock.GetUtcNow()):yyyyMMdd}.csv";
            return await export.ExportAsync(r.Export, Path.GetFileNameWithoutExtension(name), [new(name, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(ComplianceService.Csv(await svc.MapAsync()))).ToArray())], Me(u), "ComplianceMap");
        });

        var p = app.MapGroup("/api/privacy/requests").RequireAuthorization(Permissions.AuditView);
        p.MapGet("/", async (bool? all, PasDbContext db, TimeProvider clock) =>
        {
            var today = NzTime.NzDate(clock.GetUtcNow());
            var q = db.PrivacyRequests.AsNoTracking();
            if (all != true) q = q.Where(r => r.Status == "Open" || r.Status == "Extended");
            var list = await q.OrderBy(r => r.ExtendedTo ?? r.DueOn).Take(500).ToListAsync();
            return Results.Ok(new
            {
                rule = PrivacyDeadlines.Rule(Regional.CountryCode),
                kinds = PrivacyDeadlines.Kinds,
                statuses = PrivacyDeadlines.Statuses,
                requests = list.Select(r => new
                {
                    r.Id,
                    r.Kind,
                    r.PatientId,
                    r.RequestedBy,
                    r.Details,
                    r.ReceivedOn,
                    r.DueOn,
                    r.ExtendedTo,
                    r.ExtensionReason,
                    r.Status,
                    r.Outcome,
                    r.CreatedBy,
                    r.ClosedAt,
                    overdue = r.Status is "Open" or "Extended" && (r.ExtendedTo ?? r.DueOn) < today,
                }),
            });
        });
        p.MapPost("/", async (PrivacyRequestNew n, ClaimsPrincipal u, PrivacyRequestService svc) =>
        {
            var (r, errors) = await svc.AddAsync(n, Me(u));
            return r is null ? Results.BadRequest(new { errors }) : Results.Ok(new { r.Id, r.DueOn });
        });
        p.MapPut("/{id:guid}", async (Guid id, PrivacyRequestEdit e, ClaimsPrincipal u, PrivacyRequestService svc) =>
        {
            var errors = await svc.UpdateAsync(id, e, Me(u));
            return errors.Count == 0 ? Results.Ok() : errors[0] == "Not found." ? Results.NotFound() : Results.BadRequest(new { errors });
        });
        p.MapPost("/{id:guid}/copy", async (Guid id, ExportRequest r, ClaimsPrincipal u, HttpContext http, PasDbContext db, PrivacyRequestService svc, SecureExportService export, IServiceProvider sp) =>
        {
            var req = await db.PrivacyRequests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
            if (req?.PatientId is not { } pid) return Results.BadRequest(new { errors = new[] { "Link the request to a patient first." } });
            var pack = await BrightPAS.Web.Api.PatientRecordsEndpoints.TransferPackAsync(pid, sp, Me(u), BrightPAS.Web.Api.AuthEndpoints.Workstation(http));
            if (pack is null) return Results.NotFound();
            var body = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { request = new { req.Kind, req.ReceivedOn }, record = pack, whoAccessed = await svc.AccessLogAsync(pid) },
                Indented);
            var name = $"patient-copy-{pid.ToString("N")[..8]}.json";
            return await export.ExportAsync(r.Export, Path.GetFileNameWithoutExtension(name), [new(name, body)], Me(u), "PrivacyCopy", pid.ToString());
        });
    }

    /// <summary>Request body for POST /api/admin/compliance/export and POST /api/privacy/requests/{id:guid}/copy.</summary>
    public sealed record ExportRequest(ExportOptions? Export);
}
