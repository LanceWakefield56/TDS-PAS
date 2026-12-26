using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>Body for signing in and for making the first owner.</summary>
public sealed record SignInInput(string? UserName, string? Password, string? SetupCode);
/// <summary>Body for adding or changing a user of the standalone app.</summary>
public sealed record UserInput(string? UserName, string? Password, UserRole Role, bool Disabled);
/// <summary>Body for adding or changing an account. The opening balance (cents) is used only for a new bank account or its own address.</summary>
public sealed record AccountInput(string Code, string Name, AccountType Type, TaxCode DefaultTax, bool Archived, long OpeningBalance, DateOnly? OpeningDate, string? BankNumber = null);
/// <summary>Body for the settings page. GstRate is in hundredths of a percent and CashBuffer in cents.</summary>
public sealed record CompanyInput(string Name, string? Address, string? TaxNumber, string? PaymentDetails, string Currency, string Culture, string TimeZone, bool GstRegistered, int GstRate, GstBasis GstBasis, int GstPeriodMonths, int GstPeriodEndMonth, int YearEndMonth, DateOnly? LockDate, long CashBuffer, int NextInvoiceNumber, bool BillApproval = false, long BillApprovalOver = 0);
/// <summary>A bank statement file as text. Preview only reads it; Map says which column is which when the app could not tell.</summary>
public sealed record StatementInput(string Text, ColumnMap? Map, bool Preview);
/// <summary>Plain text sent up: a CSV file to import, or the words read from a receipt. Approve applies to imported invoices and bills.</summary>
public sealed record TextInput(string Text, bool Approve);
/// <summary>What a bank line is matched to. Kind is document, entry or transfer.</summary>
public sealed record MatchInput(string Kind, int Id);
/// <summary>A bank rule: which words, and the account and GST to use.</summary>
public sealed record RuleInput(string Contains, int AccountId, TaxCode Tax);
/// <summary>Body for adding or renaming a what-if.</summary>
public sealed record ScenarioInput(string Name, string? Notes);

/// <summary>Every API address, with who may use it. No accounting rules here: they are in the services.</summary>
internal static class Endpoints
{
    private const long MaxReceiptBytes = 15 * 1024 * 1024;

    /// <summary>Puts the permission on one address.</summary>
    internal static RouteHandlerBuilder Guard(RouteHandlerBuilder b, Access a, AccountingOptions o) => o.SignIn == SignInMode.ThisComputer ? b
        : a == Access.Open && o.SignIn == SignInMode.Accounts ? b.AllowAnonymous()
        : b.RequireAuthorization(a switch { Access.Manage => o.ManagePolicy!, Access.Edit => o.EditPolicy!, Access.Approve => o.ApprovePolicy!, _ => o.ViewPolicy! });

    /// <summary>Adds every API address. <paramref name="api"/> is the group they sit under; who may use each one is given beside it.</summary>
    public static void Map(RouteGroupBuilder api, AccountingOptions o)
    {
        RouteHandlerBuilder Get(string p, Delegate h, Access a = Access.View) => Guard(api.MapGet(p, h), a, o);
        RouteHandlerBuilder Post(string p, Delegate h, Access a = Access.Edit) => Guard(api.MapPost(p, h), a, o);
        RouteHandlerBuilder Put(string p, Delegate h, Access a = Access.Edit) => Guard(api.MapPut(p, h), a, o);
        RouteHandlerBuilder Delete(string p, Delegate h, Access a = Access.Edit) => Guard(api.MapDelete(p, h), a, o);
        PlanningEndpoints.Map(api, o);

        // ---- Start-up, sign-in and users
        Get("/state", async (HttpContext http, BooksDb db, Users users, IAuthorizationService auth, BooksContext ctx, HostFeeds feeds) =>
        {
            var name = http.User.Identity is { IsAuthenticated: true } i ? i.Name : null; var needsOwner = o.SignIn == SignInMode.Accounts && !await users.AnyAsync(); var needsSignIn = o.SignIn == SignInMode.Accounts && name is null;
            async Task<bool> Can(string? policy) => o.SignIn == SignInMode.ThisComputer || policy is not null && !needsSignIn && (await auth.AuthorizeAsync(http.User, null, policy)).Succeeded;
            var company = needsSignIn ? null : await db.Companies.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync();
            return new { mode = o.SignIn.ToString(), needsOwner, needsSetupCode = needsOwner && !AccountingHosting.OnServer(http), needsSignIn, needsSetup = !needsSignIn && company is null, user = name, canEdit = await Can(o.EditPolicy), canManage = await Can(o.ManagePolicy), canApprove = await Can(o.ApprovePolicy), exports = await PlanningEndpoints.RulesAsync(http, o), departments = needsSignIn ? [] : await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), feed = feeds.HostName, company, today = company is null ? (DateOnly?)null : await ctx.TodayAsync(), hostUrl = o.HostUrl, hostName = o.HostName, database = o.Database.ToString() };
        }, Access.Open);

