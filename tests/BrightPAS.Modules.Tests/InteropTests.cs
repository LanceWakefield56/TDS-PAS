using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Interop;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Tests;

/// <summary>0.75.0 Interoperability: terminology import/lookup/validate/translate/value sets, exchange documents, opt-outs and matching, openEHR compositions.</summary>
public sealed class InteropTests
{
    [Fact]
    public async Task Terminology_service()
    {
        Assert.Equal(["a", "b,c", "d\"e", ""], Csv.Split("a,\"b,c\",\"d\"\"e\","));
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var t = scope.ServiceProvider.GetRequiredService<TerminologyService>();
        Assert.NotEmpty((await t.SaveSystemAsync(new(null, "bad code!", "x", null, null, false), "admin")).Errors);
        Assert.Empty((await t.SaveSystemAsync(new(null, "local", "Local", null, null, true), "admin")).Errors);
        Assert.Empty((await t.SaveSystemAsync(new(null, "ICD10", "ICD", null, null, true), "admin")).Errors);
        Assert.Contains("There is already a code system LOCAL.", (await t.SaveSystemAsync(new(null, "LOCAL", "Again", null, null, false), "admin")).Errors);
        Assert.NotEmpty((await t.ImportConceptsAsync("LOCAL", "A,\nB,Fine", "admin")).Errors); // nothing loaded when any line is bad
        var r = await t.ImportConceptsAsync("LOCAL", "code,display,parent,active\nR,Root\nRESP,Respiratory,R\nASTH,Asthma,RESP,1\nOLD,Old code,RESP,0", "admin");
        Assert.Equal((4, 0), (r.Added, r.Updated));
        Assert.Equal((0, 1), ((await t.ImportConceptsAsync("LOCAL", "ASTH,Asthma (any),RESP", "admin")).Added, (await t.ImportConceptsAsync("LOCAL", "ASTH,Asthma (any),RESP", "admin")).Updated));
        Assert.Empty((await t.ImportConceptsAsync("ICD10", "J45,Asthma", "admin")).Errors);
        Assert.Equal(2, (await t.SearchAsync(null, "Asthma")).Count);
        Assert.Single(await t.SearchAsync("icd10", "asthma"));
        var look = (await t.LookupAsync("LOCAL", "ASTH"))!;
        Assert.Equal(["RESP", "R"], look.Ancestors.Select(a => a.Code));
        Assert.Equal(2, (await t.LookupAsync("LOCAL", "RESP"))!.Children.Count);
        Assert.Empty(await t.AddMapAsync(new("LOCAL", "ASTH", "ICD10", "J45", MapRelationship.Equivalent)));
        Assert.Contains("That map is already there.", await t.AddMapAsync(new("LOCAL", "ASTH", "ICD10", "J45", MapRelationship.Equivalent)));
        Assert.Equal("Asthma", Assert.Single(await t.TranslateAsync("LOCAL", "ASTH", "ICD10")).Display);
        Assert.NotEmpty((await t.SaveValueSetAsync(new(null, "Resp", null, ["LOCAL|NOPE"]), "admin")).Errors);
        Assert.Empty((await t.SaveValueSetAsync(new(null, "Resp", null, ["LOCAL|RESP"]), "admin")).Errors);
        Assert.True((await t.ValidateAsync("LOCAL", "ASTH", "Resp")).Valid); // under a member
        Assert.False((await t.ValidateAsync("LOCAL", "R", "Resp")).Valid);
        Assert.False((await t.ValidateAsync("LOCAL", "OLD", null)).Valid); // inactive
        Assert.False((await t.ValidateAsync("LOCAL", "ZZZ", null)).Valid);
        Assert.Single(await t.ExpandAsync("Resp"));
    }

