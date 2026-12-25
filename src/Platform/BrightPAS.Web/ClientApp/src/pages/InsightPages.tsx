import { useEffect, useState } from 'react';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import { day, Form, post, Table, useFrame, useLoad, warn } from '../components/SpecKit';
import { tx } from '../i18n';

// Reporting platform (0.76.0, ADR 0093): report builder, data warehouse and BI, data governance, government returns.

const put = (url: string, body: unknown) => api(url, { method: 'PUT', body });
const OPS: [string, string][] = [['eq', 'is'], ['ne', 'is not'], ['contains', 'contains'], ['gt', 'more than / after'], ['lt', 'less than / before'], ['empty', 'is blank'], ['notempty', 'is not blank']];
type Col = { key: string; label: string; type: string; identifiable: boolean };
type Ds = { id: string; name: string; description: string; dateColumn: string; columns: Col[] };
type Filter = { column: string; op: string; value: string };
const cell = (v: unknown, type?: string) => (v === null || v === undefined || v === '' ? '–' : type === 'money' && typeof v === 'number' ? `$${v.toFixed(2)}` : type === 'date' && typeof v === 'string' ? day(v) : String(v));

export function ReportBuilder() {
  const { can } = useSession();
  const f = useFrame('build', [['build', 'Build a report'], ['saved', 'Saved reports']]);
  const meta = useLoad<{ datasets: Ds[]; identifiable: boolean; maxRows: number }>('/api/reports/datasets', 0);
  const [tick, setTick] = useState(0);
  const saved = useLoad<any[]>(f.current === 'saved' ? '/api/reports/saved' : null, f.tick + tick);
  const [dataset, setDataset] = useState('');
  const [days, setDays] = useState('30');
  const [grouped, setGrouped] = useState(false);
  const [columns, setColumns] = useState<string[]>([]);
  const [filters, setFilters] = useState<Filter[]>([]);
  const [groupBy, setGroupBy] = useState('');
  const [period, setPeriod] = useState('');
  const [measure, setMeasure] = useState('count');
  const [measureColumn, setMeasureColumn] = useState('');
  const [reportId, setReportId] = useState<string | null>(null);
  const [result, setResult] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const ds = meta.data?.datasets.find((d) => d.id === dataset);
  const cols = (ds?.columns ?? []).filter((c) => meta.data?.identifiable || !c.identifiable);
  useEffect(() => { if (!dataset && meta.data?.datasets.length) setDataset(meta.data.datasets[0].id); }, [meta.data, dataset]);
  const definition = () => ({
    dataset, days: Number(days) || 30, filters: filters.filter((x) => x.column).map((x) => ({ column: x.column, op: x.op, value: x.value || null })),
    columns: grouped ? null : columns.length ? columns : null, groupBy: grouped && groupBy ? (period ? `${groupBy}:${period}` : groupBy) : null,
    measure: grouped ? measure : null, measureColumn: grouped && measure !== 'count' ? measureColumn || null : null, sortBy: grouped ? 'count' : null, descending: grouped,
  });
  const run = async () => { setError(null); try { setResult(await post('/api/reports/run', { definition: definition(), reportId })); } catch (e) { setResult(null); setError(errText(e)); } };
  const open = (r: any) => {
    const d = r.definition; setReportId(r.id); setDataset(d.dataset); setDays(String(d.days ?? 30)); setColumns(d.columns ?? []);
    setFilters((d.filters ?? []).map((x: any) => ({ column: x.column, op: x.op, value: x.value ?? '' })));
    const [g, p] = (d.groupBy ?? '').split(':'); setGrouped(!!d.groupBy); setGroupBy(g ?? ''); setPeriod(p ?? ''); setMeasure(d.measure ?? 'count'); setMeasureColumn(d.measureColumn ?? '');
    setResult(null); f.setParams({ tab: 'build' });
  };
  const saveForm: Form = { title: tx('Save this report'), button: 'Save', fields: [{ k: 'name', label: 'Report name' }, { k: 'shared', label: 'Everyone who uses reports can see it', type: 'check', initial: 'false' }],
    send: (v) => post('/api/reports/saved', { id: null, name: v.name, shared: v.shared === 'true', definition: definition() }) };
  const toggle = (k: string) => setColumns(columns.includes(k) ? columns.filter((c) => c !== k) : [...columns, k]);
  const setFilter = (i: number, p: Partial<Filter>) => setFilters(filters.map((x, j) => (j === i ? { ...x, ...p } : x)));
  const numberCols = cols.filter((c) => c.type === 'number' || c.type === 'money');
  const groupCol = cols.find((c) => c.key === groupBy);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Report builder')}</h1><p className="muted">{tx('Pick a dataset, the columns and filters you want, or group it for counts and totals. Patient names and numbers show only for people allowed to see them.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {f.current === 'build' && meta.data && <div className="stack">
        <section className="card stack">
          <div className="row">
            <label>{tx('Dataset')}<select value={dataset} onChange={(e) => { setDataset(e.target.value); setColumns([]); setFilters([]); setGroupBy(''); setResult(null); setReportId(null); }}>
              {meta.data.datasets.map((d) => <option key={d.id} value={d.id}>{tx(d.name)}</option>)}</select></label>
            <label>{tx('Days back')}<input type="number" min={1} max={3660} value={days} onChange={(e) => setDays(e.target.value)} /></label>
            <label className="check"><input type="checkbox" checked={grouped} onChange={(e) => setGrouped(e.target.checked)} /> {tx('Group and count')}</label>
          </div>
          {ds && <p className="small muted">{tx(ds.description)}</p>}
          {!grouped && <fieldset><legend>{tx('Columns (none ticked = all)')}</legend><div className="row">
            {cols.map((c) => <label key={c.key} className="check"><input type="checkbox" checked={columns.includes(c.key)} onChange={() => toggle(c.key)} /> {tx(c.label)}</label>)}</div></fieldset>}
          {grouped && <div className="row">
            <label>{tx('Group by')}<select value={groupBy} onChange={(e) => { setGroupBy(e.target.value); setPeriod(''); }}><option value="">{tx('Choose…')}</option>
              {cols.map((c) => <option key={c.key} value={c.key}>{tx(c.label)}</option>)}</select></label>
            {groupCol?.type === 'date' && <label>{tx('By')}<select value={period} onChange={(e) => setPeriod(e.target.value)}><option value="">{tx('Day')}</option><option value="month">{tx('Month')}</option><option value="year">{tx('Year')}</option></select></label>}
            <label>{tx('Total')}<select value={measure} onChange={(e) => setMeasure(e.target.value)}><option value="count">{tx('Count only')}</option><option value="sum">{tx('Add up')}</option><option value="avg">{tx('Average')}</option></select></label>
            {measure !== 'count' && <label>{tx('Of')}<select value={measureColumn} onChange={(e) => setMeasureColumn(e.target.value)}><option value="">{tx('Choose…')}</option>
              {numberCols.map((c) => <option key={c.key} value={c.key}>{tx(c.label)}</option>)}</select></label>}
          </div>}
          <fieldset><legend>{tx('Filters')}</legend><div className="stack">
            {filters.map((x, i) => <div className="row" key={i}>
              <select aria-label={tx('Filter column')} value={x.column} onChange={(e) => setFilter(i, { column: e.target.value })}><option value="">{tx('Choose…')}</option>{cols.map((c) => <option key={c.key} value={c.key}>{tx(c.label)}</option>)}</select>
              <select aria-label={tx('Filter test')} value={x.op} onChange={(e) => setFilter(i, { op: e.target.value })}>{OPS.map(([k, l]) => <option key={k} value={k}>{tx(l)}</option>)}</select>
              {x.op !== 'empty' && x.op !== 'notempty' && <input aria-label={tx('Filter value')} value={x.value} onChange={(e) => setFilter(i, { value: e.target.value })} placeholder={tx('Value (dates as dd/mm/yyyy)')} />}
              <button className="btn btn-light btn-small" onClick={() => setFilters(filters.filter((_, j) => j !== i))}>{tx('Remove')}</button></div>)}
            <div className="row"><button className="btn btn-light btn-small" onClick={() => setFilters([...filters, { column: '', op: 'eq', value: '' }])}>{tx('Add a filter')}</button></div>
          </div></fieldset>
          <div className="row">
            <button className="btn" onClick={run}>{tx('Run report')}</button>
            <button className="btn btn-light" onClick={() => f.setForm(saveForm)}>{tx('Save report')}</button>
            <ExportButton label={tx('Export CSV')} path="/api/reports/export" body={{ definition: definition(), reportId, format: 'csv' }} />
            <ExportButton label={tx('Export Excel')} path="/api/reports/export" body={{ definition: definition(), reportId, format: 'xlsx' }} />
          </div>
        </section>
        {result && <section className="stack">
          <p className="small muted">{tx('{0} matching row(s).', String(result.matchedRows))}{result.cut ? ' ' + tx('Only the first rows are shown; export for all of them.') : ''}</p>
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Report result')}>
            <Table label="Report result" heads={result.columns.map((c: any) => c.label)}>
              {result.rows.map((r: unknown[], i: number) => <tr key={i}>{r.map((v, j) => <td key={j}>{cell(v, result.columns[j].type)}</td>)}</tr>)}
            </Table></div>
        </section>}
      </div>}
      {f.current === 'saved' && saved.data && (saved.data.length === 0 ? <p>{tx('No saved reports yet.')}</p> : <Table label="Saved reports" heads={['Report', 'Dataset', 'Made by', 'Shared', 'Changed', '']}>
        {saved.data.map((r) => <tr key={r.id}><td>{r.name}</td><td>{tx(meta.data?.datasets.find((d) => d.id === r.dataset)?.name ?? r.dataset)}</td><td>{r.owner}</td><td>{r.shared ? tx('Yes') : tx('No')}</td><td>{nzDateTime(r.updatedAt)}</td>
          <td><div className="row"><button className="btn btn-small" onClick={() => open(r)}>{tx('Open')}</button>
            {(r.mine || can(Perm.RptManage)) && <button className="btn btn-light btn-small" onClick={async () => { try { await api(`/api/reports/saved/${r.id}`, { method: 'DELETE' }); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } }}>{tx('Delete')}</button>}</div></td></tr>)}
      </Table>)}
      {f.modal}
    </div>
  );
}

