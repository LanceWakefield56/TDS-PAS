import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, errText, PatientSummary, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type Store = { id: string; code: string; name: string; isCentral: boolean; isActive: boolean };
type Item = { id: string; code: string; name: string; unit: string; gtin: string | null; unitCost: number; isActive: boolean };
type Level = { level: number; name: string };
type Meta = {
  settings: { porterTargetMinutes: number; cleaningTargetMinutes: number; handoverTargetMinutes: number };
  porterTasks: string[]; cleaningTasks: string[]; diets: string[]; needs: string[]; foodLevels: Level[]; drinkLevels: Level[]; stores: Store[]; bedLink: boolean;
};
type Brief = { id: string; mrn: string; name: string; nhi: string | null; isTest: boolean };
type Job = { id: string; number: string; kind: string; patient: Brief | null; bedId: string | null; from: string; to: string | null; task: string; detail: string | null; priority: string; status: string; requestedAt: string; requestedBy: string; assignedTo: string | null; startedAt: string | null; doneAt: string | null; cancelReason: string | null; waitMinutes: number; overTarget: boolean };
type JobStats = { kind: string; done: number; open: number; medianResponseMinutes: number | null; medianTotalMinutes: number | null; targetMinutes: number; withinTargetPercent: number };
type Par = { itemId: string; code: string; name: string; unit: string; gtin: string | null; par: number; onHand: number; short: number; countedAt: string | null; countedBy: string | null };
type ReqLine = { id: string; itemId: string; code: string; name: string; unit: string; quantity: number; supplied: number | null; cost: number };
type Requisition = { id: string; number: string; storeId: string; store: string; status: string; topUp: boolean; requestedAt: string; requestedBy: string; pickedAt: string | null; deliveredAt: string | null; note: string | null; cost: number; lines: ReqLine[] };
type Diet = { id: string; patient: Brief | null; diet: string; food: string; drink: string; allergies: string | null; notes: string | null; ward: string; bed: string | null; orderedAt: string; orderedBy: string };
type Transport = { id: string; number: string; patient: Brief | null; from: string; to: string; mode: string; needs: string | null; pickupAt: string; status: string; provider: string | null; providerReference: string | null; notes: string | null };
type Handover = { id: string; patient: Brief | null; patientName: string | null; service: string; incident: string | null; arrivedAt: string; handedOverAt: string | null; minutes: number | null; overTarget: boolean; summary: string; receivedBy: string | null };

