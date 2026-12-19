import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import { orgZone, tx, uiLocale } from '../i18n';

type Settings = { enabled: boolean; aeTitle: string; port: number; tls: boolean; certificate: string | null; dicomWeb: boolean; worklistModalities: string | null; updatedAt: string | null; updatedBy: string | null };
type Status = { enabled: boolean; listening: boolean; port: number; aeTitle: string; tls: boolean; error: string | null; lastActivity: string | null; stored: number; queries: number; retrieved: number };
type Meta = { settings: Settings; status: Status; modalities: string[] };
type Node = { id: string; name: string; aeTitle: string; host: string; port: number; useTls: boolean; maySend: boolean; mayQuery: boolean; mayRetrieve: boolean; isActive: boolean; lastEchoAt: string | null; lastEchoOk: boolean | null; lastEchoMessage: string | null };
type Activity = { id: number; at: string; direction: string; operation: string; party: string; ok: boolean; count: number; detail: string | null };
type Mpps = { id: string; sopInstanceUid: string; accessionNumber: string | null; modality: string | null; patientId: string | null; description: string | null; station: string; status: string; startedAt: string; endedAt: string | null; images: number; reason: string | null };
type Study = { id: string; status: string; patient: string | null; mrn: string | null; accessionNumber: string | null; studyDate: string | null; description: string | null; modalities: string; imageCount: number; hasReport?: boolean };
type Remote = { studyUid: string; patientId: string; patientName: string; birthDate: string | null; studyDate: string | null; accession: string | null; description: string | null; modalities: string | null; images: number | null };

const when = (iso: string | null) => (iso ? new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: orgZone() }) : '–');
const dicomDate = (d: string | null) => (d && d.length >= 8 ? `${d.slice(6, 8)}/${d.slice(4, 6)}/${d.slice(0, 4)}` : '–');
const day = (d: string | null) => (d ? d.split('-').reverse().join('/') : '–');

/** DICOM services: BrightPAS's DICOM node, other nodes, sending, query/retrieve, worklist and performed steps (0.67.0, ADR 0084). */
export default function Dicom() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const manage = can(Perm.DcmManage);
  const use = can(Perm.DcmUse) || manage;
  const tabs: [string, string][] = [['status', 'Status'], ['nodes', 'Nodes']];
  if (use) tabs.push(['studies', 'Send and share'], ['query', 'Other systems']);
  tabs.push(['activity', 'Activity'], ['mpps', 'Performed steps']);
  if (manage) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? tabs[0][0];
  const current = tabs.some(([k]) => k === tab) ? tab : tabs[0][0];
  const [meta, setMeta] = useState<Meta | null>(null);
  const [nodes, setNodes] = useState<Node[]>([]);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<Meta>('/api/dicom/meta').then(setMeta).catch((e) => setError(errText(e)));
    api<Node[]>('/api/dicom/nodes').then(setNodes).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('DICOM services')}</h1><p className="muted">{tx('BrightPAS as a DICOM node for the imaging archive: other systems send, query and retrieve; BrightPAS sends to and fetches from them.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'status' && <StatusTab meta={meta} nodes={nodes} />}
      {current === 'nodes' && <Nodes nodes={nodes} manage={manage} use={use} onChanged={load} />}
      {current === 'studies' && <Studies nodes={nodes} />}
      {current === 'query' && <QueryTab nodes={nodes} />}
      {current === 'activity' && <ActivityTab />}
      {current === 'mpps' && <MppsTab />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={load} />}
    </div>
  );
}

