using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Services;

/// <summary>Request body for POST /api/services/diets.</summary>
public sealed record DietInput(Guid PatientId, string Diet, int? FoodLevel, int? DrinkLevel, string? Allergies, string? Notes, string Ward, string? Bed);
/// <summary>Returned by DietService.CurrentAsync, DietService.ForPatientAsync and others.</summary>
public sealed record DietRow(Guid Id, PatientBrief? Patient, string Diet, int? FoodLevel, string Food, int? DrinkLevel, string Drink, string? Allergies, string? Notes,
    string Ward, string? Bed, DateTimeOffset OrderedAt, string OrderedBy, DateTimeOffset? EndedAt, string? EndedBy);

/// <summary>
/// Diet orders (0.65.0, ADR 0082): one current order per patient, with IDDSI food (3–7) and drink (0–4) levels, allergies from the nurse,
/// and the kitchen's meal list by ward. Allergies typed here are for the kitchen only; the patient's alert list stays the clinical record.
/// </summary>
public sealed class DietService(SvcDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Diets =
    [
        "Normal", "Vegetarian", "Vegan", "Halal", "Kosher", "Gluten free", "Diabetic", "Low salt", "Renal", "High energy high protein",
        "Soft", "Clear fluids", "Full fluids", "Nil by mouth",
    ];

    public static string FoodName(int? level) => level switch
    {
        null => "Regular",
        3 => "Liquidised (3)",
        4 => "Pureed (4)",
        5 => "Minced and moist (5)",
        6 => "Soft and bite-sized (6)",
        7 => "Easy to chew (7)",
        _ => "?",
    };

    public static string DrinkName(int? level) => level switch
    {
        null => "Thin",
        0 => "Thin (0)",
        1 => "Slightly thick (1)",
        2 => "Mildly thick (2)",
        3 => "Moderately thick (3)",
        4 => "Extremely thick (4)",
        _ => "?",
    };

    /// <summary>Orders a patient's diet, with texture levels, allergies and notes. The earlier order is ended.</summary>
    public async Task<(SvcDiet? Diet, IReadOnlyList<string> Errors)> OrderAsync(DietInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var diet = (r.Diet ?? "").Trim();
        var ward = (r.Ward ?? "").Trim();
        if (!Diets.Contains(diet, StringComparer.Ordinal)) errors.Add("Choose the diet.");
        if (r.FoodLevel is { } f && f is < 3 or > 7) errors.Add("The food level must be IDDSI 3 to 7 (or regular).");
        if (r.DrinkLevel is { } d && d is < 0 or > 4) errors.Add("The drink level must be IDDSI 0 to 4.");
        if (ward.Length is 0 or > 100) errors.Add("Say which ward the patient is on.");
        if ((r.Bed ?? "").Length > 20) errors.Add("Keep the bed to 20 characters.");
        if ((r.Allergies ?? "").Length > 300 || (r.Notes ?? "").Length > 300) errors.Add("Keep allergies and notes to 300 characters each.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        if (errors.Count > 0) return (null, errors);
        var now = clock.GetUtcNow();
        var current = await db.Diets.Where(x => x.PatientId == r.PatientId && x.EndedAt == null).ToListAsync(ct);
        foreach (var c in current) (c.EndedAt, c.EndedBy) = (now, user);
        var o = new SvcDiet
        {
            PatientId = r.PatientId,
            Diet = diet,
            FoodLevel = r.FoodLevel,
            DrinkLevel = r.DrinkLevel,
            Ward = ward,
            Bed = string.IsNullOrWhiteSpace(r.Bed) ? null : r.Bed.Trim(),
            Allergies = string.IsNullOrWhiteSpace(r.Allergies) ? null : r.Allergies.Trim(),
            Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim(),
            OrderedAt = now,
            OrderedBy = user,
        };
        db.Diets.Add(o);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "SvcDiet", o.Id.ToString(), r.PatientId.ToString(), reason: $"{diet}; food {FoodName(r.FoodLevel)}; drink {DrinkName(r.DrinkLevel)}", ct: ct);
        return (o, []);
    }

    public async Task<string?> EndAsync(Guid id, string user, CancellationToken ct = default)
    {
        var o = await db.Diets.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return "That diet order no longer exists.";
        if (o.EndedAt is not null) return "That diet order has already ended.";
        (o.EndedAt, o.EndedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcDiet", id.ToString(), o.PatientId.ToString(), reason: "ended", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<DietRow>> CurrentAsync(string? ward, CancellationToken ct = default)
    {
        var q = db.Diets.AsNoTracking().Where(x => x.EndedAt == null);
        if (!string.IsNullOrWhiteSpace(ward)) q = q.Where(x => x.Ward == ward);
        return await RowsAsync(await q.ToListAsync(ct), ct);
    }

    public async Task<IReadOnlyList<DietRow>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await RowsAsync(await db.Diets.AsNoTracking().Where(x => x.PatientId == patientId).ToListAsync(ct), ct);

    private async Task<IReadOnlyList<DietRow>> RowsAsync(List<SvcDiet> list, CancellationToken ct)
    {
        var pats = await Svc.PatientsAsync(patients, list.Select(x => x.PatientId), ct);
        return list.Select(x => new DietRow(x.Id, pats.GetValueOrDefault(x.PatientId), x.Diet, x.FoodLevel, FoodName(x.FoodLevel), x.DrinkLevel, DrinkName(x.DrinkLevel),
                x.Allergies, x.Notes, x.Ward, x.Bed, x.OrderedAt, x.OrderedBy, x.EndedAt, x.EndedBy))
            .OrderBy(x => x.Ward, StringComparer.Ordinal).ThenBy(x => x.Bed ?? "~", StringComparer.Ordinal).ThenByDescending(x => x.OrderedAt).ToList();
    }

    /// <summary>The kitchen's meal list: current diets by ward and bed, with a count per diet at the end.</summary>
    public async Task<string> MealListCsvAsync(string? ward, CancellationToken ct = default)
    {
        var rows = await CurrentAsync(ward, ct);
        var sb = new StringBuilder("ward,bed,patient,diet,food,drink,allergies,notes\n");
        foreach (var r in rows)
            sb.Append(string.Join(',', Svc.Csv(r.Ward), Svc.Csv(r.Bed), Svc.Csv(r.Patient?.Name), Svc.Csv(r.Diet), Svc.Csv(r.Food), Svc.Csv(r.Drink), Svc.Csv(r.Allergies), Svc.Csv(r.Notes))).Append('\n');
        sb.Append('\n').Append("diet,count\n");
        foreach (var g in rows.GroupBy(r => r.Diet).OrderBy(g => g.Key, StringComparer.Ordinal)) sb.Append(Svc.Csv(g.Key)).Append(',').Append(g.Count()).Append('\n');
        return sb.ToString();
    }
}
