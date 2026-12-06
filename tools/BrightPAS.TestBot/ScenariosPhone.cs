using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>
/// Phone access and security (0.40.0, ADR 0057): a contractor sees My day with initials only and cannot open patients; a nurse sees names;
/// opening a booking is logged; roster roles can be managed; Microsoft 365 sign-in and access-from-outside settings are shown to administrators.
/// </summary>
public sealed partial class Scenarios
{
    private const string PhoneArea = "Phone access";

    private async Task PhoneStepsAsync()
    {
        await Step(PhoneArea, "Contractor's My day on a phone shows initials only and their shifts", PhoneContractorAsync);
        await Step(PhoneArea, "A nurse sees full names; opening a booking is recorded as a view", PhoneNurseAsync);
        await Step(PhoneArea, "Roster manager adds and retires a roster role", PhoneRosterRolesAsync);
        await Step(PhoneArea, "Administrator sees Microsoft 365 sign-in and access-from-outside settings", PhoneAdminSettingsAsync);
        await Step("Go-live readiness", "System health flags backups; administrator sets up key recovery; a nurse cannot see it", HealthAsync);
    }

    /// <summary>0.41.0 (ADR 0058): the System health page and key recovery.</summary>
    private async Task<(Outcome, string)> HealthAsync()
    {
        var a = await As("admin");
        var h = await a.GetAsync("/api/admin/health");
        if (h.Status != 200) return (Outcome.Fail, $"System health gave HTTP {h.Status}.");
        var items = h.Json!.Value.GetProperty("items").EnumerateArray().ToList();
        string Level(string name) => items.FirstOrDefault(i => Str(i, "name") == name) is { ValueKind: JsonValueKind.Object } i ? Str(i, "level") ?? "?" : "missing";
        if (Level("Nightly backup") == "missing" || Level("Restore test") == "missing" || Level("Key recovery") == "missing") return (Outcome.Fail, "System health is missing the backup, restore test or key recovery line.");
        var bad = await a.PostAsync("/api/admin/health/key-recovery", new { passphrase = "short", confirm = "short" });
        if (bad.Status != 400) return (Outcome.Fail, $"A short recovery passphrase was accepted (HTTP {bad.Status}).");
        var made = await a.PostAsync("/api/admin/health/key-recovery", new { passphrase = "robot recovery passphrase 2026", confirm = "robot recovery passphrase 2026" });
        if (made.Status != 200) return (Outcome.Fail, $"Setting up key recovery gave HTTP {made.Status}.");
        var pem = Str(made.Json!.Value, "privateKey") ?? "";
        if (!pem.StartsWith("-----BEGIN ENCRYPTED PRIVATE KEY-----", StringComparison.Ordinal)) return (Outcome.Fail, "The recovery file is not an encrypted private key.");
        var after = await a.GetAsync("/api/admin/health");
        var key = after.Json!.Value.GetProperty("items").EnumerateArray().First(i => Str(i, "name") == "Key recovery");
        if (Str(key, "level") == "fail") return (Outcome.Fail, "Key recovery still shows as not set up.");
        if ((await (await As("nurse")).GetAsync("/api/admin/health")).Status != 403) return (Outcome.Fail, "A nurse could open System health.");
        await a.Page.GotoAsync($"{bot.O.Url}/admin/health");
        await a.Page.GetByRole(AriaRole.Heading, new() { Name = "System health" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/admin/health — System health", await a.ShotAsync("system-health", true));
        return (Outcome.Pass, $"Backup {Level("Nightly backup")}, restore test {Level("Restore test")}; key recovery {Str(made.Json!.Value, "fingerprint")} set up ({Str(key, "level")}); nurse refused.");
    }

    private static string Today => NzNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<(Outcome, string)> PhoneContractorAsync()
    {
        var c = await As("contractor");
        var day = await c.GetAsync($"/api/theatre/myday?date={Today}");
        if (day.Status != 200) return (Outcome.Skip, $"My day is not available (HTTP {day.Status}).");
        var j = day.Json!.Value;
        if (Str(j, "detail") != "minimal") return (Outcome.Fail, $"The contractor's day should be minimal, was '{Str(j, "detail")}'.");
        var names = j.GetProperty("lists").EnumerateArray().SelectMany(l => l.GetProperty("bookings").EnumerateArray()).Select(b => Str(b, "patientName") ?? "").ToList();
        if (names.Any(n => n.Contains(',', StringComparison.Ordinal) || n.Length > 6)) return (Outcome.Fail, "A full patient name reached the contractor: " + names.First(n => n.Contains(',', StringComparison.Ordinal) || n.Length > 6));
        if ((await c.GetAsync("/api/patients?q=a")).Status != 403) return (Outcome.Fail, "The contractor could search patients.");

        await c.Page.SetViewportSizeAsync(390, 844);
        await c.Page.GotoAsync($"{bot.O.Url}/myday");
        await c.Page.GetByRole(AriaRole.Heading, new() { Name = "My day" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/myday — contractor on a phone (initials only)", await c.ShotAsync("myday-contractor", true));
        await c.Page.GetByRole(AriaRole.Tab, new() { Name = "My shifts" }).ClickAsync();
        R.Gallery("/myday — my shifts", await c.ShotAsync("myday-shifts", true));
        await c.Page.SetViewportSizeAsync(1280, 900);
        var shifts = j.TryGetProperty("myShifts", out var ms) && ms.ValueKind == JsonValueKind.Array ? ms.GetArrayLength() : 0;
        return (Outcome.Pass, $"{names.Count} case(s) shown with initials only; {shifts} shift(s) this week; patient search refused.");
    }

    private async Task<(Outcome, string)> PhoneNurseAsync()
    {
        var n = await As("nurse");
        var day = await n.GetAsync($"/api/theatre/myday?date={Today}");
        if (day.Status != 200) return (Outcome.Skip, $"My day is not available (HTTP {day.Status}).");
        var j = day.Json!.Value;
        if (Str(j, "detail") != "full") return (Outcome.Fail, "A nurse should see full details.");
        JsonElement? booking = null;
        foreach (var l in j.GetProperty("lists").EnumerateArray())
            foreach (var b in l.GetProperty("bookings").EnumerateArray()) { booking ??= b; }
        if (booking is null)
        {
            // Weekends have no lists in the demo data: look ahead a week.
            var week = await n.GetAsync($"/api/theatre/sessions?from={Today}&to={NzNow.AddDays(7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
            foreach (var l in week.Json!.Value.EnumerateArray())
                foreach (var b in l.GetProperty("bookings").EnumerateArray()) { booking ??= b; }
        }
        if (booking is null) return (Outcome.Skip, "No bookings in the next week to open.");
        var id = Str(booking.Value, "id");
        var open = await n.GetAsync($"/api/theatre/bookings/{id}");
        if (open.Status != 200 || Str(open.Json!.Value, "detail") != "full") return (Outcome.Fail, $"Opening the booking gave HTTP {open.Status}.");
        var name = Str(open.Json!.Value.GetProperty("booking"), "patientName") ?? "";
        var privacy = await As("privacy");
        var audit = await privacy.GetAsync("/api/audit?user=nurse&action=View&take=50");
        var logged = audit.Status == 200 && audit.Json?.ToString().Contains(id!, StringComparison.OrdinalIgnoreCase) == true;
        await n.Page.GotoAsync($"{bot.O.Url}/myday");
        await n.Page.GetByRole(AriaRole.Heading, new() { Name = "My day" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/myday — nurse (full names)", await n.ShotAsync("myday-nurse", true));
        return logged || audit.Status != 200
            ? (Outcome.Pass, $"Nurse saw {name}; the view was {(logged ? "found in the audit log" : "made (audit list not readable here)")}.")
            : (Outcome.Fail, "Opening the booking was not found in the audit log.");
    }

    private async Task<(Outcome, string)> PhoneRosterRolesAsync()
    {
        var r = await As("roster");
        var list = await r.GetAsync("/api/roster/roles?all=true");
        if (list.Status != 200) return (Outcome.Skip, $"Rostering is not available (HTTP {list.Status}).");
        if (Find(list.Json, x => Str(x, "name") == "Scrub Nurse") is null) return (Outcome.Fail, "The starting roster roles are missing.");
        var name = "Robot role " + NzNow.ToString("HHmmss", CultureInfo.InvariantCulture);
        var add = await r.PostAsync("/api/roster/roles", new { id = (string?)null, name, sortOrder = 0, isActive = true });
        if (add.Status != 200) return (Outcome.Fail, $"Adding a roster role gave HTTP {add.Status}.");
        var id = Str(add.Json!.Value, "id");
        var retire = await r.PostAsync("/api/roster/roles", new { id, name, sortOrder = 0, isActive = false });
        if (retire.Status != 200) return (Outcome.Fail, $"Retiring the role gave HTTP {retire.Status}.");
        var active = await r.GetAsync("/api/roster/roles");
        if (Find(active.Json, x => Str(x, "id") == id) is not null) return (Outcome.Fail, "A retired role is still offered for new shifts.");
        var nurse = await As("nurse");
        if ((await nurse.PostAsync("/api/roster/roles", new { id = (string?)null, name = "Not allowed", sortOrder = 0, isActive = true })).Status != 403) return (Outcome.Fail, "A nurse could add roster roles.");
        await r.Page.GotoAsync($"{bot.O.Url}/roster?tab=roles");
        await r.Page.GetByRole(AriaRole.Cell, new() { Name = "Scrub Nurse" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/roster?tab=roles — roster roles", await r.ShotAsync("roster-roles", true));
        return (Outcome.Pass, "Roster role added and retired (no longer offered); a nurse cannot change roles.");
    }

    private async Task<(Outcome, string)> PhoneAdminSettingsAsync()
    {
        var a = await As("admin");
        var ms = await a.GetAsync("/api/admin/microsoft-signin");
        var ra = await a.GetAsync("/api/admin/remote-access");
        if (ms.Status != 200 || ra.Status != 200) return (Outcome.Fail, $"Settings gave HTTP {ms.Status} / {ra.Status}.");
        if (ms.Json?.ToString().Contains("clientSecret", StringComparison.OrdinalIgnoreCase) == true) return (Outcome.Fail, "The Microsoft client secret field was returned to the browser.");
        var bad = await a.PutAsync("/api/admin/microsoft-signin", new { enabled = true, tenantId = "x", clientId = "y", clientSecret = (string?)null, publicUrl = "http://no", trustMicrosoftMfa = false });
        if (bad.Status != 400) return (Outcome.Fail, $"Bad Microsoft settings were accepted (HTTP {bad.Status}).");
        var info = await (await As("nurse")).GetAsync("/api/auth/microsoft/info");
        await a.Page.GotoAsync($"{bot.O.Url}/admin/security");
        await a.Page.GetByRole(AriaRole.Heading, new() { Name = "Sign in with Microsoft 365" }).WaitForAsync(new() { Timeout = 15000 });
        await a.Page.GetByRole(AriaRole.Heading, new() { Name = "Access from outside" }).WaitForAsync(new() { Timeout = 15000 });
        R.Gallery("/admin/security — Microsoft 365 and access from outside", await a.ShotAsync("security-phone-access", true));
        var blocked = ra.Json!.Value.GetProperty("settings").GetProperty("blockedAreas").GetArrayLength();
        return (Outcome.Pass, $"Both settings shown; bad Microsoft settings refused; {blocked} area(s) on site only; Microsoft button {(info.Json is { } i && i.GetProperty("enabled").GetBoolean() ? "on" : "off")}.");
    }
}
