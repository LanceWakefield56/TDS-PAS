namespace BrightPAS.Shared;

/// <summary>One licensable module's database tables: the Setup scripts that create them, their schemas, and the modules it needs.</summary>
public sealed record ModuleTableSet(string ModuleId, IReadOnlyList<string> Scripts, IReadOnlyList<string> Schemas, IReadOnlyList<string> DependsOn);

/// <summary>
/// 0.42 (ADR 0059): which database tables belong to which licensed module, so Setup creates tables only for the modules a site has
/// licensed (the core platform always), and BrightPAS treats a licensed module as unavailable until Setup has created its tables.
/// Setup cannot remove tables, and never does: an upgrade keeps every table that exists.
/// </summary>
public static class ModuleTables
{
    /// <summary>Always created: platform core, sign-in and accounts, the patient register, reporting views and cross-module links.</summary>
    public static readonly IReadOnlyList<string> CoreScripts = ["01-core.sql", "02-identity.sql", "03-patients.sql", "90-reporting.sql"];
    public static readonly IReadOnlyList<string> CoreSchemas = ["core", "identity", "patients", "reporting", "maintenance", "dbo"];

    public static readonly IReadOnlyList<ModuleTableSet> All =
    [
        new("labs", ["04-labs.sql"], ["labs"], []),
        new("theatre", ["05-theatre.sql"], ["theatre"], []),
        new("forms", ["06-forms.sql"], ["forms"], []),
        new("billing", ["07-billing.sql"], ["billing"], []),
        new("reminders", ["08-reminders.sql"], ["reminders"], ["theatre"]),
        new("referrals", ["09-referrals.sql"], ["referrals"], ["theatre"]),
        new("letters", ["10-letters.sql"], ["letters"], []),
        new("rostering", ["11-roster.sql"], ["roster"], []),
        new("credentialing", ["12-credentialing.sql"], ["cred"], []),
        new("portal", ["13-portal.sql"], ["portal"], []),
        new("messaging", ["14-messaging.sql"], ["msg"], []),
        new("assets", ["15-assets.sql"], ["assets"], []),
        new("emr", ["16-emr.sql"], ["emr"], []),
        new("endoscopy", ["17-endoscopy.sql"], ["endo"], []),
        new("scribe", ["18-scribe.sql"], ["scribe"], []),
        new("devices", ["19-devices.sql"], ["devices"], []),
        new("quality", ["20-quality.sql"], ["quality"], []),
        new("reporting", ["21-coding.sql", "25-research.sql"], ["coding", "research"], []),
        new("estimates", ["22-estimates.sql"], ["est"], []),
        new("triage", ["23-triage.sql"], ["triage"], ["forms"]),
        new("followup", ["24-followup.sql"], ["followup"], ["theatre"]),
        new("claims", ["26-claims.sql"], ["claims"], ["billing"]),
        new("medicines", ["27-medicines.sql"], ["meds"], []),
        new("ebookings", ["28-ebookings.sql"], ["ebookings"], ["referrals", "portal"]),
        new("consent", ["29-consent.sql"], ["consent"], ["theatre", "reminders"]),
        new("payments", ["30-payments.sql"], ["payments"], ["billing", "reminders"]),
        new("prescribing", ["31-prescribing.sql"], ["rx"], ["emr", "medicines"]),
        new("imaging", ["37-imaging.sql"], ["imaging"], []),
        new("nursing", ["39-nursing.sql"], ["nursing"], []),
        new("ed", ["54-ed.sql"], ["ed"], []),
        new("beds", ["55-beds.sql"], ["beds"], []),
        new("outpatients", ["56-outpatients.sql"], ["opd"], []),
        new("pharmacy", ["57-pharmacy.sql"], ["pharm"], []),
        new("radiology", ["58-radiology.sql"], ["ris"], []),
        new("lis", ["59-lis.sql"], ["lis"], []),
        new("revenue", ["60-revenue.sql"], ["rcm"], []),
        new("drg", ["61-drg.sql"], ["drg"], []),
        new("empi", ["62-empi.sql"], ["empi"], []),
        new("analytics", ["63-analytics.sql"], ["analytics"], []),
        new("publichealth", ["64-publichealth.sql"], ["ph"], []),
        new("services", ["65-services.sql"], ["svc"], []),
        new("records", ["66-records.sql"], ["rec"], []),
        new("dicom", ["67-dicom.sql"], ["dcm"], []),
        new("orders", ["69-orders.sql"], ["ord"], []),
        new("maternity", ["70-maternity.sql"], ["mat"], []),
        new("icu", ["70-icu.sql"], ["icu"], []),
        new("oncology", ["70-oncology.sql"], ["onc"], []),
        new("mentalhealth", ["70-mentalhealth.sql"], ["mh"], []),
        new("renal", ["71-renal.sql"], ["ren"], []),
        new("bloodbank", ["71-bloodbank.sql"], ["bb"], []),
        new("cardiology", ["71-cardiology.sql"], ["card"], []),
        new("medicine", ["71-medicine.sql"], ["med"], []),
        new("packs", ["72-packs.sql"], ["pack"], []),
        new("staffapp", ["73-staffapp.sql"], ["sapp"], []),
        new("kiosk", ["73-kiosk.sql"], ["kiosk"], []),
        new("nursecall", ["73-nursecall.sql"], ["ncall"], []),
        new("flow", ["74-flow.sql"], ["flow"], []),
        new("community", ["74-community.sql"], ["comm"], []),
        new("endoflife", ["74-endoflife.sql"], ["eol"], []),
        new("pastoral", ["74-pastoral.sql"], ["pastoral"], []),
        new("exchange", ["75-exchange.sql"], ["xchg"], []),
        new("terminology", ["75-terminology.sql"], ["term"], []),
        new("openehr", ["75-openehr.sql"], ["ehr"], []),
        new("reports", ["76-reports.sql"], ["rpt"], []),
        new("warehouse", ["76-warehouse.sql"], ["dw"], []),
        new("governance", ["76-governance.sql"], ["gov"], []),
        new("returns", ["76-returns.sql"], ["ret"], []),
        new("dataquality", ["77-dataquality.sql"], ["dq"], []),
        new("benchmarking", ["77-benchmarking.sql"], ["bench"], []),
        new("costing", ["77-costing.sql"], ["cost"], []),
        new("registries", ["77-registries.sql"], ["reg"], []),
        new("pophealth", ["77-pophealth.sql"], ["pop"], []),
        new("awareness", ["79-awareness.sql"], ["aw"], []),
        new("training", ["79-training.sql"], ["lms"], []),
        new("helpdesk", ["79-helpdesk.sql"], ["hd"], []),
        new("migration", ["79-migration.sql"], ["mig"], []),
        new("erp", ["79-erp.sql"], ["erp"], []),
        new("labrequests", ["80-labrequests.sql"], ["lreq"], []),
        new("selfbook", ["80-selfbook.sql"], ["sbk"], ["outpatients"]),
        new("esign", ["81-esign.sql"], ["esg"], []),
        new("contact", ["81-contact.sql"], ["cc"], []),
        new("proxy", ["81-proxy.sql"], ["prx"], ["portal"]),
        new("medcerts", ["81-medcerts.sql"], ["mc"], []),
        new("recordreq", ["81-recordreq.sql"], ["rr"], []),
        new("eligibility", ["82-eligibility.sql"], ["elig"], []),
        new("equity", ["82-equity.sql"], ["eq"], []),
        new("aubilling", ["82-aubilling.sql"], ["aub"], []),
        new("wardaudits", ["82-wardaudits.sql"], ["wa"], []),
        new("visitors", ["82-visitors.sql"], ["vis"], []),
        new("staffhealth", ["82-staffhealth.sql"], ["sh"], []),
        new("aiassist", ["83-aiassist.sql"], ["aia"], []),
        new("pumps", ["83-pumps.sql"], ["pump"], []),
        new("alarms", ["83-alarms.sql"], ["alm"], []),
        new("cabinets", ["83-cabinets.sql"], ["adc"], []),
        new("medrec", ["84-medrec.sql"], ["mrec"], []),
        new("safeguarding", ["84-safeguarding.sql"], ["sg"], ["theatre"]),
        new("clinicalphotos", ["84-clinicalphotos.sql"], ["cph"], []),
        new("theatreutil", ["84-theatreutil.sql"], ["tu"], ["theatre"]),
        new("accreditation", ["92-accreditation.sql"], ["accr"], ["quality"]),
        new("agedcare", ["91-agedcare.sql"], ["age"], []),
        new("rehab", ["91-rehab.sql"], ["reh"], []),
        new("studies", ["88-studies.sql"], ["std"], ["theatre"]),
        new("studyvisits", ["88-studyvisits.sql"], ["stv"], ["studies"]),
        new("trialsafety", ["89-trialsafety.sql"], ["tsaf"], ["studies"]),
        new("trialmeds", ["89-trialmeds.sql"], ["tmed"], ["studies"]),
        new("biobank", ["89-biobank.sql"], ["bio"], ["studies"]),
        new("researchfinance", ["89-researchfinance.sql"], ["rfin"], ["studies", "studyvisits"]),
        new("researchdata", ["89-researchdata.sql"], ["rdat"], ["studies"]),
    ];

