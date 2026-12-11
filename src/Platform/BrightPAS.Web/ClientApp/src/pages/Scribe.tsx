import { useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { addDays, api, errText, nzDateTime, Perm, todayIso, type PatientSummary } from '../api';
import { useSession } from '../App';
import PatientPicker from '../components/PatientPicker';
import Modal, { EditInPopup } from '../components/Modal';
import { tx } from '../i18n';

export const CONTEXTS: [string, string][] = [['Consultation', 'Consultation'], ['PreAnaesthetic', 'Pre-anaesthetic assessment'], ['PreAdmission', 'Nurse pre-admission call'], ['TriageCall', 'Triage phone call'],
  ['PostOpReview', 'Post-op review / follow-up call'], ['Discharge', 'Discharge'], ['FollowUpCall', 'Follow-up call']];
export const STATUS: Record<string, string> = { Recording: 'Recording', Recorded: 'Recorded – to transcribe', Transcribed: 'Transcribed – to draft', Drafted: 'Draft – to review and sign', Signed: 'Signed', Discarded: 'Discarded' };

/** BrightPAS Scribe: sessions, templates (governance approval), custom dictionary, accuracy audit and settings. */
export default function Scribe() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? (can(Perm.ScribeUse) ? 'sessions' : 'templates');
  const tabs: [string, string][] = [...(can(Perm.ScribeUse) ? [['sessions', 'My sessions'] as [string, string]] : []), ['templates', 'Templates'], ['dictionary', 'Dictionary'], ['accuracy', 'Accuracy'], ...(can(Perm.ScribeManage) ? [['settings', 'Settings'] as [string, string]] : [])];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Scribe')}</h1><p className="muted">{tx('AI dictation and ambient documentation. Everything the scribe writes is a draft until the clinician checks and signs it.')}</p></div>
      <section className="card stack">
        <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{t}</button>)}</div>
        {tab === 'sessions' && <Sessions />}
        {tab === 'templates' && <Templates />}
        {tab === 'dictionary' && <Dictionary />}
        {tab === 'accuracy' && <Accuracy />}
        {tab === 'settings' && <Settings />}
      </section>
    </div>
  );
}

