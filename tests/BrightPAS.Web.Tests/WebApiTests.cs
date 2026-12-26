using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Modules.Patients;
using BrightPAS.Shared;

namespace BrightPAS.Web.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public static string? Cs => Environment.GetEnvironmentVariable("PAS_TEST_SQLSERVER");
    public SqlServerFactAttribute() { if (string.IsNullOrWhiteSpace(Cs)) Skip = "Set PAS_TEST_SQLSERVER to run web integration tests."; }
}

/// <summary>Runs the real web app (in memory) against a throw-away SQL Server database.</summary>
public sealed class PasWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private string _db = string.Empty;
    public string ConnectionString { get; private set; } = string.Empty;
    public string BootstrapCode { get; } = Shared.BootstrapCode.Generate();

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(SqlServerFactAttribute.Cs)) return;
        _db = "BrightPASWeb_" + Guid.NewGuid().ToString("N")[..10];
        ConnectionString = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs) { InitialCatalog = _db }.ConnectionString;
        void Sql(DbContextOptionsBuilder o, string schema) => o.UseSqlServer(ConnectionString, s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema));
        await using (var core = new PasDbContext(new DbContextOptionsBuilder<PasDbContext>().Also(o => Sql(o, "core")).Options))
        {
            await core.Database.MigrateAsync();
            core.SetupState.Add(new SetupState { BootstrapCodeHash = Shared.BootstrapCode.Hash(BootstrapCode), BootstrapCodeCreatedAt = DateTimeOffset.UtcNow });
            await core.SaveChangesAsync();
        }
        await using (var id = new PasIdentityDbContext(new DbContextOptionsBuilder<PasIdentityDbContext>().Also(o => Sql(o, "identity")).Options))
            await id.Database.MigrateAsync();
        await using (var pt = new PatientsDbContext(new DbContextOptionsBuilder<PatientsDbContext>().Also(o => Sql(o, "patients")).Options))
            await pt.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Labs.LabsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Labs.LabsDbContext>().Also(o => Sql(o, "labs")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Theatre.TheatreDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Theatre.TheatreDbContext>().Also(o => Sql(o, "theatre")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Forms.FormsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Forms.FormsDbContext>().Also(o => Sql(o, "forms")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Billing.BillingDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Billing.BillingDbContext>().Also(o => Sql(o, "billing")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Reminders.RemindersDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Reminders.RemindersDbContext>().Also(o => Sql(o, "reminders")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Referrals.ReferralsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Referrals.ReferralsDbContext>().Also(o => Sql(o, "referrals")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Letters.LettersDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Letters.LettersDbContext>().Also(o => Sql(o, "letters")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Rostering.RosterDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Rostering.RosterDbContext>().Also(o => Sql(o, "roster")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Credentialing.CredDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Credentialing.CredDbContext>().Also(o => Sql(o, "cred")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Portal.PortalDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Portal.PortalDbContext>().Also(o => Sql(o, "portal")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Messaging.MsgDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Messaging.MsgDbContext>().Also(o => Sql(o, "msg")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Assets.AssetsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Assets.AssetsDbContext>().Also(o => Sql(o, "assets")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Emr.EmrDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Emr.EmrDbContext>().Also(o => Sql(o, "emr")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Endoscopy.EndoDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Endoscopy.EndoDbContext>().Also(o => Sql(o, "endo")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Scribe.ScribeDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Scribe.ScribeDbContext>().Also(o => Sql(o, "scribe")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Devices.DevicesDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Devices.DevicesDbContext>().Also(o => Sql(o, "devices")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Quality.QualityDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Quality.QualityDbContext>().Also(o => Sql(o, "quality")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Coding.CodingDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Coding.CodingDbContext>().Also(o => Sql(o, "coding")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Estimates.EstDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Estimates.EstDbContext>().Also(o => Sql(o, "est")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Triage.TriageDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Triage.TriageDbContext>().Also(o => Sql(o, "triage")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Medicines.MedicinesDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Medicines.MedicinesDbContext>().Also(o => Sql(o, "meds")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.EBookings.EBookingsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.EBookings.EBookingsDbContext>().Also(o => Sql(o, "ebookings")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Consent.ConsentDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Consent.ConsentDbContext>().Also(o => Sql(o, "consent")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Payments.PaymentsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Payments.PaymentsDbContext>().Also(o => Sql(o, "payments")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Pacs.ImagingDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Pacs.ImagingDbContext>().Also(o => Sql(o, "imaging")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Nursing.NursingDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Nursing.NursingDbContext>().Also(o => Sql(o, "nursing")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Ed.EdDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Ed.EdDbContext>().Also(o => Sql(o, "ed")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Beds.BedsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Beds.BedsDbContext>().Also(o => Sql(o, "beds")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Outpatients.OpdDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Outpatients.OpdDbContext>().Also(o => Sql(o, "opd")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Pharmacy.PharmDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Pharmacy.PharmDbContext>().Also(o => Sql(o, "pharm")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Radiology.RisDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Radiology.RisDbContext>().Also(o => Sql(o, "ris")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Lis.LisDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Lis.LisDbContext>().Also(o => Sql(o, "lis")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Revenue.RcmDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Revenue.RcmDbContext>().Also(o => Sql(o, "rcm")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Drg.DrgDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Drg.DrgDbContext>().Also(o => Sql(o, "drg")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Empi.EmpiDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Empi.EmpiDbContext>().Also(o => Sql(o, "empi")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Analytics.AnalyticsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Analytics.AnalyticsDbContext>().Also(o => Sql(o, "analytics")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.PublicHealth.PhDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.PublicHealth.PhDbContext>().Also(o => Sql(o, "ph")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Services.SvcDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Services.SvcDbContext>().Also(o => Sql(o, "svc")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Records.RecDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Records.RecDbContext>().Also(o => Sql(o, "rec")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Dicom.DcmDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Dicom.DcmDbContext>().Also(o => Sql(o, "dcm")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Orders.OrdDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Orders.OrdDbContext>().Also(o => Sql(o, "ord")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Specialties.MatDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Specialties.MatDbContext>().Also(o => Sql(o, "mat")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Specialties.IcuDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Specialties.IcuDbContext>().Also(o => Sql(o, "icu")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Specialties.OncDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Specialties.OncDbContext>().Also(o => Sql(o, "onc")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Specialties.MhDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Specialties.MhDbContext>().Also(o => Sql(o, "mh")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Medicine.RenDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Medicine.RenDbContext>().Also(o => Sql(o, "ren")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Medicine.BbDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Medicine.BbDbContext>().Also(o => Sql(o, "bb")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Medicine.CardDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Medicine.CardDbContext>().Also(o => Sql(o, "card")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Medicine.MedDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Medicine.MedDbContext>().Also(o => Sql(o, "med")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Apps.SappDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Apps.SappDbContext>().Also(o => Sql(o, "sapp")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Apps.KioskDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Apps.KioskDbContext>().Also(o => Sql(o, "kiosk")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Apps.NcallDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Apps.NcallDbContext>().Also(o => Sql(o, "ncall")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Care.FlowDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Care.FlowDbContext>().Also(o => Sql(o, "flow")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Care.CommDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Care.CommDbContext>().Also(o => Sql(o, "comm")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Care.EolDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Care.EolDbContext>().Also(o => Sql(o, "eol")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Care.PastDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Care.PastDbContext>().Also(o => Sql(o, "pastoral")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Interop.XchgDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Interop.XchgDbContext>().Also(o => Sql(o, "xchg")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Interop.TermDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Interop.TermDbContext>().Also(o => Sql(o, "term")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Interop.EhrDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Interop.EhrDbContext>().Also(o => Sql(o, "ehr")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Insight.RptDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Insight.RptDbContext>().Also(o => Sql(o, "rpt")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Insight.DwDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Insight.DwDbContext>().Also(o => Sql(o, "dw")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Insight.GovDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Insight.GovDbContext>().Also(o => Sql(o, "gov")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Insight.RetDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Insight.RetDbContext>().Also(o => Sql(o, "ret")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Performance.DqDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Performance.DqDbContext>().Also(o => Sql(o, "dq")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Performance.BenchDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Performance.BenchDbContext>().Also(o => Sql(o, "bench")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Performance.CostDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Performance.CostDbContext>().Also(o => Sql(o, "cost")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Performance.RegDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Performance.RegDbContext>().Also(o => Sql(o, "reg")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Performance.PopDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Performance.PopDbContext>().Also(o => Sql(o, "pop")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Adoption.AwDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Adoption.AwDbContext>().Also(o => Sql(o, "aw")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Adoption.LmsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Adoption.LmsDbContext>().Also(o => Sql(o, "lms")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Adoption.HdDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Adoption.HdDbContext>().Also(o => Sql(o, "hd")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Adoption.MigDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Adoption.MigDbContext>().Also(o => Sql(o, "mig")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Adoption.ErpDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Adoption.ErpDbContext>().Also(o => Sql(o, "erp")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.LabRequests.LreqDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.LabRequests.LreqDbContext>().Also(o => Sql(o, "lreq")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Engagement.EsgDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Engagement.EsgDbContext>().Also(o => Sql(o, "esg")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Engagement.CcDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Engagement.CcDbContext>().Also(o => Sql(o, "cc")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Engagement.PrxDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Engagement.PrxDbContext>().Also(o => Sql(o, "prx")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Engagement.McDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Engagement.McDbContext>().Also(o => Sql(o, "mc")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Engagement.RrDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Engagement.RrDbContext>().Also(o => Sql(o, "rr")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Equity.EligDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Equity.EligDbContext>().Also(o => Sql(o, "elig")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Equity.EqDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Equity.EqDbContext>().Also(o => Sql(o, "eq")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Equity.AubDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Equity.AubDbContext>().Also(o => Sql(o, "aub")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Equity.WaDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Equity.WaDbContext>().Also(o => Sql(o, "wa")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Equity.VisDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Equity.VisDbContext>().Also(o => Sql(o, "vis")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Equity.ShDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Equity.ShDbContext>().Also(o => Sql(o, "sh")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Smart.AiaDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Smart.AiaDbContext>().Also(o => Sql(o, "aia")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Smart.PumpDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Smart.PumpDbContext>().Also(o => Sql(o, "pump")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Smart.AlmDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Smart.AlmDbContext>().Also(o => Sql(o, "alm")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Smart.AdcDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Smart.AdcDbContext>().Also(o => Sql(o, "adc")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Safety.MrecDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Safety.MrecDbContext>().Also(o => Sql(o, "mrec")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Safety.SgDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Safety.SgDbContext>().Also(o => Sql(o, "sg")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Safety.CphDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Safety.CphDbContext>().Also(o => Sql(o, "cph")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Safety.TuDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Safety.TuDbContext>().Also(o => Sql(o, "tu")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Quality.AccreditationDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Quality.AccreditationDbContext>().Also(o => Sql(o, "accr")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.AgedCare.AgeDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.AgedCare.AgeDbContext>().Also(o => Sql(o, "age")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.AgedCare.RehDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.AgedCare.RehDbContext>().Also(o => Sql(o, "reh")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.StdDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.StdDbContext>().Also(o => Sql(o, "std")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.StvDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.StvDbContext>().Also(o => Sql(o, "stv")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.TsafDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.TsafDbContext>().Also(o => Sql(o, "tsaf")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.TmedDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.TmedDbContext>().Also(o => Sql(o, "tmed")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.BioDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.BioDbContext>().Also(o => Sql(o, "bio")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.RfinDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.RfinDbContext>().Also(o => Sql(o, "rfin")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Studies.RdatDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Studies.RdatDbContext>().Also(o => Sql(o, "rdat")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.LabRequests.SbkDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.LabRequests.SbkDbContext>().Also(o => Sql(o, "sbk")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Packs.PackDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Packs.PackDbContext>().Also(o => Sql(o, "pack")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Prescribing.RxDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Prescribing.RxDbContext>().Also(o => Sql(o, "rx")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.FollowUp.FollowUpDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.FollowUp.FollowUpDbContext>().Also(o => Sql(o, "followup")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Research.ResearchDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Research.ResearchDbContext>().Also(o => Sql(o, "research")).Options))
            await x.Database.MigrateAsync();
        await using (var x = new BrightPAS.Modules.Claims.ClaimsDbContext(new DbContextOptionsBuilder<BrightPAS.Modules.Claims.ClaimsDbContext>().Also(o => Sql(o, "claims")).Options))
            await x.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Pas", ConnectionString);
        builder.UseSetting("Licensing:MachineId", "test-machine");
        builder.UseSetting("Licensing:Enforce", "true"); // licence enforcement is tested; test builds run with it off
        builder.UseSetting("Security:ApiRequestsPerMinute", "0"); // tests fire thousands of requests a minute; AttackTests checks the flood limit on its own
        builder.UseSetting("Security:TotpReplayProtection", "false"); // tests sign the same account in many times within one 30-second window
    }

    public HttpClient NewClient()
    {
        var c = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true, AllowAutoRedirect = false });
        c.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
        return c;
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (string.IsNullOrEmpty(_db)) return;
        SqlConnection.ClearAllPools();
        await using var conn = new SqlConnection(new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs) { InitialCatalog = "master" }.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand($"ALTER DATABASE [{_db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_db}];", conn);
        await cmd.ExecuteNonQueryAsync();
    }
}

internal static class Ext
{
    public static T Also<T>(this T x, Action<T> a) { a(x); return x; }
    public static async Task<JsonElement> Json(this HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
}

public class WebApiTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task EnsureAdminAsync()
    {
        using var c = factory.NewClient();
        var status = await (await c.GetAsync("/api/setup/status")).Json();
        if (!status.GetProperty("firstAdminNeeded").GetBoolean()) return;
        var start = await (await c.PostAsJsonAsync("/api/setup/first-admin/start", new { code = factory.BootstrapCode, userName = "admin", displayName = "Admin", password = Pw })).Json();
        var key = start.GetProperty("sharedKey").GetString()!;
        var done = await c.PostAsJsonAsync("/api/setup/first-admin/complete", new { code = factory.BootstrapCode, userName = "admin", totpCode = TestAuthenticator.Code(key) });
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        AdminKey = key;
    }

    private static string? AdminKey;

    private async Task<HttpClient> SignInNewUserAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, role);
            }
        }
        var c = factory.NewClient();
        var login = await (await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw })).Json();
        Assert.Equal("enrol", login.GetProperty("next").GetString());
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var complete = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", complete.GetProperty("next").GetString());
        Assert.Equal(10, complete.GetProperty("recoveryCodes").GetArrayLength());
        return c;
    }

    [SqlServerFact]
    public async Task Anonymous_requests_to_protected_apis_are_refused_and_csrf_header_is_required()
    {
        var c = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/patients?q=smith")).StatusCode);
        var noHeader = await c.PostAsJsonAsync("/api/auth/login", new { userName = "x", password = "y" });
        Assert.Equal(HttpStatusCode.BadRequest, noHeader.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/does-not-exist")).StatusCode);
    }

    [SqlServerFact]
    public async Task Responses_carry_security_headers_and_hide_the_server()
    {
        var c = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var r = await c.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("frame-ancestors 'none'", r.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.False(r.Headers.Contains("Server"));
    }

    [SqlServerFact]
    public async Task First_admin_signs_in_with_password_and_code_but_has_no_clinical_access()
    {
        await EnsureAdminAsync();
        using var c = factory.NewClient();
        var login = await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = Pw })).Json();
        Assert.Equal("mfa", login.GetProperty("next").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/me")).StatusCode); // not signed in until MFA

        var wrong = await (await c.PostAsJsonAsync("/api/auth/mfa", new { code = "000000" })).Json();
        Assert.Equal("retry", wrong.GetProperty("next").GetString());
        var ok = await (await c.PostAsJsonAsync("/api/auth/mfa", new { code = TestAuthenticator.Code(AdminKey!) })).Json();
        Assert.Equal("done", ok.GetProperty("next").GetString());

        var me = await (await c.GetAsync("/api/me")).Json();
        Assert.Contains(DefaultRoles.SystemAdministrator, me.GetProperty("roles").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/patients?q=a")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/auth/logout", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/me")).StatusCode);
    }

    [SqlServerFact]
    public async Task Wrong_password_does_not_reveal_whether_the_user_exists()
    {
        using var c = factory.NewClient();
        var unknown = await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "nobody.here", password = Pw })).Json();
        Assert.Equal("failed", unknown.GetProperty("next").GetString());
    }

    [SqlServerFact]
    public async Task Nurse_enrols_mfa_then_registers_searches_views_and_adds_alert()
    {
        await EnsureAdminAsync();
        using var c = await SignInNewUserAsync("nurse.web", DefaultRoles.Nurse);

        var reg = await c.PostAsJsonAsync("/api/patients", new { familyName = "Ngātai", givenNames = "Aroha", dateOfBirth = "1980-05-17", sex = "Female", nhi = "ZSC21TN", ethnicityCodes = new[] { "21111" } });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var patient = await reg.Json();
        var id = patient.GetProperty("id").GetString();
        Assert.StartsWith("TDS", patient.GetProperty("mrn").GetString());

        var dup = await c.PostAsJsonAsync("/api/patients", new { familyName = "Ngatai", givenNames = "Aroha", dateOfBirth = "1980-05-17", sex = "Female" });
        Assert.Equal(HttpStatusCode.BadRequest, dup.StatusCode);
        Assert.Equal(1, (await dup.Json()).GetProperty("possibleDuplicates").GetArrayLength());

        var found = await (await c.GetAsync("/api/patients?q=ngatai")).Json();
        Assert.Equal(1, found.GetArrayLength());

        var alert = await c.PostAsJsonAsync($"/api/patients/{id}/alerts", new { type = "Allergy", severity = "Critical", description = "Penicillin – anaphylaxis" });
        Assert.Equal(HttpStatusCode.OK, alert.StatusCode);
        var detail = await (await c.GetAsync($"/api/patients/{id}")).Json();
        Assert.Equal("Critical", detail.GetProperty("alerts")[0].GetProperty("severity").GetString());
    }

    [SqlServerFact]
    public async Task Cssd_technician_cannot_register_patients()
    {
        await EnsureAdminAsync();
        using var c = await SignInNewUserAsync("cssd.web", DefaultRoles.CssdTechnician);
        var r = await c.PostAsJsonAsync("/api/patients", new { familyName = "X", givenNames = "Y", dateOfBirth = "1980-01-01", sex = "Male" });
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
    }

    private static string DevLicence(string? installationCode, string[] modules, DateOnly expires)
    {
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        return BrightPAS.Licensing.LicenceCodec.Sign(new BrightPAS.Licensing.LicenceDocument
        {
            LicenceId = "BP-TEST-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = expires,
            InstallationCode = installationCode,
            Modules = modules,
            GraceDays = 0
        }, key);
    }

    [SqlServerFact]
    public async Task Modules_are_blocked_until_licensed_and_become_read_only_when_the_licence_lapses()
    {
        using var nurse = await SignInNewUserAsync("nurse.lic", DefaultRoles.Nurse);
        var blocked = await nurse.GetAsync("/api/labs");
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Equal("module_not_licensed", (await blocked.Json()).GetProperty("error").GetString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<BrightPAS.Web.Licensing.LicensingService>();
            var code = svc.InstallationCode(await svc.StateAsync());
            var wrong = await svc.InstallAsync(DevLicence("AAAAA-AAAAA-AAAAA-AAAAA", ["*"], new DateOnly(2030, 1, 1)), "admin", null);
            Assert.False(wrong.Ok);
            var ok = await svc.InstallAsync(DevLicence(code, ["labs", "forms"], new DateOnly(2030, 1, 1)), "admin", null);
            Assert.True(ok.Ok, ok.Error);
        }
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/labs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/theatre/locations")).StatusCode);
        var me = await (await nurse.GetAsync("/api/me")).Json();
        Assert.Equal("Full", me.GetProperty("modules").GetProperty("labs").GetString());
        Assert.Equal("None", me.GetProperty("modules").GetProperty("billing").GetString());

        var reg = await (await nurse.PostAsJsonAsync("/api/patients", new { familyName = "Licence", givenNames = "Test", dateOfBirth = "1970-02-03", sex = "Female", confirmedNotDuplicate = true })).Json();
        var link = await nurse.PostAsJsonAsync("/api/forms", new { patientId = reg.GetProperty("id").GetGuid() });
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        var token = (await link.Json()).GetProperty("link").GetString()!.Split("/q/")[1];
        using var patient = factory.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await patient.GetAsync($"/api/q/{token}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await patient.PostAsJsonAsync($"/api/q/{token}/open", new { dateOfBirth = "1999-01-01" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await patient.PostAsJsonAsync($"/api/q/{token}/open", new { dateOfBirth = "1970-02-03" })).StatusCode);

        // Licence lapses: existing data stays viewable, new work is blocked.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var core = scope.ServiceProvider.GetRequiredService<PasDbContext>();
            var svc = scope.ServiceProvider.GetRequiredService<BrightPAS.Web.Licensing.LicensingService>();
            var state = await svc.StateAsync();
            state.LicenceText = DevLicence(svc.InstallationCode(state), ["labs", "forms"], new DateOnly(2020, 1, 1));
            await core.SaveChangesAsync();
            await svc.RefreshAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/labs")).StatusCode);
        var ro = await nurse.PostAsJsonAsync("/api/forms", new { patientId = reg.GetProperty("id").GetGuid() });
        Assert.Equal(HttpStatusCode.Forbidden, ro.StatusCode);
        Assert.Equal("licence_read_only", (await ro.Json()).GetProperty("error").GetString());
    }
}