    public static ModuleTableSet? For(string moduleId) => All.FirstOrDefault(m => m.ModuleId.Equals(moduleId, StringComparison.OrdinalIgnoreCase));

    /// <summary>The licensed modules plus everything they depend on. "*" means every module.</summary>
    public static IReadOnlySet<string> WithDependencies(IEnumerable<string> licensed)
    {
        var list = licensed.ToList();
        if (list.Any(m => m == "*")) return All.Select(m => m.ModuleId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>(list);
        while (queue.TryDequeue(out var id))
        {
            if (For(id) is not { } m || !result.Add(m.ModuleId)) continue;
            foreach (var d in m.DependsOn) queue.Enqueue(d);
        }
        return result;
    }

    /// <summary>True when a Setup script is needed for these modules (core scripts always are).</summary>
    public static bool ScriptNeeded(string scriptName, IReadOnlySet<string> modules) =>
        CoreScripts.Contains(scriptName, StringComparer.OrdinalIgnoreCase)
        || All.Any(m => modules.Contains(m.ModuleId) && m.Scripts.Contains(scriptName, StringComparer.OrdinalIgnoreCase))
        || All.All(m => !m.Scripts.Contains(scriptName, StringComparer.OrdinalIgnoreCase)); // an unknown script is never skipped

    /// <summary>Licensed modules whose tables are not in the database (schemas missing).</summary>
    public static IReadOnlyList<string> Missing(IEnumerable<string> modules, IReadOnlySet<string> presentSchemas) =>
        [.. modules.Where(id => For(id) is { } m && m.Schemas.Any(s => !presentSchemas.Contains(s)))];
}
