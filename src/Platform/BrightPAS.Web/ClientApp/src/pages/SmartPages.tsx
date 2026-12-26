import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, errText, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// AI and devices (0.83.0, ADR 0100): AI assistant, smart infusion pumps, alarm routing and dispensing cabinets.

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

const num = (v: string) => (v.trim() === '' ? null : Number(v));

function CsvImport({ path, label, hint, onDone }: { path: string; label: string; hint: string; onDone: (r: any) => void }) {
  const [open, setOpen] = useState(false);
  const [csv, setCsv] = useState('');
  const [error, setError] = useState<string | null>(null);
  const go = async () => { setError(null); try { const r = await api<any>(path, { body: { csv } }); setOpen(false); setCsv(''); onDone(r); } catch (e) { setError(errText(e)); } };
  return (
    <>
      <button className="btn btn-light" onClick={() => setOpen(true)}>{tx(label)}</button>
      {open && <Modal title={tx(label)} onClose={() => setOpen(false)} wide>
        <div className="stack">
          <p className="small muted">{tx(hint)}</p>
          <label>{tx('File contents (CSV)')}<textarea rows={8} value={csv} onChange={(e) => setCsv(e.target.value)} /></label>
          <label>{tx('Or choose a file')}<input type="file" accept=".csv,.txt" onChange={async (e) => { const f = e.target.files?.[0]; if (f) setCsv(await f.text()); }} /></label>
          <Note error={error} />
          <Buttons ok={go} label="Read file" onClose={() => setOpen(false)} disabled={!csv.trim()} />
        </div>
      </Modal>}
    </>
  );
}

function Problems({ r }: { r: any }) {
  if (!r?.errors?.length) return null;
  return <div className="error" role="alert"><p>{tx('Some lines were not read:')}</p><ul>{r.errors.slice(0, 20).map((e: string) => <li key={e}>{e}</li>)}</ul></div>;
}

// ================================================================== AI assistant
const kinds: [string, string][] = [['Summary', 'Summarise the record'], ['Question', 'Ask a question'], ['DraftNote', 'Draft a note'], ['DraftOrders', 'Draft orders']];

export function AiAssist() {
  const { can } = useSession();
  const [tab, setTab] = useState('ask');
  const tabs: [string, string][] = [['ask', 'Ask about a patient']];
  if (can(Perm.AiaManage)) tabs.push(['usage', 'Usage'], ['settings', 'Settings']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('AI assistant')}</h1><p className="muted">{tx('Summaries, answers and drafts from the patient\'s record. Every answer shows the record items it rests on. It is a draft: you check it, and you decide.')}</p></div>
      {tabs.length > 1 && <Tabs tabs={tabs} current={tab} onPick={setTab} />}
      {tab === 'ask' && can(Perm.AiaUse) && <AiAsk />}
      {tab === 'usage' && <AiUsage />}
      {tab === 'settings' && <AiSettings />}
    </div>
  );
}

