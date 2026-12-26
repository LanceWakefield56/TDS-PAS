import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, ApiError, errText, fileToBase64, formatDate, nzDateTime, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import { tx } from '../i18n';

// Policies and procedures (0.92.0, ADR 0109): the register, the files with their versions, approval, reviews and searching inside files.
//
// Page: Policies (/policies). PolicyRegister is also the Policies tab in Quality (pages/Quality.tsx). Staff see current documents only; people
// with quality.view, quality.manage or quality.policyapprove also see drafts, retired and managers-only documents (the server decides).
// Rules live in PolicyFileService.cs (nobody approves a file they uploaded; no version is ever deleted). The small helpers at the top are
// shared with AccreditationPages.tsx.

/** An option: [value the server uses, label]. */
export type Opt = [string, string];
/** File types the server accepts (OfficeFile.Detect checks the contents too). */
export const fileTypes = '.pdf,.docx,.xlsx,.pptx,.jpg,.jpeg,.png';
const maxMegabytes = 20; // PolicyFileService.MaxMegabytes

export function Tabs({ tabs, current, onPick }: { tabs: Opt[]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

/** Error or success line. The robot looks for role="alert" and .ok-text. */
export function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

/** Table with a labelled, scrollable frame (keyboard users can scroll it) and a line for "nothing here". */
export function Table({ label, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

export function Pick({ label, value, onChange, options }: { label: string; value: string; onChange: (v: string) => void; options: Opt[] }) {
  return <label>{tx(label)}<select value={value} onChange={(e) => onChange(e.target.value)}>{options.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>;
}

export const nameOf = (list: Opt[], k: string | null | undefined) => tx(list.find((x) => x[0] === k)?.[1] ?? k ?? '');
const orNull = (v: string | null | undefined) => (v ? v : null);

// Values must match the enums in QualityModel.cs.
const kinds: Opt[] = [['Policy', 'Policy'], ['Procedure', 'Procedure'], ['Guideline', 'Guideline'], ['WorkInstruction', 'Work instruction'], ['Form', 'Form'], ['Manual', 'Manual'], ['Plan', 'Plan'], ['Other', 'Other']];
const statuses: Opt[] = [['Waiting', 'Waiting for approval'], ['Current', 'Current'], ['Superseded', 'Replaced'], ['Returned', 'Returned'], ['Withdrawn', 'Withdrawn']];
const textStates: Opt[] = [['Pending', 'Not searchable yet'], ['NoText', 'No words found in the file'], ['Failed', 'The words could not be read']];

const fileUrl = (versionId: string) => `/api/quality/policies/versions/${versionId}/file`;
const size = (bytes: number) => bytes > 1048576 ? `${(bytes / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;

/** Title that opens the document: the uploaded file, else the link to where it is kept, else plain text. */
export function PolicyLink({ p }: { p: any }) {
  const href = p.currentVersionId ? fileUrl(p.currentVersionId) : p.link;
  return href ? <a href={href} target="_blank" rel="noopener noreferrer">{p.title}</a> : <>{p.title}</>;
}

/** Policies and procedures page for every staff member. */
export function Policies() {
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Policies and procedures')}</h1><p className="muted">{tx('Find and open the current version of every policy, procedure and form.')}</p></div>
      <PolicyRegister />
    </div>
  );
}

/** The register with search and, for people who look after documents, what is due, adding, uploading and settings. */
export function PolicyRegister() {
  const { can } = useSession();
  const manage = can(Perm.QualityManage); const approve = can(Perm.PolicyApprove); const seesAll = manage || approve || can(Perm.QualityView);
  const [params, setParams] = useSearchParams();
  const [rows, setRows] = useState<any[] | null>(null);
  const [due, setDue] = useState<any[]>([]);
  const [find, setFind] = useState(''); const [hits, setHits] = useState<any[] | null>(null);
  const [kind, setKind] = useState(''); const [area, setArea] = useState(''); const [retired, setRetired] = useState(false);
  const [edit, setEdit] = useState<any>(null); const [bulk, setBulk] = useState(false); const [reminders, setReminders] = useState(false);
  const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  const open = params.get('document');
  const setOpen = (id: string | null) => setParams((p) => { if (id) p.set('document', id); else p.delete('document'); return p; }, { replace: true });
  const load = useCallback(() => {
    api<any[]>('/api/quality/policies').then(setRows).catch((e) => setError(errText(e)));
    if (manage || approve) api<any[]>('/api/quality/policies/due').then(setDue).catch(() => undefined);
  }, [manage, approve]);
  useEffect(load, [load]);
  const search = (e: React.FormEvent) => {
    e.preventDefault(); setError(null);
    if (!find.trim()) { setHits(null); return; }
    api<any[]>(`/api/quality/policies/search?q=${encodeURIComponent(find)}`).then(setHits).catch((x) => setError(errText(x)));
  };
  const read = (p: any) => { setMsg(null); setError(null); api(`/api/quality/policies/${p.id}/acknowledge`, { method: 'POST', body: {} }).then(() => { setMsg(tx('{0} acknowledged.', p.code)); load(); }).catch((e) => setError(errText(e))); };

  const areas = [...new Set((rows ?? []).map((r) => r.area).filter(Boolean))].sort() as string[];
  const byHit = hits && new Map(hits.map((h) => [h.id, h]));
  const list = (byHit ? hits!.map((h) => rows?.find((r) => r.id === h.id)).filter(Boolean) : rows ?? [])
    .filter((r: any) => (!kind || r.kind === kind) && (!area || r.area === area) && (retired || r.isActive));
  const today = todayIso();
  const heads = ['Code', 'Document', 'Kind', 'Version', 'Review by', 'Read', ...(seesAll ? ['Owner'] : []), ...(manage || approve ? ['To do'] : [])];

  return (
    <>
      <Note error={error} msg={msg} />
      {(manage || approve) && due.length > 0 && (
        <section className="card stack"><h2>{tx('Needs attention')}</h2>
          <Table label="Documents that need attention" heads={['Document', 'What', 'Due', 'Owner']} empty={false}>
            {due.map((d) => <tr key={d.id + d.what}><td><button className="btn btn-link" onClick={() => setOpen(d.id)}>{d.code} {d.title}</button> <span className="muted">v{d.version}</span></td>
              <td>{tx(d.what)}</td><td>{d.due ? formatDate(d.due) : '–'} {d.overdue && <span className="badge warn">{tx('Overdue')}</span>}</td><td>{d.owner}</td></tr>)}
          </Table>
        </section>)}
      <section className="card stack">
        <form className="row" onSubmit={search} role="search">
          <label className="grow">{tx('Search titles and inside the files')}<input type="search" value={find} onChange={(e) => { setFind(e.target.value); if (!e.target.value) setHits(null); }} /></label>
          <button className="btn btn-primary">{tx('Search')}</button>
        </form>
        <div className="row">
          <Pick label="Kind" value={kind} onChange={setKind} options={[['', 'All kinds'], ...kinds]} />
          {areas.length > 0 && <label>{tx('Area')}<select value={area} onChange={(e) => setArea(e.target.value)}><option value="">{tx('All areas')}</option>{areas.map((a) => <option key={a}>{a}</option>)}</select></label>}
          {seesAll && <label className="check"><input type="checkbox" checked={retired} onChange={(e) => setRetired(e.target.checked)} /> {tx('Show retired documents')}</label>}
        </div>
        {manage && <div className="row">
          <button className="btn btn-primary" onClick={() => setEdit({})}>{tx('Add document')}</button>
          <button className="btn btn-light" onClick={() => setBulk(true)}>{tx('Upload many files')}</button>
          <button className="btn btn-light" onClick={() => setReminders(true)}>{tx('Review reminders')}</button></div>}
        {hits && <p role="status">{list.length} {tx('found')}</p>}
        {!rows ? <p>{tx('Loading…')}</p> : (
          <Table label="Policies and procedures" heads={heads} empty={list.length === 0}>
            {list.map((p: any) => (
              <tr key={p.id}><td className="nowrap">{p.code}</td>
                <td><PolicyLink p={p} /> {!p.isActive && <span className="badge off">{tx('Retired')}</span>} {p.managersOnly && <span className="badge off">{tx('Managers only')}</span>}
                  {byHit?.get(p.id)?.snippet && <div className="muted">…{byHit.get(p.id).snippet}…</div>}</td>
                <td>{nameOf(kinds, p.kind)}{p.area && <span className="muted"> · {p.area}</span>}</td><td>{p.version}</td>
                <td>{formatDate(p.reviewBy)} {p.isActive && p.reviewBy < today && <span className="badge warn">{tx('Overdue')}</span>}</td>
                <td>{!p.requiresAcknowledgement || !p.isActive ? '–' : p.acknowledged ? <span className="badge ok">{tx('Read')}</span> : <button className="btn btn-light btn-small" onClick={() => read(p)}>{tx('I have read this')}</button>}</td>
                {seesAll && <td>{p.owner}</td>}
                {(manage || approve) && <td><button className="btn btn-link" aria-label={tx('Manage {0}', p.code)} onClick={() => setOpen(p.id)}>{tx('Manage')}</button></td>}
              </tr>))}
          </Table>)}
      </section>
      {open && (manage || approve) && rows?.some((r) => r.id === open) && <PolicyDetail policy={rows.find((r) => r.id === open)} manage={manage} approve={approve} onChanged={load} onEdit={(p) => { setOpen(null); setEdit(p); }} onClose={() => setOpen(null)} />}
      {edit && <PolicyEditor policy={edit} onClose={() => setEdit(null)} onSaved={(id) => { const isNew = !edit.id; setEdit(null); load(); if (isNew) setOpen(id); }} />}
      {bulk && <BulkUpload rows={rows ?? []} onClose={() => { setBulk(false); load(); }} />}
      {reminders && <Reminders onClose={() => { setReminders(false); load(); }} />}
    </>
  );
}

/** Add a document or change its details. The file is uploaded afterwards, from the document itself. */
function PolicyEditor({ policy, onClose, onSaved }: { policy: any; onClose: () => void; onSaved: (id: string) => void }) {
  const [f, setF] = useState<any>({ code: '', title: '', kind: 'Policy', area: '', version: '1.0', owner: '', link: '', reviewBy: addDays(todayIso(), 730), reviewMonths: 24, requiresAcknowledgement: false, managersOnly: false, isActive: true, ...policy });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const text = (k: string, label: string, hint?: string) => <label>{tx(label)}<input value={f[k] ?? ''} onChange={(e) => set(k, e.target.value)} placeholder={hint} /></label>;
  const save = () => {
    setError(null);
    if (!f.reviewBy) { setError(tx('Give the review date.')); return; }
    api<{ id: string }>(f.id ? `/api/quality/policies/${f.id}` : '/api/quality/policies', { method: f.id ? 'PUT' : 'POST', body: { code: f.code, title: f.title, version: f.version, owner: f.owner, link: orNull(f.link), reviewBy: orNull(f.reviewBy), requiresAcknowledgement: f.requiresAcknowledgement, isActive: f.isActive, kind: f.kind, area: orNull(f.area), reviewMonths: Number(f.reviewMonths), managersOnly: f.managersOnly } })
      .then((r) => onSaved(r?.id ?? f.id)).catch((e) => setError(errText(e)));
  };
  return (
    <Modal title={f.id ? tx('Change document') : tx('Add document')} onClose={onClose} wide>
      <Note error={error} />
      <div className="form-grid">
        {text('code', 'Code', 'TDS-5.9')}{text('title', 'Title')}
        <Pick label="Kind" value={f.kind} onChange={(v) => set('kind', v)} options={kinds} />
        {text('area', 'Area', tx('e.g. Theatre, Infection control'))}{text('owner', 'Owner')}
        {f.currentVersionId ? <p>{tx('Version')} {f.version}. {tx('The version comes from the approved file.')}</p> : text('version', 'Version')}
        <label>{tx('Review by')}<input type="date" value={f.reviewBy ?? ''} onChange={(e) => set('reviewBy', e.target.value)} /></label>
        <label>{tx('Review every: months')}<input type="number" min={1} max={120} value={f.reviewMonths} onChange={(e) => set('reviewMonths', e.target.value)} /></label>
        {!f.currentVersionId && text('link', 'Link, if the document stays somewhere else', 'https://…')}
      </div>
      <label className="check"><input type="checkbox" checked={f.requiresAcknowledgement} onChange={(e) => set('requiresAcknowledgement', e.target.checked)} /> {tx('Staff must read and acknowledge it')}</label>
      <label className="check"><input type="checkbox" checked={f.managersOnly} onChange={(e) => set('managersOnly', e.target.checked)} /> {tx('Managers only: other staff do not see it')}</label>
      <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => set('isActive', e.target.checked)} /> {tx('In use (untick to retire it)')}</label>
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save document')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

/** One document: its versions, approval, reviews, who has read it and which standards depend on it. */
function PolicyDetail({ policy: p, manage, approve, onChanged, onEdit, onClose }: { policy: any; manage: boolean; approve: boolean; onChanged: () => void; onEdit: (p: any) => void; onClose: () => void }) {
  const { me } = useSession();
  const [d, setD] = useState<any>(null);
  const [readers, setReaders] = useState<any[] | null>(null);
  const [ask, setAsk] = useState<'upload' | 'review' | null>(null);
  const [why, setWhy] = useState('');
  const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/quality/policies/${p.id}/history`).then(setD).catch((e) => setError(errText(e))); }, [p.id]);
  useEffect(load, [load]);
  const done = (text: string) => { setAsk(null); setWhy(''); setError(null); setMsg(tx(text)); load(); onChanged(); };
  const post = (path: string, body: unknown, text: string) => { setError(null); setMsg(null); api(path, { method: 'POST', body }).then(() => done(text)).catch((e) => setError(errText(e))); };
  const waiting = d?.versions.find((v: any) => v.status === 'Waiting');
  const mine = waiting && waiting.uploadedBy?.toLowerCase() === me?.userName?.toLowerCase();
  return (
    <Modal title={`${p.code} ${p.title}`} onClose={onClose} wide>
      <p>{nameOf(kinds, p.kind)}{p.area && ` · ${p.area}`} · {tx('Owner')}: {p.owner || '–'} · {tx('Review by')} {formatDate(p.reviewBy)} · {tx('every')} {p.reviewMonths} {tx('months')} {!p.isActive && <span className="badge off">{tx('Retired')}</span>}</p>
      {d?.usedFor.length > 0 && <p>{tx('Evidence for')}: {d.usedFor.join(', ')}</p>}
      <Note error={error} msg={msg} />
      {manage && !ask && <div className="row">
        {!waiting && p.isActive && <button className="btn btn-primary" onClick={() => setAsk('upload')}>{p.currentVersionId ? tx('Upload new version') : tx('Upload the file')}</button>}
        {p.isActive && <button className="btn btn-light" onClick={() => setAsk('review')}>{tx('Record a review')}</button>}
        <button className="btn btn-light" onClick={() => onEdit(p)}>{tx('Change details')}</button>
        {p.requiresAcknowledgement && <button className="btn btn-light" onClick={() => api<any[]>(`/api/quality/policies/${p.id}/acknowledgements`).then(setReaders).catch((e) => setError(errText(e)))}>{tx('Who has read it')}</button>}</div>}
      {ask === 'upload' && <UploadVersion policy={p} onCancel={() => setAsk(null)} onDone={done} />}
      {ask === 'review' && <ReviewForm policy={p} onCancel={() => setAsk(null)} onDone={done} />}
      {waiting && <div className="card subtle stack"><h3>{tx('Waiting for approval')}: {tx('version')} {waiting.version}</h3>
        <p><a href={fileUrl(waiting.id)} target="_blank" rel="noopener noreferrer">{waiting.fileName}</a> · {tx('uploaded by')} {waiting.uploadedBy}, {nzDateTime(waiting.uploadedAt)}{waiting.changeNote && <><br />{waiting.changeNote}</>}</p>
        {approve && !mine && <><label>{tx('Note (needed to return it)')}<input value={why} onChange={(e) => setWhy(e.target.value)} /></label>
          <div className="row"><button className="btn btn-primary" onClick={() => post(`/api/quality/policies/versions/${waiting.id}/decide`, { approve: true, note: orNull(why) }, 'Approved. It is now the current version.')}>{tx('Approve this version')}</button>
            <button className="btn btn-light" onClick={() => post(`/api/quality/policies/versions/${waiting.id}/decide`, { approve: false, note: why }, 'Returned.')}>{tx('Return for changes')}</button></div></>}
        {(mine || !approve) && <p className="hint">{tx('Someone other than the person who uploaded it must approve it.')}</p>}
        {manage && <div><button className="btn btn-link" onClick={() => post(`/api/quality/policies/versions/${waiting.id}/withdraw`, {}, 'Withdrawn.')}>{tx('Withdraw this file')}</button></div>}</div>}
      <h3>{tx('Versions')}</h3>
      {!d ? <p>{tx('Loading…')}</p> : <Table label="Versions" heads={['Version', 'File', 'State', 'Uploaded', 'Approved', 'What changed']} empty={d.versions.length === 0}>
        {d.versions.map((v: any) => <tr key={v.id}><td>{v.version}</td><td><a href={fileUrl(v.id)} target="_blank" rel="noopener noreferrer">{v.fileName}</a> <span className="muted">{size(v.sizeBytes)}</span>{v.textStatus !== 'Done' && <div className="muted">{nameOf(textStates, v.textStatus)}</div>}</td>
          <td>{nameOf(statuses, v.status)}</td><td>{v.uploadedBy}<br /><span className="muted">{nzDateTime(v.uploadedAt)}</span></td>
          <td>{v.approvedBy ? <>{v.approvedBy}<br /><span className="muted">{formatDate(v.approvedOn)}{v.approvedBefore && ` · ${tx('before BrightPAS')}`}</span></> : '–'}</td><td>{v.changeNote}{v.decisionNote && <div>{v.decidedBy}: {v.decisionNote}</div>}</td></tr>)}
      </Table>}
      {d?.reviews.length > 0 && <><h3>{tx('Reviews')}</h3><Table label="Reviews" heads={['Date', 'By', 'Version', 'Result', 'Note', 'Next review']} empty={false}>
        {d.reviews.map((r: any) => <tr key={r.id}><td>{formatDate(r.on)}</td><td>{r.by}</td><td>{r.version}</td><td>{r.needsChange ? tx('Needs a new version') : tx('Still right')}</td><td>{r.note}</td><td>{formatDate(r.nextReviewBy)}</td></tr>)}</Table></>}
      {readers && <><h3>{tx('Who has read it')}</h3><Table label="Who has read it" heads={['Person', 'Version', 'When']} empty={readers.length === 0}>
        {readers.map((r) => <tr key={r.id}><td>{r.userName}</td><td>{r.version} {r.version !== p.version && <span className="muted">{tx('(older version)')}</span>}</td><td>{nzDateTime(r.at)}</td></tr>)}</Table></>}
    </Modal>
  );
}

/** A problem found on the screen, shown the same way as one from the server. */
export const problem = (text: string) => new ApiError(400, { errors: [text] });

/** Checks a chosen file's size before it is sent, so a large file fails straight away. */
export const tooBig = (f: File) => f.size > maxMegabytes * 1048576 ? tx('{0} is larger than {1} MB.', f.name, maxMegabytes) : null;
const hint = 'PDF, Word (.docx), Excel (.xlsx), PowerPoint (.pptx) or a picture, up to 20 MB. Save older Word and Excel files as .docx or .xlsx first.';

/** Upload a version of one document. It waits for a second person, unless it was already approved before BrightPAS. */
function UploadVersion({ policy, onCancel, onDone }: { policy: any; onCancel: () => void; onDone: (msg: string) => void }) {
  const [file, setFile] = useState<File | null>(null);
  const [f, setF] = useState({ version: policy.currentVersionId ? '' : policy.version, changeNote: '', before: false, approvedOn: '', approvedBy: '' });
  const [busy, setBusy] = useState(false); const [error, setError] = useState<string | null>(null);
  const send = async () => {
    if (!file) { setError(tx('Choose a file.')); return; }
    const big = tooBig(file); if (big) { setError(big); return; }
    if (f.before && (!f.approvedOn || !f.approvedBy.trim())) { setError(tx('Give both who approved it and when.')); return; }
    setBusy(true); setError(null);
    try {
      await api(`/api/quality/policies/${policy.id}/versions`, { method: 'POST', body: { version: f.version, fileName: file.name, contentBase64: await fileToBase64(file), changeNote: orNull(f.changeNote), approvedOn: f.before ? f.approvedOn : null, approvedBy: f.before ? f.approvedBy : null } });
      onDone(f.before ? 'Saved as the current version.' : 'Uploaded. It now waits for someone else to approve it.');
    } catch (e) { setError(errText(e)); setBusy(false); }
  };
  return (
    <div className="card subtle stack">
      <label>{tx('File')}<input type="file" accept={fileTypes} onChange={(e) => setFile(e.target.files?.[0] ?? null)} /></label><p className="hint">{tx(hint)}</p>
      <div className="form-grid"><label>{tx('Version')}<input value={f.version} onChange={(e) => setF({ ...f, version: e.target.value })} placeholder={`${tx('now')} ${policy.version}`} /></label>
        <label>{tx('What changed')}<input value={f.changeNote} onChange={(e) => setF({ ...f, changeNote: e.target.value })} /></label></div>
      <label className="check"><input type="checkbox" checked={f.before} onChange={(e) => setF({ ...f, before: e.target.checked })} /> {tx('This file was already approved before it came into BrightPAS')}</label>
      {f.before && <div className="form-grid"><label>{tx('Approved by')}<input value={f.approvedBy} onChange={(e) => setF({ ...f, approvedBy: e.target.value })} /></label>
        <label>{tx('Approved on')}<input type="date" max={todayIso()} value={f.approvedOn} onChange={(e) => setF({ ...f, approvedOn: e.target.value })} /></label></div>}
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" disabled={busy} onClick={send}>{busy ? tx('Uploading…') : tx('Upload file')}</button><button className="btn btn-light" onClick={onCancel}>{tx('Cancel')}</button></div>
    </div>
  );
}

function ReviewForm({ policy, onCancel, onDone }: { policy: any; onCancel: () => void; onDone: (msg: string) => void }) {
  const [f, setF] = useState({ needsChange: '', note: '', next: '' }); const [error, setError] = useState<string | null>(null);
  const save = () => {
    if (!f.needsChange) { setError(tx('Choose what the review found.')); return; }
    api(`/api/quality/policies/${policy.id}/reviews`, { method: 'POST', body: { needsChange: f.needsChange === 'yes', note: orNull(f.note), nextReviewBy: f.needsChange === 'no' ? orNull(f.next) : null } }).then(() => onDone('Review saved.')).catch((e) => setError(errText(e)));
  };
  return (
    <div className="card subtle stack"><div className="form-grid">
      <Pick label="What the review found" value={f.needsChange} onChange={(v) => setF({ ...f, needsChange: v })} options={[['', 'Choose…'], ['no', 'Still right, no change needed'], ['yes', 'Needs a new version']]} />
      {f.needsChange === 'no' && <label>{tx('Next review (empty for the usual period)')}<input type="date" value={f.next} onChange={(e) => setF({ ...f, next: e.target.value })} /></label>}
      <label>{tx('Note')}<input value={f.note} onChange={(e) => setF({ ...f, note: e.target.value })} /></label></div>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save review')}</button><button className="btn btn-light" onClick={onCancel}>{tx('Cancel')}</button></div></div>
  );
}

/**
 * Guesses code, version and title from a file name such as "TDS-5.9 Blood collection v2.1.docx". Staff check the guesses before anything is sent.
 * A code is a first word with a digit in it; a version is "v2" or "version 2.1" at the end.
 */
export function guessFromName(fileName: string): { code: string; title: string; version: string } {
  let rest = fileName.replace(/\.[^.]+$/, '').replace(/_/g, ' ').trim();
  const v = /[\s(-]*\bv(?:er(?:sion)?)?\.?\s*(\d+(?:\.\d+)*)\)?$/i.exec(rest);
  if (v) rest = rest.slice(0, v.index).trim();
  const c = /^([A-Za-z]{0,8}[-. ]?\d+(?:[.-]\d+)*)[\s:–-]+(?=\S)/.exec(rest);
  return { code: c ? c[1].trim().replace(/\s/g, '-').toUpperCase() : '', title: (c ? rest.slice(c[0].length) : rest).trim(), version: v?.[1] ?? '1.0' };
}

/** Upload many files at once, for the first load. Each row makes a document (or adds a version to the one with that code). */
function BulkUpload({ rows, onClose }: { rows: any[]; onClose: () => void }) {
  const [list, setList] = useState<any[]>([]);
  const [f, setF] = useState({ kind: 'Policy', area: '', owner: '', before: true, approvedOn: '', approvedBy: '' });
  const [busy, setBusy] = useState(false); const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  const change = (i: number, patch: any) => setList((l) => l.map((x, n) => n === i ? { ...x, ...patch } : x));
  const add = (files: FileList | null) => setList((l) => [...l, ...[...(files ?? [])].map((file) => ({ file, ...guessFromName(file.name), state: '' }))]);
  const left = list.filter((x) => x.state !== 'Done');
  // One file at a time, so one problem doesn't stop the rest. A document made before its file failed is found again by its code on the next try.
  const send = async () => {
    setError(null); setMsg(null);
    if (!f.owner.trim()) { setError(tx('Give the owner.')); return; }
    if (f.before && (!f.approvedOn || !f.approvedBy.trim())) { setError(tx('Give both who approved it and when.')); return; }
    setBusy(true); let good = 0, bad = 0;
    const known = new Map(rows.map((r) => [String(r.code).toUpperCase(), r.id as string]));
    for (const [i, x] of list.entries()) {
      if (x.state === 'Done') continue;
      change(i, { state: 'Uploading…' });
      try {
        const big = tooBig(x.file); if (big) throw problem(big);
        const code = x.code.trim().toUpperCase();
        let id = known.get(code);
        if (!id) {
          id = (await api<{ id: string }>('/api/quality/policies', { method: 'POST', body: { code, title: x.title, version: x.version, owner: f.owner, link: null, reviewBy: addDays(todayIso(), 730), requiresAcknowledgement: false, isActive: true, kind: f.kind, area: orNull(f.area), reviewMonths: 24, managersOnly: false } })).id;
          known.set(code, id);
        }
        await api(`/api/quality/policies/${id}/versions`, { method: 'POST', body: { version: x.version, fileName: x.file.name, contentBase64: await fileToBase64(x.file), changeNote: null, approvedOn: f.before ? f.approvedOn : null, approvedBy: f.before ? f.approvedBy : null } });
        change(i, { state: 'Done' }); good++;
      } catch (e) { change(i, { state: errText(e) }); bad++; }
    }
    setBusy(false); setMsg(tx('{0} uploaded, {1} with a problem.', good, bad));
  };
  return (
    <Modal title={tx('Upload many files')} onClose={onClose} wide>
      <p className="muted">{tx('Choose the files, check the code, title and version BrightPAS guessed from each name, then upload. A code already in the list gets a new version.')}</p>
      <label>{tx('Files')}<input type="file" multiple accept={fileTypes} disabled={busy} onChange={(e) => { add(e.target.files); e.target.value = ''; }} /></label><p className="hint">{tx(hint)}</p>
      <div className="form-grid"><Pick label="Kind" value={f.kind} onChange={(v) => setF({ ...f, kind: v })} options={kinds} />
        <label>{tx('Area')}<input value={f.area} onChange={(e) => setF({ ...f, area: e.target.value })} /></label><label>{tx('Owner')}<input value={f.owner} onChange={(e) => setF({ ...f, owner: e.target.value })} /></label></div>
      <label className="check"><input type="checkbox" checked={f.before} onChange={(e) => setF({ ...f, before: e.target.checked })} /> {tx('These files were already approved before they came into BrightPAS')}</label>
      {f.before && <div className="form-grid"><label>{tx('Approved by')}<input value={f.approvedBy} onChange={(e) => setF({ ...f, approvedBy: e.target.value })} /></label>
        <label>{tx('Approved on')}<input type="date" max={todayIso()} value={f.approvedOn} onChange={(e) => setF({ ...f, approvedOn: e.target.value })} /></label></div>}
      {list.length > 0 && <Table label="Files to upload" heads={['File', 'Code', 'Title', 'Version', 'State']} empty={false}>
        {list.map((x, i) => { const locked = busy || x.state === 'Done'; return <tr key={i}><td>{x.file.name}</td>
          <td><input aria-label={`${tx('Code')} ${i + 1}`} value={x.code} disabled={locked} onChange={(e) => change(i, { code: e.target.value })} /></td><td><input aria-label={`${tx('Title')} ${i + 1}`} value={x.title} disabled={locked} onChange={(e) => change(i, { title: e.target.value })} /></td>
          <td><input aria-label={`${tx('Version')} ${i + 1}`} value={x.version} disabled={locked} onChange={(e) => change(i, { version: e.target.value })} /></td><td>{x.state === 'Done' ? <span className="badge ok">{tx('Done')}</span> : tx(x.state)} {!locked && <button className="btn btn-link" onClick={() => setList(list.filter((_, n) => n !== i))}>{tx('Leave out')}</button>}</td></tr>; })}
      </Table>}
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-primary" disabled={busy || left.length === 0} onClick={send}>{tx('Upload files')} ({left.length})</button><button className="btn btn-light" disabled={busy} onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

/** How early documents show as due, and the address for the weekly list. */
function Reminders({ onClose }: { onClose: () => void }) {
  const [s, setS] = useState<any>(null); const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => { api('/api/quality/policies/reminders').then(setS).catch((e) => setError(errText(e))); }, []);
  const save = () => { setError(null); setMsg(null); api('/api/quality/policies/reminders', { method: 'PUT', body: { days: Number(s.days), email: orNull(s.email) } }).then(() => setMsg(tx('Saved.'))).catch((e) => setError(errText(e))); };
  return (
    <Modal title={tx('Review reminders')} onClose={onClose}>
      {s && <><label>{tx('Show a document as due: days before its review date')}<input type="number" min={1} max={365} value={s.days} onChange={(e) => setS({ ...s, days: e.target.value })} /></label>
        <label>{tx('Email the list once a week to (empty for no email)')}<input type="email" value={s.email ?? ''} onChange={(e) => setS({ ...s, email: e.target.value })} /></label>
        <p className="hint">{tx('Uses the email settings already in BrightPAS. An email only goes when something is due.')}{s.sentOn && ` ${tx('Last sent')} ${formatDate(s.sentOn)}.`}</p></>}
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-primary" disabled={!s} onClick={save}>{tx('Save reminders')}</button><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}
