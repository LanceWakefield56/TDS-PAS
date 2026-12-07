using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>
/// Languages (0.43.0): a nurse switches to French and back; a patient-style visitor picks Spanish on the sign-in page; the
/// administrator's Languages page shows how much of each language is translated.
/// </summary>
public sealed partial class Scenarios
{
    private const string LanguageArea = "Languages";

    private async Task LanguageStepsAsync()
    {
        await Step(LanguageArea, "A nurse switches the screens to French and back to English (Display & help)", LanguageNurseAsync);
        await Step(LanguageArea, "Sign-in page: choosing Spanish changes the words at once", LanguageSignInAsync);
        await Step(LanguageArea, "Administrator: Languages page shows how much is translated", LanguageAdminAsync);
    }

    private async Task<(Outcome, string)> LanguageNurseAsync()
    {
        var nurse = await As("nurse");
        var page = nurse.Page;
        try
        {
            await page.GotoAsync($"{bot.O.Url}/");
            await page.GetByRole(AriaRole.Button, new() { Name = "Display & help" }).ClickAsync();
            await page.Locator("#prefs-panel select").SelectOptionAsync("fr-FR");
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Se déconnecter" })).ToBeVisibleAsync(new() { Timeout = 15000 });
            await page.ReloadAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            var lang = await page.Locator("html").GetAttributeAsync("lang");
            var kept = await page.GetByRole(AriaRole.Button, new() { Name = "Se déconnecter" }).IsVisibleAsync();
            var note = await page.Locator(".lang-draft").IsVisibleAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Affichage et aide" }).ClickAsync();
            await page.Locator("#prefs-panel select").SelectOptionAsync("en-NZ");
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Sign out" })).ToBeVisibleAsync(new() { Timeout = 15000 });
            await page.Keyboard.PressAsync("Escape");
            return lang == "fr-FR" && kept && note
                ? (Outcome.Pass, "French applied at once, kept after reloading (with the machine-translation note), and back to English.")
                : (Outcome.Fail, $"After reload: lang {lang}, French kept {kept}, note shown {note}");
        }
        finally
        {
            await nurse.PutAsync("/api/me/preferences", new { theme = "auto", textSize = "normal", tips = true, language = "en-NZ" });
            await page.EvaluateAsync("() => localStorage.setItem('pas.lang', 'en-NZ')");
        }
    }

    private async Task<(Outcome, string)> LanguageSignInAsync()
    {
        await using var s = await bot.NewContextAsync("(nobody)");
        await s.Page.GotoAsync($"{bot.O.Url}/signin");
        await s.Page.Locator(".auth-lang select").SelectOptionAsync("es-ES");
        await Assertions.Expect(s.Page.GetByRole(AriaRole.Button, new() { Name = "Siguiente" })).ToBeVisibleAsync(new() { Timeout = 15000 });
        var lang = await s.Page.Locator("html").GetAttributeAsync("lang");
        await s.Page.Locator(".auth-lang select").SelectOptionAsync("ar");
        // The Arabic words load first, then the page turns (0.47: wait for it rather than read at once).
        try { await Assertions.Expect(s.Page.Locator("html")).ToHaveAttributeAsync("dir", "rtl", new() { Timeout = 15000 }); } catch (PlaywrightException) { /* reported below */ }
        var dir = await s.Page.Locator("html").GetAttributeAsync("dir");
        return lang == "es-ES" && dir == "rtl"
            ? (Outcome.Pass, "Spanish words appeared at once; Arabic turns the page right-to-left.")
            : (Outcome.Fail, $"lang {lang}, dir for Arabic {dir}");
    }

    private async Task<(Outcome, string)> LanguageAdminAsync()
    {
        var admin = await As("admin");
        var page = admin.Page;
        await page.GotoAsync($"{bot.O.Url}/admin/languages");
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "How much is translated" })).ToBeVisibleAsync(new() { Timeout = 15000 });
        var rows = await page.Locator("table").First.Locator("tbody tr").CountAsync();
        return rows >= 15 ? (Outcome.Pass, $"{rows} languages listed with their share translated.") : (Outcome.Fail, $"Only {rows} languages listed.");
    }
}
