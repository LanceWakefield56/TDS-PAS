using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>Body for adding or changing a customer or supplier. BankNumber is as typed, with or without dashes.</summary>
public sealed record ContactInput(string Name, string? Email, string? Phone, string? Address, string? TaxNumber, bool Archived, string? BankNumber = null, bool NoReminders = false);

/// <summary>Customers and suppliers.</summary>
public sealed class Contacts(BooksContext ctx)
{
    private BooksDb Db => ctx.Db;

    /// <summary>Saves a new or changed contact. A changed bank account is checked, dated and logged, because that is how payment fraud is done.</summary>
    public Task<int> SaveAsync(int? id, ContactInput i) => ctx.AtomicAsync(async () =>
    {
        var name = Ledger.Trim(i.Name, 200) ?? throw new UserError("Enter a name."); if (await Db.Contacts.AnyAsync(x => x.Name == name && x.Id != (id ?? 0))) throw new UserError("There is already a contact with that name.");
        var c = id is { } e ? await Db.Contacts.FindAsync(e) ?? throw new UserError("That contact no longer exists.") : null; if (c is null) Db.Contacts.Add(c = new());
        var bank = string.IsNullOrWhiteSpace(i.BankNumber) ? null : BankNumbers.Read(i.BankNumber);
        if (bank != c.BankNumber)
        {
            // Only a change is worth a warning later. The first one is just filling it in.
            if (c.BankNumber is not null) { c.BankChangedUtc = ctx.UtcNow; ctx.Log("Contact's bank account changed", $"{name}: {BankNumbers.Show(c.BankNumber)} to {(bank is null ? "none" : BankNumbers.Show(bank))}"); }
            else ctx.Log("Contact's bank account added", $"{name}: {BankNumbers.Show(bank)}");
            c.BankNumber = bank;
        }
        c.Name = name; c.Email = Ledger.Trim(i.Email, 200); c.Phone = Ledger.Trim(i.Phone, 100); c.Address = Ledger.Trim(i.Address, 500); c.TaxNumber = Ledger.Trim(i.TaxNumber, 50); c.Archived = i.Archived; c.NoReminders = i.NoReminders;
        await Db.SaveChangesAsync(); return c.Id;
    });
}
