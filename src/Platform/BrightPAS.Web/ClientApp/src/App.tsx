// The whole web app: signs the user in, keeps the session (who, rights, licensed modules) and holds every page address. Add the route of a new page here.
import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { Navigate, Route, Routes, useLocation, useNavigate } from 'react-router';
import { api, Me, Perm } from './api';
import { applyPrefs, cleanPrefs } from './prefs';
import Appearance from './pages/Appearance';
import DatabaseMove from './pages/DatabaseMove';
import Cssd from './pages/Cssd';
import Assets from './pages/Assets';
import Emr from './pages/Emr';
import EmrEpisode from './pages/EmrEpisode';
import Endoscopy from './pages/Endoscopy';
import EndoscopyProcedure from './pages/EndoscopyProcedure';
import Scribe from './pages/Scribe';
import ScribeSession from './pages/ScribeSession';
import Devices from './pages/Devices';
import { Quality, QualityComplaint, QualityIncident, QualityMine, ReportIncident } from './pages/Quality';
import Stock from './pages/Stock';
import Shell from './components/Shell';
import SignIn from './pages/SignIn';
import FirstAdmin from './pages/FirstAdmin';
import Home from './pages/Home';
import PatientSearch from './pages/PatientSearch';
import PatientRegister from './pages/PatientRegister';
import PatientView from './pages/PatientView';
import AdminUsers from './pages/AdminUsers';
import AuditLog from './pages/AuditLog';
import Licence from './pages/Licence';
import ModuleSetup from './pages/ModuleSetup';
import Referrals from './pages/Referrals';
import Waitlist from './pages/Waitlist';
import ReferralTargets from './pages/ReferralTargets';
import Organisation from './pages/Organisation';
import Roles from './pages/Roles';
import ListTemplates from './pages/ListTemplates';
import Letters, { LetterNew, LetterView } from './pages/Letters';
import LetterAdmin from './pages/LetterAdmin';
import Calendar from './pages/Calendar';
import Roster from './pages/Roster';
import Interfaces from './pages/Interfaces';
import LabsInbox from './pages/LabsInbox';
import LabReport from './pages/LabReport';
import TheatreLists from './pages/TheatreLists';
import FormsList from './pages/FormsList';
import FormTriage from './pages/FormTriage';
import PatientQuestionnaire from './pages/PatientQuestionnaire';
import Billing from './pages/Billing';
import BillingDocument from './pages/BillingDocument';
import BillingNew from './pages/BillingNew';
import Reminders from './pages/Reminders';
import TransferPack from './pages/TransferPack';
import IdentityQueue from './pages/IdentityQueue';
import Credentialing from './pages/Credentialing';
import SpecialistPortal from './pages/SpecialistPortal';
import PortalRequests from './pages/PortalRequests';
import MyPortal from './pages/MyPortal';
import SecuritySettings from './pages/SecuritySettings';
import Nbrs from './pages/Nbrs';
import Coding, { CodingWorkbench } from './pages/Coding';
import DymoLabels from './pages/DymoLabels';
import Estimates, { EstimateEdit, EstimatesOutbox } from './pages/Estimates';
import EstimatesFollowUp from './pages/EstimatesFollowUp';
import Tasks from './pages/Tasks';
import EstimatesAdmin from './pages/EstimatesAdmin';
import DayBoard from './pages/DayBoard';
import MyDay from './pages/MyDay';
import SystemHealth from './pages/SystemHealth';
import Resilience from './pages/Resilience';
import Access, { MySignIn } from './pages/AccessPages';
import Outbox from './pages/Outbox';
import FormDesigner, { FormEntryPage, FormVersionEditor } from './pages/FormDesigner';
import Research, { ResearchExtract } from './pages/Research';
import Claims, { ClaimPage, ClaimsSettings, EftposDay, XeroPage } from './pages/Claims';
import FollowUp, { FollowUpContact, FollowUpPlans, FollowUpReport, PatientCheckIn, SsiCase, SsiList } from './pages/FollowUp';
import Triage, { TriageAssessment, TriageReport, TriageRules } from './pages/Triage';
import Medicines from './pages/Medicines';
import Reactions from './pages/Reactions';
import RoomsBookings from './pages/RoomsBookings';
import Consent, { ConsentDetail, PatientConsent, SheetEditor } from './pages/Consent';
import Payments, { PatientPay } from './pages/Payments';
import Imaging, { ImagingStudy } from './pages/Imaging';
import Prescribing from './pages/Prescribing';
import { MessagingDashboard, MessagingInterfaces, MessagingMessage, MessagingMessages, MessagingSettings, MessagingTables } from './pages/Messaging';
import { FlowEditor, MessagingFlows } from './pages/FlowDesigner';
import Nursing from './pages/Nursing';
import Ed from './pages/Ed';
import Beds from './pages/Beds';
import Outpatients from './pages/Outpatients';
import Pharmacy from './pages/Pharmacy';
import Radiology from './pages/Radiology';
import Lis from './pages/Lis';
import Revenue from './pages/Revenue';
import Drg from './pages/Drg';
import Empi from './pages/Empi';
import Analytics from './pages/Analytics';
import PublicHealth from './pages/PublicHealth';
import Services from './pages/Services';
import Records from './pages/Records';
import Dicom from './pages/Dicom';
import Orders from './pages/Orders';
import { Icu, Maternity, MentalHealth, Oncology } from './pages/Specialties';
import { BloodBank, Cardiology, GeneralMedicine, Renal } from './pages/MedicinePages';
import Packs from './pages/Packs';
import { KioskAdmin, KioskScreen, NurseCall, StaffApp } from './pages/AppsPages';
import { Community, EndOfLife, FlowCentre, Pastoral } from './pages/CarePages';
import { Exchange, OpenEhr, Terminology } from './pages/InteropPages';
import { Governance, ReportBuilder, Returns, Warehouse } from './pages/InsightPages';
import { Awareness, Erp, Helpdesk, Migration, Practice, Training } from './pages/AdoptionPages';
import LabRequests, { TubeLabels } from './pages/LabRequests';
import Booking from './pages/Booking';
import { AuBilling, Eligibility, EquityPage, StaffHealth, Visitors, WardAudits } from './pages/EquityPages';
import { AiAssist, Alarms, Cabinets, Pumps } from './pages/SmartPages';
import { ClinicalPhotos, MedRec, Safeguarding, TheatreUtil } from './pages/SafetyPages';
import { Accreditation } from './pages/AccreditationPages';
import { AgedCare, Rehab } from './pages/AgedCarePages';
import { Policies } from './pages/PoliciesPages';
import { Studies, StudyVisits } from './pages/StudiesPages';
import { Biobank, ResearchData, ResearchFinance, StudyMonitor, TrialMeds, TrialSafety } from './pages/Research2Pages';
import { ContactCentre, ESign, MedCerts, OncReadinessPage, PatientSign, ProxyAccess, RecordRequests } from './pages/EngagementPages';
import { Benchmarking, Costing, DataQuality, PopulationHealth, Registries } from './pages/PerformancePages';
import Languages from './pages/Languages';
import Regional from './pages/Regional';
import Hospitals from './pages/Hospitals';
import FhirAccess from './pages/FhirAccess';
import DataResidency from './pages/DataResidency';
import Accessibility from './pages/Accessibility';
import Compliance from './pages/Compliance';
import MessagingBatch from './pages/MessagingBatch';
import PrivacyRequests from './pages/PrivacyRequests';
import { MappingEditor, MessagingMappings } from './pages/MappingDesigner';
import { setLanguage, setRegional, tx, uiLocale, useLanguageVersion } from './i18n';
import LanguagePicker, { DraftLanguageNote } from './components/LanguagePicker';

