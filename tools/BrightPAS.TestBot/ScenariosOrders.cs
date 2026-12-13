using System.Text.Json;
using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Orders and decision support (0.69.0): a nurse acknowledges the demo VTE alert on screen; a sepsis screen with red flags raises
/// an alert; an order set's lab orders go straight to the laboratory.</summary>
public sealed partial class Scenarios
{
    private const string OrdersArea = "Orders and decision support";

    private async Task OrdersStepsAsync()
    {
        await Step(OrdersArea, "A nurse acknowledges a high VTE risk alert with what was done", OrdAckAsync);
        await Step(OrdersArea, "A sepsis screen with red flags raises an alert; lab orders go to the laboratory", OrdApiAsync);
    }

    private async Task<(Outcome, string)> OrdAckAsync()
    {
        var n = await As("nurse");
        var page = n.Page;
        await page.GotoAsync($"{bot.O.Url}/orders?tab=alerts");
        var row = page.Locator("tbody tr", new() { HasText = "VTE" }).First;
        try { await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The demo VTE alert is not on the alerts list."); }
        var patient = (await row.Locator("td").First.InnerTextAsync()).Trim();
        await row.GetByRole(AriaRole.Button, new() { Name = "Acknowledge", Exact = true }).ClickAsync();
        await page.GetByLabel("What was done, or why not").FillAsync("Enoxaparin and stockings started as advised.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save acknowledgement" }).ClickAsync();
        try { await Assertions.Expect(page.Locator("tbody tr", new() { HasText = "VTE" }).Filter(new() { HasText = patient })).ToHaveCountAsync(0, new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The alert is still open: " + string.Join(" ", await page.Locator("[role=alert]").AllInnerTextsAsync())); }
        return (Outcome.Pass, $"VTE alert for {patient} acknowledged with a note.");
    }

    private async Task<(Outcome, string)> OrdApiAsync()
    {
        if (_patient is null) return (Outcome.Skip, "No test patient.");
        var n = await As("nurse");
        var a = await n.PostAsync("/api/orders/assess", new { patientId = _patient.Id, kind = "Sepsis", answers = new Dictionary<string, string> { ["infection"] = "true", ["respRate"] = "26", ["systolic"] = "88", ["heartRate"] = "128" } });
        if (a.Status != 200) return (Outcome.Fail, $"Sepsis screen refused ({a.Status}): {a.Text}");
        using (var j = JsonDocument.Parse(a.Text))
        {
            if (j.RootElement.GetProperty("level").GetString() != "High") return (Outcome.Fail, $"Red flags did not give a high level: {a.Text}");
            if (j.RootElement.GetProperty("alert").ValueKind != JsonValueKind.Object) return (Outcome.Fail, "No alert was raised for the red flags.");
        }
        var p = await n.PostAsync("/api/orders/place", new { patientId = _patient.Id, setId = (string?)null, lines = new[] { new { kind = "Lab", code = "CRP", text = "C-reactive protein", detail = "Sepsis screen", priority = "Urgent" } } });
        if (p.Status != 200) return (Outcome.Fail, $"Order refused ({p.Status}): {p.Text}");
        using var o = JsonDocument.Parse(p.Text);
        var first = o.RootElement.EnumerateArray().First();
        var sentTo = first.GetProperty("sentTo").ValueKind == JsonValueKind.String ? first.GetProperty("sentTo").GetString() : null;
        return sentTo == "lis"
            ? (Outcome.Pass, $"Sepsis red flags raised an alert; CRP order {first.GetProperty("number").GetString()} went to the lab as {first.GetProperty("sentNumber").GetString()}.")
            : (Outcome.Warn, $"Alert raised; the CRP order stayed on the orders list ({first.GetProperty("sendNote")}) – is the LIS module licensed?");
    }
}
