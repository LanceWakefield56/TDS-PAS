import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { api, errText, formatDate, money, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import { catClass } from '../pages/FormsList';
import { docStatusClass } from '../pages/Billing';
import { MessageTable } from '../pages/Reminders';
import { LetterTable } from '../pages/Letters';
import { PatientEstimates } from '../pages/Estimates';
import { PatientTriage } from '../pages/Triage';
import { PatientFollowUp } from '../pages/FollowUp';
import { PatientForms } from '../pages/FormDesigner';
import { PatientMedicines } from '../pages/Medicines';
import { PatientReactions } from '../pages/Reactions';
import { PatientImaging } from '../pages/Imaging';
import { tx, uiLocale } from '../i18n';

/** The licensed-module panels on a patient's record: bookings, lab results, pre-admission forms, billing. */
export default function PatientModules({ patientId }: { patientId: string }) {
  const { can, mod, writable } = useSession();
  const [bookings, setBookings] = useState<any[] | null>(null);
  const [labs, setLabs] = useState<any[] | null>(null);
  const [forms, setForms] = useState<any[] | null>(null);
  const [docs, setDocs] = useState<any[] | null>(null);
  const [refs, setRefs] = useState<any[] | null>(null);
  const [waits, setWaits] = useState<any[] | null>(null);
  const [letters, setLetters] = useState<any[] | null>(null);
  const [link, setLink] = useState<{ link: string; expiresAt: string; sent?: { channel: string; status: string; lastError: string | null }[] | null } | null>(null);
  const [comms, setComms] = useState<{ preference: any; messages: any[] } | null>(null);
  const [sendBy, setSendBy] = useState({ sms: true, email: false });
  const remindersOn = mod('reminders') && can(Perm.RemindersView);
  const [trace, setTrace] = useState<any>(null);
  const [implants, setImplants] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    if (mod('assets') && can(Perm.AssetsView)) { api(`/api/assets/trace?patientId=${patientId}`).then(setTrace).catch(() => setTrace(null)); api<any[]>(`/api/assets/implants?patientId=${patientId}`).then(setImplants).catch(() => setImplants(null)); }
    if (mod('theatre') && can(Perm.TheatreView)) api<any[]>(`/api/theatre/patients/${patientId}`).then(setBookings).catch(() => setBookings([]));
    if (mod('labs') && can(Perm.LabsView)) api<any[]>(`/api/labs?view=all&patientId=${patientId}`).then(setLabs).catch(() => setLabs([]));
    if (mod('forms') && can(Perm.FormsSend)) api<any[]>(`/api/forms?view=all&patientId=${patientId}`).then(setForms).catch(() => setForms([]));
    if (mod('billing') && can(Perm.BillingView)) api<any[]>(`/api/billing/documents?patientId=${patientId}`).then(setDocs).catch(() => setDocs([]));
    if (mod('reminders') && can(Perm.RemindersView)) api(`/api/reminders/patients/${patientId}`).then(setComms).catch(() => setComms(null));
    if (mod('letters') && can(Perm.LettersView)) api<any[]>(`/api/letters?patientId=${patientId}`).then(setLetters).catch(() => setLetters([]));
    if (mod('referrals') && can(Perm.ReferralsView)) {
      api<any[]>(`/api/referrals?patientId=${patientId}`).then(setRefs).catch(() => setRefs([]));
      api<any[]>(`/api/waitlist?patientId=${patientId}`).then(setWaits).catch(() => setWaits([]));
    }
  }, [patientId, mod, can]);
  const savePref = async (p: any) => {
    setError(null);
    try { await api(`/api/reminders/patients/${patientId}`, { method: 'PUT', body: { allowSms: p.allowSms, allowEmail: p.allowEmail, language: p.language } }); setComms(await api(`/api/reminders/patients/${patientId}`)); }
    catch (e) { setError(errText(e)); }
  };
  const sendForm = async () => {
    setError(null);
    try {
      const body = { patientId, sendSms: remindersOn && writable('reminders') && sendBy.sms, sendEmail: remindersOn && writable('reminders') && sendBy.email };
      const r = await api<any>('/api/forms', { body }); setLink(r); setForms(await api<any[]>(`/api/forms?view=all&patientId=${patientId}`));
      if (remindersOn) setComms(await api(`/api/reminders/patients/${patientId}`));
    }
    catch (e) { setError(errText(e)); }
  };
  return (
    <>
      {refs && waits && (
        <section className="card">
          <div className="row-between"><h2>{tx('Referrals & waitlist')}</h2>{can(Perm.ReferralsManage) && writable('referrals') && <Link className="btn btn-light btn-small" to="/referrals?new=1">{tx('New referral')}</Link>}</div>
          {refs.length === 0 && waits.length === 0 ? <p className="muted">{tx('No referrals.')}</p> : <ul className="plain">
            {waits.map((w) => <li key={w.id}><Link to={`/waitlist?patient=${patientId}`}><strong>{w.procedure}</strong></Link> · {w.specialist} · {w.priority === 'SemiUrgent' ? tx('Semi-urgent') : w.priority}{' '}{tx('· target')}{' '}{formatDate(w.targetDate)} <span className={`pill ${w.overdue ? 'red' : w.status === 'Booked' ? 'green' : ''}`}>{w.status === 'OnHold' ? tx('On hold') : w.status}{w.overdue ? tx(' – past target') : ''}</span></li>)}
            {refs.filter((r) => r.status !== 'Accepted').map((r) => <li key={r.id}><Link to="/referrals">{r.number}</Link> · {formatDate(r.receivedOn)}{' '}{tx('from')}{' '}{r.referrerName}{' '}{tx('to')}{' '}{r.specialist} <span className="pill">{r.status === 'Received' ? tx('To triage') : r.status}</span></li>)}
          </ul>}
        </section>
      )}
      {letters && (
        <section className="card span-all">
          <div className="row-between"><h2>{tx('Letters')}</h2>{can(Perm.LettersWrite) && writable('letters') && <Link className="btn btn-light btn-small" to={`/letters/new?patient=${patientId}`}>{tx('Write a letter')}</Link>}</div>
          {letters.length === 0 ? <p className="muted">{tx('No letters.')}</p> : <LetterTable rows={letters} showPatient={false} />}
        </section>
      )}
      {bookings && (
        <section className="card">
          <div className="row-between"><h2>{tx('Theatre bookings')}</h2>{can(Perm.TheatreBook) && writable('theatre') && <Link className="btn btn-light btn-small" to={`/theatre?patient=${patientId}`}>{tx('Book a procedure')}</Link>}</div>
          {bookings.length === 0 ? <p className="muted">{tx('No bookings.')}</p> : <ul className="plain">{bookings.map((b) => (
            <li key={b.id}><Link to={`/theatre?date=${b.date}`}><strong>{formatDate(b.date)}</strong></Link> · {b.procedure}{b.laterality !== 'NotApplicable' ? ` (${b.laterality})` : ''} · {b.locationName}, {b.surgeon} <span className="pill">{b.status}</span></li>
          ))}</ul>}
        </section>
      )}
      {labs && (
        <section className="card">
          <h2>{tx('Lab results')}</h2>
          {labs.length === 0 ? <p className="muted">{tx('No results.')}</p> : <ul className="plain">{labs.slice(0, 10).map((r) => (
            <li key={r.id}><Link to={`/labs/${r.id}`}><strong>{r.testName}</strong></Link> · {nzDateTime(r.collectedAt ?? r.receivedAt)} {r.isAbnormal && <span className="pill red">{tx('Abnormal')}</span>} {r.acknowledgedAt ? <span className="pill green">{tx('Acknowledged')}</span> : <span className="pill blue">{tx('New')}</span>}</li>
          ))}</ul>}
        </section>
      )}
      {forms && (
        <section className="card" id="forms">
          <div className="row-between"><h2>{tx('Pre-admission form')}</h2>{writable('forms') && <button className="btn btn-light btn-small" onClick={sendForm}>{forms.length ? tx('Send a new link') : tx('Send pre-admission form')}</button>}</div>
          {remindersOn && writable('forms') && writable('reminders') && (
            <div className="row small"><span className="muted">{tx('Send the link by')}</span>
              <label className="check"><input type="checkbox" checked={sendBy.sms} onChange={(e) => setSendBy({ ...sendBy, sms: e.target.checked })} />{' '}{tx('text message')}</label>
              <label className="check"><input type="checkbox" checked={sendBy.email} onChange={(e) => setSendBy({ ...sendBy, email: e.target.checked })} />{' '}{tx('email')}</label></div>)}
          {error && <p className="error">{error}</p>}
          {link?.sent && link.sent.map((m) => <p key={m.channel} className={m.status === 'Sent' ? 'notice' : 'warn-box'}>{m.channel === 'Sms' ? tx('Text message') : tx('Email')}: {m.status}{m.lastError ? ` – ${m.lastError}` : ''}</p>)}
          {link && (
            <div className="stack">
              <p className="notice">{tx('Send this link to the patient (text or email). It works until')}{' '}{nzDateTime(link.expiresAt)}{' '}{tx('and needs their date of birth.')}</p>
              <div className="copy-box"><code>{link.link}</code><button className="btn btn-light btn-small" onClick={() => navigator.clipboard?.writeText(link.link)}>{tx('Copy')}</button></div>
            </div>
          )}
          {forms.length === 0 ? <p className="muted">{tx('Not sent yet.')}</p> : <ul className="plain">{forms.slice(0, 3).map((f) => (
            <li key={f.id}>{f.submittedAt ? <>{tx('Submitted')}{' '}{nzDateTime(f.submittedAt)}</> : <>{tx('Sent')}{' '}{nzDateTime(f.createdAt)}</>} · <span className="pill">{f.status}</span>{' '}
              {(f.category ?? f.suggested) && <span className={`pill ${catClass(f.category ?? f.suggested)}`}>{f.category ?? `Suggested ${f.suggested}`}</span>}{' '}
              {f.submittedAt && can(Perm.FormsTriage) && <Link to={`/forms/${f.id}`}>{tx('Open')}</Link>}</li>
          ))}</ul>}
        </section>
      )}
      {comms && (
        <section className="card">
          <div className="row-between"><h2>{tx('Text messages & email')}</h2><Link className="btn btn-light btn-small" to="/reminders">{tx('All messages')}</Link></div>
          <div className="row small">
            <span>{tx('Mobile:')}{' '}<strong>{comms.preference.mobile ?? tx('none')}</strong>{comms.preference.mobileOptedOut && <span className="pill amber">{tx('Opted out (STOP)')}</span>}</span>
            <span>{tx('Email:')}{' '}<strong>{comms.preference.email ?? tx('none')}</strong>{comms.preference.emailOptedOut && <span className="pill amber">{tx('Opted out')}</span>}</span>
          </div>
          {writable('reminders') && (
            <div className="row small">
              <label className="check"><input type="checkbox" checked={comms.preference.allowSms} onChange={(e) => savePref({ ...comms.preference, allowSms: e.target.checked })} />{' '}{tx('Texts allowed')}</label>
              <label className="check"><input type="checkbox" checked={comms.preference.allowEmail} onChange={(e) => savePref({ ...comms.preference, allowEmail: e.target.checked })} />{' '}{tx('Email allowed')}</label>
              <label>{tx('Language')}<select value={comms.preference.language} onChange={(e) => savePref({ ...comms.preference, language: e.target.value })}><option value="en">{tx('English')}</option><option value="mi">{tx('Te reo Māori')}</option></select></label>
            </div>)}
          {comms.messages.length === 0 ? <p className="muted">{tx('No messages yet.')}</p> : <MessageTable rows={comms.messages.slice(0, 10)} showPatient={false} />}
        </section>
      )}
      {docs && (
        <section className="card">
          <div className="row-between"><h2>{tx('Estimates & invoices')}</h2>{can(Perm.BillingManage) && writable('billing') && <Link className="btn btn-light btn-small" to={`/billing/new?kind=Estimate&patient=${patientId}`}>{tx('New estimate')}</Link>}</div>
          {docs.length === 0 ? <p className="muted">{tx('None.')}</p> : <ul className="plain">{docs.map((d) => (
            <li key={d.id}><Link to={`/billing/${d.id}`}><strong>{d.number ?? `Draft ${d.kind.toLowerCase()}`}</strong></Link> · {money(d.totals.total)} <span className={`pill ${docStatusClass(d.status)}`}>{d.status}</span></li>
          ))}</ul>}
        </section>
      )}
      {mod('triage') && (can(Perm.TriageView) || can(Perm.TriageAssess) || can(Perm.TriageReview)) && <div id="triage"><PatientTriage patientId={patientId} /></div>}
      {mod('medicines') && (can(Perm.MedicinesView) || can(Perm.MedicinesRules)) && <PatientMedicines patientId={patientId} />}
      {mod('medicines') && can(Perm.MedicinesReactions) && <PatientReactions patientId={patientId} />}
      {mod('imaging') && (can(Perm.ImagingView) || can(Perm.ImagingImport)) && <PatientImaging patientId={patientId} />}
      {mod('followup') && (can(Perm.FollowUpView) || can(Perm.FollowUpRecord)) && <PatientFollowUp patientId={patientId} />}
      {mod('forms') && (can(Perm.FormsFill) || can(Perm.FormsDesign)) && <PatientForms patientId={patientId} />}
      {mod('estimates') && (can(Perm.EstimatesBuild) || can(Perm.EstimatesManage)) && <PatientEstimates patientId={patientId} />}
      {trace && implants && (
        <section className="card">
          <h2>{tx('Sterile items, scopes & implants')}</h2>
          {trace.trays.length === 0 && trace.scopes.length === 0 && implants.length === 0 ? <p className="muted">{tx('None recorded.')}</p> : <ul className="plain">
            {implants.map((i) => <li key={i.id}><strong>{tx('Implant:')}</strong> {i.item}{' '}{tx('· lot')}{' '}{i.lot}{i.serialNumber && ` · serial ${i.serialNumber}`}{i.site && ` · ${i.site}`} · {formatDate(i.implantedOn)}</li>)}
            {trace.scopes.map((s: any, n: number) => <li key={`s${n}`}><strong>{tx('Endoscope:')}</strong> {s.scope} · {new Date(s.at).toLocaleDateString(uiLocale())}</li>)}
            {trace.trays.map((t: any) => <li key={t.id}><strong>{tx('Tray:')}</strong> {t.tray} ({t.barcode}{tx(') · load')}{' '}{t.loadNumber} · {t.caseDate ? formatDate(t.caseDate) : new Date(t.issuedAt).toLocaleDateString(uiLocale())}</li>)}
          </ul>}
        </section>
      )}
    </>
  );
}
