using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace BrightPAS.Identity;

/// <summary>Creates the default roles and their permission claims (safe to run repeatedly).</summary>
public sealed class RoleSeeder(RoleManager<PasRole> roles)
{
    public async Task EnsureDefaultRolesAsync()
    {
        foreach (var (name, (description, permissions)) in DefaultRoles.Definitions)
        {
            var role = await roles.FindByNameAsync(name);
            if (role is null)
            {
                role = new PasRole { Name = name, Description = description };
                EnsureSucceeded(await roles.CreateAsync(role), name);
            }
            // A default permission is added only once ("seeded" marker), so permissions an administrator removed are not put back on the next start.
            var claims = await roles.GetClaimsAsync(role);
            var existing = claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToHashSet();
            var seeded = claims.Where(c => c.Type == Permissions.SeededClaimType).Select(c => c.Value).ToHashSet();
            foreach (var p in permissions.Where(p => !seeded.Contains(p)))
            {
                if (!existing.Contains(p)) EnsureSucceeded(await roles.AddClaimAsync(role, new Claim(Permissions.ClaimType, p)), name);
                EnsureSucceeded(await roles.AddClaimAsync(role, new Claim(Permissions.SeededClaimType, p)), name);
            }
        }
        await UpgradeCustomRolesAsync();
    }

    /// <summary>Marks a one-off upgrade step as done for a role.</summary>
    public const string UpgradeClaimType = "pas:upgrade";
    private const string TheatreDetailsStep = "0.40-theatre-details";

    /// <summary>
    /// 0.40.0: patient details on theatre lists became their own permission. Roles an administrator made before 0.40 that could view lists
    /// keep seeing details (once – removing it afterwards sticks). Default roles get it, or not, from their definitions.
    /// </summary>
    private async Task UpgradeCustomRolesAsync()
    {
        foreach (var role in roles.Roles.ToList())
        {
            if (role.Name is null || DefaultRoles.Definitions.ContainsKey(role.Name)) continue;
            var claims = await roles.GetClaimsAsync(role);
            if (claims.Any(c => c.Type == UpgradeClaimType && c.Value == TheatreDetailsStep)) continue;
            var perms = claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToHashSet();
            if (perms.Contains(Permissions.TheatreView) && !perms.Contains(Permissions.TheatreDetails))
                EnsureSucceeded(await roles.AddClaimAsync(role, new Claim(Permissions.ClaimType, Permissions.TheatreDetails)), role.Name);
            EnsureSucceeded(await roles.AddClaimAsync(role, new Claim(UpgradeClaimType, TheatreDetailsStep)), role.Name);
        }
        // 0.79.0: roles an administrator made also do the security lessons and training and can raise helpdesk tickets (once – removing it afterwards sticks).
        foreach (var role in roles.Roles.ToList())
        {
            if (role.Name is null || DefaultRoles.Definitions.ContainsKey(role.Name)) continue;
            var claims = await roles.GetClaimsAsync(role);
            if (claims.Any(c => c.Type == UpgradeClaimType && c.Value == EveryoneStep)) continue;
            var perms = claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToHashSet();
            if (!perms.SetEquals([Permissions.KioskUse]))
                foreach (var p in DefaultRoles.Everyone.Where(p => p != Permissions.TasksWork && !perms.Contains(p)))
                    EnsureSucceeded(await roles.AddClaimAsync(role, new Claim(Permissions.ClaimType, p)), role.Name);
            EnsureSucceeded(await roles.AddClaimAsync(role, new Claim(UpgradeClaimType, EveryoneStep)), role.Name);
        }
    }

    private const string EveryoneStep = "0.79-everyone";

    private static void EnsureSucceeded(IdentityResult r, string role)
    {
        if (!r.Succeeded)
            throw new InvalidOperationException($"Could not set up role '{role}': {string.Join("; ", r.Errors.Select(e => e.Description))}");
    }
}
