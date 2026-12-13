import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText, nzDateTime, PatientSummary, Perm } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

type Question = { key: string; text: string; isNumber: boolean; bleeding: boolean };
type Meta = { settings: { alertsOn: boolean; assessmentHours: number; sendToModules: boolean; updatedAt: string | null; updatedBy: string | null }; kinds: string[]; priorities: string[]; questions: Record<string, Question[]> };
type SetItem = { id?: string; kind: string; code: string | null; text: string; detail: string | null; selected: boolean };
type OrderSet = { id: string; name: string; description: string | null; specialty: string | null; isActive: boolean; items: SetItem[] };
type Step = { id?: string; day: number; text: string };
type Pathway = { id: string; name: string; description: string | null; isActive: boolean; steps: Step[] };
type AlertRow = { id: string; patientId: string; patient?: string; kind: string; level: string; message: string; raisedAt: string };
type Line = { kind: string; code: string; text: string; detail: string; priority: string; on: boolean };

const KINDS: Record<string, string> = { Vte: 'VTE', Falls: 'Falls', Sepsis: 'Sepsis screen', Readmission: 'Readmission (LACE)' };
const levelClass = (l: string | null) => (l === 'High' ? 'pill red' : l === 'Medium' ? 'pill amber' : 'pill');

/** Orders and decision support (0.69.0, ADR 0086). */
export default function Orders() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const manage = can(Perm.OrdManage);
  const tabs: [string, string][] = [['alerts', 'Alerts'], ['due', 'Due assessments'], ['patient', 'Patient'], ['open', 'Waiting orders'], ['sets', 'Order sets'], ['pathways', 'Pathways']];
  if (manage) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? 'alerts';
  const current = tabs.some(([k]) => k === tab) ? tab : 'alerts';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Meta>('/api/orders/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const openPatient = (id: string) => setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Orders and decision support')}</h1><p className="muted">{tx('Order tests, imaging, medicines and care in one place; order sets and pathways; VTE, falls, sepsis and readmission checks. BrightPAS suggests – the clinician decides.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {current === 'alerts' && <AlertsTab onOpen={openPatient} />}
      {current === 'due' && <DueTab onOpen={openPatient} />}
      {meta && current === 'patient' && <PatientTab meta={meta} patientId={params.get('patient')} />}
      {current === 'open' && <OpenTab onOpen={openPatient} />}
      {meta && current === 'sets' && <SetsTab meta={meta} manage={manage} />}
      {current === 'pathways' && <PathwaysTab manage={manage} />}
      {meta && current === 'setup' && <SetupTab meta={meta} onSaved={load} />}
    </div>
  );
}

