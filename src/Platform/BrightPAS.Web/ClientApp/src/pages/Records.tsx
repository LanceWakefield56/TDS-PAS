import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, downloadPost, errText, fileToBase64, PatientSummary, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type Rule = { id: string; country: string; name: string; basis: string; years: number; source: string | null; isActive: boolean };
type Current = { id: string; kind: string; reason: string; readOnly: boolean; startedAt: string; startedBy: string } | null;
type Meta = {
  settings: { scanFolder: string | null; packMinutes: number; packFolder: string | null; packKeep: number; hasPassword: boolean; lastPackAt: string | null; lastPackFile: string | null; lastPackError: string | null; destructionAllowed: boolean; lastReviewAt: string | null };
  categories: string[]; country: string; rules: Rule[]; current: Current;
};
type Brief = { id: string; mrn: string; name: string; nhi: string | null; isTest: boolean };
type Scan = { id: string; fileName: string; contentType: string; sizeBytes: number; source: string; status: string; coverCode: string | null; patient: Brief | null; documentId: string | null; note: string | null; receivedAt: string; receivedBy: string; doneAt: string | null };
type Downtime = { id: string; kind: string; reason: string; readOnly: boolean; startedAt: string; startedBy: string; endedAt: string | null; endedBy: string | null; notes: string | null; minutes: number; recovery: number; recoveryOpen: number };
type Recovery = { id: string; downtimeId: string; patient: Brief | null; what: string; addedAt: string; addedBy: string; doneAt: string | null; doneBy: string | null };
type Review = { id: string; patient: Brief | null; lastContact: string; dueOn: string; rule: string; status: string; reason: string | null; keepUntil: string | null; archiveSha256: string | null; archivedAt: string | null; requestedBy: string | null; approvedBy: string | null; destroyedAt: string | null; register: string | null };

const NONE = '00000000-0000-0000-0000-000000000000';
const when = (iso: string | null) => (iso ? new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: orgZone() }) : '–');
const day = (d: string | null) => (d ? d.split('-').reverse().join('/') : '–');
const Who = ({ p }: { p: Brief | null }) => (p ? <><Link to={`/patients/${p.id}`}>{p.name}</Link> <span className="small muted">{p.mrn}</span>{p.isTest && <span className="badge test">{tx('test')}</span>}</> : <>–</>);
const categoryLabel = (c: string) => tx(c);

