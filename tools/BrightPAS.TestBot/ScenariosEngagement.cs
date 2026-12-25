using Microsoft.Playwright;

namespace BrightPAS.TestBot;

/// <summary>Patient engagement (0.81.0): e-signature by secure link on a phone, a carer's limited portal link with web chat, medical certificates,
/// the contact centre (calls, chat, campaigns), record requests with a second-person check and a protected pack, and the ONC readiness page.</summary>
public sealed partial class Scenarios
{
    private const string EngageArea = "Patient engagement";

    private async Task EngagementStepsAsync()
    {
        await Step(EngageArea, "Staff screens: contact centre, e-signature, family access, certificates, record requests, ONC readiness", EngagementScreensAsync);
        await Step(EngageArea, "A patient signs a document from a secure link on a phone; the signed copy is filed", ESignByLinkAsync);
        await Step(EngageArea, "A carer opens the portal with only the areas allowed and chats with reception", ProxyChatAsync);
        await Step(EngageArea, "A doctor issues a medical certificate; it is in the patient's portal", MedCertPortalAsync);
        await Step(EngageArea, "Contact centre: a call is logged, a waiting chat answered and a campaign queued in the outbox", ContactCentreAsync);
        await Step(EngageArea, "Record request: the person who logged it can't release it; the privacy officer checks and downloads a protected pack", RecordRequestAsync);
    }