export function Warehouse() {
  const { can } = useSession();
  const f = useFrame('overview', [['overview', 'Overview'], ['facts', 'Daily figures'], ['bi', 'Power BI and Tableau']]);
  const w = useLoad<any>('/api/warehouse', f.tick);
  const [dataset, setDataset] = useState('');
  const [dimension, setDimension] = useState('');
  const today = new Date().toISOString().slice(0, 10);
  const monthAgo = new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10);
  const facts = useLoad<any[]>(f.current === 'facts' && dataset ? `/api/warehouse/facts?dataset=${dataset}&dimension=${encodeURIComponent(dimension)}&from=${monthAgo}&to=${today}` : null, f.tick);
  useEffect(() => { if (!dataset && w.data?.datasets.length) setDataset(w.data.datasets[0].id); }, [w.data, dataset]);
  const manage = can(Perm.DwManage);
  const loadForm: Form = { title: tx('Load the warehouse'), button: 'Load', fields: [{ k: 'from', label: 'From', type: 'date', initial: monthAgo }, { k: 'to', label: 'To', type: 'date', initial: today }],
    send: (v) => post('/api/warehouse/load', { from: v.from, to: v.to }) };
  const settingsForm = (s: any): Form => ({ title: tx('Nightly load'), button: 'Save', fields: [{ k: 'on', label: 'Load every night', type: 'check', initial: String(s.nightlyLoad) },
    { k: 'days', label: 'Days reloaded each night', type: 'number', initial: String(s.daysBack) }, { k: 'hour', label: 'From this hour (0–23)', type: 'number', initial: String(s.loadHour) }],
    send: (v) => put('/api/warehouse/settings', { nightlyLoad: v.on === 'true', daysBack: Number(v.days), loadHour: Number(v.hour) }) });
  const dims: string[] = w.data?.datasets.find((d: any) => d.id === dataset)?.dimensions ?? [];
  const d = w.data;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Data warehouse')}</h1><p className="muted">{tx('Daily counts and totals from every licensed module, kept in one table for Power BI, Tableau and Excel. Loading again replaces the same days, so it is always safe.')}</p></div>
      {f.head}{f.note}
      {f.current === 'overview' && d && <div className="stack">
        <p>{d.settings.nightlyLoad ? tx('Nightly load is on: every night from {0}:00, the last {1} days.', String(d.settings.loadHour), String(d.settings.daysBack)) : tx('Nightly load is off: load by hand.')}</p>
        {manage && <div className="row"><button className="btn" onClick={() => f.setForm(loadForm)}>{tx('Load now')}</button><button className="btn btn-light" onClick={() => f.setForm(settingsForm(d.settings))}>{tx('Nightly load settings')}</button></div>}
        <Table label="Warehouse contents" heads={['Dataset', 'Figures', 'First day', 'Last day']}>
          {d.summary.map((s: any) => <tr key={s.dataset}><td>{tx(d.datasets.find((x: any) => x.id === s.dataset)?.name ?? s.dataset)}</td><td>{s.facts}</td><td>{day(s.first)}</td><td>{day(s.last)}</td></tr>)}
        </Table>
        <h2>{tx('Recent loads')}</h2>
        {d.loads.length === 0 ? <p>{tx('Nothing loaded yet.')}</p> : <Table label="Recent loads" heads={['When', 'Days', 'Figures', 'By', 'Problems']}>
          {d.loads.map((l: any) => <tr key={l.id}><td>{nzDateTime(l.startedAt)}</td><td>{day(l.fromDay)} – {day(l.toDay)}</td><td>{l.facts}</td><td>{l.by}</td><td className="pre-line">{l.problems ?? '–'}</td></tr>)}
        </Table>}
      </div>}
      {f.current === 'facts' && d && <div className="stack">
        <div className="row">
          <label>{tx('Dataset')}<select value={dataset} onChange={(e) => { setDataset(e.target.value); setDimension(''); }}>{d.datasets.map((x: any) => <option key={x.id} value={x.id}>{tx(x.name)}</option>)}</select></label>
          <label>{tx('Split by')}<select value={dimension} onChange={(e) => setDimension(e.target.value)}><option value="">{tx('Nothing (totals)')}</option>{dims.map((x) => <option key={x} value={x}>{x}</option>)}</select></label>
        </div>
        <p className="small muted">{tx('The last 30 days.')}</p>
        {facts.data && (facts.data.length === 0 ? <p>{tx('No figures loaded for these days.')}</p> : <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Daily figures')}>
          <Table label="Daily figures" heads={['Day', 'Group', 'Count', 'Amount']}>
            {facts.data.map((x, i) => <tr key={i}><td>{day(x.day)}</td><td>{x.member}</td><td>{x.count}</td><td>{x.amount === null ? '–' : `$${Number(x.amount).toFixed(2)}`}</td></tr>)}
          </Table></div>)}
      </div>}
      {f.current === 'bi' && d && <section className="card stack">
        <p>{tx('Download a connection file, open it in Power BI Desktop or Tableau, and sign in with a read-only database login. The files hold no password.')}</p>
        <p className="small">{tx('Server:')} {d.server}<br />{tx('Database:')} {d.database}<br />{tx('Table:')} dw.Facts ({tx('day, dataset, dimension, member, count, amount')})</p>
        <div className="row"><a className="btn" href="/api/warehouse/connection/powerbi" download>{tx('Power BI file (.pbids)')}</a><a className="btn btn-light" href="/api/warehouse/connection/tableau" download>{tx('Tableau file (.tds)')}</a></div>
      </section>}
      {f.modal}
    </div>
  );
}

