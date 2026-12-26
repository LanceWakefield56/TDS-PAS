import { orgCurrency, orgZone, tx, uiLocale } from './i18n';
// Small API client: same-origin cookies, CSRF header on every call, JSON in and out.
export class ApiError extends Error {
  constructor(public status: number, public body: any) { super(`HTTP ${status}`); }
}

// 0.87.0: this workstation's print location (picked in the top bar, or ?location=CODE in the start-up link – Citrix / shared desktops).
const locationKey = 'brightpas.printLocation';
try {
  const q = new URLSearchParams(window.location.search).get('location');
  if (q && /^[A-Za-z0-9_-]{1,20}$/.test(q)) localStorage.setItem(locationKey, q.toUpperCase());
} catch { /* storage blocked: addresses decide */ }
export function printLocation(): string | null { try { return localStorage.getItem(locationKey); } catch { return null; } }
export function setPrintLocation(code: string | null) { try { if (code) localStorage.setItem(locationKey, code); else localStorage.removeItem(locationKey); } catch { /* ignore */ } }
function baseHeaders(): Record<string, string> { const l = printLocation(); return l ? { 'X-BrightPAS-Request': '1', 'X-BrightPAS-Location': l } : { 'X-BrightPAS-Request': '1' }; }

export async function api<T = any>(path: string, options: { method?: string; body?: unknown } = {}): Promise<T> {
  const res = await fetch(path, {
    method: options.method ?? (options.body !== undefined ? 'POST' : 'GET'),
    credentials: 'same-origin',
    headers: { ...baseHeaders(), ...(options.body !== undefined ? { 'Content-Type': 'application/json' } : {}) },
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
  });
  const text = await res.text();
  const data = text ? JSON.parse(text) : null;
  if (res.status === 401 && !path.startsWith('/api/auth') && !path.startsWith('/api/me')) {
    window.dispatchEvent(new CustomEvent('pas:signed-out'));
  }
  if (!res.ok) throw new ApiError(res.status, data);
  return data as T;
}

export type Access = 'None' | 'ReadOnly' | 'Full';
export interface Me {
  userName: string; displayName: string; roles: string[]; permissions: string[];
  demo?: boolean;
  downtime?: { reason: string | null } | null;
  recovering?: boolean;
  trainingCopy?: boolean;
  /** 0.40.0: connected from outside the hospital network (some areas on site only). */
  external?: boolean;
  modules: Record<string, Access>;
  moduleSetup: Record<string, boolean>;
  ui?: { theme: 'auto' | 'light' | 'dark' | 'bold'; textSize: 'normal' | 'large' | 'larger'; tips: boolean; language?: string | null };
  /** 0.43.0: the organisation's starting language. */
  language?: string;
  /** 0.44.0: country, currency, time zone, tax name. */
  regional?: { country: string; currency: string; timeZone: string; taxName: string; decimals: number };
  licence: { health: string; edition: string | null; developmentKey: boolean; testBuild?: boolean; message: string | null };
}
export interface PatientSummary {
  id: string; mrn: string; nhi: string | null; nationalId?: string | null; language?: string | null; familyName: string; givenNames: string; preferredName: string | null;
  dateOfBirth: string; sex: string; isTestPatient: boolean;
}
export interface Alert { id: string; type: string; severity: string; description: string; recordedBy: string; recordedAt: string }
export interface PatientDetail extends PatientSummary {
  gender: string | null; mobilePhone: string | null; homePhone: string | null; email: string | null;
  addressLine1: string | null; addressLine2: string | null; suburb: string | null; city: string | null; postcode: string | null;
  gpPracticeHpiFacilityId: string | null; ethnicities: string[]; alerts: Alert[];
}
export interface Location { id: string; code: string; name: string; type: string; isActive: boolean }

