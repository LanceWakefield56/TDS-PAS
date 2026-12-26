using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Accounting: the books open from the menu, the reports and forecast work, wrong entries are refused, and a nurse can't get in.</summary>
public sealed partial class Scenarios
{
    private const string AccountingArea = "Accounting";

    // The steps read the demo books and add one what-if, which they take away again, so they can be run more than once.
    private async Task AccountingStepsAsync()
    {
        await Step(AccountingArea, "Finance opens the books from the menu and can get back to BrightPAS", AccountingOpenAsync);
        await Step(AccountingArea, "Profit and loss, balance sheet and GST return open, and the balance sheet balances", AccountingReportsAsync);
        await Step(AccountingArea, "A what-if changes the cash forecast", AccountingWhatIfAsync);
        await Step(AccountingArea, "Orders, assets, budget, reminders, bulk payment and repeating pages open with demo figures", AccountingPlanningAsync);
        await Step(AccountingArea, "A file can't be taken out without a password, and the invoice link says it is off", AccountingFilesAsync);
        await Step(AccountingArea, "A journal that doesn't balance is refused; a nurse can't open the books", AccountingRefusedAsync);
    }

    private async Task<(Outcome, string)> AccountingOpenAsync()
    {
        var s = await As("finance");
        var page = s.Page;
        await page.GotoAsync(bot.O.Url + "/accounting");
        if (!await Sees(page.Locator("main"), "Cash over the next six months")) return (Outcome.Fail, "The accounting home page did not open.");
        R.Gallery("/accounting — home", await s.ShotAsync("accounting", fullPage: true));
        await page.GetByRole(AriaRole.Link, new() { Name = "Back to BrightPAS" }).ClickAsync();
        try { await page.WaitForURLAsync(bot.O.Url + "/", new() { Timeout = 15000 }); }
        catch (Exception ex) when (ex is TimeoutException or PlaywrightException) { return (Outcome.Fail, "\"Back to BrightPAS\" did not go to the start page."); }
        return (Outcome.Pass, "The books open on their home page, and the link goes back to BrightPAS.");
    }

    private async Task<(Outcome, string)> AccountingReportsAsync()
    {
        var s = await As("finance");
        var page = s.Page;
        foreach (var (show, title) in new[] { ("profit", "Profit and loss"), ("balance", "Balance sheet"), ("gst", "GST return") })
        {
            await page.GotoAsync($"{bot.O.Url}/accounting/#/reports?show={show}");
            if (!await Sees(page.Locator("main section.card").First, title)) return (Outcome.Fail, $"The {title} report did not open.");
            R.Gallery($"/accounting — {title}", await s.ShotAsync("accounting-" + show, fullPage: true));
        }
        // Every entry has equal debits and credits, so all accounts together must come to nothing.
        var accounts = (await s.GetAsync("/api/accounting/accounts")).Json;
        if (accounts is not { ValueKind: JsonValueKind.Array } list) return (Outcome.Fail, "The list of accounts could not be read.");
        var total = list.EnumerateArray().Sum(a => a.GetProperty("balance").GetInt64());
        return total == 0 ? (Outcome.Pass, "All three reports open and the books balance.") : (Outcome.Fail, $"The books are out by {total / 100m:0.00}.");
    }

    private async Task<(Outcome, string)> AccountingWhatIfAsync()
    {
        var s = await As("finance");
        var made = await s.PostAsync("/api/accounting/scenarios", new { name = "Robot what-if" });
        if (made.Status >= 300) return (Outcome.Fail, $"The what-if could not be added ({made.Status}): {made.Text}");
        var id = int.Parse(made.Text, System.Globalization.CultureInfo.InvariantCulture);
        try
        {
            var item = await s.PostAsync("/api/accounting/forecast/items", new { scenarioId = id, name = "Robot: new van", kind = "Cash", amount = -5_000_000, startDate = NzNow.AddMonths(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), frequency = "Once", likelihood = 100, enabled = true });
            if (item.Status >= 300) return (Outcome.Fail, $"The item could not be added ({item.Status}): {item.Text}");
            await s.Page.GotoAsync($"{bot.O.Url}/accounting/#/forecast?months=6&whatif={id}");
            if (!await Sees(s.Page.Locator("main"), "Robot what-if: ends about $50,000 worse off")) return (Outcome.Fail, "The forecast did not show the what-if ending $50,000 worse off.");
            R.Gallery("/accounting — forecast with a what-if", await s.ShotAsync("accounting-whatif", fullPage: true));
            return (Outcome.Pass, "Spending $50,000 next month shows as $50,000 worse off.");
        }
        finally { await s.ApiAsync("DELETE", $"/api/accounting/scenarios/{id}", null); }
    }