function Sessions() {
  const [params] = useSearchParams();
  const nav = useNavigate();
  const [rows, setRows] = useState<any[] | null>(null);
  const [templates, setTemplates] = useState<any[]>([]);
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [context, setContext] = useState(params.get('context') ?? 'Consultation');
  const [template, setTemplate] = useState('');
  const [error, setError] = useState<string | null>(null);
  const bookingId = params.get('bookingId');
  useEffect(() => {
    api<any[]>('/api/scribe/sessions').then(setRows).catch((e) => setError(errText(e)));
    api<any[]>('/api/scribe/templates').then((t) => setTemplates(t.filter((x) => x.status === 'Approved'))).catch(() => undefined);
    const pid = params.get('patientId');
    if (pid) api(`/api/patients/${pid}`).then(setPatient).catch(() => undefined);
  }, []); // eslint-disable-line react-hooks/exhaustive-deps
  const PREFERRED: Record<string, string> = { Consultation: 'CONSULT', PreAnaesthetic: 'PREANAES', PreAdmission: 'PREADMIT', TriageCall: 'TRIAGE', PostOpReview: 'POSTOP', Discharge: 'DISCHARGE', FollowUpCall: 'POSTOP' };
  const fits = templates.filter((t) => t.context === context).sort((a, b) => (a.code === PREFERRED[context] ? -1 : b.code === PREFERRED[context] ? 1 : 0));
  useEffect(() => { if (!fits.some((t) => t.id === template)) setTemplate(fits[0]?.id ?? templates[0]?.id ?? ''); }, [context, templates]); // eslint-disable-line react-hooks/exhaustive-deps
  const start = async () => {
    setError(null);
    try { const r = await api('/api/scribe/sessions', { body: { patientId: patient!.id, bookingId: bookingId || null, context, templateId: template } }); nav(`/scribe/${r.id}`); }
    catch (x) { setError(errText(x)); }
  };
  return (
    <div className="stack">
      <div className="card subtle stack"><h2>{tx('Start a scribe session')}</h2>
        <div className="form-grid"><PatientPicker value={patient} onChange={setPatient} />
          <label>{tx('Type')}<select value={context} onChange={(e) => setContext(e.target.value)}>{CONTEXTS.map(([k, l]) => <option key={k} value={k}>{l}</option>)}</select></label>
          <label>{tx('Template')}<select value={template} onChange={(e) => setTemplate(e.target.value)}>{(fits.length ? fits : templates).map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></label></div>
        {bookingId && <p className="small muted">{tx('Linked to the booking – the signed note also goes into the clinical record.')}</p>}
        <div><button className="btn btn-primary" disabled={!patient || !template} onClick={start}>{tx('Start')}</button></div></div>
      {error && <p className="error" role="alert">{error}</p>}
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No sessions yet.')}</p> : (
        <table className="results"><thead><tr><th>{tx('Started')}</th><th>{tx('Patient')}</th><th>{tx('Type')}</th><th>{tx('Status')}</th><th>{tx('Edited')}</th></tr></thead>
          <tbody>{rows.map((r) => <tr key={r.id}><td><Link to={`/scribe/${r.id}`}>{nzDateTime(r.createdAt)}</Link></td><td>{r.patient?.name}<div className="small muted">{tx('NHI')}{' '}{r.patient?.nhi ?? '—'}</div></td>
            <td>{CONTEXTS.find(([k]) => k === r.context)?.[1]}{r.provider === 'Medow' && <span className="pill">{tx('Medow')}</span>}</td><td>{STATUS[r.status]}</td><td>{r.editPercent != null ? `${r.editPercent}%` : ''}</td></tr>)}</tbody></table>)}
    </div>
  );
}

function Templates() {
  const { can } = useSession();
  const [rows, setRows] = useState<any[]>([]);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = () => api<any[]>('/api/scribe/templates').then(setRows).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  const act = async (fn: () => Promise<any>, ok: string) => { setError(null); setMsg(null); try { await fn(); setMsg(ok); load(); return true; } catch (x) { setError(errText(x)); return false; } };
  return (
    <div className="stack">
      <p className="hint">{tx('Templates decide the sections of the draft. Any change needs approval by clinical governance (not the author) before clinicians can use it.')}</p>
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <table className="results"><thead><tr><th>{tx('Template')}</th><th>{tx('Type')}</th><th>{tx('Version')}</th><th>{tx('Status')}</th><th></th></tr></thead>
        <tbody>{rows.map((t) => <tr key={t.id}><td>{t.name}<div className="small muted">{t.code}</div></td><td>{CONTEXTS.find(([k]) => k === t.context)?.[1]}</td><td>{t.version}</td>
          <td>{t.status === 'Approved' ? <span className="pill green">{tx('Approved')}</span> : <span className="pill amber">{t.status}</span>}<div className="small muted">{t.approvedBy ? `${t.approvedBy}` : tx('changed by {0}', t.updatedBy)}</div></td>
          <td className="row">{can(Perm.ScribeManage) && <button className="btn btn-link" onClick={() => setEdit({ ...t })}>{tx('Edit')}</button>}
            {can(Perm.ScribeApprove) && t.status !== 'Approved' && <button className="btn btn-link" onClick={() => act(() => api(`/api/scribe/templates/${t.id}/approve`, { body: { approve: true } }), `${t.name} approved.`)}>{tx('Approve')}</button>}
            {can(Perm.ScribeApprove) && t.status === 'Approved' && <button className="btn btn-link danger" onClick={() => act(() => api(`/api/scribe/templates/${t.id}/approve`, { body: { approve: false } }), `${t.name} retired.`)}>{tx('Retire')}</button>}</td></tr>)}</tbody></table>
      {can(Perm.ScribeManage) && !edit && <div><button className="btn btn-light" onClick={() => setEdit({ code: '', name: '', context: 'Consultation', sections: '' })}>{tx('New template')}</button></div>}
      {edit && <Modal title={edit.id ? `Edit ${edit.name}` : tx('New template')} onClose={() => setEdit(null)}><div className="form-grid">
        <label>{tx('Code')}<input value={edit.code} onChange={(e) => setEdit({ ...edit, code: e.target.value })} /></label>
        <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
        <label>{tx('Type')}<select value={edit.context} onChange={(e) => setEdit({ ...edit, context: e.target.value })}>{CONTEXTS.map(([k, l]) => <option key={k} value={k}>{l}</option>)}</select></label></div>
        <label>{tx('Sections – one per line, "Heading: what to put here"')}<textarea rows={8} value={edit.sections} onChange={(e) => setEdit({ ...edit, sections: e.target.value })} /></label>
        <div className="row"><button className="btn btn-primary" onClick={async () => { if (await act(() => api(edit.id ? `/api/scribe/templates/${edit.id}` : '/api/scribe/templates', { method: edit.id ? 'PUT' : 'POST', body: edit }), 'Saved – awaiting approval.')) setEdit(null); }}>{tx('Save')}</button>
          <button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div></Modal>}
    </div>
  );
}

