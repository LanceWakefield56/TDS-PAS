import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

type Version = { id: string; code: string; name: string; country: string; currency: string; basePrice: number; isDemo: boolean; isActive: boolean; isCurrent: boolean; groups: number; rules: number; notes: string | null };
type Meta = { versions: Version[]; current: Version | null; countries: string[]; separations: string[]; coding: boolean; exportHeader: string };
type Episode = { id: string; source: string; patientId: string; patient: string; reference: string; admissionDate: string; dischargeDate: string; los: number; sex: string; ageYears: number; separation: string; principalDiagnosis: string; otherDiagnoses: string | null; procedures: string | null; state: string; version: string | null; drgCode: string | null; drgTitle: string | null; mdc: string | null; band: string | null; weight: number | null; funding: number | null; currency: string | null; trace: string | null; groupedBy: string | null; groupedAt: string | null };
type Count = { code: string; title: string; episodes: number; weight: number; funding: number; avgLos: number | null; alos: number | null };
type Stats = { version: string | null; currency: string | null; episodes: number; grouped: number; ungroupable: number; toGroup: number; totalWeight: number; casemixIndex: number | null; funding: number; sameDay: number; shortStay: number; longStay: number; topDrgs: Count[]; byMdc: { key: string; value: number }[] };
type Group = { id: string; code: string; title: string; mdc: string | null; weight: number; sameDayWeight: number | null; alos: number; lowTrim: number; highTrim: number; perDiem: number };
type Rule = { id: string; sequence: number; drgCode: string; diagnoses: string | null; procedures: string | null; complications: string | null; minComplications: number; ageFrom: number | null; ageTo: number | null };
type Imported = { added: number; updated: number; problems: string[] };

const countryLabel: Record<string, string> = { NZ: 'New Zealand', AU: 'Australia', GB: 'United Kingdom', US: 'United States' };
const bandLabel: Record<string, string> = { SameDay: 'Same day', ShortStay: 'Short stay', Inlier: 'Within trim points', LongStay: 'Long stay' };
const stateLabel: Record<string, string> = { ToGroup: 'To group', Grouped: 'Grouped', Ungroupable: 'Cannot group' };
const views: [string, string][] = [['all', 'All'], ['togroup', 'To group'], ['ungroupable', 'Cannot group'], ['outliers', 'Outliers'], ['grouped', 'Grouped']];
const day = (d: string) => d.split('-').reverse().join('/');
const w4 = (v: number | null) => (v === null ? '–' : v.toFixed(4));

/** DRG groupers and casemix (0.61.0, ADR 0078): episodes and their DRGs, official grouper files, figures and grouper tables. */
export default function Drg() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['episodes', 'Episodes'], ['figures', 'Casemix figures'], ['tables', 'Grouper tables']];
  const tab = params.get('tab') ?? 'episodes';
  const current = tabs.some(([k]) => k === tab) ? tab : 'episodes';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/drg/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('DRG and casemix')}</h1><p className="muted">{tx('Groups coded episodes to DRGs, works out cost weights and funding, and shows the casemix.')}</p></div>
      {meta && <p className="small">{meta.current ? <>{tx('Grouper in use')}: <strong>{meta.current.code}</strong> – {meta.current.name} · {meta.current.currency} {meta.current.basePrice.toFixed(2)} {tx('per cost weight')}{meta.current.isDemo && <> · <span className="badge warn">{tx('Demo table – not official')}</span></>}</> : <span className="badge warn">{tx('No grouper version chosen yet')}</span>}</p>}
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'episodes' && <Episodes meta={meta} canGroup={can(Perm.DrgGroup) || can(Perm.DrgManage)} />}
      {current === 'figures' && <Figures />}
      {meta && current === 'tables' && <Tables meta={meta} canManage={can(Perm.DrgManage)} onSaved={loadMeta} />}
    </div>
  );
}