export const Perm = {
  PatientView: 'patient.view', PatientRegister: 'patient.register', PatientEdit: 'patient.edit', PatientAlerts: 'patient.alerts.manage',
  UsersManage: 'admin.users.manage', DatabaseMove: 'admin.database.move', AuditView: 'privacy.audit.view', ModulesManage: 'admin.modules.manage', Integration: 'admin.integration.manage',
  LabsView: 'labs.view', LabsAck: 'labs.acknowledge', LabsMatch: 'labs.match',
  ScribeUse: 'scribe.use', ScribeApprove: 'scribe.approve', ScribeManage: 'scribe.manage',
  DevicesUse: 'devices.use', DevicesManage: 'devices.manage',
  QualityReport: 'quality.report', QualityView: 'quality.view', QualityManage: 'quality.manage', PolicyApprove: 'quality.policyapprove', AccrView: 'accreditation.view', AccrManage: 'accreditation.manage',
  CodingCode: 'coding.code', CodingSubmit: 'coding.submit', CodingManage: 'coding.manage',
  EstimatesBuild: 'estimates.build', EstimatesManage: 'estimates.manage',
  FormsDesign: 'forms.design', FormsApprove: 'forms.approve', FormsFill: 'forms.fill',
  ResearchBuild: 'research.build', ResearchApprove: 'research.approve',
  ClaimsView: 'claims.view', ClaimsManage: 'claims.manage', ClaimsAdmin: 'claims.admin', PaymentsTake: 'payments.take', IdentityLookup: 'identity.lookup',
  FollowUpView: 'followup.view', FollowUpRecord: 'followup.record', FollowUpPlans: 'followup.plans', FollowUpSsi: 'followup.ssi', FollowUpReport: 'followup.report',
  MedicinesView: 'medicines.view', MedicinesCatalogue: 'medicines.catalogue', MedicinesRules: 'medicines.rules', MedicinesApprove: 'medicines.approve', MedicinesReactions: 'medicines.reactions',
  EBookingsSend: 'ebookings.send', EBookingsManage: 'ebookings.manage',
  ConsentView: 'consent.view', ConsentManage: 'consent.manage', ConsentConfirm: 'consent.confirm', ConsentSheets: 'consent.sheets', ConsentApprove: 'consent.approve',
  ImagingView: 'imaging.view', ImagingImport: 'imaging.import', ImagingManage: 'imaging.manage',
  NursingView: 'nursing.view', NursingWrite: 'nursing.write', NursingManage: 'nursing.manage', NursingStaff: 'nursing.staff', NursingStaffHealth: 'nursing.staffhealth', NursingCareTeam: 'nursing.careteam',
  EdView: 'ed.view', EdArrive: 'ed.arrive', EdWrite: 'ed.write', EdManage: 'ed.manage',
  BedsView: 'beds.view', BedsRequest: 'beds.request', BedsWrite: 'beds.write', BedsManage: 'beds.manage',
  OpdView: 'outpatients.view', OpdBook: 'outpatients.book', OpdClinical: 'outpatients.clinical', OpdManage: 'outpatients.manage',
  PharmView: 'pharmacy.view', PharmRequest: 'pharmacy.request', PharmDispense: 'pharmacy.dispense', PharmCheck: 'pharmacy.check', PharmManage: 'pharmacy.manage',
  RisView: 'radiology.view', RisRequest: 'radiology.request', RisBook: 'radiology.book', RisPerform: 'radiology.perform', RisReport: 'radiology.report', RisManage: 'radiology.manage',
  LisView: 'lis.view', LisRequest: 'lis.request', LisCollect: 'lis.collect', LisTest: 'lis.test', LisAuthorise: 'lis.authorise', LisManage: 'lis.manage',
  RcmView: 'revenue.view', RcmCharge: 'revenue.charge', RcmClaim: 'revenue.claim', RcmManage: 'revenue.manage',
  DrgView: 'drg.view', DrgGroup: 'drg.group', DrgManage: 'drg.manage',
  EmpiView: 'empi.view', EmpiLink: 'empi.link', EmpiManage: 'empi.manage',
  AnalyticsView: 'analytics.view', AnalyticsManage: 'analytics.manage',
  RecView: 'records.view', RecScan: 'records.scan', RecDowntime: 'records.downtime', RecRetention: 'records.retention', RecManage: 'records.manage',
  DcmView: 'dicom.view', DcmUse: 'dicom.use', DcmManage: 'dicom.manage',
  OrdView: 'orders.view', OrdOrder: 'orders.order', OrdAssess: 'orders.assess', OrdManage: 'orders.manage',
  StaffAppUse: 'staffapp.use', StaffAppRota: 'staffapp.rota', KioskUse: 'kiosk.use', KioskManage: 'kiosk.manage', NcView: 'nursecall.view', NcAnswer: 'nursecall.answer', NcManage: 'nursecall.manage', NcFeed: 'nursecall.feed',
  PopView: 'pophealth.view', PopManage: 'pophealth.manage', PopOutreach: 'pophealth.outreach', DqView: 'dataquality.view', DqManage: 'dataquality.manage', BenchView: 'benchmarking.view', BenchManage: 'benchmarking.manage', CostView: 'costing.view', CostManage: 'costing.manage', RegView: 'registries.view', RegRecord: 'registries.record', RegSend: 'registries.send',
  EligCheck: 'eligibility.check', EligManage: 'eligibility.manage', EqView: 'equity.view', EqEdit: 'equity.edit', EqReport: 'equity.report', AubClaim: 'aubilling.claim', AubRecord: 'aubilling.record', AubPbs: 'aubilling.pbs', AubManage: 'aubilling.manage',
  WaAudit: 'wardaudits.audit', WaManage: 'wardaudits.manage', VisDesk: 'visitors.desk', VisManage: 'visitors.manage', ShSelf: 'staffhealth.self', ShManage: 'staffhealth.manage',
  AgeView: 'agedcare.view', AgeWrite: 'agedcare.write', AgeSign: 'agedcare.sign', AgeManage: 'agedcare.manage', RehView: 'rehab.view', RehWrite: 'rehab.write', RehManage: 'rehab.manage',
  StdView: 'studies.view', StdEnrol: 'studies.enrol', StdManage: 'studies.manage', StvRecord: 'studyvisits.record', StvManage: 'studyvisits.manage',
  TsafView: 'trialsafety.view', TsafRecord: 'trialsafety.record', TsafReport: 'trialsafety.report', TmedView: 'trialmeds.view', TmedDispense: 'trialmeds.dispense', TmedManage: 'trialmeds.manage', TmedUnblind: 'trialmeds.unblind',
  BioView: 'biobank.view', BioCollect: 'biobank.collect', BioManage: 'biobank.manage', RfinView: 'researchfinance.view', RfinManage: 'researchfinance.manage',
  RdatExport: 'researchdata.export', RdatMonitor: 'researchdata.monitor', RdatAnalyse: 'researchdata.analyse', RdatManage: 'researchdata.manage',
  MrecView: 'medrec.view', MrecWrite: 'medrec.write', MrecManage: 'medrec.manage', SgScreen: 'safeguarding.screen', SgView: 'safeguarding.view', SgRestraint: 'safeguarding.restraint', SgManage: 'safeguarding.manage', CphView: 'clinicalphotos.view', CphTake: 'clinicalphotos.take', CphManage: 'clinicalphotos.manage', TuView: 'theatreutil.view', TuRecord: 'theatreutil.record', TuManage: 'theatreutil.manage',
  AccessView: 'access.view', AccessReview: 'access.review', AccessManage: 'access.manage',
  ResilienceView: 'resilience.view', ResilienceRecover: 'resilience.recover', ResilienceManage: 'resilience.manage',
  AiaUse: 'aiassist.use', AiaManage: 'aiassist.manage', PumpOrder: 'pumps.order', PumpRun: 'pumps.run', PumpManage: 'pumps.manage', AlmMine: 'alarms.mine', AlmBoard: 'alarms.board', AlmManage: 'alarms.manage', AdcUse: 'cabinets.use', AdcManage: 'cabinets.manage',
  EsgSend: 'esign.send', EsgManage: 'esign.manage', CcWork: 'contact.work', CcManage: 'contact.manage', PrxView: 'proxy.view', PrxManage: 'proxy.manage', McView: 'medcerts.view', McIssue: 'medcerts.issue', RrWork: 'recordreq.work', RrRelease: 'recordreq.release',
  LreqRequest: 'labrequests.request', LreqRelease: 'labrequests.release', LreqManage: 'labrequests.manage', SbkBook: 'selfbook.book', SbkManage: 'selfbook.manage', SbkRooms: 'selfbook.rooms',
  AwLearn: 'awareness.learn', AwManage: 'awareness.manage', LmsLearn: 'training.learn', LmsManage: 'training.manage', HdRaise: 'helpdesk.raise', HdWork: 'helpdesk.work', MigRun: 'migration.run', ErpExport: 'erp.export', ErpManage: 'erp.manage',
  RptUse: 'reports.use', RptIdentifiable: 'reports.identifiable', RptManage: 'reports.manage', DwView: 'warehouse.view', DwManage: 'warehouse.manage', GovView: 'governance.view', GovRequest: 'governance.request', GovManage: 'governance.manage', RetView: 'returns.view', RetPrepare: 'returns.prepare', RetSubmit: 'returns.submit',
  XchgView: 'exchange.view', XchgShare: 'exchange.share', XchgReceive: 'exchange.receive', XchgManage: 'exchange.manage', TermView: 'terminology.view', TermManage: 'terminology.manage', EhrView: 'openehr.view', EhrCompose: 'openehr.compose', EhrManage: 'openehr.manage',
  FlowView: 'flow.view', FlowManage: 'flow.manage', CommView: 'community.view', CommWrite: 'community.write', EolView: 'endoflife.view', EolWrite: 'endoflife.write', EolMortuary: 'endoflife.mortuary', PastView: 'pastoral.view', PastRequest: 'pastoral.request', PastManage: 'pastoral.manage',
  PacksView: 'packs.view', PacksRecord: 'packs.record', PacksManage: 'packs.manage',
  RenView: 'renal.view', RenWrite: 'renal.write', BbView: 'bloodbank.view', BbLab: 'bloodbank.lab', BbTransfuse: 'bloodbank.transfuse', CardView: 'cardiology.view', CardWrite: 'cardiology.write', MedView: 'medicine.view', MedScore: 'medicine.score',
  MatView: 'maternity.view', MatWrite: 'maternity.write', IcuView: 'icu.view', IcuWrite: 'icu.write', OncView: 'oncology.view', OncPrescribe: 'oncology.prescribe', OncGive: 'oncology.give', OncManage: 'oncology.manage', MhView: 'mentalhealth.view', MhWrite: 'mentalhealth.write',
  SvcView: 'services.view', SvcRequest: 'services.request', SvcWork: 'services.work', SvcManage: 'services.manage',
  PhView: 'publichealth.view', PhNotify: 'publichealth.notify', PhInfection: 'publichealth.infection', PhImmunise: 'publichealth.immunise', PhManage: 'publichealth.manage',
  OnlinePayView: 'onlinepay.view', OnlinePayManage: 'onlinepay.manage', OnlinePaySettings: 'onlinepay.settings', OnlinePayRefund: 'onlinepay.refund', OnlinePayPlans: 'onlinepay.plans', TasksWork: 'tasks.work',
  RxView: 'prescribing.view', RxPrescribe: 'prescribing.prescribe', RxManage: 'prescribing.manage',
  TriageView: 'triage.view', TriageAssess: 'triage.assess', TriageReview: 'triage.review', TriageRules: 'triage.rules', TriageApprove: 'triage.approve',
  EndoView: 'endoscopy.view', EndoWrite: 'endoscopy.write', EndoSign: 'endoscopy.sign', EndoManage: 'endoscopy.manage',
  EmrView: 'emr.view', EmrWrite: 'emr.write', EmrControlledDrugs: 'emr.controlled-drugs',
  TheatreView: 'theatre.view', TheatreDetails: 'theatre.details', TheatreBook: 'theatre.book', TheatreManage: 'theatre.manage',
  FormsSend: 'forms.send', FormsTriage: 'forms.triage',
  BillingView: 'billing.view', BillingManage: 'billing.manage', BillingFees: 'billing.fees',
  RemindersView: 'reminders.view', RemindersManage: 'reminders.manage',
  ReferralsView: 'referrals.view', ReferralsManage: 'referrals.manage', ReferralsTriage: 'referrals.triage',
  LettersView: 'letters.view', LettersWrite: 'letters.write', LettersTemplates: 'letters.templates', OrganisationManage: 'admin.organisation.manage',
  RosterView: 'roster.view', RosterManage: 'roster.manage', PatientMerge: 'patient.merge',
  CredentialingView: 'credentialing.view', CredentialingManage: 'credentialing.manage', PortalSpecialist: 'portal.specialist', PortalManage: 'portal.manage',
  MessagingView: 'messaging.view',
  AssetsView: 'assets.view', AssetsManage: 'assets.manage', CssdProcess: 'cssd.process', CssdRelease: 'cssd.release', StockManage: 'stock.manage', PurchasingApprove: 'purchasing.approve',
} as const;

