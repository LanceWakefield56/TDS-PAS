import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// Medical specialties 1 (0.70.0, ADR 0087): maternity, intensive care, oncology and mental health. BrightPAS suggests; clinicians decide.

type Field = { k: string; label: string; type?: 'text' | 'number' | 'date' | 'datetime' | 'select' | 'check' | 'textarea'; options?: [string, string][]; initial?: string };
type Values = Record<string, string>;
const num = (v: string) => (v.trim() === '' ? null : Number(v));
const when = (v: string) => new Date(v).toISOString();
const localNow = () => { const d = new Date(); d.setMinutes(d.getMinutes() - d.getTimezoneOffset()); return d.toISOString().slice(0, 16); };
const day = (iso: string | null | undefined) => (iso ? formatDate(iso) : '–');

/** One pop-up form built from a field list; send() turns the values into the request. */
function FormModal({ title, fields, button, send, onClose, onSaved }: { title: string; fields: Field[]; button: string; send: (v: Values) => Promise<unknown>; onClose: () => void; onSaved: (r: unknown) => void }) {
  const [v, setV] = useState<Values>(() => Object.fromEntries(fields.map((f) => [f.k, f.initial ?? (f.type === 'datetime' ? localNow() : f.type === 'date' ? todayIso() : f.type === 'select' ? (f.options?.[0]?.[0] ?? '') : '')])));
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const set = (k: string, x: string) => setV((o) => ({ ...o, [k]: x }));
  const save = async () => { setError(null); setBusy(true); try { onSaved(await send(v)); } catch (e) { setError(errText(e)); } finally { setBusy(false); } };
  return (
    <Modal title={title} onClose={onClose}>
      <div className="form-grid">
        {fields.map((f) => {
          const t = f.type ?? 'text';
          if (t === 'check') return <label key={f.k} className="check"><input type="checkbox" checked={v[f.k] === 'true'} onChange={(e) => set(f.k, String(e.target.checked))} />{tx(f.label)}</label>;
          if (t === 'select') return <label key={f.k}>{tx(f.label)}<select value={v[f.k]} onChange={(e) => set(f.k, e.target.value)}>{f.options!.map(([o, l]) => <option key={o} value={o}>{tx(l)}</option>)}</select></label>;
          if (t === 'textarea') return <label key={f.k}>{tx(f.label)}<textarea value={v[f.k]} maxLength={500} onChange={(e) => set(f.k, e.target.value)} /></label>;
          return <label key={f.k}>{tx(f.label)}<input type={t === 'datetime' ? 'datetime-local' : t} value={v[f.k]} onChange={(e) => set(f.k, e.target.value)} /></label>;
        })}
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" disabled={busy} onClick={save}>{tx(button)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

type Form = { title: string; fields: Field[]; button: string; send: (v: Values) => Promise<unknown> } | null;

/** The shared page frame: tabs, a patient tab with a picker, and the open form. */
function useFrame(defaultTab: string, tabs: [string, string][]) {
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? defaultTab;
  const current = tabs.some(([k]) => k === tab) ? tab : defaultTab;
  const [form, setForm] = useState<Form>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [tick, setTick] = useState(0);
  const head = <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>;
  const modal = form && <FormModal {...form} onClose={() => setForm(null)} onSaved={(r) => { setForm(null); setTick((n) => n + 1); const w = (r as { warnings?: string } | null)?.warnings; setMessage(w ? `${tx('Saved. Warning signs:')} ${w}` : tx('Saved.')); }} />;
  const note = message && <div className="notice" role="status">{message}</div>;
  return { current, params, setParams, setForm, modal, note, tick, head };
}

function usePatient(id: string | null) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  useEffect(() => { if (id && patient?.id !== id) api<PatientSummary>(`/api/patients/${id}`).then(setPatient).catch(() => undefined); }, [id, patient]);
  return [patient, setPatient] as const;
}

function useLoad<T>(url: string | null, tick: number) {
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { if (url) api<T>(url).then(setData).catch((e) => setError(errText(e))); else setData(null); }, [url]);
  useEffect(load, [load, tick]);
  return { data, error };
}

function Table({ label, heads, children }: { label: string; heads: string[]; children: React.ReactNode }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead><tbody>{children}</tbody></table>
    </div>
  );
}

const warn = (w: string | null | undefined) => (w ? <span className="pill amber">{w}</span> : '–');
const post = (url: string, body: unknown) => api(url, { body });

