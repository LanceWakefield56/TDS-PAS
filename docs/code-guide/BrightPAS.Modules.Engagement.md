# BrightPAS.Modules.Engagement

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The E-signature module. Sign any patient document on screen or from the portal: patient, staff, witness and interpreter signatures, a signed copy with a signing certificate, and a tamper check. The Patient contact centre module. Call-centre screens (calls in and out, call-backs, outcomes), web chat with patients from the portal, and reminder campaigns by text or email. The Family and carer portal access module. Family members, carers and attorneys get their own portal link for a patient, limited to what the patient (or the law) allows, with an expiry and a full record of use. The Medical certificates module. Medical certificates and sick notes: unfit for work or study, light duties, fit to return, carer's leave; numbered, signed by the clinician, sent to the portal. The Third-party record requests module. Requests for patient records from lawyers, police, insurers, ACC and others: authority checked, due dates, fees, pages withheld with reasons, and a protected release pack.

## [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs)

| Name | Kind | Note |
|---|---|---|
| ESignModule | class | The E-signature module. Sign any patient document on screen or from the portal: patient, staff, witness and interpreter signatures, a signed copy with a signing certificate, and a tamper check. |
| ContactCentreModule | class | The Patient contact centre module. Call-centre screens (calls in and out, call-backs, outcomes), web chat with patients from the portal, and reminder campaigns by text or email. |
| ProxyModule | class | The Family and carer portal access module. Family members, carers and attorneys get their own portal link for a patient, limited to what the patient (or the law) allows, with an expiry and a full record of use. |
| MedCertsModule | class | The Medical certificates module. Medical certificates and sick notes: unfit for work or study, light duties, fit to return, carer's leave; numbered, signed by the clinician, sent to the portal. |
| RecordRequestsModule | class | The Third-party record requests module. Requests for patient records from lawyers, police, insurers, ACC and others: authority checked, due dates, fees, pages withheld with reasons, and a protected release pack. |
| SignerRole | enum | Choices for Signer.Role and SignerEdit.Role. |
| SignVia | enum | Choices for Signer.Via and SignerEdit.Via. |
| SignStatus | enum | Choices for SignRequest.Status. |
| SignRequest | class | A document waiting for one or more signatures. |
| Signer | class | A person asked to sign, and their signature. |
| EsgCounter | class | The next reference number of the E-signature module (one row). |
| EsgDbContext | class | Database tables of the E-signature module and how they are stored (keys, lengths, indexes). |
| CallDirection | enum | Choices for Call.Direction and CallEdit.Direction. |
| CallReason | enum | Choices for Call.Reason and CallEdit.Reason. |
| CallStatus | enum | Choices for Call.Status. |
| ChatStatus | enum | Choices for ChatThread.Status. |
| CampaignChannel | enum | Choices for Campaign.Channel and CampaignEdit.Channel. |
| CampaignStatus | enum | Choices for Campaign.Status. |
| Call | class | A phone call taken or made by the contact centre. |
| ChatThread | class | A web chat between a patient and the contact centre. |
| ChatMessage | class | One message in a web chat with a patient. |
| Campaign | class | A message sent to a group of patients. |
| CampaignTarget | class | One person in a message campaign and whether it was sent. |
| CcCounter | class | The next reference number of the Patient contact centre module (one row). |
| CcDbContext | class | Database tables of the Patient contact centre module and how they are stored (keys, lengths, indexes). |
| ProxyAuthority | enum | Choices for ProxyGrant.Authority and ProxyEdit.Authority. |
| ProxyStatus | enum | Choices for ProxyGrant.Status. |
| ProxyScopes | class | What a proxy may see. Flags, stored as a comma list: appointments, results, messages, forms, billing, documents. |
| ProxyGrant | class | Permission for another person to use a patient's portal. |
| PrxDbContext | class | Database tables of the Family and carer portal access module and how they are stored (keys, lengths, indexes). |
| CertKind | enum | Choices for MedCertificate.Kind and CertEdit.Kind. |
| MedCertificate | class | A medical certificate given to a patient. |
| McCounter | class | The next reference number of the Medical certificates module (one row). |
| McDbContext | class | Database tables of the Medical certificates module and how they are stored (keys, lengths, indexes). |
| RequesterType | enum | Choices for RecordRequest.RequesterType and RecordRequestEdit.RequesterType. |
| RequestAuthority | enum | Choices for RecordRequest.Authority and RecordRequestEdit.Authority. |
| RecordRequestStatus | enum | Choices for RecordRequest.Status and RecordDecision.Status. |
| RecordRequest | class | A request from a third party for a patient's records. |
| RecordItem | class | A document chosen for release, with pages withheld and why. |
| RrCounter | class | The next reference number of the Third-party record requests module (one row). |
| RrDbContext | class | Database tables of the Third-party record requests module and how they are stored (keys, lengths, indexes). |
| EngDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| EsgDbContextFactory | class | Lets the dotnet ef tool create EsgDbContext when a migration is made. Not used when BrightPAS runs. |
| CcDbContextFactory | class | Lets the dotnet ef tool create CcDbContext when a migration is made. Not used when BrightPAS runs. |
| PrxDbContextFactory | class | Lets the dotnet ef tool create PrxDbContext when a migration is made. Not used when BrightPAS runs. |
| McDbContextFactory | class | Lets the dotnet ef tool create McDbContext when a migration is made. Not used when BrightPAS runs. |
| RrDbContextFactory | class | Lets the dotnet ef tool create RrDbContext when a migration is made. Not used when BrightPAS runs. |

