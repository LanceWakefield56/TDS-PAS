import { useCallback, useEffect, useState } from 'react';
import { addDays, api, errText, fileToBase64, fileToText, formatDate, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import { tx } from '../i18n';
import { fileTypes, nameOf, Note, type Opt, Pick, problem, Table, Tabs, tooBig } from './PoliciesPages';

// Accreditation (0.92.0, ADR 0109): standards, their clauses, the evidence for each clause, the gap list and the evidence pack.
//
// Page: Accreditation (/accreditation). People with accreditation.view can look; accreditation.manage can change and download.
// Rules live in AccreditationService.cs (GapRules decides Ready / Needs attention / Gap). Never add the wording of a standard here:
// standards are copyright, so BrightPAS holds clause numbers and its own short descriptions only.

// Values must match the enums in AccreditationModel.cs and AccreditationService.cs.
const states: Opt[] = [['Gap', 'Gap'], ['Attention', 'Needs attention'], ['Ready', 'Ready'], ['NotApplicable', 'Does not apply']];
const assessments: Opt[] = [['NotAssessed', 'Not assessed yet'], ['Met', 'Met'], ['PartlyMet', 'Partly met'], ['NotMet', 'Not met']];
const evidenceKinds: Opt[] = [['Policy', 'Policy or procedure'], ['File', 'File (certificate, report, record)'], ['Link', 'Link to a page'], ['Note', 'Note of where it is kept']];
const orNull = (v: string | null | undefined) => (v ? v : null);

function State({ s }: { s: string }) {
  return <span className={`badge ${s === 'Ready' ? 'ok' : s === 'NotApplicable' ? 'off' : 'warn'}`}>{nameOf(states, s)}</span>;
}

/** Accreditation page: the standards and the gap list across all of them. */
export function Accreditation() {
  const { can } = useSession();
  const manage = can(Perm.AccrManage);
  const [tab, setTab] = useState('standards');
  const [list, setList] = useState<any[] | null>(null); const [gaps, setGaps] = useState<any[]>([]);
  const [open, setOpen] = useState<string | null>(null); const [clause, setClause] = useState<any>(null);
  const [adding, setAdding] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<any[]>('/api/accreditation').then(setList).catch((e) => setError(errText(e)));
    api<any[]>('/api/accreditation/gaps').then(setGaps).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  if (open) return <StandardPage id={open} manage={manage} onBack={() => { setOpen(null); load(); }} />;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Accreditation')}</h1><p className="muted">{tx('The standards you are audited against, what proves each clause, and what is still missing.')}</p></div>
      <Note error={error} />
      <Tabs tabs={[['standards', 'Standards'], ['gaps', 'Gap list']]} current={tab} onPick={setTab} />
      {tab === 'standards' && <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Standards')}</h2>{manage && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Add standard')}</button>}</div>
        <p className="hint">{tx('Standards are copyright. BrightPAS holds clause numbers and its own short descriptions only, so use your own bought copy next to it. BrightPAS does not decide whether you pass an audit.')}</p>
        {!list ? <p>{tx('Loading…')}</p> : <Table label="Standards" heads={['Standard', 'Ready', 'Needs attention', 'Gaps', 'Does not apply', 'Next audit', 'Certificate']} empty={list.length === 0}>
          {list.map((r) => <tr key={r.standard.id}><td><button className="btn btn-link" onClick={() => setOpen(r.standard.id)}>{r.standard.code}</button> {r.standard.name} {!r.standard.isActive && <span className="badge off">{tx('Not in use')}</span>}</td>
            <td>{r.ready} / {r.clauses - r.notApplicable}</td><td>{r.attention}</td><td>{r.gaps > 0 ? <span className="badge warn">{r.gaps}</span> : 0}</td><td>{r.notApplicable}</td>
            <td><AuditDate r={r} /></td><td><Certificate r={r} /></td></tr>)}
        </Table>}
      </section>}
      {tab === 'gaps' && <section className="card stack">
        <h2>{tx('Gap list')}</h2>
        <Table label="Gap list" heads={['Standard', 'Clause', 'State', 'Why', 'Owner']} empty={gaps.length === 0}>
          {gaps.map((g) => <tr key={g.clause.id}><td>{g.standard}</td><td><button className="btn btn-link" onClick={() => setClause(g)}>{g.clause.number}</button> {g.clause.description}</td><td><State s={g.clause.state} /></td>
            <td>{g.clause.reasons.map((x: string) => <div key={x}>{x}</div>)}</td><td>{g.clause.owner}</td></tr>)}
        </Table>
        {manage && gaps.length > 0 && <div><ExportButton label={tx('Download gap list')} path="/api/accreditation/gaps/download" body={{}} /></div>}
      </section>}
      {clause && <ClausePopup standardId={clause.standardId} code={clause.standard} id={clause.clause.id} manage={manage} onClose={() => { setClause(null); load(); }} />}
      {adding && <AddStandard have={(list ?? []).map((r) => r.standard.code)} onClose={() => setAdding(false)} onAdded={(id) => { setAdding(false); setOpen(id); }} />}
    </div>
  );
}

