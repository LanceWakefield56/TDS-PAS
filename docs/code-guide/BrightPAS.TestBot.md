# BrightPAS.TestBot

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The test robot: signs in as each role, opens every screen, runs scenarios and attack tests, and writes a report.

## [Attack.cs](../../tools/BrightPAS.TestBot/Attack.cs)

| Name | Kind | Note |
|---|---|---|
| Attack | class | The attack robot, black-box (0.78.0, ADR 0095): run against every installed test server, every release (`--only attack`). It does what an outside attacker would try against the real IIS + SQL Server install – what the in-process attack tests cannot see: the web server's own settings, files left readable, real cookies over HTTPS, sign-in throttling through IIS, roles reaching for administration, hostile input into real searches and forms, and anything that would point at the Galactica Vault. It never locks a demo account (it guesses passwords only for names that do not exist) and saves nothing. ONLY run it against BrightPAS test servers you own. |

## [Crawler.cs](../../tools/BrightPAS.TestBot/Crawler.cs)

| Name | Kind | Note |
|---|---|---|
| Crawler | class | Uses the website as one account: every menu page, the record pages linked from them, every tab and harmless button, and every form it can open (filled with sensible test values and saved). Anything that errors, refuses without saying why, or leaks computer text is reported. |

## [Flows.cs](../../tools/BrightPAS.TestBot/Flows.cs)

