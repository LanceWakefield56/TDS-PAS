using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Smart;

namespace BrightPAS.Modules.Tests;

/// <summary>0.83.0 AI and devices. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class SmartTests
{
    private static readonly RecordFact[] Facts =
    [
        new(1, "Allergy", new DateOnly(2025, 3, 1), "Allergy: Penicillin – rash (Critical)"),
        new(2, "Medicine", new DateOnly(2026, 11, 1), "Metformin 500 mg oral twice daily for diabetes"),
        new(3, "Result", new DateOnly(2026, 11, 2), "HbA1c: HbA1c 71 mmol/mol H (abnormal)"),
        new(4, "Procedure", new DateOnly(2026, 6, 5), "Laparoscopic cholecystectomy (Completed)"),
    ];

    [Fact]
    public async Task Built_in_assistant_quotes_the_record_with_sources_and_only_the_asker_decides()
    {
        var summary = AiAssistantService.BuiltInSummary(Facts);
        Assert.Contains("Penicillin", summary, StringComparison.Ordinal);
        Assert.Contains("[3]", summary, StringComparison.Ordinal);
        Assert.Contains("[1]", AiAssistantService.BuiltInAnswer("Any allergies?", Facts), StringComparison.Ordinal);
        Assert.DoesNotContain("[4]", AiAssistantService.BuiltInAnswer("What medicines is she on?", Facts), StringComparison.Ordinal);
        Assert.StartsWith("I couldn't find", AiAssistantService.BuiltInAnswer("Smoking history?", Facts), StringComparison.Ordinal);
        var orders = AiAssistantService.BuiltInOrders("FBC, chest x-ray, unicorn scan", [new("FBC", "Full blood count"), new("CXR", "Chest x-ray")]);
        Assert.Contains("Full blood count (FBC)", orders, StringComparison.Ordinal);
        Assert.Contains("Chest x-ray (CXR)", orders, StringComparison.Ordinal);
        Assert.Contains("Not found in the order list: unicorn scan", orders, StringComparison.Ordinal);

        // A model's made-up citation is removed and the unsupported line is counted.
        var (answer, sources, unsupported) = AiAssistantService.Check("- On metformin [2]\n- Had a stroke [99]", Facts, AssistKind.Question);
        Assert.DoesNotContain("[99]", answer, StringComparison.Ordinal);
        Assert.Single(sources);
        Assert.Equal(1, unsupported);

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AiAssistantService>();
        Assert.Contains("privacy assessment", (await svc.SaveSettingsAsync(new(AssistMode.Cloud, "https://api.anthropic.com", "claude", null, null, true, true, true, true), "admin"))[0], StringComparison.Ordinal);
        var (r, errors) = await svc.AskAsync(new(p.Id, AssistKind.Summary, null), Facts, [], "drjones");
        Assert.Empty(errors);
        Assert.Equal("AI000001", r!.Number);
        Assert.Equal("Built-in (no AI)", r.Engine);
        Assert.Contains("1|Allergy|", r.Sources, StringComparison.Ordinal);
        Assert.Equal("Only the person who asked can accept or reject this draft.", (await svc.DecideAsync(r.Id, new(true, null, null), "nurse"))[0]);
        Assert.Contains("Say why", (await svc.DecideAsync(r.Id, new(false, null, null), "drjones"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.DecideAsync(r.Id, new(true, "Edited summary", null), "drjones"));
        Assert.Equal(AssistStatus.Accepted, (await svc.ForPatientAsync(p.Id)).Single().Status);

        Assert.Empty(await svc.SaveSettingsAsync(new(AssistMode.BuiltIn, null, null, null, null, true, false, true, true), "admin"));
        Assert.Contains("switched off", (await svc.AskAsync(new(p.Id, AssistKind.Question, "Allergies?"), Facts, [], "drjones")).Errors[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pump_orders_work_out_the_rate_respect_limits_and_flag_a_different_rate_from_the_pump()
    {
        // Noradrenaline 4 mg in 50 mL = 80 mcg/mL; 0.1 mcg/kg/min for 70 kg = 0.1*70*60/80 = 5.25 mL/h.
        Assert.Equal(5.25m, PumpService.Rate(DoseUnit.McgPerKgPerMin, 80m, 0.1m, 70m));
        Assert.Equal(5m, PumpService.Rate(DoseUnit.UnitsPerHour, 1m, 5m, null));
        Assert.Null(PumpService.Rate(DoseUnit.McgPerKgPerMin, 80m, 0.1m, null));

        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<PumpService>();
        Assert.Empty(await svc.SaveDrugAsync(new(null, "Noradrenaline", "ICU", 80m, "4 mg in 50 mL", DoseUnit.McgPerKgPerMin, 0.02m, 0.5m, 0.01m, 1m, true), "pharm"));
        Assert.Contains("soft maximum", (await svc.SaveDrugAsync(new(null, "X", "ICU", 1m, "1", DoseUnit.MgPerHour, null, 5m, null, 2m, true), "pharm"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.SavePumpAsync(new(null, "PUMP-001", "Alaris", "ICU", "Bed 3", true), "pharm"));
        var drug = (await svc.LibraryAsync(false)).Single();

        Assert.Contains("hard limit", (await svc.OrderAsync(new(p.Id, drug.Id, 1.5m, 70m, 50m, "ICU", null, null), "drjones")).Errors[0], StringComparison.Ordinal);
        var soft = await svc.OrderAsync(new(p.Id, drug.Id, 0.7m, 70m, 50m, "ICU", "Septic shock", "drjones"), "drjones");
        Assert.Contains("someone else", soft.Errors[0], StringComparison.Ordinal);
        var (o, errors) = await svc.OrderAsync(new(p.Id, drug.Id, 0.1m, 70m, 50m, "ICU", null, null), "drjones");
        Assert.Empty(errors);
        Assert.Equal("PO000001", o!.Number);
        Assert.Equal(5.25m, o.RateMlPerHour);

        var (msg, sendErrors) = await svc.SendAsync(o.Id, "PUMP-001", "nurse");
        Assert.Empty(sendErrors);
        Assert.Contains("RGV^O15", msg, StringComparison.Ordinal);
        Assert.Contains("|5.25|mL/h", msg, StringComparison.Ordinal);

        var (read, mismatches, importErrors) = await svc.ImportEventsAsync("serial,time,event,rate,volume,message\nPUMP-001,2026-11-08T20:05:00Z,start,5.25,0,\nPUMP-001,2026-11-08T20:30:00Z,rate,8,2.2,\nNOPE,2026-11-08T20:30:00Z,start,1,0,", "feed");
        Assert.Equal(2, read);
        Assert.Equal(1, mismatches);
        Assert.Single(importErrors);
        var now = (await svc.OrdersAsync(p.Id, true)).Single();
        Assert.Equal(PumpOrderStatus.Running, now.Status);
        Assert.Equal(2.2m, now.VolumeInfused);
        Assert.Contains("not yet sent", (await svc.EndAsync(o.Id, PumpOrderStatus.Cancelled, "nurse"))[0], StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await svc.EndAsync(o.Id, PumpOrderStatus.Stopped, "nurse"));
    }

    [Fact]
    public async Task Alarms_go_to_the_most_specific_rule_and_escalate_when_nobody_answers()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<AlarmService>();
        Assert.Empty(await svc.SaveRuleAsync(new(null, "All nurse calls", AlarmSource.NurseCall, null, null, AlarmPriority.Medium, "Nurse", null, null, 60, true), "admin"));
        Assert.Empty(await svc.SaveRuleAsync(new(null, "Surgical emergencies", AlarmSource.NurseCall, "Emergency", "Surgical ward", AlarmPriority.High, "user:nurse", "user:nurse2", "Anaesthetist", 30, true), "admin"));

        var (general, _) = await svc.RaiseAsync(new(AlarmSource.NurseCall, "Call", "Medical ward", "Bed 2", null, null, null, null), "feed");
        Assert.Equal("Nurse", general!.SentTo);
        var (em, _) = await svc.RaiseAsync(new(AlarmSource.NurseCall, "Emergency", "Surgical ward", "Bed 5", null, null, "Emergency call", null), "feed");
        Assert.Equal("user:nurse", em!.SentTo);
        Assert.Equal(AlarmPriority.High, em.Priority);
        var (none, _) = await svc.RaiseAsync(new(AlarmSource.Monitor, "SpO2 low", "ICU", "Bed 1", null, null, null, null), "feed");
        Assert.Equal(AlarmStatus.NoRoute, none!.Status);

        Assert.Single(await svc.MineAsync("nurse", ["Nurse"]).ContinueWith(t => t.Result.Where(a => a.Id == em.Id).ToList()));
        h.Clock.Advance(TimeSpan.FromSeconds(31));
        Assert.Equal(1, await svc.EscalateDueAsync());
        Assert.Contains(await svc.MineAsync("nurse2", []), a => a.Id == em.Id);
        h.Clock.Advance(TimeSpan.FromSeconds(31));
        Assert.Equal(1, await svc.EscalateDueAsync()); // emergency → anaesthetist; the general call has no second person so it stays
        Assert.Equal(3, (await svc.DeliveriesAsync(em.Id)).Count);
        Assert.Empty(await svc.AckAsync(em.Id, "anaes"));
        Assert.Contains("already answered", (await svc.AckAsync(em.Id, "nurse"))[0], StringComparison.Ordinal);
        h.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(0, await svc.EscalateDueAsync());
        var stats = await svc.StatsAsync(new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 9));
        Assert.Equal(1, stats.Single(s => s.Priority == "High").Escalated);
    }

    [Fact]
    public async Task Cabinet_overrides_waste_and_counts_need_the_right_checks_and_files_are_read_once()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<CabinetService>();
        Assert.Empty(await svc.SaveCabinetAsync(new(null, "SURG-1", "Surgical ward", CabinetVendor.Omnicell, false, true), "pharm"));
        var cab = (await svc.CabinetsAsync()).Single();
        Assert.Empty(await svc.SavePocketAsync(new(null, cab.Id, "A1", "Morphine 10 mg/mL", true, 10, 10), "pharm"));
        Assert.Empty(await svc.SavePocketAsync(new(null, cab.Id, "B1", "Paracetamol 500 mg", false, 50, 20), "pharm"));
        var pockets = await svc.PocketsAsync(cab.Id);
        var morphine = pockets.Single(x => x.Pocket == "A1");

        Assert.Contains("choose the patient", (await svc.RecordAsync(new(morphine.Id, CabinetAction.Remove, 1, null, false, null, null, null), "nurse")).Errors[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("needs a reason", (await svc.RecordAsync(new(morphine.Id, CabinetAction.Remove, 1, p.Id, true, null, null, null), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Empty((await svc.RecordAsync(new(morphine.Id, CabinetAction.Remove, 1, p.Id, true, "Severe pain, pharmacy closed", null, null), "nurse")).Errors);
        Assert.Contains("someone else", (await svc.RecordAsync(new(morphine.Id, CabinetAction.Waste, 1, p.Id, false, null, "nurse", null), "nurse")).Errors[0], StringComparison.Ordinal);
        Assert.Empty((await svc.RecordAsync(new(morphine.Id, CabinetAction.Waste, 1, p.Id, false, null, "nurse2", null), "nurse")).Errors);
        var (count, _) = await svc.RecordAsync(new(morphine.Id, CabinetAction.Count, 0, null, false, null, null, 8), "nurse2");
        Assert.Equal(9, count!.Expected);
        Assert.Equal(2, (await svc.ExceptionsAsync()).Count); // the override and the count that didn't match
        Assert.Contains("Someone other", (await svc.ReviewAsync(count.Id, "Found", "nurse2"))[0], StringComparison.Ordinal);
        Assert.Empty(await svc.ReviewAsync(count.Id, "Ampoule broken, incident logged", "pharm"));

        var csv = "reference,time,cabinet,pocket,action,quantity,patient,user,witness,override,reason,counted\n" +
            $"OC-1,2026-11-08T21:00:00Z,SURG-1,B1,remove,2,{p.Mrn},nurse,,no,,\nOC-2,2026-11-08T21:05:00Z,SURG-1,B1,refill,40,,tech,,no,,\nOC-3,2026-11-08T21:06:00Z,SURG-1,Z9,remove,1,,nurse,,no,,";
        var (read, skipped, errors) = await svc.ImportAsync(csv, "pharm");
        Assert.Equal((2, 0), (read, skipped));
        Assert.Single(errors);
        Assert.Equal((0, 2), ((await svc.ImportAsync(csv, "pharm")).Read, (await svc.ImportAsync(csv, "pharm")).Skipped));
        Assert.Equal(58, (await svc.PocketsAsync(cab.Id)).Single(x => x.Pocket == "B1").Stock);
        Assert.Single(await svc.RefillAsync(cab.Id)); // morphine 8 < par 10
    }
}
