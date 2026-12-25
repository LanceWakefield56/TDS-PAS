using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Access;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace BrightPAS.Web.Security;

/// <summary>Request body for PUT /api/access/settings.</summary>
public sealed record AccessSettingsDto(bool Passkeys, bool SmartCard, bool CardRevocationCheck, bool Badge, int BadgeShiftHours, int AutoLockDays, int KeyRotationDays);
/// <summary>Returned by AccessService.CredentialsAsync and AccessService.AddCredentialAsync.</summary>
public sealed record CredentialRow(Guid Id, string Kind, string UserName, string DisplayName, string Hint, string? Label, bool IsActive, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt);
/// <summary>Request body for POST /api/access/credentials.</summary>
public sealed record CredentialAdd(string Kind, string UserName, string Value, string? Pin, string? Label);
/// <summary>Returned by AccessService.PrivilegedAsync.</summary>
public sealed record PrivilegedRow(string UserName, string DisplayName, bool IsActive, bool Mfa, int Passkeys, DateTimeOffset? LastSignInAt, IReadOnlyList<string> Roles, IReadOnlyList<string> Powers);
/// <summary>Request body for POST /api/access/reviews.</summary>
public sealed record ReviewStart(string Name, string Scope, DateOnly DueDate);
/// <summary>Request body for POST /api/access/reviews/{id:guid}/decide.</summary>
public sealed record ReviewDecision(Guid ItemId, string Decision, string? RemoveRoles, string? Note);
/// <summary>Returned by AccessService.ReviewsAsync.</summary>
public sealed record ReviewRow(Guid Id, string Number, string Name, string Scope, DateTimeOffset StartedAt, string StartedBy, DateOnly DueDate, string Status, int Items, int Decided, DateTimeOffset? ClosedAt);
/// <summary>Returned by AccessService.Keys and AccessService.RotateAsync.</summary>
public sealed record KeyRow(Guid Id, DateTimeOffset Created, DateTimeOffset Activation, DateTimeOffset Expiration, bool Revoked, bool Current);
/// <summary>Returned by AccessService.UnusedAsync.</summary>
public sealed record UnusedRow(string UserName, string DisplayName, DateTimeOffset? LastSignInAt, int Days);

