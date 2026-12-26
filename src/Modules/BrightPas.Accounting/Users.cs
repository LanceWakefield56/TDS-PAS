using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>A user of the standalone app, without the password.</summary>
public sealed record UserView(int Id, string UserName, UserRole Role, bool Disabled);

/// <summary>The app's own sign-in, used when it is hosted for more than one person and no other application looks after users.</summary>
public sealed class Users(BooksContext ctx)
{
    public const string Scheme = "BrightPasAccounting";
    public const string StampClaim = "bpa:stamp";
    private const int MaxFailures = 5;
    private static readonly PasswordHasher<AppUser> Hasher = new();
    private static readonly string Decoy = Hasher.HashPassword(new(), "decoy");
    private BooksDb Db => ctx.Db;

    public Task<bool> AnyAsync() => Db.Users.AnyAsync();
    public Task<List<UserView>> ListAsync() => Db.Users.OrderBy(u => u.UserName).Select(u => new UserView(u.Id, u.UserName, u.Role, u.Disabled)).ToListAsync();

    public Task CreateAsync(string? name, string? password, UserRole role, bool firstOnly = false) => ctx.AtomicAsync(async () =>
    {
        name = Ledger.Trim(name, 100)?.ToLowerInvariant() ?? throw new UserError("Enter a user name.");
        CheckPassword(password, name);
        if (firstOnly && await AnyAsync()) throw new UserError("An owner already exists. Sign in instead.");
        if (await Db.Users.AnyAsync(u => u.UserName == name)) throw new UserError("That user name is taken.");
        var u = new AppUser { UserName = name, Role = role, Stamp = NewStamp() }; u.PasswordHash = Hasher.HashPassword(u, password!);
        Db.Users.Add(u); ctx.Log("User added", $"{name} ({role})"); await Db.SaveChangesAsync();
    });

    public async Task<ClaimsPrincipal> SignInAsync(string? name, string? password)
    {
        name = name?.Trim().ToLowerInvariant() ?? ""; password ??= "";
        var u = await Db.Users.FirstOrDefaultAsync(x => x.UserName == name);
        // Spend the same time on unknown names, so the answer doesn't reveal which names exist.
        var ok = Hasher.VerifyHashedPassword(u ?? new(), u?.PasswordHash ?? Decoy, password) != PasswordVerificationResult.Failed;
        if (u is null || u.Disabled) throw new UserError("That user name or password isn't right.");
        if (u.LockedUntilUtc > ctx.UtcNow) throw new UserError("Too many wrong passwords. Try again in 15 minutes.");
        if (!ok)
        {
            if (++u.FailedSignIns >= MaxFailures) { u.LockedUntilUtc = ctx.UtcNow.AddMinutes(15); u.FailedSignIns = 0; ctx.Log("Sign-in locked", name); }
            await Db.SaveChangesAsync(); throw new UserError("That user name or password isn't right.");
        }
        u.FailedSignIns = 0; u.LockedUntilUtc = null; await Db.SaveChangesAsync();
        return Principal(u);
    }

    private static ClaimsPrincipal Principal(AppUser u) => new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, u.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)), new(ClaimTypes.Name, u.UserName), new(ClaimTypes.Role, u.Role.ToString()), new(StampClaim, u.Stamp)], Scheme));

    /// <summary>False once the user is disabled or their password or role has changed.</summary>
    public async Task<bool> StillValidAsync(ClaimsPrincipal p)
    {
        var name = p.Identity?.Name; var stamp = p.FindFirstValue(StampClaim);
        return await Db.Users.AsNoTracking().AnyAsync(u => u.UserName == name && u.Stamp == stamp && !u.Disabled);
    }

    public Task UpdateAsync(int id, UserRole role, bool disabled, string? newPassword) => ctx.AtomicAsync(async () =>
    {
        var u = await Db.Users.FindAsync(id) ?? throw new UserError("That user no longer exists.");
        if (u.Role == UserRole.Owner && (role != UserRole.Owner || disabled) && !await Db.Users.AnyAsync(x => x.Id != id && x.Role == UserRole.Owner && !x.Disabled)) throw new UserError("There must be at least one owner.");
        if (!string.IsNullOrEmpty(newPassword)) { CheckPassword(newPassword, u.UserName); u.PasswordHash = Hasher.HashPassword(u, newPassword); u.LockedUntilUtc = null; }
        u.Role = role; u.Disabled = disabled; u.Stamp = NewStamp(); ctx.Log("User changed", $"{u.UserName} ({role}{(disabled ? ", disabled" : "")})"); await Db.SaveChangesAsync();
    });

    private static void CheckPassword(string? p, string name)
    {
        if (p is null || p.Length < 12) throw new UserError("Use a password of at least 12 characters. A few random words works well.");
        if (p.Contains(name, StringComparison.OrdinalIgnoreCase) && name.Length > 3 || p.Distinct().Count() < 5) throw new UserError("That password is too easy to guess.");
        if (p.Length > 200) throw new UserError("That password is too long.");
    }
    private static string NewStamp() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
}
