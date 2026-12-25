import { useEffect, useState } from 'react';
import { api, errText, formatDate, PatientSummary } from '../api';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { PageTip, Tip } from '../components/Tip';
import { tx } from '../i18n';

type Req = { id: string; kind: string; patientId: string | null; requestedBy: string; details: string; receivedOn: string; dueOn: string; extendedTo: string | null; extensionReason: string | null; status: string; outcome: string | null; overdue: boolean };
type State = { rule: string; kinds: string[]; statuses: string[]; requests: Req[] };

/** Privacy › Privacy requests (0.50.0, ADR 0067): requests for a copy, correction, deletion or restriction, with due dates by country. */
export default function PrivacyRequests() {
  const [s, setS] = useState<State | null>(null);
  const [all, setAll] = useState(false);
  const [adding, setAdding] = useState(false);
  const [editing, setEditing] = useState<Req | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [kind, setKind] = useState('Access');
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [who, setWho] = useState('');
  const [details, setDetails] = useState('');
  const [received, setReceived] = useState('');
  const [status, setStatus] = useState('Open');
  const [outcome, setOutcome] = useState('');
  const [extTo, setExtTo] = useState('');
  const [extWhy, setExtWhy] = useState('');

  const load = (a = all) => api<State>(`/api/privacy/requests${a ? '?all=true' : ''}`).then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const add = async () => {
    setError(null);
    try {
      await api('/api/privacy/requests', { body: { kind, patientId: patient?.id ?? null, requestedBy: who, details, receivedOn: received || null } });
      setAdding(false); setWho(''); setDetails(''); setPatient(null); setReceived(''); await load();
    } catch (e) { setError(errText(e)); }
  };
  const save = async () => {
    if (!editing) return;
    setError(null);
    try {
      await api(`/api/privacy/requests/${editing.id}`, { method: 'PUT', body: { status, outcome: outcome || null, extendedTo: extTo || null, extensionReason: extWhy || null } });
      setEditing(null); await load();
    } catch (e) { setError(errText(e)); }
  };
  const open = (r: Req) => { setEditing(r); setStatus(r.status); setOutcome(r.outcome ?? ''); setExtTo(r.extendedTo ?? ''); setExtWhy(r.extensionReason ?? ''); setError(null); };

  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Privacy requests')}</h1><p className="muted">{tx('Requests from patients for a copy of their information, a correction, deletion or restriction, and privacy complaints.')}</p></div>
      <PageTip id="privacy-requests">{tx('Check who is asking before giving anything out. Health records usually cannot be deleted while they must be kept – record the request and the reason instead.')}</PageTip>
      {error && !adding && !editing && <div className="error" role="alert">{error}</div>}
      {s && (
        <section className="card stack">
          <p className="muted">{tx(s.rule)}</p>
          <div className="row-between">
            <label htmlFor="pr-all" className="check"><input id="pr-all" type="checkbox" checked={all} onChange={(e) => { setAll(e.target.checked); load(e.target.checked); }} /> {tx('Show closed requests too')}</label>
            <button type="button" className="btn btn-primary" onClick={() => { setError(null); setAdding(true); }}>{tx('Record a request')}</button>
          </div>
          <div tabIndex={0} role="region" aria-label={tx('Privacy requests')} className="table-wrap">
            <table>
              <thead><tr><th>{tx('Kind')}</th><th>{tx('Asked by')}</th><th>{tx('Received')}</th><th>{tx('Due')}</th><th>{tx('Status')}</th><th></th></tr></thead>
              <tbody>{s.requests.length === 0 ? <tr><td colSpan={6} className="muted">{tx('No requests.')}</td></tr> : s.requests.map((r) => (
                <tr key={r.id}>
                  <td>{tx(r.kind)}</td><td>{r.requestedBy}</td><td>{formatDate(r.receivedOn)}</td>
                  <td>{formatDate(r.extendedTo ?? r.dueOn)} {r.overdue && <span className="badge warn">{tx('Overdue')}</span>}</td>
                  <td>{tx(r.status)}</td>
                  <td className="row">
                    <button type="button" className="btn btn-light btn-small" onClick={() => open(r)}>{tx('Update')}</button>
                    {r.patientId && r.kind === 'Access' && <ExportButton label={tx("Patient's copy")} path={`/api/privacy/requests/${r.id}/copy`} body={{}} className="btn btn-light btn-small" />}
                  </td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        </section>
      )}
      {adding && s && (
        <Modal title={tx('Record a privacy request')} onClose={() => setAdding(false)}>
          <div className="stack">
            {error && <div className="error" role="alert">{error}</div>}
            <label htmlFor="pr-kind">{tx('Kind of request')}<select id="pr-kind" value={kind} onChange={(e) => setKind(e.target.value)}>{s.kinds.map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
            <PatientPicker value={patient} onChange={setPatient} label={tx('Patient (if known)')} />
            <label htmlFor="pr-who">{tx('Asked by')}<Tip>{tx('The patient, or who is acting for them and on what authority.')}</Tip><input id="pr-who" value={who} maxLength={200} onChange={(e) => setWho(e.target.value)} /></label>
            <label htmlFor="pr-rec">{tx('Date received')}<input id="pr-rec" type="date" value={received} onChange={(e) => setReceived(e.target.value)} /></label>
            <label htmlFor="pr-det">{tx('What they asked for')}<textarea id="pr-det" value={details} maxLength={2000} onChange={(e) => setDetails(e.target.value)} /></label>
            <div><button type="button" className="btn btn-primary" onClick={add}>{tx('Save request')}</button></div>
          </div>
        </Modal>
      )}
      {editing && s && (
        <Modal title={tx('Update privacy request')} onClose={() => setEditing(null)}>
          <div className="stack">
            {error && <div className="error" role="alert">{error}</div>}
            <p className="muted">{tx(editing.kind)} · {editing.requestedBy} · {tx('due {0}', formatDate(editing.dueOn))}</p>
            <label htmlFor="pr-status">{tx('Status')}<select id="pr-status" value={status} onChange={(e) => setStatus(e.target.value)}>{s.statuses.map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
            {status === 'Extended' && <>
              <label htmlFor="pr-ext">{tx('New due date')}<input id="pr-ext" type="date" value={extTo} onChange={(e) => setExtTo(e.target.value)} /></label>
              <label htmlFor="pr-why">{tx('Reason given to the requester')}<input id="pr-why" value={extWhy} maxLength={500} onChange={(e) => setExtWhy(e.target.value)} /></label>
            </>}
            <label htmlFor="pr-out">{tx('Outcome')}<textarea id="pr-out" value={outcome} maxLength={2000} onChange={(e) => setOutcome(e.target.value)} /></label>
            <div><button type="button" className="btn btn-primary" onClick={save}>{tx('Save update')}</button></div>
          </div>
        </Modal>
      )}
    </div>
  );
}
