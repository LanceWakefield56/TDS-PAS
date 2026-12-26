import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, ApiError, downloadPost, errText, formatDate, nzDateTime, type PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// Reaction reports to Medsafe (0.93.0, ADR 0110): the list, the form (started from the patient's record), sending, and the panel on the patient's page.
// The rules are in ReactionService; this page only collects the answers. Trial participants are reported from Trial adverse events instead.

const errs = (e: unknown) => (e instanceof ApiError && e.body?.errors ? e.body.errors as string[] : [errText(e)]);
const blank = (v: string) => (v.trim() ? v.trim() : null);

const OUTCOMES: [string, string][] = [['Unknown', 'Not known'], ['Recovered', 'Recovered'], ['Recovering', 'Recovering'], ['NotRecovered', 'Not recovered'], ['RecoveredWithSequelae', 'Recovered, with lasting effects'], ['Fatal', 'Fatal']];
const SERIOUS: [string, string][] = [['Death', 'Death'], ['LifeThreatening', 'Life-threatening'], ['Hospital', 'Caused or prolonged a hospital stay'], ['Disabling', 'Disabling or incapacitating'], ['BirthDefect', 'Birth defect'], ['OtherImportant', 'Other medically important condition']];
const ROLES: [string, string][] = [['Suspect', 'Suspect'], ['Concomitant', 'Also taken'], ['Interacting', 'Interacting']];
const METHODS: [string, string][] = [['WebForm', 'Medsafe\'s web form'], ['OwnEmail', 'Email from my own mailbox'], ['Post', 'Post']];
const METHOD_NAMES: Record<string, string> = { Email: 'Emailed by BrightPAS', ...Object.fromEntries(METHODS) };
const PROFESSIONS = ['Doctor', 'Nurse', 'Midwife', 'Pharmacist', 'Dentist', 'Other'];

type Med = { name: string; isVaccine: boolean; role: string; batch: string; dose: string; route: string; startedOn: string; stoppedOn: string; indication: string };
const blankMed = (over: Partial<Med> = {}): Med => ({ name: '', isVaccine: false, role: 'Suspect', batch: '', dose: '', route: '', startedOn: '', stoppedOn: '', indication: '', ...over });

function Errors({ list }: { list: string[] }) {
  return list.length === 0 ? null : <div className="error" role="alert"><ul>{list.map((e) => <li key={e}>{e}</li>)}</ul></div>;
}

/** Where the report stands, in one pill. */
function StatusPill({ r }: { r: any }) {
  if (r.status === 'Closed') return <span className="pill grey">{tx('Closed – no report')}</span>;
  if (r.status === 'Draft') return <span className="pill amber">{tx('Not sent yet')}</span>;
  return r.changedSinceSent ? <span className="pill amber">{tx('Follow-up due')}</span> : <span className="pill green">{tx('Sent')}</span>;
}

