import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, errText, money, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import { orgZone, tx, uiLocale } from '../i18n';

type Measure = { key: string; name: string; group: string; unit: string; higherIsBetter: boolean; help: string };
type Meta = { measures: Measure[]; settings: { snapshotHour: number; keepDays: number; lastRunAt: string | null }; maxDays: number; canManage: boolean };
type Point = { day: string; value: number };
type Tile = Measure & { latest: number | null; latestDay: string | null; average: number | null; total: number | null; previousAverage: number | null; goal: number | null; warn: number | null; rag: string | null; points: Point[] };
type Board = { from: string; to: string; daysWithFigures: number; tiles: Tile[] };
type Dashboard = { id: string; name: string; measures: string[]; owner: string; isShared: boolean; canEdit: boolean };
type Target = { measureKey: string; name: string; unit: string; higherIsBetter: boolean; goal: number; warn: number | null };

const addDays = (iso: string, n: number) => { const d = new Date(`${iso}T12:00:00Z`); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0, 10); };
const day = (d: string | null) => (d ? d.split('-').reverse().join('/') : '–');
const when = (iso: string) => new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: orgZone() });
const num = (n: number, digits = 1) => n.toLocaleString(uiLocale(), { maximumFractionDigits: digits });
function show(v: number | null | undefined, unit: string) {
  if (v === null || v === undefined) return '–';
  switch (unit) {
    case 'percent': return `${num(v)}%`;
    case 'minutes': return `${num(v, 0)} ${tx('min')}`;
    case 'hours': return `${num(v)} ${tx('h')}`;
    case 'money': return money(v);
    default: return num(v, 2);
  }
}
const ragLabel: Record<string, string> = { green: 'On target', amber: 'Near target', red: 'Off target' };
const ragClass: Record<string, string> = { green: 'good', amber: 'warn', red: 'bad' };