function StatusTab({ meta, nodes }: { meta: Meta; nodes: Node[] }) {
  const st = meta.status;
  const s = meta.settings;
  return (
    <section className="card stack">
      <h2>{tx('BrightPAS\'s DICOM node')}</h2>
      {!s.enabled && <p>{tx('The DICOM node is off. Switch it on in Set-up once the nodes are registered.')}</p>}
      {s.enabled && <p>
        <strong>{st.listening ? tx('Listening') : tx('Not listening')}</strong> – {tx('AE title')} <code>{s.aeTitle}</code>, {tx('port')} {s.port}{s.tls ? ` (${tx('TLS')})` : ''}
      </p>}
      {st.error && <div className="error" role="alert">{st.error}</div>}
      <p className="small muted">{tx('Since the website started')}: {st.stored} {tx('pictures received')}, {st.queries} {tx('queries')}, {st.retrieved} {tx('pictures sent on request')}. {tx('Last activity')}: {when(st.lastActivity)}.</p>
      <p className="small muted">{tx('DICOMweb')}: {s.dicomWeb ? tx('on, at /dicomweb on this website') : tx('off')}. {tx('Registered nodes')}: {nodes.filter((n) => n.isActive).length}.</p>
    </section>
  );
}

const blankNode = { id: null as string | null, name: '', aeTitle: '', host: '', port: '104', useTls: false, maySend: true, mayQuery: true, mayRetrieve: false, isActive: true };

function Nodes({ nodes, manage, use, onChanged }: { nodes: Node[]; manage: boolean; use: boolean; onChanged: () => void }) {
  const [edit, setEdit] = useState<typeof blankNode | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const echo = async (n: Node) => {
    setMsg(null); setError(null);
    try { const r = await api<{ ok: boolean; message: string }>(`/api/dicom/nodes/${n.id}/echo`, { body: {} }); (r.ok ? setMsg : setError)(`${n.aeTitle}: ${r.message}`); onChanged(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row"><h2>{tx('Registered nodes')}</h2>{manage && <button className="btn" onClick={() => setEdit({ ...blankNode })}>{tx('Add node')}</button>}</div>
      <p className="small muted">{tx('Only these systems can connect, from their own address, and only for what is ticked.')}</p>
      {msg && <p className="small" role="status">{msg}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {nodes.length === 0 ? <p>{tx('No nodes yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Registered nodes')}>
          <table className="results">
            <thead><tr><th>{tx('Name')}</th><th>{tx('AE title')}</th><th>{tx('Address')}</th><th>{tx('May')}</th><th>{tx('Last echo')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{nodes.map((n) => <tr key={n.id} className={n.isActive ? '' : 'muted'}>
              <td>{n.name}{!n.isActive && <> <span className="badge">{tx('off')}</span></>}</td><td><code>{n.aeTitle}</code></td><td>{n.host}:{n.port}{n.useTls ? ' TLS' : ''}</td>
              <td className="small">{[n.maySend && tx('send'), n.mayQuery && tx('query'), n.mayRetrieve && tx('retrieve')].filter(Boolean).join(', ') || '–'}</td>
              <td className="small">{n.lastEchoAt ? `${when(n.lastEchoAt)} ${n.lastEchoOk ? tx('OK') : tx('failed')}` : '–'}</td>
              <td className="actions">
                {use && <button className="btn btn-link" onClick={() => echo(n)}>{tx('Echo')}</button>}
                {manage && <button className="btn btn-link" onClick={() => setEdit({ ...n, id: n.id, port: String(n.port) })}>{tx('Edit')}</button>}
              </td></tr>)}</tbody>
          </table>
        </div>)}
      {edit && <NodeForm value={edit} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); setMsg(tx('Node saved.')); onChanged(); }} />}
    </section>
  );
}

