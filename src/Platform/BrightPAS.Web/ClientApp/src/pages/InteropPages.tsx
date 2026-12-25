import { useState } from 'react';
import { api, errText, fileToText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import PatientPicker from '../components/PatientPicker';
import { Form, post, Table, useFrame, useLoad, usePatient, warn } from '../components/SpecKit';
import { tx } from '../i18n';

// Interoperability (0.75.0, ADR 0092): national record exchange, terminology service, openEHR.

const NETWORKS: [string, string][] = [['NzHie', 'NZ health information exchange'], ['AuMyHealthRecord', 'My Health Record (Australia)'], ['UkGpConnect', 'GP Connect / shared care record (UK)'], ['UsTefca', 'TEFCA / Carequality (US)'], ['Other', 'Other exchange']];
const put = (url: string, body: unknown) => api(url, { method: 'PUT', body });
const statusPill = (s: string) => (s === 'Failed' ? <span className="pill red">{tx('Failed')}</span> : s === 'Sent' ? <span className="pill green">{tx('Sent')}</span> : tx(s === 'Ready' ? 'Ready (file)' : s));

export function Exchange() {
  const { can } = useSession();
  const f = useFrame('patient', [['patient', 'Patient'], ['inbox', 'Received summaries'], ['settings', 'Settings']]);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const [tick, setTick] = useState(0);
  const pd = useLoad<any>(f.current === 'patient' && patient ? `/api/exchange/patients/${patient.id}` : null, f.tick + tick);
  const inbox = useLoad<any[]>(f.current === 'inbox' ? '/api/exchange/inbox?all=true' : null, f.tick + tick);
  const settings = useLoad<any>('/api/exchange/settings', f.tick);
  const [error, setError] = useState<string | null>(null);
  const act = async (fn: () => Promise<unknown>) => { setError(null); try { await fn(); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const share = can(Perm.XchgShare);
  const receive = can(Perm.XchgReceive);
  const optForm: Form = { title: tx('Record an opt-out'), button: 'Save', fields: [{ k: 'reason', label: 'What the patient asked for', type: 'textarea' }],
    send: (v) => post(`/api/exchange/patients/${patient!.id}/optout`, { optOut: true, reason: v.reason }) };
  const receiveForm: Form = { title: tx('Add a received summary'), button: 'Add', fields: [{ k: 'source', label: 'From (provider or service)' }, { k: 'json', label: 'FHIR bundle (paste the JSON)', type: 'textarea' }],
    send: (v) => post('/api/exchange/inbox', { source: v.source, json: v.json, patientId: null }) };
  const reviewForm = (id: string, accept: boolean): Form => ({ title: tx(accept ? 'Mark as reviewed' : 'Reject'), button: accept ? 'Mark reviewed' : 'Reject', fields: [{ k: 'note', label: 'Note (optional)', type: 'textarea' }],
    send: (v) => post(`/api/exchange/inbox/${id}/review`, { accept, patientId: accept && !(inbox.data ?? []).find((r) => r.item.id === id)?.item.patientId ? patient?.id ?? null : null, note: v.note || null }) });
  const upload = async (file?: File) => { if (!file) return; await act(async () => post('/api/exchange/inbox', { source: file.name, json: await fileToText(file), patientId: null })); };
  const settingsForm = (s: any): Form => ({ title: tx('Exchange settings'), button: 'Save',
    fields: [{ k: 'network', label: 'Network', type: 'select', options: NETWORKS, initial: s.network }, { k: 'endpoint', label: 'Endpoint (https address, optional)', initial: s.endpoint ?? '' }, { k: 'enabled', label: 'Send to the exchange (off = files only)', type: 'check', initial: String(s.enabled) }],
    send: (v) => put('/api/exchange/settings', { network: v.network, endpoint: v.endpoint || null, enabled: v.enabled === 'true' }) });
  const d = pd.data;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('National record exchange')}</h1><p className="muted">{tx('Share a patient summary with the national exchange and take in summaries from other providers. Received summaries are read by a clinician; nothing is merged automatically.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {settings.data && <p className="small muted">{settings.data.enabled ? `${tx('Sending to')} ${settings.data.networkName}.` : tx('Sending is off: summaries are saved as files to download.')}</p>}
      {f.current === 'patient' && <div className="stack">
        <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
        {patient && d && <>
          {d.optOut ? <div className="notice" role="status">{tx('Opted out of sharing:')} {d.optOut.reason} ({d.optOut.by}, {nzDateTime(d.optOut.at)})</div> : null}
          {share && <div className="row">
            {!d.optOut && <><button className="btn" onClick={() => act(() => post('/api/exchange/shares', { patientId: patient.id, kind: 'Summary' }))}>{tx('Share a patient summary')}</button>
              <button className="btn btn-light" onClick={() => act(() => post('/api/exchange/shares', { patientId: patient.id, kind: 'Discharge' }))}>{tx('Share a discharge summary')}</button>
              <button className="btn btn-light" onClick={() => f.setForm(optForm)}>{tx('Record an opt-out')}</button></>}
            {d.optOut && <button className="btn btn-light" onClick={() => act(() => post(`/api/exchange/patients/${patient.id}/optout`, { optOut: false }))}>{tx('Remove the opt-out')}</button>}
          </div>}
          {d.shares.length === 0 ? <p>{tx('Nothing shared for this patient.')}</p> : <Table label="Shares" heads={['Made', 'Kind', 'To', 'Status', '']}>
            {d.shares.map((s: any) => <tr key={s.id}><td>{nzDateTime(s.createdAt)} {s.createdBy}</td><td>{tx(s.kind === 'Discharge' ? 'Discharge summary' : 'Patient summary')}</td><td>{s.destination}</td><td>{statusPill(s.status)}{s.error && <div className="small">{s.error}</div>}</td>
              <td>{share && s.status !== 'Withdrawn' && <div className="row"><ExportButton label={tx('Download')} path={`/api/exchange/shares/${s.id}/download`} body={{}} className="btn btn-light btn-small" />
                {settings.data?.enabled && s.status !== 'Sent' && <button className="btn btn-light btn-small" onClick={() => act(() => post(`/api/exchange/shares/${s.id}/send`, {}))}>{tx('Send again')}</button>}
                <button className="btn btn-light btn-small" onClick={() => act(() => post(`/api/exchange/shares/${s.id}/withdraw`, {}))}>{tx('Withdraw')}</button></div>}</td></tr>)}
          </Table>}
        </>}
      </div>}
      {f.current === 'inbox' && <div className="stack">
        {receive && <div className="row"><button className="btn" onClick={() => f.setForm(receiveForm)}>{tx('Add a received summary')}</button>
          <label>{tx('Or import a file')}<input type="file" accept=".json" onChange={(e) => upload(e.target.files?.[0])} /></label></div>}
        <p className="small muted">{tx('Summaries are matched to a patient by NHI or national number. For one that did not match, choose the patient on the Patient tab first, then mark it reviewed.')}</p>
        {inbox.data && (inbox.data.length === 0 ? <p>{tx('No summaries received.')}</p> : <Table label="Received summaries" heads={['Received', 'From', 'Patient', 'What it says', 'Status', '']}>
          {inbox.data.map(({ item: r, patient: name }) => <tr key={r.id}><td>{nzDateTime(r.receivedAt)}</td><td>{r.source}</td><td>{name ?? warn(tx('Not matched'))}{name && <div className="small">{tx('by')} {r.matchedBy}</div>}</td>
            <td className="pre-line">{r.summary || '–'}</td><td>{tx(r.status)}{r.reviewedBy && <div className="small">{r.reviewedBy} {nzDateTime(r.reviewedAt)}</div>}</td>
            <td>{receive && r.status === 'New' && <div className="row"><button className="btn btn-small" disabled={!r.patientId && !patient} onClick={() => f.setForm(reviewForm(r.id, true))}>{tx('Mark reviewed')}</button>
              <button className="btn btn-light btn-small" onClick={() => f.setForm(reviewForm(r.id, false))}>{tx('Reject')}</button></div>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'settings' && settings.data && <section className="card stack">
        <p>{tx('Network:')} {settings.data.networkName}<br />{tx('Endpoint:')} {settings.data.endpoint ?? '–'}<br />{tx('Sending:')} {settings.data.enabled ? tx('On') : tx('Off (files only)')}</p>
        {can(Perm.XchgManage) && <div className="row"><button className="btn" onClick={() => f.setForm(settingsForm(settings.data))}>{tx('Change settings')}</button></div>}
      </section>}
      {f.modal}
    </div>
  );
}

const RELS: [string, string][] = [['Equivalent', 'Equivalent'], ['Broader', 'Broader'], ['Narrower', 'Narrower'], ['Related', 'Related']];

export function Terminology() {
  const { can } = useSession();
  const f = useFrame('search', [['search', 'Find a code'], ['check', 'Check and translate'], ['systems', 'Code systems'], ['valuesets', 'Value sets']]);
  const manage = can(Perm.TermManage);
  const systems = useLoad<any[]>('/api/terminology/systems', f.tick);
  const sets = useLoad<any[]>(f.current === 'valuesets' || f.current === 'check' ? '/api/terminology/valuesets' : null, f.tick);
  const [text, setText] = useState('');
  const [system, setSystem] = useState('');
  const [results, setResults] = useState<any[] | null>(null);
  const [look, setLook] = useState<any | null>(null);
  const [check, setCheck] = useState({ system: '', code: '', valueSet: '', target: '' });
  const [checked, setChecked] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [importFor, setImportFor] = useState('');
  const [imported, setImported] = useState<string | null>(null);
  const sysOptions = (systems.data ?? []).map((s) => [s.system.code, `${s.system.code} – ${s.system.name}`] as [string, string]);
  const run = async (fn: () => Promise<void>) => { setError(null); try { await fn(); } catch (e) { setError(errText(e)); } };
  const search = () => run(async () => { setLook(null); setResults(await api(`/api/terminology/search?system=${encodeURIComponent(system)}&text=${encodeURIComponent(text)}`)); });
  const lookup = (s: string, c: string) => run(async () => setLook(await api(`/api/terminology/lookup?system=${encodeURIComponent(s)}&code=${encodeURIComponent(c)}`)));
  const doCheck = () => run(async () => {
    const v = await api<any>(`/api/terminology/validate?system=${encodeURIComponent(check.system)}&code=${encodeURIComponent(check.code)}&valueSet=${encodeURIComponent(check.valueSet)}`);
    let line = `${v.valid ? '✓' : '✗'} ${v.message}${v.display ? ` (${v.display})` : ''}`;
    if (check.target) { const t = await api<any[]>(`/api/terminology/translate?system=${encodeURIComponent(check.system)}&code=${encodeURIComponent(check.code)}&target=${encodeURIComponent(check.target)}`); line += ` · ${tx('In')} ${check.target}: ${t.length === 0 ? tx('no map') : t.map((x) => `${x.code} ${x.display ?? ''} (${tx(x.relationship)})`).join('; ')}`; }
    setChecked(line);
  });
  const upload = async (file?: File) => { if (!file || !importFor) return; await run(async () => { const r = await api<any>(`/api/terminology/systems/${encodeURIComponent(importFor)}/import`, { body: { text: await fileToText(file) } }); setImported(`${r.added} ${tx('added')}, ${r.updated} ${tx('updated')}.`); }); };
  const sysForm = (s?: any): Form => ({ title: tx(s ? 'Change code system' : 'Add a code system'), button: 'Save',
    fields: [{ k: 'code', label: 'Short code (e.g. SNOMED)', initial: s?.code }, { k: 'name', label: 'Name', initial: s?.name }, { k: 'uri', label: 'System address (URI, optional)', initial: s?.uri ?? '' }, { k: 'version', label: 'Version or release (optional)', initial: s?.version ?? '' }, { k: 'isDemo', label: 'Demonstration content (not official)', type: 'check', initial: String(s?.isDemo ?? false) }],
    send: (v) => post('/api/terminology/systems', { id: s?.id ?? null, code: v.code, name: v.name, uri: v.uri || null, version: v.version || null, isDemo: v.isDemo === 'true' }) });
  const vsForm = (x?: any, members?: string): Form => ({ title: tx(x ? 'Change value set' : 'Add a value set'), button: 'Save',
    fields: [{ k: 'name', label: 'Name', initial: x?.name }, { k: 'purpose', label: 'What it is for (optional)', initial: x?.purpose ?? '' }, { k: 'members', label: 'Codes, one per line as SYSTEM|code', type: 'textarea', initial: members ?? '' }],
    send: (v) => post('/api/terminology/valuesets', { id: x?.id ?? null, name: v.name, purpose: v.purpose || null, members: v.members.split('\n').map((m) => m.trim()).filter(Boolean) }) });
  const mapForm: Form = { title: tx('Add a map'), button: 'Save',
    fields: [{ k: 'fromSystem', label: 'From code system', type: 'select', options: sysOptions }, { k: 'fromCode', label: 'From code' }, { k: 'toSystem', label: 'To code system', type: 'select', options: sysOptions }, { k: 'toCode', label: 'To code' }, { k: 'relationship', label: 'How they relate', type: 'select', options: RELS }],
    send: (v) => post('/api/terminology/maps', { fromSystem: v.fromSystem, fromCode: v.fromCode, toSystem: v.toSystem, toCode: v.toCode, relationship: v.relationship }) };
  const editVs = async (x: any) => { const m = await api<any[]>(`/api/terminology/valuesets/expand?name=${encodeURIComponent(x.name)}`); f.setForm(vsForm(x, m.map((c) => `${c.system}|${c.code}`).join('\n'))); };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Terminology service')}</h1><p className="muted">{tx('Look up, check and translate codes. Load your licensed releases (SNOMED CT, ICD, LOINC) from files; BrightPAS does not include licensed content.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {f.current === 'search' && <div className="stack">
        <div className="row"><label>{tx('Code system')}<select value={system} onChange={(e) => setSystem(e.target.value)}><option value="">{tx('All')}</option>{sysOptions.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
          <label>{tx('Code or words')}<input value={text} maxLength={100} onChange={(e) => setText(e.target.value)} /></label><button className="btn" disabled={text.trim().length < 2} onClick={search}>{tx('Search')}</button></div>
        {results && (results.length === 0 ? <p>{tx('No codes found.')}</p> : <Table label="Codes found" heads={['System', 'Code', 'Display', 'Active', '']}>
          {results.map((r) => <tr key={`${r.system}|${r.code}`}><td>{r.system}</td><td>{r.code}</td><td>{r.display}</td><td>{r.active ? tx('Yes') : warn(tx('Inactive'))}</td><td><button className="btn btn-light btn-small" onClick={() => lookup(r.system, r.code)}>{tx('Details')}</button></td></tr>)}
        </Table>)}
        {look && <section className="card stack">
          <h2>{look.concept.system} {look.concept.code} – {look.concept.display}</h2>
          <p className="small">{tx('Broader:')} {look.ancestors.length === 0 ? '–' : look.ancestors.map((a: any) => `${a.display} (${a.code})`).join(' › ')}</p>
          <p className="small">{tx('Narrower:')} {look.children.length === 0 ? '–' : look.children.map((c: any) => `${c.display} (${c.code})`).join(', ')}</p>
          <p className="small">{tx('In value sets:')} {look.valueSets.length === 0 ? '–' : look.valueSets.join(', ')}</p>
        </section>}
      </div>}
      {f.current === 'check' && <section className="card stack">
        <div className="row"><label>{tx('Code system')}<select value={check.system} onChange={(e) => setCheck({ ...check, system: e.target.value })}><option value="">–</option>{sysOptions.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
          <label>{tx('Code')}<input value={check.code} maxLength={40} onChange={(e) => setCheck({ ...check, code: e.target.value })} /></label>
          <label>{tx('Value set (optional)')}<select value={check.valueSet} onChange={(e) => setCheck({ ...check, valueSet: e.target.value })}><option value="">–</option>{(sets.data ?? []).map((v) => <option key={v.valueSet.id} value={v.valueSet.name}>{v.valueSet.name}</option>)}</select></label>
          <label>{tx('Translate to (optional)')}<select value={check.target} onChange={(e) => setCheck({ ...check, target: e.target.value })}><option value="">–</option>{sysOptions.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
          <button className="btn" disabled={!check.system || !check.code} onClick={doCheck}>{tx('Check')}</button></div>
        {checked && <div className="notice" role="status">{checked}</div>}
      </section>}
      {f.current === 'systems' && <div className="stack">
        {manage && <div className="row"><button className="btn" onClick={() => f.setForm(sysForm())}>{tx('Add a code system')}</button><button className="btn btn-light" disabled={sysOptions.length < 2} onClick={() => f.setForm(mapForm)}>{tx('Add a map')}</button></div>}
        {manage && <div className="card row"><label>{tx('Load codes into')}<select value={importFor} onChange={(e) => setImportFor(e.target.value)}><option value="">–</option>{sysOptions.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
          <label>{tx('File (code,display,parent,active)')}<input type="file" accept=".csv,.txt" disabled={!importFor} onChange={(e) => upload(e.target.files?.[0])} /></label>{imported && <span role="status">{imported}</span>}</div>}
        {systems.data && <Table label="Code systems" heads={['Code', 'Name', 'Version', 'Codes', 'Updated', '']}>
          {systems.data.map(({ system: s, concepts }) => <tr key={s.id}><td>{s.code}</td><td>{s.name}{s.isDemo && <> {warn(tx('Demo – not official'))}</>}</td><td>{s.version ?? '–'}</td><td>{concepts}</td><td>{nzDateTime(s.updatedAt)}</td>
            <td>{manage && <button className="btn btn-light btn-small" onClick={() => f.setForm(sysForm(s))}>{tx('Change')}</button>}</td></tr>)}
        </Table>}
      </div>}
      {f.current === 'valuesets' && <div className="stack">
        {manage && <div className="row"><button className="btn" onClick={() => f.setForm(vsForm())}>{tx('Add a value set')}</button></div>}
        {sets.data && (sets.data.length === 0 ? <p>{tx('No value sets yet.')}</p> : <Table label="Value sets" heads={['Name', 'For', 'Codes', '']}>
          {sets.data.map(({ valueSet: v, members }) => <tr key={v.id}><td>{v.name}</td><td>{v.purpose ?? '–'}</td><td>{members}</td><td>{manage && <button className="btn btn-light btn-small" onClick={() => editVs(v)}>{tx('Change')}</button>}</td></tr>)}
        </Table>)}
      </div>}
      {f.modal}
    </div>
  );
}

export function OpenEhr() {
  const { can } = useSession();
  const f = useFrame('patient', [['patient', 'Patient'], ['recent', 'Recent compositions'], ['settings', 'Settings']]);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const [tick, setTick] = useState(0);
  const pd = useLoad<any>(f.current === 'patient' && patient ? `/api/openehr/compositions?patient=${patient.id}` : null, f.tick + tick);
  const recent = useLoad<any>(f.current === 'recent' ? '/api/openehr/compositions' : null, f.tick + tick);
  const settings = useLoad<any>('/api/openehr/settings', f.tick);
  const templates = useLoad<string[]>('/api/openehr/templates', 0);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const compose = can(Perm.EhrCompose);
  const act = async (fn: () => Promise<any>) => { setError(null); setMsg(null); try { const r = await fn(); if (r?.sendError) setMsg(`${tx('Saved, but not sent:')} ${r.sendError}`); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const settingsForm = (s: any): Form => ({ title: tx('openEHR settings'), button: 'Save',
    fields: [{ k: 'cdrUrl', label: 'Repository address (https, REST API base)', initial: s.cdrUrl ?? '' }, { k: 'systemId', label: 'System id', initial: s.systemId }, { k: 'enabled', label: 'Send to the repository (off = files only)', type: 'check', initial: String(s.enabled) }],
    send: (v) => put('/api/openehr/settings', { cdrUrl: v.cdrUrl || null, systemId: v.systemId || null, enabled: v.enabled === 'true' }) });
  const rows = (list: any[]) => <Table label="Compositions" heads={['Made', 'Template', 'Status', 'Repository id', '']}>
    {list.map((c) => <tr key={c.id}><td>{nzDateTime(c.createdAt)} {c.createdBy}</td><td>{c.template}</td><td>{statusPill(c.status)}{c.error && <div className="small">{c.error}</div>}</td><td>{c.uid ?? '–'}</td>
      <td>{compose && <div className="row"><ExportButton label={tx('Download')} path={`/api/openehr/compositions/${c.id}/download`} body={{}} className="btn btn-light btn-small" />
        {settings.data?.enabled && c.status !== 'Sent' && <button className="btn btn-light btn-small" onClick={() => act(() => post(`/api/openehr/compositions/${c.id}/send`, {}))}>{tx('Send again')}</button>}</div>}</td></tr>)}
  </Table>;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('openEHR')}</h1><p className="muted">{tx('Each patient gets an openEHR EHR id; allergy lists and vital signs are made into compositions (FLAT JSON) for your clinical data repository.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice" role="status">{msg}</div>}
      {settings.data && <p className="small muted">{settings.data.enabled ? `${tx('Sending to')} ${settings.data.cdrUrl}.` : tx('Sending is off: compositions are saved as files to download.')}</p>}
      {f.current === 'patient' && <div className="stack">
        <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
        {patient && pd.data && <>
          <p>{tx('EHR id:')} {pd.data.ehr?.ehrId ?? tx('not made yet')}</p>
          {compose && <div className="row">{(templates.data ?? []).map((t) => <button key={t} className="btn btn-light" onClick={() => act(() => post('/api/openehr/compositions', { patientId: patient.id, template: t }))}>{tx('Make')} {t}</button>)}</div>}
          {pd.data.compositions.length === 0 ? <p>{tx('No compositions for this patient.')}</p> : rows(pd.data.compositions)}
        </>}
      </div>}
      {f.current === 'recent' && recent.data && (recent.data.compositions.length === 0 ? <p>{tx('No compositions yet.')}</p> : rows(recent.data.compositions))}
      {f.current === 'settings' && settings.data && <section className="card stack">
        <p>{tx('Repository:')} {settings.data.cdrUrl ?? '–'}<br />{tx('System id:')} {settings.data.systemId}<br />{tx('Sending:')} {settings.data.enabled ? tx('On') : tx('Off (files only)')}</p>
        {can(Perm.EhrManage) && <div className="row"><button className="btn" onClick={() => f.setForm(settingsForm(settings.data))}>{tx('Change settings')}</button></div>}
      </section>}
      {f.modal}
    </div>
  );
}
