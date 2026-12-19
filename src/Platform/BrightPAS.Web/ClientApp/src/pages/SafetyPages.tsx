import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, errText, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// Clinical safety (0.84.0, ADR 0101): medicines reconciliation, safeguarding (screening and restraint register), clinical photos and theatre utilisation.

function Tabs({ tabs, current, onPick }: { tabs: [string, string][]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function Buttons({ ok, label, onClose, disabled }: { ok: () => void; label: string; onClose: () => void; disabled?: boolean }) {
  return <div className="row"><button className="btn btn-primary" onClick={ok} disabled={disabled}>{tx(label)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>;
}

function Table({ label, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

function Range({ from, to, setFrom, setTo }: { from: string; to: string; setFrom: (v: string) => void; setTo: (v: string) => void }) {
  return <><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label></>;
}

const daysAgo = (n: number) => { const d = new Date(todayIso() + 'T00:00:00Z'); d.setUTCDate(d.getUTCDate() - n); return d.toISOString().slice(0, 10); };
const monthAgo = () => daysAgo(30);
const num = (v: string) => (v.trim() === '' ? null : Number(v));
const label = (s: string) => s.replace(/([a-z])([A-Z])/g, '$1 $2');

// ================================================================== medicines reconciliation
const sourceKeys: [string, string][] = [['Patient', 'Patient'], ['Whanau', 'Whānau or carer'], ['GeneralPractice', 'GP practice'], ['Pharmacy', 'Community pharmacy'], ['NationalRecord', 'National record (NZePS)'], ['Other', 'Other']];
const decisions = ['Continue', 'Change', 'Withhold', 'Stop'];

export function MedRec() {
  const { can } = useSession();
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [tab, setTab] = useState('patient');
  const tabs: [string, string][] = [['patient', 'Patient']];
  if (can(Perm.MrecManage)) tabs.push(['report', 'Report']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Medicines reconciliation')}</h1><p className="muted">{tx('The medicines the patient takes at home, checked against at least one source, with a decision for each on admission and again on discharge.')}</p></div>
      {tabs.length > 1 && <Tabs tabs={tabs} current={tab} onPick={setTab} />}
      {tab === 'patient' && <><PatientPicker value={patient} onChange={setPatient} />{patient && <MedRecPatient key={patient.id} patient={patient} canWrite={can(Perm.MrecWrite)} canManage={can(Perm.MrecManage)} />}</>}
      {tab === 'report' && <MedRecReport />}
    </div>
  );
}

function MedRecPatient({ patient, canWrite, canManage }: { patient: PatientSummary; canWrite: boolean; canManage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [edit, setEdit] = useState<any>(null);
  const [stage, setStage] = useState<string | null>(null);
  const [list, setList] = useState<string[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/medrec/patients/${patient.id}`).then(setV).catch((e) => setError(errText(e))); }, [patient.id]);
  useEffect(load, [load]);
  if (!v) return <Note error={error} />;
  return (
    <div className="stack">
      {v.gaps.length > 0 && <div className="warn-box" role="status"><strong>{tx('To check')}</strong><ul>{v.gaps.map((g: string) => <li key={g}>{g}</li>)}</ul></div>}
      <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Home medicines')}</h2>
          {canWrite && <button className="btn btn-light" onClick={() => setEdit({ patientId: patient.id, medicine: '', dose: '', route: 'oral', frequency: '', source: 'Patient', lastTaken: '', notes: '', isActive: true })}>{tx('Add home medicine')}</button>}
          {canWrite && <button className="btn btn-primary" onClick={() => setStage('Admission')}>{tx('Reconcile on admission')}</button>}
          {canWrite && <button className="btn btn-primary" onClick={() => setStage('Discharge')}>{tx('Reconcile on discharge')}</button>}
        </div>
        <Table label="Home medicines" heads={['Medicine', 'Dose', 'Route', 'How often', 'Source', 'Last taken', 'Status']} empty={v.homeMeds.length === 0}>
          {v.homeMeds.map((m: any) => <tr key={m.id}><td>{canWrite ? <button className="link" onClick={() => setEdit({ ...m, lastTaken: m.lastTaken ?? '' })}>{m.medicine}</button> : m.medicine}</td><td>{m.dose}</td><td>{m.route}</td><td>{m.frequency}</td>
            <td>{tx(sourceKeys.find(([k]) => k === m.source)?.[1] ?? m.source)}</td><td>{m.lastTaken ? formatDate(m.lastTaken) : ''}</td><td>{tx(m.isActive ? 'Taking' : 'Stopped')}</td></tr>)}
        </Table>
        {v.charted.length > 0 && <p className="small muted">{tx('Charted now')}: {v.charted.join(', ')}</p>}
      </section>
      {[v.admission, v.discharge].filter(Boolean).map((r: any) => <section key={r.id} className="card stack">
        <h2>{tx(r.stage === 'Admission' ? 'On admission' : 'On discharge')} – {nzDateTime(r.completedAt)} {tx('by')} {r.completedBy}</h2>
        <p className="small muted">{tx('Sources checked')}: {r.sourcesChecked}</p>
        <Table label={`Reconciliation ${r.stage}`} heads={['Medicine', 'Dose', 'Decision', 'Reason']} empty={r.items.length === 0}>
          {r.items.map((i: any) => <tr key={i.medicine + i.decision}><td>{i.medicine}</td><td>{i.dose}</td><td>{tx(i.decision)}</td><td>{i.reason}</td></tr>)}
        </Table>
        {r.stage === 'Discharge' && <button className="btn btn-light" onClick={() => api<string[]>(`/api/medrec/patients/${patient.id}/discharge-list`).then(setList).catch((e) => setError(errText(e)))}>{tx('Discharge medicines list')}</button>}
      </section>)}
      {list && <Modal title={tx('Discharge medicines list')} onClose={() => setList(null)}><ul>{list.map((l) => <li key={l}>{l}</li>)}</ul></Modal>}
      {canManage && <MedRecImport onDone={load} />}
      <Note error={error} />
      {edit && <HomeMedForm m={edit} onClose={() => setEdit(null)} onDone={() => { setEdit(null); load(); }} />}
      {stage && <ReconcileForm patientId={patient.id} stage={stage} homeMeds={v.homeMeds.filter((m: any) => m.isActive)} onClose={() => setStage(null)} onDone={() => { setStage(null); load(); }} />}
    </div>
  );
}

function HomeMedForm({ m, onClose, onDone }: { m: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState(m);
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, val: unknown) => setF({ ...f, [k]: val });
  const save = async () => { setError(null); try { await api('/api/medrec/homemeds', { body: { ...f, lastTaken: f.lastTaken || null } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx(m.id ? 'Home medicine' : 'Add home medicine')} onClose={onClose}>
      <div className="stack">
        <label>{tx('Medicine')}<input value={f.medicine} onChange={(e) => set('medicine', e.target.value)} maxLength={200} /></label>
        <div className="row"><label>{tx('Dose')}<input value={f.dose ?? ''} onChange={(e) => set('dose', e.target.value)} /></label><label>{tx('Route')}<input value={f.route ?? ''} onChange={(e) => set('route', e.target.value)} /></label><label>{tx('How often')}<input value={f.frequency ?? ''} onChange={(e) => set('frequency', e.target.value)} /></label></div>
        <div className="row"><label>{tx('Where this came from')}<select value={f.source} onChange={(e) => set('source', e.target.value)}>{sourceKeys.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
          <label>{tx('Last dose taken')}<input type="date" value={f.lastTaken} onChange={(e) => set('lastTaken', e.target.value)} /></label></div>
        <label>{tx('Notes')}<input value={f.notes ?? ''} onChange={(e) => set('notes', e.target.value)} maxLength={1000} /></label>
        {m.id && <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => set('isActive', e.target.checked)} /> {tx('Still taking')}</label>}
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function ReconcileForm({ patientId, stage, homeMeds, onClose, onDone }: { patientId: string; stage: string; homeMeds: any[]; onClose: () => void; onDone: () => void }) {
  const [sources, setSources] = useState<string[]>([]);
  const [allSources, setAllSources] = useState<string[]>([]);
  const [items, setItems] = useState<any[]>(homeMeds.map((m) => ({ homeMedId: m.id, medicine: m.medicine, dose: '', decision: '', reason: '', current: m.dose })));
  const [newMed, setNewMed] = useState({ medicine: '', dose: '' });
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<string[]>('/api/medrec/sources').then(setAllSources).catch((e) => setError(errText(e))); }, []);
  const setItem = (i: number, k: string, val: string) => setItems(items.map((x, j) => (j === i ? { ...x, [k]: val } : x)));
  const save = async () => {
    setError(null);
    if (items.some((i) => !i.decision)) { setError(tx('Choose a decision for every medicine.')); return; }
    try { await api('/api/medrec/reconcile', { body: { patientId, stage, sourcesChecked: sources, notes: null, items: items.map((i) => ({ homeMedId: i.homeMedId, medicine: i.medicine, dose: i.dose || null, decision: i.decision, reason: i.reason || null })) } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx(stage === 'Admission' ? 'Reconcile on admission' : 'Reconcile on discharge')} onClose={onClose} wide>
      <div className="stack">
        <fieldset><legend>{tx('Sources checked (two is best)')}</legend><div className="row wrap">{allSources.map((s) => <label key={s} className="check"><input type="checkbox" checked={sources.includes(s)} onChange={(e) => setSources(e.target.checked ? [...sources, s] : sources.filter((x) => x !== s))} /> {tx(s)}</label>)}</div></fieldset>
        <Table label="Decisions" heads={['Medicine', 'Now', 'Decision', 'New dose', 'Reason']} empty={items.length === 0}>
          {items.map((i, n) => <tr key={i.homeMedId ?? i.medicine}><td>{i.medicine}</td><td>{i.current}</td>
            <td><select aria-label={`${tx('Decision')} ${i.medicine}`} value={i.decision} onChange={(e) => setItem(n, 'decision', e.target.value)}><option value="">{tx('Choose…')}</option>{(i.homeMedId ? decisions : ['New']).map((d) => <option key={d} value={d}>{tx(d)}</option>)}</select></td>
            <td><input aria-label={`${tx('New dose')} ${i.medicine}`} value={i.dose} onChange={(e) => setItem(n, 'dose', e.target.value)} /></td>
            <td><input aria-label={`${tx('Reason')} ${i.medicine}`} value={i.reason} onChange={(e) => setItem(n, 'reason', e.target.value)} /></td></tr>)}
        </Table>
        {stage === 'Discharge' && <div className="row"><label>{tx('New medicine started in hospital')}<input value={newMed.medicine} onChange={(e) => setNewMed({ ...newMed, medicine: e.target.value })} /></label><label>{tx('Dose')}<input value={newMed.dose} onChange={(e) => setNewMed({ ...newMed, dose: e.target.value })} /></label>
          <button className="btn btn-light" disabled={!newMed.medicine.trim()} onClick={() => { setItems([...items, { homeMedId: null, medicine: newMed.medicine.trim(), dose: newMed.dose, decision: 'New', reason: '', current: '' }]); setNewMed({ medicine: '', dose: '' }); }}>{tx('Add to list')}</button></div>}
        <Note error={error} />
        <Buttons ok={save} label="Complete reconciliation" onClose={onClose} />
      </div>
    </Modal>
  );
}

function MedRecImport({ onDone }: { onDone: () => void }) {
  const [open, setOpen] = useState(false);
  const [csv, setCsv] = useState('');
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const go = async () => { setError(null); try { setR(await api('/api/medrec/import', { body: { csv } })); setOpen(false); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row"><p className="grow small muted">{tx('Read a pharmacy dispensing history or GP medicines list: patient MRN or NHI, medicine, dose, route, how often, source, last taken (yyyy-mm-dd).')}</p><button className="btn btn-light" onClick={() => setOpen(true)}>{tx('Read medicines file')}</button></div>
      {r && <p role="status">{r.added} {tx('added')}. {r.errors.slice(0, 10).join(' ')}</p>}
      {open && <Modal title={tx('Read medicines file')} onClose={() => setOpen(false)} wide>
        <div className="stack">
          <label>{tx('File contents (CSV)')}<textarea rows={8} value={csv} onChange={(e) => setCsv(e.target.value)} /></label>
          <label>{tx('Or choose a file')}<input type="file" accept=".csv,.txt" onChange={async (e) => { const f = e.target.files?.[0]; if (f) setCsv(await f.text()); }} /></label>
          <Note error={error} />
          <Buttons ok={go} label="Read file" onClose={() => setOpen(false)} disabled={!csv.trim()} />
        </div>
      </Modal>}
    </section>
  );
}

function MedRecReport() {
  const [from, setFrom] = useState(monthAgo());
  const [to, setTo] = useState(todayIso());
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api(`/api/medrec/report?from=${from}&to=${to}`).then(setR).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <div className="row"><Range from={from} to={to} setFrom={setFrom} setTo={setTo} /></div>
      <Note error={error} />
      {r && <Table label="Reconciliation report" heads={['On admission', 'On discharge', 'Changed', 'Stopped', 'On hold', 'New', 'Only one source']} empty={false}>
        <tr><td>{r.admissions}</td><td>{r.discharges}</td><td>{r.changed}</td><td>{r.stopped}</td><td>{r.withheld}</td><td>{r.new}</td><td>{r.singleSource}</td></tr>
      </Table>}
    </section>
  );
}

// ================================================================== safeguarding
const notAskedReasons: [string, string][] = [['NotAlone', 'Not alone'], ['Declined', 'Declined'], ['TooUnwell', 'Too unwell'], ['NeedsInterpreter', 'Needs an interpreter'], ['Other', 'Other']];

export function Safeguarding() {
  const { can } = useSession();
  const tabs: [string, string][] = [];
  if (can(Perm.SgScreen) || can(Perm.SgView)) tabs.push(['screen', 'Screening'], ['due', 'Due this week']);
  if (can(Perm.SgRestraint) || can(Perm.SgManage)) tabs.push(['restraint', 'Restraint and seclusion']);
  if (can(Perm.SgManage)) tabs.push(['report', 'Reports'], ['settings', 'Settings']);
  const [tab, setTab] = useState(tabs[0]?.[0] ?? 'screen');
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Safeguarding')}</h1><p className="muted">{tx('Family violence and child protection screening, asked privately and kept private, and the restraint and seclusion register.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'screen' && <ScreenPatient canScreen={can(Perm.SgScreen)} />}
      {tab === 'due' && <ScreenDue />}
      {tab === 'restraint' && <Restraints canRecord={can(Perm.SgRestraint)} canManage={can(Perm.SgManage)} />}
      {tab === 'report' && <SafeguardReport />}
      {tab === 'settings' && <SafeguardSettings />}
    </div>
  );
}

function ScreenPatient({ canScreen }: { canScreen: boolean }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [rows, setRows] = useState<any[] | null>(null);
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { if (patient) api<any[]>(`/api/safeguarding/patients/${patient.id}`).then(setRows).catch((e) => setError(errText(e))); else setRows(null); }, [patient]);
  useEffect(load, [load]);
  return (
    <div className="stack">
      <PatientPicker value={patient} onChange={setPatient} />
      {patient && <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Screens')}</h2>{canScreen && <button className="btn btn-primary" onClick={() => setOpen(true)}>{tx('Record a screen')}</button>}</div>
        <p className="small muted">{tx('Only ask when the patient is alone (no partner, family or children over two). Use a professional interpreter, never family.')}</p>
        {rows && <Table label="Screens" heads={['When', 'Kind', 'Asked', 'Disclosed', 'Risk', 'Actions', 'Notes', 'By']} empty={rows.length === 0}>
          {rows.map((r) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{tx(r.kind === 'FamilyViolence' ? 'Family violence' : 'Child protection')}</td><td>{r.asked ? tx('Yes') : `${tx('No')} – ${tx(label(r.notAsked ?? ''))}`}</td>
            <td>{tx(r.disclosed ? 'Yes' : 'No')}</td><td>{tx(r.risk)}</td><td>{r.actions}</td><td>{r.notes}</td><td>{r.by}</td></tr>)}
        </Table>}
        <Note error={error} />
      </section>}
      {open && patient && <ScreenForm patientId={patient.id} onClose={() => setOpen(false)} onDone={() => { setOpen(false); load(); }} />}
    </div>
  );
}

function ScreenForm({ patientId, onClose, onDone }: { patientId: string; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>({ kind: 'FamilyViolence', asked: 'yes', notAsked: 'NotAlone', disclosed: false, risk: 'None', actions: [] as string[], notes: '' });
  const [names, setNames] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<string[]>('/api/safeguarding/actions').then(setNames).catch((e) => setError(errText(e))); }, []);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const save = async () => {
    setError(null);
    const asked = f.asked === 'yes';
    try { await api('/api/safeguarding/screens', { body: { patientId, kind: f.kind, asked, notAsked: asked ? null : f.notAsked, disclosed: asked && f.disclosed, risk: asked && f.disclosed ? f.risk : 'None', actions: f.actions, notes: f.notes || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record a screen')} onClose={onClose}>
      <div className="stack">
        <label>{tx('Screen')}<select value={f.kind} onChange={(e) => set('kind', e.target.value)}><option value="FamilyViolence">{tx('Family violence')}</option><option value="ChildProtection">{tx('Child protection')}</option></select></label>
        <label>{tx('Were the questions asked?')}<select value={f.asked} onChange={(e) => set('asked', e.target.value)}><option value="yes">{tx('Yes')}</option><option value="no">{tx('No')}</option></select></label>
        {f.asked === 'no' && <label>{tx('Why not')}<select value={f.notAsked} onChange={(e) => set('notAsked', e.target.value)}>{notAskedReasons.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>}
        {f.asked === 'yes' && <label className="check"><input type="checkbox" checked={f.disclosed} onChange={(e) => set('disclosed', e.target.checked)} /> {tx('Disclosed, or a concern found')}</label>}
        {f.asked === 'yes' && f.disclosed && <>
          <label>{tx('Risk')}<select value={f.risk} onChange={(e) => set('risk', e.target.value)}>{['None', 'Low', 'Medium', 'High'].map((r) => <option key={r} value={r}>{tx(r)}</option>)}</select></label>
          <fieldset><legend>{tx('Actions')}</legend><div className="row wrap">{names.map((a) => <label key={a} className="check"><input type="checkbox" checked={f.actions.includes(a)} onChange={(e) => set('actions', e.target.checked ? [...f.actions, a] : f.actions.filter((x: string) => x !== a))} /> {tx(a)}</label>)}</div></fieldset>
        </>}
        <label>{tx('Private notes (encrypted, only the safeguarding lead can read them)')}<textarea rows={3} value={f.notes} onChange={(e) => set('notes', e.target.value)} maxLength={4000} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Save screen" onClose={onClose} />
      </div>
    </Modal>
  );
}

function ScreenDue() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/safeguarding/due').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <p className="small muted">{tx('Patients on a theatre list in the next 7 days who are due a family violence screen.')}</p>
      <Note error={error} />
      {rows && <Table label="Screens due" heads={['Patient', 'MRN', 'Age', 'Booked for', 'Last screened']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.patientId}><td>{r.name}</td><td>{r.mrn}</td><td>{r.age}</td><td>{formatDate(r.bookedFor)}</td><td>{r.lastScreened ? formatDate(r.lastScreened) : tx('Never')}</td></tr>)}
      </Table>}
    </section>
  );
}

function Restraints({ canRecord, canManage }: { canRecord: boolean; canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [start, setStart] = useState(false);
  const [act, setAct] = useState<{ kind: string; r: any } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/safeguarding/restraints?open=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row"><h2 className="grow">{tx('Open events and debriefs due')}</h2>{canRecord && <button className="btn btn-primary" onClick={() => setStart(true)}>{tx('Start restraint or seclusion')}</button>}</div>
      <p className="small muted">{tx('Restraint is the last resort. Record what was tried first, check the patient often, end it as soon as it is safe, and debrief with the patient and staff.')}</p>
      <Note error={error} />
      {rows && <Table label="Restraint events" heads={['Number', 'Patient', 'Kind', 'Ward', 'Started', 'Minutes', 'Last check', 'Action']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.id} className={r.checkOverdue ? 'row-warn' : ''}><td>{r.number}</td><td>{r.patient}</td><td>{tx(r.kind)}</td><td>{r.ward}</td><td>{nzDateTime(r.startedAt)}</td><td>{r.minutes}</td>
          <td>{r.lastCheck ? nzDateTime(r.lastCheck) : tx('None')}{r.checkOverdue && <strong> – {tx('check overdue')}</strong>}</td>
          <td className="row">{!r.endedAt && canRecord && <><button className="btn btn-light" onClick={() => setAct({ kind: 'check', r })}>{tx('Record check')}</button><button className="btn btn-light" onClick={() => setAct({ kind: 'end', r })}>{tx('End event')}</button></>}
            {r.debriefDue && <button className="btn btn-light" onClick={() => setAct({ kind: 'debrief', r })}>{tx('Debrief')}</button>}</td></tr>)}
      </Table>}
      {canManage && <ExportButton label={tx('Download the register')} path="/api/safeguarding/restraints/download" body={{ from: monthAgo(), to: todayIso() }} />}
      {start && <RestraintStartForm onClose={() => setStart(false)} onDone={() => { setStart(false); load(); }} />}
      {act && <RestraintAction a={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </section>
  );
}

function RestraintStartForm({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ kind: 'Physical', ward: '', reason: '', lessRestrictiveTried: '', authorisedBy: '' });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: string) => setF({ ...f, [k]: v });
  const save = async () => { setError(null); try { await api('/api/safeguarding/restraints', { body: { ...f, patientId: patient?.id } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Start restraint or seclusion')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row"><label>{tx('Kind')}<select value={f.kind} onChange={(e) => set('kind', e.target.value)}>{['Physical', 'Mechanical', 'Environmental', 'Seclusion'].map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
          <label>{tx('Ward')}<input value={f.ward} onChange={(e) => set('ward', e.target.value)} /></label><label>{tx('Authorised by')}<input value={f.authorisedBy} onChange={(e) => set('authorisedBy', e.target.value)} /></label></div>
        <label>{tx('Reason')}<textarea rows={2} value={f.reason} onChange={(e) => set('reason', e.target.value)} /></label>
        <label>{tx('Less restrictive options tried first')}<textarea rows={2} value={f.lessRestrictiveTried} onChange={(e) => set('lessRestrictiveTried', e.target.value)} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Start" onClose={onClose} disabled={!patient} />
      </div>
    </Modal>
  );
}

function RestraintAction({ a, onClose, onDone }: { a: { kind: string; r: any }; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ breathing: true, circulation: true, comfort: true, note: '', injury: false });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    const base = `/api/safeguarding/restraints/${a.r.id}`;
    try {
      if (a.kind === 'check') await api(`${base}/checks`, { body: { breathing: f.breathing, circulation: f.circulation, comfort: f.comfort, note: f.note || null } });
      else if (a.kind === 'end') await api(`${base}/end`, { body: { note: f.note || null, injury: f.injury } });
      else await api(`${base}/debrief`, { body: { text: f.note } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const title = a.kind === 'check' ? 'Record check' : a.kind === 'end' ? 'End event' : 'Debrief';
  return (
    <Modal title={`${tx(title)} – ${a.r.number}`} onClose={onClose}>
      <div className="stack">
        {a.kind === 'check' && <div className="row wrap">{(['breathing', 'circulation', 'comfort'] as const).map((k) => <label key={k} className="check"><input type="checkbox" checked={f[k]} onChange={(e) => setF({ ...f, [k]: e.target.checked })} /> {tx(k === 'breathing' ? 'Breathing OK' : k === 'circulation' ? 'Circulation OK' : 'Comfort, fluids and toilet OK')}</label>)}</div>}
        {a.kind === 'end' && <label className="check"><input type="checkbox" checked={f.injury} onChange={(e) => setF({ ...f, injury: e.target.checked })} /> {tx('Anyone injured')}</label>}
        <label>{tx(a.kind === 'debrief' ? 'Debrief (what happened, the patient\'s view, what could be done differently)' : 'Note')}<textarea rows={3} value={f.note} onChange={(e) => setF({ ...f, note: e.target.value })} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function SafeguardReport() {
  const [from, setFrom] = useState(monthAgo());
  const [to, setTo] = useState(todayIso());
  const [s, setS] = useState<any>(null);
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api(`/api/safeguarding/report?from=${from}&to=${to}`).then(setS).catch((e) => setError(errText(e)));
    api(`/api/safeguarding/restraints/report?from=${from}&to=${to}`).then(setR).catch((e) => setError(errText(e)));
  }, [from, to]);
  return (
    <section className="card stack">
      <div className="row"><Range from={from} to={to} setFrom={setFrom} setTo={setTo} /></div>
      <Note error={error} />
      {s && <Table label="Screening" heads={['Screened', 'Not asked', 'Disclosed', 'High risk']} empty={false}><tr><td>{s.screened}</td><td>{s.notAsked}</td><td>{s.disclosed}</td><td>{s.highRisk}</td></tr></Table>}
      {r && <Table label="Restraint" heads={['Events', 'Patients', 'Total minutes', 'Seclusions', 'Injuries', 'Debriefs overdue']} empty={false}><tr><td>{r.events}</td><td>{r.patients}</td><td>{r.totalMinutes}</td><td>{r.seclusions}</td><td>{r.injuries}</td><td>{r.debriefsMissing}</td></tr></Table>}
    </section>
  );
}

function SafeguardSettings() {
  const [s, setS] = useState<any>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/safeguarding/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  const save = async () => { setError(null); setMsg(null); try { await api('/api/safeguarding/settings', { method: 'PUT', body: s }); setMsg(tx('Saved.')); } catch (e) { setError(errText(e)); } };
  if (!s) return <Note error={error} />;
  return (
    <section className="card stack">
      <div className="row">
        <label>{tx('Screen patients aged')}<input type="number" value={s.minAge} onChange={(e) => setS({ ...s, minAge: Number(e.target.value) })} /></label>
        <label>{tx('Screen again every (months)')}<input type="number" value={s.rescreenMonths} onChange={(e) => setS({ ...s, rescreenMonths: Number(e.target.value) })} /></label>
        <label>{tx('Restraint checks every (minutes)')}<input type="number" value={s.checkMinutes} onChange={(e) => setS({ ...s, checkMinutes: Number(e.target.value) })} /></label>
      </div>
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button></div>
    </section>
  );
}

// ================================================================== clinical photos
const photoKinds: [string, string][] = [['Wound', 'Wound'], ['PressureInjury', 'Pressure injury'], ['SurgicalSite', 'Surgical site'], ['Skin', 'Skin'], ['Burn', 'Burn'], ['Other', 'Other']];

/** Shrinks the photo on the device (which also drops its location data) and returns base64 JPEG. Nothing is saved on the phone. */
async function shrink(file: File): Promise<string> {
  const bmp = await createImageBitmap(file);
  const scale = Math.min(1, 1600 / Math.max(bmp.width, bmp.height));
  const c = document.createElement('canvas');
  c.width = Math.round(bmp.width * scale); c.height = Math.round(bmp.height * scale);
  c.getContext('2d')!.drawImage(bmp, 0, 0, c.width, c.height);
  return c.toDataURL('image/jpeg', 0.85).split(',')[1];
}

export function ClinicalPhotos() {
  const { can } = useSession();
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Clinical photos')}</h1><p className="muted">{tx('Wound and clinical photos taken on a hospital phone or tablet go straight into the record. Location data is removed, photos are encrypted, and nothing is kept on the device.')}</p></div>
      <PatientPicker value={patient} onChange={setPatient} />
      {patient && <PatientPhotos key={patient.id} patientId={patient.id} canTake={can(Perm.CphTake)} canManage={can(Perm.CphManage)} />}
    </div>
  );
}

function PatientPhotos({ patientId, canTake, canManage }: { patientId: string; canTake: boolean; canManage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [take, setTake] = useState(false);
  const [wound, setWound] = useState(false);
  const [show, setShow] = useState<any>(null);
  const [withdraw, setWithdraw] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/photos/patients/${patientId}`).then(setV).catch((e) => setError(errText(e))); }, [patientId]);
  useEffect(load, [load]);
  if (!v) return <Note error={error} />;
  return (
    <div className="stack">
      <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Wounds')}</h2>{canTake && <button className="btn btn-light" onClick={() => setWound(true)}>{tx('Add wound')}</button>}{canTake && <button className="btn btn-primary" onClick={() => setTake(true)}>{tx('Take photo')}</button>}</div>
        <Table label="Wounds" heads={['Site', 'Kind', 'Stage', 'Found', 'Photos', 'First size (mm²)', 'Latest size (mm²)', 'Trend']} empty={v.wounds.length === 0}>
          {v.wounds.map((w: any) => <tr key={w.id}><td>{w.site}</td><td>{tx(label(w.kind))}</td><td>{w.stage}</td><td>{formatDate(w.foundOn)}</td><td>{w.photos}</td><td>{w.firstArea ?? ''}</td><td>{w.latestArea ?? ''}</td><td>{tx(w.trend)}</td></tr>)}
        </Table>
      </section>
      <section className="card stack">
        <h2>{tx('Photos')}</h2>
        <Table label="Photos" heads={['Taken', 'Site', 'Kind', 'Size (mm)', 'Consent', 'By', 'Action']} empty={v.photos.length === 0}>
          {v.photos.map((p: any) => <tr key={p.id}><td>{nzDateTime(p.takenAt)}</td><td>{p.bodySite}</td><td>{tx(label(p.kind))}</td><td>{p.lengthMm != null ? `${p.lengthMm} × ${p.widthMm ?? '?'}${p.depthMm != null ? ` × ${p.depthMm}` : ''}` : ''}</td><td>{tx(label(p.consent))}</td><td>{p.takenBy}</td>
            <td className="row">{p.withdrawn ? <span className="muted">{tx('Withdrawn')}: {p.withdrawnReason}</span> : <><button className="btn btn-light" onClick={() => setShow(p)}>{tx('View')}</button>{canManage && <button className="btn btn-light" onClick={() => setWithdraw(p)}>{tx('Withdraw')}</button>}</>}</td></tr>)}
        </Table>
      </section>
      <Note error={error} />
      {show && <Modal title={`${show.bodySite} – ${nzDateTime(show.takenAt)}`} onClose={() => setShow(null)} wide><img className="clinical-photo" src={`/api/photos/photos/${show.id}/image`} alt={`${tx('Clinical photo')}: ${show.bodySite}`} /></Modal>}
      {take && <TakePhoto patientId={patientId} wounds={v.wounds} onClose={() => setTake(false)} onDone={() => { setTake(false); load(); }} />}
      {wound && <WoundForm patientId={patientId} onClose={() => setWound(false)} onDone={() => { setWound(false); load(); }} />}
      {withdraw && <WithdrawPhoto p={withdraw} onClose={() => setWithdraw(null)} onDone={() => { setWithdraw(null); load(); }} />}
    </div>
  );
}

function TakePhoto({ patientId, wounds, onClose, onDone }: { patientId: string; wounds: any[]; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ woundId: wounds.find((w) => !w.healedOn)?.id ?? '', kind: 'Wound', bodySite: wounds[0]?.site ?? '', consent: 'Verbal', lengthMm: '', widthMm: '', depthMm: '', note: '' });
  const [data, setData] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: string) => setF({ ...f, [k]: v });
  const pick = async (file?: File) => { setError(null); if (!file) return; try { setData(await shrink(file)); } catch { setError(tx('That file is not a photo.')); } };
  const save = async () => {
    setError(null); setBusy(true);
    try { await api('/api/photos/photos', { body: { patientId, woundId: f.woundId || null, kind: f.kind, bodySite: f.bodySite, consent: f.consent, lengthMm: num(f.lengthMm), widthMm: num(f.widthMm), depthMm: num(f.depthMm), note: f.note || null, contentBase64: data } }); onDone(); }
    catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  return (
    <Modal title={tx('Take photo')} onClose={onClose}>
      <div className="stack">
        <label>{tx('Photo')}<input type="file" accept="image/jpeg,image/png" capture="environment" onChange={(e) => pick(e.target.files?.[0])} /></label>
        {data && <p className="ok-text" role="status">{tx('Photo ready.')}</p>}
        <div className="row"><label>{tx('Wound')}<select value={f.woundId} onChange={(e) => { const w = wounds.find((x) => x.id === e.target.value); setF({ ...f, woundId: e.target.value, bodySite: w?.site ?? f.bodySite }); }}><option value="">{tx('Not a tracked wound')}</option>{wounds.map((w) => <option key={w.id} value={w.id}>{w.site}</option>)}</select></label>
          <label>{tx('Kind')}<select value={f.kind} onChange={(e) => set('kind', e.target.value)}>{photoKinds.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label></div>
        <label>{tx('Body site')}<input value={f.bodySite} onChange={(e) => set('bodySite', e.target.value)} /></label>
        <div className="row"><label>{tx('Length (mm)')}<input type="number" value={f.lengthMm} onChange={(e) => set('lengthMm', e.target.value)} /></label><label>{tx('Width (mm)')}<input type="number" value={f.widthMm} onChange={(e) => set('widthMm', e.target.value)} /></label><label>{tx('Depth (mm)')}<input type="number" value={f.depthMm} onChange={(e) => set('depthMm', e.target.value)} /></label></div>
        <label>{tx('Consent')}<select value={f.consent} onChange={(e) => set('consent', e.target.value)}><option value="Verbal">{tx('Verbal')}</option><option value="Written">{tx('Written')}</option><option value="BestInterests">{tx('Best interests (patient unable)')}</option></select></label>
        <label>{tx('Note')}<input value={f.note} onChange={(e) => set('note', e.target.value)} maxLength={1000} /></label>
        <Note error={error} />
        <Buttons ok={save} label={busy ? 'Saving…' : 'Save photo'} onClose={onClose} disabled={!data || busy} />
      </div>
    </Modal>
  );
}

function WoundForm({ patientId, onClose, onDone }: { patientId: string; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ kind: 'Wound', site: '', stage: '', foundOn: todayIso() });
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api('/api/photos/wounds', { body: { ...f, patientId, stage: f.stage || null, healedOn: null } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Add wound')} onClose={onClose}>
      <div className="stack">
        <div className="row"><label>{tx('Kind')}<select value={f.kind} onChange={(e) => setF({ ...f, kind: e.target.value })}>{photoKinds.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
          <label>{tx('Body site')}<input value={f.site} onChange={(e) => setF({ ...f, site: e.target.value })} /></label></div>
        <div className="row"><label>{tx('Stage or type')}<input value={f.stage} onChange={(e) => setF({ ...f, stage: e.target.value })} /></label><label>{tx('Found on')}<input type="date" value={f.foundOn} onChange={(e) => setF({ ...f, foundOn: e.target.value })} /></label></div>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function WithdrawPhoto({ p, onClose, onDone }: { p: any; onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/photos/photos/${p.id}/withdraw`, { body: { text } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Withdraw photo')} onClose={onClose}>
      <div className="stack">
        <p className="small muted">{tx('Photos are part of the record and are never deleted. A withdrawn photo can no longer be opened.')}</p>
        <label>{tx('Reason')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={200} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Withdraw" onClose={onClose} />
      </div>
    </Modal>
  );
}

// ================================================================== theatre utilisation
const delayReasons: [string, string][] = [['PatientNotReady', 'Patient not ready'], ['SurgeonLate', 'Surgeon late'], ['AnaesthetistLate', 'Anaesthetist late'], ['EquipmentOrTrays', 'Equipment or trays'], ['BedOrWard', 'Bed or ward'], ['Staffing', 'Staffing'], ['PreviousCaseOverran', 'Previous case overran'], ['Other', 'Other']];

export function TheatreUtil() {
  const { can } = useSession();
  const [tab, setTab] = useState('summary');
  const tabs: [string, string][] = [['summary', 'Utilisation'], ['order', 'Suggested list order']];
  if (can(Perm.TuManage)) tabs.push(['settings', 'Targets']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Theatre utilisation')}</h1><p className="muted">{tx('How well theatre time is used: late starts, overruns, unused time, turnaround and cancellations on the day, from the in and out times on each case.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'summary' && <UtilSummary />}
      {tab === 'order' && <ListOrder canApply={can(Perm.TuManage)} canDelay={can(Perm.TuRecord) || can(Perm.TuManage)} />}
      {tab === 'settings' && <UtilSettings />}
    </div>
  );
}

function UtilSummary() {
  const [from, setFrom] = useState(daysAgo(90));
  const [to, setTo] = useState(todayIso());
  const [s, setS] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api(`/api/theatreutil/summary?from=${from}&to=${to}`).then(setS).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <div className="stack">
      <section className="card stack">
        <div className="row"><Range from={from} to={to} setFrom={setFrom} setTo={setTo} /><ExportButton label={tx('Download')} path="/api/theatreutil/download" body={{ from, to }} /></div>
        <Note error={error} />
        {s && <div className="stat-row">
          <div className="stat"><strong>{s.percent}%</strong><span>{tx('Used')} ({tx('target')} {s.targetPercent}%)</span></div>
          <div className="stat"><strong>{s.recorded} / {s.sessions}</strong><span>{tx('Lists with times')}</span></div>
          <div className="stat"><strong>{s.lateStarts}</strong><span>{tx('Late starts')}</span></div>
          <div className="stat"><strong>{s.overruns}</strong><span>{tx('Overruns')}</span></div>
          <div className="stat"><strong>{s.unused}</strong><span>{tx('Unused minutes')}</span></div>
          <div className="stat"><strong>{s.cancelledOnDay}</strong><span>{tx('Cancelled on the day')}</span></div>
        </div>}
      </section>
      {s && <section className="card stack">
        <h2>{tx('By surgeon')}</h2>
        <Table label="By surgeon" heads={['Surgeon', 'Lists', 'Used %', 'Late starts', 'Overruns', 'Unused minutes', 'Cancelled on the day']} empty={s.bySurgeon.length === 0}>
          {s.bySurgeon.map((g: any) => <tr key={g.name}><td>{g.name}</td><td>{g.sessions}</td><td>{g.percent}%</td><td>{g.lateStarts}</td><td>{g.overruns}</td><td>{g.unused}</td><td>{g.cancelledOnDay}</td></tr>)}
        </Table>
        <h2>{tx('Lists')}</h2>
        <Table label="Lists" heads={['Date', 'Theatre', 'Surgeon', 'Used %', 'Late start', 'Overrun', 'Unused', 'Turnaround', 'Cases', 'Delays (min)']} empty={s.lists.length === 0}>
          {s.lists.map((l: any) => <tr key={l.sessionId}><td>{formatDate(l.date)}</td><td>{l.theatre}</td><td>{l.surgeon}</td><td>{l.timesRecorded ? `${l.percent}%` : tx('No times')}</td><td>{l.lateStart}</td><td>{l.overrun}</td><td>{l.unused}</td><td>{l.averageTurnaround}</td><td>{l.cases}</td><td>{l.delayMinutes}</td></tr>)}
        </Table>
        {Object.keys(s.delayMinutesByReason).length > 0 && <p className="small">{tx('Delay minutes by reason')}: {Object.entries(s.delayMinutesByReason).map(([k, v]) => `${tx(delayReasons.find(([d]) => d === k)?.[1] ?? k)} ${v}`).join(', ')}</p>}
      </section>}
    </div>
  );
}

function ListOrder({ canApply, canDelay }: { canApply: boolean; canDelay: boolean }) {
  const [date, setDate] = useState(todayIso());
  const [sessions, setSessions] = useState<any[] | null>(null);
  const [id, setId] = useState('');
  const [sug, setSug] = useState<any>(null);
  const [delay, setDelay] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>(`/api/theatre/sessions?from=${date}&to=${date}`).then((s) => { setSessions(s); setId(s[0]?.id ?? ''); }).catch((e) => setError(errText(e))); }, [date]);
  const load = useCallback(() => { setSug(null); if (id) api(`/api/theatreutil/sessions/${id}/suggest`).then(setSug).catch((e) => setError(errText(e))); }, [id]);
  useEffect(load, [load]);
  const apply = async () => { setError(null); setMsg(null); try { await api(`/api/theatreutil/sessions/${id}/order`, { body: { order: sug.cases.map((c: any) => c.bookingId) } }); setMsg(tx('List order changed.')); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row"><label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
        <label>{tx('List')}<select value={id} onChange={(e) => setId(e.target.value)}>{(sessions ?? []).map((s) => <option key={s.id} value={s.id}>{s.locationName} {s.startTime?.slice(0, 5)} {s.surgeon}</option>)}</select></label>
        {canDelay && id && <button className="btn btn-light" onClick={() => setDelay(true)}>{tx('Record a delay')}</button>}</div>
      {sessions && sessions.length === 0 && <p className="muted">{tx('No lists on this day.')}</p>}
      <Note error={error} msg={msg} />
      {sug && <>
        <p>{tx('Predicted finish')}: {sug.predictedEnd.slice(0, 5)} ({tx('list ends')} {sug.end.slice(0, 5)}){sug.predictedOverrun > 0 && <strong> – {tx('likely to overrun by')} {sug.predictedOverrun} {tx('min')}</strong>}</p>
        <Table label="Suggested order" heads={['Suggested', 'Now', 'Patient', 'Procedure', 'Anaesthetic', 'Booked (min)', 'Usually takes (min)', 'Why']} empty={sug.cases.length === 0}>
          {sug.cases.map((c: any) => <tr key={c.bookingId}><td>{c.suggestedOrder}</td><td>{c.currentOrder}</td><td>{c.patient}</td><td>{c.procedure}</td><td>{tx(c.anaesthetic)}</td><td>{c.booked}</td><td>{c.predicted ?? ''}</td><td>{c.reason ?? ''}</td></tr>)}
        </Table>
        <p className="small muted">{tx('A suggestion only: the surgeon and anaesthetist decide the order.')}</p>
        {canApply && sug.changed && sug.canApply && <div className="row"><button className="btn btn-primary" onClick={apply}>{tx('Use this order')}</button></div>}
      </>}
      {delay && <DelayForm sessionId={id} cases={sug?.cases ?? []} onClose={() => setDelay(false)} onDone={() => { setDelay(false); setMsg(tx('Delay recorded.')); }} />}
    </section>
  );
}

function DelayForm({ sessionId, cases, onClose, onDone }: { sessionId: string; cases: any[]; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ bookingId: '', minutes: '10', reason: 'PatientNotReady', note: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api('/api/theatreutil/delays', { body: { sessionId, bookingId: f.bookingId || null, minutes: Number(f.minutes), reason: f.reason, note: f.note || null } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Record a delay')} onClose={onClose}>
      <div className="stack">
        <label>{tx('Case')}<select value={f.bookingId} onChange={(e) => setF({ ...f, bookingId: e.target.value })}><option value="">{tx('Whole list')}</option>{cases.map((c) => <option key={c.bookingId} value={c.bookingId}>{c.patient} – {c.procedure}</option>)}</select></label>
        <div className="row"><label>{tx('Minutes')}<input type="number" value={f.minutes} onChange={(e) => setF({ ...f, minutes: e.target.value })} /></label>
          <label>{tx('Reason')}<select value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })}>{delayReasons.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label></div>
        <label>{tx('Note')}<input value={f.note} onChange={(e) => setF({ ...f, note: e.target.value })} maxLength={500} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function UtilSettings() {
  const [s, setS] = useState<any>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/theatreutil/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  const save = async () => { setError(null); setMsg(null); try { await api('/api/theatreutil/settings', { method: 'PUT', body: s }); setMsg(tx('Saved.')); } catch (e) { setError(errText(e)); } };
  if (!s) return <Note error={error} />;
  return (
    <section className="card stack">
      <div className="row">
        <label>{tx('Target use (%)')}<input type="number" value={s.targetPercent} onChange={(e) => setS({ ...s, targetPercent: Number(e.target.value) })} /></label>
        <label>{tx('Turnaround between cases (minutes)')}<input type="number" value={s.turnaroundMinutes} onChange={(e) => setS({ ...s, turnaroundMinutes: Number(e.target.value) })} /></label>
        <label>{tx('Late start grace (minutes)')}<input type="number" value={s.lateStartGraceMinutes} onChange={(e) => setS({ ...s, lateStartGraceMinutes: Number(e.target.value) })} /></label>
      </div>
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button></div>
    </section>
  );
}