function NodeForm({ value, onClose, onSaved }: { value: typeof blankNode; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState(value);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/dicom/nodes', { body: { ...f, port: Number(f.port) } }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={f.id ? tx('Edit node') : tx('Add node')} onClose={onClose}>
      <label>{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={100} /></label>
      <label>{tx('AE title')}<input value={f.aeTitle} onChange={(e) => setF({ ...f, aeTitle: e.target.value.toUpperCase() })} maxLength={16} /></label>
      <label>{tx('IP address or host name')}<input value={f.host} onChange={(e) => setF({ ...f, host: e.target.value })} maxLength={255} /></label>
      <label>{tx('Port')}<input type="number" min={1} max={65535} value={f.port} onChange={(e) => setF({ ...f, port: e.target.value })} /></label>
      <label className="check"><input type="checkbox" checked={f.useTls} onChange={(e) => setF({ ...f, useTls: e.target.checked })} />{tx('Use TLS when BrightPAS calls it')}</label>
      <label className="check"><input type="checkbox" checked={f.maySend} onChange={(e) => setF({ ...f, maySend: e.target.checked })} />{tx('May send pictures and performed steps to BrightPAS')}</label>
      <label className="check"><input type="checkbox" checked={f.mayQuery} onChange={(e) => setF({ ...f, mayQuery: e.target.checked })} />{tx('May query BrightPAS (studies and worklist)')}</label>
      <label className="check"><input type="checkbox" checked={f.mayRetrieve} onChange={(e) => setF({ ...f, mayRetrieve: e.target.checked })} />{tx('May retrieve pictures from BrightPAS')}</label>
      <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />{tx('Active')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save node')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Studies({ nodes }: { nodes: Node[] }) {
  const [rows, setRows] = useState<Study[] | null>(null);
  const [send, setSend] = useState<Study | null>(null);
  const [deid, setDeid] = useState<Study | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Study[]>('/api/dicom/studies').then(setRows).catch((e) => setError(errText(e))); }, []);
  const sr = async (s: Study) => {
    setMsg(null); setError(null);
    try { await api(`/api/dicom/studies/${s.id}/sr`, { body: {} }); setMsg(tx('The report was added to the study as a structured report.')); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Studies in BrightPAS')}</h2>
      <p className="small muted">{tx('Send a study to another node, add its report as a DICOM structured report, or download a de-identified copy.')}</p>
      {msg && <p className="small" role="status">{msg}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p>{tx('No filed studies.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Studies in BrightPAS')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Date')}</th><th>{tx('Accession')}</th><th>{tx('Study')}</th><th>{tx('Images')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((s) => <tr key={s.id}>
              <td>{s.patient ?? '–'} <span className="small muted">{s.mrn}</span></td><td>{day(s.studyDate)}</td><td>{s.accessionNumber ?? '–'}</td>
              <td>{s.description ?? s.modalities}</td><td>{s.imageCount}</td>
              <td className="actions">
                <button className="btn btn-link" onClick={() => setSend(s)}>{tx('Send to node')}</button>
                <button className="btn btn-link" onClick={() => sr(s)}>{tx('Report as SR')}</button>
                <button className="btn btn-link" onClick={() => setDeid(s)}>{tx('De-identified copy')}</button>
              </td></tr>)}</tbody>
          </table>
        </div>))}
      {send && <SendForm study={send} nodes={nodes.filter((n) => n.isActive)} onClose={() => setSend(null)} onDone={(m) => { setSend(null); setMsg(m); }} />}
      {deid && <DeidForm study={deid} onClose={() => setDeid(null)} />}
    </section>
  );
}

