import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText, PatientSummary, Perm } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type Source = { id: string; code: string; name: string; authority: string | null; isActive: boolean };
type Settings = { autoLink: boolean; autoLinkScore: number; reviewScore: number };
type Meta = { settings: Settings; sources: Source[]; max: number };
type PersonView = { patientId: string | null; mrn: string | null; name: string; dateOfBirth: string | null; sex: string; healthId: string | null; postcode: string | null; phone: string | null };
type Candidate = { id: string; kind: string; score: number; reasons: string; status: string; left: PersonView; right: PersonView; leftSource: string | null; identityId: string | null; foundAt: string; decidedBy: string | null; note: string | null };
type Identity = { id: string; source: string; sourceName: string; localId: string; person: PersonView; state: string; score: number | null; patientId: string | null; patient: string | null; mrn: string | null; receivedAt: string; linkedAt: string | null; linkedBy: string | null };
type SourceStats = { code: string; name: string; identities: number; linked: number; review: number; unlinked: number };
type Stats = { identities: number; linked: number; review: number; unlinked: number; openCandidates: number; duplicatesOpen: number; mergesRequested: number; notSame: number; sources: SourceStats[] };
type Xref = { patientId: string; mrn: string; nhi: string | null; nationalId: string | null; name: string; identities: { source: string; sourceName: string; authority: string | null; localId: string; state: string }[] };

const stateLabel: Record<string, string> = { Unlinked: 'Not linked', Review: 'To review', AutoLinked: 'Linked automatically', Linked: 'Linked' };
const day = (d: string | null) => (d ? d.split('-').reverse().join('/') : '–');
const when = (iso: string) => new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: orgZone() });

