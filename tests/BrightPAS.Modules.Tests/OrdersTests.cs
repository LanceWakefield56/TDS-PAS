using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Orders;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.69.0 Orders and decision support: the scoring rules, order sets and orders, pathways with variances, assessments and alerts.</summary>
public sealed class OrdersTests
{
    private static Dictionary<string, string> A(params string[] kv) => kv.Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);

    [Fact]
    public void Rules_score_vte_falls_sepsis_and_lace()
    {
        Assert.Equal(RiskLevel.Low, DecisionRules.Score(AssessmentKind.Vte, A()).Level);
        var vte = DecisionRules.Score(AssessmentKind.Vte, A("age60=true", "obese=true", "longSurgery=true"));
        Assert.Equal((3, RiskLevel.High, true), (vte.Score, vte.Level, vte.Alert));
        Assert.Contains("drug prophylaxis", vte.Advice, StringComparison.Ordinal);
        var bleed = DecisionRules.Score(AssessmentKind.Vte, A("age60=true", "activeBleeding=true"));
        Assert.Equal((1, RiskLevel.Medium), (bleed.Score, bleed.Level));
        Assert.Contains("mechanical prophylaxis only", bleed.Advice, StringComparison.Ordinal);

        Assert.Equal(RiskLevel.Medium, DecisionRules.Score(AssessmentKind.Falls, A("age65=true")).Level);
        Assert.Equal(RiskLevel.High, DecisionRules.Score(AssessmentKind.Falls, A("age65=true", "fallen=true", "confused=true")).Level);

        Assert.Equal(RiskLevel.Low, DecisionRules.Score(AssessmentKind.Sepsis, A("respRate=30", "systolic=80")).Level); // no infection suspected
        var red = DecisionRules.Score(AssessmentKind.Sepsis, A("infection=true", "respRate=26", "systolic=88"));
        Assert.Equal((RiskLevel.High, 2, true), (red.Level, red.Score, red.Alert));
        Assert.Equal(RiskLevel.Medium, DecisionRules.Score(AssessmentKind.Sepsis, A("infection=true", "heartRate=105")).Level);
        Assert.Equal(RiskLevel.Low, DecisionRules.Score(AssessmentKind.Sepsis, A("infection=true", "heartRate=80", "temperature=37", "respRate=16", "systolic=125")).Level);

        // LACE: 5 days (4) + emergency (3) + Charlson 2 (2) + 6 ED visits (capped 4) = 13.
        var lace = DecisionRules.Score(AssessmentKind.Readmission, A("days=5", "acute=true", "charlson=2", "edVisits=6"));
        Assert.Equal((13, RiskLevel.High), (lace.Score, lace.Level));
        Assert.Equal(RiskLevel.Low, DecisionRules.Score(AssessmentKind.Readmission, A("days=0")).Level);

        Assert.Equal(2, DecisionRules.Problems(AssessmentKind.Readmission, A("days=lots", "bogus=1")).Count);
    }

    [Fact]
    public async Task Orders_sets_pathways_and_alerts_work_together()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var svc = sp.GetRequiredService<OrderService>();
        var ds = sp.GetRequiredService<DecisionService>();
        var pid = (await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Ordertest", "Rua", new DateOnly(1950, 2, 3), BirthSex.Male, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;

        Assert.Contains("Add at least one order to the set.", (await svc.SaveSetAsync(new(null, "Empty", null, null, true, []), "admin")).Errors);
        var (set, e) = await svc.SaveSetAsync(new(null, "Bloods", null, "Anaesthesia", true, [new(OrderKind.Lab, "na", "Sodium", null, true), new(OrderKind.Nursing, null, "Weigh", null, false)]), "admin");
        Assert.Empty(e);
        Assert.Equal("NA", set!.Items[0].Code);
        Assert.Contains("Another order set has that name.", (await svc.SaveSetAsync(new(null, "Bloods", null, null, true, [new(OrderKind.Lab, null, "X", null, true)]), "admin")).Errors);

        var (placed, e2) = await svc.PlaceAsync(new(pid, set.Id, [new(OrderKind.Lab, "NA", "Sodium", null, OrderPriority.Routine), new(OrderKind.Nursing, null, "Weigh", null, OrderPriority.Urgent)]), "nurse");
        Assert.Empty(e2);
        Assert.Equal(["OR000001", "OR000002"], placed.Select(o => o.Number));
        Assert.Equal(2, (await svc.OpenAsync(null)).Count);
        await svc.MarkSentAsync(placed[0].Id, "lis", Guid.NewGuid(), "LB000009", null);
        Assert.Single(await svc.OpenAsync(null));
        Assert.Contains("Say why the order is cancelled.", await svc.EndAsync(placed[1].Id, false, null, "nurse"));
        Assert.Empty(await svc.EndAsync(placed[1].Id, true, null, "nurse"));
        Assert.Contains("This order is already finished.", await svc.EndAsync(placed[1].Id, true, null, "nurse"));

        var (path, e3) = await svc.SavePathwayAsync(new(null, "Knee", null, true, [new(0, "Walk"), new(1, "Phone call")]), "admin");
        Assert.Empty(e3);
        var (pp, e4) = await svc.StartPathwayAsync(new(pid, path!.Id, null), "nurse");
        Assert.Empty(e4);
        Assert.Contains("The patient is already on this pathway.", (await svc.StartPathwayAsync(new(pid, path.Id, null), "nurse")).Errors);
        var walk = path.Steps.Single(s => s.Day == 0);
        Assert.Contains("Say why the step was not done as planned.", await svc.RecordStepAsync(pp!.Id, new(walk.Id, true, null), "nurse"));
        Assert.Empty(await svc.RecordStepAsync(pp.Id, new(walk.Id, true, "Dizzy, walked at 3 pm"), "nurse"));
        Assert.Contains("Patients are already on this pathway, so its steps can't change. Save it under a new name instead.",
            (await svc.SavePathwayAsync(new(path.Id, "Knee", null, true, [new(0, "Walk")]), "admin")).Errors);
        Assert.Single(await svc.PatientPathwaysAsync(pid));

        var pre = await ds.PrefillAsync(pid, AssessmentKind.Vte);
        Assert.Equal("true", pre["age60"]);
        var (a, alert, e5) = await ds.AssessAsync(new(pid, AssessmentKind.Vte, A("age60=true", "obese=true", "cancer=true")), "nurse");
        Assert.Empty(e5);
        Assert.Equal(RiskLevel.High, a!.Level);
        Assert.NotNull(alert);
        Assert.Single(await ds.OpenAlertsAsync(pid));
        Assert.Contains("Say what was done (or why not).", await ds.AcknowledgeAsync(alert!.Id, " ", "nurse"));
        Assert.Empty(await ds.AcknowledgeAsync(alert.Id, "Enoxaparin started", "nurse"));
        Assert.Empty(await ds.OpenAlertsAsync(pid));
        var latest = await ds.LatestAsync([pid]);
        Assert.Equal(RiskLevel.High, latest[pid][AssessmentKind.Vte].Level);

        Assert.Empty(await svc.SaveSettingsAsync(new(false, 12, true), "admin"));
        var (_, quiet, _) = await ds.AssessAsync(new(pid, AssessmentKind.Falls, A("age65=true", "fallen=true", "confused=true")), "nurse");
        Assert.Null(quiet); // alerts switched off
    }
}