function SendForm({ study, nodes, onClose, onDone }: { study: Study; nodes: Node[]; onClose: () => void; onDone: (m: string) => void }) {
  const [nodeId, setNodeId] = useState(nodes[0]?.id ?? '');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const go = async () => {
    setError(null); setBusy(true);
    try { const r = await api<{ sent: number; failed: number }>(`/api/dicom/studies/${study.id}/send`, { body: { nodeId } }); onDone(`${tx('Sent')}: ${r.sent}${r.failed ? `, ${tx('refused')}: ${r.failed}` : ''}`); }
    catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  return (
    <Modal title={tx('Send to node')} onClose={onClose}>
      <p>{study.patient} – {study.description ?? study.modalities} ({study.imageCount} {tx('images')})</p>
      <label>{tx('Node')}<select aria-label={tx('Node')} value={nodeId} onChange={(e) => setNodeId(e.target.value)}>{nodes.map((n) => <option key={n.id} value={n.id}>{n.name} ({n.aeTitle})</option>)}</select></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" disabled={busy || !nodeId} onClick={go}>{busy ? tx('Sending…') : tx('Send study')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function DeidForm({ study, onClose }: { study: Study; onClose: () => void }) {
  const [code, setCode] = useState('');
  return (
    <Modal title={tx('De-identified copy')} onClose={onClose}>
      <p className="small muted">{tx('Names, numbers, birth dates, addresses and free text are removed and the study gets new identifiers. Burned-in text on the pictures is not removed – check them before sharing.')}</p>
      <label>{tx('Study code for the copy')}<input value={code} onChange={(e) => setCode(e.target.value)} maxLength={32} placeholder="TEACH-001" /></label>
      <div className="row"><ExportButton label={tx('Download copy')} path={`/api/dicom/studies/${study.id}/deidentify`} body={{ pseudonym: code }} disabled={code.trim().length === 0} /><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function QueryTab({ nodes }: { nodes: Node[] }) {
  const [nodeId, setNodeId] = useState(nodes.find((n) => n.isActive)?.id ?? '');
  const [q, setQ] = useState({ patientId: '', patientName: '', dates: '', accession: '' });
  const [rows, setRows] = useState<Remote[] | null>(null);
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (!nodeId && nodes.length) setNodeId(nodes.find((n) => n.isActive)?.id ?? ''); }, [nodes, nodeId]);
  const search = async () => {
    setError(null); setMsg(null); setBusy(true);
    try { const r = await api<{ studies: Remote[]; error: string | null }>(`/api/dicom/nodes/${nodeId}/query`, { body: q }); setRows(r.studies); if (r.error) setError(r.error); }
    catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  const fetchStudy = async (r: Remote) => {
    setError(null); setMsg(null); setBusy(true);
    try { const x = await api<{ completed: number; failed: number }>(`/api/dicom/nodes/${nodeId}/retrieve`, { body: { studyUid: r.studyUid } }); setMsg(`${tx('Brought in')}: ${x.completed}${x.failed ? `, ${tx('failed')}: ${x.failed}` : ''}. ${tx('Matched studies are filed; others wait in Imaging to match.')}`); }
    catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Look up studies on another system')}</h2>
      <div className="row">
        <label>{tx('Node')}<select aria-label={tx('Node')} value={nodeId} onChange={(e) => setNodeId(e.target.value)}>{nodes.filter((n) => n.isActive).map((n) => <option key={n.id} value={n.id}>{n.name} ({n.aeTitle})</option>)}</select></label>
        <label>{tx('Patient ID')}<input value={q.patientId} onChange={(e) => setQ({ ...q, patientId: e.target.value })} maxLength={64} /></label>
        <label>{tx('Patient name')}<input value={q.patientName} onChange={(e) => setQ({ ...q, patientName: e.target.value })} maxLength={64} placeholder="SMITH*" /></label>
        <label>{tx('Dates (yyyymmdd-yyyymmdd)')}<input value={q.dates} onChange={(e) => setQ({ ...q, dates: e.target.value })} maxLength={17} /></label>
        <label>{tx('Accession')}<input value={q.accession} onChange={(e) => setQ({ ...q, accession: e.target.value })} maxLength={16} /></label>
      </div>
      <div className="row"><button className="btn" disabled={busy || !nodeId} onClick={search}>{tx('Search')}</button></div>
      {msg && <p className="small" role="status">{msg}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p>{tx('Nothing found.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Studies found')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Born')}</th><th>{tx('Date')}</th><th>{tx('Accession')}</th><th>{tx('Study')}</th><th>{tx('Images')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((r) => <tr key={r.studyUid}>
              <td>{r.patientName} <span className="small muted">{r.patientId}</span></td><td>{dicomDate(r.birthDate)}</td><td>{dicomDate(r.studyDate)}</td><td>{r.accession ?? '–'}</td>
              <td>{r.description ?? r.modalities ?? '–'}</td><td>{r.images ?? '–'}</td>
              <td className="actions"><button className="btn btn-link" disabled={busy} onClick={() => fetchStudy(r)}>{tx('Bring into BrightPAS')}</button></td></tr>)}</tbody>
          </table>
        </div>))}
    </section>
  );
}

