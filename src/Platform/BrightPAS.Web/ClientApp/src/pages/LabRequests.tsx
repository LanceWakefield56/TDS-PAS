import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router';
import { api, errText, fileToText, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

type Item = { section: string; code: string; name: string; tube: string };
type CopyTo = { name: string; hpi: string | null; practice: string | null; edi: string | null };
type Dest = { id: string; code: string; name: string; kind: string; folder: string | null; receivingApp: string | null; receivingFacility: string | null; ackFolder: string | null; isActive: boolean };
type Sheet = { id: string; name: string; destinationId: string | null; items: Item[]; isActive: boolean; importedFrom: string | null; updatedAt: string };
type Settings = { facility: string; defaultDestinationId: string | null; makeDaysAhead: number; copiesFolder: string | null };
type Meta = { settings: Settings; destinations: Dest[]; sheets: Sheet[]; standard: Item[]; printers: { id: string; name: string; isDefault: boolean; here?: boolean; language: string }[]; priorities: string[]; fundings: string[]; kinds: string[] };
type Row = { id: string; number: string; patientId: string; patient: string; nhi: string | null; dateOfBirth: string | null; destination: string | null; kind: string; tests: Item[]; tubes: { tube: string; codes: string[] }[];
  priority: string; fasting: boolean; funding: string; accClaim: string | null; insurerRef: string | null; clinicalNotes: string | null; requesterName: string; requesterHpi: string | null; copies: CopyTo[];
  status: string; createdAt: string; createdBy: string; sentAt: string | null; sentFile: string | null; standing: boolean; cancelReason: string | null;
  ack: string; ackAt: string | null; ackText: string | null };
type Standing = { id: string; patientId: string; patient: string; nhi: string | null; mobile: string | null; title: string; tests: Item[]; everyDays: number; remaining: number; nextDue: string; endsOn: string | null; reason: string | null; active: boolean; due: boolean; overdue: boolean; lastMade: string | null };
type Copy = { id: string; requestNumber: string; reportId: string; toName: string; toHpi: string | null; toEdi: string | null; status: string; createdAt: string; sentAt: string | null; fileName: string | null };
type Result = { reportId: string; test: string; laboratory: string; collectedAt: string | null; reportedAt: string | null; status: string; abnormal: boolean; released: boolean; releasedAt: string | null; note: string | null;
  lines: { name: string; value: string; units: string | null; range: string | null; flag: string | null }[] };

const fundingLabel: Record<string, string> = { Public: 'Publicly funded', Private: 'Private – patient pays', Acc: 'ACC', Insurer: 'Health insurer', Overseas: 'Overseas visitor (not eligible)' };
const kindLabel: Record<string, string> = { Print: 'Printed form', Hl7File: 'HL7 order file', HealthLink: 'HealthLink outbox', OwnLab: 'Our own laboratory (LIS)' };
const ackLabel: Record<string, string> = { Accepted: 'Laboratory accepted the order', Rejected: 'Laboratory rejected the order', Error: 'Laboratory reported an error' };
const statusLabel: Record<string, string> = { Ready: 'Ready to send', Sent: 'Sent', Resulted: 'Results back', Cancelled: 'Cancelled' };

/** Lab requests (0.80.0, ADR 0097): blood tests to any laboratory – form with barcode, tube labels, electronic orders, copies, release to patients, standing orders. */
export default function LabRequests() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['requests', 'Requests'], ['standing', 'Standing orders and recalls']];
  if (can(Perm.LreqRelease)) tabs.push(['results', 'Results for patients'], ['copies', 'Copies of results']);
  if (can(Perm.LreqManage)) tabs.push(['setup', 'Laboratories and sheets']);
  const tab = params.get('tab') ?? 'requests';
  const current = tabs.some(([k]) => k === tab) ? tab : 'requests';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/labrequests/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Lab requests')}</h1><p className="muted">{tx('Blood tests and other samples to any laboratory: the request form with a barcode, tube labels, electronic orders, copies of results and standing orders.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'requests' && <Requests meta={meta} />}
      {meta && current === 'standing' && <StandingOrders meta={meta} />}
      {current === 'results' && <Release />}
      {current === 'copies' && <Copies />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

function sheetFor(meta: Meta, sheetId: string): Item[] {
  return sheetId ? meta.sheets.find((s) => s.id === sheetId)?.items ?? [] : meta.standard;
}

function Requests({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const navigate = useNavigate();
  const [status, setStatus] = useState('');
  const [rows, setRows] = useState<Row[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [open, setOpen] = useState<Row | null>(null);
  const [cancel, setCancel] = useState<Row | null>(null);
  const load = useCallback(() => { setError(null); api<Row[]>(`/api/labrequests/requests${status ? `?status=${status}` : ''}`).then(setRows).catch((e) => setError(errText(e))); }, [status]);
  useEffect(load, [load]);
  const send = async (r: Row) => {
    setError(null); setMsg(null);
    try { await api(`/api/labrequests/requests/${r.id}/send`, { body: {} }); setMsg(`${r.number}: ${tx(r.kind === 'Print' ? 'marked as printed and given to the patient.' : 'sent.')}`); load(); } catch (e) { setError(errText(e)); }
  };
  const readAcks = async () => {
    setError(null); setMsg(null);
    try { const r = await api<{ read: number }>('/api/labrequests/acks/run', { body: {} }); setMsg(tx('{0} laboratory replies read.', String(r.read))); load(); } catch (e) { setError(errText(e)); }
  };
  const canResend = (r: Row) => r.status === 'Sent' && (r.ack === 'Rejected' || r.ack === 'Error');
  const labels = async (r: Row) => {
    setError(null); setMsg(null);
    const printer = meta.printers.find((p) => p.here) ?? meta.printers.find((p) => p.isDefault) ?? meta.printers[0];
    try {
      const s = await api<{ printed: boolean }>(`/api/labrequests/requests/${r.id}/labels`, { body: { printerId: printer?.id ?? null } });
      if (s.printed) setMsg(`${r.number}: ${tx('tube labels sent to')} ${printer?.name}.`);
      else navigate(`/labrequests/${r.id}/labels`);
    } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row">
          <label>{tx('Show')}<select value={status} onChange={(e) => setStatus(e.target.value)}><option value="">{tx('Last 30 days')}</option>{Object.keys(statusLabel).map((s) => <option key={s} value={s}>{tx(statusLabel[s])}</option>)}</select></label>
          {can(Perm.LreqRequest) && <button className="btn" onClick={() => setAdding(true)}>{tx('New lab request')}</button>}
          {can(Perm.LreqRequest) && meta.destinations.some((d) => d.ackFolder) && <button className="btn btn-light" onClick={readAcks}>{tx('Read laboratory replies now')}</button>}
        </div>
        {meta.destinations.length === 0 && <p className="small muted">{tx('No laboratory is set up yet – an administrator adds them under Laboratories and sheets.')}</p>}
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok-text" role="status">{msg}</p>}
      {rows && rows.length === 0 && <p className="muted">{tx('No lab requests.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Lab requests')}>
          <table className="results">
            <thead><tr><th>{tx('Request')}</th><th>{tx('Patient')}</th><th>{tx('Tests')}</th><th>{tx('Laboratory')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.id} className={r.priority === 'Urgent' && r.status === 'Ready' ? 'row-warn' : ''}>
                <td><strong>{r.number}</strong><div className="small muted">{nzDateTime(r.createdAt)}{r.standing ? ` · ${tx('standing order')}` : ''}</div>{r.priority === 'Urgent' && <span className="badge warn">{tx('Urgent')}</span>}</td>
                <td><strong>{r.patient}</strong><div className="small muted">{r.nhi ?? tx('no NHI')}</div></td>
                <td>{r.tests.map((t) => t.name).join(', ')}<div className="small muted">{tx(fundingLabel[r.funding] ?? r.funding)}{r.fasting ? ` · ${tx('fasting')}` : ''}</div></td>
                <td>{r.destination ?? '—'}<div className="small muted">{tx(kindLabel[r.kind] ?? r.kind)}</div></td>
                <td>{tx(statusLabel[r.status] ?? r.status)}{r.sentAt && <div className="small muted">{nzDateTime(r.sentAt)}</div>}{r.cancelReason && <div className="small muted">{r.cancelReason}</div>}
                  {r.ack !== 'None' && <div><span className={`badge ${r.ack === 'Accepted' ? 'ok' : 'warn'}`}>{tx(r.ack === 'Accepted' ? 'Accepted' : r.ack === 'Rejected' ? 'Rejected' : 'Error')}</span>{r.ackText && <div className="small muted">{r.ackText}</div>}</div>}</td>
                <td className="actions">
                  <button className="btn btn-link" onClick={() => setOpen(r)}>{tx('Open')}</button>
                  {can(Perm.LreqRequest) && r.status !== 'Cancelled' && <button className="btn btn-link" onClick={() => labels(r)}>{tx('Tube labels')}</button>}
                  {can(Perm.LreqRequest) && r.status === 'Ready' && <button className="btn btn-link" onClick={() => send(r)}>{r.kind === 'Print' ? tx('Mark printed') : tx('Send to lab')}</button>}
                  {can(Perm.LreqRequest) && canResend(r) && <button className="btn btn-link" onClick={() => send(r)}>{tx('Send again')}</button>}
                  {can(Perm.LreqRequest) && (r.status === 'Ready' || r.status === 'Sent') && <button className="btn btn-link" onClick={() => setCancel(r)}>{tx('Cancel request')}</button>}
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      )}
      {adding && <NewRequest meta={meta} onClose={() => setAdding(false)} onDone={(n) => { setAdding(false); setMsg(`${tx('Request')} ${n} ${tx('made. Print the form and tube labels, or send it to the laboratory.')}`); load(); }} />}
      {open && <RequestDetail row={open} onClose={() => setOpen(null)} />}
      {cancel && <CancelRequest row={cancel} onClose={() => setCancel(null)} onDone={() => { setCancel(null); load(); }} />}
    </div>
  );
}

function NewRequest({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: (number: string) => void }) {
  const { me } = useSession();
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [dest, setDest] = useState(meta.settings.defaultDestinationId ?? meta.destinations[0]?.id ?? '');
  const [sheetId, setSheetId] = useState(meta.sheets.find((s) => s.destinationId === (meta.settings.defaultDestinationId ?? ''))?.id ?? '');
  const [codes, setCodes] = useState<string[]>([]);
  const [priority, setPriority] = useState('Routine');
  const [fasting, setFasting] = useState(false);
  const [funding, setFunding] = useState('Public');
  const [acc, setAcc] = useState('');
  const [insurer, setInsurer] = useState('');
  const [notes, setNotes] = useState('');
  const [requester, setRequester] = useState<string>(me?.displayName ?? '');
  const [hpi, setHpi] = useState('');
  const [copyName, setCopyName] = useState('');
  const [copyHpi, setCopyHpi] = useState('');
  const [copyEdi, setCopyEdi] = useState('');
  const [error, setError] = useState<string | null>(null);
  const items = sheetFor(meta, sheetId);
  const sections = [...new Set(items.map((i) => i.section))];
  const toggle = (c: string) => setCodes((x) => x.includes(c) ? x.filter((y) => y !== c) : [...x, c]);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    const copies = copyName.trim() ? [{ name: copyName.trim(), hpi: copyHpi.trim() || null, practice: null, edi: copyEdi.trim() || null }] : [];
    try {
      const r = await api<{ number: string }>('/api/labrequests/requests', { body: { patientId: patient.id, destinationId: dest || null, sheetId: sheetId || null, codes, priority, fasting, funding,
        accClaim: acc || null, insurerRef: insurer || null, clinicalNotes: notes || null, requesterName: requester, requesterHpi: hpi || null, copies } });
      onDone(r.number);
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('New lab request')} onClose={onClose} wide>
      <PatientPicker value={patient} onChange={setPatient} />
      <div className="row">
        <label>{tx('Laboratory')}<select value={dest} onChange={(e) => setDest(e.target.value)}><option value="">{tx('Choose…')}</option>{meta.destinations.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label>
        <label>{tx('Request sheet')}<select value={sheetId} onChange={(e) => { setSheetId(e.target.value); setCodes([]); }}><option value="">{tx('Standard NZ community form')}</option>{meta.sheets.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
        <label>{tx('Urgency')}<select value={priority} onChange={(e) => setPriority(e.target.value)}>{meta.priorities.map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
      </div>
      <fieldset className="stack"><legend>{tx('Tests')}</legend>
        {sections.map((s) => (
          <div key={s}><strong className="small">{s}</strong>
            <div className="check-grid">{items.filter((i) => i.section === s).map((i) => <label key={i.code} className="check"><input type="checkbox" checked={codes.includes(i.code)} onChange={() => toggle(i.code)} />{' '}{i.name}<span className="small muted">{' '}{i.tube}</span></label>)}</div>
          </div>
        ))}
      </fieldset>
      <div className="row">
        <label>{tx('Who pays')}<select value={funding} onChange={(e) => setFunding(e.target.value)}>{meta.fundings.map((f) => <option key={f} value={f}>{tx(fundingLabel[f] ?? f)}</option>)}</select></label>
        {funding === 'Acc' && <label>{tx('ACC claim number')}<input value={acc} onChange={(e) => setAcc(e.target.value)} maxLength={12} /></label>}
        {funding === 'Insurer' && <label>{tx('Insurer approval number')}<input value={insurer} onChange={(e) => setInsurer(e.target.value)} maxLength={40} /></label>}
        <label className="check"><input type="checkbox" checked={fasting} onChange={(e) => setFasting(e.target.checked)} />{' '}{tx('Patient fasting')}</label>
      </div>
      <label>{tx('Clinical details')}<textarea value={notes} onChange={(e) => setNotes(e.target.value)} maxLength={1000} rows={2} /></label>
      <div className="row">
        <label>{tx('Requesting clinician')}<input value={requester} onChange={(e) => setRequester(e.target.value)} maxLength={150} /></label>
        <label>{tx('HPI number (CPN)')}<input value={hpi} onChange={(e) => setHpi(e.target.value.toUpperCase())} maxLength={5} placeholder="12ABC" /></label>
      </div>
      <div className="row">
        <label>{tx('Copy of results to (e.g. GP)')}<input value={copyName} onChange={(e) => setCopyName(e.target.value)} maxLength={150} /></label>
        <label>{tx('Their HPI number')}<input value={copyHpi} onChange={(e) => setCopyHpi(e.target.value.toUpperCase())} maxLength={5} /></label>
        <label>{tx('Their HealthLink EDI')}<input value={copyEdi} onChange={(e) => setCopyEdi(e.target.value)} maxLength={40} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Make request')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function RequestDetail({ row, onClose }: { row: Row; onClose: () => void }) {
  const { can } = useSession();
  return (
    <Modal title={`${row.number} – ${row.patient}`} onClose={onClose} wide>
      <dl className="facts">
        <dt>{tx('Laboratory')}</dt><dd>{row.destination ?? '—'} ({tx(kindLabel[row.kind] ?? row.kind)})</dd>
        <dt>{tx('Tests')}</dt><dd>{row.tests.map((t) => `${t.name} (${t.code})`).join(', ')}</dd>
        <dt>{tx('Tubes')}</dt><dd>{row.tubes.map((t) => `${t.tube}: ${t.codes.join(', ')}`).join(' · ')}</dd>
        <dt>{tx('Who pays')}</dt><dd>{tx(fundingLabel[row.funding] ?? row.funding)}{row.accClaim ? ` ${row.accClaim}` : ''}{row.insurerRef ? ` ${row.insurerRef}` : ''}</dd>
        <dt>{tx('Requested by')}</dt><dd>{row.requesterName}{row.requesterHpi ? ` (${row.requesterHpi})` : ''}</dd>
        {row.clinicalNotes && <><dt>{tx('Clinical details')}</dt><dd>{row.clinicalNotes}</dd></>}
        {row.copies.length > 0 && <><dt>{tx('Copies to')}</dt><dd>{row.copies.map((c) => c.name).join(', ')}</dd></>}
        {row.sentFile && <><dt>{tx('Order file')}</dt><dd>{row.sentFile}</dd></>}
        {row.ack !== 'None' && <><dt>{tx('Laboratory reply')}</dt><dd>{tx(ackLabel[row.ack] ?? row.ack)}{row.ackAt ? ` (${nzDateTime(row.ackAt)})` : ''}{row.ackText ? `: ${row.ackText}` : ''}</dd></>}
      </dl>
      {can(Perm.LreqRequest) && (row.kind === 'Hl7File' || row.kind === 'HealthLink') && <OrderPreview id={row.id} />}
      {can(Perm.LreqRequest) && <ExportButton label={tx('Download request form (PDF)')} path={`/api/labrequests/requests/${row.id}/form`} body={{}} formats={['pdf']} />}
      <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

type Check = { message: string; problems: string[]; warnings: string[] };
/** The HL7 order this request sends, checked against HISO 10008.2 (0.90). */
function OrderPreview({ id }: { id: string }) {
  const [c, setC] = useState<Check | null>(null);
  const [error, setError] = useState<string | null>(null);
  const check = async () => { setError(null); try { setC(await api<Check>(`/api/labrequests/requests/${id}/hl7`)); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <div className="row"><button className="btn btn-light" onClick={check}>{tx('Check the order message')}</button></div>
      {error && <div className="error" role="alert">{error}</div>}
      {c && <>
        {c.problems.length === 0 ? <p className="ok-text">{tx('The order passes the HISO 10008.2 checks BrightPAS can make.')}</p>
          : <div className="error" role="alert">{c.problems.join(' ')}</div>}
        {c.warnings.map((w) => <p key={w} className="warn-box">{w}</p>)}
        {c.message && <pre className="report-text" tabIndex={0} role="region" aria-label={tx('Order message')}>{c.message.split('\r').join('\n')}</pre>}
      </>}
    </div>
  );
}

function CancelRequest({ row, onClose, onDone }: { row: Row; onClose: () => void; onDone: () => void }) {
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/labrequests/requests/${row.id}/cancel`, { body: { reason } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={`${tx('Cancel request')} ${row.number}`} onClose={onClose}>
      <label>{tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Cancel request')}</button><button className="btn btn-light" onClick={onClose}>{tx('Keep it')}</button></div>
    </Modal>
  );
}

function StandingOrders({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const [rows, setRows] = useState<Standing[] | null>(null);
  const [all, setAll] = useState(false);
  const [adding, setAdding] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { setError(null); api<Standing[]>(`/api/labrequests/standing${all ? '?all=true' : ''}`).then(setRows).catch((e) => setError(errText(e))); }, [all]);
  useEffect(load, [load]);
  const stop = async (s: Standing) => { setError(null); try { await api(`/api/labrequests/standing/${s.id}/stop`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <p className="small muted">{tx('Each standing order makes the next request')}{' '}{meta.settings.makeDaysAhead}{' '}{tx('days before it is due. Patients due soon are on the recall list – phone or text them to book their blood test.')}</p>
        <div className="row">
          <label className="check"><input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} />{' '}{tx('Show stopped ones too')}</label>
          {can(Perm.LreqRequest) && <button className="btn" onClick={() => setAdding(true)}>{tx('New standing order')}</button>}
        </div>
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && rows.length === 0 && <p className="muted">{tx('No standing orders.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Standing orders')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Standing order')}</th><th>{tx('Next due')}</th><th>{tx('Recall')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((s) => (
              <tr key={s.id} className={s.overdue ? 'row-warn' : ''}>
                <td><strong>{s.patient}</strong><div className="small muted">{s.nhi ?? tx('no NHI')}{s.mobile ? ` · ${s.mobile}` : ''}</div></td>
                <td>{s.title}<div className="small muted">{s.tests.map((t) => t.code).join(', ')} · {tx('every')}{' '}{s.everyDays}{' '}{tx('days')}{s.remaining > 0 ? ` · ${s.remaining} ${tx('more')}` : ''}{s.endsOn ? ` · ${tx('until')} ${formatDate(s.endsOn)}` : ''}</div></td>
                <td>{s.active ? formatDate(s.nextDue) : tx('Stopped')}</td>
                <td>{s.overdue ? <span className="badge warn">{tx('Overdue')}</span> : s.due ? <span className="badge">{tx('Due soon')}</span> : '—'}</td>
                <td className="actions">{can(Perm.LreqRequest) && s.active && <button className="btn btn-link" onClick={() => stop(s)}>{tx('Stop')}</button>}</td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      )}
      {adding && <NewStanding meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </div>
  );
}

function NewStanding({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [title, setTitle] = useState('');
  const [codes, setCodes] = useState<string[]>([]);
  const [every, setEvery] = useState('28');
  const [times, setTimes] = useState('6');
  const [first, setFirst] = useState(todayIso());
  const [reason, setReason] = useState('');
  const [requester, setRequester] = useState('');
  const [hpi, setHpi] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try {
      await api('/api/labrequests/standing', { body: { patientId: patient.id, title, codes, destinationId: null, everyDays: Number(every), remaining: Number(times), firstDue: first, endsOn: null, reason: reason || null, requesterName: requester, requesterHpi: hpi || null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('New standing order')} onClose={onClose} wide>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Title')}<input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={150} placeholder={tx('e.g. Monthly INR')} /></label>
      <div className="check-grid">{meta.standard.map((i) => <label key={i.code} className="check"><input type="checkbox" checked={codes.includes(i.code)} onChange={() => setCodes((x) => x.includes(i.code) ? x.filter((y) => y !== i.code) : [...x, i.code])} />{' '}{i.name}</label>)}</div>
      <div className="row">
        <label>{tx('Every (days)')}<input type="number" min={1} max={366} value={every} onChange={(e) => setEvery(e.target.value)} /></label>
        <label>{tx('How many times')}<input type="number" min={1} max={100} value={times} onChange={(e) => setTimes(e.target.value)} /></label>
        <label>{tx('First one due')}<input type="date" value={first} onChange={(e) => setFirst(e.target.value)} /></label>
      </div>
      <label>{tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={500} /></label>
      <div className="row">
        <label>{tx('Requesting clinician')}<input value={requester} onChange={(e) => setRequester(e.target.value)} maxLength={150} /></label>
        <label>{tx('HPI number (CPN)')}<input value={hpi} onChange={(e) => setHpi(e.target.value.toUpperCase())} maxLength={5} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save standing order')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Release() {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [rows, setRows] = useState<Result[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [releasing, setReleasing] = useState<Result | null>(null);
  const load = useCallback(() => {
    if (!patient) { setRows(null); return; }
    setError(null); api<Result[]>(`/api/labrequests/patients/${patient.id}/results`).then(setRows).catch((e) => setError(errText(e)));
  }, [patient]);
  useEffect(load, [load]);
  const unrelease = async (r: Result) => { setError(null); try { await api(`/api/labrequests/results/${r.reportId}/unrelease`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <p className="small muted">{tx('Patients see a result in their portal only after a clinician releases it, with a note in plain words if you like.')}</p>
        <PatientPicker value={patient} onChange={setPatient} />
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && rows.length === 0 && <p className="muted">{tx('No results for this patient in the lab results inbox.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Results')}>
          <table className="results">
            <thead><tr><th>{tx('Test')}</th><th>{tx('Reported')}</th><th>{tx('Results')}</th><th>{tx('Shown to patient')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.reportId} className={r.abnormal ? 'row-warn' : ''}>
                <td><strong>{r.test}</strong><div className="small muted">{r.laboratory} · {tx(r.status)}</div></td>
                <td>{nzDateTime(r.reportedAt)}</td>
                <td className="small">{r.lines.slice(0, 6).map((l, i) => <div key={i}>{l.name}: {l.value}{l.units ? ` ${l.units}` : ''}{l.flag && l.flag !== 'N' ? ` (${l.flag})` : ''}</div>)}</td>
                <td>{r.released ? <>{tx('Yes')}<div className="small muted">{nzDateTime(r.releasedAt)}</div></> : tx('No')}</td>
                <td className="actions">
                  {!r.released && (r.status === 'Final' || r.status === 'Corrected') && <button className="btn btn-link" onClick={() => setReleasing(r)}>{tx('Release to patient')}</button>}
                  {r.released && <button className="btn btn-link" onClick={() => unrelease(r)}>{tx('Take back')}</button>}
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      )}
      {releasing && patient && <ReleaseResult result={releasing} patientId={patient.id} onClose={() => setReleasing(null)} onDone={() => { setReleasing(null); load(); }} />}
    </div>
  );
}

function ReleaseResult({ result, patientId, onClose, onDone }: { result: Result; patientId: string; onClose: () => void; onDone: () => void }) {
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/labrequests/results/${result.reportId}/release`, { body: { patientId, note: note || null } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={`${tx('Release to patient')} – ${result.test}`} onClose={onClose}>
      <label>{tx('Note for the patient (plain words)')}<textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={1000} rows={3} placeholder={tx('e.g. Your results are normal – no action needed.')} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Release')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Copies() {
  const [rows, setRows] = useState<Copy[] | null>(null);
  const [status, setStatus] = useState('Print');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { setError(null); api<Copy[]>(`/api/labrequests/copies${status ? `?status=${status}` : ''}`).then(setRows).catch((e) => setError(errText(e))); }, [status]);
  useEffect(load, [load]);
  const printed = async (c: Copy) => { setError(null); try { await api(`/api/labrequests/copies/${c.id}/printed`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  const run = async () => {
    setError(null); setMsg(null);
    try { const r = await api<{ found: number; sent: number; print: number }>('/api/labrequests/copies/run', { body: {} }); setMsg(tx('{0} new copies, {1} sent by HealthLink, {2} to print.', String(r.found), String(r.sent), String(r.print))); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <p className="small muted">{tx('When results come back for one of our requests, a copy goes to each doctor named on it: by HealthLink when they have an EDI account and a copies folder is set, otherwise on this list to print and post.')}</p>
        <div className="row">
          <label>{tx('Show')}<select value={status} onChange={(e) => setStatus(e.target.value)}><option value="Print">{tx('To print')}</option><option value="Waiting">{tx('Waiting')}</option><option value="Sent">{tx('Sent')}</option><option value="">{tx('All')}</option></select></label>
          <button className="btn btn-light" onClick={run}>{tx('Check for new results now')}</button>
        </div>
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok-text" role="status">{msg}</p>}
      {rows && rows.length === 0 && <p className="muted">{tx('No copies.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Copies of results')}>
          <table className="results">
            <thead><tr><th>{tx('Request')}</th><th>{tx('To')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((c) => (
              <tr key={c.id}>
                <td>{c.requestNumber}<div className="small muted">{nzDateTime(c.createdAt)}</div></td>
                <td>{c.toName}<div className="small muted">{c.toHpi ?? ''}{c.toEdi ? ` · EDI ${c.toEdi}` : ''}</div></td>
                <td>{tx(c.status === 'Print' ? 'To print' : c.status)}{c.sentAt && <div className="small muted">{nzDateTime(c.sentAt)}</div>}</td>
                <td className="actions">{c.status !== 'Sent' && <button className="btn btn-link" onClick={() => printed(c)}>{tx('Mark printed and posted')}</button>}</td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [editing, setEditing] = useState<Partial<Dest> | null>(null);
  const [importing, setImporting] = useState(false);
  const [s, setS] = useState<Settings>(meta.settings);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const saveSettings = async () => {
    setError(null); setMsg(null);
    try { await api('/api/labrequests/settings', { method: 'PUT', body: s }); setMsg(tx('Settings saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row-between"><h2>{tx('Laboratories')}</h2><button className="btn" onClick={() => setEditing({ kind: 'Print', isActive: true })}>{tx('Add laboratory')}</button></div>
        {meta.destinations.length === 0 ? <p className="muted">{tx('None yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Laboratories')}>
            <table className="results"><thead><tr><th>{tx('Code')}</th><th>{tx('Name')}</th><th>{tx('How requests go')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{meta.destinations.map((d) => <tr key={d.id}><td>{d.code}</td><td>{d.name}</td><td>{tx(kindLabel[d.kind] ?? d.kind)}{d.folder && <div className="small muted">{d.folder}</div>}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditing(d)}>{tx('Edit')}</button></td></tr>)}</tbody>
            </table>
          </div>
        )}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Request sheets')}</h2><button className="btn" onClick={() => setImporting(true)}>{tx('Import a request sheet')}</button></div>
        <p className="small muted">{tx('Import a laboratory\'s own request form as a list (CSV): one test per line – section, code, name, tube. Without one, the standard NZ community form is used.')}</p>
        {meta.sheets.length === 0 ? <p className="muted">{tx('None yet.')}</p> : <ul>{meta.sheets.map((x) => <li key={x.id}>{x.name} – {x.items.length}{' '}{tx('tests')}{x.importedFrom ? ` (${x.importedFrom})` : ''}</li>)}</ul>}
      </section>
      <section className="card stack">
        <h2>{tx('Settings')}</h2>
        <div className="row">
          <label>{tx('Our facility code in orders (e.g. HealthLink EDI)')}<input value={s.facility} onChange={(e) => setS({ ...s, facility: e.target.value })} maxLength={40} /></label>
          <label>{tx('Default laboratory')}<select value={s.defaultDestinationId ?? ''} onChange={(e) => setS({ ...s, defaultDestinationId: e.target.value || null })}><option value="">{tx('None')}</option>{meta.destinations.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label>
          <label>{tx('Make standing requests (days ahead)')}<input type="number" min={0} max={30} value={s.makeDaysAhead} onChange={(e) => setS({ ...s, makeDaysAhead: Number(e.target.value) })} /></label>
        </div>
        <label>{tx('Folder for result copies (HealthLink outbox); empty = print them')}<input value={s.copiesFolder ?? ''} onChange={(e) => setS({ ...s, copiesFolder: e.target.value || null })} maxLength={400} /></label>
        {error && <div className="error" role="alert">{error}</div>}
        {msg && <p className="ok-text" role="status">{msg}</p>}
        <div className="row"><button className="btn" onClick={saveSettings}>{tx('Save settings')}</button></div>
      </section>
      {editing && <EditDest meta={meta} d={editing} onClose={() => setEditing(null)} onDone={() => { setEditing(null); onSaved(); }} />}
      {importing && <ImportSheet meta={meta} onClose={() => setImporting(false)} onDone={() => { setImporting(false); onSaved(); }} />}
    </div>
  );
}

function EditDest({ meta, d, onClose, onDone }: { meta: Meta; d: Partial<Dest>; onClose: () => void; onDone: () => void }) {
  const [x, setX] = useState<Partial<Dest>>(d);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/labrequests/destinations', { body: { id: x.id ?? null, code: x.code ?? '', name: x.name ?? '', kind: x.kind ?? 'Print', folder: x.folder ?? null, receivingApp: x.receivingApp ?? null, receivingFacility: x.receivingFacility ?? null, isActive: x.isActive ?? true, ackFolder: x.ackFolder ?? null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={x.id ? tx('Edit laboratory') : tx('Add laboratory')} onClose={onClose}>
      <label>{tx('Code')}<input value={x.code ?? ''} onChange={(e) => setX({ ...x, code: e.target.value })} maxLength={20} /></label>
      <label>{tx('Name')}<input value={x.name ?? ''} onChange={(e) => setX({ ...x, name: e.target.value })} maxLength={150} /></label>
      <label>{tx('How requests go')}<select value={x.kind ?? 'Print'} onChange={(e) => setX({ ...x, kind: e.target.value })}>{meta.kinds.map((k) => <option key={k} value={k}>{tx(kindLabel[k] ?? k)}</option>)}</select></label>
      {(x.kind === 'Hl7File' || x.kind === 'HealthLink') && <>
        <label>{tx('Folder the order files are written to')}<input value={x.folder ?? ''} onChange={(e) => setX({ ...x, folder: e.target.value })} maxLength={400} placeholder="\\server\healthlink\out" /></label>
        <div className="row">
          <label>{tx('Receiving application')}<input value={x.receivingApp ?? ''} onChange={(e) => setX({ ...x, receivingApp: e.target.value })} maxLength={60} /></label>
          <label>{x.kind === 'HealthLink' ? tx('Their HealthLink EDI account') : tx('Receiving facility')}<input value={x.receivingFacility ?? ''} onChange={(e) => setX({ ...x, receivingFacility: e.target.value })} maxLength={60} /></label>
        </div>
        <label>{tx('Folder their acknowledgements come back to (HealthLink inbox); empty = none')}<input value={x.ackFolder ?? ''} onChange={(e) => setX({ ...x, ackFolder: e.target.value })} maxLength={400} placeholder="\\server\healthlink\in" /></label>
      </>}
      <label className="check"><input type="checkbox" checked={x.isActive ?? true} onChange={(e) => setX({ ...x, isActive: e.target.checked })} />{' '}{tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ImportSheet({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [name, setName] = useState('');
  const [dest, setDest] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!file) { setError(tx('Choose the file.')); return; }
    try { await api('/api/labrequests/sheets/import', { body: { name, destinationId: dest || null, fileName: file.name, text: await fileToText(file) } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Import a request sheet')} onClose={onClose}>
      <label>{tx('Name')}<input value={name} onChange={(e) => setName(e.target.value)} maxLength={150} placeholder={tx('e.g. Awanui community request form')} /></label>
      <label>{tx('Laboratory')}<select value={dest} onChange={(e) => setDest(e.target.value)}><option value="">{tx('Any')}</option>{meta.destinations.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label>
      <label>{tx('File (CSV: section, code, name, tube)')}<input type="file" accept=".csv,.txt" onChange={(e) => setFile(e.target.files?.[0] ?? null)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Import')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

/** Tube labels printed from the browser (DYMO or any Windows label printer), one per tube, with the request barcode. */
export function TubeLabels() {
  const { id } = useParams();
  const [sheet, setSheet] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api(`/api/labrequests/requests/${id}/labels`, { body: { printerId: null } }).then((s) => { setSheet(s); setTimeout(() => window.print(), 300); }).catch((e) => setError(errText(e)));
  }, [id]);
  if (error) return <div className="card"><p className="error" role="alert">{error}</p></div>;
  if (!sheet) return <p>{tx('Preparing labels…')}</p>;
  const b = sheet.barcode;
  return (
    <div className="dymo-sheet">
      <div className="no-print dymo-help"><p>{tx('One label per tube. In the print window choose the label printer, margins None, scale 100 %.')}</p>
        <button className="btn btn-primary" onClick={() => window.print()}>{tx('Print again')}</button> <button className="btn btn-light" onClick={() => window.history.back()}>{tx('Back')}</button></div>
      {sheet.tubes.map((t: { tube: string; codes: string[] }, i: number) => (
        <div key={i} className="dymo-label media-99012">
          <div className="dymo-name">{sheet.patient}</div>
          <div className="dymo-line">{tx('NHI')}{' '}{sheet.nhi ?? '—'} · {tx('DOB')}{' '}{formatDate(sheet.dateOfBirth)}</div>
          <svg className="dymo-barcode" viewBox={`0 0 ${b.width} 30`} preserveAspectRatio="none" role="img" aria-label={tx('Barcode {0}', b.text)}>
            {b.bars.map(([x, w]: number[], j: number) => <rect key={j} x={x} y={0} width={w} height={30} />)}
          </svg>
          <div className="dymo-line">{sheet.number} · {t.tube}: {t.codes.join(' ')}</div>
        </div>
      ))}
    </div>
  );
}