    [Fact]
    public async Task Exchange_and_openehr()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var reg = sp.GetRequiredService<PatientService>();
        var p = (await reg.RegisterAsync(new PatientRegistration("Exchange", "Ana", new DateOnly(1980, 1, 2), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!;
        var x = sp.GetRequiredService<ExchangeService>();
        Assert.False((await x.SettingsAsync()).Enabled);
        Assert.Contains("The endpoint must be an https:// address.", await x.SaveSettingsAsync(new(ExchangeNetwork.NzHie, "http://x", false), "admin"));
        Assert.Contains("Set the endpoint before switching sending on.", await x.SaveSettingsAsync(new(ExchangeNetwork.NzHie, null, true), "admin"));
        var pr = new JsonObject { ["resourceType"] = "Patient", ["id"] = p.Id.ToString() };
        var (s, e) = await x.CreateShareAsync(p.Id, ShareKind.Summary, pr, [new("Alerts", ["Clinical: falls risk"]), new("Empty", [])], "nurse");
        Assert.Empty(e);
        Assert.Equal("File", s!.Destination);
        var doc = JsonNode.Parse(s.Document)!;
        Assert.Equal("document", doc["type"]!.GetValue<string>());
        var comp = doc["entry"]![0]!["resource"]!;
        Assert.Equal("Composition", comp["resourceType"]!.GetValue<string>());
        Assert.Equal(2, comp["section"]!.AsArray().Count); // allergies + alerts; empty sections left out
        Assert.Null(await x.SetOptOutAsync(p.Id, true, "Patient asked", "reception"));
        Assert.Contains("The patient has opted out of sharing their record.", (await x.CreateShareAsync(p.Id, ShareKind.Summary, pr, [], "nurse")).Errors);
        Assert.Null(await x.WithdrawAsync(s.Id, "nurse"));

        Assert.NotEmpty((await x.ReceiveAsync("not json", "GP", null, "reception")).Errors);
        Assert.NotEmpty((await x.ReceiveAsync("{\"resourceType\":\"Patient\"}", "GP", null, "reception")).Errors);
        var bundle = "{\"resourceType\":\"Bundle\",\"entry\":[{\"resource\":{\"resourceType\":\"Patient\",\"identifier\":[{\"system\":\"" + ExchangeService.NhiSystem + "\",\"value\":\"" + (p.Nhi ?? "NONE") + "\"}]}},"
            + "{\"resource\":{\"resourceType\":\"AllergyIntolerance\",\"code\":{\"text\":\"Latex\"},\"criticality\":\"high\"}}]}";
        var (rcv, _) = await x.ReceiveAsync(bundle, "GP", null, "reception");
        Assert.Contains("Allergy: Latex – high risk", rcv!.Summary);
        Assert.Null(rcv.PatientId); // no NHI on this test patient, so nothing matched
        Assert.Equal("Choose the patient first.", await x.ReviewAsync(rcv.Id, true, null, null, "nurse"));
        Assert.Null(await x.ReviewAsync(rcv.Id, true, p.Id, "Read", "nurse"));
        Assert.Equal("Already reviewed.", await x.ReviewAsync(rcv.Id, false, null, null, "nurse"));
        Assert.Empty(await x.InboxAsync(false));

        var ehr = sp.GetRequiredService<OpenEhrService>();
        var (c1, _) = await ehr.AllergyListAsync(p.Id, "dr");
        Assert.Contains("No known allergies", c1!.Json);
        var id1 = (await ehr.EhrAsync(p.Id, false))!.EhrId;
        Assert.NotEmpty((await ehr.VitalsAsync(p.Id, [], "nurse")).Errors);
        var (c2, _) = await ehr.VitalsAsync(p.Id, [new("SpO2", 95, h.Clock.GetUtcNow()), new("HeartRate", 80, h.Clock.GetUtcNow()), new("Mood", 1, h.Clock.GetUtcNow())], "nurse");
        Assert.Contains("vital_signs/pulse_oximetry:0/any_event:0/spo|numerator", c2!.Json);
        Assert.Contains("vital_signs/pulse_heart_beat:0/any_event:0/rate|magnitude", c2.Json);
        Assert.Equal(id1, (await ehr.EhrAsync(p.Id, true))!.EhrId); // one EHR per patient
        Assert.Equal(2, (await ehr.CompositionsAsync(p.Id)).Count);
        await ehr.MarkAsync(c2.Id, null, "Refused");
        Assert.Equal(CompositionStatus.Failed, (await ehr.CompositionAsync(c2.Id))!.Status);
    }
}
