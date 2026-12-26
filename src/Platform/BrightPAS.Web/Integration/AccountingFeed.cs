using BrightPas.Accounting;
using BrightPAS.Core.Data;
using BrightPAS.Licensing;
using BrightPAS.Modules.Accounting;
using BrightPAS.Modules.Billing;
using BrightPAS.Modules.Theatre;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Gives the books (ADR 0111) the invoices, payments, refunds and credit notes made in Estimates &amp; invoices. It only reads; the books keep track of what they have posted.
/// Patient details stay out: no name, NHI, booking, procedure, reason or reference is passed on. Everyone who pays for themselves is one contact, and a line says only its fee code.
/// </summary>
public sealed class AccountingFeed(BillingDbContext billing, TheatreDbContext theatre, PasDbContext core, LicenceCache licence) : IHostFeed
{
    /// <summary>The contact that all self-paying patients' invoices go under.</summary>
    public const string Patients = "BrightPAS patients";
    /// <summary>The contact for payers that are neither an insurer nor a public funder. They can be a relative, so they aren't named.</summary>
    public const string OtherPayers = "BrightPAS other payers";

    public string Name => "BrightPAS";

    /// <summary>Every issued or voided invoice dated from <paramref name="start"/> on, and the payments on them, oldest first.</summary>
    public async Task<FeedRecords> ReadAsync(DateOnly start, CancellationToken stop)
    {
        if (licence.Status.AccessTo(BillingModule.Id) == ModuleAccess.None) return new([], []);
        var docs = await billing.Documents.AsNoTracking().Where(d => d.Kind == DocumentKind.Invoice && d.Number != null && d.IssuedOn >= start && d.Status != DocumentStatus.Draft)
            .Include(d => d.Lines).Include(d => d.Payments).AsSplitQuery().ToListAsync(stop);
        var theatres = await TheatresAsync(start, stop);
        var invoices = docs.Select(d =>
        {
            var (payer, grouped) = PayerOf(d);
            var lines = d.Lines.OrderBy(l => l.Sequence).Select(l => new FeedLine(string.IsNullOrWhiteSpace(l.Code) ? "Other" : l.Code.Trim(), l.Quantity, l.UnitPrice, l.GstApplicable && d.GstPercent != 0 ? TaxCode.Gst : TaxCode.None)).ToList();
            return new FeedInvoice(d.Id.ToString("N"), d.Number!, payer, grouped, d.IssuedOn!.Value, d.DueOn ?? d.IssuedOn.Value, Cents(BillingService.Calculate(d).Total), d.Status == DocumentStatus.Void, lines,
                d.BookingId is { } b ? theatres.GetValueOrDefault(b) : null);
        }).ToList();
        // By the time they were recorded, so a refund never comes before the payment it gives back.
        var payments = docs.SelectMany(d => d.Payments).OrderBy(p => p.RecordedAt).ThenBy(p => p.Id)
            .Select(p => new FeedPayment(p.Id.ToString("N"), p.DocumentId.ToString("N"), p.PaidOn, Cents(p.Amount), KindOf(p.Method), p.Method == PaymentMethod.CreditNote ? CreditNumber(p.Reference) : null)).ToList();
        return new(invoices, payments);
    }

    /// <summary>The theatre each booking was in, which becomes the department in the books.</summary>
    private async Task<Dictionary<Guid, string>> TheatresAsync(DateOnly start, CancellationToken stop)
    {
        if (licence.Status.AccessTo(TheatreModule.Id) == ModuleAccess.None) return [];
        var ids = billing.Documents.AsNoTracking().Where(d => d.Kind == DocumentKind.Invoice && d.IssuedOn >= start && d.BookingId != null).Select(d => d.BookingId!.Value);
        var wanted = await ids.Distinct().ToListAsync(stop); var places = await core.Locations.AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Name, stop); var found = new Dictionary<Guid, string>();
        foreach (var some in wanted.Chunk(1000))
            foreach (var b in await theatre.Bookings.AsNoTracking().Where(b => some.Contains(b.Id)).Join(theatre.Sessions, b => b.SessionId, s => s.Id, (b, s) => new { b.Id, s.LocationId }).ToListAsync(stop))
                if (places.TryGetValue(b.LocationId, out var name)) found[b.Id] = name;
        return found;
    }

    private static (string Name, bool Grouped) PayerOf(BillingDocument d) => d.Payer switch
    {
        Payer.Insurer => (string.IsNullOrWhiteSpace(d.PayerName) ? "Health insurers" : d.PayerName.Trim(), false),
        Payer.Acc => ("ACC", false),
        Payer.HealthNz => ("Health NZ", false),
        Payer.Other => (OtherPayers, true),
        _ => (Patients, true),
    };

    /// <summary>Cards and cash reach the bank later and in one sum, so they wait in the takings account. The rest arrive by themselves.</summary>
    private static FeedMoney KindOf(PaymentMethod m) => m switch { PaymentMethod.CreditNote => FeedMoney.Credit, PaymentMethod.Eftpos or PaymentMethod.CreditCard or PaymentMethod.Cash => FeedMoney.Takings, _ => FeedMoney.Bank };

    /// <summary>"CN000001 reason" gives CN000001. The reason can mention the patient, so it stays behind.</summary>
    private static string? CreditNumber(string? reference) => reference?.Split(' ', 2)[0] is { Length: > 2 } n && n.StartsWith("CN", StringComparison.Ordinal) && n.AsSpan(2).IndexOfAnyExceptInRange('0', '9') < 0 ? n : null;

    private static long Cents(decimal dollars) => (long)Math.Round(dollars * 100m, 0, MidpointRounding.AwayFromZero);
}

/// <summary>Every five minutes: posts BrightPAS invoices to the books, makes repeating invoices and bills, and sends reminders. Stops while the licence is missing or read-only.</summary>
public sealed class AccountingWorker(IServiceScopeFactory scopes, LicenceCache licence, ILogger<AccountingWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            if (licence.Status.AccessTo(AccountingModule.Id) != ModuleAccess.Full) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<DailyWork>().RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "The accounting books' regular work failed; it will run again shortly."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