function Episodes({ meta, canGroup }: { meta: Meta; canGroup: boolean }) {
  const [view, setView] = useState('all');
  const [rows, setRows] = useState<Episode[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [results, setResults] = useState(false);
  const [open, setOpen] = useState<Episode | null>(null);
  const load = useCallback(() => { setError(null); api<Episode[]>(`/api/drg/episodes?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  useEffect(load, [load]);
  const run = async (regroup: boolean) => {
    setError(null); setNote(null);
    try { const r = await api<{ grouped: number; ungroupable: number }>('/api/drg/group', { body: { regroup } }); setNote(`${r.grouped} ${tx('grouped')} · ${r.ungroupable} ${tx('cannot be grouped')}`); load(); } catch (e) { setError(errText(e)); }
  };
  const pull = async () => {
    setError(null); setNote(null);
    try { const r = await api<Imported>('/api/drg/from-coding', { body: {} }); setNote(`${r.added} ${tx('new')} · ${r.updated} ${tx('changed')}${r.problems.length ? ` · ${r.problems.join('; ')}` : ''}`); load(); } catch (e) { setError(errText(e)); }
  };
  const remove = async (e: Episode) => { setError(null); try { await api(`/api/drg/episodes/${e.id}/remove`, { body: {} }); setOpen(null); load(); } catch (x) { setError(errText(x)); } };
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Episodes')}</h2>
        {canGroup && <div className="row">
          {meta.coding && <button className="btn btn-light" onClick={pull}>{tx('Bring in coded episodes')}</button>}
          <button className="btn" onClick={() => run(false)}>{tx('Group waiting episodes')}</button>
          <button className="btn btn-light" onClick={() => run(true)}>{tx('Regroup all')}</button>
          <button className="btn btn-light" onClick={() => setAdding(true)}>{tx('Add episode')}</button>
        </div>}
      </div>
      <div className="row">
        <label>{tx('Show')}<select aria-label={tx('Show')} value={view} onChange={(e) => setView(e.target.value)}>{views.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        {canGroup && <>
          <ExportButton className="btn btn-light" label={tx('Export for official grouper')} path="/api/drg/export" body={{ onlyToGroup: false }} />
          <button className="btn btn-light" onClick={() => setResults(true)}>{tx('Read grouper results')}</button>
        </>}
      </div>
      {note && <p className="ok">{note}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No episodes.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Episodes')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Stay')}</th><th>{tx('Diagnosis')}</th><th>{tx('DRG')}</th><th>{tx('Weight')}</th><th>{tx('Funding')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((e) => (
              <tr key={e.id} className={e.state === 'Ungroupable' ? 'row-warn' : ''}>
                <td><strong>{e.patient}</strong><div className="small muted">{e.reference} · {e.sex} {e.ageYears}</div></td>
                <td>{day(e.admissionDate)} – {day(e.dischargeDate)}<div className="small muted">{e.los} {tx('day(s)')} · {tx(e.separation)}</div></td>
                <td>{e.principalDiagnosis}<div className="small muted">{e.procedures ?? ''}</div></td>
                <td>{e.drgCode ? <><strong>{e.drgCode}</strong> {e.drgTitle}</> : <span className="badge warn">{tx(stateLabel[e.state] ?? e.state)}</span>}{e.band && <div className="small muted">{tx(bandLabel[e.band] ?? e.band)}{e.groupedBy === 'external' ? ` · ${tx('official grouper')}` : ''}</div>}</td>
                <td>{w4(e.weight)}</td>
                <td>{e.funding !== null ? `${e.currency ?? ''} ${e.funding.toFixed(2)}` : '–'}</td>
                <td className="actions"><button className="btn btn-link" onClick={() => setOpen(e)}>{tx('Details')}</button></td>
              </tr>))}</tbody>
          </table>
        </div>))}
      {adding && <EpisodeForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {results && <ResultsForm onClose={() => setResults(false)} onDone={load} />}
      {open && (
        <Modal title={`${open.reference} – ${open.patient}`} onClose={() => setOpen(null)}>
          <dl className="facts">
            <dt>{tx('Principal diagnosis')}</dt><dd>{open.principalDiagnosis}</dd>
            <dt>{tx('Other diagnoses')}</dt><dd>{open.otherDiagnoses ?? '–'}</dd>
            <dt>{tx('Procedures')}</dt><dd>{open.procedures ?? '–'}</dd>
            <dt>{tx('DRG')}</dt><dd>{open.drgCode ?? '–'} {open.drgTitle ?? ''} {open.mdc ? `(MDC ${open.mdc})` : ''}</dd>
            <dt>{tx('How it was worked out')}</dt><dd>{open.trace ?? '–'}</dd>
            <dt>{tx('Grouper')}</dt><dd>{open.version ?? '–'}</dd>
          </dl>
          <div className="row">
            {canGroup && open.source !== 'coding' && <button className="btn btn-warn" onClick={() => remove(open)}>{tx('Remove episode')}</button>}
            <button className="btn btn-light" onClick={() => setOpen(null)}>{tx('Done')}</button>
          </div>
        </Modal>)}
    </section>
  );
}

function EpisodeForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [admitted, setAdmitted] = useState(addDays(todayIso(), -3));
  const [discharged, setDischarged] = useState(todayIso());
  const [separation, setSeparation] = useState('Home');
  const [pdx, setPdx] = useState('');
  const [other, setOther] = useState('');
  const [procs, setProcs] = useState('');
  const [reference, setReference] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/drg/episodes', { body: { patientId: patient.id, reference, admissionDate: admitted, dischargeDate: discharged, separation, principalDiagnosis: pdx, otherDiagnoses: other, procedures: procs } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Add episode')} onClose={onClose} wide>
      <PatientPicker value={patient} onChange={setPatient} />
      <div className="row">
        <label>{tx('Admitted')}<input type="date" value={admitted} onChange={(e) => setAdmitted(e.target.value)} /></label>
        <label>{tx('Discharged')}<input type="date" value={discharged} onChange={(e) => setDischarged(e.target.value)} /></label>
        <label>{tx('How the stay ended')}<select value={separation} onChange={(e) => setSeparation(e.target.value)}>{meta.separations.map((s) => <option key={s} value={s}>{tx(s)}</option>)}</select></label>
      </div>
      <div className="row">
        <label>{tx('Principal diagnosis (ICD-10)')}<input value={pdx} onChange={(e) => setPdx(e.target.value)} maxLength={10} placeholder="K80.20" /></label>
        <label>{tx('Reference (optional)')}<input value={reference} onChange={(e) => setReference(e.target.value)} maxLength={40} /></label>
      </div>
      <label>{tx('Other diagnoses')}<input value={other} onChange={(e) => setOther(e.target.value)} maxLength={400} placeholder="E11.9; I10" /></label>
      <label>{tx('Procedures')}<input value={procs} onChange={(e) => setProcs(e.target.value)} maxLength={400} placeholder="30445-00" /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save episode')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ResultsForm({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [result, setResult] = useState<Imported | null>(null);
  const [error, setError] = useState<string | null>(null);
  const pick = async (f: File | undefined) => { if (f) setText(await f.text()); };
  const save = async () => { setError(null); try { setResult(await api<Imported>('/api/drg/results', { body: { text } })); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Read grouper results')} onClose={onClose}>
      <p className="small muted">{tx('The file from the official grouper program: episode, DRG and (optionally) weight on each line.')}</p>
      <label>{tx('File')}<input type="file" accept=".csv,.txt" onChange={(e) => pick(e.target.files?.[0])} /></label>
      <label>{tx('Or paste it')}<textarea value={text} onChange={(e) => setText(e.target.value)} rows={6} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {result && <div className="stack"><p className="ok">{result.updated} {tx('episode(s) updated')}</p>{result.problems.length > 0 && <ul className="small">{result.problems.map((p) => <li key={p}>{p}</li>)}</ul>}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Read results')}</button><button className="btn btn-light" onClick={onClose}>{tx('Done')}</button></div>
    </Modal>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -89));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/drg/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Casemix figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.episodes}{' '}{tx('episodes')} · {stats.grouped}{' '}{tx('grouped')} · {stats.ungroupable}{' '}{tx('cannot be grouped')} · {stats.toGroup}{' '}{tx('waiting')}</p>
        <p>{tx('Total cost weight')} <strong>{stats.totalWeight.toFixed(4)}</strong> · {tx('Casemix index')} <strong>{w4(stats.casemixIndex)}</strong> · {tx('Funding')} <strong>{stats.currency ?? ''} {stats.funding.toFixed(2)}</strong></p>
        <p className="small">{tx('Same day')} {stats.sameDay} · {tx('Short stay')} {stats.shortStay} · {tx('Long stay')} {stats.longStay}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Top DRGs')}>
          <table className="results">
            <thead><tr><th>{tx('DRG')}</th><th>{tx('Episodes')}</th><th>{tx('Cost weight')}</th><th>{tx('Funding')}</th><th>{tx('Average stay')}</th><th>{tx('Expected stay')}</th></tr></thead>
            <tbody>{stats.topDrgs.map((d) => <tr key={d.code}><td><strong>{d.code}</strong> {d.title}</td><td>{d.episodes}</td><td>{d.weight.toFixed(4)}</td><td>{d.funding.toFixed(2)}</td><td>{d.avgLos ?? '–'}</td><td>{d.alos ?? '–'}</td></tr>)}</tbody>
          </table>
        </div>
        {stats.byMdc.length > 0 && <p className="small">{tx('Cost weight by MDC')}: {stats.byMdc.map((m) => `${m.key} ${m.value.toFixed(2)}`).join(' · ')}</p>}
      </>}
    </section>
  );
}

function Tables({ meta, canManage, onSaved }: { meta: Meta; canManage: boolean; onSaved: () => void }) {
  const [sel, setSel] = useState(meta.current?.id ?? meta.versions[0]?.id ?? '');
  const [groups, setGroups] = useState<Group[] | null>(null);
  const [rules, setRules] = useState<Rule[] | null>(null);
  const [editing, setEditing] = useState<Partial<Version> | null>(null);
  const [loading, setLoading] = useState<'groups' | 'rules' | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    if (!sel) return;
    setError(null);
    api<Group[]>(`/api/drg/versions/${sel}/groups`).then(setGroups).catch((e) => setError(errText(e)));
    api<Rule[]>(`/api/drg/versions/${sel}/rules`).then(setRules).catch((e) => setError(errText(e)));
  }, [sel]);
  useEffect(load, [load]);
  const v = meta.versions.find((x) => x.id === sel);
  const use = async () => { setError(null); try { await api(`/api/drg/versions/${sel}/use`, { body: {} }); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Grouper tables')}</h2>{canManage && <button className="btn" onClick={() => setEditing({ country: 'AU', currency: 'AUD', isActive: true })}>{tx('Add version')}</button>}</div>
      <p className="small muted">{tx('Load the DRG table and grouping rules from your licensed grouper files (CSV). Hospitals with an official grouper program can export episodes to it and read its results back instead.')}</p>
      {meta.versions.length === 0 ? <p className="muted">{tx('No grouper versions yet.')}</p> : <>
        <div className="row">
          <label>{tx('Version')}<select aria-label={tx('Version')} value={sel} onChange={(e) => setSel(e.target.value)}>{meta.versions.map((x) => <option key={x.id} value={x.id}>{x.code} – {tx(countryLabel[x.country] ?? x.country)}{x.isCurrent ? ` (${tx('in use')})` : ''}</option>)}</select></label>
          {v && canManage && <>
            <button className="btn btn-light" onClick={() => setEditing(v)}>{tx('Edit version')}</button>
            <button className="btn btn-light" onClick={() => setLoading('groups')}>{tx('Load DRG table')}</button>
            <button className="btn btn-light" onClick={() => setLoading('rules')}>{tx('Load grouping rules')}</button>
            {!v.isCurrent && <button className="btn" onClick={use}>{tx('Use this version')}</button>}
          </>}
        </div>
        {v && <p className="small">{v.name} · {v.currency} {v.basePrice.toFixed(2)} {tx('per cost weight')} · {v.groups} {tx('DRGs')} · {v.rules} {tx('rules')}{v.isDemo ? ` · ${tx('Demo table – not official')}` : ''}</p>}
      </>}
      {error && <div className="error" role="alert">{error}</div>}
      {groups && groups.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('DRG table')}>
          <table className="results">
            <thead><tr><th>{tx('DRG')}</th><th>{tx('MDC')}</th><th>{tx('Weight')}</th><th>{tx('Same day')}</th><th>{tx('Expected stay')}</th><th>{tx('Trim points')}</th><th>{tx('Per day over')}</th></tr></thead>
            <tbody>{groups.map((g) => <tr key={g.id}><td><strong>{g.code}</strong> {g.title}</td><td>{g.mdc ?? ''}</td><td>{g.weight.toFixed(4)}</td><td>{w4(g.sameDayWeight)}</td><td>{g.alos}</td><td>{g.lowTrim}–{g.highTrim}</td><td>{g.perDiem.toFixed(4)}</td></tr>)}</tbody>
          </table>
        </div>)}
      {rules && rules.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Grouping rules')}>
          <table className="results">
            <thead><tr><th>{tx('Order')}</th><th>{tx('DRG')}</th><th>{tx('Principal diagnosis starts')}</th><th>{tx('Procedure starts')}</th><th>{tx('Complications')}</th><th>{tx('Age')}</th></tr></thead>
            <tbody>{rules.map((r) => <tr key={r.id}><td>{r.sequence}</td><td>{r.drgCode}</td><td>{r.diagnoses ?? tx('any')}</td><td>{r.procedures ?? '–'}</td><td>{r.minComplications > 0 ? `≥ ${r.minComplications}: ${r.complications}` : '–'}</td><td>{r.ageFrom ?? ''}{r.ageFrom !== null || r.ageTo !== null ? '–' : ''}{r.ageTo ?? ''}</td></tr>)}</tbody>
          </table>
        </div>)}
      {editing && <VersionForm meta={meta} v={editing} onClose={() => setEditing(null)} onDone={() => { setEditing(null); onSaved(); }} />}
      {loading && sel && <LoadForm versionId={sel} kind={loading} onClose={() => setLoading(null)} onDone={() => { load(); onSaved(); }} />}
    </section>
  );
}

function VersionForm({ meta, v: start, onClose, onDone }: { meta: Meta; v: Partial<Version>; onClose: () => void; onDone: () => void }) {
  const [v, setV] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/drg/versions', { body: { id: v.id ?? null, code: v.code ?? '', name: v.name ?? '', country: v.country ?? 'AU', currency: v.currency ?? '', basePrice: Number(v.basePrice ?? 0), isActive: v.isActive ?? true, notes: v.notes ?? null, isDemo: v.isDemo ?? false } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={v.id ? tx('Edit version') : tx('Add version')} onClose={onClose}>
      <div className="row">
        <label>{tx('Code')}<input value={v.code ?? ''} onChange={(e) => setV((x) => ({ ...x, code: e.target.value }))} maxLength={30} placeholder="AR-DRG 11.0" /></label>
        <label>{tx('Name')}<input value={v.name ?? ''} onChange={(e) => setV((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
      </div>
      <div className="row">
        <label>{tx('Country')}<select value={v.country ?? 'AU'} onChange={(e) => setV((x) => ({ ...x, country: e.target.value }))}>{meta.countries.map((c) => <option key={c} value={c}>{tx(countryLabel[c] ?? c)}</option>)}</select></label>
        <label>{tx('Currency')}<input value={v.currency ?? ''} onChange={(e) => setV((x) => ({ ...x, currency: e.target.value }))} maxLength={3} /></label>
        <label>{tx('Price for one cost weight')}<input type="number" min={0} step="0.01" value={v.basePrice ?? ''} onChange={(e) => setV((x) => ({ ...x, basePrice: Number(e.target.value) }))} /></label>
      </div>
      <label>{tx('Notes')}<textarea value={v.notes ?? ''} onChange={(e) => setV((x) => ({ ...x, notes: e.target.value }))} maxLength={1000} /></label>
      <label className="check"><input type="checkbox" checked={v.isActive ?? true} onChange={(e) => setV((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save version')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function LoadForm({ versionId, kind, onClose, onDone }: { versionId: string; kind: 'groups' | 'rules'; onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [result, setResult] = useState<Imported | null>(null);
  const [error, setError] = useState<string | null>(null);
  const pick = async (f: File | undefined) => { if (f) setText(await f.text()); };
  const save = async () => { setError(null); try { setResult(await api<Imported>(`/api/drg/versions/${versionId}/${kind}`, { body: { text } })); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={kind === 'groups' ? tx('Load DRG table') : tx('Load grouping rules')} onClose={onClose}>
      <p className="small muted">{kind === 'groups'
        ? tx('CSV: code, title, MDC, weight, same-day weight, average stay, low trim, high trim, weight per day over. Replaces the table.')
        : tx('CSV: order, DRG, principal diagnosis starts, procedure starts, complication codes, minimum complications, age from, age to. Lists use ; between codes. Replaces the rules.')}</p>
      <label>{tx('File')}<input type="file" accept=".csv,.txt" onChange={(e) => pick(e.target.files?.[0])} /></label>
      <label>{tx('Or paste it')}<textarea value={text} onChange={(e) => setText(e.target.value)} rows={6} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {result && <div className="stack"><p className="ok">{result.added} {tx('loaded')} ({tx('replacing')} {result.updated})</p>{result.problems.length > 0 && <ul className="small">{result.problems.map((p) => <li key={p}>{p}</li>)}</ul>}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Load')}</button><button className="btn btn-light" onClick={onClose}>{tx('Done')}</button></div>
    </Modal>
  );
}