    private async Task<(Outcome, string)> EngagementScreensAsync()
    {
        var checks = new (string Who, string Path, string Text)[]
        {
            ("reception", "/contact", "Contact centre"), ("reception", "/esign", "E-signature"), ("reception", "/proxy", "Mere Ngata"),
            ("hreid", "/medcerts", "Medical certificates"), ("privacy", "/recordreq", "ACC"), ("admin", "/admin/onc", "(g)(10)"),
        };
        foreach (var (who, path, text) in checks)
        {
            var page = (await As(who)).Page;
            await page.GotoAsync(bot.O.Url + path);
            try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync(text, new() { Timeout = 15000 }); }
            catch (PlaywrightException) { return (Outcome.Fail, $"{path} as {who}: \"{text}\" not shown."); }
        }
        R.Gallery("/contact — contact centre", await (await As("reception")).ShotAsync("contact-centre", fullPage: true));
        return (Outcome.Pass, $"{checks.Length} screens open with their demo rows.");
    }

    private static async Task DrawAsync(IPage p)
    {
        var box = await p.Locator("canvas.signature-pad").BoundingBoxAsync();
        if (box is null) return;
        await p.Mouse.MoveAsync(box.X + 20, box.Y + box.Height / 2);
        await p.Mouse.DownAsync();
        for (var i = 1; i <= 12; i++) await p.Mouse.MoveAsync(box.X + 20 + i * 15, box.Y + box.Height / 2 + (i % 2 == 0 ? -20 : 20));
        await p.Mouse.UpAsync();
    }

    private async Task<(Outcome, string)> ESignByLinkAsync()
    {
        var rec = await As("reception");
        var waiting = (await rec.GetAsync("/api/esign/requests?open=true")).Json?.EnumerateArray().FirstOrDefault();
        if (waiting is not { ValueKind: System.Text.Json.JsonValueKind.Object } w) return (Outcome.Fail, "No waiting signing request in the demo.");
        var id = w.GetProperty("id").GetString();
        var detail = (await rec.GetAsync($"/api/esign/requests/{id}")).Json!.Value;
        var signer = detail.GetProperty("signers").EnumerateArray().FirstOrDefault(s => s.GetProperty("via").GetString() == "Portal" && s.GetProperty("signedAt").ValueKind == System.Text.Json.JsonValueKind.Null);
        if (signer.ValueKind == System.Text.Json.JsonValueKind.Undefined) return (Outcome.Fail, "No one waiting to sign by link.");
        var link = await rec.PostAsync($"/api/esign/signers/{signer.GetProperty("id").GetString()}/link", new { });
        if (link.Status != 200 || link.Json is not { } l) return (Outcome.Fail, $"No new link ({link.Status}): {link.Text}");
        var patient = (await rec.GetAsync($"/api/patients/{w.GetProperty("patientId").GetString()}")).Json!.Value;
        await using var phone = await bot.NewContextAsync("patient", new ViewportSize { Width = 390, Height = 844 }, mobile: true);
        var p = phone.Page;
        await p.GotoAsync(bot.O.Url + new Uri(l.GetProperty("url").GetString()!).PathAndQuery);
        await p.Locator("input[type=date]").FillAsync(Str(patient, "dateOfBirth")![..10]);
        await p.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();
        await p.GetByLabel("Your full name").FillAsync($"{Str(patient, "givenNames")} {Str(patient, "familyName")}");
        await DrawAsync(p);
        await p.GetByLabel("I have read the document and agree to sign it.").CheckAsync();
        R.Gallery("/s/:token — e-signature on a phone", await phone.ShotAsync("esign-phone", fullPage: true));
        await p.GetByRole(AriaRole.Button, new() { Name = "Sign", Exact = true }).ClickAsync();
        try { await Assertions.Expect(p.Locator("body")).ToContainTextAsync("Your signature has been recorded", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, $"Signing failed: {await p.Locator("body").InnerTextAsync()}"); }
        var after = (await rec.GetAsync($"/api/esign/requests/{id}")).Json!.Value;
        return Str(after, "status") == "Signed" && after.GetProperty("signedDocumentId").ValueKind == System.Text.Json.JsonValueKind.String
            ? (Outcome.Pass, $"{Str(after, "number")} signed on a phone; signed copy filed.")
            : (Outcome.Fail, $"Status {Str(after, "status")} after signing.");
    }

    private async Task<(Outcome, string)> ProxyChatAsync()
    {
        var rec = await As("reception");
        if (_patient is not { } tp) return (Outcome.Skip, "No test patient.");
        var grant = await rec.PostAsync("/api/proxy/grants", new { patientId = tp.Id, name = "Robot Carer", relationship = "Carer", authority = "PatientConsent", evidence = "Robot test form", scopes = new[] { "appointments", "messages" } });
        if (grant.Status != 200 || grant.Json is not { } g) return (Outcome.Fail, $"Access not given ({grant.Status}): {grant.Text}");
        await using var phone = await bot.NewContextAsync("patient", new ViewportSize { Width = 390, Height = 844 }, mobile: true);
        var p = phone.Page;
        await p.GotoAsync(bot.O.Url + new Uri(g.GetProperty("url").GetString()!).PathAndQuery);
        await p.Locator("input[type=date]").FillAsync(tp.Dob[..10]);
        await p.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();
        try { await Assertions.Expect(p.Locator("body")).ToContainTextAsync("family or carer link", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The carer's portal did not open."); }
        if (await p.GetByText("Your test results").CountAsync() > 0 || await p.GetByText("Ask us or request a change").CountAsync() > 0) return (Outcome.Fail, "The carer sees areas they were not given.");
        await p.GetByLabel("Topic").FillAsync("Robot carer question");
        await p.GetByLabel("Message").FillAsync("Can Dad bring his own walking frame on the day?");
        await p.GetByRole(AriaRole.Button, new() { Name = "Send", Exact = true }).ClickAsync();
        try { await Assertions.Expect(p.Locator(".chat-log")).ToContainTextAsync("walking frame", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The chat message was not sent."); }
        R.Gallery("/my/:token — carer's portal with chat", await phone.ShotAsync("proxy-portal", fullPage: true));
        var chats = (await rec.GetAsync("/api/contact/chats")).Json?.EnumerateArray().Any(c => Str(c, "topic") == "Robot carer question") == true;
        return chats ? (Outcome.Pass, "Carer saw appointments and chat only; reception sees the chat.") : (Outcome.Fail, "Reception does not see the carer's chat.");
    }

    private async Task<(Outcome, string)> MedCertPortalAsync()
    {
        var dr = await As("hreid");
        if (_patient is not { } tp) return (Outcome.Skip, "No test patient.");
        var today = DateTime.UtcNow.AddHours(13).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var made = await dr.PostAsync("/api/medcerts/certificates", new { patientId = tp.Id, kind = "UnfitForWork", from = today, to = today, reason = "Robot test", showReason = false, registration = "11DEM", shareToPortal = true });
        if (made.Status != 200) return (Outcome.Fail, $"Not issued ({made.Status}): {made.Text}");
        var staff = await WhoCanAsync($"/api/portal/patients/{tp.Id}/link");
        if (staff is null) return (Outcome.Skip, "No demo account manages portal links.");
        var link = await staff.PostAsync($"/api/portal/patients/{tp.Id}/link", new { sendSms = false, sendEmail = false });
        if (link.Status != 200 || link.Json is not { } l) return (Outcome.Fail, $"No portal link ({link.Status}).");
        await using var phone = await bot.NewContextAsync("patient", new ViewportSize { Width = 390, Height = 844 }, mobile: true);
        var p = phone.Page;
        await p.GotoAsync(bot.O.Url + l.GetProperty("path").GetString());
        await p.Locator("input[type=date]").FillAsync(tp.Dob[..10]);
        await p.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();
        try { await Assertions.Expect(p.Locator("body")).ToContainTextAsync("Medical certificates", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The certificate is not in the portal."); }
        return (Outcome.Pass, $"{made.Json?.GetProperty("number").GetString()} issued and shown in the patient's portal.");
    }

    private async Task<(Outcome, string)> ContactCentreAsync()
    {
        var rec = await As("reception");
        var call = await rec.PostAsync("/api/contact/calls", new { direction = "Inbound", callerName = "Robot caller", reason = "General", notes = "Robot test call", callBack = false, seconds = 60 });
        if (call.Status != 200) return (Outcome.Fail, $"Call not logged ({call.Status}): {call.Text}");
        var waiting = (await rec.GetAsync("/api/contact/chats")).Json?.EnumerateArray().FirstOrDefault(c => Str(c, "status") == "Waiting");
        if (waiting is not { ValueKind: System.Text.Json.JsonValueKind.Object } w) return (Outcome.Fail, "No waiting chat in the demo.");
        var reply = await rec.PostAsync($"/api/contact/chats/{Str(w, "id")}/reply", new { text = "Thanks – we are checking your invoice now." });
        if (reply.Status != 200) return (Outcome.Fail, $"Reply refused ({reply.Status}).");
        var admin = await As("admin");
        var draft = (await admin.GetAsync("/api/contact/campaigns")).Json?.EnumerateArray().FirstOrDefault(c => Str(c, "status") == "Draft");
        if (draft is not { ValueKind: System.Text.Json.JsonValueKind.Object } d) return (Outcome.Fail, "No draft campaign in the demo.");
        var sent = await admin.PostAsync($"/api/contact/campaigns/{Str(d, "id")}/send", new { });
        if (sent.Status != 200 || sent.Json is not { } s) return (Outcome.Fail, $"Campaign not sent ({sent.Status}): {sent.Text}");
        return (Outcome.Pass, $"Call logged, chat answered, campaign: {s.GetProperty("queued").GetInt32()} queued, {s.GetProperty("skipped").GetInt32()} skipped.");
    }

    private async Task<(Outcome, string)> RecordRequestAsync()
    {
        var rec = await As("reception");
        var privacy = await As("privacy");
        var req = (await privacy.GetAsync("/api/recordreq/requests")).Json?.EnumerateArray().FirstOrDefault(r => Str(r, "status") is "Checking" or "Received");
        if (req is not { ValueKind: System.Text.Json.JsonValueKind.Object } r) return (Outcome.Fail, "No record request waiting for its check.");
        var own = await rec.PostAsync($"/api/recordreq/requests/{Str(r, "id")}/decide", new { status = "Ready", feePaid = false });
        if (own.Status != 400) return (Outcome.Fail, $"The person who logged it could release it ({own.Status}).");
        var ok = await privacy.PostAsync($"/api/recordreq/requests/{Str(r, "id")}/decide", new { status = "Ready", feePaid = false });
        if (ok.Status != 200) return (Outcome.Fail, $"Privacy officer's check refused ({ok.Status}): {ok.Text}");
        var plain = await privacy.PostAsync($"/api/recordreq/requests/{Str(r, "id")}/pack", new { export = new { protect = false, format = "pdf" } });
        if (plain.Status != 400) return (Outcome.Fail, $"An unprotected pack was allowed ({plain.Status}).");
        var pack = await privacy.PostAsync($"/api/recordreq/requests/{Str(r, "id")}/pack", new { export = new { protect = true, password = "Robot-Release-Pass-2026", format = "pdf" } });
        if (pack.Status != 200) return (Outcome.Fail, $"Pack not made ({pack.Status}).");
        var page = privacy.Page;
        await page.GotoAsync($"{bot.O.Url}/recordreq");
        await page.GetByLabel("Show closed requests too").CheckAsync();
        try { await Assertions.Expect(page.Locator("main")).ToContainTextAsync("Released", new() { Timeout = 15000 }); }
        catch (PlaywrightException) { return (Outcome.Fail, "The released request is not on the list."); }
        return (Outcome.Pass, $"{Str(r, "number")}: refused for the person who logged it; checked by the privacy officer; protected pack released.");
    }
}
