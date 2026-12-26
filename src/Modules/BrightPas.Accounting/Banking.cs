using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>What a statement import did: lines added, lines already there and left out, and rows that could not be read.</summary>
public sealed record ImportResult(int Added, int Duplicates, List<string> Problems);
/// <summary>What the app thinks a bank line is. Kind is document, entry, transfer or account; Id is the matching row. Only Strong ones are accepted in bulk.</summary>
public sealed record Suggestion(string Kind, int Id, TaxCode Tax, string Label, bool Strong);
/// <summary>A bank line as the Bank screen shows it, with what it was matched to or what is suggested.</summary>
public sealed record BankLineView(int Id, DateOnly Date, string Description, string? Reference, long Amount, BankLineStatus Status, int? EntryId, string? MatchedTo, Suggestion? Suggestion);
/// <summary>Codes a bank line straight to an account. Remember also saves a rule for next time.</summary>
public sealed record CodeInput(int AccountId, TaxCode Tax, int? ContactId, string? Description, bool Remember, string? RememberText, int? DepartmentId = null);

/// <summary>Bank statements: importing them, suggesting matches, and matching, coding or undoing each line.</summary>
public sealed class Banking(BooksContext ctx, Ledger ledger, Documents documents)
{
    private BooksDb Db => ctx.Db;

    public Task<ImportResult> ImportAsync(int bankId, StatementFile file) => ctx.AtomicAsync(async () =>
    {
        await ledger.RequireBankAsync(bankId);
        if (file.Lines.Count == 0) throw new UserError("No transactions found. Check which columns hold the date and amount.");
        var prints = StatementParser.Fingerprints(file.Lines);
        var first = file.Lines.Min(l => l.Date); var last = file.Lines.Max(l => l.Date);
        var known = (await Db.BankLines.Where(l => l.BankAccountId == bankId && l.Date >= first && l.Date <= last).Select(l => l.Fingerprint).ToListAsync()).ToHashSet();
        var added = 0;
        for (var i = 0; i < file.Lines.Count; i++)
        {
            if (!known.Add(prints[i])) continue;
            var l = file.Lines[i];
            Db.BankLines.Add(new BankLine { BankAccountId = bankId, Date = l.Date, Description = l.Description, Reference = Ledger.Trim(l.Reference, 200), Amount = l.Amount, Fingerprint = prints[i] });
            added++;
        }
        ctx.Log("Statement imported", $"{added} new, {file.Lines.Count - added} already there");
        await Db.SaveChangesAsync();
        return new ImportResult(added, file.Lines.Count - added, file.Problems);
    });