function AiAsk() {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [status, setStatus] = useState<any>(null);
  const [kind, setKind] = useState('Summary');
  const [question, setQuestion] = useState('');
  const [busy, setBusy] = useState(false);
  const [current, setCurrent] = useState<any>(null);
  const [history, setHistory] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/aiassist/status').then(setStatus).catch((e) => setError(errText(e))); }, []);
  const load = useCallback(() => { if (patient) api<any[]>(`/api/aiassist/patients/${patient.id}`).then(setHistory).catch((e) => setError(errText(e))); else setHistory(null); }, [patient]);
  useEffect(load, [load]);
  const ask = async () => {
    setError(null); setBusy(true);
    try { setCurrent(await api('/api/aiassist/ask', { body: { patientId: patient!.id, kind, question: question || null } })); load(); }
    catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  return (
    <div className="stack">
      {status && <p className="small muted">{tx('Engine')}: {status.mode === 'BuiltIn' ? tx('Built-in (no AI) – sorts and quotes the record') : status.mode === 'OnSite' ? tx('On-site model') : tx('Cloud model (sees de-identified text only)')}</p>}
      <PatientPicker value={patient} onChange={(p) => { setPatient(p); setCurrent(null); }} />
      {patient && <section className="card stack">
        <div className="row">
          <label>{tx('What do you want?')}<select value={kind} onChange={(e) => setKind(e.target.value)}>{kinds.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
          {kind !== 'Summary' && <label className="grow">{tx(kind === 'Question' ? 'Your question' : kind === 'DraftNote' ? 'Reason for the note' : 'Orders wanted (for example FBC, CRP, chest x-ray)')}<input value={question} onChange={(e) => setQuestion(e.target.value)} maxLength={1000} /></label>}
          <button className="btn btn-primary" onClick={ask} disabled={busy}>{tx(busy ? 'Working…' : 'Ask')}</button>
        </div>
        <Note error={error} />
      </section>}
      {current && <AssistAnswer r={current} onDone={() => { setCurrent(null); load(); }} />}
      {history && <Table label="Earlier requests" heads={['Number', 'When', 'Asked', 'By', 'Engine', 'Status']} empty={history.length === 0}>
        {history.map((r) => <tr key={r.id}><td>{r.number}</td><td>{nzDateTime(r.at)}</td><td>{tx(kinds.find(([k]) => k === r.kind)?.[1] ?? r.kind)}{r.question ? `: ${r.question}` : ''}</td><td>{r.by}</td><td>{r.engine}</td><td>{tx(r.status)}</td></tr>)}
      </Table>}
    </div>
  );
}

function AssistAnswer({ r, onDone }: { r: any; onDone: () => void }) {
  const [text, setText] = useState(r.answer);
  const [feedback, setFeedback] = useState('');
  const [error, setError] = useState<string | null>(null);
  const decide = async (accept: boolean) => {
    setError(null);
    try { await api(`/api/aiassist/requests/${r.id}/decide`, { body: { accept, finalText: accept ? text : null, feedback: feedback || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack" aria-label={tx('AI draft')}>
      <h2>{tx('Draft')} {r.number} <span className="badge warn">{tx('AI draft – check before use')}</span></h2>
      <p className="small muted">{r.engine}{r.deIdentified ? ` · ${tx('sent de-identified')}` : ''}</p>
      {r.unsupported > 0 && <div className="error" role="alert">{tx('{0} line(s) have no record item behind them. Check them carefully.', String(r.unsupported))}</div>}
      <label>{tx('Answer (you can edit it)')}<textarea rows={12} value={text} onChange={(e) => setText(e.target.value)} /></label>
      {r.sources.length > 0 && <Table label="Record items used" heads={['Item', 'Kind', 'Date', 'Record']} empty={false}>
        {r.sources.map((s: any) => <tr key={s.n}><td>[{s.n}]</td><td>{tx(s.kind)}</td><td>{s.date ? formatDate(s.date) : '—'}</td><td>{s.text}</td></tr>)}
      </Table>}
      <label>{tx('Feedback (needed to reject)')}<input value={feedback} onChange={(e) => setFeedback(e.target.value)} maxLength={1000} /></label>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={() => decide(true)}>{tx('Accept draft')}</button><button className="btn btn-light" onClick={() => decide(false)}>{tx('Reject draft')}</button></div>
    </section>
  );
}

function AiUsage() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/aiassist/usage').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <div className="stack">
      <p className="muted">{tx('Last 30 days. Look at rejected drafts and answers with unsupported lines at your clinical governance meeting.')}</p>
      <Note error={error} />
      {rows && <Table label="AI assistant usage" heads={['Kind', 'Asked', 'Accepted', 'Rejected', 'With unsupported lines']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.kind}><td>{tx(kinds.find(([k]) => k === r.kind)?.[1] ?? r.kind)}</td><td>{r.asked}</td><td>{r.accepted}</td><td>{r.rejected}</td><td>{r.unsupported}</td></tr>)}
      </Table>}
    </div>
  );
}

function AiSettings() {
  const [s, setS] = useState<any>(null);
  const [key, setKey] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => { api('/api/aiassist/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  if (!s) return <Note error={error} />;
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/aiassist/settings', { method: 'PUT', body: { ...s, key: key || null } }); setKey(''); setMsg(tx('Saved.')); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <label>{tx('Engine')}<select value={s.mode} onChange={(e) => setS({ ...s, mode: e.target.value })}>
        <option value="BuiltIn">{tx('Built-in (no AI)')}</option><option value="OnSite">{tx('On-site model (OpenAI-compatible)')}</option><option value="Cloud">{tx('Cloud model (Claude, de-identified)')}</option></select></label>
      {s.mode !== 'BuiltIn' && <>
        <label>{tx('Address')}<input value={s.url ?? ''} onChange={(e) => setS({ ...s, url: e.target.value })} maxLength={500} /></label>
        <label>{tx('Model')}<input value={s.model ?? ''} onChange={(e) => setS({ ...s, model: e.target.value })} maxLength={100} /></label>
        <label>{tx('API key')} {s.hasKey && <span className="small muted">({tx('saved – leave blank to keep')})</span>}<input type="password" value={key} onChange={(e) => setKey(e.target.value)} autoComplete="off" /></label>
      </>}
      {s.mode === 'Cloud' && <label>{tx('Privacy assessment reference')}<input value={s.privacyReference ?? ''} onChange={(e) => setS({ ...s, privacyReference: e.target.value })} maxLength={300} /></label>}
      <fieldset><legend>{tx('Allowed')}</legend>
        {(['summary', 'questions', 'notes', 'orders'] as const).map((k) => <label key={k} className="check"><input type="checkbox" checked={!!s[k]} onChange={(e) => setS({ ...s, [k]: e.target.checked })} /> {tx({ summary: 'Summaries', questions: 'Questions', notes: 'Draft notes', orders: 'Draft orders' }[k])}</label>)}
      </fieldset>
      <Note error={error} msg={msg} />
      <div><button className="btn btn-primary" onClick={save}>{tx('Save settings')}</button></div>
    </section>
  );
}

// ================================================================== smart pumps
const units: [string, string][] = [['MlPerHour', 'mL/h'], ['McgPerKgPerMin', 'mcg/kg/min'], ['MgPerHour', 'mg/h'], ['UnitsPerHour', 'units/h'], ['McgPerMin', 'mcg/min'], ['MgPerKgPerHour', 'mg/kg/h']];

export function Pumps() {
  const { can } = useSession();
  const [tab, setTab] = useState('orders');
  const tabs: [string, string][] = [['orders', 'Infusions'], ['library', 'Drug library'], ['devices', 'Pumps']];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Smart infusion pumps')}</h1><p className="muted">{tx('Order an infusion from the drug library, check the rate, and send it to the pump. A dose past a soft limit needs a reason and a second check; past a hard limit it is refused.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'orders' && <PumpOrders canOrder={can(Perm.PumpOrder)} canRun={can(Perm.PumpRun)} canManage={can(Perm.PumpManage)} />}
      {tab === 'library' && <PumpLibrary canManage={can(Perm.PumpManage)} />}
      {tab === 'devices' && <PumpDevices canManage={can(Perm.PumpManage)} />}
    </div>
  );
}

function PumpOrders({ canOrder, canRun, canManage }: { canOrder: boolean; canRun: boolean; canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [sending, setSending] = useState<any>(null);
  const [events, setEvents] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [imported, setImported] = useState<any>(null);
  const load = useCallback(() => { api<any[]>('/api/pumps/orders').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const end = async (id: string, status: string) => { setError(null); try { await api(`/api/pumps/orders/${id}/end`, { body: { status } }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <div className="row">
        {canOrder && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('New infusion order')}</button>}
        {canManage && <CsvImport path="/api/pumps/events/import" label="Read pump events" hint="One line per event: serial,time,event (start, pause, stop, complete, rate, alarm),rate mL/h,volume infused mL,message." onDone={(r) => { setImported(r); setMsg(tx('{0} event(s) read; {1} rate difference(s).', String(r.read), String(r.mismatches))); load(); }} />}
      </div>
      <Note error={error} msg={msg} />
      <Problems r={imported} />
      {rows && <Table label="Infusions" heads={['Order', 'Patient', 'Drug', 'Dose', 'Rate', 'Pump', 'Status', 'Action']} empty={rows.length === 0}>
        {rows.map(({ order: o, unitText, status, patient }) => <tr key={o.id}>
          <td>{o.number}</td><td>{patient}</td><td>{o.drug} <span className="small muted">{o.concentrationText}</span>{o.limitWarning && <div className="small"><span className="badge warn">{tx('Past soft limit')}</span> {o.overrideReason}</div>}</td>
          <td>{o.dose} {unitText}{o.weightKg ? ` · ${o.weightKg} kg` : ''}</td><td>{o.rateMlPerHour} mL/h</td><td>{o.pumpSerial ?? '—'}</td><td>{tx(status)}</td>
          <td className="row">
            {canRun && status === 'Ordered' && <button className="btn btn-light" onClick={() => setSending(o)}>{tx('Send to pump')}</button>}
            {canRun && ['Sent', 'Running', 'Paused'].includes(status) && <button className="btn btn-light" onClick={() => end(o.id, 'Stopped')}>{tx('Stop infusion')}</button>}
            {canRun && status === 'Ordered' && <button className="btn btn-light" onClick={() => end(o.id, 'Cancelled')}>{tx('Cancel order')}</button>}
            <button className="btn btn-light" onClick={() => api(`/api/pumps/orders/${o.id}/events`).then((ev) => setEvents({ o, ev }))}>{tx('Events')}</button>
          </td></tr>)}
      </Table>}
      {adding && <NewInfusion onClose={() => setAdding(false)} onDone={(n) => { setAdding(false); setMsg(tx('Order {0} made.', n)); load(); }} />}
      {sending && <SendToPump order={sending} onClose={() => setSending(null)} onDone={() => { setSending(null); load(); }} />}
      {events && <Modal title={`${tx('Pump events')} – ${events.o.number}`} onClose={() => setEvents(null)} wide>
        <Table label="Pump events" heads={['Time', 'Event', 'Rate', 'Volume', 'Message']} empty={events.ev.length === 0}>
          {events.ev.map((e: any) => <tr key={e.id}><td>{nzDateTime(e.at)}</td><td>{e.kind}{e.mismatch && <> <span className="badge warn">{tx('Differs from order')}</span></>}</td><td>{e.rate ?? '—'}</td><td>{e.volumeInfused ?? '—'}</td><td>{e.message}</td></tr>)}
        </Table>
      </Modal>}
    </div>
  );
}

function NewInfusion({ onClose, onDone }: { onClose: () => void; onDone: (number: string) => void }) {
  const [lib, setLib] = useState<any[]>([]);
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ drugId: '', dose: '', weightKg: '', volumeMl: '50', ward: '', overrideReason: '', checkedBy: '' });
  const [check, setCheck] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/pumps/library').then((l) => { setLib(l); if (l[0]) setF((x) => ({ ...x, drugId: l[0].id })); }).catch((e) => setError(errText(e))); }, []);
  const drug = lib.find((d) => d.id === f.drugId);
  useEffect(() => {
    // Half-typed or wrong doses ("0.", words) are not sent for checking; saving explains what is wrong.
    if (!f.drugId || !(Number(f.dose) > 0)) { setCheck(null); return; }
    api('/api/pumps/orders/check', { body: { drugId: f.drugId, dose: Number(f.dose), weightKg: num(f.weightKg) } }).then(setCheck).catch(() => setCheck(null));
  }, [f.drugId, f.dose, f.weightKg]);
  const save = async () => {
    setError(null);
    try {
      const r = await api<any>('/api/pumps/orders', { body: { patientId: patient?.id, drugId: f.drugId, dose: Number(f.dose), weightKg: num(f.weightKg), volumeMl: Number(f.volumeMl), ward: f.ward, overrideReason: f.overrideReason || null, checkedBy: f.checkedBy || null } });
      onDone(r.number);
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('New infusion order')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <label>{tx('Drug')}<select value={f.drugId} onChange={(e) => setF({ ...f, drugId: e.target.value })}>{lib.map((d) => <option key={d.id} value={d.id}>{d.drug} – {d.concentrationText} ({d.careArea})</option>)}</select></label>
        <div className="row">
          <label>{tx('Dose')} ({drug?.unitText})<input inputMode="decimal" value={f.dose} onChange={(e) => setF({ ...f, dose: e.target.value })} /></label>
          {drug?.needsWeight && <label>{tx('Weight (kg)')}<input inputMode="decimal" value={f.weightKg} onChange={(e) => setF({ ...f, weightKg: e.target.value })} /></label>}
          <label>{tx('Volume (mL)')}<input inputMode="decimal" value={f.volumeMl} onChange={(e) => setF({ ...f, volumeMl: e.target.value })} /></label>
          <label>{tx('Ward')}<input value={f.ward} onChange={(e) => setF({ ...f, ward: e.target.value })} maxLength={100} /></label>
        </div>
        {drug && <p className="small muted">{tx('Limits')}: {tx('soft')} {drug.softMin ?? '—'}–{drug.softMax ?? '—'}, {tx('hard')} {drug.hardMin ?? '—'}–{drug.hardMax ?? '—'} {drug.unitText}</p>}
        {check && <div className="stat-row" role="status"><div className="stat"><strong>{check.rate ?? '—'}</strong> mL/h</div>{check.warning && <span className="badge warn">{check.warning}</span>}</div>}
        {check?.errors?.length > 0 && <div className="error" role="alert">{check.errors.join(' ')}</div>}
        {check?.warning && <div className="row">
          <label className="grow">{tx('Reason for going past the soft limit')}<input value={f.overrideReason} onChange={(e) => setF({ ...f, overrideReason: e.target.value })} maxLength={500} /></label>
          <label>{tx('Second check by (user name)')}<input value={f.checkedBy} onChange={(e) => setF({ ...f, checkedBy: e.target.value })} maxLength={100} /></label>
        </div>}
        <Note error={error} />
        <Buttons ok={save} label="Order infusion" onClose={onClose} disabled={!patient} />
      </div>
    </Modal>
  );
}

function SendToPump({ order, onClose, onDone }: { order: any; onClose: () => void; onDone: () => void }) {
  const [serial, setSerial] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const send = async () => { setError(null); try { const r = await api<any>(`/api/pumps/orders/${order.id}/send`, { body: { serial } }); setMessage(r.message); } catch (e) { setError(errText(e)); } };
  const file = () => {
    const a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([message ?? ''], { type: 'text/plain' }));
    a.download = `${order.number}.hl7`; a.click(); URL.revokeObjectURL(a.href);
  };
  return (
    <Modal title={`${tx('Send to pump')} – ${order.number}`} onClose={message ? onDone : onClose} wide>
      <div className="stack">
        {!message && <><label>{tx('Scan or type the pump serial number')}<input value={serial} onChange={(e) => setSerial(e.target.value)} maxLength={100} autoFocus /></label>
          <Note error={error} />
          <Buttons ok={send} label="Send" onClose={onClose} disabled={!serial.trim()} /></>}
        {message && <>
          <p role="status" className="ok-text">{tx('Sent to {0}. Check the pump screen matches the order before starting.', serial)}</p>
          <label>{tx('Programming message (HL7)')}<textarea rows={8} readOnly value={message.split('\r').join('\n')} /></label>
          <div className="row"><button className="btn btn-light" onClick={file}>{tx('Save as file')}</button><button className="btn btn-primary" onClick={onDone}>{tx('Close')}</button></div>
        </>}
      </div>
    </Modal>
  );
}

function PumpLibrary({ canManage }: { canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [imported, setImported] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/pumps/library?all=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <div className="stack">
      {canManage && <div className="row">
        <button className="btn btn-primary" onClick={() => setEdit({ drug: '', careArea: '', concentration: '', concentrationText: '', unit: 'MlPerHour', softMin: '', softMax: '', hardMin: '', hardMax: '', isActive: true })}>{tx('Add drug')}</button>
        <CsvImport path="/api/pumps/library/import" label="Import drug library" hint="drug,care area,concentration per mL,concentration text,unit (mL/h, mcg/kg/min, mg/h, units/h, mcg/min, mg/kg/h),soft min,soft max,hard min,hard max" onDone={(r) => { setImported(r); load(); }} />
      </div>}
      <Note error={error} />
      <Problems r={imported} />
      {rows && <Table label="Drug library" heads={['Drug', 'Care area', 'Concentration', 'Unit', 'Soft limits', 'Hard limits', 'Active', 'Action']} empty={rows.length === 0}>
        {rows.map((d) => <tr key={d.id}><td>{d.drug}</td><td>{d.careArea}</td><td>{d.concentrationText}</td><td>{d.unitText}</td><td>{d.softMin ?? '—'}–{d.softMax ?? '—'}</td><td>{d.hardMin ?? '—'}–{d.hardMax ?? '—'}</td><td>{d.isActive ? tx('Yes') : tx('No')}</td>
          <td>{canManage && <button className="btn btn-light" onClick={() => setEdit({ ...d, concentration: String(d.concentration), softMin: d.softMin ?? '', softMax: d.softMax ?? '', hardMin: d.hardMin ?? '', hardMax: d.hardMax ?? '' })}>{tx('Edit')}</button>}</td></tr>)}
      </Table>}
      {edit && <DrugForm d={edit} onClose={() => setEdit(null)} onDone={() => { setEdit(null); load(); }} />}
    </div>
  );
}

function DrugForm({ d, onClose, onDone }: { d: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState(d);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/pumps/library', { body: { id: f.id ?? null, drug: f.drug, careArea: f.careArea, concentration: Number(f.concentration || 0), concentrationText: f.concentrationText, unit: f.unit, softMin: num(String(f.softMin)), softMax: num(String(f.softMax)), hardMin: num(String(f.hardMin)), hardMax: num(String(f.hardMax)), isActive: f.isActive } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const box = (k: string, label: string) => <label>{tx(label)}<input value={f[k]} onChange={(e) => setF({ ...f, [k]: e.target.value })} maxLength={100} /></label>;
  return (
    <Modal title={tx(d.id ? 'Edit drug' : 'Add drug')} onClose={onClose} wide>
      <div className="stack">
        <div className="row">{box('drug', 'Drug')}{box('careArea', 'Care area')}</div>
        <div className="row">{box('concentration', 'Concentration per mL')}{box('concentrationText', 'Concentration as written')}
          <label>{tx('Dose unit')}<select value={f.unit} onChange={(e) => setF({ ...f, unit: e.target.value })}>{units.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label></div>
        <div className="row">{box('softMin', 'Soft minimum')}{box('softMax', 'Soft maximum')}{box('hardMin', 'Hard minimum')}{box('hardMax', 'Hard maximum')}</div>
        <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} /> {tx('In use')}</label>
        <Note error={error} />
        <Buttons ok={save} label="Save drug" onClose={onClose} />
      </div>
    </Modal>
  );
}

function PumpDevices({ canManage }: { canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/pumps/devices').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => { setError(null); try { await api('/api/pumps/devices', { body: { ...edit, id: edit.id ?? null } }); setEdit(null); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      {canManage && <div><button className="btn btn-primary" onClick={() => setEdit({ serial: '', model: '', ward: '', bed: '', isActive: true })}>{tx('Add pump')}</button></div>}
      <Note error={error} />
      {rows && <Table label="Pumps" heads={['Serial', 'Model', 'Ward', 'Bed', 'Last seen', 'Action']} empty={rows.length === 0}>
        {rows.map((p) => <tr key={p.id}><td>{p.serial}</td><td>{p.model}</td><td>{p.ward}</td><td>{p.bed}</td><td>{p.lastSeenAt ? nzDateTime(p.lastSeenAt) : '—'}</td><td>{canManage && <button className="btn btn-light" onClick={() => setEdit({ ...p, bed: p.bed ?? '' })}>{tx('Edit')}</button>}</td></tr>)}
      </Table>}
      {edit && <Modal title={tx(edit.id ? 'Edit pump' : 'Add pump')} onClose={() => setEdit(null)}>
        <div className="stack">
          {(['serial', 'model', 'ward', 'bed'] as const).map((k) => <label key={k}>{tx({ serial: 'Serial number', model: 'Model', ward: 'Ward', bed: 'Bed' }[k])}<input value={edit[k]} onChange={(e) => setEdit({ ...edit, [k]: e.target.value })} maxLength={100} /></label>)}
          <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /> {tx('In use')}</label>
          <Note error={error} />
          <Buttons ok={save} label="Save pump" onClose={() => setEdit(null)} />
        </div>
      </Modal>}
    </div>
  );
}

// ================================================================== alarm routing
const sources: [string, string][] = [['NurseCall', 'Nurse call'], ['Pump', 'Pump'], ['Monitor', 'Monitor'], ['Bed', 'Bed'], ['Other', 'Other']];

export function Alarms() {
  const { can } = useSession();
  const [tab, setTab] = useState(can(Perm.AlmMine) ? 'mine' : 'board');
  const tabs: [string, string][] = [];
  if (can(Perm.AlmMine)) tabs.push(['mine', 'My alarms']);
  if (can(Perm.AlmBoard)) tabs.push(['board', 'Ward board'], ['stats', 'Report']);
  tabs.push(['rules', 'Routing rules']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Alarms')}</h1><p className="muted">{tx('Alarms from nurse call, pumps and monitors go to the right person by ward and priority. If nobody answers in time they move to the next person.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'mine' && <AlarmList path="/api/alarms/mine" label="My alarms" />}
      {tab === 'board' && <AlarmBoard />}
      {tab === 'stats' && <AlarmStats />}
      {tab === 'rules' && <AlarmRules canManage={can(Perm.AlmManage)} />}
    </div>
  );
}

function AlarmList({ path, label, refreshKey }: { path: string; label: string; refreshKey?: number }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(path).then(setRows).catch((e) => setError(errText(e))); }, [path]);
  useEffect(() => { load(); const t = window.setInterval(load, 15000); return () => window.clearInterval(t); }, [load, refreshKey]);
  const act = async (id: string, what: 'ack' | 'clear') => { setError(null); try { await api(`/api/alarms/${id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <Note error={error} />
      {rows && <Table label={label} heads={['Alarm', 'Priority', 'Where', 'What', 'Patient', 'Raised', 'Sent to', 'Status', 'Action']} empty={rows.length === 0}>
        {rows.map((a) => <tr key={a.id}>
          <td>{a.number}</td><td><span className={a.priority === 'High' ? 'badge warn' : 'badge'}>{tx(a.priority)}</span></td><td>{a.ward}{a.bed && a.bed !== a.ward ? ` · ${a.bed}` : ''}</td>
          <td>{tx(sources.find(([k]) => k === a.source)?.[1] ?? a.source)}: {a.type}{a.message && <div className="small muted">{a.message}</div>}</td><td>{a.patient ?? '—'}</td><td>{nzDateTime(a.raisedAt)}</td>
          <td>{a.sentTo ?? '—'}{a.level > 1 ? ` (${tx('level')} ${a.level})` : ''}</td><td>{tx(a.status === 'NoRoute' ? 'No route' : a.status)}</td>
          <td className="row">{['Sent', 'Escalated', 'NoRoute'].includes(a.status) && <button className="btn btn-primary" onClick={() => act(a.id, 'ack')}>{tx('Acknowledge')}</button>}
            {a.status !== 'Cleared' && <button className="btn btn-light" onClick={() => act(a.id, 'clear')}>{tx('Clear alarm')}</button>}</td>
        </tr>)}
      </Table>}
    </div>
  );
}

function AlarmBoard() {
  const { can } = useSession();
  const [ward, setWard] = useState('');
  const [all, setAll] = useState(false);
  const [key, setKey] = useState(0);
  const [imported, setImported] = useState<any>(null);
  const q = new URLSearchParams({ ...(ward.trim() ? { ward: ward.trim() } : {}), all: String(all) });
  return (
    <div className="stack">
      <div className="row">
        <label>{tx('Ward')}<input value={ward} onChange={(e) => setWard(e.target.value)} maxLength={100} placeholder={tx('All wards')} /></label>
        <label className="check"><input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} /> {tx('Include answered (last 24 hours)')}</label>
        {can(Perm.AlmManage) && <CsvImport path="/api/alarms/import" label="Read alarm file" hint="source (nursecall, pump, monitor, bed, other),type,ward,bed,device,message,priority (high, medium, low)" onDone={(r) => { setImported(r); setKey((k) => k + 1); }} />}
      </div>
      <Problems r={imported} />
      <AlarmList path={`/api/alarms/board?${q}`} label="Ward alarm board" refreshKey={key} />
    </div>
  );
}

function AlarmStats() {
  const [from, setFrom] = useState(() => { const d = new Date(`${todayIso()}T12:00:00Z`); d.setUTCDate(d.getUTCDate() - 7); return d.toISOString().slice(0, 10); });
  const [to, setTo] = useState(todayIso);
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>(`/api/alarms/stats?from=${from}&to=${to}`).then(setRows).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <div className="stack">
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label></div>
      <Note error={error} />
      {rows && <Table label="Alarm report" heads={['Priority', 'Alarms', 'Escalated', 'No route', 'Median time to answer']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.priority}><td>{tx(r.priority)}</td><td>{r.alarms}</td><td>{r.escalated}</td><td>{r.noRoute}</td><td>{r.medianSecondsToAnswer == null ? '—' : `${r.medianSecondsToAnswer} s`}</td></tr>)}
      </Table>}
    </div>
  );
}

function AlarmRules({ canManage }: { canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/alarms/rules').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => {
    setError(null);
    try { await api('/api/alarms/rules', { body: { ...edit, id: edit.id ?? null, typeContains: edit.typeContains || null, ward: edit.ward || null, second: edit.second || null, third: edit.third || null, escalateAfterSeconds: Number(edit.escalateAfterSeconds) } }); setEdit(null); load(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      {canManage && <div><button className="btn btn-primary" onClick={() => setEdit({ name: '', source: 'NurseCall', typeContains: '', ward: '', priority: 'Medium', first: 'Nurse', second: '', third: '', escalateAfterSeconds: 60, isActive: true })}>{tx('Add rule')}</button></div>}
      <Note error={error} />
      {rows && <Table label="Routing rules" heads={['Rule', 'Source', 'Alarm type', 'Ward', 'Priority', 'First', 'Then', 'After', 'Action']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.id}><td>{r.name}{!r.isActive && ` (${tx('off')})`}</td><td>{tx(sources.find(([k]) => k === r.source)?.[1] ?? r.source)}</td><td>{r.typeContains ?? tx('Any')}</td><td>{r.ward ?? tx('Every ward')}</td><td>{tx(r.priority)}</td>
          <td>{r.first}</td><td>{[r.second, r.third].filter(Boolean).join(' → ') || '—'}</td><td>{r.escalateAfterSeconds} s</td>
          <td>{canManage && <button className="btn btn-light" onClick={() => setEdit({ ...r, typeContains: r.typeContains ?? '', ward: r.ward ?? '', second: r.second ?? '', third: r.third ?? '' })}>{tx('Edit')}</button>}</td></tr>)}
      </Table>}
      {edit && <Modal title={tx(edit.id ? 'Edit rule' : 'Add rule')} onClose={() => setEdit(null)} wide>
        <div className="stack">
          <label>{tx('Rule name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} maxLength={100} /></label>
          <div className="row">
            <label>{tx('Source')}<select value={edit.source} onChange={(e) => setEdit({ ...edit, source: e.target.value })}>{sources.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
            <label>{tx('Alarm type contains')}<input value={edit.typeContains} onChange={(e) => setEdit({ ...edit, typeContains: e.target.value })} maxLength={100} placeholder={tx('Any')} /></label>
            <label>{tx('Ward')}<input value={edit.ward} onChange={(e) => setEdit({ ...edit, ward: e.target.value })} maxLength={100} placeholder={tx('Every ward')} /></label>
            <label>{tx('Priority')}<select value={edit.priority} onChange={(e) => setEdit({ ...edit, priority: e.target.value })}>{['High', 'Medium', 'Low'].map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
          </div>
          <p className="small muted">{tx('Send to a role (for example Nurse) or one person as user:name.')}</p>
          <div className="row">
            <label>{tx('First')}<input value={edit.first} onChange={(e) => setEdit({ ...edit, first: e.target.value })} maxLength={100} /></label>
            <label>{tx('Second')}<input value={edit.second} onChange={(e) => setEdit({ ...edit, second: e.target.value })} maxLength={100} /></label>
            <label>{tx('Third')}<input value={edit.third} onChange={(e) => setEdit({ ...edit, third: e.target.value })} maxLength={100} /></label>
            <label>{tx('Move on after (seconds)')}<input inputMode="numeric" value={edit.escalateAfterSeconds} onChange={(e) => setEdit({ ...edit, escalateAfterSeconds: e.target.value })} /></label>
          </div>
          <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /> {tx('In use')}</label>
          <Note error={error} />
          <Buttons ok={save} label="Save rule" onClose={() => setEdit(null)} />
        </div>
      </Modal>}
    </div>
  );
}

// ================================================================== dispensing cabinets
const actions: [string, string][] = [['Remove', 'Remove'], ['Return', 'Return'], ['Waste', 'Waste'], ['Refill', 'Refill'], ['Count', 'Count']];

export function Cabinets() {
  const { can } = useSession();
  const [tab, setTab] = useState('cabinets');
  const tabs: [string, string][] = [['cabinets', 'Cabinets'], ['refill', 'Refill list']];
  if (can(Perm.AdcManage)) tabs.push(['review', 'To review']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Dispensing cabinets')}</h1><p className="muted">{tx('Ward cabinets and pharmacy robots: stock by pocket, removals for a patient, witnessed waste of controlled drugs, overrides and counts for pharmacy to review.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'cabinets' && <CabinetList canUse={can(Perm.AdcUse)} canManage={can(Perm.AdcManage)} />}
      {tab === 'refill' && <RefillList />}
      {tab === 'review' && <CabinetReview />}
    </div>
  );
}

function CabinetList({ canUse, canManage }: { canUse: boolean; canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [cab, setCab] = useState<any>(null);
  const [edit, setEdit] = useState<any>(null);
  const [imported, setImported] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/cabinets').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => { setError(null); try { await api('/api/cabinets', { body: { ...edit, id: edit.id ?? null } }); setEdit(null); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      {canManage && <div className="row">
        <button className="btn btn-primary" onClick={() => setEdit({ name: '', ward: '', vendor: 'Omnicell', isRobot: false, isActive: true })}>{tx('Add cabinet')}</button>
        <CsvImport path="/api/cabinets/import" label="Read cabinet file" hint="reference,time,cabinet,pocket,action (remove, return, waste, refill, count),quantity,patient MRN or NHI,user,witness,override (yes/no),reason,counted. Lines already read are skipped." onDone={(r) => { setImported(r); setMsg(tx('{0} read, {1} already read.', String(r.read), String(r.skipped))); load(); }} />
        <ExportButton label={tx('Patient list for cabinets')} path="/api/cabinets/profile" body={{}} />
      </div>}
      <Note error={error} msg={msg} />
      <Problems r={imported} />
      {rows && <Table label="Cabinets" heads={['Cabinet', 'Ward', 'Make', 'Last file', 'Action']} empty={rows.length === 0}>
        {rows.map((c) => <tr key={c.id}><td>{c.name}{c.isRobot ? ` (${tx('robot')})` : ''}</td><td>{c.ward}</td><td>{c.vendor}</td><td>{c.lastFileAt ? nzDateTime(c.lastFileAt) : '—'}</td>
          <td className="row"><button className="btn btn-light" onClick={() => setCab(c)}>{tx('Open')}</button>{canManage && <button className="btn btn-light" onClick={() => setEdit(c)}>{tx('Edit')}</button>}</td></tr>)}
      </Table>}
      {cab && <CabinetDetail cab={cab} canUse={canUse} canManage={canManage} onClose={() => setCab(null)} />}
      {edit && <Modal title={tx(edit.id ? 'Edit cabinet' : 'Add cabinet')} onClose={() => setEdit(null)}>
        <div className="stack">
          <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} maxLength={100} /></label>
          <label>{tx('Ward')}<input value={edit.ward} onChange={(e) => setEdit({ ...edit, ward: e.target.value })} maxLength={100} /></label>
          <label>{tx('Make')}<select value={edit.vendor} onChange={(e) => setEdit({ ...edit, vendor: e.target.value })}>{['Omnicell', 'Pyxis', 'Swisslog', 'Other'].map((v) => <option key={v} value={v}>{v}</option>)}</select></label>
          <label className="check"><input type="checkbox" checked={edit.isRobot} onChange={(e) => setEdit({ ...edit, isRobot: e.target.checked })} /> {tx('Pharmacy robot')}</label>
          <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /> {tx('In use')}</label>
          <Note error={error} />
          <Buttons ok={save} label="Save cabinet" onClose={() => setEdit(null)} />
        </div>
      </Modal>}
    </div>
  );
}

function CabinetDetail({ cab, canUse, canManage, onClose }: { cab: any; canUse: boolean; canManage: boolean; onClose: () => void }) {
  const [pockets, setPockets] = useState<any[] | null>(null);
  const [history, setHistory] = useState<any[] | null>(null);
  const [use, setUse] = useState<any>(null);
  const [pocket, setPocket] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<any[]>(`/api/cabinets/${cab.id}/pockets`).then(setPockets).catch((e) => setError(errText(e)));
    api<any[]>(`/api/cabinets/${cab.id}/history`).then(setHistory).catch((e) => setError(errText(e)));
  }, [cab.id]);
  useEffect(load, [load]);
  const savePocket = async () => { setError(null); try { await api('/api/cabinets/pockets', { body: { ...pocket, id: pocket.id ?? null, cabinetId: cab.id, par: Number(pocket.par), stock: Number(pocket.stock) } }); setPocket(null); load(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={`${cab.name} – ${cab.ward}`} onClose={onClose} wide>
      <div className="stack">
        {canManage && <div><button className="btn btn-light" onClick={() => setPocket({ pocket: '', medicine: '', controlled: false, par: 10, stock: 0 })}>{tx('Add pocket')}</button></div>}
        <Note error={error} />
        {pockets && <Table label="Pockets" heads={['Pocket', 'Medicine', 'Stock', 'Par', 'Action']} empty={pockets.length === 0}>
          {pockets.map((p) => <tr key={p.id}><td>{p.pocket}</td><td>{p.medicine}{p.controlled && <> <span className="badge warn">{tx('Controlled')}</span></>}</td><td>{p.stock}{p.stock < p.par && <> <span className="badge">{tx('Low')}</span></>}</td><td>{p.par}</td>
            <td className="row">{canUse && <button className="btn btn-light" onClick={() => setUse(p)}>{tx('Use pocket')}</button>}{canManage && <button className="btn btn-light" onClick={() => setPocket(p)}>{tx('Edit')}</button>}</td></tr>)}
        </Table>}
        {history && <Table label="Cabinet history" heads={['Time', 'Action', 'Qty', 'Patient', 'By', 'Notes']} empty={history.length === 0}>
          {history.slice(0, 50).map((h) => <tr key={h.tx.id}><td>{nzDateTime(h.tx.at)}</td><td>{tx(h.action)}{h.tx.override && <> <span className="badge warn">{tx('Override')}</span></>}</td><td>{h.action === 'Count' ? `${h.tx.counted} / ${h.tx.expected}` : h.tx.quantity}</td><td>{h.patient ?? '—'}</td><td>{h.tx.by}{h.tx.witness ? ` + ${h.tx.witness}` : ''}</td><td>{h.tx.overrideReason ?? h.tx.reviewNote ?? ''}</td></tr>)}
        </Table>}
        {use && <CabinetUseForm pocket={use} onClose={() => setUse(null)} onDone={() => { setUse(null); load(); }} />}
        {pocket && <div className="card stack" aria-label={tx('Pocket')}>
          <div className="row">
            <label>{tx('Pocket')}<input value={pocket.pocket} onChange={(e) => setPocket({ ...pocket, pocket: e.target.value })} maxLength={20} /></label>
            <label className="grow">{tx('Medicine')}<input value={pocket.medicine} onChange={(e) => setPocket({ ...pocket, medicine: e.target.value })} maxLength={150} /></label>
            <label>{tx('Par')}<input inputMode="numeric" value={pocket.par} onChange={(e) => setPocket({ ...pocket, par: e.target.value })} /></label>
            {!pocket.id && <label>{tx('Stock now')}<input inputMode="numeric" value={pocket.stock} onChange={(e) => setPocket({ ...pocket, stock: e.target.value })} /></label>}
          </div>
          <label className="check"><input type="checkbox" checked={pocket.controlled} onChange={(e) => setPocket({ ...pocket, controlled: e.target.checked })} /> {tx('Controlled drug')}</label>
          <Buttons ok={savePocket} label="Save pocket" onClose={() => setPocket(null)} />
        </div>}
      </div>
    </Modal>
  );
}

function CabinetUseForm({ pocket, onClose, onDone }: { pocket: any; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ action: 'Remove', quantity: '1', override: false, overrideReason: '', witness: '', counted: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/cabinets/use', { body: { pocketId: pocket.id, action: f.action, quantity: Number(f.quantity || 0), patientId: patient?.id ?? null, override: f.override, overrideReason: f.overrideReason || null, witness: f.witness || null, counted: num(f.counted) } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="card stack" aria-label={tx('Use pocket')}>
      <h3>{pocket.pocket} – {pocket.medicine}</h3>
      <div className="row">
        <label>{tx('Action')}<select value={f.action} onChange={(e) => setF({ ...f, action: e.target.value })}>{actions.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        {f.action !== 'Count' ? <label>{tx('Quantity')}<input inputMode="numeric" value={f.quantity} onChange={(e) => setF({ ...f, quantity: e.target.value })} /></label>
          : <label>{tx('Number counted')}<input inputMode="numeric" value={f.counted} onChange={(e) => setF({ ...f, counted: e.target.value })} /></label>}
        {f.action === 'Waste' && pocket.controlled && <label>{tx('Witness (user name)')}<input value={f.witness} onChange={(e) => setF({ ...f, witness: e.target.value })} maxLength={100} /></label>}
      </div>
      {['Remove', 'Return', 'Waste'].includes(f.action) && <PatientPicker value={patient} onChange={setPatient} />}
      {f.action === 'Remove' && <label className="check"><input type="checkbox" checked={f.override} onChange={(e) => setF({ ...f, override: e.target.checked })} /> {tx('Override (pharmacy has not checked the order)')}</label>}
      {f.override && f.action === 'Remove' && <label>{tx('Reason for the override')}<input value={f.overrideReason} onChange={(e) => setF({ ...f, overrideReason: e.target.value })} maxLength={500} /></label>}
      <Note error={error} />
      <Buttons ok={save} label="Record" onClose={onClose} />
    </div>
  );
}

function RefillList() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [cabs, setCabs] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<any[]>('/api/cabinets').then((c) => setCabs(Object.fromEntries(c.map((x) => [x.id, x.name])))).catch((e) => setError(errText(e)));
    api<any[]>('/api/cabinets/refill').then(setRows).catch((e) => setError(errText(e)));
  }, []);
  return (
    <div className="stack">
      <Note error={error} />
      {rows && <Table label="Refill list" heads={['Cabinet', 'Pocket', 'Medicine', 'Stock', 'Par', 'To fill']} empty={rows.length === 0}>
        {rows.map((p) => <tr key={p.id}><td>{cabs[p.cabinetId]}</td><td>{p.pocket}</td><td>{p.medicine}</td><td>{p.stock}</td><td>{p.par}</td><td>{p.par - p.stock}</td></tr>)}
      </Table>}
    </div>
  );
}

function CabinetReview() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [notes, setNotes] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/cabinets/exceptions').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const review = async (id: string) => { setError(null); try { await api(`/api/cabinets/transactions/${id}/review`, { body: { note: notes[id] ?? '' } }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <Note error={error} />
      {rows && <Table label="To review" heads={['Time', 'What', 'Cabinet', 'Medicine', 'Patient', 'By', 'Details', 'Finding']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.tx.id}><td>{nzDateTime(r.tx.at)}</td><td>{tx(r.kind)}</td><td>{r.cabinet} {r.pocket}</td><td>{r.medicine}</td><td>{r.patient ?? '—'}</td><td>{r.tx.by}</td>
          <td>{r.tx.override ? r.tx.overrideReason : `${tx('counted')} ${r.tx.counted}, ${tx('expected')} ${r.tx.expected}`}</td>
          <td className="row"><input aria-label={tx('Finding')} value={notes[r.tx.id] ?? ''} onChange={(e) => setNotes({ ...notes, [r.tx.id]: e.target.value })} maxLength={500} /><button className="btn btn-light" onClick={() => review(r.tx.id)}>{tx('Mark reviewed')}</button></td></tr>)}
      </Table>}
    </div>
  );
}
