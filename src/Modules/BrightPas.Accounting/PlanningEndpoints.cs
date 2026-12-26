using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>Body for adding or renaming a department.</summary>
public sealed record DepartmentInput(string? Name, bool Archived);
/// <summary>Why a bill or order is being sent back.</summary>
public sealed record ReasonInput(string? Reason);
/// <summary>The bill as the approver saw it, in cents, so a change made meanwhile is noticed.</summary>
public sealed record SignOffInput(long? Total);
/// <summary>The contacts to send to.</summary>
public sealed record ContactsInput(List<int>? ContactIds);
/// <summary>The month to depreciate up to, or the day an asset went.</summary>
public sealed record DateInput(DateOnly Date);

/// <summary>API addresses for approvals, departments, repeating documents, statements, payment runs, budgets, assets, purchase orders, automatic posting and protected downloads.</summary>
internal static class PlanningEndpoints
{
    /// <summary>What a protected or plain download is marked with, so the host's audit trail can say which it was.</summary>
    public const string DownloadItem = "BrightPas.Accounting.Download";

    /// <summary>Sends a file, with a password on it if one was given or the host insists.</summary>
    public static async Task<IResult> FileAsync(HttpContext http, AccountingOptions o, DownloadFile file, string? password)
    {
        var done = FileExport.Protect(file, password, await RulesAsync(http, o)); http.Items[DownloadItem] = ReferenceEquals(done, file) ? "without a password" : "with a password";
        return Results.File(done.Data, done.Type, done.Name);
    }

    public static async Task<ExportRules> RulesAsync(HttpContext http, AccountingOptions o) => o.ExportRules is { } ask ? await ask(http.RequestServices) : new(false, 10);

