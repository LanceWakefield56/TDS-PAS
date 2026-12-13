using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Services;

namespace BrightPAS.Modules.Tests;

/// <summary>0.65.0 Supply and support services. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class ServicesTests
{
    [Fact]
    public async Task Ward_count_tops_up_to_par_then_central_store_picks_and_delivers()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<SupplyService>();
        Assert.True(SupplyService.GtinOk("9400000000016"));
        Assert.False(SupplyService.GtinOk("9400000000017"));
        var central = (await svc.SaveStoreAsync(new(null, "central", "Central store", true, true), "admin")).Store!;
        Assert.Equal("CENTRAL", central.Code);
        Assert.Contains("already a central store", (await svc.SaveStoreAsync(new(null, "C2", "Another", true, true), "admin")).Errors.Single());
        var ward = (await svc.SaveStoreAsync(new(null, "W1", "Ward 1", false, true), "admin")).Store!;
        var (added, updated, errors) = await svc.ImportItemsAsync("code,name,unit,gtin,unit_cost\nGLV,Gloves,box,9400000000016,9.50\nSYR,Syringe,each,,0.20\nBAD,Bad barcode,each,123,1", "admin");
        Assert.Equal((2, 0), (added, updated));
        Assert.Contains("barcode", Assert.Single(errors));
        var items = (await svc.ItemsAsync()).ToDictionary(i => i.Code);
        Assert.Empty(await svc.SetParAsync(new(ward.Id, items["GLV"].Id, 4), "admin"));
        Assert.Empty(await svc.SetParAsync(new(ward.Id, items["SYR"].Id, 50), "admin"));

        Assert.Contains("doesn't order from itself", (await svc.RequestAsync(new(central.Id, [new(items["GLV"].Id, 1)], null), "nurse")).Errors.Single());
        var (req, e) = await svc.CountAsync(ward.Id, [new(items["GLV"].Id, 1), new(items["SYR"].Id, 60)], true, "nurse");
        Assert.Empty(e);
        Assert.NotNull(req);
        Assert.Equal("RQ-000001", req.Number);
        var row = Assert.Single(await svc.RequisitionsAsync(ward.Id, true));
        var line = Assert.Single(row.Lines); // only gloves are below par
        Assert.Equal(3, line.Quantity);
        Assert.Equal(28.50m, row.Cost);

        Assert.Contains("RQ-000001,Ward 1,GLV,Gloves,box,3", await svc.PickListCsvAsync(), StringComparison.Ordinal);
        Assert.Contains("must be picked", await svc.DeliverAsync(req.Id, "store"));
        Assert.Contains("up to twice", await svc.PickAsync(req.Id, [new(line.Id, 9)], "store"));
        Assert.Null(await svc.PickAsync(req.Id, [new(line.Id, 2)], "store"));
        Assert.Null(await svc.DeliverAsync(req.Id, "store"));
        var pars = (await svc.ParsAsync(ward.Id)).ToDictionary(p => p.Code);
        Assert.Equal(3, pars["GLV"].OnHand);
        Assert.Equal(1, pars["GLV"].Short);
        Assert.Empty(await svc.RequisitionsAsync(ward.Id, true));

        var (none, _) = await svc.CountAsync(ward.Id, [new(items["GLV"].Id, 4)], true, "nurse");
        Assert.Null(none); // nothing below par, no requisition
        var (r2, _) = await svc.RequestAsync(new(ward.Id, [new(items["SYR"].Id, 10)], null), "nurse");
        Assert.Contains("Say why", await svc.CancelAsync(r2!.Id, " ", "nurse"));
        Assert.Null(await svc.CancelAsync(r2.Id, "Ordered twice", "nurse"));
    }

    [Fact]
    public async Task Jobs_record_response_times_diets_replace_and_transport_moves_in_order()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        var dup = await h.PatientAsync("Dup", "Licate", nhi: null);
        await using var scope = h.Scope();
        var jobs = scope.ServiceProvider.GetRequiredService<JobService>();
        Assert.Equal(3, (await jobs.RequestAsync(new(JobKind.Porter, null, " ", null, "Teleport", null, JobPriority.Routine), "nurse")).Errors.Count);
        var (j1, _) = await jobs.RequestAsync(new(JobKind.Porter, p.Id, "Ward 1", "X-ray", "Wheelchair", null, JobPriority.Routine), "nurse");
        Assert.Equal("PT-000001", j1!.Number);
        var (j2, _) = await jobs.RequestAsync(new(JobKind.Cleaning, null, "Bay 2", null, "Spill", null, JobPriority.Urgent), "nurse");
        Assert.Equal("CL-000002", j2!.Number);
        h.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Null(await jobs.AssignAsync(j1.Id, "Sione", "support"));
        Assert.Null(await jobs.StartAsync(j1.Id, "support"));
        h.Clock.Advance(TimeSpan.FromMinutes(70));
        Assert.Null((await jobs.DoneAsync(j1.Id, "support")).Error);
        Assert.Contains("already done", (await jobs.DoneAsync(j1.Id, "support")).Error);
        var open = Assert.Single(await jobs.ListAsync(null, true));
        Assert.Equal(80, open.WaitMinutes);
        Assert.True(open.OverTarget); // cleaning target 60 min
        var stats = (await jobs.StatsAsync(h.Clock.GetUtcNow().AddDays(-1), h.Clock.GetUtcNow())).ToDictionary(s => s.Kind);
        Assert.Equal(10, stats["Porter"].MedianResponseMinutes);
        Assert.Equal(80, stats["Porter"].MedianTotalMinutes);
        Assert.Equal(100, stats["Porter"].WithinTargetPercent);
        Assert.Equal(1, stats["Cleaning"].Open);
        Assert.Equal(15, JobService.Median([10, 20]));

        var diets = scope.ServiceProvider.GetRequiredService<DietService>();
        Assert.Equal(2, (await diets.OrderAsync(new(p.Id, "Chips only", 9, null, null, null, "Ward 1", null), "nurse")).Errors.Count);
        Assert.Empty((await diets.OrderAsync(new(p.Id, "Normal", null, null, null, null, "Ward 1", "B1"), "nurse")).Errors);
        Assert.Empty((await diets.OrderAsync(new(p.Id, "Soft", 6, 2, "Peanuts", null, "Ward 1", "B1"), "nurse")).Errors);
        var d = Assert.Single(await diets.CurrentAsync("Ward 1"));
        Assert.Equal("Soft and bite-sized (6)", d.Food);
        Assert.Equal("Mildly thick (2)", d.Drink);
        Assert.Equal(2, (await diets.ForPatientAsync(p.Id)).Count);
        Assert.Contains("Soft,1", await diets.MealListCsvAsync(null), StringComparison.Ordinal);

        var tr = scope.ServiceProvider.GetRequiredService<TransportService>();
        var pickup = h.Clock.GetUtcNow().AddHours(2);
        Assert.Contains("Choose needs from the list.", (await tr.RequestAsync(new(p.Id, "Ward 1", "Home", TransportMode.Taxi, "Jetpack", pickup, null), "nurse")).Errors);
        var (t, _) = await tr.RequestAsync(new(p.Id, "Ward 1", "Home", TransportMode.PatientTransport, "Wheelchair, Escort, Wheelchair", pickup, null), "nurse");
        Assert.Equal("Wheelchair, Escort", t!.Needs);
        Assert.Contains("must be booked", await tr.MoveAsync(t.Id, TransportStatus.Collected, "nurse"));
        Assert.Contains("Say who", await tr.BookAsync(t.Id, new(null, null), "nurse"));
        Assert.Null(await tr.BookAsync(t.Id, new("St John", "PT-1"), "nurse"));
        Assert.Contains("must be collected", await tr.MoveAsync(t.Id, TransportStatus.Arrived, "nurse"));
        Assert.Null(await tr.MoveAsync(t.Id, TransportStatus.Collected, "nurse"));
        Assert.Null(await tr.MoveAsync(t.Id, TransportStatus.Arrived, "nurse"));
        Assert.Empty(await tr.ListAsync(true));

        Assert.Contains("Choose the patient or give the name the crew gave.", (await tr.ArriveAsync(new(null, null, "St John", null, h.Clock.GetUtcNow(), "ISBAR"), "nurse")).Errors);
        var (ho, _) = await tr.ArriveAsync(new(null, "Unknown man", "St John", "INC1", h.Clock.GetUtcNow().AddMinutes(-10), "I: fall. S: hip pain."), "nurse");
        h.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.True(Assert.Single(await tr.HandoversAsync(true)).OverTarget);
        Assert.Null(await tr.HandedOverAsync(ho!.Id, dup.Id, "nurse"));
        var done = Assert.Single(await tr.HandoversAsync(false));
        Assert.Equal(40, done.Minutes);
        Assert.Equal(dup.Id, done.Patient!.Id);

        // Patient merge moves everything to the survivor.
        var db = scope.ServiceProvider.GetRequiredService<SvcDbContext>();
        Assert.Equal(1, await TransportService.MergeAsync(db, p.Id, dup.Id, default));
        Assert.Equal(p.Id, (await db.Handovers.AsNoTracking().SingleAsync()).PatientId);
    }
}