const CLASSES: [string, string][] = [['Public', 'Public'], ['Internal', 'Internal'], ['Confidential', 'Confidential'], ['Restricted', 'Restricted']];
const classPill = (c: string) => <span className={`pill ${c === 'Restricted' ? 'red' : c === 'Confidential' ? 'amber' : 'green'}`}>{tx(c)}</span>;

export function Governance() {
  const { can } = useSession();
  const f = useFrame('catalogue', [['catalogue', 'Data catalogue'], ['requests', 'Access requests']]);
  const cat = useLoad<any[]>('/api/governance/catalogue', f.tick);
  const [tick, setTick] = useState(0);
  const reqs = useLoad<any[]>(f.current === 'requests' ? '/api/governance/requests' : null, f.tick + tick);
  const manage = can(Perm.GovManage);
  const ask = can(Perm.GovRequest) || manage;
  const editForm = (c: any): Form => ({ title: tx('Catalogue entry: {0}', tx(c.name)), button: 'Save', fields: [
    { k: 'classification', label: 'Classification', type: 'select', options: CLASSES, initial: c.classification }, { k: 'owner', label: 'Data owner', initial: c.owner ?? '' },
    { k: 'steward', label: 'Data steward (optional)', initial: c.steward ?? '' }, { k: 'years', label: 'Keep for (years, 0 = not set)', type: 'number', initial: String(c.retentionYears ?? 0) },
    { k: 'basis', label: 'Lawful basis or rule', initial: c.lawfulBasis ?? '' }, { k: 'notes', label: 'Notes', type: 'textarea', initial: c.notes ?? '' }],
    send: (v) => put('/api/governance/catalogue', { dataset: c.dataset, classification: v.classification, owner: v.owner, steward: v.steward || null, retentionYears: Number(v.years) || 0, lawfulBasis: v.basis || null, notes: v.notes || null }) });
  const askForm = (c: any): Form => ({ title: tx('Ask for access: {0}', tx(c.name)), button: 'Send request', fields: [{ k: 'purpose', label: 'What you need it for', type: 'textarea' }],
    send: (v) => post('/api/governance/requests', { dataset: c.dataset, purpose: v.purpose }) });
  const decideForm = (r: any, approve: boolean): Form => ({ title: tx(approve ? 'Approve access' : 'Decline access'), button: approve ? 'Approve' : 'Decline',
    fields: approve ? [{ k: 'until', label: 'Access ends (optional)', type: 'date' }, { k: 'note', label: 'Note (optional)', type: 'textarea' }] : [{ k: 'note', label: 'Why it is declined', type: 'textarea' }],
    send: (v) => post(`/api/governance/requests/${r.id}/decide`, { approve, expiresOn: v.until || null, note: v.note || null }) });
  const name = (id: string) => tx(cat.data?.find((c) => c.dataset === id)?.name ?? id);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Data governance')}</h1><p className="muted">{tx('What each dataset holds, who owns it, how sensitive it is and how long it is kept. Restricted datasets need an approved request, decided by someone else, before reports can use them.')}</p></div>
      {f.head}{f.note}
      {f.current === 'catalogue' && cat.data && <Table label="Data catalogue" heads={['Dataset', 'Classification', 'Owner', 'Kept for', 'Lawful basis', '']}>
        {cat.data.map((c) => <tr key={c.dataset}><td>{tx(c.name)}<div className="small muted">{tx(c.description)}{c.hasPatientDetail ? ' ' + tx('Holds patient details.') : ''}</div></td>
          <td>{classPill(c.classification)}{!c.recorded && <div className="small muted">{tx('Default')}</div>}</td><td>{c.owner ?? warn(tx('Not set'))}{c.steward && <div className="small">{c.steward}</div>}</td>
          <td>{c.retentionYears ? tx('{0} years', String(c.retentionYears)) : '–'}</td><td>{c.lawfulBasis ?? '–'}</td>
          <td><div className="row">{manage && <button className="btn btn-light btn-small" onClick={() => f.setForm(editForm(c))}>{tx('Edit')}</button>}
            {ask && c.classification === 'Restricted' && <button className="btn btn-light btn-small" onClick={() => f.setForm(askForm(c))}>{tx('Ask for access')}</button>}</div></td></tr>)}
      </Table>}
      {f.current === 'requests' && reqs.data && (reqs.data.length === 0 ? <p>{tx('No access requests.')}</p> : <Table label="Access requests" heads={['Asked', 'Dataset', 'By', 'Purpose', 'Status', '']}>
        {reqs.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.requestedAt)}</td><td>{name(r.dataset)}</td><td>{r.requestedBy}</td><td>{r.purpose}</td>
          <td>{tx(r.status)}{r.decidedBy && <div className="small">{r.decidedBy}{r.expiresOn ? ` – ${tx('until')} ${day(r.expiresOn)}` : ''}</div>}{r.note && <div className="small">{r.note}</div>}</td>
          <td><div className="row">{manage && r.status === 'Pending' && <><button className="btn btn-small" onClick={() => f.setForm(decideForm(r, true))}>{tx('Approve')}</button>
            <button className="btn btn-light btn-small" onClick={() => f.setForm(decideForm(r, false))}>{tx('Decline')}</button></>}
            {(r.status === 'Pending' || r.status === 'Approved') && <button className="btn btn-light btn-small" onClick={async () => { await post(`/api/governance/requests/${r.id}/withdraw`, {}); setTick((n) => n + 1); }}>{tx('Withdraw')}</button>}</div></td></tr>)}
      </Table>)}
      {f.modal}
    </div>
  );
}

