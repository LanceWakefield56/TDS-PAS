using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Security;

/// <summary>
/// 0.86.0 (ADR 0103): SCIM 2.0 user sync (RFC 7643/7644) so Microsoft Entra ID, Okta and similar can create, update and switch off
/// BrightPAS accounts and role membership. Roles are SCIM "groups". Accounts are never deleted – DELETE deactivates. Roles that can change
/// who can do what (System Administrator and any role with admin-type permissions) cannot be given through user sync.
/// </summary>
public sealed class ScimService(UserManager<PasUser> users, RoleManager<PasRole> roles, UserAdminService admin, RoleAdminService roleAdmin,
    SettingsService settings, AuditWriter audit)
{
    public const string TokenKey = "scim.tokenHash";
    public const string OnKey = "scim.on";
    public const string StartRoleKey = "scim.startRole";
    public const string Actor = "user-sync";
    public const string UserSchema = "urn:ietf:params:scim:schemas:core:2.0:User";
    public const string GroupSchema = "urn:ietf:params:scim:schemas:core:2.0:Group";
    public const string ListSchema = "urn:ietf:params:scim:api:messages:2.0:ListResponse";
    public const string ErrorSchema = "urn:ietf:params:scim:api:messages:2.0:Error";
    public const string PatchSchema = "urn:ietf:params:scim:api:messages:2.0:PatchOp";

    private static string Hash(string t) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t)));

    public async Task<string> NewTokenAsync(string actor)
    {
        var token = "bps_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        await settings.SetAsync(TokenKey, Hash(token), actor);
        await audit.WriteAsync(actor, "UserSyncTokenCreated", "Setting", TokenKey);
        return token;
    }

    public async Task<bool> CheckAsync(string? presented)
    {
        if (await settings.GetAsync(OnKey) != "on") return false;
        var stored = await settings.GetAsync(TokenKey);
        if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(presented)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(stored), Encoding.ASCII.GetBytes(Hash(presented)));
    }

    public async Task<object> StatusAsync() => new
    {
        on = await settings.GetAsync(OnKey) == "on",
        tokenSet = !string.IsNullOrEmpty(await settings.GetAsync(TokenKey)),
        startRole = await settings.GetAsync(StartRoleKey),
        syncable = await SyncableRolesAsync(),
    };

    public async Task<string?> SaveAsync(bool on, string? startRole, string actor)
    {
        if (!string.IsNullOrWhiteSpace(startRole) && !(await SyncableRolesAsync()).Contains(startRole)) return "Choose a starting role that user sync is allowed to give.";
        await settings.SetAsync(OnKey, on ? "on" : "off", actor);
        await settings.SetAsync(StartRoleKey, startRole?.Trim() ?? "", actor);
        await audit.WriteAsync(actor, "UserSyncSettingsChanged", "Setting", OnKey, reason: $"{(on ? "on" : "off")}; start role {startRole}");
        return null;
    }

    /// <summary>Roles sync may give: everything except System Administrator and roles holding admin-type permissions.</summary>
    public async Task<IReadOnlyList<string>> SyncableRolesAsync() =>
        (await roleAdmin.ListAsync()).Where(r => r.Name != DefaultRoles.SystemAdministrator && !r.Permissions.Any(AccessService.PrivilegedPowers.Contains))
            .Select(r => r.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();

    public static IResult Error(int status, string detail, string? scimType = null) =>
        Results.Json(new { schemas = new[] { ErrorSchema }, status = status.ToString(System.Globalization.CultureInfo.InvariantCulture), scimType, detail },
            statusCode: status, contentType: "application/scim+json");

    public static IResult Scim(object body, int status = 200) => Results.Json(body, statusCode: status, contentType: "application/scim+json");

    private async Task<JsonObject> UserJsonAsync(PasUser u, string baseUrl)
    {
        var groups = new JsonArray();
        foreach (var name in await users.GetRolesAsync(u))
            if (await roles.FindByNameAsync(name) is { } r) groups.Add(new JsonObject { ["value"] = r.Id.ToString(), ["display"] = name });
        return new JsonObject
        {
            ["schemas"] = new JsonArray(UserSchema),
            ["id"] = u.Id.ToString(),
            ["externalId"] = null,
            ["userName"] = u.UserName,
            ["displayName"] = u.DisplayName,
            ["name"] = new JsonObject { ["formatted"] = u.DisplayName },
            ["active"] = u.IsActive,
            ["groups"] = groups,
            ["meta"] = new JsonObject { ["resourceType"] = "User", ["created"] = u.CreatedAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture), ["location"] = $"{baseUrl}/Users/{u.Id}" },
        };
    }

    private async Task<JsonObject> GroupJsonAsync(PasRole r, string baseUrl)
    {
        var members = new JsonArray();
        foreach (var u in await users.GetUsersInRoleAsync(r.Name!)) members.Add(new JsonObject { ["value"] = u.Id.ToString(), ["display"] = u.DisplayName });
        return new JsonObject
        {
            ["schemas"] = new JsonArray(GroupSchema),
            ["id"] = r.Id.ToString(),
            ["displayName"] = r.Name,
            ["members"] = members,
            ["meta"] = new JsonObject { ["resourceType"] = "Group", ["location"] = $"{baseUrl}/Groups/{r.Id}" },
        };
    }

    private static JsonObject List(IReadOnlyList<JsonObject> all, int startIndex, int count)
    {
        startIndex = Math.Max(1, startIndex);
        count = Math.Clamp(count, 0, 200);
        var page = all.Skip(startIndex - 1).Take(count).ToList();
        var arr = new JsonArray();
        foreach (var p in page) arr.Add(p);
        return new JsonObject { ["schemas"] = new JsonArray(ListSchema), ["totalResults"] = all.Count, ["startIndex"] = startIndex, ["itemsPerPage"] = page.Count, ["Resources"] = arr };
    }

    /// <summary>Supports the filters identity providers use: <c>userName eq "x"</c>, <c>externalId eq "x"</c>, <c>displayName eq "x"</c>.</summary>
    public static (string Attr, string Value)? ParseFilter(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(filter, "^\\s*(\\w+)\\s+eq\\s+\"(.*)\"\\s*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        return m.Success ? (m.Groups[1].Value, m.Groups[2].Value) : ("?", "");
    }

    public async Task<IResult> ListUsersAsync(string? filter, int startIndex, int count, string baseUrl)
    {
        var f = ParseFilter(filter);
        if (f is { Attr: "?" }) return Error(400, "Only 'userName eq \"…\"' filters are supported.", "invalidFilter");
        var q = users.Users.AsNoTracking();
        if (f is { } ff && ff.Attr.Equals("userName", StringComparison.OrdinalIgnoreCase)) { var norm = users.NormalizeName(ff.Value); q = q.Where(u => u.NormalizedUserName == norm); }
        else if (f is not null) q = q.Where(u => false); // externalId etc.: BrightPAS matches on userName only
        var list = new List<JsonObject>();
        foreach (var u in await q.OrderBy(u => u.UserName).ToListAsync()) list.Add(await UserJsonAsync(u, baseUrl));
        return Scim(List(list, startIndex, count));
    }

    public async Task<IResult> GetUserAsync(Guid id, string baseUrl) =>
        await users.FindByIdAsync(id.ToString()) is { } u ? Scim(await UserJsonAsync(u, baseUrl)) : Error(404, "User not found.");

    private static string? Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static bool? Bool(JsonNode? n) => n switch
    {
        JsonValue v when v.TryGetValue<bool>(out var b) => b,
        JsonValue v when v.TryGetValue<string>(out var s) && bool.TryParse(s, out var b2) => b2,
        _ => null,
    };

    private static string? DisplayFrom(JsonNode body) =>
        Str(body["displayName"]) ?? Str(body["name"]?["formatted"]) ??
        (Str(body["name"]?["givenName"]) is { } g ? $"{g} {Str(body["name"]?["familyName"])}".Trim() : null);

    public async Task<IResult> CreateUserAsync(JsonNode body, string baseUrl)
    {
        var userName = Str(body["userName"])?.Trim();
        if (string.IsNullOrEmpty(userName)) return Error(400, "userName is required.", "invalidValue");
        if (await users.FindByNameAsync(userName) is not null) return Error(409, "A user with this userName already exists.", "uniqueness");
        var startRole = await settings.GetAsync(StartRoleKey);
        if (string.IsNullOrWhiteSpace(startRole)) return Error(400, "Choose a starting role for synced users in BrightPAS (Security and access › User sync).", "invalidValue");
        // Synced people sign in with Microsoft 365 or a passkey; this long random password is never shown and can be reset by an administrator.
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var (r, summary) = await admin.CreateAsync(userName, DisplayFrom(body) ?? userName, [startRole], password, Actor);
        if (!r.Succeeded || summary is null) return Error(400, string.Join(" ", r.Errors), "invalidValue");
        if (Bool(body["active"]) == false) await admin.SetActiveAsync(summary.Id, false, Actor);
        return Scim(await UserJsonAsync((await users.FindByIdAsync(summary.Id.ToString()))!, baseUrl), 201);
    }

    public async Task<IResult> ReplaceUserAsync(Guid id, JsonNode body, string baseUrl)
    {
        var u = await users.FindByIdAsync(id.ToString());
        if (u is null) return Error(404, "User not found.");
        if (DisplayFrom(body) is { Length: > 0 } d && d != u.DisplayName) { u.DisplayName = d.Length > 200 ? d[..200] : d; await users.UpdateAsync(u); }
        if (Bool(body["active"]) is { } a && a != u.IsActive)
        {
            var r = await admin.SetActiveAsync(u.Id, a, Actor);
            if (!r.Succeeded) return Error(400, string.Join(" ", r.Errors));
        }
        return Scim(await UserJsonAsync((await users.FindByIdAsync(id.ToString()))!, baseUrl));
    }

    public async Task<IResult> PatchUserAsync(Guid id, JsonNode body, string baseUrl)
    {
        var u = await users.FindByIdAsync(id.ToString());
        if (u is null) return Error(404, "User not found.");
        if (body["Operations"] is not JsonArray ops) return Error(400, "Operations are required.", "invalidSyntax");
        foreach (var op in ops.OfType<JsonObject>())
        {
            var kind = Str(op["op"])?.ToLowerInvariant();
            if (kind is not ("replace" or "add")) continue;
            var path = Str(op["path"]);
            var value = op["value"];
            // Either { path: "active", value: false } or { value: { active: false, displayName: "…" } }.
            var bag = path is null ? value as JsonObject : new JsonObject { [path] = value?.DeepClone() };
            if (bag is null) continue;
            var update = new JsonObject();
            if (bag["active"] is { } act) update["active"] = act.DeepClone();
            if (bag["displayName"] is { } dn) update["displayName"] = dn.DeepClone();
            if (bag["name.formatted"] is { } nf) update["displayName"] = nf.DeepClone();
            if (update.Count == 0) continue;
            var res = await ReplaceUserAsync(id, update, baseUrl);
            if (res is not IStatusCodeHttpResult { StatusCode: 200 }) return res;
        }
        return Scim(await UserJsonAsync((await users.FindByIdAsync(id.ToString()))!, baseUrl));
    }

    /// <summary>DELETE never removes the account (audit and clinical records point at it) – it is switched off.</summary>
    public async Task<IResult> DeleteUserAsync(Guid id)
    {
        var u = await users.FindByIdAsync(id.ToString());
        if (u is null) return Error(404, "User not found.");
        var r = await admin.SetActiveAsync(u.Id, false, Actor);
        return r.Succeeded ? Results.NoContent() : Error(400, string.Join(" ", r.Errors));
    }

    public async Task<IResult> ListGroupsAsync(string? filter, int startIndex, int count, string baseUrl)
    {
        var f = ParseFilter(filter);
        if (f is { Attr: "?" }) return Error(400, "Only 'displayName eq \"…\"' filters are supported.", "invalidFilter");
        var all = await roles.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        if (f is { } ff) all = all.Where(r => ff.Attr.Equals("displayName", StringComparison.OrdinalIgnoreCase) && string.Equals(r.Name, ff.Value, StringComparison.OrdinalIgnoreCase)).ToList();
        var list = new List<JsonObject>();
        foreach (var r in all) list.Add(await GroupJsonAsync(r, baseUrl));
        return Scim(List(list, startIndex, count));
    }

    public async Task<IResult> GetGroupAsync(Guid id, string baseUrl) =>
        await roles.FindByIdAsync(id.ToString()) is { } r ? Scim(await GroupJsonAsync(r, baseUrl)) : Error(404, "Group not found.");

    /// <summary>Add or remove members of a role. Admin-type roles are refused: give those in BrightPAS itself.</summary>
    public async Task<IResult> PatchGroupAsync(Guid id, JsonNode body, string baseUrl)
    {
        var role = await roles.FindByIdAsync(id.ToString());
        if (role is null) return Error(404, "Group not found.");
        if (!(await SyncableRolesAsync()).Contains(role.Name!)) return Error(403, "This role can change who can do what, so it is given in BrightPAS, not by user sync.");
        if (body["Operations"] is not JsonArray ops) return Error(400, "Operations are required.", "invalidSyntax");
        foreach (var op in ops.OfType<JsonObject>())
        {
            var kind = Str(op["op"])?.ToLowerInvariant();
            var path = Str(op["path"]) ?? "";
            var ids = new List<string>();
            if (op["value"] is JsonArray arr) ids.AddRange(arr.Select(v => Str(v?["value"])).OfType<string>());
            var m = System.Text.RegularExpressions.Regex.Match(path, "members\\[value eq \"([^\"]+)\"\\]", System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
            if (m.Success) ids.Add(m.Groups[1].Value);
            foreach (var uid in ids)
            {
                var u = await users.FindByIdAsync(uid);
                if (u is null) continue;
                var current = (await users.GetRolesAsync(u)).ToList();
                List<string> wanted = kind switch
                {
                    "add" => current.Contains(role.Name!) ? current : [.. current, role.Name!],
                    "remove" => current.Where(c => c != role.Name).ToList(),
                    _ => current,
                };
                if (wanted.Count == current.Count && wanted.All(current.Contains)) continue;
                if (wanted.Count == 0) { await admin.SetActiveAsync(u.Id, false, Actor); continue; } // no roles left: switch off rather than leave a role-less account
                var r = await admin.SetRolesAsync(u.Id, wanted, Actor);
                if (!r.Succeeded) return Error(400, string.Join(" ", r.Errors));
            }
        }
        return Scim(await GroupJsonAsync(role, baseUrl));
    }

    public static object ServiceProviderConfig(string baseUrl) => new
    {
        schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:ServiceProviderConfig" },
        documentationUri = baseUrl,
        patch = new { supported = true },
        bulk = new { supported = false, maxOperations = 0, maxPayloadSize = 0 },
        filter = new { supported = true, maxResults = 200 },
        changePassword = new { supported = false },
        sort = new { supported = false },
        etag = new { supported = false },
        authenticationSchemes = new[] { new { type = "oauthbearertoken", name = "Bearer token", description = "Token made in BrightPAS › Security and access › User sync.", primary = true } },
    };

    public static object ResourceTypes(string baseUrl) => new
    {
        schemas = new[] { ListSchema },
        totalResults = 2,
        Resources = new object[]
        {
            new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:ResourceType" }, id = "User", name = "User", endpoint = "/Users", schema = UserSchema, meta = new { location = $"{baseUrl}/ResourceTypes/User", resourceType = "ResourceType" } },
            new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:ResourceType" }, id = "Group", name = "Group", endpoint = "/Groups", schema = GroupSchema, meta = new { location = $"{baseUrl}/ResourceTypes/Group", resourceType = "ResourceType" } },
        },
    };

    public static async Task<JsonNode?> ReadAsync(HttpRequest req)
    {
        try { return await JsonNode.ParseAsync(req.Body); }
        catch (JsonException) { return null; }
    }
}