## [EngagementServices.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementServices.cs)

| Name | Kind | Note |
|---|---|---|
| Eng | class | Small helpers for this project: secret links (made at random, stored only as a hash), trimmed text and reference numbers. |
| SignerEdit | record | Part of SignRequestEdit.Signers. |
| SignRequestEdit | record | Request body for POST /api/esign/requests. |
| SignatureInput | record | Request body for POST /api/esign/signers/{id:guid}/sign. |
| ESignService | class | E-signature (0.81.0, ADR 0098): any PDF in the patient's documents can be sent for signing – patient, staff, witness, interpreter or guardian, in person on a tablet or from a one-off portal link. Each signature records the drawn image, the typed name, the time, the workstation and a fingerprint of the document; signing is refused if the document has changed since the request. When everyone has signed, the caller adds the signed copy (document + signing certificate page) back into the patient's documents. |
| CallEdit | record | Request body for POST /api/contact/calls. |
| CallClose | record | Request body for POST /api/contact/calls/{id:guid}/close. |
| CampaignEdit | record | Input to ContactCentreService.CreateCampaignAsync. |
| CampaignTargetRow | record | Input to ContactCentreService.CreateCampaignAsync. |
| ContactCentreService | class | Contact centre (0.81.0, ADR 0098): calls with call-backs, web chat from the portal, and reminder campaigns. |
| ProxyEdit | record | Request body for POST /api/proxy/grants. |
| ProxyService | class | Family and carer portal access (0.81.0, ADR 0098). A proxy gets their own portal link for the patient; they open it with the patient's date of birth, like the patient. Their view is limited to the scopes granted; it expires (at most 12 months; parents of a child until the child turns 16 – then the young person decides) and can be revoked at any time. Every opening is audited under the proxy's name. |
| CertEdit | record | Request body for POST /api/medcerts/certificates. |
| MedCertService | class | Medical certificates and sick notes (0.81.0, ADR 0098): numbered, issued by a clinician with their registration number. |
| RecordRequestEdit | record | Request body for POST /api/recordreq/requests. |
| RecordItemEdit | record | Input to RecordRequestService.SetItemsAsync. |
| RecordDecision | record | Request body for POST /api/recordreq/requests/{id:guid}/decide. |
| RecordRequestService | class | Third-party record requests (0.81.0, ADR 0098): lawyers, police, insurers, ACC, coroners, other providers. The authority is recorded (patient consent, warrant, statutory power, court order) and checked by a second person before release; the due date follows the country's privacy rule; documents are chosen one by one with pages withheld and the reason; the release pack is a protected file. |

## Tables

