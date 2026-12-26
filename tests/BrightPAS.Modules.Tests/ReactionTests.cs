using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Medicines;

namespace BrightPAS.Modules.Tests;

/// <summary>0.93.0 reaction reports: what a report must have, numbers, follow-ups after a change, closing, and merging patients.</summary>
public class ReactionTests
{
    private static readonly DateOnly Today = new(2026, 11, 9);

    private static ReactionMedicineEdit Med(string name, ReactionMedicineRole role = ReactionMedicineRole.Suspect, DateOnly? start = null, DateOnly? stop = null, bool vaccine = false) =>
        new(name, vaccine, role, null, "1 g", "IV", start, stop, null);

    private static ReactionEdit Edit(Guid patient, DateOnly? started = null, ReactionOutcome outcome = ReactionOutcome.Recovering, ReactionSeriousness[]? serious = null, string? other = null, params ReactionMedicineEdit[] meds) =>
        new(patient, "Widespread itchy rash", "Came up 20 minutes after the dose.", started ?? Today.AddDays(-3), null, outcome, serious ?? [], other, null, null, 70, 170, null, false,
            "Nina Nurse", "Nurse", null, "nina@example.org", meds.Length == 0 ? [Med("Cefazolin 2 g injection")] : meds);

    [Fact]
    public void A_report_needs_a_reaction_a_suspect_medicine_and_dates_that_make_sense()
    {
        var p = Guid.NewGuid();
        Assert.Empty(ReactionService.Check(Edit(p), Today));
        Assert.Contains(ReactionService.Check(Edit(p) with { Reaction = " " }, Today), e => e.Contains("what the reaction was", StringComparison.Ordinal));
        Assert.Contains(ReactionService.Check(Edit(p, Today.AddDays(1)), Today), e => e.Contains("start in the future", StringComparison.Ordinal));
        Assert.Contains(ReactionService.Check(Edit(p) with { StoppedOn = Today.AddDays(-9) }, Today), e => e.Contains("stop before it started", StringComparison.Ordinal));
        Assert.Contains(ReactionService.Check(Edit(p, meds: Med("Aspirin", ReactionMedicineRole.Concomitant)), Today), e => e.Contains("at least one suspect", StringComparison.Ordinal));
        // A medicine started after the reaction can't have caused it, but can have been taken as well.
        Assert.Contains(ReactionService.Check(Edit(p, meds: Med("Cefazolin", start: Today)), Today), e => e.Contains("after the reaction began", StringComparison.Ordinal));
        Assert.Empty(ReactionService.Check(Edit(p, meds: [Med("Cefazolin"), Med("Loratadine", ReactionMedicineRole.Concomitant, Today)]), Today));
        // Death and a fatal outcome go together.
        Assert.NotEmpty(ReactionService.Check(Edit(p, outcome: ReactionOutcome.Fatal), Today));
        Assert.NotEmpty(ReactionService.Check(Edit(p, serious: [ReactionSeriousness.Death]), Today));
        Assert.Empty(ReactionService.Check(Edit(p, outcome: ReactionOutcome.Fatal, serious: [ReactionSeriousness.Death]), Today));
        Assert.NotEmpty(ReactionService.Check(Edit(p, serious: [ReactionSeriousness.OtherImportant]), Today));
        Assert.Empty(ReactionService.Check(Edit(p, serious: [ReactionSeriousness.OtherImportant], other: "Severe low sodium"), Today));
    }

    [Fact]
    public void Sending_needs_a_reporter_medsafe_can_contact()
    {
        var r = new ReactionReport { ReporterName = "Nina", Medicines = [new() { Name = "Flu vaccine", IsVaccine = true }] };
        Assert.Contains(ReactionService.SendProblems(r), e => e.Contains("email or phone", StringComparison.Ordinal));
        r.ReporterPhone = "03 555 0100";
        Assert.Empty(ReactionService.SendProblems(r));
        r.ReporterEmail = "not an address";
        Assert.NotEmpty(ReactionService.SendProblems(r));
        Assert.Contains(ReactionService.Hints(r), h => h.Contains("batch number", StringComparison.Ordinal));
        Assert.Equal([ReactionSeriousness.Death, ReactionSeriousness.Hospital], ReactionService.Split(ReactionService.Combine([ReactionSeriousness.Hospital, ReactionSeriousness.Death])));
    }

    [Fact]
    public async Task A_change_after_sending_asks_for_a_follow_up_and_a_merge_moves_the_report()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<ReactionService>();
        var today = BrightPAS.Core.NzTime.Today(scope.ServiceProvider.GetRequiredService<TimeProvider>());
        var edit = Edit(p.Id, today.AddDays(-2), meds: [Med("Cefazolin"), Med("Aspirin", ReactionMedicineRole.Concomitant)]);

        var (id, errors) = await svc.SaveAsync(null, edit, "nurse");
        Assert.Empty(errors);
        var (id2, _) = await svc.SaveAsync(null, edit, "nurse");
        var first = (await svc.FindAsync(id!.Value))!;
        Assert.Equal(("RR00001", "RR00002"), (first.Number, (await svc.FindAsync(id2!.Value))!.Number));
        Assert.Equal(["Cefazolin", "Aspirin"], first.Medicines.Select(m => m.Name));

        Assert.Empty(await svc.RecordSentAsync(id.Value, ReactionSendMethod.WebForm, null, "NZ-123", "nurse"));
        Assert.DoesNotContain(await svc.ListAsync(null, true), x => x.Id == id); // nothing left to do
        // Fewer medicines than before: the old lines must be gone.
        Assert.Empty((await svc.SaveAsync(id, edit with { Outcome = ReactionOutcome.Recovered, Medicines = [Med("Cefazolin 2 g")] }, "nurse")).Errors);
        var changed = (await svc.FindAsync(id.Value))!;
        Assert.True(changed.ChangedSinceSent);
        Assert.Equal("Cefazolin 2 g", Assert.Single(changed.Medicines).Name);
        Assert.Contains(await svc.ListAsync(null, true), x => x.Id == id);
        Assert.Empty(await svc.RecordSentAsync(id.Value, ReactionSendMethod.Email, "x@example.org", null, "nurse"));
        var again = (await svc.FindAsync(id.Value))!;
        Assert.Equal([false, true], again.Sends.OrderBy(s => s.FollowUp).Select(s => s.FollowUp));
        Assert.Equal(("NZ-123", false), (again.MedsafeReference, again.ChangedSinceSent)); // the reference is kept when none is given

        Assert.NotEmpty(await svc.CloseAsync(id.Value, "Duplicate", "nurse")); // sent reports stay
        Assert.NotEmpty(await svc.CloseAsync(id2.Value, " ", "nurse"));
        Assert.Empty(await svc.CloseAsync(id2.Value, "Entered twice", "nurse"));
        Assert.NotEmpty((await svc.SaveAsync(id2, edit, "nurse")).Errors);
        Assert.NotEmpty(await svc.RecordSentAsync(id2.Value, ReactionSendMethod.Post, null, null, "nurse"));

        var to = Guid.NewGuid();
        Assert.Equal(2, await svc.MergeAsync(p.Id, to));
        Assert.Equal(2, (await svc.ListAsync(to, false)).Count);

        Assert.Equal(ReactionService.MedsafeEmail, await svc.EmailAddressAsync());
        Assert.NotEmpty(await svc.SaveEmailAddressAsync("nowhere", "admin"));
        Assert.Empty(await svc.SaveEmailAddressAsync("reports@example.org", "admin"));
        Assert.Equal("reports@example.org", await svc.EmailAddressAsync());
    }
}
