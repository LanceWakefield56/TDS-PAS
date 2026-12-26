using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Billing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>ADR 0110: the shared accounting library plugged into BrightPAS – permissions, licence, screens, audit trail and database.</summary>
public class AccountingWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, role);
            }
        }
        var c = factory.NewClient();
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var done = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", done.GetProperty("next").GetString());
        return c;
    }

    private async Task LicenceAsync(params string[] modules)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<LicensingService>();
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        var text = LicenceCodec.Sign(new LicenceDocument
        {
            LicenceId = "BP-ACC-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = new DateOnly(2030, 1, 1),
            InstallationCode = svc.InstallationCode(await svc.StateAsync()),
            Modules = modules,
            GraceDays = 0,
        }, key);
        Assert.True((await svc.InstallAsync(text, "admin", null)).Ok);
    }

    private static HttpRequestMessage Page(string path)
    {
        var r = new HttpRequestMessage(HttpMethod.Get, path);
        r.Headers.Accept.ParseAdd("text/html,application/xhtml+xml");
        return r;
    }

    private static readonly object NewBooks = new { companyName = "Test Hospital", demo = false, gstRegistered = true, gstBasis = "Invoice", gstPeriodMonths = 2, yearEndMonth = 3 };

    [SqlServerFact]
    public async Task Accounting_works_inside_brightpas_with_its_permissions_licence_and_audit_trail()
    {
        await LicenceAsync("*");
        var finance = await SignInAsync("accfin", DefaultRoles.Finance);
        var nurse = await SignInAsync("accnurse", DefaultRoles.Nurse);
        using var anonymous = factory.NewClient();

        // The screens: signed-out people and people without the permission go to the start page, never to an empty error page.
        foreach (var c in new[] { anonymous, nurse })
        {
            var refused = await c.SendAsync(Page("/accounting/"));
            Assert.Equal(HttpStatusCode.Redirect, refused.StatusCode);
            Assert.Equal("/", refused.Headers.Location?.OriginalString);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/accounting/js/app.js")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/accounting/state")).StatusCode);

        var page = await finance.SendAsync(Page("/accounting/"));
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("name=\"api\" content=\"/api/accounting/\"", await page.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains("wasm-unsafe-eval", Assert.Single(page.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        Assert.DoesNotContain("wasm-unsafe-eval", Assert.Single((await finance.GetAsync("/health")).Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);

        // Changing anything needs the BrightPAS request header, which another website can't send.
        finance.DefaultRequestHeaders.Remove("X-BrightPAS-Request");
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/accounting/setup", NewBooks)).StatusCode);
        finance.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync("/api/accounting/setup", NewBooks)).StatusCode);
        var state = await (await finance.GetAsync("/api/accounting/state")).Json();
        Assert.Equal("accfin", state.GetProperty("user").GetString());
        Assert.True(state.GetProperty("canManage").GetBoolean());

        // An invoice, with its PDF made beside BrightPAS's own PDFs (both use the same PDF library and its shared font settings).
        var accounts = await (await finance.GetAsync("/api/accounting/accounts")).Json();
        var sales = accounts.EnumerateArray().First(a => a.GetProperty("code").GetString() == "200").GetProperty("id").GetInt32();
        var made = await finance.PostAsJsonAsync("/api/accounting/documents", new { type = "Invoice", contactName = "Acme", date = "2026-05-10", dueDate = "2026-05-30", approve = true, lines = new[] { new { description = "Room hire", quantity = 1, unitPrice = 100, accountId = sales, tax = "Gst" } } });
        Assert.Equal(HttpStatusCode.OK, made.StatusCode);
        var id = await made.Content.ReadFromJsonAsync<int>();
        // BrightPAS insists on a password for files by default, and the accounts follow.
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync($"/api/accounting/documents/{id}/pdf", new { })).StatusCode);
        var pdf = await finance.PostAsJsonAsync($"/api/accounting/documents/{id}/pdf", new { password = Pw });
        Assert.True(pdf.IsSuccessStatusCode, await pdf.Content.ReadAsStringAsync());
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(BrightPAS.Web.Pdf.PdfReports.PlainText("After"), 0, 4), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/accounting/contacts", new { name = "" })).StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var trail = await scope.ServiceProvider.GetRequiredService<PasDbContext>().AuditEvents.AsNoTracking().Where(a => a.EntityType == "Accounting").Select(a => new { a.UserId, a.Action, a.EntityId, a.Reason }).ToListAsync();
            Assert.Contains(trail, a => a is { UserId: "accfin", Action: "AccountingChanged", EntityId: "/api/accounting/documents" });
            Assert.Contains(trail, a => a is { Action: "AccountingExported", Reason: "File taken out with a password" });
            Assert.DoesNotContain(trail, a => a.EntityId == "/api/accounting/contacts"); // refused, so nothing to record
            Assert.Equal("accounting", scope.ServiceProvider.GetRequiredService<BrightPas.Accounting.BooksDb>().Model.GetDefaultSchema());
        }
        Assert.Contains((await (await finance.GetAsync("/api/accounting/audit")).Json()).EnumerateArray(), a => a.GetProperty("user").GetString() == "accfin");

        // Without the licence nothing opens: the API says why and the screens go back to the start page.
        await LicenceAsync("billing");
        var unlicensed = await finance.GetAsync("/api/accounting/state");
        Assert.Equal(HttpStatusCode.Forbidden, unlicensed.StatusCode);
        Assert.Equal("module_not_licensed", (await unlicensed.Json()).GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.Redirect, (await finance.SendAsync(Page("/accounting/"))).StatusCode);
    }

    /// <summary>One invoice as Estimates &amp; invoices keeps it: a 100.00 fee with GST.</summary>
    private static BillingDocument Invoice(string number, Payer payer, string? payerName, params Payment[] payments) => new()
    {
        Kind = DocumentKind.Invoice,
        Number = number,
        PatientId = Guid.NewGuid(),
        Payer = payer,
        PayerName = payerName,
        PayerReference = "POLICY-SECRET",
        Status = DocumentStatus.Issued,
        GstPercent = 15,
        CreatedAt = DateTimeOffset.UtcNow,
        CreatedBy = "t",
        Notes = "Notes about Jane Citizen",
        IssuedOn = new DateOnly(2026, 6, 10),
        DueOn = new DateOnly(2026, 6, 30),
        Lines = [new() { Sequence = 1, Code = "SCOPE", Description = "Gastroscopy for Jane Citizen", UnitPrice = 100 }],
        Payments = [.. payments],
    };
    private static Payment Paid(decimal amount, PaymentMethod method, string? reference = null) => new() { Amount = amount, Method = method, Reference = reference, PaidOn = new DateOnly(2026, 6, 12), RecordedAt = DateTimeOffset.UtcNow, RecordedBy = "t" };

    [SqlServerFact]
    public async Task Invoices_and_payments_post_by_themselves_without_patient_details_and_only_once()
    {
        await LicenceAsync("*"); var finance = await SignInAsync("accfeed", DefaultRoles.Finance); await finance.PostAsJsonAsync("/api/accounting/setup", NewBooks);
        BillingDocument patient = Invoice("INV-F1", Payer.SelfFunded, "Jane Citizen", Paid(60, PaymentMethod.Eftpos, "Card of Jane"), Paid(15, PaymentMethod.CreditNote, "CN000901 Jane was overcharged")), insurer = Invoice("INV-F2", Payer.Insurer, "Southern Cross", Paid(115, PaymentMethod.Insurer)), relative = Invoice("INV-F3", Payer.Other, "John Citizen"), gone = Invoice("INV-F4", Payer.SelfFunded, null), old = Invoice("INV-F5", Payer.SelfFunded, null);
        gone.Status = DocumentStatus.Void; old.IssuedOn = new DateOnly(2026, 5, 31);
        await using (var scope = factory.Services.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>(); db.Documents.AddRange(patient, insurer, relative, gone, old); await db.SaveChangesAsync(); }
        async Task WorkAsync() { await using var scope = factory.Services.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<BrightPas.Accounting.DailyWork>().RunAsync(default); }
        async Task<Dictionary<string, System.Text.Json.JsonElement>> BooksAsync() => (await (await finance.GetAsync("/api/accounting/documents?type=Invoice&show=all")).Json()).EnumerateArray().Where(d => d.GetProperty("number").GetString()!.StartsWith("INV-F", StringComparison.Ordinal) || d.GetProperty("number").GetString()!.StartsWith("CN", StringComparison.Ordinal)).ToDictionary(d => d.GetProperty("number").GetString()!);

        await WorkAsync(); Assert.Empty(await BooksAsync()); // off until someone turns it on
        var accounts = (await (await finance.GetAsync("/api/accounting/accounts")).Json()).EnumerateArray().ToDictionary(a => a.GetProperty("code").GetString()!, a => a.GetProperty("id").GetInt32());
        var on = await finance.PutAsJsonAsync("/api/accounting/posting", new { on = true, startDate = "2026-06-01", incomeAccountId = accounts["200"], bankAccountId = accounts["090"] }); Assert.True(on.IsSuccessStatusCode, await on.Content.ReadAsStringAsync());
        await WorkAsync(); await WorkAsync(); var books = await BooksAsync();
        var status = await (await finance.GetAsync("/api/accounting/posting")).Json(); Assert.True(status.GetProperty("problems").GetArrayLength() == 0, status.GetRawText());
        Assert.Equal(["CN000901", "INV-F1", "INV-F2", "INV-F3"], books.Keys.Order(StringComparer.Ordinal)); Assert.Equal((11500, 7500), (books["INV-F1"].GetProperty("total").GetInt32(), books["INV-F1"].GetProperty("paid").GetInt32())); Assert.Equal(11500, books["INV-F2"].GetProperty("paid").GetInt32());
        Assert.Equal(("BrightPAS patients", "Southern Cross", "BrightPAS other payers"), (books["INV-F1"].GetProperty("contact").GetString(), books["INV-F2"].GetProperty("contact").GetString(), books["INV-F3"].GetProperty("contact").GetString()));

        // Nothing about a person in any of it: the documents, their entries, the journal or the books' own log.
        var text = await (await finance.GetAsync("/api/accounting/contacts")).Content.ReadAsStringAsync() + await (await finance.GetAsync("/api/accounting/audit")).Content.ReadAsStringAsync();
        foreach (var d in books.Values) text += await (await finance.GetAsync($"/api/accounting/documents/{d.GetProperty("id").GetInt32()}")).Content.ReadAsStringAsync();
        await using (var scope = factory.Services.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<BrightPas.Accounting.BooksDb>(); foreach (var e in await db.Entries.AsNoTracking().Include(e => e.Lines).ToListAsync()) text += $"{e.Description} {e.Reference} {string.Join(' ', e.Lines.Select(l => l.Memo))}"; }
        Assert.Contains("SCOPE", text, StringComparison.Ordinal); foreach (var word in new[] { "Jane", "John", "Citizen", "Gastroscopy", "POLICY", "overcharged", patient.PatientId.ToString() }) Assert.DoesNotContain(word, text, StringComparison.OrdinalIgnoreCase);
    }

    [SqlServerFact]
    public async Task Approving_has_its_own_permission()
    {
        await LicenceAsync("*"); var admin = await SignInAsync("accadmin", DefaultRoles.SystemAdministrator); Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/accounting/approvals")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync("/api/accounting/documents/1/sign-off", new { })).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync("/api/accounting/orders/1/return", new { })).StatusCode);
    }
}
