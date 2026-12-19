using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>
/// "Does it work like a person expects?" (added 14 Dec 2026 at Lance's request). For every account's menu and every page in it, once per page:
/// the menu itself makes sense (no duplicates, short clear names, the current page highlighted), every tab on every page opens cleanly and
/// keeps its place when the page is reloaded or linked to, the browser Back button returns to where you were, the keyboard can reach the
/// page with a visible focus ring, and every pop-up form opens with a title and labelled fields, keeps the keyboard inside it, and closes
/// with Esc or the × button without leaving anything behind. Nothing is saved: pop-ups are closed, not submitted (the crawler's form test
/// covers saving).
/// </summary>
public sealed partial class Flows(Bot bot, Crawler crawler)
{
    private Report R => bot.R;
    private const string Area = "flows";
    private readonly HashSet<string> _pagesDone = new(StringComparer.Ordinal);
    private readonly HashSet<string> _menusDone = new(StringComparer.Ordinal);

    // Buttons that usually open a pop-up form. Anything else may act straight away, so it is left to the crawler (which knows the risky ones).
    [GeneratedRegex(@"^(add|new|edit|change|record|notify|enrol|plan|book|request|make|answer|find|create|upload|import|open|start|set up|raise|report|refer|declare|register)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Opener();

    // Even if they look like openers, never press these here.
    [GeneratedRegex(@"sign ?out|delete|remove|send|submit|approve|decline|cancel booking|discharge|release|merge|purge|destroy|run|load|sign\b|lock|reset|revoke|break.?glass|record as sent|record contact|version|draft|copy|duplicate|generate|from this|add to|now\b", RegexOptions.IgnoreCase)]
    private static partial Regex Never();

    public async Task RunAccountAsync(DemoAccount a)
    {
        Session s;
        try { s = await bot.SignInAsync(a.UserName); }
        catch (Exception ex) when (ex is TimeoutException or PlaywrightException or InvalidOperationException)
        {
            R.Add(Area, a.UserName, "/signin", "Sign in", Outcome.Fail, ex.Message.Split('\n')[0]);
            return;
        }
        await using var _ = s;
        var p = s.Page;
        await p.GotoAsync(bot.O.Url + "/");
        await Crawler.Settle(p, 1000);
        var menu = (await p.Locator("nav#mainnav a").EvaluateAllAsync<JsonElement>(
                "els => els.map(e => ({ href: e.getAttribute('href') || '/', text: (e.textContent || '').replace(/\\d+$/, '').trim(), group: (e.closest('details,section,div[data-group]')?.querySelector('summary,h2,h3')?.textContent || '').trim() }))"))
            .EnumerateArray().Select(x => (Href: x.GetProperty("href").GetString()!, Text: x.GetProperty("text").GetString()!, Group: x.GetProperty("group").GetString()!)).ToList();
        CheckMenu(a.UserName, menu);

        foreach (var (href, text, _) in menu)
        {
            var pat = Crawler.Pattern(href);
            if (href.StartsWith("http", StringComparison.Ordinal) || !_pagesDone.Add(pat)) continue;
            try { await PageAsync(s, href, text); }
            catch (Exception ex) when (ex is TimeoutException or PlaywrightException)
            {
                R.Add(Area, s.Account, href, "Page flow checks", Outcome.Warn, "The robot could not finish the checks: " + ex.Message.Split('\n')[0], await s.ShotAsync(pat + "-flows"));
            }
        }
    }

    /// <summary>Menu sense: duplicates, long names, very long groups.</summary>
    private void CheckMenu(string account, List<(string Href, string Text, string Group)> menu)
    {
        var key = string.Join("|", menu.Select(m => m.Href));
        if (!_menusDone.Add(key)) return;
        var dupNames = menu.GroupBy(m => m.Text, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        var dupLinks = menu.GroupBy(m => m.Href, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => $"{g.Key} ({string.Join(", ", g.Select(x => x.Text))})").ToList();
        var longNames = menu.Where(m => m.Text.Length > 30).Select(m => m.Text).ToList();
        var empty = menu.Where(m => m.Text.Length == 0).Select(m => m.Href).ToList();
        var bigGroups = menu.Where(m => m.Group.Length > 0).GroupBy(m => m.Group).Where(g => g.Count() > 18).Select(g => $"{g.Key} ({g.Count()})").ToList();
        R.Add(Area, account, "menu", "No two menu entries share a name", dupNames.Count == 0 ? Outcome.Pass : Outcome.Warn, dupNames.Count == 0 ? $"{menu.Count} entries" : "Same name twice: " + string.Join(", ", dupNames));
        R.Add(Area, account, "menu", "No two menu entries open the same page", dupLinks.Count == 0 ? Outcome.Pass : Outcome.Warn, string.Join("; ", dupLinks));
        R.Add(Area, account, "menu", "Menu names are short and clear", longNames.Count == 0 && empty.Count == 0 ? Outcome.Pass : Outcome.Warn,
            string.Join("; ", longNames.Select(x => $"\"{x}\" is long").Concat(empty.Select(x => $"{x} has no name"))));
        if (bigGroups.Count > 0) R.Add(Area, account, "menu", "Menu groups are easy to scan", Outcome.Warn, "Groups with more than 18 entries (hard to scan – consider splitting): " + string.Join(", ", bigGroups));
    }

    private async Task PageAsync(Session s, string href, string menuText)
    {
        var p = s.Page;
        var pat = Crawler.Pattern(href);

        // 1. Arrive from the menu: the current entry is highlighted.
        await p.GotoAsync(bot.O.Url + "/");
        await Crawler.Settle(p, 200);
        var link = p.Locator($"nav#mainnav a[href='{href}']").First;
        if (await link.CountAsync() == 0) return;
        if (!await link.IsVisibleAsync()) { await OpenGroupAsync(link); }
        var mark = s.Mark();
        try { await link.ClickAsync(new() { Timeout = 5000 }); }
        catch (PlaywrightException) { await p.GotoAsync(bot.O.Url + href); }
        await Crawler.Settle(p, 300);
        var bad = (await crawler.ProblemsAsync(s, mark, true)).Where(x => x.Outcome == Outcome.Fail).ToList();
        if (bad.Count > 0) { R.Add(Area, s.Account, href, $"Menu \"{menuText}\" opens its page", Outcome.Fail, string.Join(" | ", bad.Select(x => x.Detail)), await s.ShotAsync(pat + "-menu")); return; }
        var highlighted = await p.Locator($"nav#mainnav a[href='{href}'][aria-current='page'], nav#mainnav a[href='{href}'].active").CountAsync() > 0;
        R.Add(Area, s.Account, href, "The menu shows which page you are on", highlighted ? Outcome.Pass : Outcome.Warn, highlighted ? "" : $"\"{menuText}\" is not highlighted while its page is open.");

        // 2. Keyboard: the first Tab lands on something visible with a focus ring.
        await p.Keyboard.PressAsync("Tab");
        var focus = await p.EvaluateAsync<JsonElement>("""
            () => { const e = document.activeElement; if (!e || e === document.body) return { ok: false, what: 'nothing' };
              const s = getComputedStyle(e); const r = e.getBoundingClientRect();
              const ring = (s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) > 0) || (s.boxShadow && s.boxShadow !== 'none');
              return { ok: r.width > 0 && r.height > 0, ring, what: (e.innerText || e.getAttribute('aria-label') || e.tagName).trim().slice(0, 40) }; }
            """);
        if (!focus.GetProperty("ok").GetBoolean()) R.Add(Area, s.Account, href, "The keyboard can reach the page", Outcome.Warn, "Pressing Tab did not move to anything visible.");
        else if (!focus.GetProperty("ring").GetBoolean()) R.Add(Area, s.Account, href, "Keyboard focus can be seen", Outcome.Warn, $"Tab reached \"{focus.GetProperty("what").GetString()}\" but nothing shows where the focus is.");

        // 3. Every tab opens cleanly, and a reload or shared link keeps the same tab.
        var tabs = await p.Locator("main [role=tab]:visible").AllInnerTextsAsync();
        var tabNames = tabs.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct().ToList();
        var tabFails = new List<string>();
        var tabKept = 0;
        foreach (var t in tabNames)
        {
            var tab = p.Locator("main").GetByRole(AriaRole.Tab, new() { Name = t, Exact = true }).First;
            if (await tab.CountAsync() == 0) continue;
            mark = s.Mark();
            try { await tab.ClickAsync(new() { Timeout = 4000 }); } catch (PlaywrightException ex) { tabFails.Add($"\"{t}\" could not be pressed ({ex.Message.Split('\n')[0]})"); continue; }
            await Crawler.Settle(p, 250);
            var tp = (await crawler.ProblemsAsync(s, mark, false)).Where(x => x.Outcome == Outcome.Fail).ToList();
            if (await tab.GetAttributeAsync("aria-selected") != "true") tabFails.Add($"\"{t}\" did not become the selected tab");
            if (tp.Count > 0) { tabFails.Add($"\"{t}\": {string.Join(" | ", tp.Select(x => x.Detail))}"); await s.ShotAsync(pat + "-tab-" + t); }
            foreach (var n in await Usability.LeaksAsync(p, pat)) R.Add("screens", s.Account, $"{href} › {t}", n.Check, n.Outcome, n.Detail);
            if (p.Url.Contains("tab=", StringComparison.Ordinal))
            {
                await p.ReloadAsync();
                await Crawler.Settle(p, 200);
                var still = p.Locator("main").GetByRole(AriaRole.Tab, new() { Name = t, Exact = true }).First;
                if (await still.CountAsync() > 0 && await still.GetAttributeAsync("aria-selected") == "true") tabKept++;
                else tabFails.Add($"\"{t}\" is lost when the page is reloaded or the link shared");
            }
            await PopupsAsync(s, href, t);
        }
        if (tabNames.Count > 0)
            R.Add(Area, s.Account, href, $"Every tab opens ({tabNames.Count})", tabFails.Count == 0 ? Outcome.Pass : Outcome.Fail, tabFails.Count == 0 ? $"{string.Join(", ", tabNames)}; {tabKept} kept on reload" : string.Join("; ", tabFails));
        else await PopupsAsync(s, href, null);

        // 4. Back button: open a record from the page, then Back returns to the page.
        await p.GotoAsync(bot.O.Url + href);
        await Crawler.Settle(p, 200);
        var rec = p.Locator("main table a[href^='/']:visible").First;
        if (await rec.CountAsync() > 0)
        {
            var before = p.Url;
            try
            {
                await rec.ClickAsync(new() { Timeout = 4000 });
                await Crawler.Settle(p, 200);
                if (p.Url != before)
                {
                    await p.GoBackAsync();
                    await Crawler.Settle(p, 200);
                    var back = Crawler.Pattern(new Uri(p.Url).PathAndQuery) == Crawler.Pattern(new Uri(before).PathAndQuery);
                    R.Add(Area, s.Account, href, "Back returns to the list", back ? Outcome.Pass : Outcome.Warn, back ? "" : $"After opening a record and pressing Back, the browser is on {p.Url} instead of {before}.");
                }
            }
            catch (PlaywrightException) { /* a link the page replaced while loading: covered by the crawler */ }
        }
    }

    private static async Task OpenGroupAsync(ILocator link)
    {
        try { await link.EvaluateAsync("e => { const d = e.closest('details'); if (d) d.open = true; }"); } catch (PlaywrightException) { }
    }

    /// <summary>Opens each pop-up form on the page (or tab) and checks it the way a person would meet it, then closes it without saving.</summary>
    private async Task PopupsAsync(Session s, string href, string? tab)
    {
        var p = s.Page;
        var where = tab is null ? href : $"{href} › {tab}";
        List<string> labels;
        try
        {
            labels = (await p.Locator("main button:visible:not([disabled]):not([role=tab])").EvaluateAllAsync<string[]>(
                "els => els.filter(e => !e.closest('dialog') && !e.closest('form') && e.type !== 'submit').map(e => (e.innerText || e.getAttribute('aria-label') || '').trim().replace(/\\s+/g, ' ')).filter(t => t && t.length < 50)"))
                .Distinct().Where(t => Opener().IsMatch(t) && !Never().IsMatch(t)).Take(8).ToList();
        }
        catch (PlaywrightException) { return; }
        foreach (var text in labels)
        {
            var btn = p.Locator("main").GetByRole(AriaRole.Button, new() { Name = text, Exact = true }).First;
            if (await btn.CountAsync() == 0) continue;
            var mark = s.Mark();
            try { await btn.ClickAsync(new() { Timeout = 4000 }); } catch (PlaywrightException) { continue; }
            await Crawler.Settle(p, 300);
            var dialog = p.Locator("dialog[open]").First;
            if (await dialog.CountAsync() == 0)
            {
                // Not a pop-up (opened in place or went to another page): just make sure nothing broke, then go back.
                var bad = (await crawler.ProblemsAsync(s, mark, false)).Where(x => x.Outcome == Outcome.Fail).ToList();
                if (bad.Count > 0) R.Add(Area, s.Account, where, $"Button \"{text}\"", Outcome.Fail, string.Join(" | ", bad.Select(x => x.Detail)), await s.ShotAsync(Crawler.Pattern(href) + "-" + text));
                await p.GotoAsync(bot.O.Url + href + (tab is null ? "" : ""));
                await Crawler.Settle(p, 200);
                if (tab is not null) { var tb = p.Locator("main").GetByRole(AriaRole.Tab, new() { Name = tab, Exact = true }).First; if (await tb.CountAsync() > 0) { await tb.ClickAsync(); await Crawler.Settle(p, 200); } }
                continue;
            }
            var info = await dialog.EvaluateAsync<JsonElement>("""
                d => {
                  const vis = e => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0; };
                  const title = (d.querySelector('h1,h2,h3')?.innerText || '').trim();
                  const fields = [...d.querySelectorAll('input:not([type=hidden]),select,textarea')].filter(vis);
                  const unlabelled = fields.filter(i => !i.labels?.length && !i.getAttribute('aria-label') && !i.getAttribute('aria-labelledby')).map(i => i.name || i.type || i.tagName.toLowerCase());
                  const buttons = [...d.querySelectorAll('button')].filter(vis).map(b => (b.innerText || b.getAttribute('aria-label') || '').trim());
                  const inside = d.contains(document.activeElement);
                  const r = d.getBoundingClientRect();
                  return { title, fields: fields.length, unlabelled, buttons, inside, fits: r.top >= -1 && r.left >= -1 && r.right <= innerWidth + 1, tall: r.height > innerHeight + 1 && getComputedStyle(d).overflowY === 'visible' };
                }
                """);
            var problems = new List<string>();
            var title = info.GetProperty("title").GetString() ?? "";
            if (title.Length == 0) problems.Add("has no title");
            var unl = info.GetProperty("unlabelled").EnumerateArray().Select(x => x.GetString()).ToList();
            if (unl.Count > 0) problems.Add($"{unl.Count} field(s) with no label ({string.Join(", ", unl.Take(4))})");
            var buttons = info.GetProperty("buttons").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
            if (!buttons.Any(b => b.Length > 1 && !b.Equals("Close", StringComparison.OrdinalIgnoreCase))) problems.Add("has no button to save or carry on");
            if (!info.GetProperty("inside").GetBoolean()) problems.Add("the keyboard is not inside the pop-up (Tab would go to the page behind)");
            if (!info.GetProperty("fits").GetBoolean()) problems.Add("does not fit in the window");
            if (info.GetProperty("tall").GetBoolean()) problems.Add("is taller than the window and cannot scroll");
            var leaks = await Usability.LeaksAsync(p, Crawler.Pattern(href));
            problems.AddRange(leaks.Where(l => l.Outcome == Outcome.Fail).Select(l => $"{l.Check}: {l.Detail}"));

            // Esc closes it; if not, the × button must.
            await p.Keyboard.PressAsync("Escape");
            await p.WaitForTimeoutAsync(250);
            var escClosed = await p.Locator("dialog[open]").CountAsync() == 0;
            if (!escClosed)
            {
                problems.Add("Esc does not close it");
                var x = p.Locator("dialog[open] .modal-close, dialog[open] button[aria-label='Close']").First;
                if (await x.CountAsync() > 0) { await x.ClickAsync(); await p.WaitForTimeoutAsync(250); }
                if (await p.Locator("dialog[open]").CountAsync() > 0) problems.Add("the × button does not close it either");
            }
            var after = (await crawler.ProblemsAsync(s, mark, false)).Where(x => x.Outcome == Outcome.Fail).ToList();
            problems.AddRange(after.Select(x => x.Detail));
            var check = $"Pop-up \"{(title.Length > 0 ? title : text)}\" (from \"{text}\")";
            if (problems.Count == 0) R.Add(Area, s.Account, where, check, Outcome.Pass, $"{info.GetProperty("fields").GetInt32()} labelled field(s); Esc closes it; nothing saved.");
            else R.Add(Area, s.Account, where, check, problems.Any(x => x.Contains("crash", StringComparison.OrdinalIgnoreCase) || x.StartsWith("Server", StringComparison.Ordinal) || x.Contains("does not close", StringComparison.Ordinal)) ? Outcome.Fail : Outcome.Warn,
                string.Join("; ", problems), await s.ShotAsync(Crawler.Pattern(href) + "-popup-" + text));
            if (await p.Locator("dialog[open]").CountAsync() > 0) { await p.GotoAsync(bot.O.Url + href); await Crawler.Settle(p, 200); }
        }
    }
}