function Dictionary() {
  const { can } = useSession();
  const [d, setD] = useState<any>(null);
  const [f, setF] = useState<any>({ term: '', soundsLike: '', category: 'Clinician' });
  const [filter, setFilter] = useState('');
  const [error, setError] = useState<string | null>(null);
  const load = () => api('/api/scribe/dictionary').then(setD).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  const save = async () => { setError(null); try { await api(f.id ? `/api/scribe/dictionary/${f.id}` : '/api/scribe/dictionary', { method: f.id ? 'PUT' : 'POST', body: f }); setF({ term: '', soundsLike: '', category: f.category }); load(); } catch (x) { setError(errText(x)); } };
  if (!d) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  const rows = d.terms.filter((t: any) => !filter || (t.term + ' ' + (t.soundsLike ?? '') + ' ' + t.category).toLowerCase().includes(filter.toLowerCase()));
  return (
    <div className="stack">
      <p className="hint">{tx('Names and words the speech engine must spell correctly – clinicians, staff, practices, suppliers, medicines, procedures, places and te reo Māori kupu. "Sounds like" lists what the engine tends to write instead (comma-separated).')}</p>
      {error && <p className="error" role="alert">{error}</p>}
      {can(Perm.ScribeManage) && <EditInPopup editing={!!f.id} title={tx('Edit {0}', f.term)} onClose={() => setF({ term: '', soundsLike: '', category: f.category })} className="card subtle form-grid">
        <label>{tx('Term')}<input value={f.term} onChange={(e) => setF({ ...f, term: e.target.value })} /></label>
        <label>{tx('Sounds like')}<input value={f.soundsLike ?? ''} onChange={(e) => setF({ ...f, soundsLike: e.target.value })} /></label>
        <label>{tx('Category')}<select value={f.category} onChange={(e) => setF({ ...f, category: e.target.value })}>{d.categories.map((c: string) => <option key={c}>{c}</option>)}</select></label>
        <div className="row"><button className="btn btn-primary" onClick={save}>{f.id ? tx('Save') : tx('Add term')}</button>{f.id && <button className="btn btn-light" onClick={() => setF({ term: '', soundsLike: '', category: f.category })}>{tx('Cancel')}</button>}</div></EditInPopup>}
      <label>{tx('Find')}<input value={filter} onChange={(e) => setFilter(e.target.value)} /></label>
      <table className="results compact"><thead><tr><th>{tx('Term')}</th><th>{tx('Sounds like')}</th><th>{tx('Category')}</th><th></th></tr></thead>
        <tbody>{rows.map((t: any) => <tr key={t.id}><td>{t.term}</td><td className="small">{t.soundsLike}</td><td>{t.category}</td>
          <td>{can(Perm.ScribeManage) && <span className="row"><button className="btn btn-link" onClick={() => setF({ ...t, soundsLike: t.soundsLike ?? '' })}>{tx('Edit')}</button>
            <button className="btn btn-link danger" onClick={async () => { await api(`/api/scribe/dictionary/${t.id}`, { method: 'DELETE' }).catch((x) => setError(errText(x))); load(); }}>{tx('Remove')}</button></span>}</td></tr>)}</tbody></table>
    </div>
  );
}