function AlertsTab({ onOpen }: { onOpen: (id: string) => void }) {
  const { can } = useSession();
  const [rows, setRows] = useState<AlertRow[] | null>(null);
  const [ack, setAck] = useState<AlertRow | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<AlertRow[]>('/api/orders/alerts').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      {error && <div className="error" role="alert">{error}</div>}
      {rows && rows.length === 0 && <p>{tx('No open alerts.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Open alerts')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Check')}</th><th>{tx('Level')}</th><th>{tx('Advice')}</th><th>{tx('Raised')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>
              {rows.map((a) => (
                <tr key={a.id}>
                  <td>{a.patient}</td><td>{tx(KINDS[a.kind] ?? a.kind)}</td><td><span className={levelClass(a.level)}>{tx(a.level)}</span></td><td>{a.message}</td><td>{nzDateTime(a.raisedAt)}</td>
                  <td className="row">
                    <button className="btn btn-light btn-small" onClick={() => onOpen(a.patientId)}>{tx('Open patient')}</button>
                    {can(Perm.OrdAssess) && <button className="btn btn-small" onClick={() => setAck(a)}>{tx('Acknowledge')}</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {ack && <AckForm alert={ack} onClose={() => setAck(null)} onSaved={() => { setAck(null); load(); }} />}
    </section>
  );
}

function AckForm({ alert, onClose, onSaved }: { alert: AlertRow; onClose: () => void; onSaved: () => void }) {
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/orders/alerts/${alert.id}/ack`, { body: { note } }); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Acknowledge alert')} onClose={onClose}>
      <p>{alert.message}</p>
      <label>{tx('What was done, or why not')}<textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save acknowledgement')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function DueTab({ onOpen }: { onOpen: (id: string) => void }) {
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/orders/due').then(setD).catch((e) => setError(errText(e))); }, []);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!d) return null;
  const cell = (s: any) => (s.due ? <span className="pill amber">{tx('Due')}</span> : <span className={levelClass(s.level)}>{tx(s.level)} · {nzDateTime(s.at)}</span>);
  return (
    <section className="card stack">
      <p className="muted">{tx('Patients on today’s theatre lists. An assessment is due when none was done in the last')} {d.hours} {tx('hours')}.</p>
      {d.patients.length === 0 ? <p>{tx('No patients on today’s lists.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Due assessments')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('VTE')}</th><th>{tx('Falls')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{d.patients.map((p: any) => <tr key={p.patientId}><td>{p.patient}</td><td>{cell(p.vte)}</td><td>{cell(p.falls)}</td><td><button className="btn btn-light btn-small" onClick={() => onOpen(p.patientId)}>{tx('Open patient')}</button></td></tr>)}</tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function OpenTab({ onOpen }: { onOpen: (id: string) => void }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/orders/open').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <p className="muted">{tx('Orders not sent on to another module: care orders, and anything to arrange by phone or paper.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && rows.length === 0 && <p>{tx('Nothing waiting.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Waiting orders')}>
          <table className="results">
            <thead><tr><th>{tx('Order')}</th><th>{tx('Patient')}</th><th>{tx('What')}</th><th>{tx('Priority')}</th><th>{tx('Ordered')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((o) => <tr key={o.id}><td>{o.number}</td><td>{o.patient}</td><td>{o.text}{o.detail && <div className="small muted">{o.detail}</div>}{o.sendNote && <div className="small muted">{o.sendNote}</div>}</td><td>{tx(o.priority)}</td><td>{nzDateTime(o.orderedAt)} {o.orderedBy}</td><td><button className="btn btn-light btn-small" onClick={() => onOpen(o.patientId)}>{tx('Open patient')}</button></td></tr>)}</tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function PatientTab({ meta, patientId }: { meta: Meta; patientId: string | null }) {
  const { can } = useSession();
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [data, setData] = useState<any>(null);
  const [place, setPlace] = useState(false);
  const [assess, setAssess] = useState<string | null>(null);
  const [start, setStart] = useState(false);
  const [end, setEnd] = useState<{ url: string; title: string } | null>(null);
  const [step, setStep] = useState<{ pp: string; step: any; variance: boolean } | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (patientId && patient?.id !== patientId) api<PatientSummary>(`/api/patients/${patientId}`).then(setPatient).catch((e) => setError(errText(e))); }, [patientId, patient]);
  const load = useCallback(() => { if (patient) api(`/api/orders/patients/${patient.id}`).then(setData).catch((e) => setError(errText(e))); else setData(null); }, [patient]);
  useEffect(load, [load]);
  const order = can(Perm.OrdOrder);
  const assessor = can(Perm.OrdAssess);
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && (
        <>
          <div className="row">
            {order && <button className="btn" onClick={() => setPlace(true)}>{tx('New orders')}</button>}
            {order && <button className="btn btn-light" onClick={() => setStart(true)}>{tx('Start a pathway')}</button>}
            {assessor && Object.keys(KINDS).map((k) => <button key={k} className="btn btn-light" onClick={() => setAssess(k)}>{tx(KINDS[k])}</button>)}
          </div>
          {data.alerts.length > 0 && <div className="notice" role="status">{data.alerts.map((a: AlertRow) => <p key={a.id}><span className={levelClass(a.level)}>{tx(KINDS[a.kind] ?? a.kind)}</span> {a.message}</p>)}</div>}
          <section className="card stack">
            <h2>{tx('Orders')}</h2>
            {data.orders.length === 0 ? <p>{tx('No orders yet.')}</p> : (
              <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Orders')}>
                <table className="results">
                  <thead><tr><th>{tx('Order')}</th><th>{tx('What')}</th><th>{tx('Priority')}</th><th>{tx('Status')}</th><th>{tx('Sent to')}</th><th>{tx('Ordered')}</th><th>{tx('Actions')}</th></tr></thead>
                  <tbody>
                    {data.orders.map((o: any) => (
                      <tr key={o.id}>
                        <td>{o.number}</td><td>{o.text}{o.detail && <div className="small muted">{o.detail}</div>}</td><td>{tx(o.priority)}</td>
                        <td>{tx(o.status)}{o.endReason && <div className="small muted">{o.endReason}</div>}</td>
                        <td>{o.sentTo ? `${o.sentTo} ${o.sentNumber ?? ''}` : (o.sendNote ?? '–')}</td><td>{nzDateTime(o.orderedAt)} {o.orderedBy}</td>
                        <td className="row">{order && (o.status === 'Requested' || o.status === 'Sent') && <>
                          <button className="btn btn-light btn-small" onClick={() => setEnd({ url: `/api/orders/${o.id}/done`, title: `${tx('Mark done')} ${o.number}` })}>{tx('Mark done')}</button>
                          <button className="btn btn-light btn-small" onClick={() => setEnd({ url: `/api/orders/${o.id}/cancel`, title: `${tx('Cancel order')} ${o.number}` })}>{tx('Cancel order')}</button>
                        </>}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
          <section className="card stack">
            <h2>{tx('Pathways')}</h2>
            {data.pathways.length === 0 ? <p>{tx('Not on a pathway.')}</p> : data.pathways.map((pp: any) => (
              <div key={pp.id} className="stack">
                <h3>{pp.pathway} <span className="muted small">{tx(pp.status)} · {tx('started')} {pp.startedOn.split('-').reverse().join('/')}</span></h3>
                <div className="table-scroll" tabIndex={0} role="region" aria-label={pp.pathway}>
                  <table className="results">
                    <thead><tr><th>{tx('Day')}</th><th>{tx('Step')}</th><th>{tx('Due')}</th><th>{tx('Recorded')}</th><th>{tx('Actions')}</th></tr></thead>
                    <tbody>{pp.steps.map((s: any) => (
                      <tr key={s.id}>
                        <td>{s.day}</td><td>{s.text}</td><td>{s.due.split('-').reverse().join('/')}{s.overdue && <> <span className="pill amber">{tx('Overdue')}</span></>}</td>
                        <td>{s.done ? <>{s.variance ? <span className="pill amber">{tx('Variance')}</span> : <span className="pill">{tx('Done')}</span>} {nzDateTime(s.at)} {s.by}{s.note && <div className="small muted">{s.note}</div>}</> : '–'}</td>
                        <td className="row">{order && pp.status === 'Active' && !s.done && <>
                          <button className="btn btn-light btn-small" onClick={() => setStep({ pp: pp.id, step: s, variance: false })}>{tx('Record done')}</button>
                          <button className="btn btn-light btn-small" onClick={() => setStep({ pp: pp.id, step: s, variance: true })}>{tx('Record variance')}</button>
                        </>}</td>
                      </tr>
                    ))}</tbody>
                  </table>
                </div>
                {order && pp.status === 'Active' && <div className="row">
                  <button className="btn btn-light btn-small" onClick={() => setEnd({ url: `/api/orders/patient-pathways/${pp.id}/complete`, title: tx('Complete pathway') })}>{tx('Complete pathway')}</button>
                  <button className="btn btn-light btn-small" onClick={() => setEnd({ url: `/api/orders/patient-pathways/${pp.id}/stop`, title: tx('Stop pathway') })}>{tx('Stop pathway')}</button>
                </div>}
              </div>
            ))}
          </section>
          <section className="card stack">
            <h2>{tx('Assessments')}</h2>
            {data.assessments.length === 0 ? <p>{tx('No assessments yet.')}</p> : (
              <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Assessments')}>
                <table className="results">
                  <thead><tr><th>{tx('Check')}</th><th>{tx('When')}</th><th>{tx('Score')}</th><th>{tx('Level')}</th><th>{tx('Advice')}</th></tr></thead>
                  <tbody>{data.assessments.map((a: any) => <tr key={a.id}><td>{tx(KINDS[a.kind] ?? a.kind)}</td><td>{nzDateTime(a.at)} {a.by}</td><td>{a.score}</td><td><span className={levelClass(a.level)}>{tx(a.level)}</span></td><td>{a.advice}</td></tr>)}</tbody>
                </table>
              </div>
            )}
          </section>
          {place && <PlaceForm meta={meta} patientId={patient.id} onClose={() => setPlace(false)} onSaved={() => { setPlace(false); load(); }} />}
          {assess && <AssessForm meta={meta} kind={assess} patientId={patient.id} onClose={() => { setAssess(null); load(); }} />}
          {start && <StartForm patientId={patient.id} onClose={() => setStart(false)} onSaved={() => { setStart(false); load(); }} />}
          {end && <ReasonForm url={end.url} title={end.title} onClose={() => setEnd(null)} onSaved={() => { setEnd(null); load(); }} />}
          {step && <StepForm {...step} onClose={() => setStep(null)} onSaved={() => { setStep(null); load(); }} />}
        </>
      )}
    </section>
  );
}

function PlaceForm({ meta, patientId, onClose, onSaved }: { meta: Meta; patientId: string; onClose: () => void; onSaved: () => void }) {
  const [sets, setSets] = useState<OrderSet[]>([]);
  const [setId, setSetId] = useState('');
  const [lines, setLines] = useState<Line[]>([{ kind: 'Lab', code: '', text: '', detail: '', priority: 'Routine', on: true }]);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<OrderSet[]>('/api/orders/sets').then(setSets).catch(() => setSets([])); }, []);
  const chooseSet = (id: string) => {
    setSetId(id);
    const s = sets.find((x) => x.id === id);
    if (s) setLines(s.items.map((i) => ({ kind: i.kind, code: i.code ?? '', text: i.text, detail: i.detail ?? '', priority: 'Routine', on: i.selected })));
  };
  const upd = (n: number, l: Partial<Line>) => setLines(lines.map((x, i) => (i === n ? { ...x, ...l } : x)));
  const save = async () => {
    setError(null);
    const chosen = lines.filter((l) => l.on).map((l) => ({ kind: l.kind, code: l.code || null, text: l.text, detail: l.detail || null, priority: l.priority }));
    try { await api('/api/orders/place', { body: { patientId, setId: setId || null, lines: chosen } }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('New orders')} onClose={onClose} wide>
      <label>{tx('Order set')}<select value={setId} onChange={(e) => chooseSet(e.target.value)}><option value="">{tx('None – single orders')}</option>{sets.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
      {lines.map((l, n) => (
        <fieldset key={n} className="row">
          <legend>{tx('Order')} {n + 1}</legend>
          <label className="check"><input type="checkbox" checked={l.on} onChange={(e) => upd(n, { on: e.target.checked })} />{tx('Order this')}</label>
          <label>{tx('Kind')}<select value={l.kind} onChange={(e) => upd(n, { kind: e.target.value })}>{meta.kinds.map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
          <label>{tx('Code')}<input value={l.code} onChange={(e) => upd(n, { code: e.target.value.toUpperCase() })} maxLength={30} /></label>
          <label>{tx('What')}<input value={l.text} onChange={(e) => upd(n, { text: e.target.value })} maxLength={200} /></label>
          <label>{tx('Detail')}<input value={l.detail} onChange={(e) => upd(n, { detail: e.target.value })} maxLength={500} /></label>
          <label>{tx('Priority')}<select value={l.priority} onChange={(e) => upd(n, { priority: e.target.value })}>{meta.priorities.map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
        </fieldset>
      ))}
      <button className="btn btn-light" onClick={() => setLines([...lines, { kind: 'Lab', code: '', text: '', detail: '', priority: 'Routine', on: true }])}>{tx('Another order')}</button>
      <p className="small muted">{tx('Lab, imaging and medicine orders with a catalogue code go straight to the laboratory, radiology or pharmacy when those modules are in use.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Place orders')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function AssessForm({ meta, kind, patientId, onClose }: { meta: Meta; kind: string; patientId: string; onClose: () => void }) {
  const qs = meta.questions[kind] ?? [];
  const [a, setA] = useState<Record<string, string>>({});
  const [result, setResult] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Record<string, string>>(`/api/orders/assess/prefill?patientId=${patientId}&kind=${kind}`).then(setA).catch(() => undefined); }, [patientId, kind]);
  const save = async () => {
    setError(null);
    const answers = Object.fromEntries(Object.entries(a).filter(([, v]) => v !== '' && v !== 'false'));
    try { setResult(await api('/api/orders/assess', { body: { patientId, kind, answers } })); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx(KINDS[kind] ?? kind)} onClose={onClose}>
      {!result && <>
        {qs.map((q) => q.isNumber
          ? <label key={q.key}>{tx(q.text)}<input type="number" step="any" min={0} value={a[q.key] ?? ''} onChange={(e) => setA({ ...a, [q.key]: e.target.value })} /></label>
          : <label key={q.key} className="check"><input type="checkbox" checked={a[q.key] === 'true'} onChange={(e) => setA({ ...a, [q.key]: e.target.checked ? 'true' : 'false' })} />{tx(q.text)}{q.bleeding && <span className="muted"> ({tx('bleeding risk')})</span>}</label>)}
        <p className="small muted">{tx('Simplified from published tools. Check against local policy; the clinician decides.')}</p>
        {error && <div className="error" role="alert">{error}</div>}
        <div className="row"><button className="btn" onClick={save}>{tx('Work out risk')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </>}
      {result && <div className="stack" role="status">
        <p><span className={levelClass(result.level)}>{tx(result.level)}</span> {tx('Score')} {result.score}</p>
        <p>{result.advice}</p>
        {result.alert && <p className="small muted">{tx('An alert was raised for a clinician to acknowledge.')}</p>}
        <div className="row"><button className="btn" onClick={onClose}>{tx('Close')}</button></div>
      </div>}
    </Modal>
  );
}

function StartForm({ patientId, onClose, onSaved }: { patientId: string; onClose: () => void; onSaved: () => void }) {
  const [paths, setPaths] = useState<Pathway[]>([]);
  const [id, setId] = useState('');
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Pathway[]>('/api/orders/pathways').then(setPaths).catch(() => setPaths([])); }, []);
  const save = async () => { setError(null); try { await api('/api/orders/pathways/start', { body: { patientId, pathwayId: id || null, startOn: null } }); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Start a pathway')} onClose={onClose}>
      <label>{tx('Pathway')}<select value={id} onChange={(e) => setId(e.target.value)}><option value="">{tx('Choose…')}</option>{paths.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save} disabled={!id}>{tx('Start pathway')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ReasonForm({ url, title, onClose, onSaved }: { url: string; title: string; onClose: () => void; onSaved: () => void }) {
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(url, { body: { reason: reason || null } }); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={title} onClose={onClose}>
      <label>{tx('Note or reason')}<textarea value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Confirm')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function StepForm({ pp, step, variance, onClose, onSaved }: { pp: string; step: any; variance: boolean; onClose: () => void; onSaved: () => void }) {
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/orders/patient-pathways/${pp}/steps`, { body: { stepId: step.id, variance, note: note || null } }); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={variance ? tx('Record variance') : tx('Record done')} onClose={onClose}>
      <p>{step.text}</p>
      <label>{variance ? tx('What happened instead, and why') : tx('Note (optional)')}<textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save step')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function SetsTab({ meta, manage }: { meta: Meta; manage: boolean }) {
  const [rows, setRows] = useState<OrderSet[] | null>(null);
  const [edit, setEdit] = useState<OrderSet | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<OrderSet[]>('/api/orders/sets?all=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      {manage && <div className="row"><button className="btn" onClick={() => setEdit({ id: '', name: '', description: null, specialty: null, isActive: true, items: [{ kind: 'Lab', code: '', text: '', detail: null, selected: true }] })}>{tx('Add order set')}</button></div>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Order sets')}>
          <table className="results">
            <thead><tr><th>{tx('Order set')}</th><th>{tx('Specialty')}</th><th>{tx('Orders')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((s) => <tr key={s.id}><td>{s.name}{s.description && <div className="small muted">{s.description}</div>}</td><td>{s.specialty ?? '–'}</td><td>{s.items.map((i) => i.text).join('; ')}</td><td>{s.isActive ? tx('In use') : tx('Not in use')}</td><td>{manage && <button className="btn btn-light btn-small" onClick={() => setEdit(s)}>{tx('Edit')}</button>}</td></tr>)}</tbody>
          </table>
        </div>
      )}
      {edit && <SetForm meta={meta} value={edit} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); load(); }} />}
    </section>
  );
}