function ActivityTab() {
  const [rows, setRows] = useState<Activity[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Activity[]>('/api/dicom/activity?days=7').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Last 7 days')}</h2>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p>{tx('No DICOM activity.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('DICOM activity')}>
          <table className="results">
            <thead><tr><th>{tx('When')}</th><th>{tx('Way')}</th><th>{tx('What')}</th><th>{tx('Who')}</th><th>{tx('Result')}</th><th>{tx('Count')}</th><th>{tx('Detail')}</th></tr></thead>
            <tbody>{rows.map((a) => <tr key={a.id}><td>{when(a.at)}</td><td>{a.direction === 'In' ? tx('in') : tx('out')}</td><td>{a.operation}</td><td>{a.party}</td>
              <td>{a.ok ? tx('OK') : <strong>{tx('failed')}</strong>}</td><td>{a.count}</td><td className="small">{a.detail ?? ''}</td></tr>)}</tbody>
          </table>
        </div>))}
    </section>
  );
}

function MppsTab() {
  const [rows, setRows] = useState<Mpps[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Mpps[]>('/api/dicom/mpps?days=7').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Performed procedure steps')}</h2>
      <p className="small muted">{tx('What the modalities report as started, completed or stopped (MPPS).')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p>{tx('None in the last 7 days.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Performed procedure steps')}>
          <table className="results">
            <thead><tr><th>{tx('Started')}</th><th>{tx('Station')}</th><th>{tx('Accession')}</th><th>{tx('Patient ID')}</th><th>{tx('Examination')}</th><th>{tx('Status')}</th><th>{tx('Images')}</th><th>{tx('Ended')}</th></tr></thead>
            <tbody>{rows.map((m) => <tr key={m.id}><td>{when(m.startedAt)}</td><td>{m.station}</td><td>{m.accessionNumber ?? '–'}</td><td>{m.patientId ?? '–'}</td>
              <td>{m.description ?? m.modality ?? '–'}</td><td>{tx(m.status === 'InProgress' ? 'In progress' : m.status)}{m.reason ? ` (${m.reason})` : ''}</td><td>{m.images}</td><td>{when(m.endedAt)}</td></tr>)}</tbody>
          </table>
        </div>))}
    </section>
  );
}

function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const s = meta.settings;
  const [f, setF] = useState({ enabled: s.enabled, aeTitle: s.aeTitle, port: String(s.port), tls: s.tls, certificate: s.certificate ?? '', dicomWeb: s.dicomWeb, worklistModalities: s.worklistModalities ?? '' });
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/dicom/settings', { method: 'PUT', body: { ...f, port: Number(f.port) } }); setMsg(tx('Settings saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('BrightPAS\'s DICOM node')}</h2>
      {msg && <p className="small" role="status">{msg}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      <label className="check"><input type="checkbox" checked={f.enabled} onChange={(e) => setF({ ...f, enabled: e.target.checked })} />{tx('Switch the DICOM node on')}</label>
      <div className="row">
        <label>{tx('AE title')}<input value={f.aeTitle} onChange={(e) => setF({ ...f, aeTitle: e.target.value.toUpperCase() })} maxLength={16} /></label>
        <label>{tx('Port')}<input type="number" min={1} max={65535} value={f.port} onChange={(e) => setF({ ...f, port: e.target.value })} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={f.tls} onChange={(e) => setF({ ...f, tls: e.target.checked })} />{tx('TLS (encrypted DICOM, usually port 2762)')}</label>
      {f.tls && <label>{tx('Certificate (thumbprint or subject in the Windows certificate store)')}<input value={f.certificate} onChange={(e) => setF({ ...f, certificate: e.target.value })} maxLength={200} /></label>}
      <label>{tx('Worklist modalities (e.g. CR,DX,US – empty for all)')}<input value={f.worklistModalities} onChange={(e) => setF({ ...f, worklistModalities: e.target.value.toUpperCase() })} maxLength={100} /></label>
      <label className="check"><input type="checkbox" checked={f.dicomWeb} onChange={(e) => setF({ ...f, dicomWeb: e.target.checked })} />{tx('DICOMweb (QIDO-RS, WADO-RS, STOW-RS at /dicomweb, signed-in users only)')}</label>
      <div className="row"><button className="btn" onClick={save}>{tx('Save settings')}</button></div>
    </section>
  );
}