/** Records and continuity: scanning, downtime and retention (0.66.0, ADR 0083). */
export default function Records() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [];
  if (can(Perm.RecScan) || can(Perm.RecManage)) tabs.push(['scanning', 'Scanning']);
  tabs.push(['downtime', 'Downtime']);
  if (can(Perm.RecRetention) || can(Perm.RecManage)) tabs.push(['retention', 'Retention']);
  if (can(Perm.RecManage)) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? tabs[0][0];
  const current = tabs.some(([k]) => k === tab) ? tab : tabs[0][0];
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/records/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Records and downtime')}</h1><p className="muted">{tx('Scanning, downtime packs and paper back-entry, and how long records are kept.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'scanning' && <Scanning meta={meta} />}
      {meta && current === 'downtime' && <DowntimeTab meta={meta} onChanged={loadMeta} />}
      {meta && current === 'retention' && <Retention meta={meta} />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

// ------------------------------------------------------------------ scanning
function Scanning({ meta }: { meta: Meta }) {
  const [waiting, setWaiting] = useState(true);
  const [rows, setRows] = useState<Scan[] | null>(null);
  const [cover, setCover] = useState(false);
  const [filing, setFiling] = useState<Scan | null>(null);
  const [rejecting, setRejecting] = useState<Scan | null>(null);
  const [files, setFiles] = useState<FileList | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Scan[]>(`/api/records/scans?waiting=${waiting}`).then(setRows).catch((e) => setError(errText(e))); }, [waiting]);
  useEffect(load, [load]);
  const upload = async () => {
    setError(null); setMsg(null);
    if (!files || files.length === 0) { setError(tx('Choose the scanned files.')); return; }
    const done: string[] = [];
    for (const f of Array.from(files)) {
      try {
        const r = await api<{ status: string; coverCode: string | null; note: string | null }>('/api/records/scans', { body: { fileName: f.name, contentBase64: await fileToBase64(f) } });
        done.push(`${f.name}: ${r.status === 'Filed' ? `${tx('filed by cover sheet')} ${r.coverCode}` : tx('waiting to be filed')}${r.note ? ` (${r.note})` : ''}`);
      } catch (e) { done.push(`${f.name}: ${errText(e)}`); }
    }
    setMsg(done.join(' · ')); setFiles(null); load();
  };
  return (
    <div className="stack">
      <section className="card stack">
        <div className="row-between"><h2>{tx('Scan inbox')}</h2>
          <div className="row">
            <label>{tx('Show')}<select aria-label={tx('Show')} value={waiting ? 'waiting' : 'recent'} onChange={(e) => setWaiting(e.target.value === 'waiting')}><option value="waiting">{tx('Waiting to be filed')}</option><option value="recent">{tx('Last 7 days')}</option></select></label>
            <button className="btn" onClick={() => setCover(true)}>{tx('Make cover sheet')}</button>
          </div>
        </div>
        <p className="small muted">{tx('Print a cover sheet, put it on top of the pages and scan them together: the code on the sheet files the scan to the patient. Scans without a cover sheet wait here.')}{meta.settings.scanFolder ? ` ${tx('Scan folder')}: ${meta.settings.scanFolder}` : ''}</p>
        <div className="row">
          <label>{tx('Scanned files')}<input type="file" multiple accept=".pdf,.jpg,.jpeg,.png,.tif,.tiff" onChange={(e) => setFiles(e.target.files)} /></label>
          <button className="btn btn-light" onClick={upload}>{tx('Upload scans')}</button>
        </div>
        {msg && <p className="small" role="status">{msg}</p>}
        {error && <div className="error" role="alert">{error}</div>}
        {rows && (rows.length === 0 ? <p className="muted">{tx('Nothing waiting.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Scans')}>
            <table className="results">
              <thead><tr><th>{tx('Received')}</th><th>{tx('File')}</th><th>{tx('Status')}</th><th>{tx('Patient')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{rows.map((s) => <tr key={s.id}>
                <td>{when(s.receivedAt)} <span className="small muted">{s.source}</span></td>
                <td>{s.status === 'Waiting' ? <a href={`/api/records/scans/${s.id}/file`} target="_blank" rel="noreferrer">{s.fileName}</a> : s.fileName} <span className="small muted">{Math.round(s.sizeBytes / 1024)} KB</span></td>
                <td>{tx(s.status)}{s.coverCode && <span className="small muted"> {s.coverCode}</span>}{s.note && <div className="small muted">{s.note}</div>}</td>
                <td><Who p={s.patient} /></td>
                <td className="actions">{s.status === 'Waiting' && <>
                  <button className="btn btn-link" onClick={() => setFiling(s)}>{tx('File scan')}</button>
                  <button className="btn btn-link" onClick={() => setRejecting(s)}>{tx('Reject scan')}</button>
                </>}</td>
              </tr>)}</tbody>
            </table>
          </div>))}
      </section>
      {cover && <CoverForm meta={meta} onClose={() => setCover(false)} />}
      {filing && <FileForm meta={meta} scan={filing} onClose={() => setFiling(null)} onDone={() => { setFiling(null); load(); }} />}
      {rejecting && <Reason title={`${tx('Reject')} ${rejecting.fileName}`} label={tx('Why')} onClose={() => setRejecting(null)}
        onSave={async (t) => { await api(`/api/records/scans/${rejecting.id}/reject`, { body: { reason: t } }); setRejecting(null); load(); }} />}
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

function CoverForm({ meta, onClose }: { meta: Meta; onClose: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [category, setCategory] = useState('');
  const [title, setTitle] = useState('');
  const [made, setMade] = useState<{ id: string; code: string } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { setMade(await api<{ id: string; code: string }>('/api/records/coversheets', { body: { patientId: patient?.id ?? NONE, category, title } })); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Make cover sheet')} onClose={onClose}>
      {!made ? <>
        <PatientPicker value={patient} onChange={setPatient} />
        <label>{tx('Document type')}<select aria-label={tx('Document type')} value={category} onChange={(e) => setCategory(e.target.value)}><option value="">{tx('Choose…')}</option>{meta.categories.map((c) => <option key={c} value={c}>{categoryLabel(c)}</option>)}</select></label>
        <label>{tx('Title')}<input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={200} /></label>
        {error && <div className="error" role="alert">{error}</div>}
        <div className="row"><button className="btn" onClick={save}>{tx('Make the sheet')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </> : <>
        <p>{tx('Cover code')}: <strong className="cover-code">{made.code}</strong></p>
        <div className="row"><a className="btn" href={`/api/records/coversheets/${made.id}/pdf`} target="_blank" rel="noreferrer">{tx('Print cover sheet')}</a><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
      </>}
    </Modal>
  );
}

function FileForm({ meta, scan, onClose, onDone }: { meta: Meta; scan: Scan; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [category, setCategory] = useState('');
  const [title, setTitle] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api(`/api/records/scans/${scan.id}/file`, { body: { patientId: patient?.id ?? NONE, category, title } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('File')} ${scan.fileName}`} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Document type')}<select aria-label={tx('Document type')} value={category} onChange={(e) => setCategory(e.target.value)}><option value="">{tx('Choose…')}</option>{meta.categories.map((c) => <option key={c} value={c}>{categoryLabel(c)}</option>)}</select></label>
      <label>{tx('Title')}<input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={150} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('File to patient')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ downtime
function DowntimeTab({ meta, onChanged }: { meta: Meta; onChanged: () => void }) {
  const { can } = useSession();
  const canDeclare = can(Perm.RecDowntime) || can(Perm.RecManage);
  const [history, setHistory] = useState<Downtime[]>([]);
  const [items, setItems] = useState<Recovery[] | null>(null);
  const [declaring, setDeclaring] = useState(false);
  const [ending, setEnding] = useState(false);
  const [adding, setAdding] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<Downtime[]>('/api/records/downtime/history').then(setHistory).catch((e) => setError(errText(e)));
    api<Recovery[]>('/api/records/downtime/recovery?open=true').then(setItems).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  const cur = meta.current;
  const done = async (r: Recovery) => { setError(null); try { await api(`/api/records/downtime/recovery/${r.id}/done`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  const lastId = cur?.id ?? history[0]?.id ?? null;
  return (
    <div className="stack">
      <section className="card stack">
        <div className="row-between"><h2>{tx('Downtime')}</h2>
          <div className="row">
            {canDeclare && !cur && <button className="btn" onClick={() => setDeclaring(true)}>{tx('Declare downtime')}</button>}
            {canDeclare && cur && <button className="btn" onClick={() => setEnding(true)}>{tx('End downtime')}</button>}
            {canDeclare && <ExportButton label={tx('Download downtime pack')} path="/api/records/downtime/pack" body={{}} />}
          </div>
        </div>
        {cur ? <p className="badge warn">{tx(cur.kind)} {tx('downtime since')} {when(cur.startedAt)}: {cur.reason}{cur.readOnly ? ` – ${tx('read-only')}` : ''}</p> : <p className="muted">{tx('BrightPAS is running normally.')}</p>}
        <p className="small muted">{meta.settings.packMinutes > 0 ? `${tx('Downtime packs every')} ${meta.settings.packMinutes} ${tx('min to')} ${meta.settings.packFolder}; ${tx('last')} ${when(meta.settings.lastPackAt)} ${meta.settings.lastPackFile ?? ''}` : tx('Automatic downtime packs are off.')}{meta.settings.lastPackError ? ` – ${meta.settings.lastPackError}` : ''}</p>
        {error && <div className="error" role="alert">{error}</div>}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Paper records to enter')}</h2>{lastId && <button className="btn btn-light" onClick={() => setAdding(lastId)}>{tx('Add paper record')}</button>}</div>
        {items && (items.length === 0 ? <p className="muted">{tx('Nothing to enter.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Paper records to enter')}>
            <table className="results">
              <thead><tr><th>{tx('Added')}</th><th>{tx('Patient')}</th><th>{tx('What')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{items.map((r) => <tr key={r.id}><td>{when(r.addedAt)} <span className="small muted">{r.addedBy}</span></td><td><Who p={r.patient} /></td><td>{r.what}</td>
                <td className="actions"><button className="btn btn-link" onClick={() => done(r)}>{tx('Entered')}</button></td></tr>)}</tbody>
            </table>
          </div>))}
      </section>
      {history.length > 0 && <section className="card stack">
        <h2>{tx('Past downtime')}</h2>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Past downtime')}>
          <table className="results">
            <thead><tr><th>{tx('Started')}</th><th>{tx('Kind')}</th><th>{tx('Reason')}</th><th>{tx('Minutes')}</th><th>{tx('Paper records')}</th></tr></thead>
            <tbody>{history.map((d) => <tr key={d.id}><td>{when(d.startedAt)}</td><td>{tx(d.kind)}{d.readOnly ? ` · ${tx('read-only')}` : ''}</td><td>{d.reason}{d.notes && <div className="small muted">{d.notes}</div>}</td><td>{d.endedAt ? d.minutes : `${d.minutes}+`}</td><td>{d.recovery - d.recoveryOpen}/{d.recovery}</td></tr>)}</tbody>
          </table>
        </div>
      </section>}
      {declaring && <DeclareForm onClose={() => setDeclaring(false)} onDone={() => { setDeclaring(false); onChanged(); load(); }} />}
      {ending && cur && <Reason title={tx('End downtime')} label={tx('Notes (what happened, what to follow up)')} onClose={() => setEnding(false)}
        onSave={async (t) => { await api(`/api/records/downtime/${cur.id}/end`, { body: { notes: t } }); setEnding(false); onChanged(); load(); }} />}
      {adding && <RecoveryForm downtimeId={adding} onClose={() => setAdding(null)} onDone={() => { setAdding(null); load(); }} />}
    </div>
  );
}

function DeclareForm({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ kind: 'Unplanned', reason: '', readOnly: false });
  const [error, setError] = useState<string | null>(null);
  return (
    <Modal title={tx('Declare downtime')} onClose={onClose}>
      <label>{tx('Kind')}<select aria-label={tx('Kind')} value={f.kind} onChange={(e) => setF({ ...f, kind: e.target.value })}><option value="Unplanned">{tx('Unplanned')}</option><option value="Planned">{tx('Planned')}</option></select></label>
      <label>{tx('Reason')}<input value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })} maxLength={300} /></label>
      <label className="check"><input type="checkbox" checked={f.readOnly} onChange={(e) => setF({ ...f, readOnly: e.target.checked })} />{tx('Make BrightPAS read-only (changes are refused until downtime ends)')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={async () => { setError(null); try { await api('/api/records/downtime', { body: f }); onDone(); } catch (e) { setError(errText(e)); } }}>{tx('Start downtime')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function RecoveryForm({ downtimeId, onClose, onDone }: { downtimeId: string; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [what, setWhat] = useState('');
  const [error, setError] = useState<string | null>(null);
  return (
    <Modal title={tx('Add paper record')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('What was done on paper')}<input value={what} onChange={(e) => setWhat(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={async () => { setError(null); try { await api(`/api/records/downtime/${downtimeId}/recovery`, { body: { patientId: patient?.id ?? null, what } }); onDone(); } catch (e) { setError(errText(e)); } }}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ retention
function Retention({ meta }: { meta: Meta }) {
  const { can, me } = useSession();
  const manage = can(Perm.RecManage);
  const [view, setView] = useState('due');
  const [rows, setRows] = useState<Review[] | null>(null);
  const [keeping, setKeeping] = useState<Review | null>(null);
  const [archiving, setArchiving] = useState<Review | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Review[]>(`/api/records/retention?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  useEffect(load, [load]);
  const act = async (r: Review, what: string) => { setError(null); setMsg(null); try { await api(`/api/records/retention/${r.id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  const review = async () => { setError(null); try { const r = await api<{ due: number }>('/api/records/retention/review', { body: {} }); setMsg(`${r.due} ${tx('record(s) due for review.')}`); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Retention review')}</h2>
        <div className="row">
          <label>{tx('Show')}<select aria-label={tx('Show')} value={view} onChange={(e) => setView(e.target.value)}><option value="due">{tx('Due for review')}</option><option value="keep">{tx('Kept longer')}</option><option value="archived">{tx('Archived')}</option><option value="destroyed">{tx('Destroyed')}</option></select></label>
          <button className="btn btn-light" onClick={review}>{tx('Work out the review')}</button>
          <ExportButton label={tx('Destruction register')} path="/api/records/retention/register" body={{}} />
        </div>
      </div>
      <p className="small muted">{tx('Rules for')} {meta.country}: {meta.rules.filter((r) => r.country === meta.country && r.isActive).map((r) => `${r.name} (${r.basis === 'UntilAge' ? `${tx('until age')} ${r.years}` : `${r.years} ${tx('years after last contact')}`})`).join('; ') || tx('none – add them in Set-up')}. {meta.settings.destructionAllowed ? tx('Destruction is allowed (archive first; a second person approves).') : tx('Destruction is switched off.')}</p>
      {msg && <p className="small" role="status">{msg}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No records.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Retention review')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Last contact')}</th><th>{tx('Could go from')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((r) => <tr key={r.id}>
              <td>{r.patient ? <Who p={r.patient} /> : r.register}</td><td>{day(r.lastContact)}</td><td>{day(r.dueOn)} <span className="small muted">{r.rule}</span></td>
              <td>{tx(r.status)}{r.keepUntil && <span className="small muted"> {tx('until')} {day(r.keepUntil)}</span>}{r.reason && <div className="small muted">{r.reason}</div>}{r.requestedBy && <div className="small muted">{tx('asked by')} {r.requestedBy}</div>}</td>
              <td className="actions">
                {(r.status === 'Due' || r.status === 'Keep') && <button className="btn btn-link" onClick={() => setKeeping(r)}>{tx('Keep longer')}</button>}
                {(r.status === 'Due' || r.status === 'Keep' || r.status === 'Archived') && <button className="btn btn-link" onClick={() => setArchiving(r)}>{tx('Archive')}</button>}
                {r.status === 'Archived' && meta.settings.destructionAllowed && <button className="btn btn-link" onClick={() => act(r, 'destroy')}>{tx('Ask to destroy')}</button>}
                {r.status === 'DestroyRequested' && <button className="btn btn-link" onClick={() => act(r, 'cancel')}>{tx('Withdraw request')}</button>}
                {r.status === 'DestroyRequested' && manage && r.requestedBy !== me?.userName && <button className="btn btn-link" onClick={() => act(r, 'approve')}>{tx('Approve destruction')}</button>}
              </td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {keeping && <KeepForm r={keeping} onClose={() => setKeeping(null)} onDone={() => { setKeeping(null); load(); }} />}
      {archiving && <ArchiveForm r={archiving} onClose={() => setArchiving(null)} onDone={(n) => { setArchiving(null); setMsg(`${tx('Archive saved')}: ${n}`); load(); }} />}
    </section>
  );
}

function KeepForm({ r, onClose, onDone }: { r: Review; onClose: () => void; onDone: () => void }) {
  const [reason, setReason] = useState('');
  const [years, setYears] = useState('5');
  const [error, setError] = useState<string | null>(null);
  return (
    <Modal title={tx('Keep longer')} onClose={onClose}>
      <label>{tx('Why')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
      <label>{tx('More years')}<input type="number" min={1} max={50} value={years} onChange={(e) => setYears(e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={async () => { setError(null); try { await api(`/api/records/retention/${r.id}/keep`, { body: { reason, years: Number(years) } }); onDone(); } catch (e) { setError(errText(e)); } }}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ArchiveForm({ r, onClose, onDone }: { r: Review; onClose: () => void; onDone: (name: string) => void }) {
  const [pw, setPw] = useState('');
  const [error, setError] = useState<string | null>(null);
  return (
    <Modal title={tx('Archive the record')} onClose={onClose}>
      <p className="small muted">{tx('Downloads an encrypted copy (details, alerts and documents). Keep it where your archive policy says; its fingerprint is saved here.')}</p>
      <label>{tx('Archive password (12 or more characters)')}<input type="password" value={pw} onChange={(e) => setPw(e.target.value)} autoComplete="new-password" /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={async () => { setError(null); try { onDone(await downloadPost(`/api/records/retention/${r.id}/archive`, { password: pw })); } catch (e) { setError(errText(e)); } }}>{tx('Download archive')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

// ------------------------------------------------------------------ set-up
function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const s = meta.settings;
  const [f, setF] = useState({ packMinutes: String(s.packMinutes), packFolder: s.packFolder ?? '', packKeep: String(s.packKeep), password: '', scanFolder: s.scanFolder ?? '' });
  const [rule, setRule] = useState({ country: meta.country, name: '', basis: 'LastContact', years: '10', source: '' });
  const [shown, setShown] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const run = async (fn: () => Promise<unknown>, done: string) => { setError(null); setMsg(null); try { await fn(); setMsg(done); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="small" role="status">{msg}</p>}
      <section className="card stack">
        <h2>{tx('Downtime packs and scan folder')}</h2>
        <div className="row">
          <label>{tx('Every (minutes, 0 = off)')}<input type="number" min={0} max={1440} value={f.packMinutes} onChange={(e) => setF({ ...f, packMinutes: e.target.value })} /></label>
          <label>{tx('Pack folder')}<input value={f.packFolder} onChange={(e) => setF({ ...f, packFolder: e.target.value })} maxLength={400} /></label>
          <label>{tx('Keep')}<input type="number" min={1} max={500} value={f.packKeep} onChange={(e) => setF({ ...f, packKeep: e.target.value })} /></label>
        </div>
        <label>{tx('Pack password')} {s.hasPassword ? tx('(set – type a new one to change it)') : ''}<input type="password" value={f.password} onChange={(e) => setF({ ...f, password: e.target.value })} autoComplete="new-password" /></label>
        <label>{tx('Scan folder')}<input value={f.scanFolder} onChange={(e) => setF({ ...f, scanFolder: e.target.value })} maxLength={400} /></label>
        <div className="row">
          <button className="btn" onClick={() => run(() => api('/api/records/settings', { method: 'PUT', body: { packMinutes: Number(f.packMinutes || 0), packFolder: f.packFolder, packKeep: Number(f.packKeep || 24), password: f.password || null, scanFolder: f.scanFolder } }), tx('Settings saved.'))}>{tx('Save pack settings')}</button>
          <button className="btn btn-light" onClick={() => run(async () => { const r = await api<{ file: string }>('/api/records/downtime/pack/write', { body: {} }); setMsg(r.file); }, tx('Pack written.'))}>{tx('Write a pack now')}</button>
          {s.hasPassword && <button className="btn btn-light" onClick={async () => { try { setShown((await api<{ password: string }>('/api/records/downtime/password', { body: {} })).password); } catch (e) { setError(errText(e)); } }}>{tx('Show pack password')}</button>}
        </div>
        {shown && <p className="small">{tx('Pack password')}: <code>{shown}</code></p>}
      </section>
      <section className="card stack">
        <h2>{tx('Retention rules')}</h2>
        <ul>{meta.rules.map((r) => <li key={r.id}>{r.country} · {r.name}: {r.basis === 'UntilAge' ? `${tx('until age')} ${r.years}` : `${r.years} ${tx('years after last contact')}`}{r.source && <span className="small muted"> – {r.source}</span>}</li>)}</ul>
        <div className="row"><button className="btn btn-light" onClick={() => run(() => api('/api/records/rules/starter', { body: { country: meta.country } }), tx('Starter rules added.'))}>{tx('Add starter rules')}</button></div>
        <div className="row">
          <label>{tx('Country')}<input value={rule.country} onChange={(e) => setRule({ ...rule, country: e.target.value })} maxLength={2} /></label>
          <label>{tx('Name')}<input value={rule.name} onChange={(e) => setRule({ ...rule, name: e.target.value })} maxLength={100} /></label>
          <label>{tx('Counts from')}<select aria-label={tx('Counts from')} value={rule.basis} onChange={(e) => setRule({ ...rule, basis: e.target.value })}><option value="LastContact">{tx('Last contact (years after)')}</option><option value="UntilAge">{tx('Until the person reaches an age')}</option></select></label>
          <label>{tx('Years')}<input type="number" min={1} max={150} value={rule.years} onChange={(e) => setRule({ ...rule, years: e.target.value })} /></label>
          <button className="btn" onClick={() => run(() => api('/api/records/rules', { method: 'PUT', body: { ...rule, id: null, years: Number(rule.years), isActive: true } }), tx('Rule saved.'))}>{tx('Save rule')}</button>
        </div>
      </section>
      <section className="card stack">
        <h2>{tx('Destroying records')}</h2>
        <p className="small muted">{tx('Off by default. When on, a record past its retention date can be destroyed after it is archived, with a second person approving. The patient is de-identified and their documents wiped; the destruction register keeps the MRN, initials and birth year.')}</p>
        <label className="check"><input type="checkbox" checked={s.destructionAllowed} onChange={(e) => run(() => api('/api/records/settings/destruction', { method: 'PUT', body: { allowed: e.target.checked } }), tx('Saved.'))} />{tx('Allow destruction')}</label>
      </section>
    </div>
  );
}