function SetForm({ meta, value, onClose, onSaved }: { meta: Meta; value: OrderSet; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState(value);
  const [error, setError] = useState<string | null>(null);
  const upd = (n: number, i: Partial<SetItem>) => setF({ ...f, items: f.items.map((x, k) => (k === n ? { ...x, ...i } : x)) });
  const save = async () => {
    setError(null);
    try { await api('/api/orders/sets', { body: { ...f, id: f.id || null, items: f.items.map((i) => ({ kind: i.kind, code: i.code || null, text: i.text, detail: i.detail || null, selected: i.selected })) } }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={f.id ? tx('Edit order set') : tx('Add order set')} onClose={onClose} wide>
      <label>{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={150} /></label>
      <label>{tx('Description')}<input value={f.description ?? ''} onChange={(e) => setF({ ...f, description: e.target.value })} maxLength={500} /></label>
      <label>{tx('Specialty')}<input value={f.specialty ?? ''} onChange={(e) => setF({ ...f, specialty: e.target.value })} maxLength={100} /></label>
      {f.items.map((i, n) => (
        <fieldset key={n} className="row">
          <legend>{tx('Order')} {n + 1}</legend>
          <label>{tx('Kind')}<select value={i.kind} onChange={(e) => upd(n, { kind: e.target.value })}>{meta.kinds.map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
          <label>{tx('Code')}<input value={i.code ?? ''} onChange={(e) => upd(n, { code: e.target.value.toUpperCase() })} maxLength={30} /></label>
          <label>{tx('What')}<input value={i.text} onChange={(e) => upd(n, { text: e.target.value })} maxLength={200} /></label>
          <label>{tx('Detail')}<input value={i.detail ?? ''} onChange={(e) => upd(n, { detail: e.target.value })} maxLength={500} /></label>
          <label className="check"><input type="checkbox" checked={i.selected} onChange={(e) => upd(n, { selected: e.target.checked })} />{tx('Ticked to start with')}</label>
          <button className="btn btn-light btn-small" onClick={() => setF({ ...f, items: f.items.filter((_, k) => k !== n) })}>{tx('Remove')}</button>
        </fieldset>
      ))}
      <button className="btn btn-light" onClick={() => setF({ ...f, items: [...f.items, { kind: 'Lab', code: '', text: '', detail: null, selected: true }] })}>{tx('Another order')}</button>
      <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />{tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save order set')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function PathwaysTab({ manage }: { manage: boolean }) {
  const [rows, setRows] = useState<Pathway[] | null>(null);
  const [edit, setEdit] = useState<Pathway | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Pathway[]>('/api/orders/pathways?all=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      {manage && <div className="row"><button className="btn" onClick={() => setEdit({ id: '', name: '', description: null, isActive: true, steps: [{ day: 0, text: '' }] })}>{tx('Add pathway')}</button></div>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Pathways')}>
          <table className="results">
            <thead><tr><th>{tx('Pathway')}</th><th>{tx('Steps')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((p) => <tr key={p.id}><td>{p.name}{p.description && <div className="small muted">{p.description}</div>}</td><td>{p.steps.map((s) => `${tx('Day')} ${s.day}: ${s.text}`).join('; ')}</td><td>{p.isActive ? tx('In use') : tx('Not in use')}</td><td>{manage && <button className="btn btn-light btn-small" onClick={() => setEdit(p)}>{tx('Edit')}</button>}</td></tr>)}</tbody>
          </table>
        </div>
      )}
      {edit && <PathwayForm value={edit} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); load(); }} />}
    </section>
  );
}