function AuditDate({ r }: { r: any }) {
  if (!r.standard.nextAuditOn) return <>–</>;
  return <>{formatDate(r.standard.nextAuditOn)} {r.daysToAudit < 0 ? <span className="badge warn">{tx('Past')}</span> : <span className="muted">({r.daysToAudit} {tx('days')})</span>}</>;
}

function Certificate({ r }: { r: any }) {
  const s = r.standard;
  if (!s.certifiedUntil) return <>{s.certificateNumber ?? '–'}</>;
  return <>{s.certificateNumber} {tx('until')} {formatDate(s.certifiedUntil)} {r.certificateExpired && <span className="badge warn">{tx('Expired')}</span>}</>;
}

/** Add one of the clause lists that come with BrightPAS, or an empty standard of your own. */
function AddStandard({ have, onClose, onAdded }: { have: string[]; onClose: () => void; onAdded: (id: string) => void }) {
  const [starters, setStarters] = useState<any[]>([]); const [key, setKey] = useState('');
  const [own, setOwn] = useState({ code: '', name: '' }); const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/accreditation/starters').then(setStarters).catch((e) => setError(errText(e))); }, []);
  const save = () => {
    if (!key) { setError(tx('Choose a standard.')); return; }
    api<{ id: string }>(key === 'own' ? '/api/accreditation' : '/api/accreditation/starter', { method: 'POST', body: key === 'own' ? own : { key } }).then((r) => onAdded(r.id)).catch((e) => setError(errText(e)));
  };
  return (
    <Modal title={tx('Add standard')} onClose={onClose}>
      <label>{tx('Standard')}<select value={key} onChange={(e) => setKey(e.target.value)}><option value="">{tx('Choose…')}</option>
        {starters.map((s) => <option key={s.key} value={s.key} disabled={have.includes(s.code)}>{s.code} – {s.name} ({s.clauses} {tx('clauses')})</option>)}
        <option value="own">{tx('Another standard (your own clause list)')}</option></select></label>
      {key === 'own' && <><label>{tx('Number and edition')}<input value={own.code} onChange={(e) => setOwn({ ...own, code: e.target.value })} placeholder="ISO 13485:2016" /></label>
        <label>{tx('Name')}<input value={own.name} onChange={(e) => setOwn({ ...own, name: e.target.value })} /></label></>}
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Add to my standards')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

/** One standard: certificate and audit dates, its clauses, and the evidence pack. */
function StandardPage({ id, manage, onBack }: { id: string; manage: boolean; onBack: () => void }) {
  const [d, setD] = useState<any>(null); const [error, setError] = useState<string | null>(null);
  const [show, setShow] = useState(''); const [clause, setClause] = useState<string | null>(null);
  const [edit, setEdit] = useState(false); const [bring, setBring] = useState(false);
  const load = useCallback(() => { api(`/api/accreditation/${id}`).then(setD).catch((e) => setError(errText(e))); }, [id]);
  useEffect(load, [load]);
  if (!d) return <div className="stack-lg"><Note error={error} />{!error && <p>{tx('Loading…')}</p>}</div>;
  const { row, clauses } = d; const s = row.standard;
  const list = clauses.filter((c: any) => !show || c.state === show);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{s.code}</h1><p className="muted">{s.name}</p></div>
      <div className="row"><button className="btn btn-light" onClick={onBack}>{tx('Back to all standards')}</button>
        {manage && <><button className="btn btn-light" onClick={() => setEdit(true)}>{tx('Certificate and audit')}</button><button className="btn btn-light" onClick={() => setBring(true)}>{tx('Bring in a clause list')}</button></>}</div>
      <section className="card stack">
        <p>{tx('Owner')}: {s.owner || '–'} · {tx('Auditor')}: {s.auditor ?? '–'} · {tx('Next audit')}: <AuditDate r={row} /> · {tx('Certificate')}: <Certificate r={row} /></p>
        <p>{tx('Our own copy of the standard')}: {s.ownCopy ?? tx('not recorded')}</p>
        <p role="status">{row.ready} {tx('ready')} · {row.attention} {tx('need attention')} · {row.gaps} {tx('gaps')} · {row.notApplicable} {tx('do not apply')}</p>
        {manage && clauses.length > 0 && <div><ExportButton label={tx('Evidence pack for auditors')} path={`/api/accreditation/${id}/pack`} body={{}} /></div>}
      </section>
      <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Clauses')}</h2><Pick label="Show" value={show} onChange={setShow} options={[['', 'All clauses'], ...states]} /></div>
        <Table label="Clauses" heads={['Clause', 'What it is about', 'State', 'Why', 'Evidence', 'Owner']} empty={list.length === 0}>
          {list.map((c: any) => <tr key={c.id}><td><button className="btn btn-link" onClick={() => setClause(c.id)}>{c.number}</button></td><td>{c.description}</td><td><State s={c.state} /></td>
            <td>{c.applies ? c.reasons.map((x: string) => <div key={x}>{x}</div>) : c.notApplicableReason}</td><td>{c.evidence.map((e: any) => <div key={e.id}>{e.title}</div>)}</td><td>{c.owner}</td></tr>)}
        </Table>
      </section>
      {clause && <ClausePopup standardId={id} code={s.code} id={clause} manage={manage} onClose={() => { setClause(null); load(); }} />}
      {edit && <StandardEditor s={s} onClose={() => setEdit(false)} onSaved={() => { setEdit(false); load(); }} />}
      {bring && <BringClauses id={id} onClose={() => { setBring(false); load(); }} />}
    </div>
  );
}

function StandardEditor({ s, onClose, onSaved }: { s: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ ...s }); const [error, setError] = useState<string | null>(null);
  const box = (k: string, label: string, type = 'text') => <label>{tx(label)}<input type={type} value={f[k] ?? ''} onChange={(e) => setF({ ...f, [k]: e.target.value })} /></label>;
  const save = () => api('/api/accreditation', { method: 'POST', body: { id: s.id, code: f.code, name: f.name, owner: orNull(f.owner), auditor: orNull(f.auditor), certificateNumber: orNull(f.certificateNumber), certifiedUntil: orNull(f.certifiedUntil), nextAuditOn: orNull(f.nextAuditOn), ownCopy: orNull(f.ownCopy), isActive: f.isActive } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Certificate and audit')} onClose={onClose} wide>
      <div className="form-grid">{box('code', 'Number and edition')}{box('name', 'Name')}{box('owner', 'Owner')}{box('auditor', 'Auditor')}{box('certificateNumber', 'Certificate number')}{box('certifiedUntil', 'Certificate runs out on', 'date')}
        {box('nextAuditOn', 'Next audit', 'date')}{box('ownCopy', 'Where your own copy of the standard is kept')}</div>
      <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} /> {tx('We work to this standard (untick to keep it out of the gap list)')}</label>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save standard')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

/** Bring in clause numbers and short descriptions from a file or pasted lines: checked first, then saved. */
function BringClauses({ id, onClose }: { id: string; onClose: () => void }) {
  const [text, setText] = useState(''); const [r, setR] = useState<any>(null); const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  const run = (apply: boolean) => { setError(null); setMsg(null); api<any>(`/api/accreditation/${id}/clauses`, { method: 'POST', body: { text, apply } }).then((x) => { setR(apply ? null : x); if (apply) setMsg(tx('Saved. {0} added, {1} changed.', x.added, x.changed)); }).catch((e) => { setR(null); setError(errText(e)); }); };
  const load = async (f: File | undefined) => { if (f) { setText(await fileToText(f)); setR(null); } };
  return (
    <Modal title={tx('Bring in a clause list')} onClose={onClose} wide>
      <p className="muted">{tx('One clause on each line: number, comma, short description in your own words. Do not paste the text of the standard; it is copyright. Assessments and evidence already recorded stay.')}</p>
      <label>{tx('File (.csv or .txt)')}<input type="file" accept=".csv,.txt" onChange={(e) => { void load(e.target.files?.[0]); }} /></label>
      <label>{tx('Or paste the lines here')}<textarea rows={8} value={text} onChange={(e) => { setText(e.target.value); setR(null); }} placeholder="7.5,Documented information" /></label>
      <Note error={error} msg={msg} />
      {r && <p role="status">{r.added} {tx('to add')} · {r.changed} {tx('to change')} · {r.unchanged} {tx('the same')}</p>}
      <div className="row"><button className="btn btn-light" disabled={!text.trim()} onClick={() => run(false)}>{tx('Check list')}</button>
        {r && <button className="btn btn-primary" onClick={() => run(true)}>{tx('Save clauses')}</button>}<button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

/** Where a piece of evidence opens; policies the hospital keeps elsewhere open their link. */
const hrefOf = (e: any) => e.versionId ? `/api/accreditation/policyfile/${e.versionId}` : e.fileId ? `/api/accreditation/files/${e.fileId}` : e.link;

/** One clause: the hospital's assessment, its evidence, and a corrective action when something is missing. */
function ClausePopup({ standardId, code, id, manage, onClose }: { standardId: string; code: string; id: string; manage: boolean; onClose: () => void }) {
  const [c, setC] = useState<any>(null); const [f, setF] = useState<any>(null);
  const [ask, setAsk] = useState<'evidence' | 'action' | null>(null);
  const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  // The form is only filled the first time, so adding evidence doesn't throw away what someone has typed.
  const load = useCallback(() => { api<any>(`/api/accreditation/${standardId}`).then((d) => { const x = d.clauses.find((y: any) => y.id === id); setC(x); setF((old: any) => old ?? { ...x }); }).catch((e) => setError(errText(e))); }, [standardId, id]);
  useEffect(load, [load]);
  const done = (text: string) => { setAsk(null); setError(null); setMsg(text); load(); };
  const save = () => { setMsg(null); setError(null); api(`/api/accreditation/clauses/${id}`, { method: 'POST', body: { description: f.description, applies: f.applies, notApplicableReason: orNull(f.notApplicableReason), owner: orNull(f.owner), assessment: f.assessment, note: orNull(f.note) } }).then(() => done(tx('Saved.'))).catch((e) => setError(errText(e))); };
  const remove = (e: any) => { setMsg(null); api(`/api/accreditation/evidence/${e.id}/remove`, { method: 'POST', body: {} }).then(() => done(tx('Evidence taken off.'))).catch((x) => setError(errText(x))); };
  return (
    <Modal title={`${code} ${c?.number ?? ''}`} onClose={onClose} wide>
      {!c || !f ? <><Note error={error} />{!error && <p>{tx('Loading…')}</p>}</> : <>
        <p>{c.description} <State s={c.state} /></p>
        {c.reasons.length > 0 && <ul>{c.reasons.map((x: string) => <li key={x}>{x}</li>)}</ul>}
        <h3>{tx('Evidence')}</h3>
        <Table label="Evidence" heads={['Evidence', 'Kind', 'Note', ...(manage ? ['Change'] : [])]} empty={c.evidence.length === 0}>
          {c.evidence.map((e: any) => <tr key={e.id}><td>{hrefOf(e) ? <a href={hrefOf(e)} target="_blank" rel="noopener noreferrer">{e.title}</a> : e.title} {e.problem && <span className="badge warn">{e.problem}</span>}</td><td>{nameOf(evidenceKinds, e.kind)}</td><td>{e.kind === 'Note' ? '' : e.note}</td>
            {manage && <td><button className="btn btn-link" onClick={() => remove(e)}>{tx('Take off')}</button></td>}</tr>)}
        </Table>
        {manage && !ask && <div className="row"><button className="btn btn-primary" onClick={() => { setMsg(null); setAsk('evidence'); }}>{tx('Add evidence')}</button><button className="btn btn-light" onClick={() => { setMsg(null); setAsk('action'); }}>{tx('Make a corrective action')}</button></div>}
        {ask === 'evidence' && <AddEvidence clauseId={id} onCancel={() => setAsk(null)} onDone={() => done(tx('Evidence added.'))} />}
        {ask === 'action' && <NewAction clause={c} code={code} onCancel={() => setAsk(null)} onDone={(n) => done(tx('Corrective action {0} added in Quality.', n))} />}
        <h3>{tx('Our own assessment')}</h3>
        {manage ? <>
          <label className="check"><input type="checkbox" checked={f.applies} onChange={(e) => setF({ ...f, applies: e.target.checked })} /> {tx('This clause applies to us')}</label>
          <div className="form-grid">
            {f.applies ? <Pick label="How well it is met" value={f.assessment} onChange={(v) => setF({ ...f, assessment: v })} options={assessments} /> : <label>{tx('Why it does not apply')}<input value={f.notApplicableReason ?? ''} onChange={(e) => setF({ ...f, notApplicableReason: e.target.value })} /></label>}
            <label>{tx('Owner')}<input value={f.owner ?? ''} onChange={(e) => setF({ ...f, owner: e.target.value })} /></label>
            <label>{tx('Short description')}<input value={f.description} onChange={(e) => setF({ ...f, description: e.target.value })} /></label></div>
          <label>{tx('How we meet it, or what is missing')}<textarea rows={3} value={f.note ?? ''} onChange={(e) => setF({ ...f, note: e.target.value })} /></label></>
          : <p>{nameOf(assessments, c.assessment)}{c.owner && ` · ${tx('Owner')}: ${c.owner}`}{c.note && <><br />{c.note}</>}</p>}
        {c.assessedOn && <p className="muted">{tx('Last assessed')} {formatDate(c.assessedOn)}, {c.assessedBy}</p>}
        <Note error={error} msg={msg} />
        <div className="row">{manage && <button className="btn btn-primary" onClick={save}>{tx('Save assessment')}</button>}<button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
      </>}
    </Modal>
  );
}

/** Add evidence to a clause. A file can be new or one already uploaded for another clause. */
function AddEvidence({ clauseId, onCancel, onDone }: { clauseId: string; onCancel: () => void; onDone: () => void }) {
  const [policies, setPolicies] = useState<any[]>([]); const [files, setFiles] = useState<any[]>([]);
  const [f, setF] = useState({ kind: 'Policy', policyId: '', fileId: '', link: '', note: '', title: '', validUntil: '' });
  const [file, setFile] = useState<File | null>(null); const [busy, setBusy] = useState(false); const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/accreditation/policies').then(setPolicies).catch((e) => setError(errText(e))); api<any[]>('/api/accreditation/files').then(setFiles).catch(() => undefined); }, []);
  const set = (k: string, v: string) => setF({ ...f, [k]: v });
  const save = async () => {
    setBusy(true); setError(null);
    try {
      let fileId = orNull(f.fileId);
      if (f.kind === 'File' && !fileId) {
        if (!file) throw problem(tx('Choose a file.'));
        const big = tooBig(file); if (big) throw problem(big);
        fileId = (await api<{ id: string }>('/api/accreditation/files', { method: 'POST', body: { title: f.title || file.name.replace(/\.[^.]+$/, ''), fileName: file.name, contentBase64: await fileToBase64(file), validUntil: orNull(f.validUntil) } })).id;
        setF((x) => ({ ...x, fileId: fileId! })); // if the next step fails, trying again doesn't store the file twice
      }
      await api(`/api/accreditation/clauses/${clauseId}/evidence`, { method: 'POST', body: { kind: f.kind, policyId: f.kind === 'Policy' ? orNull(f.policyId) : null, fileId: f.kind === 'File' ? fileId : null, link: f.kind === 'Link' ? f.link : null, note: orNull(f.note) } });
      onDone();
    } catch (e) { setError(errText(e)); setBusy(false); }
  };
  return (
    <div className="card subtle stack"><div className="form-grid">
      <Pick label="Kind of evidence" value={f.kind} onChange={(v) => set('kind', v)} options={evidenceKinds} />
      {f.kind === 'Policy' && <label>{tx('Policy or procedure')}<select value={f.policyId} onChange={(e) => set('policyId', e.target.value)}><option value="">{tx('Choose…')}</option>{policies.map((p) => <option key={p.id} value={p.id}>{p.code} {p.title}</option>)}</select></label>}
      {f.kind === 'File' && <label>{tx('File')}<select value={f.fileId} onChange={(e) => set('fileId', e.target.value)}><option value="">{tx('Upload a new file')}</option>{files.map((x) => <option key={x.id} value={x.id}>{x.title}</option>)}</select></label>}
      {f.kind === 'File' && !f.fileId && <><label>{tx('New file')}<input type="file" accept={fileTypes} onChange={(e) => setFile(e.target.files?.[0] ?? null)} /></label><label>{tx('Title')}<input value={f.title} onChange={(e) => set('title', e.target.value)} /></label>
        <label>{tx('Runs out on (if it does)')}<input type="date" value={f.validUntil} onChange={(e) => set('validUntil', e.target.value)} /></label></>}
      {f.kind === 'Link' && <label>{tx('Web address or BrightPAS page')}<input value={f.link} onChange={(e) => set('link', e.target.value)} placeholder="/quality?tab=risks" /></label>}
      <label>{f.kind === 'Note' ? tx('What the evidence is and where it is kept') : tx('What it shows')}<input value={f.note} onChange={(e) => set('note', e.target.value)} /></label></div>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" disabled={busy} onClick={save}>{tx('Save evidence')}</button><button className="btn btn-light" onClick={onCancel}>{tx('Cancel')}</button></div></div>
  );
}

function NewAction({ clause, code, onCancel, onDone }: { clause: any; code: string; onCancel: () => void; onDone: (number: string) => void }) {
  const [f, setF] = useState({ title: `${code} ${clause.number}: `, owner: clause.owner ?? '', dueOn: addDays(todayIso(), 30) }); const [error, setError] = useState<string | null>(null);
  const save = () => {
    if (!f.dueOn) { setError(tx('Give the due date.')); return; }
    api<{ number: string }>(`/api/accreditation/clauses/${clause.id}/action`, { method: 'POST', body: f }).then((r) => onDone(r.number)).catch((e) => setError(errText(e)));
  };
  return (
    <div className="card subtle stack"><div className="form-grid">
      <label>{tx('What needs doing')}<input value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} /></label><label>{tx('Who')}<input value={f.owner} onChange={(e) => setF({ ...f, owner: e.target.value })} /></label>
      <label>{tx('Due')}<input type="date" value={f.dueOn} onChange={(e) => setF({ ...f, dueOn: e.target.value })} /></label></div>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save action')}</button><button className="btn btn-light" onClick={onCancel}>{tx('Cancel')}</button></div></div>
  );
}