export default function Reactions() {
  const { can, writable } = useSession();
  const [params, setParams] = useSearchParams();
  const patient = params.get('patient');
  const [toDo, setToDo] = useState(!patient);
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [open, setOpen] = useState<string | null>(null);
  const [adding, setAdding] = useState(params.get('new') === '1');
  const [settings, setSettings] = useState(false);
  const load = useCallback(() => {
    api<any[]>(`/api/medicines/reactions?toDo=${toDo}${patient ? `&patientId=${patient}` : ''}`).then(setRows).catch((e) => setErrors(errs(e)));
  }, [toDo, patient]);
  useEffect(load, [load]);
  const stopAdding = () => { setAdding(false); if (params.has('new')) setParams(patient ? { patient } : {}, { replace: true }); };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Reaction reports')}</h1>
        <p className="muted">{tx('Suspected reactions to medicines and vaccines, reported to Medsafe. You don\'t have to be sure the medicine caused it. Reactions in research participants go through Trial adverse events.')}</p></div>
      <Errors list={errors} />
      <section className="card stack">
        <div className="row">
          <label className="check"><input type="checkbox" checked={toDo} onChange={(e) => setToDo(e.target.checked)} />{tx('Still to send only')}</label>
          {patient && <button className="btn btn-link" onClick={() => { setParams({}); setToDo(true); }}>{tx('Show all patients')}</button>}
          <span className="grow" />
          {can(Perm.MedicinesApprove) && <button className="btn btn-light" onClick={() => setSettings(true)}>{tx('Settings')}</button>}
          {writable('medicines') && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Report a reaction')}</button>}
        </div>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Reaction reports')}>
          <table className="results"><thead><tr>{['Number', 'Patient', 'Reaction', 'Suspect medicine', 'Status', 'Actions'].map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
            <tbody>{(rows ?? []).length === 0 ? <tr><td colSpan={6} className="muted">{rows ? tx('None.') : tx('Loading…')}</td></tr> : rows!.map((r) => (
              <tr key={r.id}><td>{r.number}</td><td><Link to={`/patients/${r.patientId}`}>{r.patient}</Link>{r.nhi && <div className="muted">{r.nhi}</div>}</td>
                <td>{r.reaction}<div className="muted">{tx('Started')} {formatDate(r.startedOn)}</div>{r.seriousness.length > 0 && <span className="pill red">{tx('Serious')}</span>}</td>
                <td>{r.medicines.filter((m: any) => m.role !== 'Concomitant').map((m: any) => m.name).join(', ')}</td>
                <td><StatusPill r={r} />{r.medsafeReference && <div className="muted">{tx('Medsafe reference')} {r.medsafeReference}</div>}</td>
                <td><button className="btn btn-light btn-small" onClick={() => setOpen(r.id)}>{tx('Open report')}</button></td></tr>))}
            </tbody></table>
        </div>
      </section>
      {adding && <ReactionForm patientId={patient} onClose={stopAdding} onSaved={(id) => { stopAdding(); load(); setOpen(id); }} />}
      {open && <ReactionDetail id={open} onClose={() => { setOpen(null); load(); }} />}
      {settings && <ReactionSettings onClose={() => setSettings(false)} />}
    </div>
  );
}

/** New report (existing empty) or a change. For a new one the patient is picked first, then the form is filled from the record. */
function ReactionForm({ patientId, existing, onClose, onSaved }: { patientId?: string | null; existing?: any; onClose: () => void; onSaved: (id: string) => void }) {
  const [picked, setPicked] = useState<PatientSummary | null>(null);
  const pid: string | null = existing?.patientId ?? patientId ?? picked?.id ?? null;
  const [known, setKnown] = useState<any[]>([]);
  const [errors, setErrors] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [f, setF] = useState<any>(() => ({
    reaction: existing?.reaction ?? '', description: existing?.description ?? '', startedOn: existing?.startedOn ?? todayIso(), stoppedOn: existing?.stoppedOn ?? '', outcome: existing?.outcome ?? 'Unknown',
    seriousness: existing?.seriousness ?? [], seriousOther: existing?.seriousOther ?? '', pregnant: existing?.pregnant == null ? '' : String(existing.pregnant), lastPeriodOn: existing?.lastPeriodOn ?? '',
    weightKg: existing?.weightKg ?? '', heightCm: existing?.heightCm ?? '', otherInformation: existing?.otherInformation ?? '', includeNhi: existing?.includeNhi ?? false,
    reporterName: existing?.reporterName ?? '', reporterProfession: existing?.reporterProfession ?? '', reporterPhone: existing?.reporterPhone ?? '', reporterEmail: existing?.reporterEmail ?? '',
  }));
  const [meds, setMeds] = useState<Med[]>(() => (existing ? existing.medicines.map((m: any) => blankMed(Object.fromEntries(Object.entries(m).map(([k, v]) => [k, v ?? ''])) as Partial<Med>)) : [blankMed()]));
  const set = (k: string, v: unknown) => setF((x: any) => ({ ...x, [k]: v }));
  const setMed = (i: number, k: keyof Med, v: unknown) => setMeds((l) => l.map((m, n) => (n === i ? { ...m, [k]: v } : m)));
  const isNew = !existing;
  useEffect(() => {
    if (!pid) return;
    api<any>(`/api/medicines/reactions/start?patientId=${pid}`).then((s) => {
      setKnown(s.medicines);
      if (isNew) setF((x: any) => ({ ...x, weightKg: x.weightKg || (s.weightKg ?? ''), reporterName: x.reporterName || s.reporterName, reporterEmail: x.reporterEmail || (s.reporterEmail ?? ''), reporterPhone: x.reporterPhone || (s.reporterPhone ?? ''),
        reporterProfession: x.reporterProfession || s.reporterProfession, otherInformation: x.otherInformation || (s.allergies.length > 0 ? `Allergies on record: ${s.allergies.join('; ')}.` : '') }));
    }).catch((e) => setErrors(errs(e)));
  }, [pid, isNew]);
  // The first pick from the record fills the empty suspect line; later ones are added as also taken.
  const pick = (k: any) => setMeds((l) => {
    const from = { name: k.name, dose: k.dose ?? '', route: k.route ?? '', startedOn: k.startedOn ?? '', stoppedOn: k.stoppedOn ?? '' };
    const empty = l.findIndex((m) => !m.name.trim());
    return empty >= 0 ? l.map((m, n) => (n === empty ? { ...m, ...from } : m)) : [...l, blankMed({ ...from, role: 'Concomitant' })];
  });
  const save = async () => {
    setErrors([]); setBusy(true);
    const body = { patientId: pid, reaction: f.reaction, description: blank(f.description), startedOn: f.startedOn || todayIso(), stoppedOn: blank(f.stoppedOn), outcome: f.outcome, seriousness: f.seriousness, seriousOther: blank(f.seriousOther),
      pregnant: f.pregnant === '' ? null : f.pregnant === 'true', lastPeriodOn: blank(f.lastPeriodOn), weightKg: String(f.weightKg).trim() ? Number(f.weightKg) : null, heightCm: String(f.heightCm).trim() ? Number(f.heightCm) : null,
      otherInformation: blank(f.otherInformation), includeNhi: f.includeNhi, reporterName: f.reporterName, reporterProfession: f.reporterProfession, reporterPhone: blank(f.reporterPhone), reporterEmail: blank(f.reporterEmail),
      medicines: meds.filter((m) => m.name.trim()).map((m) => ({ ...m, batch: blank(m.batch), dose: blank(m.dose), route: blank(m.route), startedOn: blank(m.startedOn), stoppedOn: blank(m.stoppedOn), indication: blank(m.indication) })) };
    try {
      if (existing) { await api(`/api/medicines/reactions/${existing.id}`, { method: 'PUT', body }); onSaved(existing.id); }
      else onSaved((await api<{ id: string }>('/api/medicines/reactions', { body })).id);
    } catch (e) { setErrors(errs(e)); }
    setBusy(false);
  };
  return (
    <Modal title={existing ? `${tx('Change report')} ${existing.number}` : tx('Report a reaction')} onClose={onClose} wide>
      {!existing && !patientId && <PatientPicker value={picked} onChange={setPicked} label={tx('Patient')} />}
      {pid && <>
        <label>{tx('Reaction')}<input value={f.reaction} maxLength={250} onChange={(e) => set('reaction', e.target.value)} placeholder={tx('For example: widespread itchy rash')} /></label>
        <div className="row">
          <label>{tx('Reaction started')}<input type="date" value={f.startedOn} onChange={(e) => set('startedOn', e.target.value)} /></label>
          <label>{tx('Reaction stopped')}<input type="date" value={f.stoppedOn} onChange={(e) => set('stoppedOn', e.target.value)} /></label>
          <label>{tx('Outcome')}<select value={f.outcome} onChange={(e) => set('outcome', e.target.value)}>{OUTCOMES.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        </div>
        <label>{tx('What happened, tests and treatment')}<textarea value={f.description} maxLength={4000} onChange={(e) => set('description', e.target.value)} /></label>
        <fieldset><legend>{tx('Serious? Tick all that apply, or none')}</legend>
          <div className="row">{SERIOUS.map(([k, t]) => <label key={k} className="check"><input type="checkbox" checked={f.seriousness.includes(k)} onChange={(e) => set('seriousness', e.target.checked ? [...f.seriousness, k] : f.seriousness.filter((x: string) => x !== k))} />{tx(t)}</label>)}</div>
          {f.seriousness.includes('OtherImportant') && <label>{tx('Which condition')}<input value={f.seriousOther} maxLength={200} onChange={(e) => set('seriousOther', e.target.value)} /></label>}
        </fieldset>
        <section className="stack">
          <h3>{tx('Medicines and vaccines')}</h3>
          {known.length > 0 && <div><p className="small muted">{tx('On the record – press to add:')}</p>
            <div className="row">{known.map((k, i) => <button key={i} type="button" className="btn btn-light btn-small" onClick={() => pick(k)}>{tx('Use')} {k.name} ({tx(k.source)})</button>)}</div></div>}
          {meds.map((m, i) => (
            <fieldset key={i}><legend>{tx('Medicine {0}', i + 1)}</legend>
              <div className="row">
                <label>{tx('Name (with brand)')}<input value={m.name} maxLength={250} onChange={(e) => setMed(i, 'name', e.target.value)} /></label>
                <label>{tx('Role')}<select value={m.role} onChange={(e) => setMed(i, 'role', e.target.value)}>{ROLES.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
                <label className="check"><input type="checkbox" checked={m.isVaccine} onChange={(e) => setMed(i, 'isVaccine', e.target.checked)} />{tx('Vaccine')}</label>
                <label>{tx('Batch')}<input value={m.batch} maxLength={60} onChange={(e) => setMed(i, 'batch', e.target.value)} /></label>
              </div>
              <div className="row">
                <label>{tx('Dose and how often')}<input value={m.dose} maxLength={150} onChange={(e) => setMed(i, 'dose', e.target.value)} /></label>
                <label>{tx('Route')}<input value={m.route} maxLength={60} onChange={(e) => setMed(i, 'route', e.target.value)} /></label>
                <label>{tx('First day')}<input type="date" value={m.startedOn} onChange={(e) => setMed(i, 'startedOn', e.target.value)} /></label>
                <label>{tx('Last day')}<input type="date" value={m.stoppedOn} onChange={(e) => setMed(i, 'stoppedOn', e.target.value)} /></label>
                <label>{tx('Used for')}<input value={m.indication} maxLength={200} onChange={(e) => setMed(i, 'indication', e.target.value)} /></label>
                {meds.length > 1 && <button type="button" className="btn btn-link" onClick={() => setMeds((l) => l.filter((_, n) => n !== i))}>{tx('Remove medicine')}</button>}
              </div>
            </fieldset>))}
          <div className="row"><button type="button" className="btn btn-light" onClick={() => setMeds((l) => [...l, blankMed({ role: 'Concomitant' })])}>{tx('Add another medicine')}</button></div>
        </section>
        <div className="row">
          <label>{tx('Weight (kg)')}<input type="number" step="0.1" value={f.weightKg} onChange={(e) => set('weightKg', e.target.value)} /></label>
          <label>{tx('Height (cm)')}<input type="number" value={f.heightCm} onChange={(e) => set('heightCm', e.target.value)} /></label>
          <label>{tx('Pregnant')}<select value={f.pregnant} onChange={(e) => set('pregnant', e.target.value)}><option value="">{tx('Not known or doesn\'t apply')}</option><option value="true">{tx('Yes')}</option><option value="false">{tx('No')}</option></select></label>
          {f.pregnant === 'true' && <label>{tx('First day of last period')}<input type="date" value={f.lastPeriodOn} onChange={(e) => set('lastPeriodOn', e.target.value)} /></label>}
        </div>
        <label>{tx('Other information: allergies, other conditions, what happened if it was given again')}<textarea value={f.otherInformation} maxLength={4000} onChange={(e) => set('otherInformation', e.target.value)} /></label>
        <div className="row">
          <label>{tx('Reporter')}<input value={f.reporterName} maxLength={150} onChange={(e) => set('reporterName', e.target.value)} /></label>
          <label>{tx('Profession')}<select value={f.reporterProfession} onChange={(e) => set('reporterProfession', e.target.value)}><option value="">—</option>{PROFESSIONS.map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
          <label>{tx('Reporter phone')}<input value={f.reporterPhone} maxLength={40} onChange={(e) => set('reporterPhone', e.target.value)} /></label>
          <label>{tx('Reporter email')}<input type="email" value={f.reporterEmail} maxLength={200} onChange={(e) => set('reporterEmail', e.target.value)} /></label>
        </div>
        <label className="check"><input type="checkbox" checked={f.includeNhi} onChange={(e) => set('includeNhi', e.target.checked)} />{tx('Put the NHI and date of birth on the report')}</label>
        <p className="small muted">{tx('Without this the report shows initials, age and sex only. Medsafe\'s form asks for the NHI, but email isn\'t fully private: follow your hospital\'s rule.')}</p>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary" disabled={busy} onClick={() => void save()}>{tx('Save reaction report')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </>}
    </Modal>
  );
}

/** One report: what is on it, what is missing, and every way to send it. */
function ReactionDetail({ id, onClose }: { id: string; onClose: () => void }) {
  const { can, writable } = useSession();
  const [r, setR] = useState<any>(null);
  const [cfg, setCfg] = useState<any>(null);
  const [edit, setEdit] = useState(false);
  const [errors, setErrors] = useState<string[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [sent, setSent] = useState({ method: 'WebForm', reference: '' });
  const [alert, setAlert] = useState<{ description: string; severity: string } | null>(null);
  const [closing, setClosing] = useState<string | null>(null);
  const load = useCallback(() => api<any>(`/api/medicines/reactions/${id}`).then(setR).catch((e) => setErrors(errs(e))), [id]);
  useEffect(() => { void load(); api<any>('/api/medicines/reactions/settings').then(setCfg).catch(() => undefined); }, [load]);
  // Runs one action, then shows the report as it now is. The buttons are off meanwhile, so a double press can't send twice.
  const run = async (action: () => Promise<unknown>, done: string) => {
    setErrors([]); setMsg(null); setBusy(true);
    try { await action(); await load(); setMsg(done); } catch (e) { setErrors(errs(e)); }
    setBusy(false);
  };
  const post = (path: string, body: unknown = {}) => api(`/api/medicines/reactions/${id}/${path}`, { body });
  if (edit && r) return <ReactionForm existing={r} onClose={() => setEdit(false)} onSaved={() => { setEdit(false); setMsg(tx('Report saved.')); void load(); }} />;
  if (!r) return <Modal title={tx('Reaction report')} onClose={onClose}><Errors list={errors} /></Modal>;
  const write = writable('medicines') && r.status !== 'Closed';
  const ready = r.missing.length === 0;
  const suspects = r.medicines.filter((m: any) => m.role !== 'Concomitant').map((m: any) => m.name).join(', ');
  return (
    <Modal title={`${tx('Reaction report')} ${r.number}`} onClose={onClose} wide>
      <p><strong>{r.patient}</strong> {r.nhi} <StatusPill r={r} /> {r.seriousness.length > 0 && <span className="pill red">{tx('Serious')}</span>}</p>
      <p>{r.reaction} · {tx('Started')} {formatDate(r.startedOn)} · {tx('Suspect medicine')}: {suspects}</p>
      {r.closedReason && <p className="muted">{tx('Closed')}: {r.closedReason}</p>}
      {r.changedSinceSent && <div className="warn-box" role="status">{tx('The report changed after it was sent. Send a follow-up report.')}</div>}
      {r.missing.length > 0 && r.status !== 'Closed' && <div className="warn-box" role="status"><strong>{tx('Needed before sending')}</strong><ul>{r.missing.map((m: string) => <li key={m}>{m}</li>)}</ul></div>}
      {r.hints.length > 0 && r.status !== 'Closed' && <p className="small muted">{tx('Worth adding:')} {r.hints.join(' ')}</p>}
      {r.sends.length > 0 && <ul className="plain">{r.sends.map((s: any) => <li key={s.sentAt}>{s.followUp ? tx('Follow-up') : tx('First report')} · {nzDateTime(s.sentAt)} · {s.sentBy} · {tx(METHOD_NAMES[s.method] ?? s.method)}{s.recipient ? ` (${s.recipient})` : ''}</li>)}</ul>}
      <div className="row">
        {write && <button className="btn btn-light" disabled={busy} onClick={() => setEdit(true)}>{tx('Change report')}</button>}
        <ExportButton label={tx('Download report (PDF)')} path={`/api/medicines/reactions/${id}/pdf`} body={{}} formats={['pdf']} />
        {write && can(Perm.PatientAlerts) && !r.alertId && !alert && <button className="btn btn-light" disabled={busy} onClick={() => setAlert({ description: `${suspects} – ${r.reaction}`.slice(0, 300), severity: r.seriousness.length > 0 ? 'Critical' : 'Warning' })}>{tx('Add allergy alert')}</button>}
        {r.alertId && <span className="muted">{tx('Allergy alert added to the patient\'s record.')}</span>}
        {write && r.status === 'Draft' && closing === null && <button className="btn btn-link" onClick={() => setClosing('')}>{tx('Close without a report')}</button>}
        {writable('medicines') && r.status === 'Closed' && <button className="btn btn-light" disabled={busy} onClick={() => void run(() => post('reopen'), tx('Report opened again.'))}>{tx('Open again')}</button>}
      </div>
      {alert && <fieldset><legend>{tx('Allergy alert on the patient\'s record')}</legend><div className="row">
        <label className="grow">{tx('Alert text')}<input value={alert.description} maxLength={300} onChange={(e) => setAlert({ ...alert, description: e.target.value })} /></label>
        <label>{tx('How serious')}<select value={alert.severity} onChange={(e) => setAlert({ ...alert, severity: e.target.value })}>{['Information', 'Warning', 'Critical'].map((s) => <option key={s} value={s}>{tx(s)}</option>)}</select></label>
        <button className="btn btn-primary" disabled={busy} onClick={() => void run(() => post('alert', alert), tx('Allergy alert added.')).then(() => setAlert(null))}>{tx('Save alert')}</button>
        <button className="btn btn-light" onClick={() => setAlert(null)}>{tx('Cancel')}</button></div></fieldset>}
      {closing !== null && <div className="row"><label className="grow">{tx('Why is no report being sent?')}<input value={closing} maxLength={300} onChange={(e) => setClosing(e.target.value)} /></label>
        <button className="btn btn-primary" disabled={busy} onClick={() => void run(() => post('close', { reason: closing }), tx('Closed.')).then(() => setClosing(null))}>{tx('Close report')}</button>
        <button className="btn btn-light" onClick={() => setClosing(null)}>{tx('Cancel')}</button></div>}
      {write && <section className="stack">
        <h3>{r.sends.length > 0 ? tx('Send a follow-up') : tx('Send to Medsafe')}</h3>
        {r.testPatient && <p className="warn-box">{tx('This is a test patient. The report can\'t be emailed to Medsafe.')}</p>}
        <p className="small muted">{tx('Emails go to {0}. The PDF has no password, so Medsafe can open it.', cfg?.email ?? '…')}</p>
        <div className="row">
          <button className="btn btn-primary" disabled={busy || !ready || r.testPatient} onClick={() => void run(() => post('email', { draft: false }), tx('Report emailed and recorded as sent.'))}>{tx('Email the report')}</button>
          <button className="btn btn-light" disabled={busy || !ready || r.testPatient} onClick={() => void run(() => downloadPost(`/api/medicines/reactions/${id}/email`, { draft: true }), tx('Outlook draft saved. Send it from Outlook, then record it as sent below.'))}>{tx('Make an Outlook draft')}</button>
          {cfg && <a className="btn btn-light" href={cfg.webForm} target="_blank" rel="noreferrer">{tx('Open Medsafe\'s web form')}</a>}
        </div>
        <div className="row">
          <label>{tx('Sent another way')}<select value={sent.method} onChange={(e) => setSent({ ...sent, method: e.target.value })}>{METHODS.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
          <label>{tx('Medsafe reference (if known)')}<input value={sent.reference} maxLength={60} onChange={(e) => setSent({ ...sent, reference: e.target.value })} /></label>
          <button className="btn btn-light" disabled={busy || !ready} onClick={() => void run(() => post('sent', { method: sent.method, medsafeReference: blank(sent.reference) }), tx('Recorded as sent.'))}>{tx('Record as sent')}</button>
          {r.sends.length > 0 && <button className="btn btn-light" disabled={busy || !sent.reference.trim()} onClick={() => void run(() => post('reference', { reference: blank(sent.reference) }), tx('Reference saved.'))}>{tx('Save reference only')}</button>}
        </div>
      </section>}
      <Errors list={errors} />
      {msg && <p className="ok-text" role="status">{msg}</p>}
      <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function ReactionSettings({ onClose }: { onClose: () => void }) {
  const [cfg, setCfg] = useState<any>(null);
  const [email, setEmail] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { api<any>('/api/medicines/reactions/settings').then((c) => { setCfg(c); setEmail(c.email); }).catch((e) => setErrors(errs(e))); }, []);
  const save = () => api('/api/medicines/reactions/settings', { method: 'PUT', body: { email } }).then(onClose).catch((e) => setErrors(errs(e)));
  return (
    <Modal title={tx('Reaction report settings')} onClose={onClose}>
      <label>{tx('Email reports to')}<input type="email" value={email} maxLength={200} onChange={(e) => setEmail(e.target.value)} /></label>
      {cfg && <p className="small muted">{tx('Medsafe\'s address is {0}. Outside New Zealand, use your own regulator\'s address.', cfg.standard)}</p>}
      <Errors list={errors} />
      <div className="row"><button className="btn btn-primary" onClick={() => void save()}>{tx('Save address')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

/** Reaction reports on the patient's page, with the button that starts one. */
export function PatientReactions({ patientId }: { patientId: string }) {
  const { writable } = useSession();
  const [rows, setRows] = useState<any[] | null>(null);
  useEffect(() => { api<any[]>(`/api/medicines/reactions?patientId=${patientId}`).then(setRows).catch(() => setRows([])); }, [patientId]);
  return (
    <section className="card">
      <div className="row-between"><h2>{tx('Medicine reactions')}</h2>{writable('medicines') && <Link className="btn btn-light btn-small" to={`/reactions?patient=${patientId}&new=1`}>{tx('Report a reaction')}</Link>}</div>
      {!rows || rows.length === 0 ? <p className="muted">{tx('No reaction reports.')}</p> : <ul className="plain">{rows.map((r) => (
        <li key={r.id}><Link to={`/reactions?patient=${patientId}`}><strong>{r.number}</strong></Link> · {r.reaction} · {formatDate(r.startedOn)} <StatusPill r={r} /></li>))}</ul>}
    </section>
  );
}
