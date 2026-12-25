import { useCallback, useEffect, useState } from 'react';
import { useParams, useSearchParams } from 'react-router';
import { api, errText, fileToBase64, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';
import { SignaturePad } from './Consent';

// Patient engagement (0.81.0, ADR 0098): e-signature, contact centre, family and carer access, medical certificates,
// third-party record requests, the public signing page and the US ONC readiness check.

function Tabs({ tabs, current, onPick }: { tabs: [string, string][]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function LinkShown({ url, onClose }: { url: string; onClose: () => void }) {
  return (
    <Modal title={tx('Secure link')} onClose={onClose}>
      <div className="stack">
        <p>{tx('Copy this link now – it is shown only once. Send it by text or email; the person also needs the patient\'s date of birth.')}</p>
        <input readOnly value={url} aria-label={tx('Secure link')} onFocus={(e) => e.target.select()} />
        <div><button className="btn btn-primary" onClick={() => navigator.clipboard?.writeText(url)}>{tx('Copy link')}</button></div>
      </div>
    </Modal>
  );
}

// ================================================================== e-signature
type SignRow = { id: string; number: string; patientId: string; patient: string; title: string; status: string; createdAt: string; createdBy: string; completedAt: string | null; signedDocumentId: string | null; cancelReason: string | null };
type SignerRow = { id: string; order: number; name: string; role: string; via: string; signedAt: string | null; typedName: string | null; recordedBy: string | null; linkExpires: string | null };
type SignDetail = { id: string; number: string; patientId: string; documentId: string; title: string; status: string; documentSha256: string; signedDocumentId: string | null; createdAt: string; createdBy: string; cancelReason: string | null; signers: SignerRow[] };

export function ESign() {
  const { can } = useSession();
  const [open, setOpen] = useState(true);
  const [rows, setRows] = useState<SignRow[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [detail, setDetail] = useState<string | null>(null);
  const [link, setLink] = useState<string | null>(null);
  const load = useCallback(() => { setError(null); api<SignRow[]>(`/api/esign/requests?open=${open}`).then(setRows).catch((e) => setError(errText(e))); }, [open]);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('E-signature')}</h1><p className="muted">{tx('Sign any patient PDF on screen or from a secure link. The signed copy gets a signing certificate page and is filed on the patient record.')}</p></div>
      <div className="row">
        <label className="check"><input type="checkbox" checked={open} onChange={(e) => setOpen(e.target.checked)} />{tx('Waiting only')}</label>
        {can(Perm.EsgSend) && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Send a document for signing')}</button>}
      </div>
      <Note error={error} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Signing requests')}>
        <table className="results"><thead><tr><th>{tx('Number')}</th><th>{tx('Patient')}</th><th>{tx('Document')}</th><th>{tx('Status')}</th><th>{tx('Sent')}</th><th>{tx('Open')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={6} className="muted">{tx('Nothing waiting.')}</td></tr> : rows.map((r) => <tr key={r.id}><td>{r.number}</td><td>{r.patient}</td><td>{r.title}</td><td>{tx(r.status)}</td><td>{nzDateTime(r.createdAt)} · {r.createdBy}</td>
            <td><button className="btn btn-light btn-small" onClick={() => setDetail(r.id)}>{tx('Open')}</button></td></tr>)}</tbody></table>
      </div>}
      {adding && <NewSignRequest onClose={() => setAdding(false)} onDone={(url) => { setAdding(false); load(); if (url) setLink(url); }} />}
      {detail && <SignRequestDetail id={detail} onClose={() => { setDetail(null); load(); }} onLink={setLink} />}
      {link && <LinkShown url={link} onClose={() => setLink(null)} />}
    </div>
  );
}

function NewSignRequest({ onClose, onDone }: { onClose: () => void; onDone: (url: string | null) => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [docs, setDocs] = useState<any[]>([]);
  const [documentId, setDocumentId] = useState('');
  const [title, setTitle] = useState('');
  const [signers, setSigners] = useState([{ name: '', role: 'Patient', via: 'InPerson' }]);
  const [error, setError] = useState<string | null>(null);
  const loadDocs = useCallback((p: PatientSummary | null) => {
    setDocs([]); setDocumentId('');
    if (p) api<any[]>(`/api/patients/${p.id}/documents`).then((d) => setDocs(d.filter((x) => x.contentType === 'application/pdf'))).catch((e) => setError(errText(e)));
  }, []);
  const pick = (p: PatientSummary | null) => { setPatient(p); loadDocs(p); if (p) setSigners([{ name: `${p.givenNames} ${p.familyName}`, role: 'Patient', via: 'InPerson' }]); };
  const upload = async (f: File | undefined) => {
    if (!f || !patient) return; setError(null);
    try {
      await api(`/api/patients/${patient.id}/documents`, { body: { patientId: patient.id, bookingId: null, category: 'Consent', title: f.name.replace(/\.pdf$/i, ''), fileName: f.name, contentBase64: await fileToBase64(f), source: 'Upload' } });
      loadDocs(patient);
    } catch (e) { setError(errText(e)); }
  };
  const save = async () => {
    setError(null);
    try {
      const r = await api<{ links: { url: string }[] }>('/api/esign/requests', { body: { patientId: patient?.id, documentId: documentId || null, title: title || null, signers } });
      onDone(r.links[0]?.url ?? null);
    } catch (e) { setError(errText(e)); }
  };
  const set = (i: number, k: string, v: string) => setSigners(signers.map((s, j) => j === i ? { ...s, [k]: v } : s));
  return (
    <Modal title={tx('Send a document for signing')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={pick} />
        {patient && <>
          <label>{tx('Document (PDF)')}<select value={documentId} onChange={(e) => setDocumentId(e.target.value)}><option value="">—</option>{docs.map((d) => <option key={d.id} value={d.id}>{d.title} · {formatDate(d.uploadedAt)}</option>)}</select></label>
          <label className="btn btn-light file-btn">{tx('Add a PDF to the patient record')}<input type="file" className="sr-only" accept="application/pdf" onChange={(e) => { upload(e.target.files?.[0]); e.target.value = ''; }} /></label>
          <label>{tx('Title (optional)')}<input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={200} /></label>
          <h3>{tx('Who signs')}</h3>
          {signers.map((s, i) => <div key={i} className="row">
            <label>{tx('Name')}<input value={s.name} onChange={(e) => set(i, 'name', e.target.value)} maxLength={150} /></label>
            <label>{tx('Role')}<select value={s.role} onChange={(e) => set(i, 'role', e.target.value)}>{['Patient', 'Guardian', 'Staff', 'Witness', 'Interpreter'].map((r) => <option key={r} value={r}>{tx(r)}</option>)}</select></label>
            <label>{tx('How')}<select value={s.via} onChange={(e) => set(i, 'via', e.target.value)}><option value="InPerson">{tx('In person, on this screen')}</option><option value="Portal">{tx('Secure link (patient or guardian)')}</option></select></label>
            {signers.length > 1 && <button type="button" className="btn btn-link" onClick={() => setSigners(signers.filter((_, j) => j !== i))}>{tx('Remove')}</button>}
          </div>)}
          {signers.length < 6 && <div><button type="button" className="btn btn-light btn-small" onClick={() => setSigners([...signers, { name: '', role: 'Witness', via: 'InPerson' }])}>{tx('Add a person')}</button></div>}
        </>}
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save} disabled={!patient}>{tx('Create')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

function SignRequestDetail({ id, onClose, onLink }: { id: string; onClose: () => void; onLink: (url: string) => void }) {
  const { can, me } = useSession();
  const [d, setD] = useState<SignDetail | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [signing, setSigning] = useState<SignerRow | null>(null);
  const [reason, setReason] = useState('');
  const load = useCallback(() => { api<SignDetail>(`/api/esign/requests/${id}`).then(setD).catch((e) => setError(errText(e))); }, [id]);
  useEffect(load, [load]);
  const view = async () => {
    setError(null);
    try { const res = await fetch(`/api/esign/requests/${id}/document`, { credentials: 'same-origin', headers: { 'X-BrightPAS-Request': '1' } }); if (!res.ok) throw new Error(tx('Could not open the document.')); const url = URL.createObjectURL(await res.blob()); window.open(url, '_blank', 'noopener'); setTimeout(() => URL.revokeObjectURL(url), 60000); }
    catch (e) { setError(errText(e)); }
  };
  const newLink = async (s: SignerRow) => { setError(null); try { const r = await api<{ url: string }>(`/api/esign/signers/${s.id}/link`, { body: {} }); onLink(r.url); load(); } catch (e) { setError(errText(e)); } };
  const cancel = async () => { setError(null); try { await api(`/api/esign/requests/${id}/cancel`, { body: { reason } }); onClose(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={d ? `${d.number} · ${d.title}` : tx('Signing request')} onClose={onClose} wide>
      {!d ? <p>{tx('Loading…')}</p> : <div className="stack">
        <p>{tx('Status')}: <strong>{tx(d.status)}</strong>{d.cancelReason ? ` – ${d.cancelReason}` : ''}</p>
        <div className="row"><button className="btn btn-light" onClick={view}>{tx('Read the document')}</button>{d.signedDocumentId && <span className="ok-text">{tx('Signed copy filed on the patient record.')}</span>}</div>
        <p className="small muted">{tx('Tamper check: SHA-256')} {d.documentSha256.slice(0, 16)}…</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Signers')}>
          <table className="results"><thead><tr><th>{tx('Person')}</th><th>{tx('Role')}</th><th>{tx('How')}</th><th>{tx('Signed')}</th><th>{tx('Action')}</th></tr></thead>
            <tbody>{d.signers.map((s) => <tr key={s.id}><td>{s.name}</td><td>{tx(s.role)}</td><td>{s.via === 'Portal' ? tx('Secure link') : tx('In person')}</td>
              <td>{s.signedAt ? `${nzDateTime(s.signedAt)}${s.recordedBy ? ` · ${tx('with')} ${s.recordedBy}` : ''}` : tx('Waiting')}</td>
              <td>{!s.signedAt && d.status === 'Waiting' && can(Perm.EsgSend) && <div className="row">
                <button className="btn btn-primary btn-small" onClick={() => setSigning(s)}>{tx('Sign here now')}</button>
                {s.via === 'Portal' && <button className="btn btn-light btn-small" onClick={() => newLink(s)}>{tx('New link')}</button>}</div>}</td></tr>)}</tbody></table>
        </div>
        {d.status === 'Waiting' && (can(Perm.EsgManage) || d.createdBy === me?.userName) && <div className="row">
          <label className="grow">{tx('Reason to cancel')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
          <button className="btn btn-light" onClick={cancel}>{tx('Cancel request')}</button></div>}
        <Note error={error} msg={msg} />
        {signing && <SignInPerson signer={signing} onClose={() => setSigning(null)} onDone={(complete) => { setSigning(null); setMsg(complete ? tx('All signatures done – signed copy filed.') : tx('Signature recorded.')); load(); }} />}
      </div>}
    </Modal>
  );
}

function SignInPerson({ signer, onClose, onDone }: { signer: SignerRow; onClose: () => void; onDone: (complete: boolean) => void }) {
  const [name, setName] = useState(signer.name);
  const [sig, setSig] = useState<string | null>(null);
  const [agree, setAgree] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const sign = async () => {
    setError(null);
    try { const r = await api<{ complete: boolean; warning: string | null }>(`/api/esign/signers/${signer.id}/sign`, { body: { typedName: name, signaturePngBase64: sig, agree } }); if (r.warning) setError(r.warning); else onDone(r.complete); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Sign: {0}', signer.name)} onClose={onClose}>
      <div className="stack">
        <p className="small">{tx('Hand the screen to the person signing. You are recorded as present.')}</p>
        <label>{tx('Full name')}<input value={name} onChange={(e) => setName(e.target.value)} maxLength={150} /></label>
        <SignaturePad onChange={setSig} label={tx('Draw your signature')} />
        <label className="check"><input type="checkbox" checked={agree} onChange={(e) => setAgree(e.target.checked)} />{tx('I have read the document and agree to sign it.')}</label>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={sign}>{tx('Sign')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

/** The public signing page (/s/:token): the patient's date of birth, read, sign. */
export function PatientSign() {
  const { token } = useParams();
  const [dob, setDob] = useState('');
  const [d, setD] = useState<any>(null);
  const [name, setName] = useState('');
  const [sig, setSig] = useState<string | null>(null);
  const [agree, setAgree] = useState(false);
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const base = `/api/s/${encodeURIComponent(token ?? '')}`;
  const post = async (path: string, body: unknown) => {
    const res = await fetch(base + path, { method: 'POST', credentials: 'omit', headers: { 'X-BrightPAS-Request': '1', 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
    if (!res.ok) { const t = await res.text(); let data: any = null; try { data = t ? JSON.parse(t) : null; } catch { /* not json */ } throw new Error(data?.errors?.join(' ') ?? (res.status === 404 ? tx('This link is not valid. Please phone us.') : tx('Something went wrong. Please try again.'))); }
    return res;
  };
  const open = async (e: React.FormEvent) => { e.preventDefault(); setError(null); try { setD(await (await post('/open', { dateOfBirth: dob })).json()); } catch (x: any) { setError(x.message); } };
  const read = async () => {
    setError(null);
    try { const url = URL.createObjectURL(await (await post('/document', { dateOfBirth: dob })).blob()); const a = document.createElement('a'); a.href = url; a.download = `${d.number}.pdf`; document.body.appendChild(a); a.click(); a.remove(); setTimeout(() => URL.revokeObjectURL(url), 30000); }
    catch (x: any) { setError(x.message); }
  };
  const sign = async () => { setError(null); try { await post('/sign', { dateOfBirth: dob, typedName: name, signaturePngBase64: sig, agree }); setDone(true); } catch (x: any) { setError(x.message); } };
  return (
    <div className="portal-page stack-lg">
      <header><span className="brand-mark">{tx('BrightPAS')}</span></header>
      {done ? <section className="card stack"><h1>{tx('Thank you')}</h1><p>{tx('Your signature has been recorded. You can close this page.')}</p></section>
        : !d ? <form className="card stack" onSubmit={open}>
          <h1>{tx('Sign a document')}</h1>
          <p>{tx('To keep your information safe, please enter the patient\'s date of birth.')}</p>
          <label>{tx('Date of birth')}<input type="date" value={dob} onChange={(e) => setDob(e.target.value)} required /></label>
          <Note error={error} />
          <button className="btn btn-primary btn-big">{tx('Continue')}</button>
        </form>
        : <section className="card stack">
          <h1>{d.title}</h1>
          <p>{tx('Signing as')} <strong>{d.signer}</strong> ({tx(d.role)}) · {d.number}</p>
          <div><button className="btn btn-light" onClick={read}>{tx('Read the document')}</button></div>
          <label>{tx('Your full name')}<input value={name} onChange={(e) => setName(e.target.value)} maxLength={150} /></label>
          <SignaturePad onChange={setSig} label={tx('Draw your signature')} />
          <label className="check"><input type="checkbox" checked={agree} onChange={(e) => setAgree(e.target.checked)} />{tx('I have read the document and agree to sign it.')}</label>
          <Note error={error} />
          <div><button className="btn btn-primary btn-big" onClick={sign}>{tx('Sign')}</button></div>
        </section>}
    </div>
  );
}

// ================================================================== contact centre
export function ContactCentre() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['calls', 'Calls'], ['callbacks', 'Call-backs'], ['chats', 'Web chat']];
  if (can(Perm.CcManage)) tabs.push(['campaigns', 'Reminder campaigns']);
  const current = tabs.some(([k]) => k === params.get('tab')) ? params.get('tab')! : 'calls';
  const [sum, setSum] = useState<any>(null);
  const loadSum = useCallback(() => { api('/api/contact/summary').then(setSum).catch(() => setSum(null)); }, []);
  useEffect(loadSum, [loadSum, current]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Contact centre')}</h1><p className="muted">{tx('Calls in and out, call-backs, web chat with patients from the portal, and reminder campaigns.')}</p></div>
      {sum && <div className="tiles">
        <div className="tile"><strong>{sum.callsToday}</strong><span>{tx('calls today')}</span></div>
        <div className="tile"><strong>{sum.callBacks}</strong><span>{tx('call-backs waiting')}</span></div>
        <div className={sum.callBacksLate > 0 ? 'tile warn' : 'tile'}><strong>{sum.callBacksLate}</strong><span>{tx('call-backs late')}</span></div>
        <div className={sum.chatsWaiting > 0 ? 'tile warn' : 'tile'}><strong>{sum.chatsWaiting}</strong><span>{tx('chats waiting')}</span></div>
      </div>}
      <Tabs tabs={tabs} current={current} onPick={(k) => setParams({ tab: k })} />
      {(current === 'calls' || current === 'callbacks') && <Calls callBacks={current === 'callbacks'} onChange={loadSum} />}
      {current === 'chats' && <Chats onChange={loadSum} />}
      {current === 'campaigns' && <Campaigns />}
    </div>
  );
}

const reasons = ['Booking', 'Results', 'Billing', 'Clinical', 'Prescription', 'Complaint', 'General'];

function Calls({ callBacks, onChange }: { callBacks: boolean; onChange: () => void }) {
  const { can } = useSession();
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [closing, setClosing] = useState<any>(null);
  const load = useCallback(() => { api<any[]>(`/api/contact/calls?callBacks=${callBacks}`).then(setRows).catch((e) => setError(errText(e))); }, [callBacks]);
  useEffect(load, [load]);
  return (
    <section className="stack">
      {can(Perm.CcWork) && <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Log a call')}</button></div>}
      <Note error={error} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Calls')}>
        <table className="results"><thead><tr><th>{tx('When')}</th><th>{tx('Number')}</th><th>{tx('Caller')}</th><th>{tx('Patient')}</th><th>{tx('Reason')}</th><th>{tx('Notes')}</th><th>{tx('Status')}</th><th>{tx('Action')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={8} className="muted">{tx('None.')}</td></tr> : rows.map((c) => <tr key={c.id}><td>{nzDateTime(c.at)}</td><td>{c.number}</td><td>{c.direction === 'Inbound' ? '↓ ' : '↑ '}{c.callerName}{c.phone ? ` · ${c.phone}` : ''}</td><td>{c.patient ?? '—'}</td>
            <td>{tx(c.reason)}</td><td>{c.notes}{c.outcome ? <div className="small muted">{c.outcome}</div> : null}</td><td>{c.status === 'CallBack' ? `${tx('Call back by')} ${c.callBackBy ? nzDateTime(c.callBackBy) : ''}` : tx(c.status)}</td>
            <td>{c.status === 'CallBack' && can(Perm.CcWork) && <button className="btn btn-light btn-small" onClick={() => setClosing(c)}>{tx('Done')}</button>}</td></tr>)}</tbody></table>
      </div>}
      {adding && <LogCall onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); onChange(); }} />}
      {closing && <CloseCall call={closing} onClose={() => setClosing(null)} onDone={() => { setClosing(null); load(); onChange(); }} />}
    </section>
  );
}

function LogCall({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ direction: 'Inbound', callerName: '', phone: '', reason: 'General', notes: '', callBack: false, callBackBy: '', minutes: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/contact/calls', { body: { direction: f.direction, patientId: patient?.id ?? null, callerName: f.callerName, phone: f.phone || null, reason: f.reason, notes: f.notes, callBack: f.callBack,
        callBackBy: f.callBack && f.callBackBy ? new Date(f.callBackBy).toISOString() : null, assignedTo: null, seconds: f.minutes ? Math.round(Number(f.minutes) * 60) : null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Log a call')} onClose={onClose} wide>
      <div className="stack">
        <div className="row">
          <label>{tx('Direction')}<select value={f.direction} onChange={(e) => setF({ ...f, direction: e.target.value })}><option value="Inbound">{tx('Call in')}</option><option value="Outbound">{tx('Call out')}</option></select></label>
          <label>{tx('Caller name')}<input value={f.callerName} onChange={(e) => setF({ ...f, callerName: e.target.value })} maxLength={150} /></label>
          <label>{tx('Phone')}<input value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} maxLength={30} /></label>
          <label>{tx('Reason')}<select value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })}>{reasons.map((r) => <option key={r} value={r}>{tx(r)}</option>)}</select></label>
          <label>{tx('Minutes')}<input type="number" min={0} max={240} value={f.minutes} onChange={(e) => setF({ ...f, minutes: e.target.value })} /></label>
        </div>
        <PatientPicker value={patient} onChange={setPatient} label={tx('Patient (if about one)')} />
        <label>{tx('Notes')}<textarea rows={3} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} maxLength={2000} /></label>
        <div className="row"><label className="check"><input type="checkbox" checked={f.callBack} onChange={(e) => setF({ ...f, callBack: e.target.checked })} />{tx('Needs a call-back')}</label>
          {f.callBack && <label>{tx('Call back by')}<input type="datetime-local" value={f.callBackBy} onChange={(e) => setF({ ...f, callBackBy: e.target.value })} /></label>}</div>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

function CloseCall({ call, onClose, onDone }: { call: any; onClose: () => void; onDone: () => void }) {
  const [outcome, setOutcome] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/contact/calls/${call.id}/close`, { body: { outcome } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Call-back done: {0}', call.number)} onClose={onClose}>
      <div className="stack">
        <label>{tx('What happened')}<textarea rows={3} value={outcome} onChange={(e) => setOutcome(e.target.value)} maxLength={500} /></label>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

function Chats({ onChange }: { onChange: () => void }) {
  const { can } = useSession();
  const [all, setAll] = useState(false);
  const [rows, setRows] = useState<any[] | null>(null);
  const [open, setOpen] = useState<any>(null);
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(`/api/contact/chats?all=${all}`).then(setRows).catch((e) => setError(errText(e))); }, [all]);
  useEffect(load, [load]);
  const show = async (id: string) => { setError(null); try { setOpen(await api(`/api/contact/chats/${id}`)); } catch (e) { setError(errText(e)); } };
  const reply = async () => { setError(null); try { await api(`/api/contact/chats/${open.id}/reply`, { body: { text } }); setText(''); await show(open.id); load(); onChange(); } catch (e) { setError(errText(e)); } };
  const close = async () => { setError(null); try { await api(`/api/contact/chats/${open.id}/close`, { body: {} }); setOpen(null); load(); onChange(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="stack">
      <label className="check"><input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} />{tx('Show closed chats too')}</label>
      <Note error={error} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Chats')}>
        <table className="results"><thead><tr><th>{tx('Last message')}</th><th>{tx('Patient')}</th><th>{tx('From')}</th><th>{tx('Topic')}</th><th>{tx('Status')}</th><th>{tx('Open')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={6} className="muted">{tx('No chats waiting.')}</td></tr> : rows.map((c) => <tr key={c.id}><td>{nzDateTime(c.lastAt)}</td><td>{c.patient}</td><td>{c.startedBy}</td><td>{c.topic}</td>
            <td>{tx(c.status)}{c.assignedTo ? ` · ${c.assignedTo}` : ''}</td><td><button className="btn btn-light btn-small" onClick={() => show(c.id)}>{tx('Open')}</button></td></tr>)}</tbody></table>
      </div>}
      {open && <Modal title={open.topic} onClose={() => setOpen(null)} wide>
        <div className="stack">
          <div className="stack-sm chat-log" tabIndex={0} role="region" aria-label={tx('Conversation')}>{open.messages.map((m: any, i: number) => <div key={i} className={m.fromPatient ? 'chat-them' : 'chat-me'}><span className="small muted">{m.by} · {nzDateTime(m.at)}</span><div>{m.text}</div></div>)}</div>
          {open.status !== 'Closed' && can(Perm.CcWork) && <>
            <label>{tx('Reply')}<textarea rows={3} value={text} onChange={(e) => setText(e.target.value)} maxLength={2000} /></label>
            <p className="hint">{tx('Never ask for passwords or card numbers in chat. Clinical advice: ask a nurse to reply or phone the patient.')}</p>
            <div className="row"><button className="btn btn-primary" onClick={reply}>{tx('Send reply')}</button><button className="btn btn-light" onClick={close}>{tx('Close chat')}</button></div></>}
          <Note error={error} />
        </div>
      </Modal>}
    </section>
  );
}

function Campaigns() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [targets, setTargets] = useState<{ c: any; rows: any[] } | null>(null);
  const load = useCallback(() => { api<any[]>('/api/contact/campaigns').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const send = async (c: any) => {
    setError(null); setMsg(null);
    try { const r = await api<{ queued: number; skipped: number }>(`/api/contact/campaigns/${c.id}/send`, { body: {} }); setMsg(tx('{0}: {1} queued in the outbox, {2} skipped (no contact, opted out or prefers no messages).', c.name, r.queued, r.skipped)); load(); }
    catch (e) { setError(errText(e)); }
  };
  const showTargets = async (c: any) => { setError(null); try { setTargets({ c, rows: await api<any[]>(`/api/contact/campaigns/${c.id}/targets`) }); } catch (e) { setError(errText(e)); } };
  return (
    <section className="stack">
      <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('New campaign')}</button></div>
      <p className="hint">{tx('Campaigns go through the outbox (Reminders): STOP opt-outs, patient preferences and the bulk-send hold all apply. Web links are refused – patients are taught not to trust links.')}</p>
      <Note error={error} msg={msg} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Campaigns')}>
        <table className="results"><thead><tr><th>{tx('Name')}</th><th>{tx('Channel')}</th><th>{tx('Who')}</th><th>{tx('Patients')}</th><th>{tx('Status')}</th><th>{tx('Action')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={6} className="muted">{tx('No campaigns yet.')}</td></tr> : rows.map((c) => <tr key={c.id}><td>{c.name}<div className="small muted">{c.message}</div></td><td>{c.channel === 'Sms' ? tx('Text') : tx('Email')}</td><td>{c.audience}</td>
            <td>{c.targets}{c.status === 'Sent' ? ` · ${c.sent} ${tx('sent')}, ${c.skipped} ${tx('skipped')}` : ''}</td><td>{c.status === 'Sent' ? `${tx('Sent')} ${nzDateTime(c.sentAt)}` : tx('Draft')}</td>
            <td><div className="row"><button className="btn btn-light btn-small" onClick={() => showTargets(c)}>{tx('Patients')}</button>{c.status === 'Draft' && <button className="btn btn-primary btn-small" onClick={() => send(c)}>{tx('Send campaign')}</button>}</div></td></tr>)}</tbody></table>
      </div>}
      {adding && <NewCampaign onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {targets && <Modal title={targets.c.name} onClose={() => setTargets(null)} wide>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Patients')}><table className="results"><thead><tr><th>{tx('Patient')}</th><th>{tx('To')}</th><th>{tx('Status')}</th></tr></thead>
          <tbody>{targets.rows.map((t) => <tr key={t.patientId}><td>{t.patient}</td><td>{t.to ?? '—'}</td><td>{tx(t.status)}</td></tr>)}</tbody></table></div>
      </Modal>}
    </section>
  );
}

function NewCampaign({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ name: '', channel: 'Sms', message: 'Kia ora {name}, ', day: todayIso() });
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api('/api/contact/campaigns', { body: { name: f.name, channel: f.channel, message: f.message, appointmentsOn: f.day || null, patientIds: [] } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('New campaign')} onClose={onClose} wide>
      <div className="stack">
        <div className="row">
          <label className="grow">{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={150} /></label>
          <label>{tx('Send by')}<select value={f.channel} onChange={(e) => setF({ ...f, channel: e.target.value })}><option value="Sms">{tx('Text')}</option><option value="Email">{tx('Email')}</option></select></label>
          <label>{tx('Patients with appointments on')}<input type="date" value={f.day} onChange={(e) => setF({ ...f, day: e.target.value })} /></label>
        </div>
        <label>{tx('Message ({name} becomes the first name)')}<textarea rows={4} value={f.message} onChange={(e) => setF({ ...f, message: e.target.value })} maxLength={1000} /></label>
        <p className="hint">{f.message.length} {tx('characters')}{f.channel === 'Sms' ? ` · ${tx('up to 459 for a text')}` : ''}</p>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Create draft')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

// ================================================================== family and carer access
const scopeLabel: Record<string, string> = { appointments: 'Appointments and booking', results: 'Test results', messages: 'Messages and chat', forms: 'Forms and signing', billing: 'Estimates and accounts', documents: 'Certificates and documents' };
const authorityLabel: Record<string, string> = { PatientConsent: 'Patient agreed', Parent: 'Parent of a child under 16', EnduringPowerOfAttorney: 'Enduring power of attorney (personal care and welfare)', WelfareGuardian: 'Welfare guardian (court order)', Other: 'Other' };

export function ProxyAccess() {
  const { can } = useSession();
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [link, setLink] = useState<string | null>(null);
  const [revoking, setRevoking] = useState<any>(null);
  const [reason, setReason] = useState('');
  const load = useCallback(() => { api<any[]>('/api/proxy/grants').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const newLink = async (g: any) => { setError(null); try { setLink((await api<{ url: string }>(`/api/proxy/grants/${g.id}/link`, { body: {} })).url); } catch (e) { setError(errText(e)); } };
  const revoke = async () => { setError(null); try { await api(`/api/proxy/grants/${revoking.id}/revoke`, { body: { reason } }); setRevoking(null); setReason(''); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Family and carer access')}</h1><p className="muted">{tx('A parent, carer or attorney gets their own portal link for a patient, limited to the areas allowed, with an expiry. Every use is recorded.')}</p></div>
      {can(Perm.PrxManage) && <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Give access')}</button></div>}
      <Note error={error} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Family and carer access')}>
        <table className="results"><thead><tr><th>{tx('Patient')}</th><th>{tx('Who')}</th><th>{tx('Authority')}</th><th>{tx('Areas')}</th><th>{tx('Until')}</th><th>{tx('Last used')}</th><th>{tx('Status')}</th><th>{tx('Action')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={8} className="muted">{tx('No one has access yet.')}</td></tr> : rows.map((g) => <tr key={g.id}><td>{g.patient}</td><td>{g.name}<div className="small muted">{g.relationship}</div></td><td>{tx(authorityLabel[g.authority] ?? g.authority)}</td>
            <td>{g.scopes.map((s: string) => tx(scopeLabel[s] ?? s)).join(', ')}</td><td>{formatDate(g.expiresOn)}</td><td>{g.lastUsedAt ? `${nzDateTime(g.lastUsedAt)} (${g.uses})` : '—'}</td><td>{tx(g.status)}{g.revokeReason ? <div className="small muted">{g.revokeReason}</div> : null}</td>
            <td>{g.status === 'Active' && can(Perm.PrxManage) && <div className="row"><button className="btn btn-light btn-small" onClick={() => newLink(g)}>{tx('New link')}</button><button className="btn btn-light btn-small" onClick={() => setRevoking(g)}>{tx('Stop access')}</button></div>}</td></tr>)}</tbody></table>
      </div>}
      {adding && <GiveAccess onClose={() => setAdding(false)} onDone={(url) => { setAdding(false); load(); setLink(url); }} />}
      {link && <LinkShown url={link} onClose={() => setLink(null)} />}
      {revoking && <Modal title={tx('Stop access for {0}', revoking.name)} onClose={() => setRevoking(null)}>
        <div className="stack"><label>{tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
          <Note error={error} />
          <div className="row"><button className="btn btn-primary" onClick={revoke}>{tx('Stop access')}</button><button className="btn btn-light" onClick={() => setRevoking(null)}>{tx('Cancel')}</button></div></div>
      </Modal>}
    </div>
  );
}

function GiveAccess({ onClose, onDone }: { onClose: () => void; onDone: (url: string) => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [scopesAll, setScopesAll] = useState<string[]>([]);
  const [f, setF] = useState({ name: '', relationship: '', mobile: '', email: '', authority: 'PatientConsent', evidence: '', expiresOn: '' });
  const [scopes, setScopes] = useState<string[]>(['appointments']);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<string[]>('/api/proxy/scopes').then(setScopesAll).catch(() => setScopesAll(Object.keys(scopeLabel))); }, []);
  const save = async () => {
    setError(null);
    try { const r = await api<{ url: string }>('/api/proxy/grants', { body: { patientId: patient?.id, ...f, expiresOn: f.expiresOn || null, scopes } }); onDone(r.url); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Give family or carer access')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row">
          <label>{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={150} /></label>
          <label>{tx('Relationship')}<input value={f.relationship} onChange={(e) => setF({ ...f, relationship: e.target.value })} maxLength={60} /></label>
          <label>{tx('Mobile')}<input value={f.mobile} onChange={(e) => setF({ ...f, mobile: e.target.value })} maxLength={30} /></label>
          <label>{tx('Email')}<input value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} maxLength={200} /></label>
        </div>
        <div className="row">
          <label>{tx('Authority')}<select value={f.authority} onChange={(e) => setF({ ...f, authority: e.target.value })}>{Object.entries(authorityLabel).map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
          <label className="grow">{tx('Evidence seen (e.g. EPA document, court order number)')}<input value={f.evidence} onChange={(e) => setF({ ...f, evidence: e.target.value })} maxLength={500} /></label>
          <label>{tx('Until (up to 12 months)')}<input type="date" value={f.expiresOn} onChange={(e) => setF({ ...f, expiresOn: e.target.value })} /></label>
        </div>
        <fieldset className="stack-sm"><legend>{tx('What they may see')}</legend>
          {scopesAll.map((s) => <label key={s} className="check"><input type="checkbox" checked={scopes.includes(s)} onChange={(e) => setScopes(e.target.checked ? [...scopes, s] : scopes.filter((x) => x !== s))} />{tx(scopeLabel[s] ?? s)}</label>)}
        </fieldset>
        <p className="hint">{tx('A parent\'s access stops at the child\'s 16th birthday. Check the authority document before giving access.')}</p>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save} disabled={!patient}>{tx('Give access')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

// ================================================================== medical certificates
const certKinds: [string, string][] = [['UnfitForWork', 'Unfit for work'], ['LightDuties', 'Light or modified duties'], ['FitToReturn', 'Fit to return'], ['UnfitForStudy', 'Unfit for school or study'], ['CarersLeave', 'Carer\'s leave'], ['FitToFly', 'Fit to fly']];

export function MedCerts() {
  const { can } = useSession();
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [voiding, setVoiding] = useState<any>(null);
  const [reason, setReason] = useState('');
  const load = useCallback(() => { api<any[]>('/api/medcerts/certificates').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const doVoid = async () => { setError(null); try { await api(`/api/medcerts/certificates/${voiding.id}/void`, { body: { reason } }); setVoiding(null); setReason(''); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Medical certificates')}</h1><p className="muted">{tx('Medical certificates and sick notes: numbered, with the clinician\'s registration, printed or shared to the patient portal.')}</p></div>
      {can(Perm.McIssue) && <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Issue a certificate')}</button></div>}
      <Note error={error} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Medical certificates')}>
        <table className="results"><thead><tr><th>{tx('Number')}</th><th>{tx('Patient')}</th><th>{tx('Kind')}</th><th>{tx('Dates')}</th><th>{tx('Clinician')}</th><th>{tx('Portal')}</th><th>{tx('Action')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={7} className="muted">{tx('None yet.')}</td></tr> : rows.map((c) => <tr key={c.id}><td>{c.number}{c.voidedAt && <div className="small error-text">{tx('Void')}: {c.voidReason}</div>}</td><td>{c.patient}</td><td>{tx(c.kindText)}</td>
            <td>{formatDate(c.from)}{c.to !== c.from ? ` – ${formatDate(c.to)}` : ''}</td><td>{c.clinicianName}{c.registration ? <div className="small muted">{c.registration}</div> : null}</td><td>{c.sharedToPortal ? tx('Yes') : tx('No')}</td>
            <td><div className="row"><ExportButton label={tx('PDF')} path={`/api/medcerts/certificates/${c.id}/pdf`} body={{}} formats={['pdf']} className="btn btn-light btn-small" />
              {!c.voidedAt && can(Perm.McIssue) && <button className="btn btn-light btn-small" onClick={() => setVoiding(c)}>{tx('Void')}</button>}</div></td></tr>)}</tbody></table>
      </div>}
      {adding && <IssueCert onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {voiding && <Modal title={tx('Void {0}', voiding.number)} onClose={() => setVoiding(null)}>
        <div className="stack"><label>{tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label><Note error={error} />
          <div className="row"><button className="btn btn-primary" onClick={doVoid}>{tx('Void')}</button><button className="btn btn-light" onClick={() => setVoiding(null)}>{tx('Cancel')}</button></div></div>
      </Modal>}
    </div>
  );
}

function IssueCert({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ kind: 'UnfitForWork', from: todayIso(), to: todayIso(), reason: '', showReason: false, restrictions: '', caringFor: '', clinicianName: '', registration: '', shareToPortal: true });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/medcerts/certificates', { body: { patientId: patient?.id, ...f, restrictions: f.restrictions || null, caringFor: f.caringFor || null, clinicianName: f.clinicianName || null, registration: f.registration || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Issue a certificate')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row">
          <label>{tx('Kind')}<select value={f.kind} onChange={(e) => setF({ ...f, kind: e.target.value })}>{certKinds.map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
          <label>{tx('From')}<input type="date" value={f.from} onChange={(e) => setF({ ...f, from: e.target.value })} /></label>
          <label>{tx('To')}<input type="date" value={f.to} onChange={(e) => setF({ ...f, to: e.target.value })} /></label>
        </div>
        <label>{tx('Medical reason')}<input value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })} maxLength={500} /></label>
        <label className="check"><input type="checkbox" checked={f.showReason} onChange={(e) => setF({ ...f, showReason: e.target.checked })} />{tx('Print the reason on the certificate (only if the patient agrees)')}</label>
        {f.kind === 'LightDuties' && <label>{tx('Restrictions')}<input value={f.restrictions} onChange={(e) => setF({ ...f, restrictions: e.target.value })} maxLength={500} /></label>}
        {f.kind === 'CarersLeave' && <label>{tx('Caring for')}<input value={f.caringFor} onChange={(e) => setF({ ...f, caringFor: e.target.value })} maxLength={150} /></label>}
        <div className="row">
          <label>{tx('Clinician (blank = you)')}<input value={f.clinicianName} onChange={(e) => setF({ ...f, clinicianName: e.target.value })} maxLength={150} /></label>
          <label>{tx('Registration number')}<input value={f.registration} onChange={(e) => setF({ ...f, registration: e.target.value })} maxLength={30} /></label>
        </div>
        <label className="check"><input type="checkbox" checked={f.shareToPortal} onChange={(e) => setF({ ...f, shareToPortal: e.target.checked })} />{tx('Share to the patient portal')}</label>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save} disabled={!patient}>{tx('Issue')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

// ================================================================== record requests
const requesterLabel: Record<string, string> = { Lawyer: 'Lawyer', Police: 'Police', Insurer: 'Insurer', Acc: 'ACC', Coroner: 'Coroner', OtherProvider: 'Other health provider', Employer: 'Employer', Other: 'Other' };
const rrAuthority: Record<string, string> = { PatientConsent: 'Patient\'s written consent', Warrant: 'Search warrant / production order', Statutory: 'Law that requires it', CourtOrder: 'Court order', Other: 'Other' };

export function RecordRequests() {
  const { can } = useSession();
  const [all, setAll] = useState(false);
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [open, setOpen] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(`/api/recordreq/requests?all=${all}`).then(setRows).catch((e) => setError(errText(e))); }, [all]);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Record requests')}</h1><p className="muted">{tx('Requests for patient records from lawyers, police, insurers, ACC and others: authority, due date, fee, pages withheld with reasons, a second-person check and a protected release pack.')}</p></div>
      <div className="row"><label className="check"><input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} />{tx('Show closed requests too')}</label>
        {can(Perm.RrWork) && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Log a request')}</button>}</div>
      <Note error={error} />
      {rows && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Record requests')}>
        <table className="results"><thead><tr><th>{tx('Number')}</th><th>{tx('Patient')}</th><th>{tx('From')}</th><th>{tx('Authority')}</th><th>{tx('Due')}</th><th>{tx('Fee')}</th><th>{tx('Status')}</th><th>{tx('Open')}</th></tr></thead>
          <tbody>{rows.length === 0 ? <tr><td colSpan={8} className="muted">{tx('None open.')}</td></tr> : rows.map((r) => <tr key={r.id}><td>{r.number}</td><td>{r.patient}</td><td>{tx(requesterLabel[r.requesterType] ?? r.requesterType)}: {r.requesterName}{r.organisation ? <div className="small muted">{r.organisation}</div> : null}</td>
            <td>{tx(rrAuthority[r.authority] ?? r.authority)}</td><td className={r.overdue ? 'error-text' : ''}>{formatDate(r.dueOn)}{r.overdue ? ` · ${tx('overdue')}` : ''}</td><td>{r.fee > 0 ? `$${r.fee.toFixed(2)}${r.feePaid ? ` · ${tx('paid')}` : ''}` : '—'}</td><td>{tx(r.status)}</td>
            <td><button className="btn btn-light btn-small" onClick={() => setOpen(r.id)}>{tx('Open')}</button></td></tr>)}</tbody></table>
      </div>}
      {adding && <NewRecordRequest onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {open && <RecordRequestDetail id={open} onClose={() => { setOpen(null); load(); }} />}
    </div>
  );
}

function NewRecordRequest({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ requesterType: 'Lawyer', requesterName: '', organisation: '', contact: '', authority: 'PatientConsent', authorityRef: '', scope: '', receivedOn: todayIso(), fee: '0' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/recordreq/requests', { body: { patientId: patient?.id, ...f, organisation: f.organisation || null, contact: f.contact || null, authorityRef: f.authorityRef || null, fee: Number(f.fee) || 0 } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Log a record request')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row">
          <label>{tx('Requester')}<select value={f.requesterType} onChange={(e) => setF({ ...f, requesterType: e.target.value })}>{Object.entries(requesterLabel).map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
          <label>{tx('Name')}<input value={f.requesterName} onChange={(e) => setF({ ...f, requesterName: e.target.value })} maxLength={150} /></label>
          <label>{tx('Organisation')}<input value={f.organisation} onChange={(e) => setF({ ...f, organisation: e.target.value })} maxLength={150} /></label>
          <label>{tx('Contact')}<input value={f.contact} onChange={(e) => setF({ ...f, contact: e.target.value })} maxLength={200} /></label>
        </div>
        <div className="row">
          <label>{tx('Authority')}<select value={f.authority} onChange={(e) => setF({ ...f, authority: e.target.value })}>{Object.entries(rrAuthority).map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
          <label>{tx('Reference')}<input value={f.authorityRef} onChange={(e) => setF({ ...f, authorityRef: e.target.value })} maxLength={100} /></label>
          <label>{tx('Received')}<input type="date" value={f.receivedOn} onChange={(e) => setF({ ...f, receivedOn: e.target.value })} /></label>
          <label>{tx('Fee ($)')}<input type="number" min={0} step="0.01" value={f.fee} onChange={(e) => setF({ ...f, fee: e.target.value })} /></label>
        </div>
        <label>{tx('What is asked for')}<textarea rows={3} value={f.scope} onChange={(e) => setF({ ...f, scope: e.target.value })} maxLength={1000} /></label>
        <p className="hint">{tx('The due date follows the privacy law for your country (NZ: 20 working days). Fees: check what the law allows for this requester.')}</p>
        <Note error={error} />
        <div className="row"><button className="btn btn-primary" onClick={save} disabled={!patient}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </div>
    </Modal>
  );
}

function RecordRequestDetail({ id, onClose }: { id: string; onClose: () => void }) {
  const { can } = useSession();
  const [d, setD] = useState<any>(null);
  const [items, setItems] = useState<Record<string, { include: boolean; withholdPages: string; withholdReason: string }>>({});
  const [refusal, setRefusal] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => {
    api(`/api/recordreq/requests/${id}`).then((x) => {
      setD(x);
      const m: Record<string, { include: boolean; withholdPages: string; withholdReason: string }> = {};
      for (const doc of x.documents) if (doc.chosen) m[doc.id] = { include: doc.chosen.include, withholdPages: doc.chosen.withholdPages ?? '', withholdReason: doc.chosen.withholdReason ?? '' };
      setItems(m);
    }).catch((e) => setError(errText(e)));
  }, [id]);
  useEffect(load, [load]);
  const saveItems = async () => {
    setError(null); setMsg(null);
    try { await api(`/api/recordreq/requests/${id}/items`, { body: { items: Object.entries(items).map(([documentId, v]) => ({ documentId, ...v, withholdPages: v.withholdPages || null, withholdReason: v.withholdReason || null })) } }); setMsg(tx('Documents saved.')); load(); }
    catch (e) { setError(errText(e)); }
  };
  const decide = async (status: string, feePaid = false) => {
    setError(null); setMsg(null);
    try { await api(`/api/recordreq/requests/${id}/decide`, { body: { status, refusalReason: refusal || null, feePaid } }); setMsg(tx('Saved.')); load(); } catch (e) { setError(errText(e)); }
  };
  if (!d) return <Modal title={tx('Record request')} onClose={onClose}><p>{tx('Loading…')}</p><Note error={error} /></Modal>;
  const r = d.request;
  const closed = ['Released', 'Refused', 'Withdrawn'].includes(r.status);
  return (
    <Modal title={`${r.number} · ${tx(requesterLabel[r.requesterType] ?? r.requesterType)}: ${r.requesterName}`} onClose={onClose} wide>
      <div className="stack">
        <p>{tx('Status')}: <strong>{tx(r.status)}</strong> · {tx('Due')} {formatDate(r.dueOn)} · {tx(rrAuthority[r.authority] ?? r.authority)}{r.authorityRef ? ` ${r.authorityRef}` : ''}{r.checkedBy ? ` · ${tx('checked by')} ${r.checkedBy}` : ''}</p>
        <p className="small">{r.scope}</p>
        <h3>{tx('Documents to release')}</h3>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Documents')}>
          <table className="results"><thead><tr><th>{tx('Release')}</th><th>{tx('Document')}</th><th>{tx('Pages to withhold')}</th><th>{tx('Reason withheld')}</th></tr></thead>
            <tbody>{d.documents.length === 0 ? <tr><td colSpan={4} className="muted">{tx('The patient has no documents on file.')}</td></tr> : d.documents.map((doc: any) => {
              const it = items[doc.id];
              const set = (v: Partial<{ include: boolean; withholdPages: string; withholdReason: string }>) => setItems({ ...items, [doc.id]: { ...(it ?? { include: true, withholdPages: '', withholdReason: '' }), ...v } });
              return <tr key={doc.id}><td><input type="checkbox" aria-label={tx('Release {0}', doc.title)} checked={!!it?.include} disabled={closed} onChange={(e) => set({ include: e.target.checked })} /></td>
                <td>{doc.title}<div className="small muted">{doc.category} · {formatDate(doc.uploadedAt)}{doc.contentType !== 'application/pdf' ? ` · ${tx('not a PDF – sent separately')}` : ''}</div></td>
                <td><input value={it?.withholdPages ?? ''} placeholder="2, 5-6" disabled={closed || !it?.include} onChange={(e) => set({ withholdPages: e.target.value })} aria-label={tx('Pages to withhold')} /></td>
                <td><input value={it?.withholdReason ?? ''} disabled={closed || !it?.include} onChange={(e) => set({ withholdReason: e.target.value })} aria-label={tx('Reason withheld')} /></td></tr>;
            })}</tbody></table>
        </div>
        {!closed && can(Perm.RrWork) && <div><button className="btn btn-light" onClick={saveItems}>{tx('Save documents')}</button></div>}
        {!closed && <div className="stack-sm">
          <h3>{tx('Decision')}</h3>
          <div className="row">
            {r.fee > 0 && !r.feePaid && <button className="btn btn-light" onClick={() => decide(r.status === 'Received' ? 'Checking' : 'AwaitingFee', true)}>{tx('Fee paid')}</button>}
            {can(Perm.RrRelease) && <button className="btn btn-primary" onClick={() => decide('Ready')}>{tx('Second-person check: ready to release')}</button>}
            <button className="btn btn-light" onClick={() => decide('Withdrawn')}>{tx('Withdrawn')}</button>
          </div>
          <div className="row"><label className="grow">{tx('Reason for refusing')}<input value={refusal} onChange={(e) => setRefusal(e.target.value)} maxLength={1000} /></label><button className="btn btn-light" onClick={() => decide('Refused')}>{tx('Refuse')}</button></div>
        </div>}
        {(r.status === 'Ready' || r.status === 'Released') && can(Perm.RrRelease) && <ExportButton label={tx('Download the release pack (password-protected PDF)')} path={`/api/recordreq/requests/${id}/pack`} body={{}} formats={['pdf']} />}
        <Note error={error} msg={msg} />
      </div>
    </Modal>
  );
}

// ================================================================== US ONC readiness
export function OncReadinessPage() {
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/admin/onc').then(setD).catch((e) => setError(errText(e))); }, []);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('US certification readiness (ONC)')}</h1>
        <p className="muted">{tx('A self-check against the US ONC Health IT certification criteria, for US buyers and testing labs. This is not certification: that needs an ONC-Authorized Testing Lab and Certification Body. Gaps are listed plainly.')}</p></div>
      <Note error={error} />
      {d && <>
        <div className="tiles"><div className="tile"><strong>{d.built}</strong><span>{tx('built')}</span></div><div className="tile"><strong>{d.partly}</strong><span>{tx('partly')}</span></div><div className="tile warn"><strong>{d.notBuilt}</strong><span>{tx('not built')}</span></div></div>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Criteria')}>
          <table className="results"><thead><tr><th>{tx('Criterion')}</th><th>{tx('What it is')}</th><th>{tx('Status')}</th><th>{tx('What BrightPAS has')}</th><th>{tx('Still needed')}</th></tr></thead>
            <tbody>{d.criteria.map((c: any, i: number) => <tr key={i}><td>{c.id}</td><td>{tx(c.title)}</td><td className={c.status === 'Built' ? 'ok-text' : c.status === 'Not built' ? 'error-text' : ''}>{tx(c.status)}</td><td>{tx(c.have)}</td><td>{tx(c.missing)}</td></tr>)}</tbody></table>
        </div>
      </>}
    </div>
  );
}
