using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Revenue;

namespace BrightPAS.Modules.Tests;

/// <summary>0.60.0 Revenue cycle: country rules (NPI, ICD-10, CPT, MBS, provider numbers, national member numbers), claim files (837P, AU Medicare,
/// CSV), remittances (835 and CSV), denials, resubmission, appeal, write-off, ageing and merge. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class RevenueTests
{
    [Fact]
    public void Country_rules_catch_bad_claims()
    {
        Assert.True(ClaimFiles.IsNpi("1234567893"));
        Assert.False(ClaimFiles.IsNpi("1234567890"));
        Assert.True(ClaimFiles.IsIcd10("K63.5"));
        Assert.False(ClaimFiles.IsIcd10("63.5"));
        var us = new RcmPayer { Code = "US", Name = "Plan", Country = "US", Format = ClaimFormat.UsX12837P, MemberIsNationalId = true };
        var cpt = new RcmFee { Country = "US", CodeSystem = "CPT", Code = "45378", Description = "Colonoscopy", Currency = "USD" };
        var bad = new RcmFee { Country = "US", CodeSystem = "CPT", Code = "4537", Description = "Bad", Currency = "USD" };
        Assert.Empty(ClaimFiles.Check(us, "1EG4-TE5-MK73", ["K63.5"], [(cpt, "1234567893")]));
        var p = ClaimFiles.Check(us, "12345", [], [(bad, "1234567890")]);
        Assert.Equal(4, p.Count);
        Assert.Contains(p, x => x.StartsWith("Member number:", StringComparison.Ordinal));
        Assert.Contains("At least one ICD-10-CM diagnosis is needed.", p);
        var au = new RcmPayer { Code = "AU", Name = "Medicare", Country = "AU", Format = ClaimFormat.AuMedicare, MemberIsNationalId = true };
        var mbs = new RcmFee { Country = "AU", CodeSystem = "MBS", Code = "32222", Description = "Colonoscopy", Currency = "AUD" };
        Assert.Empty(ClaimFiles.Check(au, "2123 45670 1", [], [(mbs, "2426741A")]));
        Assert.Equal(2, ClaimFiles.Check(au, "2123 45679 1", [], [(mbs, "24267")]).Count);
        Assert.Equal("Not considered medically necessary", ClaimFiles.DenialText("CO-50"));
    }

    [Fact]
    public void Remittance_835_and_csv_are_read()
    {
        const string X835 = "ISA*00*          *00*          *ZZ*PAYER          *ZZ*PROV           *261109*0900*^*00501*000000001*0*P*:~GS*HP*PAYER*PROV*20261109*0900*1*X*005010X221A1~ST*835*0001~" +
            "CLP*CL000001*1*970*900*0*MB*123~CAS*CO*45*70~CLP*CL000002*4*700*0*0*MB*124~CAS*CO*50*700~CLP*CL000003*2*100*60*40*MB*125~CAS*PR*1*40~SE*9*0001~GE*1*1~IEA*1*000000001~";
        var (items, problems) = ClaimFiles.ReadRemittance(X835);
        Assert.Empty(problems);
        Assert.Equal(3, items.Count);
        Assert.Equal(new Remit("CL000001", 900, 70, null, false), items[0]);
        Assert.Equal(new Remit("CL000002", 0, 700, "CO-50", true), items[1]);
        Assert.Equal((60m, 0m, (string?)null), (items[2].Paid, items[2].Adjusted, items[2].DenialCode));
        var (csv, p2) = ClaimFiles.ReadRemittance("claim,paid,code\nCL000004,0,co-97\nbad line");
        Assert.Equal(new Remit("CL000004", 0, 0, "CO-97", true), csv.Single());
        Assert.Single(p2);
    }

    [Fact]
    public async Task Charges_become_claims_files_remittances_and_denials_are_worked()
    {
        await using var h = new ModulesHost();
        var p = await h.PatientAsync();
        await using var scope = h.Scope();
        var svc = scope.ServiceProvider.GetRequiredService<RevenueService>();
        Assert.Contains("payer ID", (await svc.SavePayerAsync(new(null, "us", "Plan", "US", PayerKind.Insurer, ClaimFormat.UsX12837P, null, 90, false, true), "admin")).Errors.Single());
        Assert.Contains("for Australian payers", (await svc.SavePayerAsync(new(null, "x", "Plan", "US", PayerKind.Insurer, ClaimFormat.AuMedicare, null, 90, false, true), "admin")).Errors.Single());
        var (us, _) = await svc.SavePayerAsync(new(null, "us", "Demo Plan", "US", PayerKind.Government, ClaimFormat.UsX12837P, "DEMO01", 90, true, true), "admin");
        var (au, _) = await svc.SavePayerAsync(new(null, "au", "Medicare AU", "AU", PayerKind.Government, ClaimFormat.AuMedicare, null, 730, true, true), "admin");
        var (visit, _) = await svc.SaveFeeAsync(new(null, "US", "CPT", "99213", "Office visit", 120m, "usd", true), "admin");
        var (colon, _) = await svc.SaveFeeAsync(new(null, "US", "CPT", "45378", "Colonoscopy", 850m, "USD", true), "admin");
        var (mbs, _) = await svc.SaveFeeAsync(new(null, "AU", "MBS", "32222", "Colonoscopy", 371.55m, "AUD", true), "admin");
        Assert.Equal("USD", visit!.Currency);

        var today = new DateOnly(2026, 11, 9);
        Assert.Contains("is for US", (await svc.AddChargeAsync(new(p.Id, au!.Id, visit.Id, today, 1, null, null, null, null), "fin")).Errors.Single());
        Assert.Contains("future", (await svc.AddChargeAsync(new(p.Id, us!.Id, visit.Id, today.AddDays(1), 1, null, null, null, null), "fin")).Errors.Single());
        Assert.Contains("not an ICD-10", (await svc.AddChargeAsync(new(p.Id, us.Id, visit.Id, today, 1, "123", null, null, null), "fin")).Errors.Single());
        Assert.Empty((await svc.AddChargeAsync(new(p.Id, us.Id, visit.Id, today.AddDays(-80), 1, "k63.5", "Dr P", "1234567893", "1EG4-TE5-MK73"), "fin")).Errors);
        Assert.Empty((await svc.AddChargeAsync(new(p.Id, us.Id, colon!.Id, today.AddDays(-80), 1, "K63.5 Z12.11", "Dr P", "1234567893", "1EG4-TE5-MK73"), "fin")).Errors);
        Assert.Empty((await svc.AddChargeAsync(new(p.Id, au.Id, mbs!.Id, today, 2, null, "Dr P", "2426741A", "2123456701"), "fin")).Errors);
        var charges = await svc.ChargesAsync(true);
        Assert.Equal(3, charges.Count);
        Assert.Equal((10, true), (charges[0].FilingDaysLeft, charges[0].FilingWarning));
        Assert.Equal(743.10m, charges.Single(c => c.Country == "AU").Amount);

        Assert.Equal(2, await svc.MakeClaimsAsync(null, "fin"));
        Assert.Contains("billing NPI", (await svc.SubmitAsync(us.Id, "fin")).Problems[0]);
        Assert.Empty(await svc.SaveSettingsAsync(new("Demo Clinic", "1234567893", "12-3456789", 14), "admin"));
        var sent = await svc.SubmitAsync(us.Id, "fin");
        Assert.True(sent.Problems.Count == 0, string.Join(" | ", sent.Problems));
        Assert.Equal((1, 970m, "B000001.837"), (sent.Batch!.Claims, sent.Batch.Total, sent.Batch.FileName));
        var file = (await svc.BatchFileAsync(sent.Batch.Id))!.Content;
        var segs = file.Split("~\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(106, segs[0].Length + 1);
        Assert.Contains("CLM*CL000001*970.00***11:B:1*Y*A*Y*Y", segs);
        Assert.Contains("HI*ABK:K635*ABF:Z1211", segs);
        Assert.Contains("NM1*IL*1*NGĀTAI*AROHA MERE****MI*1EG4TE5MK73", segs);
        var st = Array.FindIndex(segs, s => s.StartsWith("ST*", StringComparison.Ordinal));
        var se = Array.FindIndex(segs, s => s.StartsWith("SE*", StringComparison.Ordinal));
        Assert.Equal($"SE*{se - st + 1}*0001", segs[se]);
        var auSent = await svc.SubmitAsync(au.Id, "fin");
        Assert.StartsWith("Claim,Service date,Medicare number", (await svc.BatchFileAsync(auSent.Batch!.Id))!.Content, StringComparison.Ordinal);
        Assert.Contains("2123456701", (await svc.BatchFileAsync(auSent.Batch.Id))!.Content, StringComparison.Ordinal);

        var r = await svc.RemittanceAsync("CL000001,0,CO-50\nCL000002,743.10,\nCL000009,1,", "fin");
        Assert.Equal((1, 0, 1), (r.Paid, r.PartPaid, r.Denied));
        Assert.Single(r.Problems);
        var denied = (await svc.ClaimsAsync("denied")).Single();
        Assert.Equal(("CO-50", "Not considered medically necessary"), (denied.DenialCode, denied.DenialText));

        Assert.Contains("Say why", await svc.AppealAsync(denied.Id, null, "fin"));
        Assert.Null(await svc.ResubmitAsync(denied.Id, new(null, "K63.5, K57.30", "Added diverticulosis"), "fin"));
        Assert.Equal("Draft", (await svc.ClaimsAsync("draft")).Single().Status);
        var again = await svc.SubmitAsync(us.Id, "fin");
        Assert.Equal(1, again.Batch!.Claims);
        await svc.RemittanceAsync("CL000001,600,CO-45", "fin");
        var part = (await svc.ClaimsAsync("submitted")).Single();
        Assert.Equal(("PartPaid", 370m), (part.Status, part.Outstanding));
        Assert.Null(await svc.AppealAsync(part.Id, "Fee schedule applied wrongly", "fin"));
        var stats = await svc.StatsAsync(today.AddDays(-1), today);
        Assert.Equal(370m, stats.Outstanding);
        Assert.Equal(370m, stats.Ageing.Single().Days0To30);
        Assert.Null(await svc.CloseAsync(part.Id, true, "Over the fee schedule – patient agreed", "fin"));
        Assert.Equal("PatientPays", (await svc.ClaimsAsync("closed")).Single(c => c.Id == part.Id).Status);
        Assert.Equal(2, (await svc.ClaimsAsync("closed")).Count);

        var other = await h.PatientAsync("Second", "Person", nhi: null);
        Assert.Equal(5, await svc.MergeAsync(other.Id, p.Id));
    }
}