// ---------------- Maternity ----------------
export function Maternity() {
  const { can } = useSession();
  const write = can(Perm.MatWrite);
  const f = useFrame('caseload', [['caseload', 'Antenatal caseload'], ['births', 'Births'], ['patient', 'Patient']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Maternity')}</h1><p className="muted">{tx('Pregnancies, antenatal visits, births and babies. Warning signs are suggestions for the midwife or doctor to check.')}</p></div>
      {f.head}{f.note}
      {f.current === 'caseload' && <MatCaseload tick={f.tick} onOpen={open} />}
      {f.current === 'births' && <MatBirths tick={f.tick} />}
      {f.current === 'patient' && <MatPatient id={f.params.get('patient')} write={write} tick={f.tick} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

function MatCaseload({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/maternity/caseload', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('No women in antenatal care.')}</p> : (
        <Table label="Antenatal caseload" heads={['Patient', 'Due', 'Gestation', 'G/P', 'Carer', 'Last visit', 'Warning signs', 'Actions']}>
          {data.map((p) => <tr key={p.id}><td>{p.patient}</td><td>{day(p.dueDate)}</td><td>{p.gestation}</td><td>G{p.gravida} P{p.parity}</td><td>{p.carer ?? '–'}</td><td>{day(p.lastVisit)}</td><td>{warn(p.warnings)}</td><td><button className="btn btn-light btn-small" onClick={() => onOpen(p.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function MatBirths({ tick }: { tick: number }) {
  const { data, error } = useLoad<any[]>('/api/maternity/births', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      <p className="muted">{tx('Births in the last 30 days.')}</p>
      {data.length === 0 ? <p>{tx('No births recorded.')}</p> : (
        <Table label="Births" heads={['Born', 'Mode', 'Sex', 'Weight (g)', 'Apgar 1/5', 'Blood loss (ml)', 'Warning signs']}>
          {data.map((b) => <tr key={b.id}><td>{nzDateTime(b.bornAt)}</td><td>{tx(b.mode)}</td><td>{b.babySex}</td><td>{b.weightGrams}</td><td>{b.apgar1}/{b.apgar5}</td><td>{b.bloodLossMl}</td><td>{warn(b.warnings)}</td></tr>)}
        </Table>
      )}
    </section>
  );
}

function MatPatient({ id, write, tick, setForm }: { id: string | null; write: boolean; tick: number; setForm: (f: Form) => void }) {
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any[]>(patient ? `/api/maternity/patients/${patient.id}` : null, tick);
  const start = () => setForm({
    title: tx('Book a pregnancy'), button: 'Book pregnancy',
    fields: [{ k: 'lmp', label: 'First day of last period', type: 'date' }, { k: 'due', label: 'Due date from a dating scan (optional)', type: 'date', initial: '' }, { k: 'g', label: 'Gravida', type: 'number', initial: '1' }, { k: 'p', label: 'Parity', type: 'number', initial: '0' }, { k: 'carer', label: 'Lead maternity carer' }, { k: 'risk', label: 'Risk factors', type: 'textarea' }],
    send: (v) => post('/api/maternity/pregnancies', { patientId: patient!.id, lastPeriod: v.lmp || null, dueDate: v.due || null, gravida: num(v.g) ?? 1, parity: num(v.p) ?? 0, carer: v.carer, riskFactors: v.risk }),
  });
  const visit = (pid: string) => setForm({
    title: tx('Antenatal visit'), button: 'Save visit',
    fields: [{ k: 'date', label: 'Date', type: 'date' }, { k: 'sys', label: 'Systolic BP', type: 'number' }, { k: 'dia', label: 'Diastolic BP', type: 'number' }, { k: 'fh', label: 'Fundal height (cm)', type: 'number' }, { k: 'fhr', label: 'Fetal heart rate', type: 'number' }, { k: 'prot', label: 'Urine protein (0–4)', type: 'number' }, { k: 'rm', label: 'Reduced movements', type: 'check' }, { k: 'note', label: 'Note', type: 'textarea' }],
    send: (v) => post(`/api/maternity/pregnancies/${pid}/visits`, { date: v.date, systolic: num(v.sys), diastolic: num(v.dia), fundalHeightCm: num(v.fh), fetalHeartRate: num(v.fhr), urineProtein: num(v.prot), reducedMovements: v.rm === 'true', note: v.note }),
  });
  const birth = (pid: string) => setForm({
    title: tx('Record a birth'), button: 'Save birth',
    fields: [{ k: 'at', label: 'Born at', type: 'datetime' }, { k: 'mode', label: 'Mode', type: 'select', options: [['Vaginal', 'Vaginal'], ['Assisted', 'Assisted'], ['Caesarean', 'Caesarean']] }, { k: 'sex', label: 'Baby sex', type: 'select', options: [['Female', 'Female'], ['Male', 'Male'], ['Unknown', 'Not known']] }, { k: 'w', label: 'Weight (g)', type: 'number' }, { k: 'a1', label: 'Apgar at 1 minute', type: 'number' }, { k: 'a5', label: 'Apgar at 5 minutes', type: 'number' }, { k: 'bl', label: 'Blood loss (ml)', type: 'number' }, { k: 'note', label: 'Note', type: 'textarea' }],
    send: (v) => post(`/api/maternity/pregnancies/${pid}/births`, { bornAt: when(v.at), mode: v.mode, babySex: v.sex, weightGrams: num(v.w) ?? 0, apgar1: num(v.a1) ?? 0, apgar5: num(v.a5) ?? 0, bloodLossMl: num(v.bl) ?? 0, note: v.note }),
  });
  const end = (pid: string) => setForm({ title: tx('Close pregnancy record'), button: 'Close record', fields: [{ k: 'r', label: 'Reason', type: 'textarea' }], send: (v) => post(`/api/maternity/pregnancies/${pid}/end`, { reason: v.r }) });
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {write && <div className="row"><button className="btn" onClick={start}>{tx('Book a pregnancy')}</button></div>}
        {data.length === 0 && <p>{tx('No pregnancies recorded.')}</p>}
        {data.map(({ pregnancy: p, gestation }) => (
          <section key={p.id} className="card stack">
            <h2>{tx('Due')} {day(p.dueDate)} <span className="muted small">{tx(p.status)}{gestation && ` · ${gestation} ${tx('weeks')}`} · G{p.gravida} P{p.parity}</span></h2>
            {p.riskFactors && <p className="muted">{p.riskFactors}</p>}
            {write && p.status === 'Antenatal' && <div className="row"><button className="btn btn-light btn-small" onClick={() => visit(p.id)}>{tx('Add visit')}</button><button className="btn btn-light btn-small" onClick={() => birth(p.id)}>{tx('Record birth')}</button><button className="btn btn-light btn-small" onClick={() => end(p.id)}>{tx('Close record')}</button></div>}
            {p.visits.length > 0 && <Table label="Antenatal visits" heads={['Date', 'Weeks', 'BP', 'Fundal height', 'Fetal heart', 'Protein', 'Warning signs']}>
              {p.visits.map((v: any) => <tr key={v.id}><td>{day(v.date)}</td><td>{Math.floor(v.gestationDays / 7)}+{v.gestationDays % 7}</td><td>{v.systolic ?? '–'}/{v.diastolic ?? '–'}</td><td>{v.fundalHeightCm ?? '–'}</td><td>{v.fetalHeartRate ?? '–'}</td><td>{v.urineProtein ?? '–'}</td><td>{warn(v.warnings)}</td></tr>)}
            </Table>}
            {p.births.length > 0 && <Table label="Births" heads={['Born', 'Mode', 'Weight (g)', 'Apgar 1/5', 'Blood loss (ml)', 'Warning signs']}>
              {p.births.map((b: any) => <tr key={b.id}><td>{nzDateTime(b.bornAt)}</td><td>{tx(b.mode)}</td><td>{b.weightGrams}</td><td>{b.apgar1}/{b.apgar5}</td><td>{b.bloodLossMl}</td><td>{warn(b.warnings)}</td></tr>)}
            </Table>}
          </section>
        ))}
      </>}
    </section>
  );
}

// ---------------- Intensive care ----------------
export function Icu() {
  const { can } = useSession();
  const write = can(Perm.IcuWrite);
  const f = useFrame('board', [['board', 'ICU board'], ['patient', 'Patient']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Intensive care')}</h1><p className="muted">{tx('Who is in ICU, their daily SOFA score from the day’s worst values, and fluid balance. Scores support – they do not replace – clinical judgement.')}</p></div>
      {f.head}{f.note}
      {f.current === 'board' && <IcuBoard tick={f.tick} onOpen={open} />}
      {f.current === 'patient' && <IcuPatient id={f.params.get('patient')} write={write} tick={f.tick} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

function IcuBoard({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/icu/board', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('Nobody in ICU.')}</p> : (
        <Table label="ICU board" heads={['Bed', 'Patient', 'Reason', 'Admitted', 'SOFA', 'Ventilated', 'Balance today (ml)', 'Actions']}>
          {data.map((s) => <tr key={s.id}><td>{s.bed}</td><td>{s.patient}</td><td>{s.reason}</td><td>{nzDateTime(s.admittedAt)}</td>
            <td>{s.sofa ?? '–'}{s.previous != null && s.sofa != null && s.sofa > s.previous && <span className="pill amber">{tx('rising')}</span>}</td><td>{s.ventilated ? tx('Yes') : '–'}</td><td>{s.balanceToday}</td>
            <td><button className="btn btn-light btn-small" onClick={() => onOpen(s.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function IcuPatient({ id, write, tick, setForm }: { id: string | null; write: boolean; tick: number; setForm: (f: Form) => void }) {
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any[]>(patient ? `/api/icu/patients/${patient.id}` : null, tick);
  const admit = () => setForm({ title: tx('Admit to ICU'), button: 'Admit', fields: [{ k: 'bed', label: 'Bed' }, { k: 'reason', label: 'Reason for admission', type: 'textarea' }], send: (v) => post('/api/icu/stays', { patientId: patient!.id, bed: v.bed, reason: v.reason }) });
  const score = (sid: string) => setForm({
    title: tx('Daily SOFA score'), button: 'Save score',
    fields: [{ k: 'day', label: 'Day', type: 'date' }, { k: 'pf', label: 'PaO2/FiO2 (mmHg)', type: 'number' }, { k: 'vent', label: 'Ventilated', type: 'check' }, { k: 'plt', label: 'Platelets (×10³/µL)', type: 'number' }, { k: 'bili', label: 'Bilirubin (µmol/L)', type: 'number' }, { k: 'map', label: 'Mean arterial pressure', type: 'number' },
      { k: 'vaso', label: 'Vasopressors', type: 'select', options: [['0', 'None'], ['1', 'Dopamine ≤5 or dobutamine'], ['2', 'Dopamine >5 or (nor)adrenaline ≤0.1'], ['3', 'Dopamine >15 or (nor)adrenaline >0.1']] }, { k: 'gcs', label: 'Glasgow coma scale', type: 'number' }, { k: 'cr', label: 'Creatinine (µmol/L)', type: 'number' }, { k: 'urine', label: 'Urine (ml/day)', type: 'number' }],
    send: (v) => post(`/api/icu/stays/${sid}/scores`, { day: v.day, paO2FiO2: num(v.pf), ventilated: v.vent === 'true', platelets: num(v.plt), bilirubin: num(v.bili), meanArterialPressure: num(v.map), vasopressors: Number(v.vaso), gcs: num(v.gcs), creatinine: num(v.cr), urineMlPerDay: num(v.urine) }),
  });
  const fluid = (sid: string) => setForm({ title: tx('Fluid in or out'), button: 'Save fluid', fields: [{ k: 'dir', label: 'In or out', type: 'select', options: [['in', 'In'], ['out', 'Out']] }, { k: 'ml', label: 'Amount (ml)', type: 'number' }, { k: 'what', label: 'What (e.g. IV saline, urine)' }], send: (v) => post(`/api/icu/stays/${sid}/fluids`, { ml: (num(v.ml) ?? 0) * (v.dir === 'out' ? -1 : 1), what: v.what }) });
  const discharge = (sid: string) => setForm({ title: tx('Discharge from ICU'), button: 'Discharge', fields: [{ k: 'dest', label: 'Going to' }, { k: 'died', label: 'Patient died', type: 'check' }], send: (v) => post(`/api/icu/stays/${sid}/discharge`, { died: v.died === 'true', destination: v.dest }) });
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {write && !data.some((s) => s.status === 'Admitted') && <div className="row"><button className="btn" onClick={admit}>{tx('Admit to ICU')}</button></div>}
        {data.length === 0 && <p>{tx('No ICU stays.')}</p>}
        {data.map((s) => (
          <section key={s.id} className="card stack">
            <h2>{tx('Bed')} {s.bed} <span className="muted small">{tx(s.status)} · {nzDateTime(s.admittedAt)}{s.destination && ` → ${s.destination}`}</span></h2>
            <p>{s.reason}</p>
            {write && s.status === 'Admitted' && <div className="row"><button className="btn btn-light btn-small" onClick={() => score(s.id)}>{tx('Add SOFA score')}</button><button className="btn btn-light btn-small" onClick={() => fluid(s.id)}>{tx('Add fluid')}</button><button className="btn btn-light btn-small" onClick={() => discharge(s.id)}>{tx('Discharge from ICU')}</button></div>}
            {s.scores.length > 0 && <Table label="SOFA scores" heads={['Day', 'Resp', 'Coag', 'Liver', 'CVS', 'CNS', 'Renal', 'Total']}>
              {s.scores.map((x: any) => <tr key={x.id}><td>{day(x.day)}</td><td>{x.respiration}</td><td>{x.coagulation}</td><td>{x.liver}</td><td>{x.cardiovascular}</td><td>{x.neurological}</td><td>{x.renal}</td><td><strong>{x.total}</strong></td></tr>)}
            </Table>}
            {s.fluids.length > 0 && <Table label="Fluids" heads={['Time', 'What', 'ml']}>
              {s.fluids.map((x: any) => <tr key={x.id}><td>{nzDateTime(x.at)}</td><td>{x.what}</td><td>{x.ml > 0 ? `+${x.ml}` : x.ml}</td></tr>)}
            </Table>}
          </section>
        ))}
      </>}
    </section>
  );
}

// ---------------- Oncology ----------------
export function Oncology() {
  const { can } = useSession();
  const f = useFrame('due', [['due', 'Cycles due'], ['patient', 'Patient'], ['mdt', 'MDT meetings'], ['regimens', 'Regimens']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Oncology')}</h1><p className="muted">{tx('Chemotherapy plans with doses worked out from body surface area, checked by a second clinician; cycles, toxicity and MDT meetings.')}</p></div>
      {f.head}{f.note}
      {f.current === 'due' && <OncDue tick={f.tick} onOpen={open} />}
      {f.current === 'patient' && <OncPatient id={f.params.get('patient')} tick={f.tick} setForm={f.setForm} />}
      {f.current === 'mdt' && <OncMdts tick={f.tick} onOpen={open} />}
      {f.current === 'regimens' && <OncRegimens tick={f.tick} manage={can(Perm.OncManage)} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

function OncDue({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/oncology/due', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('No active plans.')}</p> : (
        <Table label="Cycles due" heads={['Patient', 'Regimen', 'Cycle', 'Due', 'Checked', 'Actions']}>
          {data.map((x) => <tr key={x.planId}><td>{x.patient}</td><td>{x.regimen}</td><td>{x.cycle} / {x.of}</td><td>{day(x.due)}</td><td>{x.approved ? tx('Yes') : <span className="pill amber">{tx('Needs second check')}</span>}</td><td><button className="btn btn-light btn-small" onClick={() => onOpen(x.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function OncPatient({ id, tick, setForm }: { id: string | null; tick: number; setForm: (f: Form) => void }) {
  const { can } = useSession();
  const prescribe = can(Perm.OncPrescribe);
  const give = can(Perm.OncGive);
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any>(patient ? `/api/oncology/patients/${patient.id}` : null, tick);
  const { data: regimens } = useLoad<any[]>('/api/oncology/regimens', tick);
  const plan = () => setForm({
    title: tx('Start a treatment plan'), button: 'Save plan',
    fields: [{ k: 'reg', label: 'Regimen', type: 'select', options: (regimens ?? []).map((r) => [r.id, r.name]) }, { k: 'intent', label: 'Intent', type: 'select', options: [['Curative', 'Curative'], ['Adjuvant', 'Adjuvant'], ['Neoadjuvant', 'Neoadjuvant'], ['Palliative', 'Palliative']] }, { k: 'h', label: 'Height (cm)', type: 'number' }, { k: 'w', label: 'Weight (kg)', type: 'number' }, { k: 'start', label: 'Start', type: 'date' }],
    send: (v) => post('/api/oncology/plans', { patientId: patient!.id, regimenId: v.reg, intent: v.intent, heightCm: num(v.h) ?? 0, weightKg: num(v.w) ?? 0, startOn: v.start }),
  });
  const cycle = (p: any) => setForm({
    title: `${tx('Record cycle')} ${p.given.length + 1}`, button: 'Save cycle',
    fields: [{ k: 'date', label: 'Date', type: 'date' }, { k: 'st', label: 'What happened', type: 'select', options: [['Given', 'Given'], ['Reduced', 'Given at a reduced dose'], ['Delayed', 'Delayed'], ['Omitted', 'Omitted']] }, { k: 'pct', label: 'Dose given (%)', type: 'number', initial: '100' }, { k: 'tg', label: 'Worst toxicity grade (0–5)', type: 'number', initial: '0' }, { k: 'tox', label: 'Toxicity' }, { k: 'note', label: 'Note', type: 'textarea' }],
    send: (v) => post(`/api/oncology/plans/${p.id}/cycles`, { number: p.given.length + 1, date: v.date, status: v.st, dosePercent: num(v.pct) ?? 100, toxicityGrade: num(v.tg) ?? 0, toxicity: v.tox, note: v.note }),
  });
  const approve = (pid: string) => setForm({ title: tx('Second check of doses'), button: 'Confirm doses checked', fields: [], send: () => post(`/api/oncology/plans/${pid}/approve`, {}) });
  const stop = (pid: string) => setForm({ title: tx('Stop plan'), button: 'Stop plan', fields: [{ k: 'r', label: 'Reason', type: 'textarea' }], send: (v) => post(`/api/oncology/plans/${pid}/stop`, { reason: v.r }) });
  const mdt = () => setForm({ title: tx('MDT discussion'), button: 'Save MDT', fields: [{ k: 'date', label: 'Date', type: 'date' }, { k: 'tumour', label: 'Tumour group' }, { k: 'q', label: 'Question for the meeting', type: 'textarea' }, { k: 'o', label: 'Outcome', type: 'textarea' }, { k: 'a', label: 'Attendees' }], send: (v) => post('/api/oncology/mdts', { patientId: patient!.id, date: v.date, tumour: v.tumour, question: v.q, outcome: v.o, attendees: v.a }) });
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {prescribe && <div className="row"><button className="btn" onClick={plan}>{tx('Start a treatment plan')}</button><button className="btn btn-light" onClick={mdt}>{tx('Add MDT discussion')}</button></div>}
        {data.plans.length === 0 && <p>{tx('No treatment plans.')}</p>}
        {data.plans.map(({ plan: p, doses }: any) => (
          <section key={p.id} className="card stack">
            <h2>{p.regimenName} <span className="muted small">{tx(p.status)} · {p.intent ?? ''} · {tx('BSA')} {p.bodySurfaceArea} m² · {p.given.length}/{p.cycles} {tx('cycles')}</span></h2>
            <p>{p.approvedBy ? `${tx('Doses checked by')} ${p.approvedBy}` : <span className="pill amber">{tx('Needs second check')}</span>}</p>
            <div className="row">
              {prescribe && p.status === 'Active' && !p.approvedBy && <button className="btn btn-small" onClick={() => approve(p.id)}>{tx('Second check')}</button>}
              {give && p.status === 'Active' && p.approvedBy && <button className="btn btn-light btn-small" onClick={() => cycle(p)}>{tx('Record cycle')}</button>}
              {prescribe && p.status === 'Active' && <button className="btn btn-light btn-small" onClick={() => stop(p.id)}>{tx('Stop plan')}</button>}
            </div>
            <Table label="Doses" heads={['Drug', 'Dose', 'Route', 'Days', 'Calculated dose (mg)']}>
              {doses.map((d: any) => <tr key={d.drug}><td>{d.drug}</td><td>{d.dose} {d.perSquareMetre ? 'mg/m²' : 'mg'}</td><td>{d.route}</td><td>{d.days}</td><td>{d.calculated}</td></tr>)}
            </Table>
            {p.given.length > 0 && <Table label="Cycles" heads={['Cycle', 'Date', 'Status', 'Dose %', 'Toxicity']}>
              {p.given.map((c: any) => <tr key={c.id}><td>{c.number}</td><td>{day(c.date)}</td><td>{tx(c.status)}</td><td>{c.dosePercent}</td><td>{c.toxicityGrade > 0 ? `G${c.toxicityGrade} ${c.toxicity ?? ''}` : '–'}</td></tr>)}
            </Table>}
          </section>
        ))}
        {data.mdts.length > 0 && <section className="card stack"><h2>{tx('MDT meetings')}</h2>
          <Table label="MDT meetings" heads={['Date', 'Tumour', 'Question', 'Outcome']}>{data.mdts.map((m: any) => <tr key={m.id}><td>{day(m.date)}</td><td>{m.tumour}</td><td>{m.question}</td><td>{m.outcome ?? '–'}</td></tr>)}</Table>
        </section>}
      </>}
    </section>
  );
}

function OncMdts({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/oncology/mdts', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('No MDT discussions.')}</p> : (
        <Table label="MDT meetings" heads={['Date', 'Patient', 'Tumour', 'Question', 'Outcome', 'Actions']}>
          {data.map((m) => <tr key={m.id}><td>{day(m.date)}</td><td>{m.patient}</td><td>{m.tumour}</td><td>{m.question}</td><td>{m.outcome ?? <span className="pill amber">{tx('Awaiting')}</span>}</td><td><button className="btn btn-light btn-small" onClick={() => onOpen(m.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function OncRegimens({ tick, manage, setForm }: { tick: number; manage: boolean; setForm: (f: Form) => void }) {
  const { data, error } = useLoad<any[]>('/api/oncology/regimens?all=true', tick);
  const add = () => setForm({
    title: tx('New regimen'), button: 'Save regimen',
    fields: [{ k: 'name', label: 'Name' }, { k: 'tumour', label: 'Tumour group' }, { k: 'cycles', label: 'Cycles', type: 'number', initial: '6' }, { k: 'int', label: 'Days between cycles', type: 'number', initial: '21' }, { k: 'drugs', label: 'Drugs, one per line: name; dose; per m² (y/n); route; days', type: 'textarea' }],
    send: (v) => post('/api/oncology/regimens', {
      id: null, name: v.name, tumour: v.tumour, cycles: num(v.cycles) ?? 1, intervalDays: num(v.int) ?? 21, isActive: true,
      drugs: v.drugs.split('\n').map((l) => l.split(';').map((x) => x.trim())).filter((p) => p[0]).map(([drug, dose, per, route, days]) => ({ drug, dose: Number(dose) || 0, perSquareMetre: per?.toLowerCase() !== 'n', route: route || 'IV', days: days || '1' })),
    }),
  });
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      <p className="muted">{tx('Check every regimen against your cancer service’s approved protocols before use.')}</p>
      {manage && <div className="row"><button className="btn" onClick={add}>{tx('New regimen')}</button></div>}
      <Table label="Regimens" heads={['Name', 'Tumour', 'Cycles', 'Interval (days)', 'Drugs', 'Active']}>
        {data.map((r) => <tr key={r.id}><td>{r.name}</td><td>{r.tumour ?? '–'}</td><td>{r.cycles}</td><td>{r.intervalDays}</td><td>{r.drugs.map((d: any) => `${d.drug} ${d.dose}${d.perSquareMetre ? ' mg/m²' : ' mg'}`).join(', ')}</td><td>{r.isActive ? tx('Yes') : tx('No')}</td></tr>)}
      </Table>
    </section>
  );
}

// ---------------- Mental health ----------------
export function MentalHealth() {
  const { can } = useSession();
  const write = can(Perm.MhWrite);
  const f = useFrame('caseload', [['caseload', 'Caseload'], ['patient', 'Patient']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Mental health')}</h1><p className="muted">{tx('Episodes of care with legal status, observation level, risk reviews, HoNOS scores and leave.')}</p></div>
      {f.head}{f.note}
      {f.current === 'caseload' && <MhCaseload tick={f.tick} onOpen={open} />}
      {f.current === 'patient' && <MhPatient id={f.params.get('patient')} write={write} tick={f.tick} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

function MhCaseload({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/mentalhealth/caseload', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('No open episodes.')}</p> : (
        <Table label="Mental health caseload" heads={['Patient', 'Team', 'Legal status', 'Observation', 'Key worker', 'Due', 'Actions']}>
          {data.map((e) => <tr key={e.id}><td>{e.patient}{e.onLeave && <span className="pill">{tx('On leave')}</span>}</td><td>{e.team}</td><td>{e.legalStatus}{e.legalReviewDue && <div className="small muted">{tx('Review')} {day(e.legalReviewDue)}</div>}</td><td>{tx(e.observation)}</td><td>{e.keyWorker ?? '–'}</td>
            <td>{e.due.length === 0 ? '–' : e.due.map((d: string) => <span key={d} className="pill amber">{tx(d)}</span>)}</td><td><button className="btn btn-light btn-small" onClick={() => onOpen(e.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function MhPatient({ id, write, tick, setForm }: { id: string | null; write: boolean; tick: number; setForm: (f: Form) => void }) {
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any[]>(patient ? `/api/mentalhealth/patients/${patient.id}` : null, tick);
  const { data: meta } = useLoad<any>('/api/mentalhealth/meta', 0);
  const legal: [string, string][] = (meta?.legalStatuses ?? ['Voluntary']).map((s: string) => [s, s]);
  const obs: [string, string][] = [['General', 'General'], ['Intermittent', 'Intermittent'], ['Continuous', 'Continuous']];
  const lvls: [string, string][] = [['Low', 'Low'], ['Medium', 'Medium'], ['High', 'High']];
  const openEp = () => setForm({
    title: tx('Open an episode'), button: 'Open episode',
    fields: [{ k: 'start', label: 'Started', type: 'date' }, { k: 'team', label: 'Team' }, { k: 'legal', label: 'Legal status', type: 'select', options: legal }, { k: 'review', label: 'Legal review due', type: 'date', initial: '' }, { k: 'obs', label: 'Observation level', type: 'select', options: obs }, { k: 'kw', label: 'Key worker' }],
    send: (v) => post('/api/mentalhealth/episodes', { patientId: patient!.id, startedOn: v.start, team: v.team, legalStatus: v.legal, legalReviewDue: v.review || null, observation: v.obs, keyWorker: v.kw }),
  });
  const update = (e: any) => setForm({
    title: tx('Legal status and observation'), button: 'Save changes',
    fields: [{ k: 'legal', label: 'Legal status', type: 'select', options: legal, initial: e.legalStatus }, { k: 'review', label: 'Legal review due', type: 'date', initial: e.legalReviewDue ?? '' }, { k: 'obs', label: 'Observation level', type: 'select', options: obs, initial: e.observation }, { k: 'kw', label: 'Key worker', initial: e.keyWorker ?? '' }],
    send: (v) => api(`/api/mentalhealth/episodes/${e.id}`, { method: 'PUT', body: { legalStatus: v.legal, legalReviewDue: v.review || null, observation: v.obs, keyWorker: v.kw } }),
  });
  const risk = (eid: string) => setForm({
    title: tx('Risk assessment'), button: 'Save risk assessment',
    fields: [{ k: 'sh', label: 'Risk to self', type: 'select', options: lvls }, { k: 'o', label: 'Risk to others', type: 'select', options: lvls }, { k: 'v', label: 'Vulnerability', type: 'select', options: lvls }, { k: 'plan', label: 'Safety plan', type: 'textarea' }, { k: 'by', label: 'Review by', type: 'date' }],
    send: (v) => post(`/api/mentalhealth/episodes/${eid}/risk`, { selfHarm: v.sh, others: v.o, vulnerability: v.v, plan: v.plan, reviewBy: v.by }),
  });
  const honosOpts: [string, string][] = [['0', '0 – no problem'], ['1', '1 – minor'], ['2', '2 – mild'], ['3', '3 – moderate'], ['4', '4 – severe'], ['9', 'Not known']];
  const honos = (eid: string) => setForm({
    title: tx('HoNOS'), button: 'Save HoNOS',
    fields: [{ k: 'stage', label: 'When', type: 'select', options: [['Admission', 'Admission'], ['Review', 'Review'], ['Discharge', 'Discharge']] }, ...((meta?.honos ?? []) as string[]).map((t, i) => ({ k: `i${i}`, label: `${i + 1}. ${t}`, type: 'select' as const, options: honosOpts }))],
    send: (v) => post(`/api/mentalhealth/episodes/${eid}/honos`, { stage: v.stage, items: Array.from({ length: 12 }, (_, i) => Number(v[`i${i}`] ?? 0)) }),
  });
  const leave = (eid: string) => setForm({ title: tx('Leave'), button: 'Start leave', fields: [{ k: 'from', label: 'From', type: 'datetime' }, { k: 'until', label: 'Back by', type: 'datetime' }, { k: 'c', label: 'Conditions', type: 'textarea' }], send: (v) => post(`/api/mentalhealth/episodes/${eid}/leave`, { from: when(v.from), until: when(v.until), conditions: v.c }) });
  const back = (lid: string) => setForm({ title: tx('Back from leave'), button: 'Record return', fields: [{ k: 'n', label: 'Note', type: 'textarea' }], send: (v) => post(`/api/mentalhealth/leave/${lid}/return`, { reason: v.n }) });
  const close = (eid: string) => setForm({ title: tx('Close episode'), button: 'Close episode', fields: [{ k: 'r', label: 'Reason', type: 'textarea' }], send: (v) => post(`/api/mentalhealth/episodes/${eid}/close`, { reason: v.r }) });
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {write && !data.some((e) => e.status === 'Open') && <div className="row"><button className="btn" onClick={openEp}>{tx('Open an episode')}</button></div>}
        {data.length === 0 && <p>{tx('No mental health episodes.')}</p>}
        {data.map((e) => {
          const away = e.leave.find((l: any) => !l.returnedAt);
          return (
            <section key={e.id} className="card stack">
              <h2>{e.team} <span className="muted small">{tx(e.status)} · {tx('from')} {day(e.startedOn)} · {e.legalStatus} · {tx(e.observation)}</span></h2>
              {write && e.status === 'Open' && <div className="row">
                <button className="btn btn-light btn-small" onClick={() => update(e)}>{tx('Change status')}</button>
                <button className="btn btn-light btn-small" onClick={() => risk(e.id)}>{tx('Risk assessment')}</button>
                <button className="btn btn-light btn-small" onClick={() => honos(e.id)}>{tx('HoNOS')}</button>
                {away ? <button className="btn btn-light btn-small" onClick={() => back(away.id)}>{tx('Back from leave')}</button> : <button className="btn btn-light btn-small" onClick={() => leave(e.id)}>{tx('Start leave')}</button>}
                <button className="btn btn-light btn-small" onClick={() => close(e.id)}>{tx('Close episode')}</button>
              </div>}
              {e.risks.length > 0 && <Table label="Risk assessments" heads={['When', 'Self', 'Others', 'Vulnerability', 'Review by', 'By']}>
                {e.risks.map((r: any) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{tx(r.selfHarm)}</td><td>{tx(r.others)}</td><td>{tx(r.vulnerability)}</td><td>{day(r.reviewBy)}</td><td>{r.by}</td></tr>)}
              </Table>}
              {e.honos.length > 0 && <Table label="HoNOS scores" heads={['When', 'Stage', 'Total']}>
                {e.honos.map((h: any) => <tr key={h.id}><td>{nzDateTime(h.at)}</td><td>{tx(h.stage)}</td><td>{h.total}</td></tr>)}
              </Table>}
              {e.leave.length > 0 && <Table label="Leave" heads={['From', 'Back by', 'Returned', 'Conditions']}>
                {e.leave.map((l: any) => <tr key={l.id}><td>{nzDateTime(l.from)}</td><td>{nzDateTime(l.until)}</td><td>{l.returnedAt ? nzDateTime(l.returnedAt) : '–'}</td><td>{l.conditions}</td></tr>)}
              </Table>}
            </section>
          );
        })}
      </>}
    </section>
  );
}
