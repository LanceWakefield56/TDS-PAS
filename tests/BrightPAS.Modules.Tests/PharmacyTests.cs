using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Pharmacy;

namespace BrightPAS.Modules.Tests;

/// <summary>0.57.0 Pharmacy: receiving, moving (first expiry first out), wasting and counting stock, expiry and reorder alerts, controlled drug
/// witness and register, requests through check → dispense → collect, figures, settings and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class PharmacyTests
{
    private static readonly DateOnly Today = new(2026, 11, 9);
    private const string W = "Second Person RN";

    private static async Task<(PharmLocation Store, PharmLocation Ward, PharmItem Para, PharmItem Oxy)> SetUpAsync(PharmacyService svc)
    {
        var (store, e1) = await svc.SaveLocationAsync(new(null, "pharm", "Pharmacy store", LocationKind.Pharmacy, null, true), "admin");
        var (ward, e2) = await svc.SaveLocationAsync(new(null, "ward1", "Ward 1", LocationKind.Ward, null, true), "admin");
        var (para, e3) = await svc.SaveItemAsync(new(null, "para500", "Paracetamol", "tablet", "500 mg", "tablet", 100, false, 50, null, true), "admin");
        var (oxy, e4) = await svc.SaveItemAsync(new(null, "oxy5", "Oxycodone", "capsule", "5 mg", "capsule", 20, true, 0, null, true), "admin");
        Assert.Empty(e1.Concat(e2).Concat(e3).Concat(e4));
        return (store!, ward!, para!, oxy!);
    }

    [Fact]
    public async Task Stock_is_received_moved_first_expiry_first_wasted_and_counted_with_alerts_and_a_controlled_drug_register()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<PharmacyService>();
        var (store, ward, para, oxy) = await SetUpAsync(svc);
        Assert.Equal(("PHARM", "PARA500"), (store.Code, para.Code));

        Assert.Contains("must be in the future", (await svc.ReceiveAsync(new(para.Id, store.Id, "X1", Today, 10, null, null), "ph")).Single());
        Assert.Contains("batch number", (await svc.ReceiveAsync(new(para.Id, store.Id, " ", Today.AddDays(30), 10, null, null), "ph")).Single());
        Assert.Contains("second person", (await svc.ReceiveAsync(new(oxy.Id, store.Id, "OX1", Today.AddDays(300), 20, null, null), "ph")).Single());
        Assert.Contains("second person", (await svc.ReceiveAsync(new(oxy.Id, store.Id, "OX1", Today.AddDays(300), 20, null, "PH"), "ph")).Single());

        Assert.Empty(await svc.ReceiveAsync(new(para.Id, store.Id, "a1", Today.AddDays(10), 30, "PO-1", null), "ph"));
        Assert.Empty(await svc.ReceiveAsync(new(para.Id, store.Id, "B2", Today.AddDays(200), 50, "PO-1", null), "ph"));
        Assert.Contains("already recorded with expiry", (await svc.ReceiveAsync(new(para.Id, store.Id, "A1", Today.AddDays(11), 5, null, null), "ph")).Single());
        var row = (await svc.StockAsync(store.Id)).Single(r => r.ItemId == para.Id);
        Assert.Equal((80, false), (row.Quantity, row.BelowReorder));
        Assert.Equal(["A1", "B2"], row.Batches.Select(b => b.BatchNumber));
        Assert.True(row.Batches[0].ExpiringSoon);
        Assert.Contains(await svc.AlertsAsync(), a => a.Kind == "Expiring" && a.Detail.Contains("A1", StringComparison.Ordinal));

        // First expiry first out: 30 from A1, then 10 from B2.
        Assert.Empty(await svc.TransferAsync(new(para.Id, store.Id, ward.Id, 40, null, null, "Top-up"), "ph"));
        var wardRow = (await svc.StockAsync(ward.Id)).Single();
        Assert.Equal([("A1", 30), ("B2", 10)], wardRow.Batches.Select(b => (b.BatchNumber, b.Quantity)));
        var storeRow = (await svc.StockAsync(store.Id)).Single(r => r.ItemId == para.Id);
        Assert.Equal((40, true), (storeRow.Quantity, storeRow.BelowReorder));
        Assert.Contains(await svc.AlertsAsync(), a => a.Kind == "Reorder" && a.Location == "Pharmacy store");
        Assert.Equal("Not enough stock there: 40 available, 100 needed.", (await svc.TransferAsync(new(para.Id, store.Id, ward.Id, 100, null, null, null), "ph")).Single());
        Assert.Equal("Choose two different locations.", (await svc.TransferAsync(new(para.Id, store.Id, store.Id, 1, null, null, null), "ph")).Single());

        var a1 = wardRow.Batches[0].BatchId;
        var b2 = wardRow.Batches[1].BatchId;
        Assert.Contains("Say why", (await svc.WasteAsync(new(ward.Id, a1, 5, null, null), "ph")).Single());
        Assert.Empty(await svc.WasteAsync(new(ward.Id, a1, 5, "Dropped", null), "ph"));
        var (diff, ce) = await svc.CountAsync(new(ward.Id, b2, 8, null, null), "ph");
        Assert.Equal((-2, "The count differs by -2. Say why before saving."), (diff, ce.Single()));
        Assert.Equal(-2, (await svc.CountAsync(new(ward.Id, b2, 8, "Used without record", null), "ph")).Difference);
        Assert.Equal(0, (await svc.CountAsync(new(ward.Id, b2, 8, null, null), "ph")).Difference);
        Assert.Equal([25, 8], (await svc.StockAsync(ward.Id)).Single().Batches.Select(b => b.Quantity));

        // Controlled drug: witness each time, running register per location.
        Assert.Empty(await svc.ReceiveAsync(new(oxy.Id, store.Id, "OX1", Today.AddDays(300), 20, "PO-CD", W), "ph"));
        Assert.Contains("second person", (await svc.TransferAsync(new(oxy.Id, store.Id, ward.Id, 5, null, null, null), "ph")).Single());
        Assert.Empty(await svc.TransferAsync(new(oxy.Id, store.Id, ward.Id, 5, null, W, null), "ph"));
        var reg = await svc.RegisterAsync(oxy.Id, store.Id, Today, Today);
        Assert.Equal([("Receive", 20, 0, 20), ("Transfer", 0, 5, 15)], reg.Select(l => (l.Kind, l.In, l.Out, l.Balance)));
        Assert.All(reg, l => Assert.Equal(W, l.Witness));
        Assert.Equal([("Transfer", 5, 0, 5)], (await svc.RegisterAsync(oxy.Id, ward.Id, Today, Today)).Select(l => (l.Kind, l.In, l.Out, l.Balance)));

        // Eleven days on, A1 has expired: it is flagged and never used, and only waste can take it.
        h.Clock.Advance(TimeSpan.FromDays(11));
        var later = (await svc.StockAsync(ward.Id)).Single(r => r.ItemId == para.Id);
        Assert.True(later.HasExpired);
        Assert.Contains(await svc.AlertsAsync(), a => a.Kind == "Expired" && a.Detail.Contains("A1", StringComparison.Ordinal));
        Assert.Equal("Not enough stock there: 8 available, 10 needed.", (await svc.TransferAsync(new(para.Id, ward.Id, store.Id, 10, null, null, null), "ph")).Single());
        Assert.Empty(await svc.WasteAsync(new(ward.Id, a1, 25, "Expired", null), "ph"));
        Assert.DoesNotContain(await svc.AlertsAsync(), a => a.Kind == "Expired");
    }

    [Fact]
    public async Task Requests_go_through_pharmacist_check_dispense_and_collection()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var p2 = await h.PatientAsync("Smith", "Jo", "ZVB97XQ");
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<PharmacyService>();
        var (store, _, para, oxy) = await SetUpAsync(svc);
        Assert.Empty(await svc.ReceiveAsync(new(para.Id, store.Id, "P1", Today.AddDays(300), 100, null, null), "ph"));
        Assert.Empty(await svc.ReceiveAsync(new(oxy.Id, store.Id, "O1", Today.AddDays(300), 10, null, W), "ph"));

        Assert.Contains("Choose the patient.", (await svc.RequestAsync(new(Guid.NewGuid(), para.Id, 0, null, RequestSource.Ward, false, null), "rn")).Errors);
        var (q, e) = await svc.RequestAsync(new(p.Id, para.Id, 20, "2 tablets four times a day", RequestSource.Discharge, false, null), "dr");
        Assert.Empty(e);
        Assert.Equal(("PH000001", store.Id), (q!.Number, q.LocationId));
        Assert.Contains("already has an open request", (await svc.RequestAsync(new(p.Id, para.Id, 5, null, RequestSource.Ward, false, null), "rn")).Errors.Single());
        var urgent = (await svc.RequestAsync(new(p2.Id, para.Id, 2, null, RequestSource.Theatre, true, null), "rn")).Request!;
        Assert.Equal([urgent.Id, q.Id], (await svc.QueueAsync()).Select(r => r.Id));

        Assert.Equal("A pharmacist must check this request first.", await svc.DispenseAsync(q.Id, null, "tech"));
        Assert.Equal("Say why the request is not approved.", await svc.CheckAsync(q.Id, false, null, "ph"));
        Assert.Null(await svc.CheckAsync(q.Id, true, "OK", "ph"));
        Assert.Equal("Only a new request can be checked.", await svc.CheckAsync(q.Id, true, null, "ph"));
        h.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Null(await svc.DispenseAsync(q.Id, null, "tech"));
        Assert.Equal(80, (await svc.StockAsync(store.Id)).Single(r => r.ItemId == para.Id).Quantity);
        Assert.Equal("Only a dispensed request can be collected.", await svc.CollectAsync(urgent.Id, "rn"));
        Assert.Null(await svc.CollectAsync(q.Id, "rn"));
        Assert.Equal(nameof(RequestStatus.Collected), (await svc.ForPatientAsync(p.Id)).Single().Status);

        // Controlled drug needs a witness to dispense; the register shows the patient.
        var cd = (await svc.RequestAsync(new(p.Id, oxy.Id, 5, null, RequestSource.Discharge, false, null), "dr")).Request!;
        Assert.Null(await svc.CheckAsync(cd.Id, true, null, "ph"));
        Assert.Contains("second person", await svc.DispenseAsync(cd.Id, null, "tech"));
        Assert.Null(await svc.DispenseAsync(cd.Id, W, "tech"));
        var reg = await svc.RegisterAsync(oxy.Id, store.Id, Today, Today);
        var line = reg[^1];
        Assert.Equal(("Dispense", 5, 5, "NGĀTAI, Aroha Mere", "PH000003"), (line.Kind, line.Out, line.Balance, line.Patient, line.Reference));

        // Not enough stock; cancelling needs a reason.
        var big = (await svc.RequestAsync(new(p.Id, para.Id, 500, null, RequestSource.Ward, false, null), "rn")).Request!;
        Assert.Null(await svc.CheckAsync(big.Id, true, null, "ph"));
        Assert.Equal("Not enough stock there: 80 available, 500 needed.", await svc.DispenseAsync(big.Id, null, "tech"));
        Assert.Equal(80, (await svc.QueueAsync()).Single(r => r.Id == big.Id).InStock);
        Assert.Equal("Say why the request is cancelled.", await svc.CancelAsync(big.Id, " ", "rn"));
        Assert.Null(await svc.CancelAsync(big.Id, "Changed to liquid", "rn"));

        // The urgent request is late after a quarter of the 120-minute target; turning the check off lets it be dispensed directly.
        h.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True((await svc.QueueAsync()).Single(r => r.Id == urgent.Id).Late);
        Assert.Empty(await svc.SaveSettingsAsync(new(90, false, 120), "admin"));
        Assert.Null(await svc.DispenseAsync(urgent.Id, null, "tech"));

        var stats = await svc.StatsAsync(Today, Today);
        Assert.Equal((4, 3, 0, 1, 1, 30, 1, 110), (stats.Requests, stats.Dispensed, stats.Rejected, stats.Cancelled, stats.Urgent, stats.MedianTurnaroundMinutes, stats.LateCount, stats.UnitsReceived));
        Assert.Equal("Paracetamol 500 mg", stats.TopItems[0].Key);

        Assert.Equal(1 + 1, await svc.MergeAsync(p.Id, p2.Id));
        Assert.Equal(4, (await svc.ForPatientAsync(p.Id)).Count);
    }

    [Fact]
    public async Task Items_locations_and_settings_are_checked()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<PharmacyService>();
        var (store, _, para, oxy) = await SetUpAsync(svc);
        Assert.Contains("already uses the code PARA500", (await svc.SaveItemAsync(new(null, "PARA500", "Other", null, null, "tablet", 1, false, 0, null, true), "admin")).Errors.Single());
        Assert.Contains("already uses the code PHARM", (await svc.SaveLocationAsync(new(null, "PHARM", "Other", LocationKind.Other, null, true), "admin")).Errors.Single());
        Assert.Empty(await svc.ReceiveAsync(new(oxy.Id, store.Id, "O1", Today.AddDays(300), 10, null, W), "ph"));
        Assert.Contains("cannot be changed to not controlled", (await svc.SaveItemAsync(new(oxy.Id, "OXY5", "Oxycodone", null, "5 mg", "capsule", 20, false, 0, null, true), "admin")).Errors.Single());
        Assert.Contains("before closing", (await svc.SaveLocationAsync(new(store.Id, "PHARM", "Pharmacy store", LocationKind.Pharmacy, null, false), "admin")).Errors.Single());
        Assert.Equal(2, (await svc.SaveSettingsAsync(new(0, true, 5), "admin")).Count);
        Assert.Empty(await svc.SaveSettingsAsync(new(30, true, 60), "admin"));
        Assert.Equal((30, 60), ((await svc.SettingsAsync()).ExpiryWarnDays, (await svc.SettingsAsync()).TurnaroundMinutes));
        Assert.Contains(await svc.StockAsync(store.Id), r => r.ItemId == para.Id && r.Quantity == 0 && r.BelowReorder);
    }
}