    /// <summary>Adds the addresses. The helpers put the permission beside each one, as in <see cref="Endpoints"/>.</summary>
    public static void Map(RouteGroupBuilder api, AccountingOptions o)
    {
        RouteHandlerBuilder Get(string p, Delegate h, Access a = Access.View) => Endpoints.Guard(api.MapGet(p, h), a, o);
        RouteHandlerBuilder Post(string p, Delegate h, Access a = Access.Edit) => Endpoints.Guard(api.MapPost(p, h), a, o);
        RouteHandlerBuilder Put(string p, Delegate h, Access a = Access.Edit) => Endpoints.Guard(api.MapPut(p, h), a, o);
        RouteHandlerBuilder Delete(string p, Delegate h, Access a = Access.Edit) => Endpoints.Guard(api.MapDelete(p, h), a, o);

        // ---- Approval by a second person
        Post("/documents/{id:int}/sign-off", (int id, SignOffInput i, Documents s) => s.SignOffAsync(id, i.Total), Access.Approve);
        Post("/documents/{id:int}/return", (int id, ReasonInput i, Documents s) => s.ReturnAsync(id, i.Reason), Access.Approve);
        Get("/approvals", async (BooksDb db) => new
        {
            bills = await db.Documents.AsNoTracking().Where(d => d.Status == DocStatus.Draft && d.SubmittedBy != null).OrderBy(d => d.SubmittedUtc).Select(d => new { d.Id, d.Number, Contact = d.Contact.Name, d.Date, d.DueDate, d.Total, d.SubmittedBy }).ToListAsync(),
            orders = await db.Orders.AsNoTracking().Where(x => x.Status == OrderStatus.Submitted).OrderBy(x => x.Id).Select(x => new { x.Id, x.Number, Contact = x.Contact.Name, x.Date, x.Total, x.SubmittedBy }).ToListAsync()
        });

        // ---- Departments
        async Task<int> SaveDepartment(int? id, DepartmentInput i, BooksContext ctx)
        {
            var name = Ledger.Trim(i.Name, 100) ?? throw new UserError("Enter a name."); if ((await ctx.Db.Departments.AsNoTracking().ToListAsync()).Any(d => d.Id != (id ?? 0) && d.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new UserError("There is already a department with that name.");
            var d = id is { } e ? await ctx.Db.Departments.FindAsync(e) ?? throw new UserError("That department no longer exists.") : new Department(); if (id is null) ctx.Db.Departments.Add(d); d.Name = name; d.Archived = i.Archived; ctx.Log("Department saved", name); await ctx.Db.SaveChangesAsync(); return d.Id;
        }
        Get("/departments", (BooksDb db) => db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync()); Post("/departments", (DepartmentInput i, BooksContext ctx) => SaveDepartment(null, i, ctx)); Put("/departments/{id:int}", (int id, DepartmentInput i, BooksContext ctx) => SaveDepartment(id, i, ctx));
        Get("/reports/departments", (Reports r, DateOnly from, DateOnly to) => r.ByDepartmentAsync(from, to));

        // ---- Repeating invoices and bills
        Get("/repeating", async (BooksDb db, DocType type) => (await db.Repeating.AsNoTracking().Include(r => r.Contact).Include(r => r.Lines).Where(r => r.Type == type).OrderBy(r => r.Paused).ThenBy(r => r.NextDate).ToListAsync()).Select(r => new { r.Id, Contact = r.Contact.Name, r.Reference, r.Frequency, r.NextDate, r.EndDate, r.Action, r.Paused, r.Problem, Amount = Money.Cents(r.Lines.Sum(l => l.Quantity * l.UnitPrice)), r.AmountsIncludeGst }));
        Get("/repeating/{id:int}", async (int id, BooksDb db) => await db.Repeating.AsNoTracking().Include(r => r.Lines).Include(r => r.Contact).FirstOrDefaultAsync(r => r.Id == id) is { } r ? Results.Ok(r) : Results.NotFound());
        Post("/repeating", (RepeatingInput i, Repeating s) => s.SaveAsync(null, i)); Put("/repeating/{id:int}", (int id, RepeatingInput i, Repeating s) => s.SaveAsync(id, i)); Delete("/repeating/{id:int}", (int id, Repeating s) => s.DeleteAsync(id));

        // ---- Statements and reminders
        Get("/contacts/{id:int}/statement", (int id, Statements s) => s.ReadAsync(id));
        Post("/contacts/{id:int}/statement/pdf", async (int id, ExportInput i, Statements s, HttpContext http) => { var (name, data) = await s.PdfAsync(id); return await FileAsync(http, o, new(name, "application/pdf", data), i.Password); }, Access.View);
        Get("/contacts/{id:int}/statement/email", (int id, Statements s) => s.DraftAsync(id), Access.Edit); Post("/contacts/{id:int}/statement/email", (int id, EmailInput i, Statements s) => s.SendAsync(id, i));
        Post("/statements/send", (ContactsInput i, Statements s) => s.SendAllAsync(i.ContactIds ?? []));
        Get("/overdue", async (Statements s) => new { contacts = await s.OverdueAsync(), settings = await s.SettingsAsync() }); Post("/overdue/send", (ContactsInput i, Statements s) => s.RemindAsync(i.ContactIds)); Put("/overdue/settings", (ReminderInput i, Statements s) => s.SaveSettingsAsync(i), Access.Manage);

        // ---- Paying many bills at once
        Get("/payment-runs/due", (PaymentRuns s) => s.DueAsync()); Get("/payment-runs", (PaymentRuns s) => s.ListAsync()); Post("/payment-runs", (PaymentRunInput i, PaymentRuns s) => s.CreateAsync(i));
        Post("/payment-runs/{id:int}/file", async (int id, ExportInput i, PaymentRuns s, HttpContext http) => { var (name, type, data) = await s.FileAsync(id); return await FileAsync(http, o, new(name, type, data), i.Password); });

        // ---- Budgets
        Get("/budgets", (DateOnly year, Budgets s) => s.ReadAsync(year)); Put("/budgets", (BudgetInput i, Budgets s) => s.SaveAsync(i)); Get("/budgets/last-year", (DateOnly year, decimal? percent, Budgets s) => s.FromLastYearAsync(year, percent ?? 0));
        Get("/reports/budget", (Budgets s, DateOnly from, DateOnly to) => s.ReportAsync(from, to));

        // ---- Assets
        Get("/assets", async (Assets s) => new { assets = await s.ListAsync(), checks = await s.CheckAsync(), latest = await s.LatestAsync() });
        Get("/assets/{id:int}/depreciation", (int id, BooksDb db) => db.Depreciation.AsNoTracking().Where(d => d.FixedAssetId == id).OrderByDescending(d => d.Month).Select(d => new { d.Month, d.Amount, d.JournalEntryId }).ToListAsync());
        Post("/assets", (AssetInput i, Assets s) => s.SaveAsync(null, i)); Put("/assets/{id:int}", (int id, AssetInput i, Assets s) => s.SaveAsync(id, i)); Delete("/assets/{id:int}", (int id, Assets s) => s.DeleteAsync(id));
        Post("/assets/depreciate", (DateInput i, Assets s) => s.DepreciateAsync(i.Date)); Post("/assets/undo-month", (Assets s) => s.UndoMonthAsync());
        Post("/assets/{id:int}/dispose", (int id, DateInput i, Assets s) => s.DisposeAsync(id, i.Date)); Post("/assets/{id:int}/undo-disposal", (int id, Assets s) => s.UndoDisposalAsync(id)); Post("/import/assets", (TextInput i, Assets s) => s.ImportAsync(i.Text));

        // ---- Purchase orders
        Get("/orders", (string? show, Purchasing s) => s.ListAsync(show)); Get("/orders/{id:int}", (int id, Purchasing s) => s.ReadAsync(id)); Post("/orders", (OrderInput i, Purchasing s) => s.SaveAsync(null, i)); Put("/orders/{id:int}", (int id, OrderInput i, Purchasing s) => s.SaveAsync(id, i));
        Post("/orders/{id:int}/approve", (int id, Purchasing s) => s.ApproveAsync(id)); Post("/orders/{id:int}/sign-off", (int id, SignOffInput i, Purchasing s) => s.SignOffAsync(id, i.Total), Access.Approve); Post("/orders/{id:int}/return", (int id, ReasonInput i, Purchasing s) => s.ReturnAsync(id, i.Reason), Access.Approve);
        Post("/orders/{id:int}/close", (int id, Purchasing s) => s.SetStatusAsync(id, OrderStatus.Closed)); Post("/orders/{id:int}/reopen", (int id, Purchasing s) => s.SetStatusAsync(id, OrderStatus.Approved)); Post("/orders/{id:int}/cancel", (int id, Purchasing s) => s.SetStatusAsync(id, OrderStatus.Cancelled)); Post("/orders/{id:int}/bill", (int id, OrderBillInput i, Purchasing s) => s.BillAsync(id, i));
        Post("/orders/{id:int}/pdf", async (int id, ExportInput i, Purchasing s, HttpContext http) => { var (name, data) = await s.PdfAsync(id); return await FileAsync(http, o, new(name, "application/pdf", data), i.Password); }, Access.View);
        Get("/orders/{id:int}/email", (int id, Purchasing s) => s.DraftAsync(id), Access.Edit); Post("/orders/{id:int}/email", (int id, EmailInput i, Purchasing s) => s.SendAsync(id, i));

        // ---- Posting from the host application
        Get("/feed", (HostFeeds s) => s.StatusAsync()); Put("/feed", (FeedInput i, HostFeeds s) => s.SaveAsync(i), Access.Manage); Post("/feed/run", (HostFeeds s, HttpContext http) => s.RunAsync(http.RequestAborted)); Post("/feed/{id:int}/again", (int id, HostFeeds s) => s.AgainAsync(id));

        // ---- Anything else on screen, saved as a protected CSV
        Post("/export", (ExportTextInput i, HttpContext http) => FileAsync(http, o, new(Mailer.FileName(Path.GetFileNameWithoutExtension(i.Name ?? "export"), ".csv"), "text/csv", Encoding.UTF8.GetBytes("\uFEFF" + i.Text)), i.Password), Access.View);
    }
}