/// <summary>
/// 0.86.0 (ADR 0103): security and access – sign-in options (passkeys, smart cards, badge tap), privileged accounts, access reviews,
/// auto-lock of unused accounts and encryption key rotation. Every option is off by default so upgrades sign in exactly as before.
/// </summary>
public sealed class AccessService(PasDbContext db, UserManager<PasUser> users, UserAdminService admin, RoleAdminService roles,
    SettingsService settings, AuditWriter audit, TimeProvider clock, IKeyManager keys)
{
    public const string PasskeysKey = "security.passkeys";
    public const string SmartCardKey = "security.smartcard";
    public const string CardRevocationKey = "security.cardRevocationCheck";
    public const string BadgeKey = "security.badge";
    public const string BadgeShiftKey = "security.badgeShiftHours";
    public const string AutoLockKey = "security.autoLockDays";
    public const string KeyRotationKey = "security.keyRotationDays";
    /// <summary>0.90: the card authority (CA) certificates, PEM, that smart cards must chain to. Empty = the server's own trusted roots.</summary>
    public const string CardRootsKey = "security.cardRoots";
    /// <summary>Client authentication (1.3.6.1.5.5.7.3.2) and smart card logon (1.3.6.1.4.1.311.20.2.2).</summary>
    public static readonly string[] CardUsages = ["1.3.6.1.5.5.7.3.2", "1.3.6.1.4.1.311.20.2.2"];

    /// <summary>Permissions that make an account "privileged": they can change who can do what, or reach every record.</summary>
    public static readonly IReadOnlyList<string> PrivilegedPowers =
    [
        Permissions.UsersManage, Permissions.ModulesManage, Permissions.OrganisationManage, Permissions.IntegrationManage,
        Permissions.DatabaseMove, Permissions.AccessManage, Permissions.ResilienceManage, Permissions.HospitalsAllSites,
    ];

    public async Task<AccessSettingsDto> SettingsAsync() => new(
        await OnAsync(PasskeysKey), await OnAsync(SmartCardKey), await settings.GetAsync(CardRevocationKey) != "off", await OnAsync(BadgeKey),
        await IntAsync(BadgeShiftKey, 12), await IntAsync(AutoLockKey, 0), await IntAsync(KeyRotationKey, 90));

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(AccessSettingsDto s, string actor)
    {
        var errors = new List<string>();
        if (s.BadgeShiftHours is < 1 or > 16) errors.Add("A badge tap can follow a full sign-in by 1 to 16 hours.");
        if (s.AutoLockDays != 0 && s.AutoLockDays is < 14 or > 730) errors.Add("Auto-lock after 14 to 730 days without signing in (0 = off).");
        if (s.KeyRotationDays is < 7 or > 365) errors.Add("Change encryption keys every 7 to 365 days.");
        if (errors.Count > 0) return errors;
        await settings.SetAsync(PasskeysKey, s.Passkeys ? "on" : "off", actor);
        await settings.SetAsync(SmartCardKey, s.SmartCard ? "on" : "off", actor);
        await settings.SetAsync(CardRevocationKey, s.CardRevocationCheck ? "on" : "off", actor);
        await settings.SetAsync(BadgeKey, s.Badge ? "on" : "off", actor);
        await settings.SetAsync(BadgeShiftKey, s.BadgeShiftHours.ToString(CultureInfo.InvariantCulture), actor);
        await settings.SetAsync(AutoLockKey, s.AutoLockDays.ToString(CultureInfo.InvariantCulture), actor);
        await settings.SetAsync(KeyRotationKey, s.KeyRotationDays.ToString(CultureInfo.InvariantCulture), actor);
        await audit.WriteAsync(actor, "AccessSettingsChanged", "Setting", "security",
            reason: $"passkeys {s.Passkeys}, card {s.SmartCard}, badge {s.Badge} ({s.BadgeShiftHours} h), auto-lock {s.AutoLockDays} d, keys {s.KeyRotationDays} d");
        return errors;
    }

    public async Task<bool> OnAsync(string key) => await settings.GetAsync(key) == "on";

    private async Task<int> IntAsync(string key, int fallback) =>
        int.TryParse(await settings.GetAsync(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    // ---- Smart cards and badges ------------------------------------------------------------------------------------------

    /// <summary>SHA-256 of a card thumbprint or badge number (spaces and case ignored). The raw value is never stored.</summary>
    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(new string(value.Where(c => !char.IsWhiteSpace(c) && c != ':').ToArray()).ToUpperInvariant())));

    public async Task<IReadOnlyList<CredentialRow>> CredentialsAsync()
    {
        var rows = await db.StaffCredentials.AsNoTracking().OrderBy(c => c.UserName).ThenBy(c => c.Kind).ToListAsync();
        var names = await users.Users.AsNoTracking().Select(u => new { u.UserName, u.DisplayName }).ToListAsync();
        var display = names.Where(n => n.UserName != null).ToDictionary(n => n.UserName!, n => n.DisplayName, StringComparer.OrdinalIgnoreCase);
        return rows.Select(c => new CredentialRow(c.Id, c.Kind, c.UserName, display.GetValueOrDefault(c.UserName) ?? c.UserName, c.Hint, c.Label, c.IsActive, c.CreatedAt, c.LastUsedAt)).ToList();
    }

    /// <summary>Registers a smart card or badge for a staff member. A badge PIN is stored only as a hash.</summary>
    public async Task<(IReadOnlyList<string> Errors, CredentialRow? Row)> AddCredentialAsync(CredentialAdd a, string actor)
    {
        var errors = new List<string>();
        var kind = (a.Kind ?? "").Trim().ToLowerInvariant();
        if (kind is not ("card" or "badge")) errors.Add("Choose smart card or badge.");
        var value = (a.Value ?? "").Trim();
        if (value.Length < 4 || value.Length > 200) errors.Add(kind == "card" ? "Enter the card certificate's thumbprint." : "Scan or type the badge number (at least 4 characters).");
        var user = string.IsNullOrWhiteSpace(a.UserName) ? null : await users.FindByNameAsync(a.UserName.Trim());
        if (user is null) errors.Add("Choose a user.");
        if (kind == "badge" && (a.Pin is null || a.Pin.Length is < 4 or > 8 || !a.Pin.All(char.IsAsciiDigit))) errors.Add("A badge needs a PIN of 4 to 8 digits.");
        if (errors.Count > 0) return (errors, null);
        var hash = Hash(value);
        if (await db.StaffCredentials.AnyAsync(c => c.Kind == kind && c.ValueHash == hash)) return (["That card or badge is already registered."], null);
        var clean = new string(value.Where(c => !char.IsWhiteSpace(c) && c != ':').ToArray());
        var row = new StaffCredential
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            UserName = user!.UserName!,
            ValueHash = hash,
            Hint = clean.Length <= 4 ? clean : clean[^4..],
            PinHash = kind == "badge" ? new PasswordHasher<PasUser>().HashPassword(user, a.Pin!) : null,
            Label = string.IsNullOrWhiteSpace(a.Label) ? null : a.Label.Trim(),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = actor,
        };
        db.StaffCredentials.Add(row);
        await db.SaveChangesAsync();
        await audit.WriteAsync(actor, "CredentialRegistered", "User", user.Id.ToString(), reason: $"{kind} …{row.Hint} for {user.UserName}");
        return ([], new(row.Id, row.Kind, row.UserName, user.DisplayName, row.Hint, row.Label, true, row.CreatedAt, null));
    }

    public async Task<bool> RemoveCredentialAsync(Guid id, string actor)
    {
        var row = await db.StaffCredentials.FirstOrDefaultAsync(c => c.Id == id);
        if (row is null) return false;
        db.StaffCredentials.Remove(row);
        await db.SaveChangesAsync();
        await audit.WriteAsync(actor, "CredentialRemoved", "User", row.UserName, reason: $"{row.Kind} …{row.Hint}");
        return true;
    }

    /// <summary>The card authorities set for smart cards (PEM certificates), or none.</summary>
    public async Task<X509Certificate2Collection> CardRootsAsync()
    {
        // Stored as base64 DER certificates joined by '.', split over settings rows of up to 500 characters (security.cardRoots.00, .01 …).
        var rows = await db.Settings.AsNoTracking().Where(x => x.Key.StartsWith(CardRootsKey + ".")).OrderBy(x => x.Key).Select(x => x.Value).ToListAsync();
        var c = new X509Certificate2Collection();
        foreach (var b64 in string.Concat(rows).Split('.', StringSplitOptions.RemoveEmptyEntries))
            try { c.Add(X509CertificateLoader.LoadCertificate(Convert.FromBase64String(b64))); } catch (Exception ex) when (ex is CryptographicException or FormatException) { }
        return c;
    }

    /// <summary>Saves the card authority certificates (PEM, up to 10, each a CA certificate). Empty clears them (the server's own trust is used).</summary>
    public async Task<(IReadOnlyList<string> Errors, IReadOnlyList<string> Names)> SaveCardRootsAsync(string? pem, string actor)
    {
        var text = (pem ?? "").Trim();
        var c = new X509Certificate2Collection();
        if (text.Length > 0)
        {
            if (text.Length > 100_000) return (["That is too much text for certificate authorities."], []);
            try { c.ImportFromPem(text); } catch (CryptographicException) { return (["The text is not PEM certificates (-----BEGIN CERTIFICATE-----)."], []); }
            if (c.Count is 0 or > 10) return (["Give 1 to 10 certificates."], []);
            if (c.Any(x => x.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault() is not { CertificateAuthority: true }))
                return (["Each certificate must be a certificate authority (the one that issued the cards), not a card's own certificate."], []);
        }
        var all = string.Join('.', c.Select(x => Convert.ToBase64String(x.RawData)));
        db.Settings.RemoveRange(await db.Settings.Where(x => x.Key.StartsWith(CardRootsKey + ".")).ToListAsync());
        for (int i = 0, n = 0; i < all.Length; i += 500, n++)
            db.Settings.Add(new BrightPAS.Core.Setup.SystemSetting { Key = $"{CardRootsKey}.{n:00}", Value = all.Substring(i, Math.Min(500, all.Length - i)), UpdatedAt = clock.GetUtcNow(), UpdatedBy = actor });
        await db.SaveChangesAsync();
        var names = c.Select(x => $"{x.GetNameInfo(X509NameType.SimpleName, false)} (to {x.NotAfter:yyyy-MM-dd})").ToList();
        await audit.WriteAsync(actor, "AccessSettingsChanged", "Setting", CardRootsKey, reason: names.Count == 0 ? "Card authorities cleared" : "Card authorities: " + string.Join(", ", names));
        return ([], names);
    }

    /// <summary>What the server reads from a card and whether it would sign in – for the "check my card" page and for sign-in itself.</summary>
    public sealed record CardCheck(bool Read, string? Subject, string? Issuer, string? Thumbprint, DateTimeOffset? ValidFrom, DateTimeOffset? ValidTo, bool InDate,
        bool Trusted, bool CardAuthoritySet, string Revocation, bool ForSignIn, bool Registered, bool SmartCardOn, IReadOnlyList<string> Problems)
    {
        public bool WouldSignIn => Problems.Count == 0;
    }

    /// <summary>
    /// Checks a card certificate the way sign-in does: in date, chains to a trusted authority (the card authorities set here, else the server's
    /// own roots), not revoked (online check unless turned off), marked for client authentication or smart card logon, and registered.
    /// </summary>
    public async Task<CardCheck> CheckCardAsync(X509Certificate2? cert)
    {
        var on = await OnAsync(SmartCardKey);
        if (cert is null)
            return new(false, null, null, null, null, null, false, false, false, "", false, false, on, ["No card was read. Check the card is in the reader, then try again (the browser asks which certificate to use)."]);
        var problems = new List<string>();
        var now = clock.GetUtcNow();
        var inDate = now >= cert.NotBefore.ToUniversalTime() && now <= cert.NotAfter.ToUniversalTime();
        if (!inDate) problems.Add("The card's certificate is out of date.");
        var roots = await CardRootsAsync();
        var revocation = await settings.GetAsync(CardRevocationKey) == "off" ? X509RevocationMode.NoCheck : X509RevocationMode.Online;
        bool trusted;
        using (var chain = new X509Chain())
        {
            chain.ChainPolicy.RevocationMode = revocation;
            chain.ChainPolicy.VerificationTime = now.UtcDateTime;
            if (roots.Count > 0) { chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust; chain.ChainPolicy.CustomTrustStore.AddRange(roots); }
            trusted = chain.Build(cert);
            if (!trusted)
            {
                var why = chain.ChainStatus.Select(st => st.Status).Where(st => st != X509ChainStatusFlags.NoError).Distinct().ToList();
                problems.Add(why.Contains(X509ChainStatusFlags.Revoked) ? "The card's certificate has been revoked (cancelled) by the card authority."
                    : why.Any(w => w is X509ChainStatusFlags.RevocationStatusUnknown or X509ChainStatusFlags.OfflineRevocation) ? "The server could not check whether the card has been cancelled (revocation list not reachable)."
                    : "The card's certificate is not trusted by this server" + (roots.Count > 0 ? " (it was not issued by the card authority set in Cards and badges)." : " (add the card authority in Cards and badges, or to the server's trusted roots)."));
            }
        }
        var ekus = cert.Extensions.OfType<X509EnhancedKeyUsageExtension>().SelectMany(e => e.EnhancedKeyUsages.Cast<System.Security.Cryptography.Oid>()).Select(o => o.Value).ToList();
        var forSignIn = ekus.Count == 0 || ekus.Any(o => CardUsages.Contains(o, StringComparer.Ordinal));
        if (!forSignIn) problems.Add("The certificate is not meant for signing in (no client authentication or smart card logon use).");
        var hash = Hash(cert.Thumbprint);
        var registered = await db.StaffCredentials.AnyAsync(c => c.Kind == "card" && c.ValueHash == hash && c.IsActive);
        if (!registered) problems.Add("This card is not registered to anyone.");
        if (!on) problems.Add("Smart card sign-in is off.");
        return new(true, cert.Subject, cert.Issuer, cert.Thumbprint, cert.NotBefore.ToUniversalTime(), cert.NotAfter.ToUniversalTime(), inDate, trusted, roots.Count > 0,
            revocation == X509RevocationMode.NoCheck ? "Not checked (turned off)" : "Checked online", forSignIn, registered, on, problems);
    }

    /// <summary>Smart card sign-in: the certificate must pass <see cref="CheckCardAsync"/> and the account must be active and not locked.</summary>
    public async Task<(PasUser? User, string Reason)> CardUserAsync(X509Certificate2? cert)
    {
        if (!await OnAsync(SmartCardKey)) return (null, "Smart card sign-in is off.");
        var check = await CheckCardAsync(cert);
        if (!check.WouldSignIn) return (null, check.Problems[0]);
        var hash = Hash(cert!.Thumbprint);
        var row = await db.StaffCredentials.FirstAsync(c => c.Kind == "card" && c.ValueHash == hash && c.IsActive);
        var user = await users.FindByNameAsync(row.UserName);
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user)) return (null, "This account cannot sign in.");
        row.LastUsedAt = clock.GetUtcNow();
        await db.SaveChangesAsync();
        return (user, "");
    }

    /// <summary>
    /// Badge tap-and-go: only on site, only when the badge is registered and the PIN is right, and only within the shift after the person
    /// last signed in fully (password + code, passkey, smart card or Microsoft 365). Wrong PINs count towards the account lock-out.
    /// </summary>
    public async Task<(PasUser? User, string Reason)> BadgeUserAsync(string badge, string pin, bool external)
    {
        if (!await OnAsync(BadgeKey)) return (null, "Badge sign-in is off.");
        if (external) return (null, "Badge sign-in works only on site.");
        var hash = Hash(badge ?? "");
        var row = await db.StaffCredentials.FirstOrDefaultAsync(c => c.Kind == "badge" && c.ValueHash == hash && c.IsActive);
        if (row is null) return (null, "Badge not recognised.");
        var user = await users.FindByNameAsync(row.UserName);
        if (user is null || !user.IsActive) return (null, "This account cannot sign in.");
        if (await users.IsLockedOutAsync(user)) return (null, "This account is locked. Sign in fully later or ask an administrator.");
        var shift = TimeSpan.FromHours(await IntAsync(BadgeShiftKey, 12));
        var now = clock.GetUtcNow();
        if (user.LastFullSignInAt is not { } full || now - full > shift) return (null, "Sign in fully (password and code) once this shift, then tap your badge after that.");
        var ok = row.PinHash is not null && new PasswordHasher<PasUser>().VerifyHashedPassword(user, row.PinHash, pin ?? "") != PasswordVerificationResult.Failed;
        if (!ok)
        {
            row.FailedPins++;
            await db.SaveChangesAsync();
            await users.AccessFailedAsync(user);
            await audit.WriteAsync(user.UserName!, "LoginFailed", "User", user.Id.ToString(), reason: "Wrong badge PIN");
            return (null, await users.IsLockedOutAsync(user) ? "Too many wrong PINs – this account is now locked." : "Wrong PIN.");
        }
        row.FailedPins = 0;
        row.LastUsedAt = now;
        await db.SaveChangesAsync();
        await users.ResetAccessFailedCountAsync(user);
        return (user, "");
    }

    // ---- Privileged accounts --------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<PrivilegedRow>> PrivilegedAsync()
    {
        var roleViews = await roles.ListAsync();
        var powers = roleViews.ToDictionary(r => r.Name, r => r.Permissions.Where(PrivilegedPowers.Contains).ToList(), StringComparer.Ordinal);
        var list = new List<PrivilegedRow>();
        foreach (var u in await admin.ListAsync())
        {
            var p = u.Roles.SelectMany(r => powers.GetValueOrDefault(r) ?? []).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (p.Count == 0) continue;
            var user = await users.FindByIdAsync(u.Id.ToString());
            var passkeys = user is null ? 0 : (await users.GetPasskeysAsync(user)).Count;
            list.Add(new(u.UserName, u.DisplayName, u.IsActive, u.MfaEnabled, passkeys, u.LastSignInAt, u.Roles, p));
        }
        return list;
    }

    // ---- Access reviews ---------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ReviewRow>> ReviewsAsync()
    {
        var reviews = await db.AccessReviews.AsNoTracking().OrderByDescending(r => r.StartedAt).ToListAsync();
        var counts = await db.AccessReviewItems.AsNoTracking().GroupBy(i => i.ReviewId)
            .Select(g => new { g.Key, Items = g.Count(), Decided = g.Count(i => i.Decision != null) }).ToListAsync();
        return reviews.Select(r =>
        {
            var c = counts.FirstOrDefault(x => x.Key == r.Id);
            return new ReviewRow(r.Id, r.Number, r.Name, r.Scope, r.StartedAt, r.StartedBy, r.DueDate, r.Status, c?.Items ?? 0, c?.Decided ?? 0, r.ClosedAt);
        }).ToList();
    }

    public async Task<(IReadOnlyList<string> Errors, AccessReview? Review)> StartReviewAsync(ReviewStart s, string actor)
    {
        var scope = s.Scope is "privileged" ? "privileged" : "all";
        if (string.IsNullOrWhiteSpace(s.Name)) return (["Give the review a name."], null);
        if (s.DueDate < NzTime.NzDate(clock.GetUtcNow())) return (["The due date can't be in the past."], null);
        if (await db.AccessReviews.AnyAsync(r => r.Status == "Open")) return (["Close the open review before starting another."], null);
        var privileged = (await PrivilegedAsync()).Select(p => p.UserName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var number = $"AR{(await db.AccessReviews.CountAsync()) + 1:D6}";
        var review = new AccessReview { Id = Guid.NewGuid(), Number = number, Name = s.Name.Trim(), Scope = scope, StartedAt = clock.GetUtcNow(), StartedBy = actor, DueDate = s.DueDate };
        db.AccessReviews.Add(review);
        foreach (var u in (await admin.ListAsync()).Where(u => u.IsActive))
        {
            var isPriv = privileged.Contains(u.UserName);
            if (scope == "privileged" && !isPriv) continue;
            db.AccessReviewItems.Add(new AccessReviewItem
            {
                Id = Guid.NewGuid(),
                ReviewId = review.Id,
                UserName = u.UserName,
                DisplayName = u.DisplayName,
                Roles = string.Join(", ", u.Roles),
                LastSignInAt = u.LastSignInAt,
                Privileged = isPriv,
            });
        }
        await db.SaveChangesAsync();
        await audit.WriteAsync(actor, "AccessReviewStarted", "AccessReview", review.Number, reason: $"{review.Name} ({scope})");
        return ([], review);
    }

    public Task<List<AccessReviewItem>> ItemsAsync(Guid reviewId) =>
        db.AccessReviewItems.AsNoTracking().Where(i => i.ReviewId == reviewId).OrderByDescending(i => i.Privileged).ThenBy(i => i.DisplayName).ToListAsync();

    public async Task<string?> DecideAsync(Guid reviewId, ReviewDecision d, string actor)
    {
        var review = await db.AccessReviews.FirstOrDefaultAsync(r => r.Id == reviewId);
        if (review is null || review.Status != "Open") return "This review is closed.";
        var item = await db.AccessReviewItems.FirstOrDefaultAsync(i => i.Id == d.ItemId && i.ReviewId == reviewId);
        if (item is null) return "Not found.";
        if (d.Decision is not ("Keep" or "RemoveRoles" or "Deactivate")) return "Choose keep, remove roles or deactivate.";
        if (string.Equals(item.UserName, actor, StringComparison.OrdinalIgnoreCase)) return "Someone else must review your own access.";
        string? remove = null;
        if (d.Decision == "RemoveRoles")
        {
            var current = item.Roles.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var chosen = (d.RemoveRoles ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(current.Contains).ToList();
            if (chosen.Count == 0) return "Choose the roles to remove.";
            remove = string.Join(", ", chosen);
        }
        item.Decision = d.Decision; item.RemoveRoles = remove; item.Note = string.IsNullOrWhiteSpace(d.Note) ? null : d.Note.Trim();
        item.DecidedBy = actor; item.DecidedAt = clock.GetUtcNow();
        await db.SaveChangesAsync();
        await audit.WriteAsync(actor, "AccessReviewDecision", "AccessReview", review.Number, reason: $"{item.UserName}: {d.Decision}{(remove is null ? "" : " " + remove)}");
        return null;
    }

    /// <summary>Close a review and carry out its decisions. Accounts nobody decided on are left as they are (and listed in the result).</summary>
    public async Task<(IReadOnlyList<string> Done, IReadOnlyList<string> Problems)> CloseReviewAsync(Guid reviewId, string actor)
    {
        var review = await db.AccessReviews.FirstOrDefaultAsync(r => r.Id == reviewId);
        if (review is null || review.Status != "Open") return ([], ["This review is not open."]);
        var done = new List<string>(); var problems = new List<string>();
        foreach (var item in await db.AccessReviewItems.Where(i => i.ReviewId == reviewId).ToListAsync())
        {
            if (item.Decision is null) { problems.Add($"{item.DisplayName}: not reviewed – left as is."); continue; }
            if (item.Decision == "Keep") { item.Applied = true; continue; }
            var user = await users.FindByNameAsync(item.UserName);
            if (user is null) { problems.Add($"{item.DisplayName}: account no longer exists."); continue; }
            AdminResult r;
            if (item.Decision == "Deactivate") r = await admin.SetActiveAsync(user.Id, false, actor);
            else
            {
                var keep = (await users.GetRolesAsync(user)).Except((item.RemoveRoles ?? "").Split(',', StringSplitOptions.TrimEntries)).ToList();
                r = keep.Count == 0 ? await admin.SetActiveAsync(user.Id, false, actor) : await admin.SetRolesAsync(user.Id, keep, actor);
            }
            if (r.Succeeded) { item.Applied = true; done.Add($"{item.DisplayName}: {(item.Decision == "Deactivate" ? "deactivated" : "roles removed: " + item.RemoveRoles)}"); }
            else problems.Add($"{item.DisplayName}: {string.Join(" ", r.Errors)}");
        }
        review.Status = "Closed"; review.ClosedAt = clock.GetUtcNow(); review.ClosedBy = actor;
        await db.SaveChangesAsync();
        await audit.WriteAsync(actor, "AccessReviewClosed", "AccessReview", review.Number, reason: $"{done.Count} changes, {problems.Count} left");
        return (done, problems);
    }

    // ---- Auto-lock unused accounts ----------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<UnusedRow>> UnusedAsync(int? days = null)
    {
        var limit = days ?? await IntAsync(AutoLockKey, 0);
        if (limit <= 0) return [];
        var now = clock.GetUtcNow();
        return (await admin.ListAsync())
            .Where(u => u.IsActive && (now - (u.LastSignInAt ?? u.CreatedAt)).TotalDays > limit)
            .Select(u => new UnusedRow(u.UserName, u.DisplayName, u.LastSignInAt, (int)(now - (u.LastSignInAt ?? u.CreatedAt)).TotalDays)).ToList();
    }

    /// <summary>Deactivates accounts not used for the chosen number of days (off when 0). The last System Administrator is never locked.</summary>
    public async Task<IReadOnlyList<string>> AutoLockAsync(string actor = "system")
    {
        var locked = new List<string>();
        foreach (var u in await UnusedAsync())
        {
            var user = await users.FindByNameAsync(u.UserName);
            if (user is null) continue;
            var r = await admin.SetActiveAsync(user.Id, false, actor);
            if (!r.Succeeded) continue;
            await audit.WriteAsync(actor, "AccountAutoLocked", "User", user.Id.ToString(), reason: $"{u.UserName}: not used for {u.Days} days");
            locked.Add(u.UserName);
        }
        return locked;
    }

    // ---- Encryption key rotation ----------------------------------------------------------------------------------------

    public IReadOnlyList<KeyRow> Keys()
    {
        var all = keys.GetAllKeys();
        var now = clock.GetUtcNow();
        var current = all.Where(k => !k.IsRevoked && k.ActivationDate <= now && k.ExpirationDate > now).OrderByDescending(k => k.ActivationDate).FirstOrDefault();
        return all.OrderByDescending(k => k.CreationDate)
            .Select(k => new KeyRow(k.KeyId, k.CreationDate, k.ActivationDate, k.ExpirationDate, k.IsRevoked, current is not null && k.KeyId == current.KeyId)).ToList();
    }

    /// <summary>Makes a new key for encrypting from now on. Older keys stay so existing data still opens.</summary>
    public async Task<KeyRow> RotateAsync(string actor)
    {
        var now = clock.GetUtcNow();
        var days = await IntAsync(KeyRotationKey, 90);
        var k = keys.CreateNewKey(now, now.AddDays(days));
        await settings.SetAsync("security.keysRotatedAt", now.ToString("O", CultureInfo.InvariantCulture), actor);
        await audit.WriteAsync(actor, "EncryptionKeyRotated", "Setting", "dataprotection", reason: $"new key {k.KeyId}, expires {k.ExpirationDate:yyyy-MM-dd}");
        return new(k.KeyId, k.CreationDate, k.ActivationDate, k.ExpirationDate, false, false);
    }

    /// <summary>Rotates when the newest key is older than the chosen interval. Returns true when a new key was made.</summary>
    public async Task<bool> RotateIfDueAsync()
    {
        var days = await IntAsync(KeyRotationKey, 90);
        var newest = keys.GetAllKeys().Where(k => !k.IsRevoked).OrderByDescending(k => k.CreationDate).FirstOrDefault();
        if (newest is not null && clock.GetUtcNow() - newest.CreationDate < TimeSpan.FromDays(days)) return false;
        await RotateAsync("system");
        return true;
    }
}

/// <summary>Daily: lock unused accounts (when turned on) and change the encryption key when it is due.</summary>
public sealed class AccessWorker(IServiceScopeFactory scopes, ILogger<AccessWorker> log, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6), clock);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<AccessService>();
                var locked = await svc.AutoLockAsync();
                if (locked.Count > 0) log.LogInformation("Auto-locked {Count} unused account(s)", locked.Count);
                await svc.RotateIfDueAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Access check failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

/// <summary>
/// Passkey ceremony state: sealed with the server's keys for 5 minutes and usable once (per server), so it cannot be altered or replayed.
/// </summary>
public sealed class PasskeyStateSealer(IDataProtectionProvider dp, Microsoft.Extensions.Caching.Memory.IMemoryCache used, TimeProvider clock)
{
    private readonly ITimeLimitedDataProtector protector = dp.CreateProtector("BrightPAS.Passkeys.v1").ToTimeLimitedDataProtector();

    public string Seal(string purpose, string state) => protector.Protect(purpose + "|" + state, clock.GetUtcNow().AddMinutes(5));

    public string? Open(string purpose, string sealedState)
    {
        try
        {
            var text = protector.Unprotect(sealedState, out _);
            if (!text.StartsWith(purpose + "|", StringComparison.Ordinal)) return null;
            var key = "pk:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sealedState)));
            if (used.TryGetValue(key, out _)) return null;
            used.Set(key, true, TimeSpan.FromMinutes(6));
            return text[(purpose.Length + 1)..];
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
