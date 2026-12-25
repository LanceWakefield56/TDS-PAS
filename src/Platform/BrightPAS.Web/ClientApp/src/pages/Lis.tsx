import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type TestMeta = { id: string; code: string; name: string; department: string; specimen: string; container: string | null; isText: boolean; unit: string | null; decimals: number; range: string | null };
type Meta = { tests: TestMeta[]; departments: string[]; specimens: string[]; qcLevels: string[]; priorities: string[]; sources: string[]; requireQc: boolean; panels?: { id: string; code: string; name: string; testCodes: string }[] };
type Result = { testId: string; code: string; name: string; department: string; isText: boolean; unit: string | null; range: string | null; value: number | null; display: string | null; flag: string | null; delta?: string | null; enteredAt: string | null; enteredBy: string | null; source: string | null };
type Order = { id: string; number: string; patientId: string; patient: string; nhi: string | null; age: number | null; sex: string; priority: string; source: string; clinicalNotes: string | null; requester: string | null; status: string; requestedAt: string; requestedBy: string; collectedAt: string | null; collectedBy: string | null; receivedAt: string | null; rejectReason: string | null; authorisedAt: string | null; authorisedBy: string | null; comment: string | null; critical: boolean; criticalToldTo: string | null; criticalToldAt: string | null; amendments: string | null; specimens: string; tests: string; resultsIn: number; resultsTotal: number; hasCritical: boolean; hasAbnormal: boolean; dueInMinutes: number | null; overdue: boolean; filed: boolean; results: Result[] };
type Qc = { id: string; testId: string; test: string; level: string; target: number; sd: number; value: number; z: number; outcome: string; note: string | null; at: string; by: string };
type Stats = { ordered: number; received: number; authorised: number; rejected: number; cancelled: number; critical: number; medianTurnaroundMinutes: number | null; late: number; qcRuns: number; qcFails: number; byDepartment: { key: string; value: number }[]; rejectReasons: { key: string; value: number }[] };
type Test = { id: string; code: string; name: string; department: string; specimen: string; container: string | null; isText: boolean; unit: string | null; decimals: number; refLow: number | null; refHigh: number | null; criticalLow: number | null; criticalHigh: number | null; turnaroundHours: number; isActive: boolean };

const statusLabel: Record<string, string> = { Requested: 'To collect', Collected: 'To receive', Received: 'In the lab', Resulted: 'To authorise', Authorised: 'Authorised', Rejected: 'Specimen rejected', Cancelled: 'Cancelled' };
const priorityLabel: Record<string, string> = { Routine: 'Routine', Urgent: 'Urgent', Stat: 'Immediate' };
const sourceLabel: Record<string, string> = { Inpatient: 'Inpatient', Outpatient: 'Outpatient', Emergency: 'Emergency department', Theatre: 'Theatre', External: 'Outside referrer' };
const flagLabel: Record<string, string> = { L: 'Low', H: 'High', LL: 'Critical low', HH: 'Critical high' };
const when = (iso: string) => new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', hour12: false, timeZone: orgZone() });
const views: [string, string][] = [['open', 'All open'], ['collect', 'To collect'], ['receive', 'To receive'], ['bench', 'Bench'], ['authorise', 'To authorise'], ['recent', 'Authorised today']];
const num = (v: string) => (v.trim() === '' ? null : Number(v));

function Flag({ f }: { f: string | null }) {
  if (!f || f === 'N') return null;
  return <span className="badge warn">{tx(flagLabel[f] ?? f)}</span>;
}

/** Laboratory (LIS) (0.59.0, ADR 0076): orders, collection, receipt, results, authorisation, quality control, figures, tests and settings. */
export default function Lis() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['orders', 'Orders']];
  if (can(Perm.LisTest) || can(Perm.LisAuthorise) || can(Perm.LisManage)) tabs.push(['qc', 'Quality control']);
  tabs.push(['figures', 'Figures']);
  if (can(Perm.LisManage)) tabs.push(['setup', 'Tests'], ['settings', 'Settings']);
  const tab = params.get('tab') ?? 'orders';
  const current = tabs.some(([k]) => k === tab) ? tab : 'orders';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/lis/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Laboratory')}</h1><p className="muted">{tx('Test orders, specimens, results, quality control and authorisation.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'orders' && <Orders meta={meta} />}
      {meta && current === 'qc' && <QualityControl meta={meta} />}
      {current === 'figures' && <Figures />}
      {current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
      {current === 'settings' && <Settings onSaved={loadMeta} />}
    </div>
  );
}