- [cc.Calls](../data-dictionary/cc.md#cccalls)
- [cc.CampaignTargets](../data-dictionary/cc.md#cccampaigntargets)
- [cc.Campaigns](../data-dictionary/cc.md#cccampaigns)
- [cc.ChatMessages](../data-dictionary/cc.md#ccchatmessages)
- [cc.Chats](../data-dictionary/cc.md#ccchats)
- [cc.Counter](../data-dictionary/cc.md#cccounter)
- [esg.Counter](../data-dictionary/esg.md#esgcounter)
- [esg.Requests](../data-dictionary/esg.md#esgrequests)
- [esg.Signers](../data-dictionary/esg.md#esgsigners)
- [mc.Certificates](../data-dictionary/mc.md#mccertificates)
- [mc.Counter](../data-dictionary/mc.md#mccounter)
- [prx.Grants](../data-dictionary/prx.md#prxgrants)
- [rr.Counter](../data-dictionary/rr.md#rrcounter)
- [rr.Items](../data-dictionary/rr.md#rritems)
- [rr.Requests](../data-dictionary/rr.md#rrrequests)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/contact/calls` | CcAny | ContactCentreModule.Id | ContactCentreService.CallsAsync |
| POST `/api/contact/calls` | CcWork | ContactCentreModule.Id | ContactCentreService.LogCallAsync |
| POST `/api/contact/calls/{id:guid}/close` | CcWork | ContactCentreModule.Id | ContactCentreService.CloseCallAsync |
| GET `/api/contact/campaigns` | CcManage | ContactCentreModule.Id | ContactCentreService.CampaignsAsync |
| POST `/api/contact/campaigns` | CcManage | ContactCentreModule.Id | ContactCentreService.CreateCampaignAsync |
| POST `/api/contact/campaigns/{id:guid}/send` | CcManage | ContactCentreModule.Id | ContactCentreService.CampaignsAsync, ContactCentreService.SendCampaignAsync |
| GET `/api/contact/campaigns/{id:guid}/targets` | CcManage | ContactCentreModule.Id | ContactCentreService.TargetsAsync |
| GET `/api/contact/chats` | CcAny | ContactCentreModule.Id | ContactCentreService.ChatsAsync |
| GET `/api/contact/chats/{id:guid}` | CcAny | ContactCentreModule.Id | ContactCentreService.ChatAsync, ContactCentreService.MessagesAsync |
| POST `/api/contact/chats/{id:guid}/close` | CcWork | ContactCentreModule.Id | ContactCentreService.CloseChatAsync |
| POST `/api/contact/chats/{id:guid}/reply` | CcWork | ContactCentreModule.Id | ContactCentreService.StaffWriteAsync |
| GET `/api/contact/summary` | CcAny | ContactCentreModule.Id | ContactCentreService.SummaryAsync |
| GET `/api/esign/requests` | EsgAny | ESignModule.Id | ESignService.ListAsync |
| POST `/api/esign/requests` | EsgSend | ESignModule.Id | ESignService.CreateAsync |
| GET `/api/esign/requests/{id:guid}` | EsgAny | ESignModule.Id | ESignService.GetAsync, ESignService.SignersAsync |
| POST `/api/esign/requests/{id:guid}/cancel` | EsgAny | ESignModule.Id | ESignService.GetAsync, ESignService.CancelAsync |
| GET `/api/esign/requests/{id:guid}/document` | EsgAny | ESignModule.Id | ESignService.GetAsync, DocumentService.OpenAsync |
| POST `/api/esign/signers/{id:guid}/link` | EsgSend | ESignModule.Id | ESignService.NewLinkAsync |
| POST `/api/esign/signers/{id:guid}/sign` | EsgSend | ESignModule.Id | ESignService.SignAsync |
| GET `/api/medcerts/certificates` | McAny | MedCertsModule.Id | MedCertService.ListAsync |
| POST `/api/medcerts/certificates` | McIssue | MedCertsModule.Id | MedCertService.IssueAsync |
| POST `/api/medcerts/certificates/{id:guid}/pdf` | McAny | MedCertsModule.Id | MedCertService.GetAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, SecureExportService.ExportPdfAsync |
| POST `/api/medcerts/certificates/{id:guid}/void` | McIssue | MedCertsModule.Id | MedCertService.VoidAsync |
| GET `/api/proxy/grants` | PrxAny | ProxyModule.Id | ProxyService.ListAsync |
| POST `/api/proxy/grants` | PrxManage | ProxyModule.Id | ProxyService.GrantAsync |
| POST `/api/proxy/grants/{id:guid}/link` | PrxManage | ProxyModule.Id | ProxyService.NewLinkAsync |
| POST `/api/proxy/grants/{id:guid}/revoke` | PrxManage | ProxyModule.Id | ProxyService.RevokeAsync |
| GET `/api/recordreq/requests` | RrAny | RecordRequestsModule.Id | RecordRequestService.ListAsync |
| POST `/api/recordreq/requests` | RrWork | RecordRequestsModule.Id | RecordRequestService.CreateAsync |
| GET `/api/recordreq/requests/{id:guid}` | RrAny | RecordRequestsModule.Id | RecordRequestService.GetAsync, RecordRequestService.ItemsAsync, DocumentService.ListAsync |
| POST `/api/recordreq/requests/{id:guid}/decide` | RrAny | RecordRequestsModule.Id | RecordRequestService.DecideAsync |
| POST `/api/recordreq/requests/{id:guid}/items` | RrWork | RecordRequestsModule.Id | RecordRequestService.SetItemsAsync |
| POST `/api/recordreq/requests/{id:guid}/pack` | RrRelease | RecordRequestsModule.Id | RecordRequestService.GetAsync, RecordRequestService.ItemsAsync, DocumentService.OpenAsync |
| POST `/api/s/{token}/document` | public | ESignModule.Id | ESignService.OpenByTokenAsync, DocumentService.OpenAsync |
| POST `/api/s/{token}/open` | public | ESignModule.Id | ESignService.OpenByTokenAsync |
| POST `/api/s/{token}/sign` | public | ESignModule.Id | ESignService.OpenByTokenAsync, ESignService.SignAsync |