/** Hospital analytics (0.63.0, ADR 0080): daily figures across modules with trends, targets and saved dashboards. */
export default function Analytics() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['board', 'Figures'], ['dashboards', 'Dashboards']];
  if (can(Perm.AnalyticsManage)) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? 'board';
  const current = tabs.some(([k]) => k === tab) ? tab : 'board';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/analytics/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Analytics')}</h1><p className="muted">{tx('Daily figures from across the hospital, with trends and targets. Figures are worked out each night.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'board' && <BoardView meta={meta} initial={params.get('dashboard')} />}
      {meta && current === 'dashboards' && <Dashboards meta={meta} />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

function Spark({ points }: { points: Point[] }) {
  if (points.length < 2) return null;
  const vals = points.slice(-31).map((p) => p.value);
  const max = Math.max(...vals), min = Math.min(0, ...vals);
  const h = (v: number) => (max === min ? 5 : Math.round(((v - min) / (max - min)) * 10));
  return <div className="spark" aria-hidden="true">{vals.map((v, i) => <span key={i} className={`h${h(v)}`} />)}</div>;
}

function BoardView({ meta, initial }: { meta: Meta; initial: string | null }) {
  const yesterday = addDays(todayIso(), -1);
  const [to, setTo] = useState(yesterday);
  const [from, setFrom] = useState(addDays(yesterday, -29));
  const [dashboards, setDashboards] = useState<Dashboard[] | null>(null);
  const [chosen, setChosen] = useState(initial ?? '');
  const [board, setBoard] = useState<Board | null>(null);
  const [open, setOpen] = useState<Tile | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Dashboard[]>('/api/analytics/dashboards').then((d) => { setDashboards(d); if (!initial && d.length > 0) setChosen((c) => c || d[0].id); }).catch((e) => setError(errText(e))); }, [initial]);
  const keys = useMemo(() => dashboards?.find((d) => d.id === chosen)?.measures.join(',') ?? '', [dashboards, chosen]);
  useEffect(() => {
    if (dashboards === null) return; // wait for the dashboard list so the board is loaded once, for the right measures
    setError(null);
    api<Board>(`/api/analytics/board?from=${from}&to=${to}&keys=${encodeURIComponent(keys)}`).then(setBoard).catch((e) => setError(errText(e)));
  }, [from, to, keys, dashboards]);
  const quick = (n: number) => { setTo(yesterday); setFrom(addDays(yesterday, -(n - 1))); };
  const groups = board ? [...new Set(board.tiles.map((t) => t.group))] : [];
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row">
          <label>{tx('Dashboard')}<select aria-label={tx('Dashboard')} value={chosen} onChange={(e) => setChosen(e.target.value)}>
            <option value="">{tx('Every measure')}</option>
            {(dashboards ?? []).map((d) => <option key={d.id} value={d.id}>{d.name}{d.isShared ? '' : ` (${tx('mine')})`}</option>)}
          </select></label>
          <label>{tx('From')}<input type="date" value={from} max={to} onChange={(e) => setFrom(e.target.value)} /></label>
          <label>{tx('To')}<input type="date" value={to} min={from} onChange={(e) => setTo(e.target.value)} /></label>
          <button className="btn btn-light" onClick={() => quick(7)}>{tx('Last 7 days')}</button>
          <button className="btn btn-light" onClick={() => quick(30)}>{tx('Last 30 days')}</button>
          <button className="btn btn-light" onClick={() => quick(90)}>{tx('Last 90 days')}</button>
          <ExportButton label={tx('Export figures')} path="/api/analytics/export" body={{ keys, from, to }} />
        </div>
        {board && <p className="small muted">{board.daysWithFigures} {tx('day(s) with figures in this period.')} {meta.settings.lastRunAt ? `${tx('Last worked out')} ${when(meta.settings.lastRunAt)}.` : tx('No figures worked out yet.')}</p>}
        {error && <div className="error" role="alert">{error}</div>}
      </section>
      {board && board.tiles.length === 0 && <p className="muted">{tx('No measures – the modules that supply figures are not licensed here.')}</p>}
      {board && groups.map((g) => (
        <section key={g} className="stack">
          <h2>{tx(g)}</h2>
          <div className="tiles">
            {board.tiles.filter((t) => t.group === g).map((t) => (
              <div key={t.key} className={`tile ${t.rag ? ragClass[t.rag] : ''}`}>
                <button className="tile-open" onClick={() => setOpen(t)} aria-label={`${tx(t.name)}: ${tx('daily figures')}`}>
                  <span>{tx(t.name)}</span>
                  <span className="big">{show(t.unit === 'count' || t.unit === 'money' ? t.total : t.average, t.unit)}</span>
                  <span className="small">{t.unit === 'count' || t.unit === 'money' ? `${tx('Daily average')} ${show(t.average, t.unit)}` : tx('Daily average')}
                    {t.previousAverage !== null && ` · ${tx('before')} ${show(t.previousAverage, t.unit)}`}</span>
                  {t.rag && <span className={`badge ${t.rag === 'green' ? 'ok' : 'warn'}`}>{tx(ragLabel[t.rag])} ({tx('goal')} {show(t.goal, t.unit)})</span>}
                </button>
                <Spark points={t.points} />
              </div>
            ))}
          </div>
        </section>
      ))}
      {open && <Modal title={tx(open.name)} onClose={() => setOpen(null)}>
        <p className="small muted">{tx(open.help)} {open.higherIsBetter ? tx('Higher is better.') : tx('Lower is better.')}</p>
        {open.points.length === 0 ? <p className="muted">{tx('No figures for this period.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Daily figures')}>
            <table className="results">
              <thead><tr><th>{tx('Day')}</th><th>{tx('Value')}</th></tr></thead>
              <tbody>{[...open.points].reverse().map((p) => <tr key={p.day}><td>{day(p.day)}</td><td>{show(p.value, open.unit)}</td></tr>)}</tbody>
            </table>
          </div>)}
      </Modal>}
    </div>
  );
}