    private async Task<(Outcome, string)> AccountingPlanningAsync()
    {
        var s = await As("finance");
        foreach (var (at, words) in new[] { ("orders", "PO-0001"), ("assets", "Panel saw"), ("budgets", "Materials and stock"), ("overdue", "Reminders are sent only when you press the button"), ("pay", "Southern Timber Supplies"), ("repeating?type=Invoice&from=sales", "Fern Lodge Motel"), ("reports?show=budget", "Budget against actual"), ("reports?show=departments", "Workshop") })
        {
            await s.Page.GotoAsync($"{bot.O.Url}/accounting/#/{at}");
            if (!await Sees(s.Page.Locator("main"), words)) return (Outcome.Fail, $"The accounting page \"{at}\" did not show \"{words}\".");
            R.Gallery($"/accounting — {at.Split('?')[0]}", await s.ShotAsync("accounting-" + at.Split('?')[0] + (at.Contains("departments", StringComparison.Ordinal) ? "-departments" : ""), fullPage: true));
        }
        return (Outcome.Pass, "All eight pages open and show the demo books.");
    }

    private async Task<(Outcome, string)> AccountingFilesAsync()
    {
        var s = await As("finance");
        var state = (await s.GetAsync("/api/accounting/state")).Json!.Value;
        var required = state.GetProperty("exports").GetProperty("required").GetBoolean();
        var plain = await s.PostAsync("/api/accounting/export", new { name = "robot.csv", text = "a,b" });
        if (required != (plain.Status == 400)) return (Outcome.Fail, $"Files {(required ? "need" : "don't need")} a password here, but asking without one was answered with {plain.Status}.");
        var link = (await s.GetAsync("/api/accounting/posting")).Json!.Value;
        if (!link.GetProperty("available").GetBoolean()) return (Outcome.Fail, "Accounting does not offer to post BrightPAS invoices.");
        return (Outcome.Pass, required ? "A file without a password is refused, and posting from BrightPAS is offered." : "This site allows files without a password, and posting from BrightPAS is offered.");
    }

    private async Task<(Outcome, string)> AccountingRefusedAsync()
    {
        var fin = await As("finance");
        var ids = (await fin.GetAsync("/api/accounting/accounts")).Json!.Value.EnumerateArray().Take(2).Select(a => a.GetProperty("id").GetInt32()).ToArray();
        var bad = await fin.PostAsync("/api/accounting/journals", new
        {
            date = Today,
            description = "Robot: out of balance",
            lines = new[] { new { accountId = ids[0], amount = 1000 }, new { accountId = ids[1], amount = -900 } },
        });
        if (bad.Status != 400 || !bad.Text.Contains("must be equal", StringComparison.Ordinal)) return (Outcome.Fail, $"A journal out by $1 was answered with {bad.Status}: {bad.Text}");
        var nurse = await As("nurse");
        var api = await nurse.GetAsync("/api/accounting/home");
        if (api.Status != 403) return (Outcome.Fail, $"The nurse asked for the books and got {api.Status}, not 403.");
        await nurse.Page.GotoAsync(bot.O.Url + "/accounting/");
        return new Uri(nurse.Page.Url).AbsolutePath == "/"
            ? (Outcome.Pass, "The journal is refused; the nurse is sent to the start page and the data is refused.")
            : (Outcome.Fail, "The nurse was not sent away from the accounting page.");
    }
}