/** POSTs and saves the returned file (exports). Throws ApiError with the JSON body on refusal (e.g. password needed). */
export async function downloadPost(path: string, body: unknown): Promise<string> {
  const res = await fetch(path, { method: 'POST', credentials: 'same-origin', headers: { ...baseHeaders(), 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  if (!res.ok) { const t = await res.text(); let data: any = null; try { data = t ? JSON.parse(t) : null; } catch { /* not json */ } throw new ApiError(res.status, data); }
  const cd = res.headers.get('Content-Disposition') ?? '';
  const m = /filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i.exec(cd);
  const name = m ? decodeURIComponent(m[1] ?? m[2]) : 'download';
  const url = URL.createObjectURL(await res.blob());
  const a = document.createElement('a'); a.href = url; a.download = name; document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 10000);
  return name;
}

/** Reads a file as base64 (no data: prefix) for uploads. */
export const fileToBase64 = (f: File) => new Promise<string>((resolve, reject) => {
  const r = new FileReader(); r.onload = () => resolve(String(r.result).split(',')[1] ?? ''); r.onerror = () => reject(r.error); r.readAsDataURL(f);
});

export const fileToText = (f: File) => new Promise<string>((resolve, reject) => {
  const r = new FileReader(); r.onload = () => resolve(String(r.result)); r.onerror = () => reject(r.error); r.readAsText(f);
});
export const nzDateTime = (iso: string | null | undefined) => iso ? new Date(iso).toLocaleString(uiLocale(), { timeZone: orgZone(), day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : '—';
export const money = (n: number) => n.toLocaleString(uiLocale(), { style: 'currency', currency: orgCurrency() });
/** Today's NZ date (YYYY-MM-DD), daylight saving included, even on a PC set to another time zone. */
export const todayIso = () => new Intl.DateTimeFormat('en-CA', { timeZone: orgZone(), year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date());
export const addDays = (iso: string, n: number) => { const [y, m, d] = iso.split('-').map(Number); const x = new Date(y, m - 1, d + n); return `${x.getFullYear()}-${String(x.getMonth() + 1).padStart(2, '0')}-${String(x.getDate()).padStart(2, '0')}`; };
// 0.43.0: messages from the server are shown in the person's language when the catalogue has them.
export const errText = (e: unknown) => e instanceof ApiError ? ((e.body?.errors as string[] | undefined)?.map((m) => tx(m)).join(' ') ?? (e.body?.message ? tx(e.body.message) : undefined) ?? (e.status === 403 ? tx('You do not have access to this.') : tx('Something went wrong ({0}).', e.status))) : tx('Could not reach BrightPAS. Check your connection.');

export function formatDate(iso: string): string {
  const [y, m, d] = iso.split('-').map(Number);
  return new Date(y, m - 1, d).toLocaleDateString(uiLocale(), { day: '2-digit', month: 'short', year: 'numeric' });
}

export function age(iso: string): number {
  const [y, m, d] = iso.split('-').map(Number);
  const now = new Date();
  let a = now.getFullYear() - y;
  if (now.getMonth() + 1 < m || (now.getMonth() + 1 === m && now.getDate() < d)) a--;
  return a;
}

// Common HISO 10001 level-4 ethnicity codes for quick selection and display; any valid 5-digit code can be entered.
export const ETHNICITY_QUICK: [string, string][] = [
  ['11111', 'New Zealand European'], ['21111', 'Māori'], ['31111', 'Samoan'], ['33111', 'Tongan'], ['42100', 'Chinese'], ['43100', 'Indian'],
];
export const ethnicityName = (code: string) => ETHNICITY_QUICK.find(([k]) => k === code)?.[1] ?? null;