const NONE = '00000000-0000-0000-0000-000000000000';
const when = (iso: string | null) => (iso ? new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', timeZone: orgZone() }) : '–');
const localNow = () => { const d = new Date(); d.setMinutes(d.getMinutes() - d.getTimezoneOffset()); return d.toISOString().slice(0, 16); };
const money = (n: number) => n.toLocaleString(uiLocale(), { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const Who = ({ p }: { p: Brief | null }) => (p ? <><Link to={`/patients/${p.id}`}>{p.name}</Link> <span className="small muted">{p.mrn}</span>{p.isTest && <span className="badge test">{tx('test')}</span>}</> : <>–</>);
const modeLabel: Record<string, string> = { Ambulance: 'Ambulance', PatientTransport: 'Patient transport', Taxi: 'Taxi', Air: 'Air ambulance', Wheelchair: 'Wheelchair van' };

/** Supply and support services (0.65.0, ADR 0082). */
export default function Services() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['jobs', 'Porters and cleaning'], ['supplies', 'Ward supplies'], ['meals', 'Meals and diets'], ['transport', 'Patient transport'], ['handover', 'Ambulance handover']];
  if (can(Perm.SvcManage)) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? 'jobs';
  const current = tabs.some(([k]) => k === tab) ? tab : 'jobs';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/services/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Support services')}</h1><p className="muted">{tx('Porters, cleaning, ward supplies, meals, patient transport and ambulance handover.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'jobs' && <Jobs meta={meta} />}
      {meta && current === 'supplies' && <Supplies meta={meta} />}
      {meta && current === 'meals' && <Meals meta={meta} />}
      {meta && current === 'transport' && <Transports meta={meta} />}
      {meta && current === 'handover' && <Handovers meta={meta} />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

function Reason({ title, label, onClose, onSave }: { title: string; label: string; onClose: () => void; onSave: (text: string) => Promise<void> }) {
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  return (
    <Modal title={title} onClose={onClose}>
      <label>{label}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={async () => { setError(null); try { await onSave(text); } catch (e) { setError(errText(e)); } }}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ porters and cleaning
function Jobs({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canWork = can(Perm.SvcWork) || can(Perm.SvcManage);
  const canAsk = canWork || can(Perm.SvcRequest);
  const [kind, setKind] = useState('');
  const [open, setOpen] = useState(true);
  const [rows, setRows] = useState<Job[] | null>(null);
  const [stats, setStats] = useState<JobStats[]>([]);
  const [adding, setAdding] = useState(false);
  const [acting, setActing] = useState<{ j: Job; what: 'assign' | 'cancel' } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<Job[]>(`/api/services/jobs?open=${open}${kind ? `&kind=${kind}` : ''}`).then(setRows).catch((e) => setError(errText(e)));
    api<JobStats[]>('/api/services/jobs/stats?days=7').then(setStats).catch(() => setStats([]));
  }, [kind, open]);
  useEffect(load, [load]);
  const act = async (j: Job, what: string) => { setError(null); try { await api(`/api/services/jobs/${j.id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Porter and cleaning jobs')}</h2>
        <div className="row">
          <label>{tx('Kind')}<select aria-label={tx('Kind')} value={kind} onChange={(e) => setKind(e.target.value)}><option value="">{tx('All')}</option><option value="Porter">{tx('Porter')}</option><option value="Cleaning">{tx('Cleaning')}</option></select></label>
          <label>{tx('Show')}<select aria-label={tx('Show')} value={open ? 'open' : 'recent'} onChange={(e) => setOpen(e.target.value === 'open')}><option value="open">{tx('Open jobs')}</option><option value="recent">{tx('Last 2 days')}</option></select></label>
          {canAsk && <button className="btn" onClick={() => setAdding(true)}>{tx('Ask for a porter or cleaner')}</button>}
        </div>
      </div>
      {meta.bedLink && <p className="small muted">{tx('Beds left for cleaning on the bed board appear here; finishing the job frees the bed.')}</p>}
      {stats.length > 0 && <p className="small muted">{stats.map((s) => `${tx(s.kind)}: ${s.done} ${tx('done in 7 days')}, ${tx('median start')} ${s.medianResponseMinutes ?? '–'} ${tx('min')} (${tx('target')} ${s.targetMinutes}), ${s.withinTargetPercent}% ${tx('on time')}`).join(' · ')}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No jobs.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Jobs')}>
          <table className="results">
            <thead><tr><th>{tx('Number')}</th><th>{tx('Job')}</th><th>{tx('Where')}</th><th>{tx('Patient')}</th><th>{tx('Asked')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((j) => <tr key={j.id}>
              <td>{j.number}</td>
              <td>{tx(j.task)}{j.priority !== 'Routine' && <span className="badge warn">{tx(j.priority)}</span>}{j.detail && <div className="small muted">{j.detail}</div>}</td>
              <td>{j.from}{j.to ? ` → ${j.to}` : ''}</td><td><Who p={j.patient} /></td>
              <td>{when(j.requestedAt)} <span className="small muted">{j.requestedBy}</span></td>
              <td>{tx(j.status)}{j.assignedTo ? <span className="small muted"> {j.assignedTo}</span> : null}{!j.doneAt && j.status !== 'Cancelled' && <span className={j.overTarget ? 'badge warn' : 'small muted'}> {j.waitMinutes} {tx('min')}</span>}{j.cancelReason && <span className="small muted"> {j.cancelReason}</span>}</td>
              <td className="actions">{j.status !== 'Done' && j.status !== 'Cancelled' && <>
                {canWork && <button className="btn btn-link" onClick={() => setActing({ j, what: 'assign' })}>{tx('Give to')}</button>}
                {canWork && j.status !== 'Started' && <button className="btn btn-link" onClick={() => act(j, 'start')}>{tx('Start job')}</button>}
                {canWork && <button className="btn btn-link" onClick={() => act(j, 'done')}>{tx('Finish job')}</button>}
                {canAsk && <button className="btn btn-link" onClick={() => setActing({ j, what: 'cancel' })}>{tx('Cancel job')}</button>}
              </>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {adding && <JobForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {acting && <Reason title={acting.what === 'assign' ? `${tx('Give')} ${acting.j.number} ${tx('to')}` : `${tx('Cancel')} ${acting.j.number}`} label={acting.what === 'assign' ? tx('Who is doing it') : tx('Why')}
        onClose={() => setActing(null)} onSave={async (text) => { await api(`/api/services/jobs/${acting.j.id}/${acting.what}`, { body: acting.what === 'assign' ? { to: text } : { reason: text } }); setActing(null); load(); }} />}
    </section>
  );
}

function JobForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ kind: 'Porter', from: '', to: '', task: '', detail: '', priority: 'Routine' });
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [error, setError] = useState<string | null>(null);
  const tasks = f.kind === 'Cleaning' ? meta.cleaningTasks : meta.porterTasks;
  const save = async () => {
    setError(null);
    try { await api('/api/services/jobs', { body: { ...f, patientId: patient?.id ?? null, to: f.to || null } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Ask for a porter or cleaner')} onClose={onClose}>
      <div className="row">
        <label>{tx('Kind')}<select aria-label={tx('Kind of job')} value={f.kind} onChange={(e) => setF({ ...f, kind: e.target.value, task: '' })}><option value="Porter">{tx('Porter')}</option><option value="Cleaning">{tx('Cleaning')}</option></select></label>
        <label>{tx('Job')}<select aria-label={tx('Job')} value={f.task} onChange={(e) => setF({ ...f, task: e.target.value })}><option value="">{tx('Choose…')}</option>{tasks.map((t) => <option key={t} value={t}>{tx(t)}</option>)}</select></label>
        <label>{tx('Priority')}<select aria-label={tx('Priority')} value={f.priority} onChange={(e) => setF({ ...f, priority: e.target.value })}>{['Routine', 'Urgent', 'Emergency'].map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
      </div>
      <div className="row">
        <label>{f.kind === 'Cleaning' ? tx('Where') : tx('From')}<input value={f.from} onChange={(e) => setF({ ...f, from: e.target.value })} maxLength={100} /></label>
        {f.kind === 'Porter' && <label>{tx('To')}<input value={f.to} onChange={(e) => setF({ ...f, to: e.target.value })} maxLength={100} /></label>}
      </div>
      {f.kind === 'Porter' && <PatientPicker value={patient} onChange={setPatient} />}
      <label>{tx('Detail')}<input value={f.detail} onChange={(e) => setF({ ...f, detail: e.target.value })} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Send request')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ supplies
function Supplies({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canWork = can(Perm.SvcWork) || can(Perm.SvcManage);
  const canAsk = canWork || can(Perm.SvcRequest);
  const wards = meta.stores.filter((s) => !s.isCentral && s.isActive);
  const [storeId, setStoreId] = useState(wards[0]?.id ?? '');
  const [pars, setPars] = useState<Par[] | null>(null);
  const [reqs, setReqs] = useState<Requisition[] | null>(null);
  const [counting, setCounting] = useState(false);
  const [cancelling, setCancelling] = useState<Requisition | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const load = useCallback(() => {
    if (storeId) api<Par[]>(`/api/services/stores/${storeId}/pars`).then(setPars).catch((e) => setError(errText(e)));
    api<Requisition[]>('/api/services/requisitions?open=true').then(setReqs).catch((e) => setError(errText(e)));
  }, [storeId]);
  useEffect(load, [load]);
  const act = async (r: Requisition, what: string) => { setError(null); try { await api(`/api/services/requisitions/${r.id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <section className="card stack">
        <div className="row-between"><h2>{tx('Ward supply cupboard')}</h2>
          <div className="row">
            <label>{tx('Store')}<select aria-label={tx('Store')} value={storeId} onChange={(e) => setStoreId(e.target.value)}>{wards.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
            {canAsk && storeId && <button className="btn" onClick={() => setCounting(true)}>{tx('Count and top up')}</button>}
          </div>
        </div>
        {wards.length === 0 && <p className="muted">{tx('No ward stores yet.')}</p>}
        {note && <p className="small">{note}</p>}
        {pars && pars.length > 0 && (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Par levels')}>
            <table className="results">
              <thead><tr><th>{tx('Item')}</th><th>{tx('Par')}</th><th>{tx('On hand')}</th><th>{tx('Short')}</th><th>{tx('Counted')}</th></tr></thead>
              <tbody>{pars.map((p) => <tr key={p.itemId}><td>{p.name} <span className="small muted">{p.code} · {p.unit}</span></td><td>{p.par}</td><td>{p.onHand}</td><td>{p.short > 0 ? <span className="badge warn">{p.short}</span> : '0'}</td><td>{when(p.countedAt)} <span className="small muted">{p.countedBy}</span></td></tr>)}</tbody>
            </table>
          </div>)}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Open requisitions')}</h2>{canWork && <ExportButton label={tx('Pick list')} path="/api/services/requisitions/picklist" body={{}} />}</div>
        {error && <div className="error" role="alert">{error}</div>}
        {reqs && (reqs.length === 0 ? <p className="muted">{tx('No open requisitions.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Requisitions')}>
            <table className="results">
              <thead><tr><th>{tx('Number')}</th><th>{tx('Store')}</th><th>{tx('Items')}</th><th>{tx('Cost')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{reqs.map((r) => <tr key={r.id}>
                <td>{r.number}{r.topUp && <span className="small muted"> {tx('top-up')}</span>}</td><td>{r.store}</td>
                <td>{r.lines.map((l) => `${l.name} × ${l.supplied ?? l.quantity}`).join(', ')}</td><td>{money(r.cost)}</td>
                <td>{tx(r.status)} <span className="small muted">{when(r.requestedAt)}</span></td>
                <td className="actions">
                  {canWork && r.status === 'Requested' && <button className="btn btn-link" onClick={() => act(r, 'pick')}>{tx('Picked')}</button>}
                  {canWork && r.status === 'Picked' && <button className="btn btn-link" onClick={() => act(r, 'deliver')}>{tx('Delivered')}</button>}
                  {canAsk && <button className="btn btn-link" onClick={() => setCancelling(r)}>{tx('Cancel requisition')}</button>}
                </td>
              </tr>)}</tbody>
            </table>
          </div>))}
      </section>
      {counting && pars && <CountForm storeId={storeId} pars={pars} onClose={() => setCounting(false)} onDone={(n) => { setCounting(false); setNote(n ? `${tx('Top-up requisition')} ${n} ${tx('sent to the central store.')}` : tx('Count saved; nothing below par.')); load(); }} />}
      {cancelling && <Reason title={`${tx('Cancel')} ${cancelling.number}`} label={tx('Why')} onClose={() => setCancelling(null)}
        onSave={async (text) => { await api(`/api/services/requisitions/${cancelling.id}/cancel`, { body: { reason: text } }); setCancelling(null); load(); }} />}
    </div>
  );
}

function CountForm({ storeId, pars, onClose, onDone }: { storeId: string; pars: Par[]; onClose: () => void; onDone: (number: string | null) => void }) {
  const [counts, setCounts] = useState<Record<string, string>>(Object.fromEntries(pars.map((p) => [p.itemId, String(p.onHand)])));
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      const r = await api<{ requisition: string | null }>(`/api/services/stores/${storeId}/count`, { body: { topUp: true, lines: pars.map((p) => ({ itemId: p.itemId, onHand: Number(counts[p.itemId] || 0) })) } });
      onDone(r.requisition);
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Count and top up')} onClose={onClose}>
      <p className="small muted">{tx('Count what is on the shelf. Anything below par is ordered from the central store.')}</p>
      {pars.map((p) => <label key={p.itemId}>{p.name} <span className="small muted">({tx('par')} {p.par})</span><input type="number" min={0} value={counts[p.itemId] ?? ''} onChange={(e) => setCounts({ ...counts, [p.itemId]: e.target.value })} /></label>)}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save count')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ meals
function Meals({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canAsk = can(Perm.SvcRequest) || can(Perm.SvcManage);
  const [ward, setWard] = useState('');
  const [rows, setRows] = useState<Diet[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Diet[]>('/api/services/diets').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const wards = [...new Set((rows ?? []).map((r) => r.ward))].sort();
  const shown = (rows ?? []).filter((r) => !ward || r.ward === ward);
  const end = async (d: Diet) => { setError(null); try { await api(`/api/services/diets/${d.id}/end`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Meal list')}</h2>
        <div className="row">
          <label>{tx('Ward')}<select aria-label={tx('Ward')} value={ward} onChange={(e) => setWard(e.target.value)}><option value="">{tx('All wards')}</option>{wards.map((w) => <option key={w} value={w}>{w}</option>)}</select></label>
          {canAsk && <button className="btn" onClick={() => setAdding(true)}>{tx('Order a diet')}</button>}
          <ExportButton label={tx('Kitchen meal list')} path="/api/services/diets/meallist" body={{ ward: ward || null }} />
        </div>
      </div>
      <p className="small muted">{tx('Texture and drink levels use IDDSI. Allergies here are for the kitchen; the patient alerts stay the clinical record.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (shown.length === 0 ? <p className="muted">{tx('No diet orders.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Diet orders')}>
          <table className="results">
            <thead><tr><th>{tx('Ward')}</th><th>{tx('Bed')}</th><th>{tx('Patient')}</th><th>{tx('Diet')}</th><th>{tx('Food')}</th><th>{tx('Drinks')}</th><th>{tx('Allergies')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{shown.map((d) => <tr key={d.id}>
              <td>{d.ward}</td><td>{d.bed ?? '–'}</td><td><Who p={d.patient} /></td><td>{tx(d.diet)}{d.notes && <div className="small muted">{d.notes}</div>}</td><td>{tx(d.food)}</td><td>{tx(d.drink)}</td>
              <td>{d.allergies ? <span className="badge warn">{d.allergies}</span> : '–'}</td>
              <td className="actions">{canAsk && <button className="btn btn-link" onClick={() => end(d)}>{tx('End diet order')}</button>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {adding && <DietForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </section>
  );
}

function DietForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ diet: '', food: '', drink: '', allergies: '', notes: '', ward: '', bed: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/services/diets', { body: { patientId: patient?.id ?? NONE, diet: f.diet, foodLevel: f.food ? Number(f.food) : null, drinkLevel: f.drink ? Number(f.drink) : null, allergies: f.allergies, notes: f.notes, ward: f.ward, bed: f.bed } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Order a diet')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <div className="row">
        <label>{tx('Ward')}<input value={f.ward} onChange={(e) => setF({ ...f, ward: e.target.value })} maxLength={100} /></label>
        <label>{tx('Bed')}<input value={f.bed} onChange={(e) => setF({ ...f, bed: e.target.value })} maxLength={20} /></label>
      </div>
      <div className="row">
        <label>{tx('Diet')}<select aria-label={tx('Diet')} value={f.diet} onChange={(e) => setF({ ...f, diet: e.target.value })}><option value="">{tx('Choose…')}</option>{meta.diets.map((d) => <option key={d} value={d}>{tx(d)}</option>)}</select></label>
        <label>{tx('Food texture')}<select aria-label={tx('Food texture')} value={f.food} onChange={(e) => setF({ ...f, food: e.target.value })}><option value="">{tx('Regular')}</option>{meta.foodLevels.map((l) => <option key={l.level} value={l.level}>{tx(l.name)}</option>)}</select></label>
        <label>{tx('Drinks')}<select aria-label={tx('Drinks')} value={f.drink} onChange={(e) => setF({ ...f, drink: e.target.value })}><option value="">{tx('Thin')}</option>{meta.drinkLevels.map((l) => <option key={l.level} value={l.level}>{tx(l.name)}</option>)}</select></label>
      </div>
      <label>{tx('Food allergies')}<input value={f.allergies} onChange={(e) => setF({ ...f, allergies: e.target.value })} maxLength={300} /></label>
      <label>{tx('Notes for the kitchen')}<input value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save diet order')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ transport
function Transports({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canAsk = can(Perm.SvcRequest) || can(Perm.SvcManage);
  const canMove = canAsk || can(Perm.SvcWork);
  const [rows, setRows] = useState<Transport[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [acting, setActing] = useState<{ t: Transport; what: 'book' | 'cancel' } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Transport[]>('/api/services/transport?open=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const act = async (t: Transport, what: string) => { setError(null); try { await api(`/api/services/transport/${t.id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Patient transport')}</h2>{canAsk && <button className="btn" onClick={() => setAdding(true)}>{tx('Book transport')}</button>}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No transport waiting.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Transport bookings')}>
          <table className="results">
            <thead><tr><th>{tx('Number')}</th><th>{tx('Patient')}</th><th>{tx('Journey')}</th><th>{tx('Pick-up')}</th><th>{tx('How')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((t) => <tr key={t.id}>
              <td>{t.number}</td><td><Who p={t.patient} /></td><td>{t.from} → {t.to}</td><td>{when(t.pickupAt)}</td>
              <td>{tx(modeLabel[t.mode] ?? t.mode)}{t.needs && <div className="small muted">{t.needs}</div>}</td>
              <td>{tx(t.status)}{t.provider && <span className="small muted"> {t.provider} {t.providerReference}</span>}</td>
              <td className="actions">{canMove && <>
                {t.status === 'Requested' && <button className="btn btn-link" onClick={() => setActing({ t, what: 'book' })}>{tx('Booked with')}</button>}
                {t.status === 'Booked' && <button className="btn btn-link" onClick={() => act(t, 'collected')}>{tx('Collected')}</button>}
                {t.status === 'Collected' && <button className="btn btn-link" onClick={() => act(t, 'arrived')}>{tx('Arrived')}</button>}
                <button className="btn btn-link" onClick={() => setActing({ t, what: 'cancel' })}>{tx('Cancel transport')}</button>
              </>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {adding && <TransportForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {acting?.what === 'cancel' && <Reason title={`${tx('Cancel')} ${acting.t.number}`} label={tx('Why')} onClose={() => setActing(null)}
        onSave={async (text) => { await api(`/api/services/transport/${acting.t.id}/cancel`, { body: { reason: text } }); setActing(null); load(); }} />}
      {acting?.what === 'book' && <BookForm t={acting.t} onClose={() => setActing(null)} onDone={() => { setActing(null); load(); }} />}
    </section>
  );
}

function BookForm({ t, onClose, onDone }: { t: Transport; onClose: () => void; onDone: () => void }) {
  const [provider, setProvider] = useState('');
  const [reference, setReference] = useState('');
  const [error, setError] = useState<string | null>(null);
  return (
    <Modal title={`${tx('Book')} ${t.number}`} onClose={onClose}>
      <label>{tx('Provider')}<input value={provider} onChange={(e) => setProvider(e.target.value)} maxLength={100} /></label>
      <label>{tx('Their reference')}<input value={reference} onChange={(e) => setReference(e.target.value)} maxLength={60} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={async () => { setError(null); try { await api(`/api/services/transport/${t.id}/book`, { body: { provider, reference } }); onDone(); } catch (e) { setError(errText(e)); } }}>{tx('Save booking')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function TransportForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ from: '', to: '', mode: 'PatientTransport', pickupAt: localNow(), notes: '' });
  const [needs, setNeeds] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/services/transport', { body: { patientId: patient?.id ?? NONE, from: f.from, to: f.to, mode: f.mode, needs: needs.join(','), pickupAt: new Date(f.pickupAt).toISOString(), notes: f.notes } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Book transport')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <div className="row">
        <label>{tx('From')}<input value={f.from} onChange={(e) => setF({ ...f, from: e.target.value })} maxLength={150} /></label>
        <label>{tx('To')}<input value={f.to} onChange={(e) => setF({ ...f, to: e.target.value })} maxLength={150} /></label>
      </div>
      <div className="row">
        <label>{tx('How')}<select aria-label={tx('How')} value={f.mode} onChange={(e) => setF({ ...f, mode: e.target.value })}>{Object.entries(modeLabel).map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
        <label>{tx('Pick-up')}<input type="datetime-local" value={f.pickupAt} onChange={(e) => setF({ ...f, pickupAt: e.target.value })} /></label>
      </div>
      <fieldset><legend>{tx('Needs')}</legend><div className="row">{meta.needs.map((n) => <label key={n} className="check"><input type="checkbox" checked={needs.includes(n)} onChange={(e) => setNeeds(e.target.checked ? [...needs, n] : needs.filter((x) => x !== n))} />{tx(n)}</label>)}</div></fieldset>
      <label>{tx('Notes')}<textarea value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} rows={2} maxLength={500} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Send booking request')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ ambulance handover
function Handovers({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canAsk = can(Perm.SvcRequest) || can(Perm.SvcManage);
  const [open, setOpen] = useState(true);
  const [rows, setRows] = useState<Handover[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Handover[]>(`/api/services/handovers?open=${open}`).then(setRows).catch((e) => setError(errText(e))); }, [open]);
  useEffect(load, [load]);
  const done = async (h: Handover) => { setError(null); try { await api(`/api/services/handovers/${h.id}/done`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Ambulance handover')}</h2>
        <div className="row">
          <label>{tx('Show')}<select aria-label={tx('Show')} value={open ? 'open' : 'recent'} onChange={(e) => setOpen(e.target.value === 'open')}><option value="open">{tx('Waiting')}</option><option value="recent">{tx('Last 2 days')}</option></select></label>
          {canAsk && <button className="btn" onClick={() => setAdding(true)}>{tx('Record ambulance arrival')}</button>}
        </div>
      </div>
      <p className="small muted">{tx('Target from arrival to handover')}: {meta.settings.handoverTargetMinutes} {tx('min')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No ambulances waiting.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Ambulance arrivals')}>
          <table className="results">
            <thead><tr><th>{tx('Arrived')}</th><th>{tx('Patient')}</th><th>{tx('Service')}</th><th>{tx('Handover (ISBAR)')}</th><th>{tx('Time')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((h) => <tr key={h.id}>
              <td>{when(h.arrivedAt)}</td><td>{h.patient ? <Who p={h.patient} /> : h.patientName}</td><td>{h.service} <span className="small muted">{h.incident}</span></td>
              <td className="small">{h.summary}</td>
              <td>{h.handedOverAt ? `${h.minutes} ${tx('min')}` : tx('waiting')}{h.overTarget && <span className="badge warn">{tx('over target')}</span>}</td>
              <td className="actions">{canAsk && !h.handedOverAt && <button className="btn btn-link" onClick={() => done(h)}>{tx('Handed over')}</button>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {adding && <HandoverForm onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </section>
  );
}

function HandoverForm({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ patientName: '', service: '', incident: '', arrivedAt: localNow(), summary: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/services/handovers', { body: { ...f, patientId: patient?.id ?? null, arrivedAt: new Date(f.arrivedAt).toISOString() } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record ambulance arrival')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      {!patient && <label>{tx('Name given by the crew')}<input value={f.patientName} onChange={(e) => setF({ ...f, patientName: e.target.value })} maxLength={150} /></label>}
      <div className="row">
        <label>{tx('Ambulance service')}<input value={f.service} onChange={(e) => setF({ ...f, service: e.target.value })} maxLength={100} /></label>
        <label>{tx('Incident number')}<input value={f.incident} onChange={(e) => setF({ ...f, incident: e.target.value })} maxLength={40} /></label>
        <label>{tx('Arrived')}<input type="datetime-local" value={f.arrivedAt} onChange={(e) => setF({ ...f, arrivedAt: e.target.value })} /></label>
      </div>
      <label>{tx('Crew handover (ISBAR)')}<textarea value={f.summary} onChange={(e) => setF({ ...f, summary: e.target.value })} rows={5} maxLength={2000} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save arrival')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ set-up
function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [targets, setTargets] = useState(meta.settings);
  const [items, setItems] = useState<Item[]>([]);
  const [store, setStore] = useState({ code: '', name: '', isCentral: false });
  const [par, setPar] = useState({ storeId: '', itemId: '', par: '' });
  const [csv, setCsv] = useState('');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadItems = useCallback(() => { api<Item[]>('/api/services/items').then(setItems).catch((e) => setError(errText(e))); }, []);
  useEffect(loadItems, [loadItems]);
  const run = async (f: () => Promise<unknown>, done: string) => { setError(null); setMsg(null); try { await f(); setMsg(done); onSaved(); loadItems(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="small">{msg}</p>}
      <section className="card stack">
        <h2>{tx('Response targets (minutes)')}</h2>
        <div className="row">
          <label>{tx('Porter')}<input type="number" min={5} max={480} value={targets.porterTargetMinutes} onChange={(e) => setTargets({ ...targets, porterTargetMinutes: Number(e.target.value) })} /></label>
          <label>{tx('Cleaning')}<input type="number" min={5} max={480} value={targets.cleaningTargetMinutes} onChange={(e) => setTargets({ ...targets, cleaningTargetMinutes: Number(e.target.value) })} /></label>
          <label>{tx('Ambulance handover')}<input type="number" min={5} max={480} value={targets.handoverTargetMinutes} onChange={(e) => setTargets({ ...targets, handoverTargetMinutes: Number(e.target.value) })} /></label>
        </div>
        <div className="row"><button className="btn" onClick={() => run(() => api('/api/services/settings', { method: 'PUT', body: targets }), tx('Targets saved.'))}>{tx('Save targets')}</button></div>
      </section>
      <section className="card stack">
        <h2>{tx('Stores')}</h2>
        <ul>{meta.stores.map((s) => <li key={s.id}>{s.name} <span className="small muted">{s.code}{s.isCentral ? ` · ${tx('central store')}` : ''}</span></li>)}</ul>
        <div className="row">
          <label>{tx('Code')}<input value={store.code} onChange={(e) => setStore({ ...store, code: e.target.value })} maxLength={20} /></label>
          <label>{tx('Name')}<input value={store.name} onChange={(e) => setStore({ ...store, name: e.target.value })} maxLength={100} /></label>
          <label className="check"><input type="checkbox" checked={store.isCentral} onChange={(e) => setStore({ ...store, isCentral: e.target.checked })} />{tx('Central store')}</label>
          <button className="btn" onClick={() => run(() => api('/api/services/stores', { method: 'PUT', body: { ...store, id: null, isActive: true } }), tx('Store added.'))}>{tx('Add store')}</button>
        </div>
      </section>
      <section className="card stack">
        <h2>{tx('Items and par levels')}</h2>
        <p className="small muted">{items.length} {tx('item(s).')} {tx('Load items from CSV')}: <code>code,name,unit,gtin,unit_cost</code></p>
        <label>{tx('Items CSV')}<textarea value={csv} onChange={(e) => setCsv(e.target.value)} rows={3} /></label>
        <div className="row"><button className="btn btn-light" onClick={() => run(async () => { const r = await api<{ added: number; updated: number; errors: string[] }>('/api/services/items/import', { body: { text: csv } }); if (r.errors.length) throw new Error(r.errors.join(' ')); }, tx('Items loaded.'))}>{tx('Load items')}</button></div>
        <div className="row">
          <label>{tx('Store')}<select aria-label={tx('Store for par')} value={par.storeId} onChange={(e) => setPar({ ...par, storeId: e.target.value })}><option value="">{tx('Choose…')}</option>{meta.stores.filter((s) => !s.isCentral).map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          <label>{tx('Item')}<select aria-label={tx('Item for par')} value={par.itemId} onChange={(e) => setPar({ ...par, itemId: e.target.value })}><option value="">{tx('Choose…')}</option>{items.map((i) => <option key={i.id} value={i.id}>{i.name}</option>)}</select></label>
          <label>{tx('Par')}<input type="number" min={0} value={par.par} onChange={(e) => setPar({ ...par, par: e.target.value })} /></label>
          <button className="btn" onClick={() => run(() => api('/api/services/pars', { method: 'PUT', body: { storeId: par.storeId || NONE, itemId: par.itemId || NONE, par: Number(par.par || 0) } }), tx('Par level saved.'))}>{tx('Save par level')}</button>
        </div>
      </section>
    </div>
  );
}