| Name | Kind | Note |
|---|---|---|
| Flows | class | "Does it work like a person expects?" (added 14 Dec 2026 at Lance's request). For every account's menu and every page in it, once per page: the menu itself makes sense (no duplicates, short clear names, the current page highlighted), every tab on every page opens cleanly and keeps its place when the page is reloaded or linked to, the browser Back button returns to where you were, the keyboard can reach the page with a visible focus ring, and every pop-up form opens with a title and labelled fields, keeps the keyboard inside it, and closes with Esc or the × button without leaving anything behind. Nothing is saved: pop-ups are closed, not submitted (the crawler's form test covers saving). |

## [Options.cs](../../tools/BrightPAS.TestBot/Options.cs)

| Name | Kind | Note |
|---|---|---|
| Options | class | Command-line options. Run with --help for the list. |
| HelpRequested | class | Raised when the user asks for help, to print the options and stop. |

## [Report.cs](../../tools/BrightPAS.TestBot/Report.cs)

| Name | Kind | Note |
|---|---|---|
| Outcome | enum | Choices for Finding.Outcome and Note.Outcome. |
| Finding | record | One check result. Area = signin/pages/buttons/forms/screens/permissions/devices/sizes; Where = page or device. |
| DeviceItem | record | Something a virtual device received (a label, an SMS, an email, a HealthLink file, a lab message, an export). |
| Report | class | Collects the robot's results and writes report.html. |

## [Scenarios.cs](../../tools/BrightPAS.TestBot/Scenarios.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Start-to-finish tests with the virtual devices and outside systems: SMS to virtual phones (and replies), email, the patient portal opened from an SMS on a phone, Zebra wristbands and labels, DYMO labels, document scanning with text recognition, a barcode scanner, HealthLink letters with acknowledgements, laboratory results over MLLP, and protected exports. BrightPAS settings changed for this are put back afterwards. |
| Scenarios.TestPatient | record | Input to Scenarios.CheckZpl. |

## [ScenariosAccess.cs](../../tools/BrightPAS.TestBot/ScenariosAccess.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Security and access (0.86.0): the admin screens, badge tap-and-go on the sign-in screen, passkey screen, an access review decision on screen, and user sync (SCIM) with a token. |

## [ScenariosAccreditation.cs](../../tools/BrightPAS.TestBot/ScenariosAccreditation.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | 0.92.0: policies (search inside files, approval by a second person, managers-only documents, a new version) and accreditation (gaps, evidence, pack). |

## [ScenariosAdoption.cs](../../tools/BrightPAS.TestBot/ScenariosAdoption.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | People-proofing and adoption (0.79.0): security lessons, reporting something suspicious, practice emails, training, helpdesk, data migration and finance files. |

## [ScenariosAgedCare.cs](../../tools/BrightPAS.TestBot/ScenariosAgedCare.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | 0.91.0: aged care (residents, due dates, care plan, results file) and rehab (goals, scores, outcomes). |

## [ScenariosAnalytics.cs](../../tools/BrightPAS.TestBot/ScenariosAnalytics.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Analytics (0.63.0): the administrator opens the shared "Hospital overview" board and a tile's daily figures, sets a target and works the last week out again, and keeps a dashboard of their own. |

## [ScenariosApps.cs](../../tools/BrightPAS.TestBot/ScenariosApps.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Apps and devices (0.73.0): a page acknowledged on screen, a patient checking in on the kiosk screen, and nurse call through the API. |

## [ScenariosBeds.cs](../../tools/BrightPAS.TestBot/ScenariosBeds.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Bed management (0.55.0): the bed board shows the demo wards; a nurse places the ED chest-pain patient into a free bed and the ED visit closes as admitted; the patient is then discharged and the bed goes to cleaning. |

## [ScenariosCare.cs](../../tools/BrightPAS.TestBot/ScenariosCare.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Flow, community and care (0.74.0): the duty manager sets the escalation level on screen, a home reading warns, a porter updates the mortuary register but can't see care plans, and a compliment is recorded. |

## [ScenariosClaims.cs](../../tools/BrightPAS.TestBot/ScenariosClaims.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | 0.26.0 Claims & payments: claim made from an insurer invoice on screen, checks, prior approval, claim file (encrypted), remittance pays the invoice, EFTPOS at the desk (training terminal), Xero file, NHI check on the patient page, and the guards (card numbers, permissions, duplicate remittance). |

## [ScenariosClinicalSafety.cs](../../tools/BrightPAS.TestBot/ScenariosClinicalSafety.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Clinical safety (0.84.0): medicines reconciled on screen, a family violence screen kept private, a restraint event with checks and a debrief, a clinical photo taken on screen with location data removed, and theatre utilisation with a suggested list order. |

## [ScenariosCoding.cs](../../tools/BrightPAS.TestBot/ScenariosCoding.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Coding & statutory reporting (0.20.0) through the screens: the coder opens a discharged event, adds a principal diagnosis and a procedure from the code search, sees the edit checks and marks it coded; an NMDS load file is created and downloaded as a protected ZIP; an NBRS entry is created from a Health NZ funded waitlist entry, booked, batched (AAA00001.NBR layout) and an acknowledgement loaded. |

## [ScenariosConsent.cs](../../tools/BrightPAS.TestBot/ScenariosConsent.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | E-consent (0.29.0) through the screens: a nurse sends a prepared consent; the patient opens the link on a phone, reads every section and signs; the nurse confirms it on the day (the theatre consent check is ticked); a receptionist cannot approve an information sheet. |

## [ScenariosDeployment.cs](../../tools/BrightPAS.TestBot/ScenariosDeployment.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Deployment (0.87.0): print locations for Citrix / shared desktops – the admin screen and picking a location in the top bar. |

## [ScenariosDevices.cs](../../tools/BrightPAS.TestBot/ScenariosDevices.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Devices & SaferSleep (0.17.0) with a virtual GE CARESCAPE Gateway and a virtual SaferSleep server. The robot admits a demonstration patient, then: the gateway sends vital signs (HL7 ORU, IEEE 11073 codes) for a bed; a nurse connects the patient to that monitor on screen, validates the offered reading into the observation chart and disconnects; BrightPAS sends the patient to SaferSleep (ADT) and SaferSleep returns the anaesthetic record with its PDF, a correction, a duplicate, a wrong-patient message and a record that has to be filed by hand. |
| Scenarios.DeviceCase | record | One device scenario of the robot: its name and the steps to run. |

## [ScenariosDicom.cs](../../tools/BrightPAS.TestBot/ScenariosDicom.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | DICOM services (0.67.0): the demo X-ray room echoes BrightPAS, sends a picture and finds the study; a radiographer sees the activity and performed steps; an administrator echoes the reporting workstation (the robot answers as that workstation). |

## [ScenariosDrg.cs](../../tools/BrightPAS.TestBot/ScenariosDrg.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | DRG groupers and casemix (0.61.0): the clinical coder groups the episode waiting since before the grouper version was chosen (gastroscopy → G46B) and sees why another cannot be grouped; the casemix figures show the casemix index and the demo-table warning. |

## [ScenariosEBookings.cs](../../tools/BrightPAS.TestBot/ScenariosEBookings.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Bookings from specialists' rooms (0.28.0) through the screens: the PA answers a TDS question and sends a new request from the portal form; the booking office registers the patient and accepts the request onto the waitlist, and the rooms then see it accepted; an HL7 REF^I12 file is imported on the screen; the PA cannot see the booking office's list or another specialist's request. |

## [ScenariosEd.cs](../../tools/BrightPAS.TestBot/ScenariosEd.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Emergency department (0.54.0): the board shows the demo patients; a nurse books in the test patient and triages them on screen. |

## [ScenariosEmpi.cs](../../tools/BrightPAS.TestBot/ScenariosEmpi.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Master patient index (0.62.0): the privacy officer links a lab identity whose first name is misspelt, then looks for duplicates and asks for the second registration of a patient to be merged (it then waits in Identity checks for a second person). |

## [ScenariosEndoscopy.cs](../../tools/BrightPAS.TestBot/ScenariosEndoscopy.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Endoscopy (0.15.0): a virtual Olympus tower talks DICOM to BrightPAS (echo, worklist, a picture, procedure start/end, an unmatched picture), then the capture screen uses a virtual capture card (the browser's fake camera) to take a picture and record a short video, and the clinical and patient reports are downloaded with the pictures in them. |

## [ScenariosEngagement.cs](../../tools/BrightPAS.TestBot/ScenariosEngagement.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Patient engagement (0.81.0): e-signature by secure link on a phone, a carer's limited portal link with web chat, medical certificates, the contact centre (calls, chat, campaigns), record requests with a second-person check and a protected pack, and the ONC readiness page. |

## [ScenariosEquity.cs](../../tools/BrightPAS.TestBot/ScenariosEquity.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Equity, funding and workplace (0.82.0): eligibility and a non-resident account, whānau and the equity report, Australian billing, a ward audit done on screen, a visitor signed in on screen, and staff health kept to occupational health. |

## [ScenariosEstimates.cs](../../tools/BrightPAS.TestBot/ScenariosEstimates.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Procedure estimates (0.21.0) through the screens: Finance builds an estimate from the "Colonoscopy + biopsies" template, issues it and the total matches the TDS price list (colonoscopy $4,750 + biopsies $290); the right-patient checks run before emailing; the Outlook draft is marked unsent; the pricing export comes back as a protected download. |

## [ScenariosFollowUp.cs](../../tools/BrightPAS.TestBot/ScenariosFollowUp.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Post-op follow-up and SSI (0.24.0): a nurse makes a call from the script on the screen; wound signs suggest an SSI and the record is opened; the infection prevention lead (quality) classifies it and raises an incident; a patient answers a check-in text on a phone and a concern creates a call back today; plans can't be changed without permission. |

## [ScenariosImaging.cs](../../tools/BrightPAS.TestBot/ScenariosImaging.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Imaging (PACS) (0.37.0) through the screens: a nurse uploads an X-ray carrying a waiting request's number and it is filed to that patient; an X-ray from an unknown patient waits in To match and is filed by the nurse; the viewer draws the picture; reception cannot change the settings. |

## [ScenariosImport.cs](../../tools/BrightPAS.TestBot/ScenariosImport.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Offline import (0.18.0): every device or interface whose connection can be down also takes its messages from a file – a USB stick, a network share or a file the sending system saved. The robot plays each case through the screens: lab results (upload and a watched share), monitor readings, a SaferSleep record, DICOM pictures from the tower (upload and the endoscopy import folder) and a dictaphone recording for the scribe. Re-importing the same file must not file anything twice. |

## [ScenariosInsight.cs](../../tools/BrightPAS.TestBot/ScenariosInsight.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Reporting platform (0.76.0): a report is built on screen, patient details and restricted data are guarded, the warehouse loads, and a government return is built and checked. |

## [ScenariosInterop.cs](../../tools/BrightPAS.TestBot/ScenariosInterop.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Interoperability (0.75.0): a nurse shares a summary, received summaries are listed for review, codes are looked up and checked on screen, and an openEHR composition is made. |

## [ScenariosJourney.cs](../../tools/BrightPAS.TestBot/ScenariosJourney.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Patient journey (0.23.0): each person's list says what to do and every "do it" button opens a screen they can use – so a whole journey can be followed from the list without the menu; the patient page shows the journey with one next step; the day board shows today's patients. |

## [ScenariosLabRequests.cs](../../tools/BrightPAS.TestBot/ScenariosLabRequests.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Blood tests and booking (0.80.0): LIS ranges/panels, lab requests (form, tube labels, sending), results back with copies and release to the portal, standing orders, the short-notice list, rooms booking and patient self-booking. |

## [ScenariosLanguages.cs](../../tools/BrightPAS.TestBot/ScenariosLanguages.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Languages (0.43.0): a nurse switches to French and back; a patient-style visitor picks Spanish on the sign-in page; the administrator's Languages page shows how much of each language is translated. |

## [ScenariosLis.cs](../../tools/BrightPAS.TestBot/ScenariosLis.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Laboratory (0.59.0): a nurse collects pre-op bloods; the scientist receives them, enters a critical potassium and authorises only once the person told is recorded; a failed quality control run needs a note. |

## [ScenariosLook.cs](../../tools/BrightPAS.TestBot/ScenariosLook.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Look, tips and moving the database (0.38.0): a nurse switches to the dark look and larger text and it is kept after reloading; tips can be switched off; Ctrl+K jumps to a screen; only the system administrator can open "Move the database", and a connection to a server that does not exist is explained on the screen. |

## [ScenariosLooseEnds.cs](../../tools/BrightPAS.TestBot/ScenariosLooseEnds.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Loose ends (0.90.0): CIOMS safety report form, smart card "check my card", database failover readiness. |

## [ScenariosMedicine.cs](../../tools/BrightPAS.TestBot/ScenariosMedicine.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Medical specialties 2 (0.71.0): a nurse records transfusion observations on screen; dialysis, blood compatibility, cardiology and medicine scores through the API. |

## [ScenariosMedicines.cs](../../tools/BrightPAS.TestBot/ScenariosMedicines.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Medicines and medicine safety (0.27.0) through the screens and the API: the live check while charting finds an allergy group; enforced checks refuse a "Stop" without a reason and accept it with one; the patient page shows the allergy linked to a group; a pack barcode finds the medicine; a nurse cannot approve medicine rules or change how strict the checks are. |

## [ScenariosNursing.cs](../../tools/BrightPAS.TestBot/ScenariosNursing.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Ward and nursing (0.39.0): the staffing screen shows the day's half hours against the roster; a shift note on the handover sheet is acknowledged by a second nurse (not the writer); pathways and the variance report show; an item is lent to a patient and taken back; reception cannot see the ward screens and a nurse cannot read confidential staff health. |

## [ScenariosOrders.cs](../../tools/BrightPAS.TestBot/ScenariosOrders.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Orders and decision support (0.69.0): a nurse acknowledges the demo VTE alert on screen; a sepsis screen with red flags raises an alert; an order set's lab orders go straight to the laboratory. |

## [ScenariosOutpatients.cs](../../tools/BrightPAS.TestBot/ScenariosOutpatients.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Outpatients (0.56.0): a nurse sees today's arrived patient and records a follow-up; reception books the test patient into tomorrow's pre-anaesthetic clinic by video. |

## [ScenariosPacks.cs](../../tools/BrightPAS.TestBot/ScenariosPacks.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Surgical and clinic packs (0.72.0): the demo ABPI shows on the vascular list, a nurse records a physio review on screen, and a bowel prep score goes in through the API. |

## [ScenariosPayments.cs](../../tools/BrightPAS.TestBot/ScenariosPayments.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Online payments and statements (0.30.0) through the screens: Finance sends a payment link from an invoice; the patient opens it on a phone, pays by card on the payment simulator and the invoice is paid; Finance prints the statements to post; reception cannot change the settings. |

## [ScenariosPerformance.cs](../../tools/BrightPAS.TestBot/ScenariosPerformance.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Quality and costing (0.77.0): data quality scores, benchmarks beside our figures, costing with margins, and registry cases answered and sent. |

## [ScenariosPharmacy.cs](../../tools/BrightPAS.TestBot/ScenariosPharmacy.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Pharmacy (0.57.0): the pharmacist checks and dispenses the urgent theatre request; a nurse asks for a medicine for the test patient; the controlled drug register shows the running balance. |

## [ScenariosPhone.cs](../../tools/BrightPAS.TestBot/ScenariosPhone.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Phone access and security (0.40.0, ADR 0057): a contractor sees My day with initials only and cannot open patients; a nurse sees names; opening a booking is logged; roster roles can be managed; Microsoft 365 sign-in and access-from-outside settings are shown to administrators. |

## [ScenariosPrescribing.cs](../../tools/BrightPAS.TestBot/ScenariosPrescribing.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Prescribing and barcode medicine checks (0.31.0): the surgeon signs the demo draft prescription on screen and it goes to NZePS (simulator) and prints; the nurse's barcode check finds the right patient and pack and refuses to stay quiet about someone else's wristband; reception cannot prescribe. |

## [ScenariosPublicHealth.cs](../../tools/BrightPAS.TestBot/ScenariosPublicHealth.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Public health and infection control (0.64.0): a nurse records a whooping cough notification as phoned through; the infection control lead traces the contacts of a patient with influenza from the bed history; a nurse records a flu vaccine (batch required). |

## [ScenariosQuality.cs](../../tools/BrightPAS.TestBot/ScenariosQuality.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Quality management (0.19.0) through the screens: a nurse reports an incident in under two minutes; the quality manager triages it (SAC 2 escalates), finds it cannot be closed until findings, the HQSC notification and open disclosure are recorded, then closes it; a complaint gets its Right 10 dates; an indicator shows its SPC chart; the Clinical Governance pack downloads as a protected PDF; a nurse acknowledges a policy. |

## [ScenariosRadiology.cs](../../tools/BrightPAS.TestBot/ScenariosRadiology.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Radiology (0.58.0): the radiologist vets the urgent ED chest X-ray; the radiographer books it, marks arrival and records the examination; the radiologist reports a critical result and records who was told. |

## [ScenariosReactions.cs](../../tools/BrightPAS.TestBot/ScenariosReactions.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Reaction reports to Medsafe (0.93.0): started from the patient's page, saved, checked, recorded as sent, and never emailed for a test patient. |

## [ScenariosRecords.cs](../../tools/BrightPAS.TestBot/ScenariosRecords.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Records and continuity (0.66.0): a scan with a cover sheet files itself to the patient; a read-only downtime refuses changes and shows a banner until it ends; a record past its retention date is archived and destroyed with a second person's approval. |

## [ScenariosResearch2.cs](../../tools/BrightPAS.TestBot/ScenariosResearch2.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Research 2 (0.89.0): trial adverse events, trial medicines, biobank, research finance, research data and the outside monitor. |

## [ScenariosResilience.cs](../../tools/BrightPAS.TestBot/ScenariosResilience.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Resilience (0.85.0): the recovery order on screen, a recovery rehearsal in recovery mode (areas say "coming back soon" until restored, in order), a drill, and the monitoring numbers read with a token. |

## [ScenariosRevenue.cs](../../tools/BrightPAS.TestBot/ScenariosRevenue.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Revenue cycle (0.60.0): finance makes claims from waiting charges and a US 837P claim file (a claim missing its diagnosis is held back); a denied claim (CO-50) is appealed only with a reason. |

## [ScenariosSafety.cs](../../tools/BrightPAS.TestBot/ScenariosSafety.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | 0.25.0: outbox (undo send; sent to the wrong person → correction and privacy incident; second-person release), form designer (import a CSV, publish; a nurse fills in the pre-op form and the allergy reaches the patient record), de-identified reporting (aggregate download, Privacy Officer approval of a research extract, requester cannot approve their own). |

## [ScenariosScribe.cs](../../tools/BrightPAS.TestBot/ScenariosScribe.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | BrightPAS Scribe (0.16.0) with a virtual speech server and language model: an ambient session through the screens (consent, recording from the browser's virtual microphone, transcription, AI draft beside the transcript, safety highlights, sign-off filing the note and deleting the audio), de-identification before cloud drafting, dictation into a note field, and an external (Medow) draft returned with a bearer token. |

## [ScenariosServices.cs](../../tools/BrightPAS.TestBot/ScenariosServices.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Supply and support services (0.65.0): a ward count tops up to par and the store picks and delivers it; a cleaner finishes a bed left for cleaning and the bed becomes free; a nurse orders a texture-modified diet; an ambulance arrival is recorded and handed over. |

## [ScenariosSmart.cs](../../tools/BrightPAS.TestBot/ScenariosSmart.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | AI and devices (0.83.0): an AI summary asked and accepted on screen, a pump order with limits sent to a pump and checked against the pump's events, an alarm that escalates and is acknowledged on screen, and a cabinet refill on screen with an override reviewed. |

## [ScenariosSpecialties.cs](../../tools/BrightPAS.TestBot/ScenariosSpecialties.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Medical specialties 1 (0.70.0): a nurse records ICU fluids on screen; maternity warning signs, the oncology second check and the mental health caseload through the API. |

## [ScenariosStudies.cs](../../tools/BrightPAS.TestBot/ScenariosStudies.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Research 1 (0.88.0): study register, approvals and reminders, re-consent, finding patients, the participant banner, study visits and the billing split. |

## [ScenariosTasks.cs](../../tools/BrightPAS.TestBot/ScenariosTasks.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | People's tasks and the workflow engine (0.35.0): reception takes a task and finishes it on the Tasks screen; the partner lab's patient-change task that nobody did in time moves to the nurses as urgent; a staff member makes a new task from the screen. |

## [ScenariosTraining.cs](../../tools/BrightPAS.TestBot/ScenariosTraining.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Training suite (0.80.0): watch-me demo and guided tutorial on the real screens, an ability-test task done with no hints, certificates and the manager's team view. |

## [ScenariosTriage.cs](../../tools/BrightPAS.TestBot/ScenariosTriage.cs)

| Name | Kind | Note |
|---|---|---|
| Scenarios | class | Triage and suitability (0.22.0) through the screens: a nurse opens the worklist and a risk profile (scores, reasons); an anaesthetist choosing a different outcome from the suggestion is refused without a reason and accepted with one; a nurse cannot approve rule sets. |

## [Session.cs](../../tools/BrightPAS.TestBot/Session.cs)

| Name | Kind | Note |
|---|---|---|
| DemoAccount | record | Input to Attack.RunAsync, Attack.HostileInputAsync and others. |
| DemoInfo | record | Input to Bot.StartAsync. |
| NetIssue | record | Returned by Session.IssuesSinceAsync. |
| Totp | class | Makes the two-step sign-in codes for the demonstration accounts. |
| Bot | class | Owns the browser. Each account gets its own browser context (separate cookies), like a separate workstation. |
| Session | class | One signed-in browser. Records every failed server call, script error and download while it is used. |

## [Sims.cs](../../tools/BrightPAS.TestBot/Sims.cs)

| Name | Kind | Note |
|---|---|---|
| Sms | record | Part of Sims.SmsOut. |
| Email | record | Input to MigrationService.PatientRegistration, XeroService.XeroInvoice and others. |
| Label | record | Returned by MedicineSafetyService.AllergenOptionsAsync, ImagingService.ExportFilesAsync and others, and passed to GuidedQuestions.Pick. |
| HlFile | record | Part of Sims.HealthLink. |
| Sims | class | The virtual devices and outside systems: an SMS company (Modica-compatible) with virtual phones, an email server with inboxes, Zebra network label printers, a HealthLink messaging client (folder drop with acknowledgements) and a laboratory (MLLP sender). |

## [Usability.cs](../../tools/BrightPAS.TestBot/Usability.cs)

| Name | Kind | Note |
|---|---|---|
| Usability | class | "Does this screen make sense?" checks: accessibility rules (axe-core, WCAG 2.2 AA), plus BrightPAS house rules for clear screens – no computer jargon or internal codes shown to staff, NZ dates, one obvious main action, labelled fields, readable text, targets big enough to tap, page title matching the menu, nothing running off the side of the screen. |
| Usability.Note | record | Returned by Usability.LeaksAsync and Usability.CheckAsync. |