function PathwayForm({ value, onClose, onSaved }: { value: Pathway; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState(value);
  const [error, setError] = useState<string | null>(null);
  const upd = (n: number, s: Partial<Step>) => setF({ ...f, steps: f.steps.map((x, k) => (k === n ? { ...x, ...s } : x)) });
  const save = async () => {
    setError(null);
    try { await api('/api/orders/pathways', { body: { id: f.id || null, name: f.name, description: f.description, isActive: f.isActive, steps: f.steps.map((s) => ({ day: Number(s.day), text: s.text })) } }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={f.id ? tx('Edit pathway') : tx('Add pathway')} onClose={onClose} wide>
      <label>{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={150} /></label>
      <label>{tx('Description')}<input value={f.description ?? ''} onChange={(e) => setF({ ...f, description: e.target.value })} maxLength={500} /></label>
      {f.steps.map((s, n) => (
        <fieldset key={n} className="row">
          <legend>{tx('Step')} {n + 1}</legend>
          <label>{tx('Day')}<input type="number" min={0} max={365} value={s.day} onChange={(e) => upd(n, { day: Number(e.target.value) })} /></label>
          <label>{tx('Step')}<input value={s.text} onChange={(e) => upd(n, { text: e.target.value })} maxLength={200} /></label>
          <button className="btn btn-light btn-small" onClick={() => setF({ ...f, steps: f.steps.filter((_, k) => k !== n) })}>{tx('Remove')}</button>
        </fieldset>
      ))}
      <button className="btn btn-light" onClick={() => setF({ ...f, steps: [...f.steps, { day: 0, text: '' }] })}>{tx('Another step')}</button>
      <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />{tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save pathway')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function SetupTab({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [f, setF] = useState(meta.settings);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/orders/settings', { method: 'PUT', body: { alertsOn: f.alertsOn, assessmentHours: Number(f.assessmentHours), sendToModules: f.sendToModules } }); setMsg(tx('Settings saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <label className="check"><input type="checkbox" checked={f.alertsOn} onChange={(e) => setF({ ...f, alertsOn: e.target.checked })} />{tx('Raise alerts from high-risk assessments and amber or red sepsis screens')}</label>
      <label>{tx('An assessment stays current for (hours)')}<input type="number" min={1} max={168} value={f.assessmentHours} onChange={(e) => setF({ ...f, assessmentHours: Number(e.target.value) })} /></label>
      <label className="check"><input type="checkbox" checked={f.sendToModules} onChange={(e) => setF({ ...f, sendToModules: e.target.checked })} />{tx('Send lab, imaging and medicine orders to the laboratory, radiology and pharmacy modules')}</label>
      {msg && <p className="small" role="status">{msg}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save settings')}</button></div>
    </section>
  );
}