function Dashboards({ meta }: { meta: Meta }) {
  const [rows, setRows] = useState<Dashboard[] | null>(null);
  const [editing, setEditing] = useState<Partial<Dashboard> | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Dashboard[]>('/api/analytics/dashboards').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const remove = async (d: Dashboard) => { setError(null); try { await api(`/api/analytics/dashboards/${d.id}/remove`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  const name = (k: string) => meta.measures.find((m) => m.key === k)?.name ?? k;
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Dashboards')}</h2><button className="btn" onClick={() => setEditing({ measures: [], isShared: false })}>{tx('New dashboard')}</button></div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No dashboards yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Dashboards')}>
          <table className="results">
            <thead><tr><th>{tx('Name')}</th><th>{tx('Measures')}</th><th>{tx('Shared')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((d) => <tr key={d.id}>
              <td><Link to={`/analytics?tab=board&dashboard=${d.id}`}>{d.name}</Link></td>
              <td className="small">{d.measures.map((k) => tx(name(k))).join(', ')}</td>
              <td>{d.isShared ? tx('Everyone') : `${tx('Only')} ${d.owner}`}</td>
              <td className="actions">{d.canEdit && <><button className="btn btn-link" onClick={() => setEditing(d)}>{tx('Edit dashboard')}</button><button className="btn btn-link" onClick={() => remove(d)}>{tx('Remove dashboard')}</button></>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {editing && <DashboardForm d={editing} meta={meta} onClose={() => setEditing(null)} onDone={() => { setEditing(null); load(); }} />}
    </section>
  );
}

function DashboardForm({ d: start, meta, onClose, onDone }: { d: Partial<Dashboard>; meta: Meta; onClose: () => void; onDone: () => void }) {
  const [d, setD] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const chosen = d.measures ?? [];
  const toggle = (k: string) => setD((x) => ({ ...x, measures: chosen.includes(k) ? chosen.filter((y) => y !== k) : [...chosen, k] }));
  const save = async () => {
    setError(null);
    try { await api('/api/analytics/dashboards', { body: { id: d.id ?? null, name: d.name ?? '', measures: chosen, isShared: d.isShared ?? false } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  const groups = [...new Set(meta.measures.map((m) => m.group))];
  return (
    <Modal title={d.id ? tx('Edit dashboard') : tx('New dashboard')} onClose={onClose}>
      <label>{tx('Name')}<input value={d.name ?? ''} onChange={(e) => setD((x) => ({ ...x, name: e.target.value }))} maxLength={100} /></label>
      {groups.map((g) => <fieldset key={g}><legend>{tx(g)}</legend>
        {meta.measures.filter((m) => m.group === g).map((m) => <label key={m.key} className="check"><input type="checkbox" checked={chosen.includes(m.key)} onChange={() => toggle(m.key)} /> {tx(m.name)}</label>)}
      </fieldset>)}
      {meta.canManage && <label className="check"><input type="checkbox" checked={d.isShared ?? false} onChange={(e) => setD((x) => ({ ...x, isShared: e.target.checked }))} /> {tx('Share with everyone who sees analytics')}</label>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save dashboard')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [targets, setTargets] = useState<Target[]>([]);
  const [editing, setEditing] = useState<{ measureKey: string; goal: string; warn: string } | null>(null);
  const [settings, setSettings] = useState(meta.settings);
  const yesterday = addDays(todayIso(), -1);
  const [from, setFrom] = useState(addDays(yesterday, -6));
  const [to, setTo] = useState(yesterday);
  const [note, setNote] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Target[]>('/api/analytics/targets').then(setTargets).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const refresh = async () => {
    setError(null); setNote(null);
    try {
      const r = await api<{ days: number; values: number; problems: string[] }>('/api/analytics/refresh', { body: { from, to } });
      setNote(`${r.values} ${tx('figures worked out for')} ${r.days} ${tx('day(s).')}${r.problems.length ? ` ${r.problems.join(' ')}` : ''}`); onSaved();
    } catch (e) { setError(errText(e)); }
  };
  const saveSettings = async () => { setError(null); setNote(null); try { await api('/api/analytics/settings', { method: 'PUT', body: settings }); setNote(tx('Saved.')); onSaved(); } catch (e) { setError(errText(e)); } };
  const unit = (k: string) => meta.measures.find((m) => m.key === k)?.unit ?? 'count';
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      {note && <p className="ok">{note}</p>}
      <section className="card stack">
        <div className="row-between"><h2>{tx('Targets')}</h2><button className="btn" onClick={() => setEditing({ measureKey: meta.measures[0]?.key ?? '', goal: '', warn: '' })}>{tx('Set a target')}</button></div>
        {targets.length === 0 ? <p className="muted">{tx('No targets yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Targets')}>
            <table className="results">
              <thead><tr><th>{tx('Measure')}</th><th>{tx('Goal')}</th><th>{tx('Warning level')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{targets.map((t) => <tr key={t.measureKey}><td>{tx(t.name)} <span className="small muted">({t.higherIsBetter ? tx('higher is better') : tx('lower is better')})</span></td>
                <td>{show(t.goal, t.unit)}</td><td>{show(t.warn, t.unit)}</td>
                <td className="actions"><button className="btn btn-link" onClick={() => setEditing({ measureKey: t.measureKey, goal: String(t.goal), warn: t.warn === null ? '' : String(t.warn) })}>{tx('Change target')}</button></td></tr>)}</tbody>
            </table>
          </div>)}
      </section>
      <section className="card stack">
        <h2>{tx('Work out figures again')}</h2>
        <p className="small muted">{tx('Use after correcting past records, or to fill days before analytics was turned on. At most')} {meta.maxDays} {tx('days at a time.')}</p>
        <div className="row">
          <label>{tx('From')}<input type="date" value={from} max={to} onChange={(e) => setFrom(e.target.value)} /></label>
          <label>{tx('To')}<input type="date" value={to} min={from} max={todayIso()} onChange={(e) => setTo(e.target.value)} /></label>
          <button className="btn" onClick={refresh}>{tx('Work out figures')}</button>
        </div>
      </section>
      <section className="card stack">
        <h2>{tx('Nightly figures')}</h2>
        <div className="row">
          <label>{tx('Work out last night’s figures after (hour)')}<input type="number" min={0} max={23} value={settings.snapshotHour} onChange={(e) => setSettings((x) => ({ ...x, snapshotHour: Number(e.target.value) }))} /></label>
          <label>{tx('Keep figures for (days)')}<input type="number" min={31} max={3650} value={settings.keepDays} onChange={(e) => setSettings((x) => ({ ...x, keepDays: Number(e.target.value) }))} /></label>
        </div>
        <div className="row"><button className="btn" onClick={saveSettings}>{tx('Save nightly settings')}</button></div>
      </section>
      {editing && <Modal title={tx('Target')} onClose={() => setEditing(null)}>
        <TargetForm t={editing} meta={meta} unit={unit(editing.measureKey)} onClose={() => setEditing(null)} onDone={() => { setEditing(null); load(); }} />
      </Modal>}
    </div>
  );
}

function TargetForm({ t: start, meta, unit, onClose, onDone }: { t: { measureKey: string; goal: string; warn: string }; meta: Meta; unit: string; onClose: () => void; onDone: () => void }) {
  const [t, setT] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const m = meta.measures.find((x) => x.key === t.measureKey);
  const save = async (clear: boolean) => {
    setError(null);
    try {
      await api('/api/analytics/targets', { method: 'PUT', body: { measureKey: t.measureKey, goal: clear || t.goal === '' ? null : Number(t.goal), warn: clear || t.warn === '' ? null : Number(t.warn) } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      <label>{tx('Measure')}<select aria-label={tx('Measure')} value={t.measureKey} onChange={(e) => setT((x) => ({ ...x, measureKey: e.target.value }))}>
        {meta.measures.map((x) => <option key={x.key} value={x.key}>{tx(x.name)}</option>)}
      </select></label>
      {m && <p className="small muted">{m.higherIsBetter ? tx('Higher is better: the warning level is below the goal.') : tx('Lower is better: the warning level is above the goal.')} {unit === 'percent' ? tx('Percent, 0 to 100.') : ''}</p>}
      <div className="row">
        <label>{tx('Goal')}<input type="number" step="any" value={t.goal} onChange={(e) => setT((x) => ({ ...x, goal: e.target.value }))} /></label>
        <label>{tx('Warning level (optional)')}<input type="number" step="any" value={t.warn} onChange={(e) => setT((x) => ({ ...x, warn: e.target.value }))} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={() => save(false)}>{tx('Save target')}</button><button className="btn btn-light" onClick={() => save(true)}>{tx('Remove target')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </div>
  );
}