function Accuracy() {
  const [to, setTo] = useState(todayIso());
  const [from, setFrom] = useState(addDays(todayIso(), -90));
  const [rows, setRows] = useState<any[] | null>(null);
  useEffect(() => { setRows(null); api<any[]>(`/api/scribe/accuracy?from=${from}&to=${to}`).then(setRows).catch(() => setRows([])); }, [from, to]);
  return (
    <div className="stack">
      <p className="hint">{tx('How much clinicians changed the AI draft before signing (word-level). High numbers point to template, dictionary or engine problems – review with the accuracy audit and report errors as incidents.')}</p>
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label></div>
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No signed sessions in this range.')}</p> : (
        <table className="results"><thead><tr><th>{tx('Clinician')}</th><th>{tx('Speech / drafting engine')}</th><th>{tx('Signed notes')}</th><th>{tx('Average edited')}</th><th>{tx('Most edited')}</th></tr></thead>
          <tbody>{rows.map((r, i) => <tr key={i}><td>{r.clinician}</td><td className="small">{r.engine}</td><td>{r.sessions}</td><td>{r.meanEditPercent}%</td><td>{r.maxEditPercent}%</td></tr>)}</tbody></table>)}
    </div>
  );
}

function Settings() {
  const [d, setD] = useState<any>(null);
  const [f, setF] = useState<any>(null);
  const [token, setToken] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = () => api('/api/scribe/settings').then((x) => { setD(x); setF({ ...x.settings, speechKey: '', draftKey: '' }); }).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  if (!f) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  const v = (k: string) => f[k] ?? '';
  const save = async () => { setError(null); setMsg(null); try { await api('/api/scribe/settings', { method: 'PUT', body: f }); setMsg(tx('Settings saved.')); load(); } catch (x) { setError(errText(x)); } };
  const cloud = f.speech === 'Cloud' || f.draft === 'CloudClaude';
  return (
    <div className="stack">
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <p className={d.audio.ok ? 'small ok-text' : 'small error-text'}>{tx('Audio folder (encrypted):')}{' '}{d.audio.detail}</p>
      <label>{tx('Scribe used at this facility')}<select value={f.provider} onChange={(e) => setF({ ...f, provider: e.target.value })}>
        <option value="BrightPas">{tx('BrightPAS Scribe (default)')}</option><option value="Medow">{tx('Medow Health (external)')}</option><option value="Off">{tx('Off')}</option></select></label>
      <h2>{tx('Speech engine (speech to text)')}</h2>
      <div className="form-grid">
        <label>{tx('Where')}<select value={f.speech} onChange={(e) => setF({ ...f, speech: e.target.value })}><option value="Off">{tx('Off')}</option><option value="OnSite">{tx('On site (PAS-SPEECH server)')}</option><option value="Cloud">{tx('Cloud service (audio leaves TDS)')}</option></select></label>
        {f.speech !== 'Off' && <><label>{tx('Address (OpenAI-compatible transcription API)')}<input value={v('speechUrl')} onChange={(e) => setF({ ...f, speechUrl: e.target.value })} placeholder={tx('http://pas-speech:8000')} /></label>
          <label>{tx('Model')}<input value={v('speechModel')} onChange={(e) => setF({ ...f, speechModel: e.target.value })} placeholder={tx('whisper-1 / large-v3')} /></label>
          <label>{tx('Key')}{' '}{d.settings.speechKeySet && tx('(set – leave blank to keep)')}<input type="password" value={f.speechKey} onChange={(e) => setF({ ...f, speechKey: e.target.value })} autoComplete="off" /></label></>}
      </div>
      <h2>{tx('Drafting engine (transcript to note)')}</h2>
      <div className="form-grid">
        <label>{tx('How')}<select value={f.draft} onChange={(e) => setF({ ...f, draft: e.target.value })}><option value="TemplateOnly">{tx('Template only – no AI (transcript under the headings)')}</option>
          <option value="OnSite">{tx('On-site language model (option A)')}</option><option value="CloudClaude">{tx('Claude API – de-identified transcript (option B)')}</option></select></label>
        {f.draft !== 'TemplateOnly' && <><label>{tx('Address')}<input value={v('draftUrl')} onChange={(e) => setF({ ...f, draftUrl: e.target.value })} placeholder={f.draft === 'CloudClaude' ? tx('https://api.anthropic.com') : tx('http://pas-speech:8001')} /></label>
          <label>{tx('Model')}<input value={v('draftModel')} onChange={(e) => setF({ ...f, draftModel: e.target.value })} /></label>
          <label>{tx('Key')}{' '}{d.settings.draftKeySet && tx('(set – leave blank to keep)')}<input type="password" value={f.draftKey} onChange={(e) => setF({ ...f, draftKey: e.target.value })} autoComplete="off" /></label></>}
      </div>
      {cloud && <label>{tx('Privacy impact assessment addendum / supplier assessment reference (required for cloud)')}<input value={v('cloudPrivacyReference')} onChange={(e) => setF({ ...f, cloudPrivacyReference: e.target.value })} /></label>}
      {cloud && d.settings.cloudApprovedBy && <p className="small muted">{tx('Cloud processing recorded by')}{' '}{d.settings.cloudApprovedBy}, {nzDateTime(d.settings.cloudApprovedAt)}{tx('. Patient names, NHI, dates of birth, phone numbers and addresses are replaced before drafting and put back inside BrightPAS.')}</p>}
      <h2>{tx('Medow Health (optional external scribe)')}</h2>
      <div className="form-grid">
        <label>{tx('Privacy impact assessment addendum')}<input value={v('medowPiaReference')} onChange={(e) => setF({ ...f, medowPiaReference: e.target.value })} /></label>
        <label>{tx('HISF supplier assessment')}<input value={v('medowSupplierAssessment')} onChange={(e) => setF({ ...f, medowSupplierAssessment: e.target.value })} /></label>
        <label>{tx('Data processing agreement')}<input value={v('medowAgreementReference')} onChange={(e) => setF({ ...f, medowAgreementReference: e.target.value })} /></label>
        <label>{tx('Medow launch address')}<input value={v('medowLaunchUrl')} onChange={(e) => setF({ ...f, medowLaunchUrl: e.target.value })} placeholder={tx('https://…')} /></label>
      </div>
      <div className="row"><button className="btn btn-light btn-small" onClick={async () => { try { setToken((await api('/api/scribe/settings/token', { body: {} })).token); } catch (x) { setError(errText(x)); } }}>{tx('New token for returning drafts')}</button>
        {d.settings.inboundTokenSet && !token && <span className="small muted">{tx('A token is set.')}</span>}
        {token && <span className="small">{tx('Give this to the external scribe now (shown once):')}{' '}<code>{token}</code>{' '}{tx('– it posts drafts to /api/scribe/inbound.')}</span>}</div>
      <h2>{tx('Audio')}</h2>
      <label>{tx('Keep audio after signing (days, 0 = delete when signed)')}<input type="number" value={f.audioRetentionDays} onChange={(e) => setF({ ...f, audioRetentionDays: Number(e.target.value) })} /></label>
      <div><button className="btn btn-primary" onClick={save}>{tx('Save settings')}</button></div>
    </div>
  );
}