interface Session { me: Me | null; refresh: () => Promise<void>; signOut: () => Promise<void>; can: (perm: string) => boolean; mod: (id: string) => boolean; writable: (id: string) => boolean }
const SessionContext = createContext<Session>(null!);
export const useSession = () => useContext(SessionContext);

export default function App() {
  const [me, setMe] = useState<Me | null>(null);
  const [loading, setLoading] = useState(true);
  const [needsSetup, setNeedsSetup] = useState(false);
  const navigate = useNavigate();
  const location = useLocation();
  useLanguageVersion(); // redraw every screen when the language changes

  const refresh = useCallback(async () => {
    try { setMe(await api<Me>('/api/me')); } catch { setMe(null); }
  }, []);

  useEffect(() => {
    // Patient pages (0.42: also reached through the patient gateway) never call staff addresses.
    if (['/q/', '/c/', '/e/', '/pay/', '/my/'].some(p => location.pathname.startsWith(p))) { setLoading(false); return; }
    (async () => {
      try { setNeedsSetup((await api<{ firstAdminNeeded: boolean }>('/api/setup/status')).firstAdminNeeded); } catch { /* ignore */ }
      await refresh();
      setLoading(false);
    })();
  }, [refresh]);

  useEffect(() => {
    if (me?.ui) applyPrefs(cleanPrefs(me.ui));
    setRegional(me?.regional);
    const lang = me?.ui?.language || me?.language;
    if (lang && lang !== uiLocale()) setLanguage(lang).catch(() => { /* keep the current language */ });
  }, [me]);

  useEffect(() => {
    const onSignedOut = () => { setMe(null); navigate('/signin?expired=1', { replace: true }); };
    window.addEventListener('pas:signed-out', onSignedOut);
    return () => window.removeEventListener('pas:signed-out', onSignedOut);
  }, [navigate]);

  const signOut = useCallback(async () => {
    try { await api('/api/auth/logout', { body: {} }); } finally { setMe(null); navigate('/signin', { replace: true }); }
  }, [navigate]);

  const can = useCallback((perm: string) => !!me?.permissions.includes(perm), [me]);
  // A module appears once it is licensed AND set up (ADR 0014). Administrators also see licensed modules that still need set-up.
  const mod = useCallback((id: string) => !!me && (me.modules[id] ?? 'None') !== 'None'
    && (!!me.moduleSetup?.[id] || me.permissions.includes('admin.modules.manage')), [me]);
  const writable = useCallback((id: string) => me?.modules[id] === 'Full', [me]);

  // Patient pages: a language choice at the top (the browser's own language is used to start with).
  const patient = (r: React.ReactElement) => <><div className="patient-lang"><LanguagePicker compact /><DraftLanguageNote /></div>{r}</>;
  if (location.pathname.startsWith('/q/')) return patient(<Routes><Route path="/q/:token" element={<PatientQuestionnaire />} /></Routes>);
  if (location.pathname.startsWith('/c/')) return patient(<Routes><Route path="/c/:token" element={<PatientCheckIn />} /></Routes>);
  if (location.pathname.startsWith('/e/')) return patient(<Routes><Route path="/e/:token" element={<PatientConsent />} /></Routes>);
  if (location.pathname.startsWith('/pay/')) return patient(<Routes><Route path="/pay/:token" element={<PatientPay />} /><Route path="/pay/:token/:step" element={<PatientPay />} /></Routes>);
  if (location.pathname.startsWith('/s/')) return patient(<Routes><Route path="/s/:token" element={<PatientSign />} /></Routes>);
  if (location.pathname.startsWith('/my/')) return patient(<Routes><Route path="/my/:token" element={<MyPortal />} /></Routes>);
  if (loading) return <div className="splash"><div className="brand-mark">{tx('BrightPAS')}</div><p>{tx('Loading…')}</p></div>;

  const session: Session = { me, refresh, signOut, can, mod, writable };
  // 0.12.4: a page typed into the address bar that this person may not use says so, instead of failing on refused server calls.
  const allowed = (ok: boolean, page: React.ReactElement) => ok ? page
    : <div className="card"><h1>{tx('Not available to you')}</h1><p>{tx('Your account does not include this page. If you need it for your work, ask your BrightPAS administrator.')}</p></div>;
  const triageAny = ['triage.view', 'triage.assess', 'triage.review', 'triage.rules', 'triage.approve'].some(can);
  const medsAny = ['medicines.view', 'medicines.catalogue', 'medicines.rules', 'medicines.approve'].some(can);
  const onlinePayAny = [Perm.OnlinePayView, Perm.OnlinePayManage, Perm.OnlinePaySettings].some(can);
  const rxAny = [Perm.RxView, Perm.RxPrescribe, Perm.RxManage].some(can);
  const consentAny = [Perm.ConsentView, Perm.ConsentManage, Perm.ConsentConfirm, Perm.ConsentSheets, Perm.ConsentApprove].some(can);
  const followAny = ['followup.view', 'followup.record', 'followup.plans', 'followup.ssi', 'followup.report'].some(can);
  const publicPaths = ['/signin', '/setup'];
  if (needsSetup && location.pathname !== '/setup') return <Navigate to="/setup" replace />;
  if (!me && !publicPaths.includes(location.pathname)) return <Navigate to="/signin" replace state={{ from: location.pathname }} />;

  return (
    <SessionContext.Provider value={session}>
      <Routes>
        <Route path="/setup" element={<FirstAdmin onDone={() => { setNeedsSetup(false); navigate('/signin', { replace: true }); }} />} />
        <Route path="/signin" element={me ? <Navigate to="/" replace /> : <SignIn />} />
        <Route path="/patients/:id/labels" element={<DymoLabels />} />
        <Route path="/labrequests/:id/labels" element={<TubeLabels />} />
        <Route path="/kiosk/screen" element={allowed(mod('kiosk') && can(Perm.KioskUse), <KioskScreen />)} />
        <Route element={<Shell />}>
          <Route path="/" element={<Home />} />
          <Route path="/patients" element={allowed(can(Perm.PatientView), <PatientSearch />)} />
          <Route path="/patients/new" element={allowed(can(Perm.PatientRegister), <PatientRegister />)} />
          <Route path="/patients/:id" element={allowed(can(Perm.PatientView), <PatientView />)} />
          <Route path="/admin/users" element={allowed(can(Perm.UsersManage), <AdminUsers />)} />
          <Route path="/admin/appearance" element={allowed(can(Perm.OrganisationManage), <Appearance />)} />
          <Route path="/admin/languages" element={allowed(can(Perm.OrganisationManage), <Languages />)} />
          <Route path="/admin/regional" element={allowed(can(Perm.OrganisationManage), <Regional />)} />
          <Route path="/admin/hospitals" element={allowed(can(Perm.OrganisationManage), <Hospitals />)} />
          <Route path="/admin/fhir" element={allowed(can(Perm.OrganisationManage), <FhirAccess />)} />
          <Route path="/admin/residency" element={allowed(can(Perm.OrganisationManage), <DataResidency />)} />
          <Route path="/accessibility" element={<Accessibility />} />
          <Route path="/admin/compliance" element={allowed(can(Perm.AuditView), <Compliance />)} />
          <Route path="/privacy/requests" element={allowed(can(Perm.AuditView), <PrivacyRequests />)} />
          <Route path="/admin/database" element={allowed(can(Perm.DatabaseMove), <DatabaseMove />)} />
          <Route path="/audit" element={allowed(can(Perm.AuditView), <AuditLog />)} />
          <Route path="/admin/licence" element={allowed(can(Perm.ModulesManage), <Licence />)} />
          <Route path="/admin/modules/:id" element={allowed(can(Perm.ModulesManage), <ModuleSetup />)} />
          <Route path="/admin/referral-targets" element={<ReferralTargets />} />
          <Route path="/referrals" element={allowed(mod('referrals') && can(Perm.ReferralsView), <Referrals />)} />
          <Route path="/admin/organisation" element={allowed(can(Perm.OrganisationManage), <Organisation />)} />
          <Route path="/admin/roles" element={allowed(can(Perm.UsersManage), <Roles />)} />
          <Route path="/followup" element={allowed(mod('followup') && followAny, <FollowUp />)} />
          <Route path="/followup/ssi" element={allowed(mod('followup') && followAny, <SsiList />)} />
          <Route path="/followup/ssi/:id" element={allowed(mod('followup') && followAny, <SsiCase />)} />
          <Route path="/followup/plans" element={allowed(mod('followup') && followAny, <FollowUpPlans />)} />
          <Route path="/followup/report" element={allowed(mod('followup') && can(Perm.FollowUpReport), <FollowUpReport />)} />
          <Route path="/followup/:id" element={allowed(mod('followup') && followAny, <FollowUpContact />)} />
          <Route path="/claims" element={allowed(mod('claims') && (can(Perm.ClaimsView) || can(Perm.ClaimsManage) || can(Perm.ClaimsAdmin)), <Claims />)} />
          <Route path="/claims/settings" element={allowed(mod('claims') && (can(Perm.ClaimsAdmin) || can(Perm.LettersTemplates)), <ClaimsSettings />)} />
          <Route path="/claims/xero" element={allowed(mod('claims') && can(Perm.ClaimsManage), <XeroPage />)} />
          <Route path="/claims/eftpos" element={allowed(mod('claims') && (can(Perm.PaymentsTake) || can(Perm.ClaimsManage)), <EftposDay />)} />
          <Route path="/claims/:id" element={allowed(mod('claims') && (can(Perm.ClaimsView) || can(Perm.ClaimsManage) || can(Perm.ClaimsAdmin)), <ClaimPage />)} />
          <Route path="/research" element={allowed(mod('reporting') && (can(Perm.ResearchBuild) || can(Perm.ResearchApprove)), <Research />)} />
          <Route path="/research/:id" element={allowed(mod('reporting') && (can(Perm.ResearchBuild) || can(Perm.ResearchApprove)), <ResearchExtract />)} />
          <Route path="/forms/designer" element={allowed(mod('forms') && (can(Perm.FormsDesign) || can(Perm.FormsApprove)), <FormDesigner />)} />
          <Route path="/forms/designer/:id" element={allowed(mod('forms') && (can(Perm.FormsDesign) || can(Perm.FormsApprove) || can(Perm.FormsFill)), <FormVersionEditor />)} />
          <Route path="/forms/entry/:id" element={allowed(mod('forms') && (can(Perm.FormsDesign) || can(Perm.FormsApprove) || can(Perm.FormsFill)), <FormEntryPage />)} />
          <Route path="/outbox" element={allowed((mod('reminders') && can(Perm.RemindersView)) || (mod('letters') && can(Perm.LettersView)), <Outbox />)} />
          <Route path="/day" element={allowed(mod('theatre') && can(Perm.TheatreView), <DayBoard />)} />
          <Route path="/myday" element={allowed(mod('theatre') && can(Perm.TheatreView), <MyDay />)} />
          <Route path="/triage" element={allowed(mod('triage') && triageAny, <Triage />)} />
          <Route path="/payments" element={allowed(mod('payments') && onlinePayAny, <Payments />)} />
          <Route path="/imaging" element={allowed(mod('imaging') && [Perm.ImagingView, Perm.ImagingImport, Perm.ImagingManage].some(can), <Imaging />)} />
          <Route path="/ed" element={allowed(mod('ed') && [Perm.EdView, Perm.EdArrive, Perm.EdWrite, Perm.EdManage].some(can), <Ed />)} />
          <Route path="/beds" element={allowed(mod('beds') && [Perm.BedsView, Perm.BedsRequest, Perm.BedsWrite, Perm.BedsManage].some(can), <Beds />)} />
          <Route path="/outpatients" element={allowed(mod('outpatients') && [Perm.OpdView, Perm.OpdBook, Perm.OpdClinical, Perm.OpdManage].some(can), <Outpatients />)} />
          <Route path="/pharmacy" element={allowed(mod('pharmacy') && [Perm.PharmView, Perm.PharmRequest, Perm.PharmDispense, Perm.PharmCheck, Perm.PharmManage].some(can), <Pharmacy />)} />
          <Route path="/radiology" element={allowed(mod('radiology') && [Perm.RisView, Perm.RisRequest, Perm.RisBook, Perm.RisPerform, Perm.RisReport, Perm.RisManage].some(can), <Radiology />)} />
          <Route path="/lis" element={allowed(mod('lis') && [Perm.LisView, Perm.LisRequest, Perm.LisCollect, Perm.LisTest, Perm.LisAuthorise, Perm.LisManage].some(can), <Lis />)} />
          <Route path="/revenue" element={allowed(mod('revenue') && [Perm.RcmView, Perm.RcmCharge, Perm.RcmClaim, Perm.RcmManage].some(can), <Revenue />)} />
          <Route path="/drg" element={allowed(mod('drg') && [Perm.DrgView, Perm.DrgGroup, Perm.DrgManage].some(can), <Drg />)} />
          <Route path="/empi" element={allowed(mod('empi') && [Perm.EmpiView, Perm.EmpiLink, Perm.EmpiManage].some(can), <Empi />)} />
          <Route path="/analytics" element={allowed(mod('analytics') && [Perm.AnalyticsView, Perm.AnalyticsManage].some(can), <Analytics />)} />
          <Route path="/dicom" element={allowed(mod('dicom') && [Perm.DcmView, Perm.DcmUse, Perm.DcmManage].some(can), <Dicom />)} />
          <Route path="/orders" element={allowed(mod('orders') && [Perm.OrdView, Perm.OrdOrder, Perm.OrdAssess, Perm.OrdManage].some(can), <Orders />)} />
          <Route path="/maternity" element={allowed(mod('maternity') && [Perm.MatView, Perm.MatWrite].some(can), <Maternity />)} />
          <Route path="/icu" element={allowed(mod('icu') && [Perm.IcuView, Perm.IcuWrite].some(can), <Icu />)} />
          <Route path="/oncology" element={allowed(mod('oncology') && [Perm.OncView, Perm.OncPrescribe, Perm.OncGive, Perm.OncManage].some(can), <Oncology />)} />
          <Route path="/mentalhealth" element={allowed(mod('mentalhealth') && [Perm.MhView, Perm.MhWrite].some(can), <MentalHealth />)} />
          <Route path="/renal" element={allowed(mod('renal') && [Perm.RenView, Perm.RenWrite].some(can), <Renal />)} />
          <Route path="/bloodbank" element={allowed(mod('bloodbank') && [Perm.BbView, Perm.BbLab, Perm.BbTransfuse].some(can), <BloodBank />)} />
          <Route path="/cardiology" element={allowed(mod('cardiology') && [Perm.CardView, Perm.CardWrite].some(can), <Cardiology />)} />
          <Route path="/medscores" element={allowed(mod('medicine') && [Perm.MedView, Perm.MedScore].some(can), <GeneralMedicine />)} />
          <Route path="/packs" element={allowed(mod('packs') && [Perm.PacksView, Perm.PacksRecord, Perm.PacksManage].some(can), <Packs />)} />
          <Route path="/staffapp" element={allowed(mod('staffapp') && [Perm.StaffAppUse, Perm.StaffAppRota].some(can), <StaffApp />)} />
          <Route path="/kiosk" element={allowed(mod('kiosk') && can(Perm.KioskManage), <KioskAdmin />)} />
          <Route path="/exchange" element={allowed(mod('exchange') && [Perm.XchgView, Perm.XchgShare, Perm.XchgReceive, Perm.XchgManage].some(can), <Exchange />)} />
          <Route path="/terminology" element={allowed(mod('terminology') && [Perm.TermView, Perm.TermManage].some(can), <Terminology />)} />
          <Route path="/awareness" element={allowed(mod('awareness') && [Perm.AwLearn, Perm.AwManage].some(can), <Awareness />)} />
          <Route path="/practice/:token" element={allowed(mod('awareness') && can(Perm.AwLearn), <Practice />)} />
          <Route path="/training" element={allowed(mod('training') && [Perm.LmsLearn, Perm.LmsManage].some(can), <Training />)} />
          <Route path="/helpdesk" element={allowed(mod('helpdesk') && [Perm.HdRaise, Perm.HdWork].some(can), <Helpdesk />)} />
          <Route path="/migration" element={allowed(mod('migration') && can(Perm.MigRun), <Migration />)} />
          <Route path="/esign" element={allowed(mod('esign') && [Perm.EsgSend, Perm.EsgManage].some(can), <ESign />)} />
          <Route path="/contact" element={allowed(mod('contact') && [Perm.CcWork, Perm.CcManage].some(can), <ContactCentre />)} />
          <Route path="/proxy" element={allowed(mod('proxy') && [Perm.PrxView, Perm.PrxManage].some(can), <ProxyAccess />)} />
          <Route path="/eligibility" element={allowed(mod('eligibility') && [Perm.EligCheck, Perm.EligManage].some(can), <Eligibility />)} />
          <Route path="/equity" element={allowed(mod('equity') && [Perm.EqView, Perm.EqEdit, Perm.EqReport].some(can), <EquityPage />)} />
          <Route path="/aubilling" element={allowed(mod('aubilling') && [Perm.AubClaim, Perm.AubRecord, Perm.AubPbs, Perm.AubManage].some(can), <AuBilling />)} />
          <Route path="/wardaudits" element={allowed(mod('wardaudits') && [Perm.WaAudit, Perm.WaManage].some(can), <WardAudits />)} />
          <Route path="/visitors" element={allowed(mod('visitors') && [Perm.VisDesk, Perm.VisManage].some(can), <Visitors />)} />
          <Route path="/staffhealth" element={allowed(mod('staffhealth') && [Perm.ShSelf, Perm.ShManage].some(can), <StaffHealth />)} />
          <Route path="/aiassist" element={allowed(mod('aiassist') && [Perm.AiaUse, Perm.AiaManage].some(can), <AiAssist />)} />
          <Route path="/pumps" element={allowed(mod('pumps') && [Perm.PumpOrder, Perm.PumpRun, Perm.PumpManage].some(can), <Pumps />)} />
          <Route path="/alarms" element={allowed(mod('alarms') && [Perm.AlmMine, Perm.AlmBoard, Perm.AlmManage].some(can), <Alarms />)} />
          <Route path="/cabinets" element={allowed(mod('cabinets') && [Perm.AdcUse, Perm.AdcManage].some(can), <Cabinets />)} />
          <Route path="/medrec" element={allowed(mod('medrec') && [Perm.MrecView, Perm.MrecWrite, Perm.MrecManage].some(can), <MedRec />)} />
          <Route path="/safeguarding" element={allowed(mod('safeguarding') && [Perm.SgScreen, Perm.SgView, Perm.SgRestraint, Perm.SgManage].some(can), <Safeguarding />)} />
          <Route path="/photos" element={allowed(mod('clinicalphotos') && [Perm.CphView, Perm.CphTake, Perm.CphManage].some(can), <ClinicalPhotos />)} />
          <Route path="/theatreutil" element={allowed(mod('theatreutil') && [Perm.TuView, Perm.TuRecord, Perm.TuManage].some(can), <TheatreUtil />)} />
          <Route path="/agedcare" element={allowed(mod('agedcare') && [Perm.AgeView, Perm.AgeWrite, Perm.AgeSign, Perm.AgeManage].some(can), <AgedCare />)} />
          <Route path="/rehab" element={allowed(mod('rehab') && [Perm.RehView, Perm.RehWrite, Perm.RehManage].some(can), <Rehab />)} />
          <Route path="/studies" element={allowed(mod('studies') && [Perm.StdView, Perm.StdEnrol, Perm.StdManage].some(can), <Studies />)} />
          <Route path="/trialsafety" element={allowed(mod('trialsafety') && [Perm.TsafView, Perm.TsafRecord, Perm.TsafReport].some(can), <TrialSafety />)} />
          <Route path="/trialmeds" element={allowed(mod('trialmeds') && [Perm.TmedView, Perm.TmedDispense, Perm.TmedManage, Perm.TmedUnblind].some(can), <TrialMeds />)} />
          <Route path="/biobank" element={allowed(mod('biobank') && [Perm.BioView, Perm.BioCollect, Perm.BioManage].some(can), <Biobank />)} />
          <Route path="/researchfinance" element={allowed(mod('researchfinance') && [Perm.RfinView, Perm.RfinManage].some(can), <ResearchFinance />)} />
          <Route path="/researchdata" element={allowed(mod('researchdata') && [Perm.RdatExport, Perm.RdatAnalyse, Perm.RdatManage].some(can), <ResearchData />)} />
          <Route path="/monitor" element={allowed(mod('researchdata') && can(Perm.RdatMonitor), <StudyMonitor />)} />
          <Route path="/studyvisits" element={allowed(mod('studyvisits') && [Perm.StvRecord, Perm.StvManage].some(can), <StudyVisits />)} />
          <Route path="/medcerts" element={allowed(mod('medcerts') && [Perm.McView, Perm.McIssue].some(can), <MedCerts />)} />
          <Route path="/recordreq" element={allowed(mod('recordreq') && [Perm.RrWork, Perm.RrRelease].some(can), <RecordRequests />)} />
          <Route path="/admin/onc" element={allowed(can(Perm.OrganisationManage), <OncReadinessPage />)} />
          <Route path="/labrequests" element={allowed(mod('labrequests') && [Perm.LreqRequest, Perm.LreqRelease, Perm.LreqManage].some(can), <LabRequests />)} />
          <Route path="/booking" element={allowed(mod('selfbook') && [Perm.SbkBook, Perm.SbkManage, Perm.SbkRooms].some(can), <Booking />)} />
          <Route path="/erp" element={allowed(mod('erp') && [Perm.ErpExport, Perm.ErpManage].some(can), <Erp />)} />
          <Route path="/dataquality" element={allowed(mod('dataquality') && [Perm.DqView, Perm.DqManage].some(can), <DataQuality />)} />
          <Route path="/benchmarking" element={allowed(mod('benchmarking') && [Perm.BenchView, Perm.BenchManage].some(can), <Benchmarking />)} />
          <Route path="/costing" element={allowed(mod('costing') && [Perm.CostView, Perm.CostManage].some(can), <Costing />)} />
          <Route path="/pophealth" element={allowed(mod('pophealth') && [Perm.PopView, Perm.PopManage, Perm.PopOutreach].some(can), <PopulationHealth />)} />
          <Route path="/registries" element={allowed(mod('registries') && [Perm.RegView, Perm.RegRecord, Perm.RegSend].some(can), <Registries />)} />
          <Route path="/reports/builder" element={allowed(mod('reports') && [Perm.RptUse, Perm.RptManage].some(can), <ReportBuilder />)} />
          <Route path="/warehouse" element={allowed(mod('warehouse') && [Perm.DwView, Perm.DwManage].some(can), <Warehouse />)} />
          <Route path="/governance" element={allowed(mod('governance') && [Perm.GovView, Perm.GovRequest, Perm.GovManage].some(can), <Governance />)} />
          <Route path="/returns" element={allowed(mod('returns') && [Perm.RetView, Perm.RetPrepare, Perm.RetSubmit].some(can), <Returns />)} />
          <Route path="/openehr" element={allowed(mod('openehr') && [Perm.EhrView, Perm.EhrCompose, Perm.EhrManage].some(can), <OpenEhr />)} />
          <Route path="/flow" element={allowed(mod('flow') && [Perm.FlowView, Perm.FlowManage].some(can), <FlowCentre />)} />
          <Route path="/community" element={allowed(mod('community') && [Perm.CommView, Perm.CommWrite].some(can), <Community />)} />
          <Route path="/endoflife" element={allowed(mod('endoflife') && [Perm.EolView, Perm.EolWrite, Perm.EolMortuary].some(can), <EndOfLife />)} />
          <Route path="/pastoral" element={allowed(mod('pastoral') && [Perm.PastView, Perm.PastRequest, Perm.PastManage].some(can), <Pastoral />)} />
          <Route path="/nursecall" element={allowed(mod('nursecall') && [Perm.NcView, Perm.NcAnswer, Perm.NcManage].some(can), <NurseCall />)} />
          <Route path="/records" element={allowed(mod('records') && [Perm.RecView, Perm.RecScan, Perm.RecDowntime, Perm.RecRetention, Perm.RecManage].some(can), <Records />)} />
          <Route path="/services" element={allowed(mod('services') && [Perm.SvcView, Perm.SvcRequest, Perm.SvcWork, Perm.SvcManage].some(can), <Services />)} />
          <Route path="/publichealth" element={allowed(mod('publichealth') && [Perm.PhView, Perm.PhNotify, Perm.PhInfection, Perm.PhImmunise, Perm.PhManage].some(can), <PublicHealth />)} />
          <Route path="/nursing" element={allowed(mod('nursing') && [Perm.NursingView, Perm.NursingWrite, Perm.NursingManage, Perm.NursingStaff, Perm.NursingStaffHealth, Perm.NursingCareTeam].some(can), <Nursing />)} />
          <Route path="/imaging/studies/:id" element={allowed(mod('imaging') && (can(Perm.ImagingView) || can(Perm.ImagingImport)), <ImagingStudy />)} />
          <Route path="/prescribing" element={allowed(mod('prescribing') && rxAny, <Prescribing />)} />
          <Route path="/consent" element={allowed(mod('consent') && consentAny, <Consent />)} />
          <Route path="/consent/sheets/:id" element={allowed(mod('consent') && consentAny, <SheetEditor />)} />
          <Route path="/consent/:id" element={allowed(mod('consent') && consentAny, <ConsentDetail />)} />
          <Route path="/rooms-bookings" element={allowed(mod('ebookings') && can(Perm.EBookingsManage), <RoomsBookings />)} />
          <Route path="/reactions" element={allowed(mod('medicines') && can(Perm.MedicinesReactions), <Reactions />)} />
          <Route path="/medicines" element={allowed(mod('medicines') && medsAny, <Medicines />)} />
          <Route path="/triage/rules" element={allowed(mod('triage') && triageAny, <TriageRules />)} />
          <Route path="/triage/report" element={allowed(mod('triage') && triageAny, <TriageReport />)} />
          <Route path="/triage/:id" element={allowed(mod('triage') && triageAny, <TriageAssessment />)} />
          <Route path="/estimates" element={allowed(mod('estimates') && (can(Perm.EstimatesBuild) || can(Perm.EstimatesManage)), <Estimates />)} />
          <Route path="/estimates/new" element={allowed(mod('estimates') && can(Perm.EstimatesBuild), <EstimateEdit />)} />
 <Route path="/tasks" element={allowed(mod('messaging') && can(Perm.TasksWork), <Tasks />)} />
 <Route path="/estimates/followup" element={allowed(mod('estimates') && (can(Perm.EstimatesBuild) || can(Perm.EstimatesManage)), <EstimatesFollowUp />)} />
          <Route path="/estimates/outbox" element={allowed(mod('estimates') && can(Perm.EstimatesBuild), <EstimatesOutbox />)} />
          <Route path="/estimates/admin" element={allowed(mod('estimates') && can(Perm.EstimatesManage), <EstimatesAdmin />)} />
          <Route path="/estimates/:id" element={allowed(mod('estimates') && (can(Perm.EstimatesBuild) || can(Perm.EstimatesManage)), <EstimateEdit />)} />
          <Route path="/theatre/templates" element={allowed(mod('theatre') && can(Perm.TheatreManage), <ListTemplates />)} />
          <Route path="/calendar" element={allowed(mod('theatre') && can(Perm.TheatreView), <Calendar />)} />
          <Route path="/roster" element={allowed(mod('rostering') && can(Perm.RosterView), <Roster />)} />
          <Route path="/letters" element={allowed(mod('letters') && can(Perm.LettersView), <Letters />)} />
          <Route path="/letters/new" element={allowed(mod('letters') && can(Perm.LettersWrite), <LetterNew />)} />
          <Route path="/letters/:id" element={allowed(mod('letters') && can(Perm.LettersView), <LetterView />)} />
          <Route path="/admin/letters" element={allowed(mod('letters') && can(Perm.LettersTemplates), <LetterAdmin />)} />
          <Route path="/waitlist" element={allowed(mod('referrals') && can(Perm.ReferralsView), <Waitlist />)} />
          <Route path="/admin/interfaces" element={allowed(can(Perm.Integration), <Interfaces />)} />
          <Route path="/messaging" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingDashboard />)} />
          <Route path="/messaging/interfaces" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingInterfaces />)} />
          <Route path="/messaging/messages" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingMessages />)} />
          <Route path="/messaging/messages/:id" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingMessage />)} />
          <Route path="/messaging/flows" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingFlows />)} />
          <Route path="/messaging/flows/:id" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <FlowEditor />)} />
          <Route path="/messaging/batch" element={allowed(mod('messaging') && can(Perm.Integration), <MessagingBatch />)} />
          <Route path="/messaging/mappings" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingMappings />)} />
          <Route path="/messaging/mappings/:id" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MappingEditor />)} />
          <Route path="/messaging/tables" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingTables />)} />
          <Route path="/messaging/settings" element={allowed(mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)), <MessagingSettings />)} />
          <Route path="/labs" element={allowed(mod('labs') && can(Perm.LabsView), <LabsInbox />)} />
          <Route path="/labs/:id" element={allowed(mod('labs') && can(Perm.LabsView), <LabReport />)} />
          <Route path="/theatre" element={allowed(mod('theatre') && can(Perm.TheatreView), <TheatreLists />)} />
          <Route path="/forms" element={allowed(mod('forms') && (can(Perm.FormsTriage) || can(Perm.FormsSend)), <FormsList />)} />
          <Route path="/forms/:id" element={allowed(mod('forms') && (can(Perm.FormsTriage) || can(Perm.FormsSend)), <FormTriage />)} />
          <Route path="/billing" element={allowed(mod('billing') && can(Perm.BillingView), <Billing />)} />
          <Route path="/billing/new" element={allowed(mod('billing') && can(Perm.BillingView), <BillingNew />)} />
          <Route path="/billing/:id" element={allowed(mod('billing') && can(Perm.BillingView), <BillingDocument />)} />
          <Route path="/reminders" element={allowed(mod('reminders') && can(Perm.RemindersView), <Reminders />)} />
          <Route path="/patients/:id/transfer" element={allowed(can(Perm.PatientView), <TransferPack />)} />
          <Route path="/admin/identity" element={allowed(can(Perm.PatientMerge), <IdentityQueue />)} />
          <Route path="/credentialing" element={allowed(mod('credentialing') && can(Perm.CredentialingView), <Credentialing />)} />
          <Route path="/portal" element={allowed(mod('portal') && can(Perm.PortalSpecialist), <SpecialistPortal />)} />
          <Route path="/portal/requests" element={allowed(mod('portal') && can(Perm.PortalManage), <PortalRequests />)} />
          <Route path="/admin/security" element={allowed((can(Perm.UsersManage) || can(Perm.OrganisationManage)), <SecuritySettings />)} />
          <Route path="/admin/health" element={allowed(can(Perm.UsersManage), <SystemHealth />)} />
          <Route path="/admin/access" element={allowed([Perm.AccessView, Perm.AccessReview, Perm.AccessManage].some(can), <Access />)} />
          <Route path="/my-sign-in" element={<MySignIn />} />
          <Route path="/admin/resilience" element={allowed([Perm.ResilienceView, Perm.ResilienceRecover, Perm.ResilienceManage].some(can), <Resilience />)} />
          <Route path="/emr" element={allowed(mod('emr') && can(Perm.EmrView), <Emr />)} />
          <Route path="/emr/:bookingId" element={allowed(mod('emr') && can(Perm.EmrView), <EmrEpisode />)} />
          <Route path="/scribe" element={allowed(mod('scribe') && (can(Perm.ScribeUse) || can(Perm.ScribeManage) || can(Perm.ScribeApprove)), <Scribe />)} />
          <Route path="/devices" element={allowed(mod('devices') && (can(Perm.DevicesUse) || can(Perm.DevicesManage)), <Devices />)} />
          <Route path="/quality" element={allowed(mod('quality') && (can(Perm.QualityView) || can(Perm.QualityManage)), <Quality />)} />
          <Route path="/quality/incidents/:id" element={allowed(mod('quality') && (can(Perm.QualityView) || can(Perm.QualityManage)), <QualityIncident />)} />
          <Route path="/quality/complaints/:id" element={allowed(mod('quality') && (can(Perm.QualityView) || can(Perm.QualityManage)), <QualityComplaint />)} />
          <Route path="/policies" element={allowed(mod('quality') && can(Perm.QualityReport), <Policies />)} />
          <Route path="/accreditation" element={allowed(mod('accreditation') && [Perm.AccrView, Perm.AccrManage].some(can), <Accreditation />)} />
          <Route path="/quality/report" element={allowed(mod('quality') && can(Perm.QualityReport), <ReportIncident />)} />
          <Route path="/coding" element={allowed(mod('reporting') && (can(Perm.CodingCode) || can(Perm.CodingSubmit) || can(Perm.CodingManage)), <Coding />)} />
          <Route path="/coding/events/:id" element={allowed(mod('reporting') && (can(Perm.CodingCode) || can(Perm.CodingSubmit) || can(Perm.CodingManage)), <CodingWorkbench />)} />
          <Route path="/quality/mine" element={allowed(mod('quality') && can(Perm.QualityReport), <QualityMine />)} />
          <Route path="/scribe/:id" element={allowed(mod('scribe') && can(Perm.ScribeUse), <ScribeSession />)} />
          <Route path="/endoscopy" element={allowed(mod('endoscopy') && can(Perm.EndoView), <Endoscopy />)} />
          <Route path="/endoscopy/:bookingId" element={allowed(mod('endoscopy') && can(Perm.EndoView), <EndoscopyProcedure />)} />
          <Route path="/cssd" element={allowed(mod('assets') && can(Perm.AssetsView), <Cssd />)} />
          <Route path="/assets" element={allowed(mod('assets') && can(Perm.AssetsView), <Assets />)} />
          <Route path="/stock" element={allowed(mod('assets') && can(Perm.AssetsView), <Stock />)} />
          <Route path="/waitlist/nbrs" element={allowed(mod('referrals') && can(Perm.ReferralsView), <Nbrs />)} />
          <Route path="*" element={<div className="card"><h1>{tx('Page not found')}</h1><p>{tx('Use the menu to find what you need.')}</p></div>} />
        </Route>
      </Routes>
    </SessionContext.Provider>
  );
}
