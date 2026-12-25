using BrightPAS.Identity;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Privacy;

/// <summary>One certification criterion: what ONC asks for, what BrightPAS has today, and what is still missing.</summary>
public sealed record OncCriterion(string Id, string Title, string Status, string Have, string Missing);

/// <summary>
/// 0.81.0 (ADR 0098): US ONC Health IT Certification readiness (45 CFR 170.315, as updated by HTI-1). A self-check for a US buyer or a
/// testing lab: each criterion is marked Built, Partly or Not built, with live values from this installation where they exist.
/// It is not certification – that needs an ONC-Authorized Testing Lab and Certification Body – and the gaps are stated plainly.
/// </summary>
public static class OncReadiness
{
    /// <summary>Checks this system against the US ONC certification criteria and says what is missing.</summary>
    public static async Task<IReadOnlyList<OncCriterion>> CheckAsync(IServiceProvider sp)
    {
        var fhirOn = await sp.GetRequiredService<BrightPAS.Web.Fhir.FhirServer>().EnabledAsync();
        var licence = sp.GetRequiredService<LicenceCache>().Status;
        bool L(string m) => licence.AccessTo(m) != BrightPAS.Licensing.ModuleAccess.None;
        const string B = "Built", P = "Partly", N = "Not built";
        return
        [
            new("(d)(1)", "Authentication, access control, authorisation", B, "Named accounts, roles with only the permissions they need, break-glass with review.", ""),
            new("(d)(2)", "Auditable events and tamper resistance", B, "Every view, change, export and sign-in is written to a hash-chained audit log that cannot be edited.", ""),
            new("(d)(3)", "Audit reports", B, "Audit page with search, chain check and export.", ""),
            new("(d)(5)", "Automatic access time-out", B, "Idle sessions end; the sign-in cookie expires.", ""),
            new("(d)(7)", "End-user device encryption", B, "Nothing is stored on the device: the installable app's service worker keeps no patient data.", ""),
            new("(d)(9)", "Trusted connection", B, "HTTPS only (TLS 1.2+); FHIR clients use signed tokens.", ""),
            new("(d)(12)", "Encrypt authentication credentials", B, "Passwords are hashed; secrets are encrypted at rest.", ""),
            new("(d)(13)", "Multi-factor authentication", B, "Every staff account needs an authenticator code (or single sign-on with MFA).", ""),
            new("(g)(10)", "Standardised API for patient and population services", P,
                $"FHIR R4 read and search for Patient, Practitioner, Organization, Location, AllergyIntolerance and Appointment, with SMART Backend Services sign-in. FHIR is {(fhirOn ? "switched on" : "switched off")} here.",
                "US Core profiles for every USCDI data class, SMART App Launch for patient and clinician apps, Bulk FHIR $export, and token revocation within an hour."),
            new("(e)(1)", "View, download and transmit to a third party", P,
                (L("portal") ? "Patient portal: appointments, released results, estimates, certificates and documents to sign" : "Patient portal (not licensed here)") + (L("proxy") ? "; family and carer access with limited areas." : "."),
                "Download as a C-CDA document, transmit by Direct secure messaging, and the activity history view."),
            new("(b)(1)", "Transitions of care (C-CDA)", N, "Referral letters and discharge summaries as PDF and HL7 v2.", "Create and receive C-CDA documents and check them against the ONC validator."),
            new("(b)(3)", "Electronic prescribing (NCPDP SCRIPT)", N, "Prescribing with barcode checks for NZ and AU.", "NCPDP SCRIPT 2017071 with a US e-prescribing network."),
            new("(b)(10)", "Electronic health information (EHI) export", P, "Exports per screen and the data warehouse; the data dictionary describes every table.",
                "One documented export of all of a patient's (and all patients') electronic health information in a published format."),
            new("(b)(11)", "Decision support interventions", P, "Order checks and decision rules show where each rule came from; clinicians decide.",
                "The full source-attribute list for predictive tools and the feedback loop ONC asks for."),
            new("(f)(1)–(f)(7)", "Transmission to public health", P,
                (L("publichealth") ? "Notifiable disease reports, immunisations and electronic lab/case reports (HL7 v2 ORU and FHIR bundle)." : "Public health module not licensed here."),
                "Testing with a US state health department and the exact US implementation guides (eCR via AIMS, HL7 2.5.1 immunisation VXU)."),
            new("(c)(1)–(c)(3)", "Clinical quality measures", N, "Quality indicators and registries for NZ and AU.", "eCQM calculation and QRDA I/III export."),
            new("(h)(1)", "Direct project", N, "Secure messaging through HealthLink and the integration engine.", "A Direct address book and HISP connection."),
            new("(g)(4)", "Quality management system", P, "Automated tests on every release, attack robot, GUI robot and release records.", "A written QMS mapped to a recognised standard (for example ISO 9001 or IEC 62304)."),
            new("(g)(5)", "Accessibility-centred design", P, "Accessibility page and WCAG 2.2 AA checks in the robot.", "A written user-centred design process for each certified criterion."),
            new("—", "Real World Testing and Insights conditions", N, "", "Yearly plans and results, and Insights reporting, once certified."),
            new("—", "E-signature on patient documents (supports (e)(1) and consent workflows)", L("esign") ? B : P,
                L("esign") ? "Signing on screen or by secure link, signing certificate, tamper check." : "E-signature module not licensed here.", ""),
        ];
    }

    public static void MapOncEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/admin/onc", async (IServiceProvider sp) =>
        {
            var list = await CheckAsync(sp);
            return Results.Ok(new { criteria = list, built = list.Count(c => c.Status == "Built"), partly = list.Count(c => c.Status == "Partly"), notBuilt = list.Count(c => c.Status == "Not built") });
        }).RequireAuthorization(Permissions.OrganisationManage);
}