/** Master patient index (0.62.0, ADR 0079): possible matches to review, identities from other systems, cross-reference, figures and set-up. */
export default function Empi() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['review', 'Possible matches'], ['identities', 'Other systems’ numbers'], ['xref', 'Look up'], ['figures', 'Figures']];
  if (can(Perm.EmpiManage)) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? 'review';
  const current = tabs.some(([k]) => k === tab) ? tab : 'review';
  const canLink = can(Perm.EmpiLink) || can(Perm.EmpiManage);
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/empi/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Master patient index')}</h1><p className="muted">{tx('Links the numbers other systems use for a patient to one record, and finds duplicate records.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {current === 'review' && <Review canLink={canLink} />}
      {current === 'identities' && <Identities canLink={canLink} />}
      {current === 'xref' && meta && <Lookup meta={meta} />}
      {current === 'figures' && <Figures />}
      {current === 'setup' && meta && <Setup meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

function Person({ p, label }: { p: PersonView; label: string }) {
  return (
    <div className="stack-sm">
      <div className="small muted">{label}</div>
      <strong>{p.name}</strong>
      <div className="small">{day(p.dateOfBirth)} · {p.sex}{p.mrn ? ` · ${p.mrn}` : ''}</div>
      <div className="small muted">{p.healthId ?? tx('no health number')}{p.postcode ? ` · ${p.postcode}` : ''}{p.phone ? ` · ${p.phone}` : ''}</div>
    </div>
  );
}

function Review({ canLink }: { canLink: boolean }) {
  const [rows, setRows] = useState<Candidate[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const [deciding, setDeciding] = useState<{ c: Candidate; same: boolean } | null>(null);
  const load = useCallback(() => { setError(null); api<Candidate[]>('/api/empi/candidates?open=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const scan = async () => {
    setError(null); setNote(null);
    try { const r = await api<{ found: number }>('/api/empi/scan', { body: {} }); setNote(`${r.found} ${tx('new possible duplicate(s) found')}`); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Possible matches to review')}</h2>{canLink && <button className="btn btn-light" onClick={scan}>{tx('Look for duplicates')}</button>}</div>
      {note && <p className="ok">{note}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('Nothing to review.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Possible matches')}>
          <table className="results">
            <thead><tr><th>{tx('From')}</th><th>{tx('Patient in BrightPAS')}</th><th>{tx('Score')}</th><th>{tx('Why')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((c) => (
              <tr key={c.id}>
                <td><Person p={c.left} label={c.kind === 'duplicate' ? tx('Duplicate record?') : (c.leftSource ?? '')} /></td>
                <td><Person p={c.right} label={tx('Register')} /></td>
                <td><strong>{c.score}</strong></td>
                <td className="small">{c.reasons}</td>
                <td className="actions">{canLink && <>
                  <button className="btn btn-link" onClick={() => setDeciding({ c, same: true })}>{c.kind === 'duplicate' ? tx('Same person – ask to merge') : tx('Same person – link')}</button>
                  <button className="btn btn-link" onClick={() => setDeciding({ c, same: false })}>{tx('Not the same person')}</button>
                </>}</td>
              </tr>))}</tbody>
          </table>
        </div>))}
      {deciding && <Decide c={deciding.c} same={deciding.same} onClose={() => setDeciding(null)} onDone={() => { setDeciding(null); load(); }} />}
    </section>
  );
}

function Decide({ c, same, onClose, onDone }: { c: Candidate; same: boolean; onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/empi/candidates/${c.id}/decide`, { body: { same, note: text } }); onDone(); } catch (e) { setError(errText(e)); } };
  const title = same ? (c.kind === 'duplicate' ? tx('Ask to merge the two records') : tx('Link to this patient')) : tx('Not the same person');
  return (
    <Modal title={title} onClose={onClose}>
      <div className="row"><Person p={c.left} label={c.leftSource ?? tx('Record')} /><Person p={c.right} label={tx('Register')} /></div>
      {same && c.kind === 'duplicate' && <p className="small muted">{tx('A second person approves the merge in Identity checks.')}</p>}
      <label>{same && c.kind === 'duplicate' ? tx('How you confirmed they are the same person') : tx('Note (optional)')}<textarea value={text} onChange={(e) => setText(e.target.value)} maxLength={500} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Identities({ canLink }: { canLink: boolean }) {
  const [view, setView] = useState('all');
  const [search, setSearch] = useState('');
  const [rows, setRows] = useState<Identity[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [linking, setLinking] = useState<Identity | null>(null);
  const [unlinking, setUnlinking] = useState<Identity | null>(null);
  const load = useCallback(() => {
    setError(null);
    api<Identity[]>(`/api/empi/identities?view=${view}&search=${encodeURIComponent(search)}`).then(setRows).catch((e) => setError(errText(e)));
  }, [view, search]);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <h2>{tx('Other systems’ numbers')}</h2>
      <div className="row">
        <label>{tx('Show')}<select aria-label={tx('Show')} value={view} onChange={(e) => setView(e.target.value)}>
          <option value="all">{tx('All')}</option><option value="unlinked">{tx('Not linked')}</option><option value="review">{tx('To review')}</option><option value="linked">{tx('Linked')}</option>
        </select></label>
        <label>{tx('Number or family name')}<input value={search} onChange={(e) => setSearch(e.target.value)} maxLength={60} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('None.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Identities')}>
          <table className="results">
            <thead><tr><th>{tx('System')}</th><th>{tx('As they know the patient')}</th><th>{tx('State')}</th><th>{tx('Linked to')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((i) => (
              <tr key={i.id}>
                <td>{i.sourceName}<div className="small muted">{i.source} {i.localId}</div></td>
                <td>{i.person.name}<div className="small muted">{day(i.person.dateOfBirth)} · {i.person.sex}{i.person.healthId ? ` · ${i.person.healthId}` : ''}</div></td>
                <td>{tx(stateLabel[i.state] ?? i.state)}{i.score !== null && <div className="small muted">{tx('score')} {i.score}</div>}</td>
                <td>{i.patient ? <>{i.patient}<div className="small muted">{i.mrn}{i.linkedBy ? ` · ${i.linkedBy}` : ''}{i.linkedAt ? ` · ${when(i.linkedAt)}` : ''}</div></> : '–'}</td>
                <td className="actions">{canLink && (i.patientId
                  ? <button className="btn btn-link" onClick={() => setUnlinking(i)}>{tx('Unlink')}</button>
                  : <button className="btn btn-link" onClick={() => setLinking(i)}>{tx('Link to a patient')}</button>)}</td>
              </tr>))}</tbody>
          </table>
        </div>))}
      {linking && <LinkForm i={linking} onClose={() => setLinking(null)} onDone={() => { setLinking(null); load(); }} />}
      {unlinking && <UnlinkForm i={unlinking} onClose={() => setUnlinking(null)} onDone={() => { setUnlinking(null); load(); }} />}
    </section>
  );
}

function LinkForm({ i, onClose, onDone }: { i: Identity; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api(`/api/empi/identities/${i.id}/link`, { body: { patientId: patient.id } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Link to a patient')} – ${i.source} ${i.localId}`} onClose={onClose} wide>
      <p>{i.person.name} · {day(i.person.dateOfBirth)} · {i.person.sex}</p>
      <PatientPicker value={patient} onChange={setPatient} />
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save link')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function UnlinkForm({ i, onClose, onDone }: { i: Identity; onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api(`/api/empi/identities/${i.id}/unlink`, { body: { text } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={`${tx('Unlink')} – ${i.source} ${i.localId}`} onClose={onClose}>
      <p>{i.person.name} → {i.patient}</p>
      <label>{tx('Why the link is wrong')}<textarea value={text} onChange={(e) => setText(e.target.value)} maxLength={500} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Lookup({ meta }: { meta: Meta }) {
  const [source, setSource] = useState(meta.sources[0]?.code ?? '');
  const [id, setId] = useState('');
  const [x, setX] = useState<Xref | null>(null);
  const [error, setError] = useState<string | null>(null);
  const find = async () => {
    setError(null); setX(null);
    try { setX(await api<Xref>(`/api/empi/xref?source=${encodeURIComponent(source)}&id=${encodeURIComponent(id)}`)); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Look up a patient by another system’s number')}</h2>
      <div className="row">
        <label>{tx('System')}<select aria-label={tx('System')} value={source} onChange={(e) => setSource(e.target.value)}>{meta.sources.map((s) => <option key={s.id} value={s.code}>{s.name}</option>)}</select></label>
        <label>{tx('Their number')}<input value={id} onChange={(e) => setId(e.target.value)} maxLength={60} /></label>
        <button className="btn" onClick={find}>{tx('Look up')}</button>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {x && <div className="stack">
        <p><strong>{x.name}</strong> · {x.mrn}{x.nhi ? ` · NHI ${x.nhi}` : ''}{x.nationalId ? ` · ${x.nationalId}` : ''}</p>
        <ul>{x.identities.map((i) => <li key={`${i.source}-${i.localId}`}>{i.sourceName}: <strong>{i.localId}</strong>{i.authority ? <span className="small muted"> ({i.authority})</span> : null}</li>)}</ul>
      </div>}
    </section>
  );
}

function Figures() {
  const [s, setS] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Stats>('/api/empi/stats').then(setS).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      {error && <div className="error" role="alert">{error}</div>}
      {s && <>
        <p>{s.identities}{' '}{tx('numbers from other systems')} · {s.linked}{' '}{tx('linked')} · {s.review}{' '}{tx('to review')} · {s.unlinked}{' '}{tx('not linked')}</p>
        <p>{s.openCandidates}{' '}{tx('possible matches open')} ({s.duplicatesOpen}{' '}{tx('duplicates')}) · {s.mergesRequested}{' '}{tx('merges asked for')} · {s.notSame}{' '}{tx('marked not the same')}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('By system')}>
          <table className="results">
            <thead><tr><th>{tx('System')}</th><th>{tx('Numbers')}</th><th>{tx('Linked')}</th><th>{tx('To review')}</th><th>{tx('Not linked')}</th></tr></thead>
            <tbody>{s.sources.map((x) => <tr key={x.code}><td>{x.name}</td><td>{x.identities}</td><td>{x.linked}</td><td>{x.review}</td><td>{x.unlinked}</td></tr>)}</tbody>
          </table>
        </div>
      </>}
    </section>
  );
}

function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [editing, setEditing] = useState<Partial<Source> | null>(null);
  const [settings, setSettings] = useState<Settings>(meta.settings);
  const [text, setText] = useState('');
  const [result, setResult] = useState<{ linked: number; review: number; unlinked: number; problems: string[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const saveSettings = async () => { setError(null); setSaved(false); try { await api('/api/empi/settings', { method: 'PUT', body: settings }); setSaved(true); onSaved(); } catch (e) { setError(errText(e)); } };
  const pick = async (f: File | undefined) => { if (f) setText(await f.text()); };
  const load = async () => { setError(null); try { setResult(await api('/api/empi/import', { body: { text } })); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row-between"><h2>{tx('Other systems')}</h2><button className="btn" onClick={() => setEditing({ isActive: true })}>{tx('Add system')}</button></div>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Other systems')}>
          <table className="results">
            <thead><tr><th>{tx('Code')}</th><th>{tx('Name')}</th><th>{tx('Assigning authority')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{meta.sources.map((s) => <tr key={s.id}><td>{s.code}</td><td>{s.name}{!s.isActive && <span className="badge">{tx('not in use')}</span>}</td><td className="small">{s.authority ?? '–'}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditing(s)}>{tx('Edit system')}</button></td></tr>)}</tbody>
          </table>
        </div>
      </section>
      <section className="card stack">
        <h2>{tx('Match scores')}</h2>
        <p className="small muted">{tx('Scores go up to')} {meta.max}. {tx('Without the same health number the most is 16, so automatic linking always needs the health number to match.')}</p>
        <div className="row">
          <label>{tx('Review from score')}<input type="number" min={1} max={meta.max} value={settings.reviewScore} onChange={(e) => setSettings((x) => ({ ...x, reviewScore: Number(e.target.value) }))} /></label>
          <label>{tx('Link automatically from score')}<input type="number" min={2} max={meta.max} value={settings.autoLinkScore} onChange={(e) => setSettings((x) => ({ ...x, autoLinkScore: Number(e.target.value) }))} /></label>
        </div>
        <label className="check"><input type="checkbox" checked={settings.autoLink} onChange={(e) => setSettings((x) => ({ ...x, autoLink: e.target.checked }))} /> {tx('Link high scores automatically')}</label>
        <div className="row"><button className="btn" onClick={saveSettings}>{tx('Save match settings')}</button>{saved && <span className="ok">{tx('Saved.')}</span>}</div>
      </section>
      <section className="card stack">
        <h2>{tx('Read a file of numbers')}</h2>
        <p className="small muted">{tx('CSV: system code, their number, family name, given names, birth date (yyyy-mm-dd), sex, health number, postcode, phone.')}</p>
        <label>{tx('File')}<input type="file" accept=".csv,.txt" onChange={(e) => pick(e.target.files?.[0])} /></label>
        <label>{tx('Or paste it')}<textarea value={text} onChange={(e) => setText(e.target.value)} rows={5} /></label>
        <div className="row"><button className="btn" onClick={load}>{tx('Read numbers')}</button></div>
        {result && <div className="stack"><p className="ok">{result.linked} {tx('linked')} · {result.review} {tx('to review')} · {result.unlinked} {tx('not linked')}</p>{result.problems.length > 0 && <ul className="small">{result.problems.map((p) => <li key={p}>{p}</li>)}</ul>}</div>}
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {editing && <SourceForm s={editing} onClose={() => setEditing(null)} onDone={() => { setEditing(null); onSaved(); }} />}
    </div>
  );
}

function SourceForm({ s: start, onClose, onDone }: { s: Partial<Source>; onClose: () => void; onDone: () => void }) {
  const [s, setS] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/empi/sources', { body: { id: s.id ?? null, code: s.code ?? '', name: s.name ?? '', authority: s.authority ?? null, isActive: s.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={s.id ? tx('Edit system') : tx('Add system')} onClose={onClose}>
      <div className="row">
        <label>{tx('Code')}<input value={s.code ?? ''} onChange={(e) => setS((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
        <label>{tx('Name')}<input value={s.name ?? ''} onChange={(e) => setS((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
      </div>
      <label>{tx('Assigning authority (OID or web address)')}<input value={s.authority ?? ''} onChange={(e) => setS((x) => ({ ...x, authority: e.target.value }))} maxLength={200} /></label>
      <label className="check"><input type="checkbox" checked={s.isActive ?? true} onChange={(e) => setS((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save system')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}