export function Returns() {
  const { can } = useSession();
  const f = useFrame('returns', [['returns', 'Returns'], ['formats', 'Layouts']]);
  const formats = useLoad<any[]>('/api/returns/formats', 0);
  const [tick, setTick] = useState(0);
  const list = useLoad<any[]>(f.current === 'returns' ? '/api/returns' : null, f.tick + tick);
  const prepare = can(Perm.RetPrepare);
  const today = new Date().toISOString().slice(0, 10);
  const monthAgo = new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10);
  const buildForm: Form = { title: tx('Build a return'), button: 'Build', fields: [
    { k: 'format', label: 'Layout', type: 'select', options: (formats.data ?? []).map((x) => [x.id, `${x.country}: ${x.name}`] as [string, string]), initial: formats.data?.[0]?.id },
    { k: 'from', label: 'Discharged from', type: 'date', initial: monthAgo }, { k: 'to', label: 'Discharged to', type: 'date', initial: today }],
    send: (v) => post('/api/returns', { format: v.format, from: v.from, to: v.to }) };
  const sentForm = (r: any): Form => ({ title: tx('Record as sent'), button: 'Save', fields: [{ k: 'ref', label: 'Reference or receipt number' }], send: (v) => post(`/api/returns/${r.id}/submitted`, { reference: v.ref }) });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Government returns')}</h1><p className="muted">{tx('Admitted patient returns for Australia, the United Kingdom and the United States, built from discharges. Each field is checked; send the file through your health department or data program portal, then record it here. Test patients are left out.')}</p></div>
      {f.head}{f.note}
      <div className="notice" role="note">{tx('These are demonstration layouts based on the public specifications. Check them against the current official specification before sending.')}</div>
      {f.current === 'returns' && <div className="stack">
        {prepare && <div className="row"><button className="btn" onClick={() => f.setForm(buildForm)}>{tx('Build a return')}</button></div>}
        {list.data && (list.data.length === 0 ? <p>{tx('No returns built yet.')}</p> : <Table label="Government returns" heads={['Built', 'Layout', 'Period', 'Records', 'Status', 'Problems', '']}>
          {list.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.createdAt)} {r.createdBy}</td><td>{r.format}</td><td>{day(r.from)} – {day(r.to)}</td><td>{r.records}</td>
            <td>{tx(r.status)}{r.reference && <div className="small">{r.reference} ({r.submittedBy})</div>}</td><td className="pre-line small">{r.problemCount ? r.problems : '–'}</td>
            <td>{prepare && r.status !== 'Withdrawn' && <div className="row"><ExportButton label={tx('Download')} path={`/api/returns/${r.id}/download`} body={{}} className="btn btn-light btn-small" />
              {r.status === 'Ready' && can(Perm.RetSubmit) && <button className="btn btn-small" onClick={() => f.setForm(sentForm(r))}>{tx('Record as sent')}</button>}
              {r.status !== 'Submitted' && <button className="btn btn-light btn-small" onClick={async () => { await post(`/api/returns/${r.id}/withdraw`, {}); setTick((n) => n + 1); }}>{tx('Withdraw')}</button>}</div>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'formats' && formats.data && <div className="stack">
        {formats.data.map((x) => <section key={x.id} className="card stack"><h2>{x.country}: {tx(x.name)} ({x.id})</h2>
          <Table label={`${x.id} fields`} heads={['Field', 'Required', 'What goes in it']}>
            {x.fields.map((fl: any) => <tr key={fl.name}><td>{fl.name}</td><td>{fl.required ? tx('Yes') : tx('No')}</td><td>{fl.help}</td></tr>)}
          </Table></section>)}
      </div>}
      {f.modal}
    </div>
  );
}
