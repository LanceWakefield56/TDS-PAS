import { Children, ReactNode, useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import { useSession } from '../App';
import { Perm } from '../api';
import DisplayMenu from './DisplayMenu';
import GoTo from './GoTo';
import { tx } from '../i18n';
import { DraftLanguageNote } from './LanguagePicker';
import { AwarenessDue, LinkGuard, ReportSuspicious } from '../pages/AdoptionPages';
import Tour from './Tour';
import PrintPlace from './PrintPlace';

const SETUP_MODULES = ['accreditation', 'agedcare', 'rehab', 'trialsafety', 'trialmeds', 'biobank', 'researchfinance', 'researchdata', 'studies', 'studyvisits', 'theatre', 'referrals', 'labs', 'forms', 'billing', 'reminders', 'letters', 'rostering', 'credentialing', 'portal', 'messaging', 'assets', 'emr', 'endoscopy', 'scribe', 'quality', 'devices', 'reporting', 'estimates', 'triage', 'medicines', 'followup', 'claims', 'ebookings', 'consent', 'payments', 'prescribing', 'imaging', 'nursing', 'ed', 'beds', 'outpatients', 'pharmacy', 'radiology', 'lis', 'revenue', 'drg', 'empi', 'analytics', 'publichealth', 'services', 'records', 'dicom', 'orders', 'maternity', 'icu', 'oncology', 'mentalhealth', 'renal', 'bloodbank', 'cardiology', 'packs', 'staffapp', 'kiosk', 'nursecall', 'medicine', 'flow', 'community', 'endoflife', 'pastoral', 'exchange', 'terminology', 'openehr', 'reports', 'warehouse', 'governance', 'returns', 'dataquality', 'benchmarking', 'costing', 'registries', 'pophealth', 'awareness', 'training', 'helpdesk', 'migration', 'erp', 'labrequests', 'selfbook', 'esign', 'contact', 'proxy', 'medcerts', 'recordreq', 'eligibility', 'equity', 'aubilling', 'wardaudits', 'visitors', 'staffhealth', 'aiassist', 'pumps', 'alarms', 'cabinets', 'medrec', 'safeguarding', 'clinicalphotos', 'theatreutil'];

export default function Shell() {
  const { me, signOut, can, mod } = useSession();
  const [open, setOpen] = useState(false);
  const location = useLocation();
  useEffect(() => setOpen(false), [location.pathname]);
  const lic = me?.licence;
  // Licensed modules that still need their guided set-up (administrators only).
  const setupCount = me && can(Perm.ModulesManage) ? Object.entries(me.modules).filter(([id, a]) => a === 'Full' && !me.moduleSetup?.[id] && SETUP_MODULES.includes(id)).length : 0;
  const showLicence = lic && (lic.health !== 'Valid' || lic.developmentKey || lic.testBuild);

  return (
    <div className="shell">
      <a className="skip-link" href="#main">{tx('Skip to the page')}</a>
      <header className="topbar">
        <div className="brand">
          <button className="menu-btn" aria-expanded={open} aria-controls="mainnav" onClick={() => setOpen(!open)}>
            <span aria-hidden="true">☰</span><span className="sr-only">{tx('Menu')}</span>
          </button>
          <span className="brand-mark">{tx('BP')}</span><span className="brand-name" title={tx('BrightPAS – Patient & Hospital Management System')}>{tx('BrightPAS')}</span><span className="brand-org">{tx('Tasman Day Surgery')}</span>
        </div>
        <div className="user">
          <div className="top-tools"><GoTo /><DisplayMenu />{can(Perm.PatientView) && <PrintPlace />}</div>
          {mod('awareness') && can(Perm.AwLearn) && <ReportSuspicious small />}
          <span className="user-name">{me?.displayName}</span>
          <span className="user-role">{me?.roles.join(', ')}</span>
          <NavLink to="/my-sign-in" className="btn btn-light btn-small">{tx('My sign-in')}</NavLink>
          <NavLink to="/accessibility" className="btn btn-light btn-small">{tx('Accessibility')}</NavLink>
          <button className="btn btn-light btn-small" onClick={signOut}>{tx('Sign out')}</button>
        </div>
      </header>
      {me?.external && (
        <div className="external-bar" role="status">{tx('You are connected from outside the hospital network – administration screens are only available on site or over the VPN.')}</div>
      )}
      {me?.downtime && <div className="error" role="alert"><strong>{tx('DOWNTIME – BrightPAS is read-only.')}</strong>{' '}{me.downtime.reason}{' '}{tx('Use the downtime pack and paper forms; enter them afterwards.')}</div>}
      {me?.trainingCopy && <div className="demo-bar" role="status"><strong>{tx('TRAINING COPY')}</strong>{' '}{tx('– patient details are made up and nothing is sent to other systems. Clinical notes are still real: keep them private.')}</div>}
      {me?.recovering && <div className="external-bar" role="status"><strong>{tx('Recovery in progress.')}</strong>{' '}{tx('Some parts of BrightPAS are coming back soon, in the agreed order. Use the paper fallback for anything that says so.')}</div>}
      {me?.demo && (
        <div className="demo-bar" role="status"><strong>{tx('DEMONSTRATION SYSTEM')}</strong>{' '}{tx('– every patient, staff member and number here is invented. Never enter real patient information.')}</div>
      )}
      <DraftLanguageNote />
      <AwarenessDue />
      <LinkGuard />
      {mod('training') && <Tour />}
      {showLicence && (
        <div className={`licence-bar ${lic.health === 'Valid' || lic.health === 'ExpiringSoon' ? '' : 'warn'}`} role="status">
          {lic.testBuild && <strong>{tx('Test build – licence keys switched off, all modules available. Not for real patient data.')}{' '}</strong>}
          {lic.developmentKey && <strong>{tx('Sandbox licence – not for real patient data.')}{' '}</strong>}
          {lic.message}
          {can(Perm.ModulesManage) && <> <Link to="/admin/licence">{tx('Licence details')}</Link></>}
        </div>
      )}
      <div className="body">
        <nav id="mainnav" className={`sidenav ${open ? 'open' : ''}`} aria-label={tx('Main menu')}>
          <NavLink to="/" end className="primary-nav">{tx('My list')}</NavLink>
          {can(Perm.PatientView) && <NavLink to="/patients" end className="primary-nav">{tx('Patients')}</NavLink>}
          {mod('theatre') && can(Perm.TheatreView) && <NavLink to="/myday" className="primary-nav">{tx('My day')}</NavLink>}
          {mod('staffapp') && [Perm.StaffAppUse, Perm.StaffAppRota].some(can) && <NavLink to="/staffapp" className="primary-nav">{tx('Staff app')}</NavLink>}
          {mod('theatre') && can(Perm.TheatreView) && <NavLink to="/day" className="primary-nav">{tx('Theatre day')}</NavLink>}
          {mod('followup') && (can(Perm.FollowUpView) || can(Perm.FollowUpRecord) || can(Perm.FollowUpSsi)) && <NavLink to="/followup" end className="primary-nav">{tx('Follow-up')}</NavLink>}
          {mod('messaging') && can(Perm.TasksWork) && <NavLink to="/tasks" className="primary-nav">{tx('Tasks')}</NavLink>}
          {can(Perm.PatientRegister) && <NavLink to="/patients/new">{tx('Register a patient')}</NavLink>}

          <Group title={tx('Before surgery')} paths={['/rooms-bookings', '/booking', '/esign', '/contact', '/proxy', '/medcerts', '/eligibility', '/equity', '/consent', '/referrals', '/waitlist', '/estimates', '/forms', '/triage', '/reminders', '/letters', '/portal', '/calendar', '/outbox']}>
            {mod('ebookings') && can(Perm.EBookingsManage) && <NavLink to="/rooms-bookings">{tx('Bookings from rooms')}</NavLink>}
            {mod('selfbook') && [Perm.SbkBook, Perm.SbkManage, Perm.SbkRooms].some(can) && <NavLink to="/booking">{tx('Online booking')}</NavLink>}
            {mod('contact') && [Perm.CcWork, Perm.CcManage].some(can) && <NavLink to="/contact">{tx('Contact centre')}</NavLink>}
            {mod('esign') && [Perm.EsgSend, Perm.EsgManage].some(can) && <NavLink to="/esign">{tx('E-signature')}</NavLink>}
            {mod('proxy') && [Perm.PrxView, Perm.PrxManage].some(can) && <NavLink to="/proxy">{tx('Family and carer access')}</NavLink>}
            {mod('medcerts') && [Perm.McView, Perm.McIssue].some(can) && <NavLink to="/medcerts">{tx('Medical certificates')}</NavLink>}
            {mod('eligibility') && [Perm.EligCheck, Perm.EligManage].some(can) && <NavLink to="/eligibility">{tx('Funding eligibility')}</NavLink>}
            {mod('equity') && [Perm.EqView, Perm.EqEdit, Perm.EqReport].some(can) && <NavLink to="/equity">{tx('Whānau and equity')}</NavLink>}
            {mod('consent') && [Perm.ConsentView, Perm.ConsentManage, Perm.ConsentConfirm, Perm.ConsentSheets, Perm.ConsentApprove].some(can) && <NavLink to="/consent">{tx('Consent')}</NavLink>}
            {mod('referrals') && can(Perm.ReferralsView) && <NavLink to="/referrals">{tx('Referrals')}</NavLink>}
            {mod('referrals') && can(Perm.ReferralsView) && <NavLink to="/waitlist">{tx('Waitlist')}</NavLink>}
            {mod('estimates') && (can(Perm.EstimatesBuild) || can(Perm.EstimatesManage)) && <NavLink to="/estimates" end>{tx('Procedure estimates')}</NavLink>}
            {mod('estimates') && (can(Perm.EstimatesBuild) || can(Perm.EstimatesManage)) && <NavLink to="/estimates/followup">{tx('Estimate follow-up')}</NavLink>}
            {mod('estimates') && can(Perm.EstimatesBuild) && <NavLink to="/estimates/outbox">{tx('Estimate outbox')}</NavLink>}
            {mod('forms') && (can(Perm.FormsTriage) || can(Perm.FormsSend)) && <NavLink to="/forms" end>{tx('Pre-admission forms')}</NavLink>}
            {mod('triage') && (can(Perm.TriageView) || can(Perm.TriageAssess) || can(Perm.TriageReview) || can(Perm.TriageRules)) && <NavLink to="/triage" end>{tx('Triage')}</NavLink>}
            {mod('theatre') && can(Perm.TheatreView) && <NavLink to="/calendar">{tx('Calendar')}</NavLink>}
            {mod('reminders') && can(Perm.RemindersView) && <NavLink to="/reminders">{tx('SMS & email')}</NavLink>}
            {((mod('reminders') && can(Perm.RemindersView)) || (mod('letters') && can(Perm.LettersView))) && <NavLink to="/outbox">{tx('Outbox')}</NavLink>}
            {mod('letters') && can(Perm.LettersView) && <NavLink to="/letters" end>{tx('Letters')}</NavLink>}
            {mod('portal') && can(Perm.PortalSpecialist) && <NavLink to="/portal" end>{tx('My TDS patients')}</NavLink>}
            {mod('portal') && can(Perm.PortalManage) && <NavLink to="/portal/requests">{tx('Portal requests')}</NavLink>}
          </Group>
          <Group title={tx('Day of surgery')} paths={['/flow', '/ed', '/visitors', '/alarms', '/pumps', '/safeguarding', '/photos', '/theatreutil', '/wardaudits', '/beds', '/outpatients', '/kiosk', '/theatre', '/emr', '/endoscopy', '/nursing', '/nursecall', '/scribe', '/devices', '/cssd']}>
            {mod('flow') && [Perm.FlowView, Perm.FlowManage].some(can) && <NavLink to="/flow">{tx('Command centre')}</NavLink>}
            {mod('ed') && [Perm.EdView, Perm.EdArrive, Perm.EdWrite, Perm.EdManage].some(can) && <NavLink to="/ed">{tx('Emergency department')}</NavLink>}
            {mod('visitors') && [Perm.VisDesk, Perm.VisManage].some(can) && <NavLink to="/visitors">{tx('Visitors')}</NavLink>}
            {mod('alarms') && [Perm.AlmMine, Perm.AlmBoard, Perm.AlmManage].some(can) && <NavLink to="/alarms">{tx('Alarms')}</NavLink>}
            {mod('pumps') && [Perm.PumpOrder, Perm.PumpRun, Perm.PumpManage].some(can) && <NavLink to="/pumps">{tx('Smart pumps')}</NavLink>}
            {mod('safeguarding') && [Perm.SgScreen, Perm.SgView, Perm.SgRestraint, Perm.SgManage].some(can) && <NavLink to="/safeguarding">{tx('Safeguarding')}</NavLink>}
            {mod('clinicalphotos') && [Perm.CphView, Perm.CphTake, Perm.CphManage].some(can) && <NavLink to="/photos">{tx('Clinical photos')}</NavLink>}
            {mod('theatreutil') && [Perm.TuView, Perm.TuRecord, Perm.TuManage].some(can) && <NavLink to="/theatreutil">{tx('Theatre utilisation')}</NavLink>}
            {mod('wardaudits') && [Perm.WaAudit, Perm.WaManage].some(can) && <NavLink to="/wardaudits">{tx('Ward audits')}</NavLink>}
            {mod('beds') && [Perm.BedsView, Perm.BedsRequest, Perm.BedsWrite, Perm.BedsManage].some(can) && <NavLink to="/beds">{tx('Beds & admissions')}</NavLink>}
            {mod('outpatients') && [Perm.OpdView, Perm.OpdBook, Perm.OpdClinical, Perm.OpdManage].some(can) && <NavLink to="/outpatients">{tx('Outpatient clinics')}</NavLink>}
            {mod('kiosk') && can(Perm.KioskManage) && <NavLink to="/kiosk">{tx('Patient kiosk')}</NavLink>}
            {mod('theatre') && can(Perm.TheatreView) && <NavLink to="/theatre" end>{tx('Theatre lists')}</NavLink>}
            {mod('emr') && can(Perm.EmrView) && <NavLink to="/emr">{tx('Clinical record')}</NavLink>}
            {mod('endoscopy') && can(Perm.EndoView) && <NavLink to="/endoscopy">{tx('Endoscopy')}</NavLink>}
            {mod('nursecall') && [Perm.NcView, Perm.NcAnswer, Perm.NcManage].some(can) && <NavLink to="/nursecall">{tx('Nurse call')}</NavLink>}
            {mod('nursing') && [Perm.NursingView, Perm.NursingWrite, Perm.NursingManage, Perm.NursingStaff, Perm.NursingStaffHealth, Perm.NursingCareTeam].some(can) && <NavLink to="/nursing">{tx('Ward & nursing')}</NavLink>}
            {mod('scribe') && (can(Perm.ScribeUse) || can(Perm.ScribeManage) || can(Perm.ScribeApprove)) && <NavLink to="/scribe">{tx('Scribe')}</NavLink>}
            {mod('devices') && (can(Perm.DevicesUse) || can(Perm.DevicesManage)) && <NavLink to="/devices">{tx('Monitors & SaferSleep')}</NavLink>}
            {mod('assets') && can(Perm.AssetsView) && <NavLink to="/cssd">{tx('Sterile services (CSSD)')}</NavLink>}
          </Group>
          <Group title={tx('Clinical services')} paths={['/pharmacy', '/medrec', '/cabinets', '/aiassist', '/radiology', '/lis', '/labrequests', '/medicines', '/reactions', '/prescribing', '/imaging', '/dicom', '/orders']}>
            {mod('pharmacy') && [Perm.PharmView, Perm.PharmRequest, Perm.PharmDispense, Perm.PharmCheck, Perm.PharmManage].some(can) && <NavLink to="/pharmacy">{tx('Pharmacy')}</NavLink>}
            {mod('medrec') && [Perm.MrecView, Perm.MrecWrite, Perm.MrecManage].some(can) && <NavLink to="/medrec">{tx('Medicines reconciliation')}</NavLink>}
            {mod('cabinets') && [Perm.AdcUse, Perm.AdcManage].some(can) && <NavLink to="/cabinets">{tx('Dispensing cabinets')}</NavLink>}
            {mod('aiassist') && [Perm.AiaUse, Perm.AiaManage].some(can) && <NavLink to="/aiassist">{tx('AI assistant')}</NavLink>}
            {mod('radiology') && [Perm.RisView, Perm.RisRequest, Perm.RisBook, Perm.RisPerform, Perm.RisReport, Perm.RisManage].some(can) && <NavLink to="/radiology">{tx('Radiology')}</NavLink>}
            {mod('lis') && [Perm.LisView, Perm.LisRequest, Perm.LisCollect, Perm.LisTest, Perm.LisAuthorise, Perm.LisManage].some(can) && <NavLink to="/lis">{tx('Laboratory')}</NavLink>}
            {mod('labrequests') && [Perm.LreqRequest, Perm.LreqRelease, Perm.LreqManage].some(can) && <NavLink to="/labrequests">{tx('Lab requests')}</NavLink>}
            {mod('medicines') && (can(Perm.MedicinesView) || can(Perm.MedicinesCatalogue) || can(Perm.MedicinesRules) || can(Perm.MedicinesApprove)) && <NavLink to="/medicines">{tx('Medicines')}</NavLink>}
            {mod('medicines') && can(Perm.MedicinesReactions) && <NavLink to="/reactions">{tx('Reaction reports')}</NavLink>}
            {mod('prescribing') && [Perm.RxView, Perm.RxPrescribe, Perm.RxManage].some(can) && <NavLink to="/prescribing">{tx('Prescribing')}</NavLink>}
            {mod('imaging') && [Perm.ImagingView, Perm.ImagingImport, Perm.ImagingManage].some(can) && <NavLink to="/imaging">{tx('Imaging (X-ray, scans)')}</NavLink>}
            {mod('dicom') && [Perm.DcmView, Perm.DcmUse, Perm.DcmManage].some(can) && <NavLink to="/dicom">{tx('DICOM services')}</NavLink>}
            {mod('orders') && [Perm.OrdView, Perm.OrdOrder, Perm.OrdAssess, Perm.OrdManage].some(can) && <NavLink to="/orders">{tx('Orders and alerts')}</NavLink>}
          </Group>
          <Group title={tx('Specialties and care')} paths={['/agedcare', '/rehab', '/maternity', '/icu', '/oncology', '/mentalhealth', '/renal', '/bloodbank', '/cardiology', '/medscores', '/packs', '/community', '/endoflife', '/pastoral']}>
            {mod('agedcare') && [Perm.AgeView, Perm.AgeWrite, Perm.AgeSign, Perm.AgeManage].some(can) && <NavLink to="/agedcare">{tx('Aged care')}</NavLink>}
            {mod('rehab') && [Perm.RehView, Perm.RehWrite, Perm.RehManage].some(can) && <NavLink to="/rehab">{tx('Rehab')}</NavLink>}
            {mod('maternity') && [Perm.MatView, Perm.MatWrite].some(can) && <NavLink to="/maternity">{tx('Maternity')}</NavLink>}
            {mod('icu') && [Perm.IcuView, Perm.IcuWrite].some(can) && <NavLink to="/icu">{tx('Intensive care')}</NavLink>}
            {mod('oncology') && [Perm.OncView, Perm.OncPrescribe, Perm.OncGive, Perm.OncManage].some(can) && <NavLink to="/oncology">{tx('Oncology')}</NavLink>}
            {mod('mentalhealth') && [Perm.MhView, Perm.MhWrite].some(can) && <NavLink to="/mentalhealth">{tx('Mental health')}</NavLink>}
            {mod('renal') && [Perm.RenView, Perm.RenWrite].some(can) && <NavLink to="/renal">{tx('Renal dialysis')}</NavLink>}
            {mod('bloodbank') && [Perm.BbView, Perm.BbLab, Perm.BbTransfuse].some(can) && <NavLink to="/bloodbank">{tx('Blood bank')}</NavLink>}
            {mod('cardiology') && [Perm.CardView, Perm.CardWrite].some(can) && <NavLink to="/cardiology">{tx('Cardiology')}</NavLink>}
            {mod('medicine') && [Perm.MedView, Perm.MedScore].some(can) && <NavLink to="/medscores">{tx('Medicine scores')}</NavLink>}
            {mod('packs') && [Perm.PacksView, Perm.PacksRecord, Perm.PacksManage].some(can) && <NavLink to="/packs">{tx('Specialty packs')}</NavLink>}
            {mod('community') && [Perm.CommView, Perm.CommWrite].some(can) && <NavLink to="/community">{tx('Home care & virtual wards')}</NavLink>}
            {mod('endoflife') && [Perm.EolView, Perm.EolWrite, Perm.EolMortuary].some(can) && <NavLink to="/endoflife">{tx('End of life & mortuary')}</NavLink>}
            {mod('pastoral') && [Perm.PastView, Perm.PastRequest, Perm.PastManage].some(can) && <NavLink to="/pastoral">{tx('Chaplaincy & feedback')}</NavLink>}
          </Group>
          <Group title={tx('After surgery')} paths={['/labs', '/aubilling', '/billing', '/payments', '/claims', '/revenue', '/coding', '/drg', '/followup/ssi', '/followup/report']}>
            {mod('labs') && can(Perm.LabsView) && <NavLink to="/labs">{tx('Lab results')}</NavLink>}
            {mod('followup') && (can(Perm.FollowUpView) || can(Perm.FollowUpSsi)) && <NavLink to="/followup/ssi">{tx('SSI surveillance')}</NavLink>}
            {mod('followup') && can(Perm.FollowUpReport) && <NavLink to="/followup/report">{tx('Follow-up report')}</NavLink>}
            {mod('billing') && can(Perm.BillingView) && <NavLink to="/billing">{tx('Invoices & payments')}</NavLink>}
            {mod('aubilling') && [Perm.AubClaim, Perm.AubRecord, Perm.AubPbs, Perm.AubManage].some(can) && <NavLink to="/aubilling">{tx('Australian billing')}</NavLink>}
            {mod('payments') && [Perm.OnlinePayView, Perm.OnlinePayManage, Perm.OnlinePaySettings].some(can) && <NavLink to="/payments">{tx('Online payments')}</NavLink>}
            {mod('claims') && (can(Perm.ClaimsView) || can(Perm.ClaimsManage) || can(Perm.ClaimsAdmin)) && <NavLink to="/claims" end>{tx('ACC & insurer claims')}</NavLink>}
            {mod('revenue') && [Perm.RcmView, Perm.RcmCharge, Perm.RcmClaim, Perm.RcmManage].some(can) && <NavLink to="/revenue">{tx('Revenue cycle')}</NavLink>}
            {mod('claims') && can(Perm.PaymentsTake) && !can(Perm.ClaimsView) && <NavLink to="/claims/eftpos">{tx('EFTPOS today')}</NavLink>}
            {mod('reporting') && (can(Perm.CodingCode) || can(Perm.CodingSubmit) || can(Perm.CodingManage)) && <NavLink to="/coding">{tx('Coding & reporting')}</NavLink>}
            {mod('drg') && [Perm.DrgView, Perm.DrgGroup, Perm.DrgManage].some(can) && <NavLink to="/drg">{tx('DRG and casemix')}</NavLink>}
          </Group>
          <Group title={tx('Running TDS')} paths={['/policies', '/accreditation', '/quality/report', '/quality/mine', '/quality', '/roster', '/assets', '/stock', '/credentialing', '/admin/identity', '/empi', '/publichealth', '/services', '/records']}>
            {mod('quality') && can(Perm.QualityReport) && <NavLink to="/quality/report">{tx('Report an incident')}</NavLink>}
            {mod('quality') && can(Perm.QualityReport) && <NavLink to="/quality/mine">{tx('Policies & my reports')}</NavLink>}
            {mod('quality') && can(Perm.QualityReport) && <NavLink to="/policies">{tx('Policies and procedures')}</NavLink>}
            {mod('quality') && (can(Perm.QualityView) || can(Perm.QualityManage)) && <NavLink to="/quality" end>{tx('Quality')}</NavLink>}
            {mod('accreditation') && [Perm.AccrView, Perm.AccrManage].some(can) && <NavLink to="/accreditation">{tx('Accreditation')}</NavLink>}
            {mod('rostering') && can(Perm.RosterView) && <NavLink to="/roster">{tx('Roster')}</NavLink>}
            {mod('assets') && can(Perm.AssetsView) && <NavLink to="/assets">{tx('Assets & equipment')}</NavLink>}
            {mod('assets') && can(Perm.AssetsView) && <NavLink to="/stock">{tx('Stock & purchasing')}</NavLink>}
            {mod('credentialing') && can(Perm.CredentialingView) && <NavLink to="/credentialing">{tx('Credentialing')}</NavLink>}
            {can(Perm.PatientMerge) && <NavLink to="/admin/identity">{tx('Identity checks')}</NavLink>}
            {mod('empi') && [Perm.EmpiView, Perm.EmpiLink, Perm.EmpiManage].some(can) && <NavLink to="/empi">{tx('Master patient index')}</NavLink>}
            {mod('publichealth') && [Perm.PhView, Perm.PhNotify, Perm.PhInfection, Perm.PhImmunise, Perm.PhManage].some(can) && <NavLink to="/publichealth">{tx('Public health & infection')}</NavLink>}
            {mod('services') && [Perm.SvcView, Perm.SvcRequest, Perm.SvcWork, Perm.SvcManage].some(can) && <NavLink to="/services">{tx('Support services')}</NavLink>}
            {mod('records') && [Perm.RecView, Perm.RecScan, Perm.RecDowntime, Perm.RecRetention, Perm.RecManage].some(can) && <NavLink to="/records">{tx('Records & downtime')}</NavLink>}
          </Group>
          <Group title={tx('Staff and support')} paths={['/awareness', '/staffhealth', '/training', '/helpdesk', '/migration', '/erp']}>
            {mod('awareness') && [Perm.AwLearn, Perm.AwManage].some(can) && <NavLink to="/awareness">{tx('Security awareness')}</NavLink>}
            {mod('training') && [Perm.LmsLearn, Perm.LmsManage].some(can) && <NavLink to="/training">{tx('Training')}</NavLink>}
            {mod('staffhealth') && [Perm.ShSelf, Perm.ShManage].some(can) && <NavLink to="/staffhealth">{tx('Staff health')}</NavLink>}
            {mod('helpdesk') && [Perm.HdRaise, Perm.HdWork].some(can) && <NavLink to="/helpdesk">{tx('IT helpdesk')}</NavLink>}
            {mod('migration') && can(Perm.MigRun) && <NavLink to="/migration">{tx('Data migration')}</NavLink>}
            {mod('erp') && [Perm.ErpExport, Perm.ErpManage].some(can) && <NavLink to="/erp">{tx('Finance & payroll links')}</NavLink>}
          </Group>
          <Group title={tx('Data and reporting')} paths={['/analytics', '/dataquality', '/benchmarking', '/costing', '/registries', '/pophealth', '/reports/builder', '/warehouse', '/governance', '/returns', '/research', '/studies', '/studyvisits', '/trialsafety', '/trialmeds', '/biobank', '/researchfinance', '/researchdata', '/monitor', '/exchange', '/terminology', '/openehr']}>
            {mod('analytics') && [Perm.AnalyticsView, Perm.AnalyticsManage].some(can) && <NavLink to="/analytics">{tx('Analytics')}</NavLink>}
            {mod('exchange') && [Perm.XchgView, Perm.XchgShare, Perm.XchgReceive, Perm.XchgManage].some(can) && <NavLink to="/exchange">{tx('Record exchange')}</NavLink>}
            {mod('terminology') && [Perm.TermView, Perm.TermManage].some(can) && <NavLink to="/terminology">{tx('Terminology')}</NavLink>}
            {mod('dataquality') && [Perm.DqView, Perm.DqManage].some(can) && <NavLink to="/dataquality">{tx('Data quality')}</NavLink>}
            {mod('benchmarking') && [Perm.BenchView, Perm.BenchManage].some(can) && <NavLink to="/benchmarking">{tx('Benchmarking')}</NavLink>}
            {mod('costing') && [Perm.CostView, Perm.CostManage].some(can) && <NavLink to="/costing">{tx('Costing')}</NavLink>}
            {mod('registries') && [Perm.RegView, Perm.RegRecord, Perm.RegSend].some(can) && <NavLink to="/registries">{tx('Registries')}</NavLink>}
            {mod('pophealth') && [Perm.PopView, Perm.PopManage, Perm.PopOutreach].some(can) && <NavLink to="/pophealth">{tx('Population health')}</NavLink>}
            {mod('reports') && [Perm.RptUse, Perm.RptManage].some(can) && <NavLink to="/reports/builder">{tx('Report builder')}</NavLink>}
            {mod('warehouse') && [Perm.DwView, Perm.DwManage].some(can) && <NavLink to="/warehouse">{tx('Data warehouse')}</NavLink>}
            {mod('governance') && [Perm.GovView, Perm.GovRequest, Perm.GovManage].some(can) && <NavLink to="/governance">{tx('Data governance')}</NavLink>}
            {mod('returns') && [Perm.RetView, Perm.RetPrepare, Perm.RetSubmit].some(can) && <NavLink to="/returns">{tx('Government returns')}</NavLink>}
            {mod('openehr') && [Perm.EhrView, Perm.EhrCompose, Perm.EhrManage].some(can) && <NavLink to="/openehr">{tx('openEHR')}</NavLink>}
            {mod('reporting') && (can(Perm.ResearchBuild) || can(Perm.ResearchApprove)) && <NavLink to="/research">{tx('De-identified reports')}</NavLink>}
            {mod('studies') && [Perm.StdView, Perm.StdEnrol, Perm.StdManage].some(can) && <NavLink to="/studies">{tx('Research studies')}</NavLink>}
            {mod('studyvisits') && [Perm.StvRecord, Perm.StvManage].some(can) && <NavLink to="/studyvisits">{tx('Study visits')}</NavLink>}
            {mod('trialsafety') && [Perm.TsafView, Perm.TsafRecord, Perm.TsafReport].some(can) && <NavLink to="/trialsafety">{tx('Trial adverse events')}</NavLink>}
            {mod('trialmeds') && [Perm.TmedView, Perm.TmedDispense, Perm.TmedManage, Perm.TmedUnblind].some(can) && <NavLink to="/trialmeds">{tx('Trial medicines')}</NavLink>}
            {mod('biobank') && [Perm.BioView, Perm.BioCollect, Perm.BioManage].some(can) && <NavLink to="/biobank">{tx('Samples and biobank')}</NavLink>}
            {mod('researchfinance') && [Perm.RfinView, Perm.RfinManage].some(can) && <NavLink to="/researchfinance">{tx('Research finance')}</NavLink>}
            {mod('researchdata') && [Perm.RdatExport, Perm.RdatAnalyse, Perm.RdatManage].some(can) && <NavLink to="/researchdata">{tx('Research data')}</NavLink>}
            {mod('researchdata') && can(Perm.RdatMonitor) && <NavLink to="/monitor">{tx('Study monitoring')}</NavLink>}
          </Group>
          <Group title={<>{tx('Administration')}{setupCount > 0 && <span className="count">{setupCount}</span>}</>} paths={['/admin/organisation', '/recordreq', '/admin/onc', '/admin/users', '/admin/roles', '/admin/security', '/admin/health', '/admin/resilience', '/admin/letters', '/admin/licence', '/admin/modules', '/messaging', '/admin/interfaces', '/admin/appearance', '/admin/languages', '/admin/regional', '/admin/hospitals', '/admin/fhir', '/admin/residency', '/admin/compliance', '/privacy/requests', '/admin/database', '/audit', '/theatre/templates', '/triage/rules', '/estimates/admin', '/followup/plans', '/forms/designer']}>
            {can(Perm.OrganisationManage) && <NavLink to="/admin/organisation">{tx('Organisation set-up')}</NavLink>}
            {mod('theatre') && can(Perm.TheatreManage) && <NavLink to="/theatre/templates">{tx('Regular theatre lists')}</NavLink>}
            {mod('triage') && (can(Perm.TriageRules) || can(Perm.TriageApprove)) && <NavLink to="/triage/rules">{tx('Triage rules')}</NavLink>}
            {mod('estimates') && can(Perm.EstimatesManage) && <NavLink to="/estimates/admin">{tx('Estimates admin')}</NavLink>}
            {mod('followup') && can(Perm.FollowUpPlans) && <NavLink to="/followup/plans">{tx('Follow-up plans')}</NavLink>}
            {mod('forms') && (can(Perm.FormsDesign) || can(Perm.FormsApprove)) && <NavLink to="/forms/designer">{tx('Form designer')}</NavLink>}
            {can(Perm.UsersManage) && <NavLink to="/admin/users">{tx('User accounts')}</NavLink>}
            {can(Perm.UsersManage) && <NavLink to="/admin/roles">{tx('Roles & permissions')}</NavLink>}
            {(can(Perm.UsersManage) || can(Perm.OrganisationManage)) && <NavLink to="/admin/security">{tx('Security & printers')}</NavLink>}
            {can(Perm.UsersManage) && <NavLink to="/admin/health">{tx('System health')}</NavLink>}
            {[Perm.ResilienceView, Perm.ResilienceRecover, Perm.ResilienceManage].some(can) && <NavLink to="/admin/resilience">{tx('Resilience')}</NavLink>}
            {[Perm.AccessView, Perm.AccessReview, Perm.AccessManage].some(can) && <NavLink to="/admin/access">{tx('Security and access')}</NavLink>}
            {mod('letters') && can(Perm.LettersTemplates) && <NavLink to="/admin/letters">{tx('Letter templates')}</NavLink>}
            {can(Perm.ModulesManage) && <NavLink to="/admin/licence">{tx('Licence & modules')}{setupCount > 0 && <span className="count">{setupCount}</span>}</NavLink>}
            {mod('messaging') && (can(Perm.MessagingView) || can(Perm.Integration)) && <NavLink to="/messaging">{tx('Messaging & integration')}</NavLink>}
            {can(Perm.Integration) && <NavLink to="/admin/interfaces">{tx('Lab test import')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/appearance">{tx('Look & tips')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/languages">{tx('Languages')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/regional">{tx('Regional settings')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/hospitals">{tx('Hospitals')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/fhir">{tx('FHIR access')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/residency">{tx('Data residency')}</NavLink>}
            {can(Perm.DatabaseMove) && <NavLink to="/admin/database">{tx('Move the database')}</NavLink>}
            {can(Perm.AuditView) && <NavLink to="/audit">{tx('Audit log')}</NavLink>}
            {can(Perm.AuditView) && <NavLink to="/privacy/requests">{tx('Privacy requests')}</NavLink>}
            {mod('recordreq') && [Perm.RrWork, Perm.RrRelease].some(can) && <NavLink to="/recordreq">{tx('Record requests')}</NavLink>}
            {can(Perm.OrganisationManage) && <NavLink to="/admin/onc">{tx('US certification readiness')}</NavLink>}
            {can(Perm.AuditView) && <NavLink to="/admin/compliance">{tx('Compliance')}</NavLink>}
          </Group>
        </nav>
        <main className="content" id="main" tabIndex={-1}><Outlet /></main>
      </div>
    </div>
  );
}

/** A menu group that hides itself when empty and opens when you are on one of its pages. */
function Group({ title, paths, children }: { title: ReactNode; paths: string[]; children: ReactNode }) {
  const location = useLocation();
  const here = paths.some((p) => location.pathname === p || location.pathname.startsWith(p + '/'));
  const [open, setOpen] = useState(here);
  useEffect(() => { if (here) setOpen(true); }, [here]);
  if (Children.toArray(children).filter(Boolean).length === 0) return null;
  return (
    <details className="nav-section" open={open} onToggle={(e) => setOpen((e.target as HTMLDetailsElement).open)}>
      <summary>{title}</summary>
      {children}
    </details>
  );
}