        if (o.SignIn == SignInMode.Accounts)
        {
            Post("/first-owner", async (HttpContext http, SignInInput i, Users users) =>
            {
                var code = !string.IsNullOrEmpty(o.SetupCode) && CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(i.SetupCode ?? "")), SHA256.HashData(Encoding.UTF8.GetBytes(o.SetupCode)));
                if (!AccountingHosting.OnServer(http) && !code) throw new UserError("That set-up code isn't right. It was shown when the app was installed.");
                await users.CreateAsync(i.UserName, i.Password, UserRole.Owner, true);
                await http.SignInAsync(Users.Scheme, await users.SignInAsync(i.UserName, i.Password)); return Results.Ok();
            }, Access.Open);
            Post("/sign-in", async (HttpContext http, SignInInput i, Users users) => { await http.SignInAsync(Users.Scheme, await users.SignInAsync(i.UserName, i.Password)); return Results.Ok(); }, Access.Open);
            Post("/sign-out", async (HttpContext http) => { await http.SignOutAsync(Users.Scheme); return Results.Ok(); }, Access.Open);
            Get("/users", (Users u) => u.ListAsync(), Access.Manage);
            Post("/users", (UserInput i, Users u) => u.CreateAsync(i.UserName, i.Password, i.Role), Access.Manage);
            Put("/users/{id:int}", (int id, UserInput i, Users u) => u.UpdateAsync(id, i.Role, i.Disabled, i.Password), Access.Manage);
        }
        Post("/setup", (SetupInput i, Setup s) => s.RunAsync(i), Access.Manage);
        Delete("/demo", (Setup s) => s.RemoveDemoAsync(), Access.Manage);

        // ---- Settings
        Put("/company", async (CompanyInput i, BooksContext ctx) => await ctx.AtomicAsync(async () =>
        {
            var c = await ctx.CompanyAsync();
            if (string.IsNullOrWhiteSpace(i.Name)) throw new UserError("Enter your business name.");
            if (i.GstRate is < 0 or > 5000) throw new UserError("Check the GST rate.");
            if (i.GstPeriodMonths is not (1 or 2 or 6) || i.GstPeriodEndMonth is < 1 or > 12 || i.YearEndMonth is < 1 or > 12) throw new UserError("Check the GST period and year end.");
            if (i.Currency.Length != 3 || !i.Currency.All(char.IsAsciiLetterUpper)) throw new UserError("Use a three-letter currency code, such as NZD.");
            if (!TimeZoneInfo.TryFindSystemTimeZoneById(i.TimeZone, out _)) throw new UserError("Time zone not recognised. Use a name such as Pacific/Auckland.");
            if (i.BillApproval && o.SignIn == SignInMode.ThisComputer) throw new UserError("Approval by a second person needs people who sign in, and these books are for one person on this computer.");
            if (i.BillApproval != c.BillApproval || i.BillApprovalOver != c.BillApprovalOver) ctx.Log("Bill approval changed", i.BillApproval ? $"Second person over {i.BillApprovalOver / 100m:0.00}" : "Off");
            c.BillApproval = i.BillApproval; c.BillApprovalOver = Math.Max(0, i.BillApprovalOver);
            if (i.LockDate != c.LockDate) ctx.Log("Lock date changed", $"{c.LockDate:yyyy-MM-dd} to {i.LockDate:yyyy-MM-dd}");
            c.Name = Ledger.Trim(i.Name, 200)!; c.Address = Ledger.Trim(i.Address, 500); c.TaxNumber = Ledger.Trim(i.TaxNumber, 50); c.PaymentDetails = Ledger.Trim(i.PaymentDetails, 500); c.Currency = i.Currency; c.Culture = Ledger.Trim(i.Culture, 20) ?? "en-NZ"; c.TimeZone = i.TimeZone;
            c.GstRegistered = i.GstRegistered; c.GstRate = i.GstRate; c.GstBasis = i.GstBasis; c.GstPeriodMonths = i.GstPeriodMonths; c.GstPeriodEndMonth = i.GstPeriodEndMonth; c.YearEndMonth = i.YearEndMonth; c.LockDate = i.LockDate; c.CashBuffer = Math.Max(0, i.CashBuffer); c.NextInvoiceNumber = Math.Max(1, i.NextInvoiceNumber);
            ctx.Log("Settings changed", ""); await ctx.Db.SaveChangesAsync();
        }), Access.Manage);
        Get("/audit", (BooksDb db) => db.Audit.AsNoTracking().OrderByDescending(a => a.Id).Take(300).ToListAsync(), Access.Manage);
        Post("/backup", async (ExportInput i, BooksDb db, BooksContext ctx, HttpContext http) =>
        {
            if (o.Database != DatabaseKind.Sqlite) throw new UserError("These books are in SQL Server, so back them up with your SQL Server backups.");
            var file = Path.Combine(Path.GetTempPath(), $"bpa-{Guid.NewGuid():N}.db");
            await db.Database.ExecuteSqlAsync($"VACUUM INTO {file}");
            try { return await PlanningEndpoints.FileAsync(http, o, new($"BrightPas Accounting {await ctx.TodayAsync():yyyy-MM-dd}.db", "application/octet-stream", await File.ReadAllBytesAsync(file)), i.Password); }
            finally { File.Delete(file); }
        }, Access.Manage);

        // ---- Accounts and contacts
        Get("/accounts", async (BooksDb db) =>
        {
            var sums = await db.Lines.Where(l => !l.Entry.Voided).GroupBy(l => l.AccountId).Select(g => new { g.Key, Sum = g.Sum(l => l.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum);
            var waiting = await db.BankLines.Where(l => l.Status == BankLineStatus.New).GroupBy(l => l.BankAccountId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
            return (await db.Accounts.AsNoTracking().OrderBy(a => a.Code).ToListAsync()).Select(a => new { a.Id, a.Code, a.Name, a.Type, a.DefaultTax, a.SystemKey, a.Archived, BankNumber = a.BankNumber == null ? null : BankNumbers.Show(a.BankNumber), Balance = sums.GetValueOrDefault(a.Id), Waiting = waiting.GetValueOrDefault(a.Id) });
        });
        async Task<int> SaveAccount(int? id, AccountInput i, BooksContext ctx, Setup setup) => await ctx.AtomicAsync(async () =>
        {
            var db = ctx.Db; var code = Ledger.Trim(i.Code, 20) ?? throw new UserError("Enter a code."); var name = Ledger.Trim(i.Name, 200) ?? throw new UserError("Enter a name.");
            if (await db.Accounts.AnyAsync(a => a.Code == code && a.Id != (id ?? 0))) throw new UserError($"Code {code} is already used.");
            Account a;
            if (id is { } existing)
            {
                a = await db.Accounts.FindAsync(existing) ?? throw new UserError("That account no longer exists.");
                if (a.Type != i.Type && (a.SystemKey is not null || await db.Lines.AnyAsync(l => l.AccountId == a.Id))) throw new UserError("The type can't change once an account has been used.");
                if (i.Archived && a.SystemKey is not null) throw new UserError("The app needs this account.");
            }
            else db.Accounts.Add(a = new());
            a.Code = code; a.Name = name; a.Type = i.Type; a.DefaultTax = i.DefaultTax; a.Archived = i.Archived; a.BankNumber = i.Type != AccountType.Bank || string.IsNullOrWhiteSpace(i.BankNumber) ? null : BankNumbers.Read(i.BankNumber); await db.SaveChangesAsync();
            if (id is null && i.Type == AccountType.Bank && i.OpeningBalance != 0) await setup.OpeningBalanceAsync(a.Id, i.OpeningDate ?? await ctx.TodayAsync(), i.OpeningBalance);
            return a.Id;
        });
        Post("/accounts", (AccountInput i, BooksContext ctx, Setup s) => SaveAccount(null, i, ctx, s)); Put("/accounts/{id:int}", (int id, AccountInput i, BooksContext ctx, Setup s) => SaveAccount(id, i, ctx, s));
        Post("/accounts/{id:int}/opening", (int id, AccountInput i, Setup s, BooksContext ctx) => ctx.AtomicAsync(async () => await s.OpeningBalanceAsync(id, i.OpeningDate ?? await ctx.TodayAsync(), i.OpeningBalance)));

        Get("/contacts", async (BooksDb db) => await db.Contacts.AsNoTracking().OrderBy(c => c.Name).Select(c => new
        {
            c.Id,
            c.Name,
            c.Email,
            c.Phone,
            c.Address,
            c.TaxNumber,
            c.Archived,
            c.BankNumber,
            c.NoReminders,
            OwesYou = db.Documents.Where(d => d.ContactId == c.Id && (d.Type == DocType.Invoice || d.Type == DocType.CreditNote) && d.Status == DocStatus.Approved).Sum(d => (long?)(d.Type == DocType.Invoice ? d.Total - d.Paid : d.Paid - d.Total)) ?? 0,
            YouOwe = db.Documents.Where(d => d.ContactId == c.Id && (d.Type == DocType.Bill || d.Type == DocType.SupplierCredit) && d.Status == DocStatus.Approved).Sum(d => (long?)(d.Type == DocType.Bill ? d.Total - d.Paid : d.Paid - d.Total)) ?? 0
        }).ToListAsync());
        Post("/contacts", (ContactInput i, Contacts c) => c.SaveAsync(null, i)); Put("/contacts/{id:int}", (int id, ContactInput i, Contacts c) => c.SaveAsync(id, i));

        // ---- Invoices and bills
        // Lists an invoice or bill side with its credits; "credits" shows only those.
        Get("/documents", async (BooksDb db, DocType type, string? show, int? contact) =>
        {
            var credit = type.Opposite();
            var q = db.Documents.AsNoTracking().Where(d => (d.Type == type || d.Type == credit) && (contact == null || d.ContactId == contact));
            q = show switch { "draft" => q.Where(d => d.Status == DocStatus.Draft), "open" => q.Where(d => d.Status == DocStatus.Approved && d.Paid < d.Total), "paid" => q.Where(d => d.Status == DocStatus.Approved && d.Paid >= d.Total), "void" => q.Where(d => d.Status == DocStatus.Void), "credits" => q.Where(d => d.Type == credit), "waiting" => q.Where(d => d.Status == DocStatus.Draft && d.SubmittedBy != null), _ => q };
            return await q.OrderByDescending(d => d.Date).ThenByDescending(d => d.Id).Take(500).Select(d => new { d.Id, d.Type, d.Number, Contact = d.Contact.Name, d.Date, d.DueDate, d.Status, d.Total, d.Paid, d.SubmittedBy }).ToListAsync();
        });
        Get("/documents/{id:int}", async (int id, BooksDb db) => await db.Documents.AsNoTracking().Where(d => d.Id == id).Select(d => new
        {
            d.Id,
            d.Type,
            d.Number,
            d.ContactId,
            Contact = d.Contact.Name,
            ContactAddress = d.Contact.Address,
            ContactEmail = d.Contact.Email,
            d.Date,
            d.DueDate,
            d.Status,
            d.Reference,
            d.Notes,
            d.AmountsIncludeGst,
            d.Total,
            d.Gst,
            d.Paid,
            d.EmailedUtc,
            d.EmailedTo,
            d.CreditForId,
            d.SubmittedBy,
            d.ReturnReason,
            d.PurchaseOrderId,
            Order = db.Orders.Where(x => x.Id == d.PurchaseOrderId).Select(x => x.Number).FirstOrDefault(),
            CreditFor = db.Documents.Where(x => x.Id == d.CreditForId).Select(x => x.Number).FirstOrDefault(),
            Lines = d.Lines.OrderBy(l => l.Id).Select(l => new { l.Description, l.Quantity, l.UnitPrice, l.AccountId, l.Tax, l.Net, l.Gst, l.DepartmentId, l.OrderLineId }).ToList(),
            Payments = d.Payments.OrderBy(p => p.Date).Select(p => new { p.Date, p.Amount, p.JournalEntryId, OtherId = db.Payments.Where(x => x.JournalEntryId == p.JournalEntryId && x.Id != p.Id && db.Entries.Any(e => e.Id == x.JournalEntryId && e.Source == EntrySource.Credit)).Select(x => (int?)x.DocumentId).FirstOrDefault(), OtherNumber = db.Payments.Where(o => o.JournalEntryId == p.JournalEntryId && o.Id != p.Id && db.Entries.Any(e => e.Id == o.JournalEntryId && e.Source == EntrySource.Credit)).Select(o => o.Document.Number).FirstOrDefault() }).ToList(),
            Receipts = db.Receipts.Where(r => r.DocumentId == d.Id).Select(r => new { r.Id, r.FileName, r.ContentType }).ToList()
        }).FirstOrDefaultAsync() is { } d ? Results.Ok(d) : Results.NotFound());
        Post("/documents", (DocumentInput i, Documents s) => s.SaveAsync(null, i)); Put("/documents/{id:int}", (int id, DocumentInput i, Documents s) => s.SaveAsync(id, i));
        Post("/documents/{id:int}/approve", (int id, Documents s) => s.ApproveAsync(id)); Post("/documents/{id:int}/void", (int id, Documents s) => s.VoidAsync(id)); Post("/documents/{id:int}/pay", (int id, PaymentInput i, Documents s) => s.PayAsync(id, i));

        // What this could be set against: unused credits for an invoice or bill, open invoices or bills for a credit.
        Get("/documents/{id:int}/opposite", async (int id, BooksDb db) =>
        {
            var d = await db.Documents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That document no longer exists."); var other = d.Type.Opposite();
            return await db.Documents.AsNoTracking().Where(x => x.Type == other && x.ContactId == d.ContactId && x.Status == DocStatus.Approved && x.Paid < x.Total).OrderBy(x => x.DueDate).Select(x => new { x.Id, x.Number, x.Date, Left = x.Total - x.Paid }).ToListAsync();
        });
        Post("/documents/{id:int}/apply", (int id, ApplyInput i, Documents s) => s.ApplyAsync(id, i));
        Post("/documents/{id:int}/pdf", async (int id, ExportInput i, Mailer m, HttpContext http) => { var (name, data) = await m.PdfAsync(id); return await PlanningEndpoints.FileAsync(http, o, new(name, "application/pdf", data), i.Password); }, Access.View);
        Get("/documents/{id:int}/email", (int id, Mailer m) => m.DraftAsync(id), Access.Edit); Post("/documents/{id:int}/email", (int id, EmailInput i, Mailer m) => m.SendAsync(id, i));
        Post("/documents/{id:int}/email-file", async (int id, EmailInput i, Mailer m, HttpContext http) => { var (name, data) = await m.FileAsync(id, i); return await PlanningEndpoints.FileAsync(http, o, new(name, "message/rfc822", data), i.Password); });
        Get("/mail", (Mailer m) => m.SettingsAsync(), Access.Manage); Put("/mail", (MailInput i, Mailer m) => m.SaveAsync(i), Access.Manage); Delete("/mail", (Mailer m) => m.RemoveAsync(), Access.Manage); Post("/mail/test", (Mailer m) => m.TestAsync(), Access.Manage);

        // ---- Journals, spending and transfers
        Get("/entries/{id:int}", async (int id, BooksDb db) => await db.Entries.AsNoTracking().Where(e => e.Id == id).Select(e => new
        { e.Id, e.Date, e.Description, e.Reference, e.Source, e.Voided, e.CreatedBy, e.CreatedUtc, DocumentId = db.Documents.Where(d => d.JournalEntryId == e.Id).Select(d => (int?)d.Id).FirstOrDefault(), Lines = e.Lines.OrderBy(l => l.Id).Select(l => new { l.AccountId, Account = l.Account.Code + " " + l.Account.Name, l.Amount, l.Memo, l.Tax, Department = db.Departments.Where(x => x.Id == l.DepartmentId).Select(x => x.Name).FirstOrDefault() }).ToList(), Receipts = db.Receipts.Where(r => r.JournalEntryId == e.Id).Select(r => new { r.Id, r.FileName, r.ContentType }).ToList() }).FirstOrDefaultAsync() is { } e ? Results.Ok(e) : Results.NotFound());
        Post("/journals", (JournalInput i, Ledger l) => l.JournalAsync(i)); Post("/money", (MoneyInput i, Ledger l) => l.MoneyAsync(i)); Post("/transfers", (TransferInput i, Ledger l) => l.TransferAsync(i)); Post("/entries/{id:int}/void", (int id, Ledger l) => l.VoidAsync(id));

        // ---- Bank
        Get("/bank/{id:int}/lines", (int id, BankLineStatus status, Banking b) => b.LinesAsync(id, status));
        Post("/bank/{id:int}/import", async (int id, StatementInput i, Banking b) =>
        {
            var f = StatementParser.Parse(i.Text ?? "", i.Map);
            if (!i.Preview) return Results.Ok(await b.ImportAsync(id, f));
            return Results.Ok(new { f.Format, f.Columns, f.Sample, f.Map, Count = f.Lines.Count, First = f.Lines.Take(8), From = f.Lines.Count > 0 ? f.Lines.Min(l => l.Date) : (DateOnly?)null, To = f.Lines.Count > 0 ? f.Lines.Max(l => l.Date) : (DateOnly?)null, In = f.Lines.Where(l => l.Amount > 0).Sum(l => l.Amount), Out = f.Lines.Where(l => l.Amount < 0).Sum(l => l.Amount), Problems = f.Problems.Take(20) });
        });
        Post("/bank/lines/{id:int}/code", (int id, CodeInput i, Banking b) => b.CodeAsync(id, i));
        Post("/bank/lines/{id:int}/match", (int id, MatchInput i, Banking b) => i.Kind switch { "document" => b.MatchDocumentAsync(id, i.Id), "entry" => b.MatchEntryAsync(id, i.Id), "transfer" => b.TransferAsync(id, i.Id), _ => throw new UserError("Choose what to match.") });
        Post("/bank/lines/{id:int}/ignore", (int id, Banking b) => b.IgnoreAsync(id)); Post("/bank/lines/{id:int}/undo", (int id, Banking b) => b.UndoAsync(id));
        Post("/bank/{id:int}/accept", async (int id, Banking b) => { var (done, left) = await b.AcceptAllAsync(id); return new { done, left }; });
        Get("/rules", async (BooksDb db) => await db.BankRules.AsNoTracking().OrderBy(r => r.Contains).ToListAsync());
        Delete("/rules/{id:int}", async (int id, BooksDb db) => { await db.BankRules.Where(r => r.Id == id).ExecuteDeleteAsync(); });

        // ---- Other imports
        Post("/import/{what}", (string what, TextInput i, DataImport d) => what switch
        {
            "contacts" => d.ContactsAsync(i.Text),
            "accounts" => d.AccountsAsync(i.Text),
            "invoices" => d.DocumentsAsync(DocType.Invoice, i.Text, i.Approve),
            "bills" => d.DocumentsAsync(DocType.Bill, i.Text, i.Approve),
            _ => throw new UserError("Choose what to import.")
        });

        // ---- Receipts
        Get("/receipts", async (BooksDb db, BooksContext ctx) =>
        {
            var list = await db.Receipts.AsNoTracking().Where(r => r.Status == ReceiptStatus.Inbox).OrderBy(r => r.Id).Take(200).Select(r => new { r.Id, r.FileName, r.ContentType, r.UploadedUtc, r.OcrText }).ToListAsync();
            var parse = await ParserAsync(ctx); return list.Select(r => new { r.Id, r.FileName, r.ContentType, r.UploadedUtc, Read = r.OcrText != null, Fields = r.OcrText is null ? null : parse(r.OcrText) });
        });
        Post("/receipts", async (HttpContext http, string name, BooksDb db, BooksContext ctx) =>
        {
            if (http.Request.ContentLength > MaxReceiptBytes) throw new UserError("That file is over 15 MB.");
            using var ms = new MemoryStream(); var buffer = new byte[81920]; int n;
            while ((n = await http.Request.Body.ReadAsync(buffer)) > 0) { ms.Write(buffer, 0, n); if (ms.Length > MaxReceiptBytes) throw new UserError("That file is over 15 MB."); }
            var data = ms.ToArray();
            var type = data switch { [0xFF, 0xD8, 0xFF, ..] => "image/jpeg", [0x89, 0x50, 0x4E, 0x47, ..] => "image/png", [0x25, 0x50, 0x44, 0x46, ..] => "application/pdf", [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp", _ => throw new UserError("Use a JPG, PNG, WebP or PDF file.") };
            var r = new Receipt { FileName = Ledger.Trim(Path.GetFileName(name), 200) ?? "receipt", ContentType = type, UploadedUtc = ctx.UtcNow, File = new() { Data = data } }; db.Receipts.Add(r); await db.SaveChangesAsync(); return r.Id;
        });
        Post("/receipts/{id:int}/text", async (int id, TextInput i, BooksDb db, BooksContext ctx) =>
        {
            var r = await db.Receipts.FindAsync(id) ?? throw new UserError("That receipt no longer exists."); r.OcrText = i.Text?.Length > 100_000 ? i.Text[..100_000] : i.Text ?? ""; await db.SaveChangesAsync(); return (await ParserAsync(ctx))(r.OcrText);
        });
        Get("/receipts/{id:int}/file", async (int id, BooksDb db) =>
        {
            var type = await db.Receipts.Where(r => r.Id == id).Select(r => r.ContentType).FirstOrDefaultAsync(); var data = await db.ReceiptFiles.Where(f => f.ReceiptId == id).Select(f => f.Data).FirstOrDefaultAsync();
            return data is null ? Results.NotFound() : Results.File(data, type);
        });
        Delete("/receipts/{id:int}", async (int id, BooksDb db) =>
        {
            var r = await db.Receipts.FindAsync(id); if (r is null) return; if (r.Status == ReceiptStatus.Filed) throw new UserError("That receipt is filed with a transaction, so it is kept."); db.Receipts.Remove(r); await db.SaveChangesAsync();
        });

        // ---- Reports
        Get("/reports/profit", async (Reports r, DateOnly from, DateOnly to, string? compare) =>
        {
            if (from > to) throw new UserError("The start date is after the end date.");
            if (compare == "months")
            {
                var list = new List<(DateOnly, DateOnly, string)>();
                for (var m = new DateOnly(from.Year, from.Month, 1); m <= to && list.Count < 25; m = m.AddMonths(1)) { var a = m < from ? from : m; var b = m.AddMonths(1).AddDays(-1); list.Add((a, b > to ? to : b, m.ToString("MMM yy"))); }
                return await r.ProfitAndLossAsync([.. list, (from, to, "Total")]);
            }
            var periods = new List<(DateOnly, DateOnly, string)> { (from, to, $"{from:d MMM yy} to {to:d MMM yy}") };
            if (compare == "year") periods.Insert(0, (from.AddYears(-1), to.AddYears(-1), "Year before"));
            return await r.ProfitAndLossAsync(periods);
        });
        Get("/reports/balance", (Reports r, DateOnly at) => r.BalanceSheetAsync(at)); Get("/reports/trial", (Reports r, DateOnly at) => r.TrialBalanceAsync(at));
        Get("/reports/account/{id:int}", async (int id, Reports r, DateOnly from, DateOnly to) => { var (account, opening, rows, closing) = await r.AccountAsync(id, from, to); return new { account, opening, rows, closing }; });
        Get("/reports/aged", (Reports r, DocType type, DateOnly at) => r.AgedAsync(type, at));
        Get("/reports/gst", async (Gst g, BooksContext ctx, DateOnly? on, long? debit, long? credit) => await g.ReturnAsync(on ?? await ctx.TodayAsync(), debit ?? 0, credit ?? 0));
        Post("/reports/journal.csv", async (ExportInput i, BooksDb db, HttpContext http, DateOnly from, DateOnly to) =>
        {
            var rows = await db.Lines.AsNoTracking().Where(l => l.Entry.Date >= from && l.Entry.Date <= to).OrderBy(l => l.Entry.Date).ThenBy(l => l.JournalEntryId).ThenBy(l => l.Id).Select(l => new { l.JournalEntryId, l.Entry.Date, l.Entry.Source, l.Entry.Description, l.Entry.Reference, l.Account.Code, l.Account.Name, l.Memo, l.Amount, l.Tax, l.Entry.Voided, Department = db.Departments.Where(d => d.Id == l.DepartmentId).Select(d => d.Name).FirstOrDefault() }).ToListAsync();
            var csv = Csv.Write([["Entry", "Date", "Source", "Description", "Reference", "Account code", "Account", "Memo", "Debit", "Credit", "Tax", "Voided", "Department"], .. rows.Select(r => (IEnumerable<object?>)[r.JournalEntryId, r.Date, r.Source.ToString(), r.Description, r.Reference, r.Code, r.Name, r.Memo, r.Amount > 0 ? r.Amount / 100m : null, r.Amount < 0 ? -r.Amount / 100m : null, r.Tax.ToString(), r.Voided ? "Yes" : "", r.Department])]);
            return await PlanningEndpoints.FileAsync(http, o, new($"journal-{from:yyyyMMdd}-{to:yyyyMMdd}.csv", "text/csv", Encoding.UTF8.GetBytes(csv)), i.Password);
        }, Access.View);

        // ---- Forecast and what-ifs
        Get("/forecast", (Forecasting f, int? months, int? scenario) => f.RunAsync(months ?? 6, scenario));
        Get("/forecast/recurring", (Forecasting f) => f.RecurringAsync());
        Get("/forecast/items", (BooksDb db, int? scenario) => db.ForecastItems.AsNoTracking().Where(i => i.ScenarioId == scenario).OrderBy(i => i.StartDate).ToListAsync());
        Post("/forecast/items", (ForecastItem i, Forecasting f) => f.SaveItemAsync(null, i)); Put("/forecast/items/{id:int}", (int id, ForecastItem i, Forecasting f) => f.SaveItemAsync(id, i)); Delete("/forecast/items/{id:int}", async (int id, BooksDb db) => { await db.ForecastItems.Where(i => i.Id == id).ExecuteDeleteAsync(); });
        Get("/scenarios", async (BooksDb db) => await db.Scenarios.AsNoTracking().OrderBy(s => s.Name).Select(s => new { s.Id, s.Name, s.Notes, Items = s.Items.Count }).ToListAsync());
        async Task<int> SaveScenario(int? id, ScenarioInput i, BooksDb db) { var s = id is { } e ? await db.Scenarios.FindAsync(e) ?? throw new UserError("That what-if no longer exists.") : new Scenario(); s.Name = Ledger.Trim(i.Name, 200) ?? throw new UserError("Give the what-if a name."); s.Notes = Ledger.Trim(i.Notes, 500); if (id is null) db.Scenarios.Add(s); await db.SaveChangesAsync(); return s.Id; }
        Post("/scenarios", (ScenarioInput i, BooksDb db) => SaveScenario(null, i, db)); Put("/scenarios/{id:int}", (int id, ScenarioInput i, BooksDb db) => SaveScenario(id, i, db)); Delete("/scenarios/{id:int}", async (int id, BooksDb db) => { await db.Scenarios.Where(s => s.Id == id).ExecuteDeleteAsync(); });

        // ---- Home page
        Get("/home", async (BooksDb db, BooksContext ctx, Reports r, Gst g) =>
        {
            var today = await ctx.TodayAsync(); var c = await ctx.CompanyAsync(); var month = new DateOnly(today.Year, today.Month, 1);
            var open = await db.Documents.AsNoTracking().Where(d => d.Status == DocStatus.Approved && d.Paid < d.Total).Select(d => new { d.Type, Owing = d.Total - d.Paid, d.DueDate }).ToListAsync();
            object Side(DocType t) { var x = open.Where(d => d.Type == t).ToList(); return new { total = x.Sum(d => d.Owing) - open.Where(d => d.Type == t.Opposite()).Sum(d => d.Owing), count = x.Count, overdue = x.Where(d => d.DueDate < today).Sum(d => d.Owing), overdueCount = x.Count(d => d.DueDate < today) }; }
            var pl = await r.ProfitAndLossAsync([(month.AddMonths(-1), month.AddDays(-1), "last"), (month, today, "this")]); var profit = pl.Sections[^1].Rows[0].Values; var period = Gst.PeriodFor(today, c);
            return new
            {
                owed = Side(DocType.Invoice),
                owing = Side(DocType.Bill),
                profitLastMonth = profit[0],
                profitThisMonth = profit[1],
                gst = c.GstRegistered ? new { amount = await g.OwedAsync(period, today), period.To, period.Due } : null,
                receipts = await db.Receipts.CountAsync(x => x.Status == ReceiptStatus.Inbox),
                drafts = await db.Documents.CountAsync(d => d.Status == DocStatus.Draft && d.SubmittedBy == null),
                approvals = await db.Documents.CountAsync(d => d.Status == DocStatus.Draft && d.SubmittedBy != null) + await db.Orders.CountAsync(x => x.Status == OrderStatus.Submitted),
                repeatingProblems = await db.Repeating.CountAsync(x => !x.Paused && x.Problem != null),
                feedProblems = await db.SourceLinks.CountAsync(l => l.Problem != null)
            };
        });
    }

    private static async Task<Func<string, ReceiptFields>> ParserAsync(BooksContext ctx)
    {
        var c = await ctx.CompanyAsync(); var today = await ctx.TodayAsync(); var suppliers = await ctx.Db.Contacts.AsNoTracking().Where(x => !x.Archived).Select(x => new KnownSupplier(x.Id, x.Name, x.TaxNumber)).ToListAsync();
        return text => ReceiptParser.Parse(text, suppliers, c.GstRate, today);
    }
}