type Act = { kind: 'results' | 'authorise' | 'view' | 'amend' | 'reject' | 'cancel'; order: Order };

function Orders({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canOrder = can(Perm.LisRequest);
  const canCollect = can(Perm.LisCollect);
  const canTest = can(Perm.LisTest);
  const canAuth = can(Perm.LisAuthorise);
  const [view, setView] = useState('open');
  const [rows, setRows] = useState<Order[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [ordering, setOrdering] = useState(false);
  const [importing, setImporting] = useState(false);
  const [act, setAct] = useState<Act | null>(null);
  const load = useCallback(() => { setError(null); api<Order[]>(`/api/lis/orders?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  useEffect(load, [load]);
  const step = async (o: Order, what: 'collect' | 'receive') => {
    setError(null);
    try { await api(`/api/lis/orders/${o.id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row-between">
        <div className="row">{views.map(([k, t]) => <button key={k} className={`btn btn-small ${view === k ? '' : 'btn-light'}`} aria-pressed={view === k} onClick={() => setView(k)}>{tx(t)}</button>)}</div>
        <div className="row">
          {canTest && <button className="btn btn-light" onClick={() => setImporting(true)}>{tx('Import analyser file')}</button>}
          {canOrder && meta.tests.length > 0 && <button className="btn" onClick={() => setOrdering(true)}>{tx('Order tests')}</button>}
        </div>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No orders here.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Laboratory orders')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Tests')}</th><th>{tx('Priority')}</th><th>{tx('Status')}</th><th>{tx('Results')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((o) => (
              <tr key={o.id} className={o.overdue || o.hasCritical ? 'row-warn' : ''}>
                <td><strong>{o.patient}</strong><div className="small muted">{o.number} · {o.nhi ?? tx('no NHI')}{o.age !== null ? ` · ${o.age}` : ''}</div></td>
                <td>{o.tests}<div className="small muted">{o.specimens}</div>{o.clinicalNotes && <div className="small muted">{o.clinicalNotes}</div>}</td>
                <td>{o.priority !== 'Routine' ? <span className="badge warn">{tx(priorityLabel[o.priority] ?? o.priority)}</span> : tx('Routine')}<div className="small muted">{tx(sourceLabel[o.source] ?? o.source)}</div></td>
                <td>{tx(statusLabel[o.status] ?? o.status)}{o.rejectReason && <div className="small muted">{o.rejectReason}</div>}{o.dueInMinutes !== null && <div className="small">{o.overdue ? tx('Overdue') : `${tx('Due in')} ${Math.max(0, Math.round(o.dueInMinutes / 60))} ${tx('h')}`}</div>}</td>
                <td>{o.resultsIn}/{o.resultsTotal}{o.hasCritical ? <div><span className="badge warn">{tx('Critical')}</span></div> : o.hasAbnormal ? <div><span className="badge">{tx('Abnormal')}</span></div> : null}</td>
                <td className="actions">
                  {canCollect && o.status === 'Requested' && <button className="btn btn-link" onClick={() => step(o, 'collect')}>{tx('Collected')}</button>}
                  {canTest && o.status === 'Collected' && <button className="btn btn-link" onClick={() => step(o, 'receive')}>{tx('Receive')}</button>}
                  {canTest && (o.status === 'Collected' || (o.status === 'Received' && o.resultsIn === 0)) && <button className="btn btn-link" onClick={() => setAct({ kind: 'reject', order: o })}>{tx('Reject specimen')}</button>}
                  {(canTest || canAuth) && (o.status === 'Received' || o.status === 'Resulted') && <button className="btn btn-link" onClick={() => setAct({ kind: 'results', order: o })}>{tx('Enter results')}</button>}
                  {canAuth && o.status === 'Resulted' && <button className="btn btn-link" onClick={() => setAct({ kind: 'authorise', order: o })}>{tx('Authorise')}</button>}
                  {o.status === 'Authorised' && <button className="btn btn-link" onClick={() => setAct({ kind: 'view', order: o })}>{tx('View results')}</button>}
                  {canAuth && o.status === 'Authorised' && <button className="btn btn-link" onClick={() => setAct({ kind: 'amend', order: o })}>{tx('Amend')}</button>}
                  {(canOrder || canCollect || canTest) && (o.status === 'Requested' || o.status === 'Collected') && <button className="btn btn-link" onClick={() => setAct({ kind: 'cancel', order: o })}>{tx('Cancel order')}</button>}
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {ordering && <NewOrder meta={meta} onClose={() => setOrdering(false)} onDone={() => { setOrdering(false); load(); }} />}
      {importing && <ImportFile onClose={() => setImporting(false)} onDone={load} />}
      {act && <Action act={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </section>
  );
}

function NewOrder({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [chosen, setChosen] = useState<string[]>([]);
  const [panels, setPanels] = useState<string[]>([]);
  const [priority, setPriority] = useState('Routine');
  const [source, setSource] = useState('Inpatient');
  const [notes, setNotes] = useState('');
  const [requester, setRequester] = useState('');
  const [error, setError] = useState<string | null>(null);
  const toggle = (id: string) => setChosen((c) => (c.includes(id) ? c.filter((x) => x !== id) : [...c, id]));
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/lis/orders', { body: { patientId: patient.id, testIds: chosen, panelIds: panels, priority, source, clinicalNotes: notes, requester } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Order tests')} onClose={onClose} wide>
      <PatientPicker value={patient} onChange={setPatient} />
      {(meta.panels ?? []).length > 0 && <fieldset className="roles"><legend>{tx('Panels')}</legend>
        {meta.panels!.map((p) => <label key={p.id} className="check"><input type="checkbox" checked={panels.includes(p.id)} onChange={() => setPanels((x) => x.includes(p.id) ? x.filter((y) => y !== p.id) : [...x, p.id])} /> {p.name} <span className="small muted">({p.testCodes})</span></label>)}
      </fieldset>}
      <fieldset className="roles"><legend>{tx('Tests')}</legend>
        {meta.tests.map((t) => <label key={t.id} className="check"><input type="checkbox" checked={chosen.includes(t.id)} onChange={() => toggle(t.id)} /> {t.name} <span className="small muted">({t.code} · {t.specimen})</span></label>)}
      </fieldset>
      <div className="row">
        <label>{tx('Priority')}<select value={priority} onChange={(e) => setPriority(e.target.value)}>{meta.priorities.map((p) => <option key={p} value={p}>{tx(priorityLabel[p] ?? p)}</option>)}</select></label>
        <label>{tx('Comes from')}<select value={source} onChange={(e) => setSource(e.target.value)}>{meta.sources.map((s) => <option key={s} value={s}>{tx(sourceLabel[s] ?? s)}</option>)}</select></label>
      </div>
      <label>{tx('Clinical notes')}<textarea value={notes} onChange={(e) => setNotes(e.target.value)} maxLength={1000} /></label>
      <label>{tx('Requested by')}<input value={requester} onChange={(e) => setRequester(e.target.value)} maxLength={150} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Send order')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ImportFile({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [result, setResult] = useState<{ filed: number; problems: string[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const pick = async (f: File | undefined) => { if (f) setText(await f.text()); };
  const save = async () => {
    setError(null);
    try { const r = await api<{ filed: number; problems: string[] }>('/api/lis/import', { body: { text } }); setResult(r); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Import analyser file')} onClose={onClose}>
      <p className="small muted">{tx('One result per line: lab number, test code, value (e.g. LB000012,K,4.1).')}</p>
      <label>{tx('File')}<input type="file" accept=".csv,.txt" onChange={(e) => pick(e.target.files?.[0])} /></label>
      <label>{tx('Or paste the lines')}<textarea value={text} onChange={(e) => setText(e.target.value)} rows={6} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {result && <div className="stack"><p className="ok">{result.filed}{' '}{tx('result(s) filed.')}</p>{result.problems.length > 0 && <ul className="small">{result.problems.map((p) => <li key={p}>{p}</li>)}</ul>}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Import results')}</button><button className="btn btn-light" onClick={onClose}>{tx('Done')}</button></div>
    </Modal>
  );
}

function ResultsTable({ o }: { o: Order }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Results')}>
      <table className="results">
        <thead><tr><th>{tx('Test')}</th><th>{tx('Result')}</th><th>{tx('Reference range')}</th><th>{tx('Flag')}</th></tr></thead>
        <tbody>{o.results.map((r) => <tr key={r.testId}><td>{r.name}</td><td className="pre">{r.display ?? '—'} {r.unit ?? ''}</td><td>{r.range ?? ''}</td><td><Flag f={r.flag} />{r.delta && <div className="small">{tx('Change')}: {r.delta}</div>}</td></tr>)}</tbody>
      </table>
    </div>
  );
}

function Action({ act, onClose, onDone }: { act: Act; onClose: () => void; onDone: () => void }) {
  const o = act.order;
  const [values, setValues] = useState<Record<string, string>>(() => Object.fromEntries(o.results.map((r) => [r.testId, r.display ?? ''])));
  const [text, setText] = useState('');
  const [told, setTold] = useState('');
  const [amendTest, setAmendTest] = useState(o.results[0]?.testId ?? '');
  const [amendValue, setAmendValue] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const amendIsText = o.results.find((r) => r.testId === amendTest)?.isText ?? false;
  const save = async () => {
    setError(null);
    try {
      const base = `/api/lis/orders/${o.id}`;
      if (act.kind === 'results') await api(`${base}/results`, { body: { results: o.results.map((r) => ({ testId: r.testId, value: r.isText ? null : num(values[r.testId] ?? ''), text: r.isText ? values[r.testId] ?? '' : null })) } });
      if (act.kind === 'authorise') {
        const r = await api<{ filed: boolean }>(`${base}/authorise`, { body: { comment: text, criticalToldTo: told } });
        if (r.filed) { setMsg(tx('Authorised and filed to the results inbox.')); return; }
      }
      if (act.kind === 'amend') await api(`${base}/amend`, { body: { testId: amendTest, value: amendIsText ? null : num(amendValue), text: amendIsText ? amendValue : null, reason: text, criticalToldTo: told } });
      if (act.kind === 'reject') await api(`${base}/reject`, { body: { text } });
      if (act.kind === 'cancel') await api(`${base}/cancel`, { body: { text } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const titles: Record<string, string> = { results: 'Enter results', authorise: 'Authorise', view: 'Results', amend: 'Amend', reject: 'Reject specimen', cancel: 'Cancel order' };
  return (
    <Modal title={`${tx(titles[act.kind])} – ${o.patient}`} onClose={onClose} wide>
      <p><strong>{o.number}</strong> · {o.specimens}{o.clinicalNotes ? <><br /><span className="small muted">{o.clinicalNotes}</span></> : null}</p>
      {act.kind === 'results' && <div className="stack">{o.results.map((r) => (
        <label key={r.testId}>{r.name}{r.unit ? ` (${r.unit})` : ''}{r.range ? ` – ${tx('range')} ${r.range}` : ''}
          {r.isText ? <textarea value={values[r.testId] ?? ''} onChange={(e) => setValues((v) => ({ ...v, [r.testId]: e.target.value }))} maxLength={2000} />
            : <input type="number" step="any" value={values[r.testId] ?? ''} onChange={(e) => setValues((v) => ({ ...v, [r.testId]: e.target.value }))} />}
        </label>))}</div>}
      {(act.kind === 'authorise' || act.kind === 'view' || act.kind === 'amend') && <ResultsTable o={o} />}
      {act.kind === 'authorise' && <>
        {o.hasCritical && <p className="warn-text"><strong>{tx('Critical result – phone it through now and record who was told.')}</strong></p>}
        {o.hasCritical && <label>{tx('Told to (name and role)')}<input value={told} onChange={(e) => setTold(e.target.value)} maxLength={150} /></label>}
        <label>{tx('Comment (optional)')}<textarea value={text} onChange={(e) => setText(e.target.value)} maxLength={2000} /></label>
      </>}
      {act.kind === 'view' && <div className="stack small">
        {o.comment && <p className="pre">{o.comment}</p>}
        {o.critical && <p><span className="badge warn">{tx('Critical')}</span> {tx('Told to')} {o.criticalToldTo}{o.criticalToldAt ? ` – ${when(o.criticalToldAt)}` : ''}</p>}
        {o.amendments && <p className="pre"><strong>{tx('Amendments')}</strong><br />{o.amendments}</p>}
        <p className="muted">{tx('Authorised by')} {o.authorisedBy}{o.authorisedAt ? ` – ${when(o.authorisedAt)}` : ''}{o.filed ? ` · ${tx('In the results inbox')}` : ''}</p>
      </div>}
      {act.kind === 'amend' && <>
        <div className="row">
          <label>{tx('Test')}<select value={amendTest} onChange={(e) => setAmendTest(e.target.value)}>{o.results.map((r) => <option key={r.testId} value={r.testId}>{r.name}</option>)}</select></label>
          <label>{tx('New result')}{amendIsText ? <input value={amendValue} onChange={(e) => setAmendValue(e.target.value)} maxLength={2000} /> : <input type="number" step="any" value={amendValue} onChange={(e) => setAmendValue(e.target.value)} />}</label>
        </div>
        <label>{tx('Reason')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={300} /></label>
        <label>{tx('Told to, if the new result is critical')}<input value={told} onChange={(e) => setTold(e.target.value)} maxLength={150} /></label>
      </>}
      {(act.kind === 'reject' || act.kind === 'cancel') && <label>{tx('Reason')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={300} placeholder={act.kind === 'reject' ? tx('e.g. haemolysed, unlabelled, clotted') : ''} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      {msg ? <><p className="ok">{msg}</p><div className="row"><button className="btn" onClick={onDone}>{tx('Done')}</button></div></> :
        act.kind === 'view' ? null : <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button></div>}
    </Modal>
  );
}

function QualityControl({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const numeric = meta.tests.filter((t) => !t.isText);
  const [date, setDate] = useState(todayIso());
  const [rows, setRows] = useState<Qc[] | null>(null);
  const [test, setTest] = useState(numeric[0]?.id ?? '');
  const [level, setLevel] = useState(meta.qcLevels[1] ?? 'Normal');
  const [target, setTarget] = useState('');
  const [sd, setSd] = useState('');
  const [value, setValue] = useState('');
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Qc[]>(`/api/lis/qc?date=${date}`).then(setRows).catch((e) => setError(errText(e))); }, [date]);
  useEffect(load, [load]);
  const save = async () => {
    setError(null);
    try { await api('/api/lis/qc', { body: { testId: test, level, target: Number(target), sd: Number(sd), value: Number(value), note } }); setValue(''); setNote(''); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Quality control')}</h2>
      {meta.requireQc && <p className="small muted">{tx('Results can only be authorised after a passing control run for that test today.')}</p>}
      {can(Perm.LisTest) && numeric.length > 0 && <div className="stack">
        <div className="row">
          <label>{tx('Test')}<select aria-label={tx('Test')} value={test} onChange={(e) => setTest(e.target.value)}>{numeric.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></label>
          <label>{tx('Control level')}<select aria-label={tx('Control level')} value={level} onChange={(e) => setLevel(e.target.value)}>{meta.qcLevels.map((l) => <option key={l} value={l}>{tx(l)}</option>)}</select></label>
          <label>{tx('Target')}<input type="number" step="any" value={target} onChange={(e) => setTarget(e.target.value)} /></label>
          <label>{tx('SD')}<input type="number" step="any" value={sd} onChange={(e) => setSd(e.target.value)} /></label>
          <label>{tx('Control result')}<input type="number" step="any" value={value} onChange={(e) => setValue(e.target.value)} /></label>
        </div>
        <label>{tx('Note (needed if it fails)')}<input value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} /></label>
        <div className="row"><button className="btn" onClick={save}>{tx('Record control')}</button></div>
      </div>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row">
        <label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
        <button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, -1))}>{tx('Previous day')}</button>
      </div>
      {rows && (rows.length === 0 ? <p className="muted">{tx('No control runs on this day.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Control runs')}>
          <table className="results">
            <thead><tr><th>{tx('Time')}</th><th>{tx('Test')}</th><th>{tx('Level')}</th><th>{tx('Result')}</th><th>{tx('SD from target')}</th><th>{tx('Outcome')}</th></tr></thead>
            <tbody>{rows.map((q) => <tr key={q.id} className={q.outcome === 'Fail' ? 'row-warn' : ''}><td>{when(q.at)}<div className="small muted">{q.by}</div></td><td>{q.test}</td><td>{tx(q.level)}</td><td>{q.value} <span className="small muted">({tx('target')} {q.target} ± {q.sd})</span></td><td>{q.z}</td><td>{q.outcome === 'Pass' ? tx('Pass') : <span className="badge warn">{q.outcome === 'Fail' ? tx('Fail') : tx('Warning')}</span>}{q.note && <div className="small muted">{q.note}</div>}</td></tr>)}</tbody>
          </table>
        </div>
      ))}
    </section>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -29));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/lis/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.ordered}{' '}{tx('ordered')} · {stats.received}{' '}{tx('received')} · {stats.authorised}{' '}{tx('authorised')} · {stats.rejected}{' '}{tx('specimens rejected')} · {stats.cancelled}{' '}{tx('cancelled')} · {stats.critical}{' '}{tx('critical results')}</p>
        <p>{stats.medianTurnaroundMinutes !== null ? `${tx('Median turnaround from receipt to authorised')} ${stats.medianTurnaroundMinutes} ${tx('min')} · ` : ''}{stats.late}{' '}{tx('over the target')} · {stats.qcRuns}{' '}{tx('control runs')}, {stats.qcFails}{' '}{tx('failed')}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Tests by department')}>
          <table className="results">
            <thead><tr><th>{tx('Department')}</th><th>{tx('Tests')}</th></tr></thead>
            <tbody>{stats.byDepartment.map((m) => <tr key={m.key}><td>{tx(m.key)}</td><td>{m.value}</td></tr>)}</tbody>
          </table>
        </div>
        {stats.rejectReasons.length > 0 && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Rejected specimens')}>
          <table className="results">
            <thead><tr><th>{tx('Reason rejected')}</th><th>{tx('Specimens')}</th></tr></thead>
            <tbody>{stats.rejectReasons.map((m) => <tr key={m.key}><td>{m.key}</td><td>{m.value}</td></tr>)}</tbody>
          </table>
        </div>}
      </>}
    </section>
  );
}

function Setup({ meta, onSaved }: { meta: Meta | null; onSaved: () => void }) {
  const [tests, setTests] = useState<Test[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [edit, setEdit] = useState<Partial<Test> | null>(null);
  const [ranges, setRanges] = useState<Test | null>(null);
  const load = useCallback(() => { api<Test[]>('/api/lis/tests').then(setTests).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const done = () => { setEdit(null); load(); onSaved(); };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Tests')}</h2><button className="btn" onClick={() => setEdit({ department: 'Biochemistry', specimen: 'Blood', decimals: 1, turnaroundHours: 24, isText: false, isActive: true })}>{tx('Add test')}</button></div>
      {error && <div className="error" role="alert">{error}</div>}
      {tests && (tests.length === 0 ? <p className="muted">{tx('No tests yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Tests')}>
          <table className="results">
            <thead><tr><th>{tx('Test')}</th><th>{tx('Department')}</th><th>{tx('Specimen')}</th><th>{tx('Reference range')}</th><th>{tx('Critical')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{tests.map((t) => <tr key={t.id}><td><strong>{t.code}</strong> {t.name}{!t.isActive && <span className="badge off">{tx('Not in use')}</span>}</td><td>{tx(t.department)}</td><td>{tx(t.specimen)}{t.container ? ` · ${t.container}` : ''}</td>
              <td>{t.isText ? tx('Text result') : `${t.refLow ?? ''}–${t.refHigh ?? ''} ${t.unit ?? ''}`}</td><td>{t.isText ? '' : `${t.criticalLow ?? ''} / ${t.criticalHigh ?? ''}`}</td>
              <td className="actions"><button className="btn btn-link" onClick={() => setEdit(t)}>{tx('Edit test')}</button>{!t.isText && <button className="btn btn-link" onClick={() => setRanges(t)}>{tx('Ranges and delta check')}</button>}</td></tr>)}</tbody>
          </table>
        </div>
      ))}
      {edit && meta && <TestForm meta={meta} test={edit} onClose={() => setEdit(null)} onDone={done} />}
      {ranges && <RangesForm test={ranges} onClose={() => setRanges(null)} onDone={() => { setRanges(null); load(); }} />}
      <Panels onSaved={onSaved} />
    </section>
  );
}

type RangeRow = { sex: string; ageFromYears: number; ageToYears: number; low: number | null; high: number | null; criticalLow: number | null; criticalHigh: number | null };

/** 0.80.0: reference ranges by age and sex, and the delta check (largest change from the last result before it is flagged). */
function RangesForm({ test, onClose, onDone }: { test: Test; onClose: () => void; onDone: () => void }) {
  const [rows, setRows] = useState<RangeRow[] | null>(null);
  const [delta, setDelta] = useState<string>((test as any).deltaPercent?.toString() ?? '');
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<RangeRow[]>(`/api/lis/tests/${test.id}/ranges`).then((r) => setRows(r.map((x) => ({ ...x, sex: x.sex ?? '' })))).catch((e) => setError(errText(e))); }, [test.id]);
  const set = (i: number, k: keyof RangeRow, v: string) => setRows((r) => r!.map((x, j) => j === i ? { ...x, [k]: k === 'sex' ? v : (k === 'ageFromYears' || k === 'ageToYears' ? Number(v) : num(v)) } : x));
  const save = async () => {
    setError(null);
    try {
      await api(`/api/lis/tests/${test.id}/ranges`, { method: 'PUT', body: { ranges: rows!.map((r) => ({ ...r, sex: r.sex || null })) } });
      await api(`/api/lis/tests/${test.id}/delta`, { method: 'PUT', body: { percent: num(delta) } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Ranges and delta check')} – ${test.name}`} onClose={onClose} wide>
      <p className="small muted">{tx('The most specific range is used for each patient (their sex and age); otherwise the test\'s own range. Age \'to\' 0 means no upper age.')}</p>
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Ranges')}>
        <table className="results"><thead><tr><th>{tx('Sex')}</th><th>{tx('Age from')}</th><th>{tx('Age to')}</th><th>{tx('Low')}</th><th>{tx('High')}</th><th>{tx('Critical low')}</th><th>{tx('Critical high')}</th><th>{tx('Actions')}</th></tr></thead>
          <tbody>{rows.map((r, i) => <tr key={i}>
            <td><select aria-label={tx('Sex')} value={r.sex} onChange={(e) => set(i, 'sex', e.target.value)}><option value="">{tx('Both')}</option><option value="F">{tx('Female')}</option><option value="M">{tx('Male')}</option></select></td>
            {(['ageFromYears', 'ageToYears', 'low', 'high', 'criticalLow', 'criticalHigh'] as const).map((k) => <td key={k}><input aria-label={tx(k)} className="narrow" value={r[k] ?? ''} onChange={(e) => set(i, k, e.target.value)} /></td>)}
            <td className="actions"><button className="btn btn-link" onClick={() => setRows(rows.filter((_, j) => j !== i))}>{tx('Remove')}</button></td>
          </tr>)}</tbody>
        </table>
      </div>}
      <button className="btn btn-light btn-small" onClick={() => setRows([...(rows ?? []), { sex: '', ageFromYears: 0, ageToYears: 0, low: null, high: null, criticalLow: null, criticalHigh: null }])}>{tx('Add range')}</button>
      <label>{tx('Delta check: flag a change bigger than (%) from the last result – blank for none')}<input value={delta} onChange={(e) => setDelta(e.target.value)} inputMode="decimal" /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

/** 0.80.0: test panels – one tick orders several tests. */
function Panels({ onSaved }: { onSaved: () => void }) {
  const [rows, setRows] = useState<{ id: string; code: string; name: string; testCodes: string; isActive: boolean }[] | null>(null);
  const [edit, setEdit] = useState<{ id: string | null; code: string; name: string; testCodes: string; isActive: boolean } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/lis/panels').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => { setError(null); try { await api('/api/lis/panels', { body: edit }); setEdit(null); load(); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <div className="row-between"><h2>{tx('Panels')}</h2><button className="btn" onClick={() => setEdit({ id: null, code: '', name: '', testCodes: '', isActive: true })}>{tx('Add panel')}</button></div>
      {rows && rows.length === 0 && <p className="muted">{tx('No panels yet.')}</p>}
      {rows && rows.length > 0 && <ul>{rows.map((p) => <li key={p.id}><strong>{p.code}</strong> {p.name} <span className="small muted">({p.testCodes})</span> <button className="btn btn-link" onClick={() => setEdit({ ...p })}>{tx('Edit panel')}</button></li>)}</ul>}
      {edit && <Modal title={edit.id ? tx('Edit panel') : tx('Add panel')} onClose={() => setEdit(null)}>
        <label>{tx('Code')}<input value={edit.code} onChange={(e) => setEdit({ ...edit, code: e.target.value })} maxLength={20} /></label>
        <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} maxLength={150} /></label>
        <label>{tx('Test codes (comma between)')}<input value={edit.testCodes} onChange={(e) => setEdit({ ...edit, testCodes: e.target.value })} maxLength={1000} /></label>
        <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('In use')}</label>
        {error && <div className="error" role="alert">{error}</div>}
        <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
      </Modal>}
    </div>
  );
}

function TestForm({ meta, test, onClose, onDone }: { meta: Meta; test: Partial<Test>; onClose: () => void; onDone: () => void }) {
  const [t, setT] = useState(test);
  const s = (v: number | null | undefined) => (v === null || v === undefined ? '' : String(v));
  const [lims, setLims] = useState({ refLow: s(test.refLow), refHigh: s(test.refHigh), criticalLow: s(test.criticalLow), criticalHigh: s(test.criticalHigh) });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/lis/tests', { body: { id: t.id ?? null, code: t.code ?? '', name: t.name ?? '', department: t.department ?? 'Biochemistry', specimen: t.specimen ?? 'Blood', container: t.container ?? null, isText: t.isText ?? false, unit: t.unit ?? null, decimals: Number(t.decimals ?? 1), refLow: num(lims.refLow), refHigh: num(lims.refHigh), criticalLow: num(lims.criticalLow), criticalHigh: num(lims.criticalHigh), turnaroundHours: Number(t.turnaroundHours ?? 24), isActive: t.isActive ?? true } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={t.id ? tx('Edit test') : tx('Add test')} onClose={onClose} wide>
      <div className="row">
        <label>{tx('Code')}<input value={t.code ?? ''} onChange={(e) => setT((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
        <label>{tx('Name')}<input value={t.name ?? ''} onChange={(e) => setT((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
      </div>
      <div className="row">
        <label>{tx('Department')}<select value={t.department ?? 'Biochemistry'} onChange={(e) => setT((x) => ({ ...x, department: e.target.value }))}>{meta.departments.map((d) => <option key={d} value={d}>{tx(d)}</option>)}</select></label>
        <label>{tx('Specimen')}<select value={t.specimen ?? 'Blood'} onChange={(e) => setT((x) => ({ ...x, specimen: e.target.value }))}>{meta.specimens.map((d) => <option key={d} value={d}>{tx(d)}</option>)}</select></label>
        <label>{tx('Container')}<input value={t.container ?? ''} onChange={(e) => setT((x) => ({ ...x, container: e.target.value }))} maxLength={60} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={t.isText ?? false} onChange={(e) => setT((x) => ({ ...x, isText: e.target.checked }))} /> {tx('Text result (e.g. culture)')}</label>
      {!t.isText && <>
        <div className="row">
          <label>{tx('Unit')}<input value={t.unit ?? ''} onChange={(e) => setT((x) => ({ ...x, unit: e.target.value }))} maxLength={30} /></label>
          <label>{tx('Decimal places')}<input type="number" min={0} max={4} value={t.decimals ?? 1} onChange={(e) => setT((x) => ({ ...x, decimals: Number(e.target.value) }))} /></label>
        </div>
        <div className="row">
          <label>{tx('Reference low')}<input type="number" step="any" value={lims.refLow} onChange={(e) => setLims((x) => ({ ...x, refLow: e.target.value }))} /></label>
          <label>{tx('Reference high')}<input type="number" step="any" value={lims.refHigh} onChange={(e) => setLims((x) => ({ ...x, refHigh: e.target.value }))} /></label>
          <label>{tx('Critical low')}<input type="number" step="any" value={lims.criticalLow} onChange={(e) => setLims((x) => ({ ...x, criticalLow: e.target.value }))} /></label>
          <label>{tx('Critical high')}<input type="number" step="any" value={lims.criticalHigh} onChange={(e) => setLims((x) => ({ ...x, criticalHigh: e.target.value }))} /></label>
        </div>
      </>}
      <label>{tx('Turnaround (hours)')}<input type="number" min={1} max={2160} value={t.turnaroundHours ?? 24} onChange={(e) => setT((x) => ({ ...x, turnaroundHours: Number(e.target.value) }))} /></label>
      <label className="check"><input type="checkbox" checked={t.isActive ?? true} onChange={(e) => setT((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save test')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Settings({ onSaved }: { onSaved: () => void }) {
  const [qc, setQc] = useState(false);
  const [urgent, setUrgent] = useState('2');
  const [stat, setStat] = useState('1');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<{ requireQc: boolean; urgentHours: number; statHours: number }>('/api/lis/settings')
      .then((s) => { setQc(s.requireQc); setUrgent(String(s.urgentHours)); setStat(String(s.statHours)); })
      .catch((e) => setError(errText(e)));
  }, []);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/lis/settings', { method: 'PUT', body: { requireQc: qc, urgentHours: Number(urgent), statHours: Number(stat) } }); setMsg(tx('Saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <label className="check"><input type="checkbox" checked={qc} onChange={(e) => setQc(e.target.checked)} /> {tx('Only authorise results after a passing quality control run for that test today')}</label>
      <div className="row">
        <label>{tx('Urgent turnaround (hours)')}<input type="number" min={1} max={72} value={urgent} onChange={(e) => setUrgent(e.target.value)} /></label>
        <label>{tx('Immediate turnaround (hours)')}<input type="number" min={1} max={24} value={stat} onChange={(e) => setStat(e.target.value)} /></label>
      </div>
      <p className="small muted">{tx('Routine turnaround comes from each test.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save laboratory settings')}</button></div>
    </section>
  );
}