    public async Task<List<BankLineView>> LinesAsync(int bankId, BankLineStatus status, int take = 200)
    {
        var q = Db.BankLines.AsNoTracking().Where(l => l.BankAccountId == bankId && l.Status == status);
        var lines = await (status == BankLineStatus.New ? q.OrderBy(l => l.Date).ThenBy(l => l.Id) : q.OrderByDescending(l => l.Date).ThenByDescending(l => l.Id)).Take(take).ToListAsync();
        if (status != BankLineStatus.New)
        {
            var ids = lines.Where(l => l.JournalEntryId != null).Select(l => l.JournalEntryId!.Value).ToList();
            var to = (await Db.Lines.AsNoTracking().Where(l => ids.Contains(l.JournalEntryId) && l.AccountId != bankId && l.Account.SystemKey != SystemAccounts.Gst)
                .Select(l => new { l.JournalEntryId, l.Account.Name, l.Entry.Description }).ToListAsync()).GroupBy(x => x.JournalEntryId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.Name).Distinct()));
            return lines.Select(l => new BankLineView(l.Id, l.Date, l.Description, l.Reference, l.Amount, l.Status, l.JournalEntryId, l.JournalEntryId is { } e ? to.GetValueOrDefault(e) : null, null)).ToList();
        }
        var suggest = await SuggesterAsync(bankId, lines);
        return lines.Select(l => new BankLineView(l.Id, l.Date, l.Description, l.Reference, l.Amount, l.Status, null, null, suggest(l))).ToList();
    }

    /// <summary>Invoices and refunds from suppliers bring money in; bills and refunds to customers take it out.</summary>
    private static bool MoneyIn(DocType t) => t is DocType.Invoice or DocType.SupplierCredit;

    /// <summary>Best guess for each line: something already recorded, then an open invoice or bill, then a rule, then how it was coded last time.</summary>
    private async Task<Func<BankLine, Suggestion?>> SuggesterAsync(int bankId, List<BankLine> lines)
    {
        if (lines.Count == 0) return _ => null;
        DateOnly from = lines.Min(l => l.Date).AddDays(-7), to = lines.Max(l => l.Date).AddDays(7);
        var unmatched = await Db.Lines.AsNoTracking()
            .Where(l => l.AccountId == bankId && !l.Entry.Voided && l.Entry.Source != EntrySource.Opening && l.Entry.Date >= from && l.Entry.Date <= to
                && !Db.BankLines.Any(b => b.BankAccountId == bankId && b.JournalEntryId == l.JournalEntryId))
            .Select(l => new { l.JournalEntryId, l.Amount, l.Entry.Date, l.Entry.Description }).ToListAsync();
        var open = await Db.Documents.AsNoTracking().Where(d => d.Status == DocStatus.Approved && d.Paid < d.Total)
            .Select(d => new { d.Id, d.Type, d.Number, d.Contact.Name, d.Date, Owing = d.Total - d.Paid }).ToListAsync();
        var rules = await Db.BankRules.AsNoTracking().ToListAsync();
        var names = await Db.Accounts.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.Name);
        var past = await (from b in Db.BankLines.AsNoTracking()
                          join l in Db.Lines.AsNoTracking() on b.JournalEntryId equals l.JournalEntryId
                          where b.Status == BankLineStatus.Matched && b.CreatedEntry && l.Entry.Source == EntrySource.BankLine && l.AccountId != b.BankAccountId && l.Account.SystemKey != SystemAccounts.Gst
                          orderby b.Date descending
                          select new { b.Description, In = b.Amount > 0, l.AccountId, l.Tax }).Take(3000).ToListAsync();
        var history = past.Select(p => (Key: TextMatch.Key(p.Description), p.In, p.AccountId, p.Tax)).Where(p => p.Key.Length > 2).GroupBy(p => (p.Key, p.In)).ToDictionary(g => g.Key, g => g.First());
        var used = new HashSet<int>(); var usedDocs = new HashSet<int>();

        return line =>
        {
            var e = unmatched.Where(u => u.Amount == line.Amount && !used.Contains(u.JournalEntryId) && Math.Abs(u.Date.DayNumber - line.Date.DayNumber) <= 7).MinBy(u => Math.Abs(u.Date.DayNumber - line.Date.DayNumber));
            if (e is not null) { used.Add(e.JournalEntryId); return new("entry", e.JournalEntryId, TaxCode.None, $"Already recorded: {e.Description}", true); }

            var text = (line.Description + " " + line.Reference).ToUpperInvariant(); var amount = Math.Abs(line.Amount);
            var docs = open.Where(d => MoneyIn(d.Type) == line.Amount > 0 && d.Date <= line.Date && !usedDocs.Contains(d.Id)).ToList();
            bool Numbered(string number) => number.Length >= 3 && System.Text.RegularExpressions.Regex.IsMatch(text, $@"(?<![A-Z0-9]){System.Text.RegularExpressions.Regex.Escape(number.ToUpperInvariant())}(?![A-Z0-9])");
            bool Named(string name) => TextMatch.Key(name).Split(' ').Where(w => w.Length > 3 && w is not ("LIMITED" or "LTD" or "GROUP" or "SERVICES" or "PAYMENT")).Take(2).ToArray() is { Length: > 0 } w && w.All(x => TextMatch.Contains(text, x));
            var exact = docs.Where(d => d.Owing == amount).ToList();
            var strong = exact.FirstOrDefault(d => Numbered(d.Number)) ?? exact.OrderBy(d => d.Date).FirstOrDefault(d => Named(d.Name));
            var doc = strong ?? docs.FirstOrDefault(d => Numbered(d.Number) && d.Owing > amount) ?? (exact.Count == 1 ? exact[0] : null);
            if (doc is not null) { usedDocs.Add(doc.Id); return new("document", doc.Id, TaxCode.None, $"{(doc.Type.IsCredit() ? "Refund of " + doc.Type.Noun() : doc.Type.Title())} {doc.Number} {doc.Name}{(doc.Owing != amount ? " (part payment)" : "")}", strong is not null); }

            if (rules.FirstOrDefault(r => text.Contains(r.Contains, StringComparison.OrdinalIgnoreCase)) is { } rule) return new("account", rule.AccountId, rule.Tax, names[rule.AccountId], true);
            return history.TryGetValue((TextMatch.Key(line.Description), line.Amount > 0), out var h) ? new("account", h.AccountId, h.Tax, names[h.AccountId], true) : null;
        };
    }

    private async Task<BankLine> NewLineAsync(int id)
    {
        var l = await Db.BankLines.FindAsync(id) ?? throw new UserError("That bank line no longer exists.");
        return l.Status == BankLineStatus.New ? l : throw new UserError("That bank line has already been dealt with.");
    }

    private async Task DoneAsync(BankLine l, int entryId, bool created)
    {
        l.Status = BankLineStatus.Matched; l.JournalEntryId = entryId; l.CreatedEntry = created;
        await Db.SaveChangesAsync();
    }

    public Task CodeAsync(int id, CodeInput i) => ctx.AtomicAsync(async () =>
    {
        var l = await NewLineAsync(id);
        var e = await ledger.PostMoneyAsync(new(l.Date, Ledger.Trim(i.Description, 500) ?? l.Description, l.Reference, l.BankAccountId, l.Amount, i.AccountId, i.Tax, null, i.ContactId, null, i.DepartmentId), EntrySource.BankLine);
        if (i.Remember)
        {
            var text = Ledger.Trim(i.RememberText, 200) ?? l.Description;
            var rule = await Db.BankRules.FirstOrDefaultAsync(r => r.Contains == text);
            if (rule is null) Db.BankRules.Add(rule = new BankRule { Contains = text });
            rule.AccountId = i.AccountId; rule.Tax = i.Tax;
        }
        await DoneAsync(l, e.Id, true);
    });

    public Task MatchDocumentAsync(int id, int documentId) => ctx.AtomicAsync(async () =>
    {
        var l = await NewLineAsync(id);
        var type = await Db.Documents.Where(d => d.Id == documentId).Select(d => (DocType?)d.Type).FirstOrDefaultAsync();
        if (type is not { } t || MoneyIn(t) != l.Amount > 0) throw new UserError(l.Amount > 0 ? "Match money in to an invoice, or to a supplier credit they refunded." : "Match money out to a bill, or to a credit note you refunded.");
        var e = await documents.PostPaymentAsync(documentId, new(l.Date, l.BankAccountId, Math.Abs(l.Amount)), l.Description);
        await DoneAsync(l, e.Id, true);
    });

    public Task MatchEntryAsync(int id, int entryId) => ctx.AtomicAsync(async () =>
    {
        var l = await NewLineAsync(id);
        var amount = await Db.Lines.Where(x => x.JournalEntryId == entryId && x.AccountId == l.BankAccountId && !x.Entry.Voided).SumAsync(x => x.Amount);
        if (amount != l.Amount) throw new UserError("The amounts are different, so these can't be matched.");
        if (await Db.BankLines.AnyAsync(b => b.BankAccountId == l.BankAccountId && b.JournalEntryId == entryId)) throw new UserError("That entry is already matched to another bank line.");
        await DoneAsync(l, entryId, false);
    });

    public Task TransferAsync(int id, int otherBankId) => ctx.AtomicAsync(async () =>
    {
        var l = await NewLineAsync(id);
        var e = await ledger.PostTransferAsync(l.Amount < 0 ? new(l.Date, l.BankAccountId, otherBankId, -l.Amount, l.Description) : new(l.Date, otherBankId, l.BankAccountId, l.Amount, l.Description));
        await DoneAsync(l, e.Id, true);
    });

    public Task IgnoreAsync(int id) => ctx.AtomicAsync(async () => { var l = await NewLineAsync(id); l.Status = BankLineStatus.Ignored; ctx.Log("Bank line ignored", $"{l.Date:yyyy-MM-dd} {l.Description}"); await Db.SaveChangesAsync(); });

    public Task UndoAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var l = await Db.BankLines.FindAsync(id) ?? throw new UserError("That bank line no longer exists.");
        if (l.JournalEntryId is { } entry && l.CreatedEntry)
        {
            // The other half of a transfer may still rely on the entry; hand it over rather than void it.
            var other = await Db.BankLines.FirstOrDefaultAsync(b => b.JournalEntryId == entry && b.Id != id);
            if (other is null) { await ledger.VoidAsync(entry); return; }
            other.CreatedEntry = true;
        }
        l.Status = BankLineStatus.New; l.JournalEntryId = null; l.CreatedEntry = false;
        await Db.SaveChangesAsync();
    });

    /// <summary>Accepts every confident suggestion. Lines that can't be posted are left alone and counted.</summary>
    public async Task<(int Done, int Left)> AcceptAllAsync(int bankId)
    {
        var done = 0; var left = 0;
        foreach (var l in await LinesAsync(bankId, BankLineStatus.New, 1000))
        {
            if (l.Suggestion is not { Strong: true } s) { left++; continue; }
            try
            {
                if (s.Kind == "entry") await MatchEntryAsync(l.Id, s.Id);
                else if (s.Kind == "document") await MatchDocumentAsync(l.Id, s.Id);
                else await CodeAsync(l.Id, new(s.Id, s.Tax, null, null, false, null));
                done++;
            }
            catch (UserError) { left++; Db.ChangeTracker.Clear(); }
        }
        return (done, left);
    }
}
