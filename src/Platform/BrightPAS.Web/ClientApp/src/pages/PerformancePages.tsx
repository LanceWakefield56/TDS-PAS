import { useState } from 'react';
import { api, errText, fileToText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import PatientPicker from '../components/PatientPicker';
import { day, Field, Form, post, Table, useFrame, useLoad, usePatient, warn } from '../components/SpecKit';
import { tx } from '../i18n';

// Quality and costing (0.77.0, ADR 0094): data quality, benchmarking, patient-level costing, registry submissions.

const isoToday = () => new Date().toISOString().slice(0, 10);
const isoDaysAgo = (n: number) => new Date(Date.now() - n * 86400000).toISOString().slice(0, 10);
const money = (v: number | null | undefined) => (v === null || v === undefined ? '–' : `$${Number(v).toFixed(2)}`);
const scorePill = (s: number) => <span className={`pill ${s >= 95 ? 'green' : s >= 80 ? 'amber' : 'red'}`}>{s}%</span>;
const rangeFields = (days: number): Field[] => [{ k: 'from', label: 'From', type: 'date', initial: isoDaysAgo(days) }, { k: 'to', label: 'To', type: 'date', initial: isoToday() }];

export function DataQuality() {
  const { can } = useSession();
  const f = useFrame('scores', [['scores', 'Scores'], ['rules', 'Every check'], ['runs', 'Past runs']]);
  const [run, setRun] = useState<string | null>(null);
  const d = useLoad<any>(`/api/dataquality${run ? `?run=${run}` : ''}`, f.tick);
  const runForm: Form = { title: tx('Check data quality'), button: 'Run checks', fields: rangeFields(30), send: (v) => post('/api/dataquality/run', { from: v.from, to: v.to }) };
  const cur = d.data?.runs.find((r: any) => r.id === d.data.current);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Data quality')}</h1><p className="muted">{tx('Every dataset is checked for missing, wrong and contradictory values. Fix the records listed, then run the checks again.')}</p></div>
      {f.head}{f.note}
      {can(Perm.DqManage) && <div className="row"><button className="btn" onClick={() => { setRun(null); f.setForm(runForm); }}>{tx('Run checks')}</button></div>}
      {d.data && !cur && <p>{tx('No checks run yet.')}</p>}
      {cur && <p>{tx('Overall score')} {scorePill(cur.score)} – {tx('{0} checks, {1} failed', String(cur.checked), String(cur.failed))} ({day(cur.fromDay)} – {day(cur.toDay)}, {cur.by}, {nzDateTime(cur.at)})</p>}
      {f.current === 'scores' && d.data && <Table label="Data quality by dataset" heads={['Dataset', 'Score', 'Checks', 'Failed']}>
        {d.data.datasets.map((x: any) => <tr key={x.dataset}><td>{tx(x.name)}</td><td>{scorePill(x.score)}</td><td>{x.checked}</td><td>{x.failed}</td></tr>)}
      </Table>}
      {f.current === 'rules' && d.data && <Table label="Data quality checks" heads={['Dataset', 'Check', 'Kind', 'Score', 'Failed', 'Records to fix']}>
        {d.data.results.map((x: any) => <tr key={x.dataset + x.rule}><td>{x.dataset}</td><td>{tx(x.name)}</td><td>{tx(x.kind)}</td><td>{scorePill(x.score)}</td><td>{x.failed} / {x.checked}</td>
          <td className="small">{x.examples === null ? tx('(hidden)') : x.examples || '–'}</td></tr>)}
      </Table>}
      {f.current === 'runs' && d.data && <Table label="Past data quality runs" heads={['When', 'Period', 'Score', 'By', '']}>
        {d.data.runs.map((r: any) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{day(r.fromDay)} – {day(r.toDay)}</td><td>{scorePill(r.score)}</td><td>{r.by}</td>
          <td><button className="btn btn-light btn-small" onClick={() => { setRun(r.id); f.setParams({ tab: 'rules' }); }}>{tx('Show')}</button></td></tr>)}
      </Table>}
      {f.modal}
    </div>
  );
}

const verdictPill = (v: string) => <span className={`pill ${v === 'Better' ? 'green' : v === 'Worse' ? 'red' : v === 'Similar' ? 'amber' : ''}`}>{tx(v)}</span>;

export function Benchmarking() {
  const { can } = useSession();
  const f = useFrame('compare', [['compare', 'Comparison'], ['load', 'Load figures']]);
  const [tick, setTick] = useState(0);
  const d = useLoad<any>('/api/benchmarking', f.tick + tick);
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const manage = can(Perm.BenchManage);
  const load = async (t: string) => { setError(null); setMsg(null); try { const r: any = await post('/api/benchmarking/import', { text: t }); setMsg(tx('{0} added, {1} updated.', String(r.added), String(r.updated))); setText(''); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Benchmarking')}</h1><p className="muted">{tx('Your clinical indicators beside peer and national figures for the same period. Similar means within 5% of the peer figure.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice" role="status">{msg}</div>}
      {f.current === 'compare' && d.data && (d.data.rows.length === 0 ? <p>{tx('No peer figures loaded yet.')}</p> : <Table label="Benchmark comparison" heads={['Indicator', 'Peer group', 'Period', 'Ours', 'Peers', 'Better is', 'Result', '']}>
        {d.data.rows.map((r: any) => <tr key={r.id}><td>{tx(r.name)}</td><td>{r.peerGroup}{r.isDemo && <div className="small muted">{tx('Demo – not real')}</div>}</td><td>{day(r.from)} – {day(r.to)}</td>
          <td>{r.ours === null ? '–' : `${r.ours}%`}<div className="small">{tx('{0} cases', String(r.cases))}</div></td><td>{r.peer}%</td><td>{tx(r.better === 'Lower' ? 'Lower' : 'Higher')}</td><td>{verdictPill(r.verdict)}</td>
          <td>{manage && <button className="btn btn-light btn-small" onClick={async () => { await api(`/api/benchmarking/${r.id}`, { method: 'DELETE' }); setTick((n) => n + 1); }}>{tx('Delete')}</button>}</td></tr>)}
      </Table>)}
      {f.current === 'load' && d.data && <section className="card stack">
        <p>{tx('One line per figure: indicator, peer group, from, to (yyyy-mm-dd), value (per 100), better (lower or higher), source. The whole file is refused if any line is wrong.')}</p>
        <p className="small">{tx('Indicators:')} {d.data.indicators.map((i: any) => `${tx(i.name)} – ${i.key}`).join(', ')}</p>
        {manage ? <>
          <label>{tx('Figures')}<textarea rows={6} value={text} onChange={(e) => setText(e.target.value)} /></label>
          <div className="row"><button className="btn" disabled={!text.trim()} onClick={() => load(text)}>{tx('Load figures')}</button>
            <label>{tx('Or import a file')}<input type="file" accept=".csv,.txt" onChange={async (e) => { const file = e.target.files?.[0]; if (file) await load(await fileToText(file)); }} /></label></div>
        </> : <p>{warn(tx('Only quality managers load figures.'))}</p>}
      </section>}
      {f.modal}
    </div>
  );
}

const DRIVERS: [string, string][] = [['TheatreMinute', 'Theatre minute'], ['TheatreCase', 'Theatre case'], ['BedDay', 'Bed-day'], ['Admission', 'Admission'], ['EdAttendance', 'ED attendance'], ['EdHour', 'ED hour']];

export function Costing() {
  const { can } = useSession();
  const f = useFrame('results', [['results', 'Costs'], ['rates', 'Cost rates'], ['runs', 'Runs']]);
  const manage = can(Perm.CostManage);
  const runs = useLoad<any[]>('/api/costing/runs', f.tick);
  const rates = useLoad<any[]>(f.current === 'rates' ? '/api/costing/rates' : null, f.tick);
  const [run, setRun] = useState<string | null>(null);
  const current = run ?? runs.data?.[0]?.id ?? null;
  const res = useLoad<any>(f.current === 'results' && current ? `/api/costing/runs/${current}` : null, f.tick);
  const runForm: Form = { title: tx('Run costing'), button: 'Run', fields: rangeFields(30), send: (v) => post('/api/costing/runs', { from: v.from, to: v.to }) };
  const rateForm = (r?: any): Form => ({ title: tx(r ? 'Change rate' : 'Add a cost rate'), button: 'Save', fields: [
    { k: 'code', label: 'Code', initial: r?.code ?? '' }, { k: 'name', label: 'Name', initial: r?.name ?? '' }, { k: 'driver', label: 'Charged per', type: 'select', options: DRIVERS, initial: r?.driver ?? 'TheatreMinute' },
    { k: 'rate', label: 'Rate ($)', type: 'number', initial: r ? String(r.rate) : '' }, { k: 'pool', label: 'Cost pool', initial: r?.pool ?? '' }, { k: 'active', label: 'In use', type: 'check', initial: String(r?.active ?? true) }],
    send: (v) => post('/api/costing/rates', { id: r?.id ?? null, code: v.code, name: v.name, driver: v.driver, rate: Number(v.rate), pool: v.pool, active: v.active === 'true' }) });
  const cur = runs.data?.find((r) => r.id === current);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Patient-level costing')}</h1><p className="muted">{tx('Each theatre case, ward stay and ED visit is costed from your rates, line by line, and compared with what was invoiced (before GST).')}</p></div>
      {f.head}{f.note}
      {manage && <div className="row"><button className="btn" onClick={() => { setRun(null); f.setForm(runForm); }}>{tx('Run costing')}</button>{f.current === 'rates' && <button className="btn btn-light" onClick={() => f.setForm(rateForm())}>{tx('Add a cost rate')}</button>}</div>}
      {f.current === 'results' && (!cur ? <p>{tx('No costing run yet.')}</p> : res.data && <div className="stack">
        <p>{day(cur.fromDay)} – {day(cur.toDay)}: {tx('{0} events, cost {1}, invoiced {2}.', String(cur.events), money(cur.cost), money(cur.revenue))}</p>
        <Table label="Cost by procedure and service" heads={['Kind', 'Procedure or service', 'Events', 'Cost', 'Invoiced', 'Margin']}>
          {res.data.summary.map((x: any, i: number) => <tr key={i}><td>{tx(x.kind)}</td><td>{x.label}</td><td>{x.events}</td><td>{money(x.cost)}</td><td>{money(x.revenue)}</td>
            <td>{x.margin === null ? '–' : <span className={`pill ${x.margin >= 0 ? 'green' : 'red'}`}>{money(x.margin)}</span>}</td></tr>)}
        </Table>
        <h2>{tx('Each event')}</h2>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Costed events')}>
          <Table label="Costed events" heads={['Day', 'Kind', 'Reference', 'What', 'How it was costed', 'Cost', 'Invoiced']}>
            {res.data.results.map((r: any) => <tr key={r.id}><td>{day(r.day)}</td><td>{tx(r.kind)}</td><td>{r.reference}</td><td>{r.label}</td><td className="pre-line small">{r.lines || '–'}</td><td>{money(r.cost)}</td><td>{money(r.revenue)}</td></tr>)}
          </Table></div>
      </div>)}
      {f.current === 'rates' && rates.data && <Table label="Cost rates" heads={['Code', 'Name', 'Per', 'Rate', 'Pool', 'In use', '']}>
        {rates.data.map((r) => <tr key={r.id}><td>{r.code}</td><td>{r.name}</td><td>{tx(r.driverName)}</td><td>{money(r.rate)}</td><td>{r.pool}</td><td>{r.active ? tx('Yes') : tx('No')}</td>
          <td>{manage && <button className="btn btn-light btn-small" onClick={() => f.setForm(rateForm(r))}>{tx('Change')}</button>}</td></tr>)}
      </Table>}
      {f.current === 'runs' && runs.data && <Table label="Costing runs" heads={['When', 'Period', 'Events', 'Cost', 'Invoiced', 'By', '']}>
        {runs.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{day(r.fromDay)} – {day(r.toDay)}</td><td>{r.events}</td><td>{money(r.cost)}</td><td>{money(r.revenue)}</td><td>{r.by}</td>
          <td><button className="btn btn-light btn-small" onClick={() => { setRun(r.id); f.setParams({ tab: 'results' }); }}>{tx('Show')}</button></td></tr>)}
      </Table>}
      {f.modal}
    </div>
  );
}

export function Registries() {
  const { can } = useSession();
  const f = useFrame('cases', [['cases', 'Cases'], ['batches', 'Sent batches'], ['questions', 'Registries']]);
  const [registry, setRegistry] = useState('');
  const [tick, setTick] = useState(0);
  const d = useLoad<any>(`/api/registries${registry ? `?registry=${registry}` : ''}`, f.tick + tick);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const record = can(Perm.RegRecord);
  const findForm: Form = { title: tx('Find registry cases'), button: 'Find', fields: rangeFields(60), send: (v) => post('/api/registries/find', { from: v.from, to: v.to }) };
  const answerForm = (c: any): Form => {
    const reg = d.data.registries.find((r: any) => r.id === c.registry);
    return { title: `${tx(reg.name)}: ${c.patient}`, button: 'Save',
      fields: reg.fields.map((x: any) => ({ k: x.key, label: x.label + (x.required ? '' : ` (${tx('optional')})`), type: x.type === 'select' ? 'select' : x.type === 'number' ? 'number' : 'text',
        options: x.options ? [['', tx('Choose…')], ...x.options.map((o: string) => [o, tx(o)])] : undefined, initial: c.answers[x.key] ?? '' })),
      send: (v) => api(`/api/registries/${c.id}`, { method: 'PUT', body: { answers: v } }) };
  };
  const excludeForm = (c: any): Form => ({ title: tx('Leave out of the registry'), button: 'Leave out', fields: [{ k: 'reason', label: 'Why (e.g. the patient opted out)', type: 'textarea' }],
    send: (v) => post(`/api/registries/${c.id}/exclude`, { reason: v.reason }) });
  const send = async (id: string) => { setError(null); setMsg(null); try { const r: any = await post(`/api/registries/send/${id}`, {}); setMsg(tx('Batch {0}: {1} case(s). Download it from Sent batches.', r.batch, String(r.count))); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Registry submissions')}</h1><p className="muted">{tx('Theatre cases that match a registry are listed for the team to answer its questions. Ready cases go in a checked file you send through the registry’s portal.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice" role="status">{msg}</div>}
      {f.current === 'cases' && d.data && <div className="stack">
        <div className="row">
          <label>{tx('Registry')}<select value={registry} onChange={(e) => setRegistry(e.target.value)}><option value="">{tx('All registries')}</option>{d.data.registries.map((r: any) => <option key={r.id} value={r.id}>{tx(r.name)}</option>)}</select></label>
          {record && <button className="btn" onClick={() => f.setForm(findForm)}>{tx('Find cases')}</button>}
          {can(Perm.RegSend) && registry && <button className="btn btn-light" onClick={() => send(registry)}>{tx('Send ready cases')}</button>}
        </div>
        {d.data.cases.length === 0 ? <p>{tx('No registry cases.')}</p> : <Table label="Registry cases" heads={['Operation', 'Registry', 'Patient', 'Procedure', 'Status', 'To do', '']}>
          {d.data.cases.map((c: any) => <tr key={c.id}><td>{day(c.operationDate)}</td><td>{c.registry}</td><td>{c.patient}</td><td>{c.procedure}</td>
            <td>{tx(c.status)}{c.batch && <div className="small">{c.batch}</div>}</td><td className="pre-line small">{c.status === 'Excluded' ? c.excludedReason : c.problems || '–'}</td>
            <td>{record && (c.status === 'Draft' || c.status === 'Ready') && <div className="row"><button className="btn btn-small" onClick={() => f.setForm(answerForm(c))}>{tx('Answer')}</button>
              <button className="btn btn-light btn-small" onClick={() => f.setForm(excludeForm(c))}>{tx('Leave out')}</button></div>}</td></tr>)}
        </Table>}
      </div>}
      {f.current === 'batches' && d.data && (d.data.batches.length === 0 ? <p>{tx('Nothing sent yet.')}</p> : <Table label="Sent batches" heads={['Batch', 'Registry', 'Cases', 'Sent', '']}>
        {d.data.batches.map((b: any) => <tr key={b.batch}><td>{b.batch}</td><td>{b.registry}</td><td>{b.count}</td><td>{nzDateTime(b.sentAt)} {b.sentBy}</td>
          <td>{can(Perm.RegSend) && <ExportButton label={tx('Download')} path={`/api/registries/batches/${b.batch}/download`} body={{}} className="btn btn-light btn-small" />}</td></tr>)}
      </Table>)}
      {f.current === 'questions' && d.data && <div className="stack">
        {d.data.registries.map((r: any) => <section key={r.id} className="card stack"><h2>{tx(r.name)} ({r.id})</h2><p className="small muted">{tx(r.note)} {tx('Found by:')} {r.keywords.join(', ')}</p>
          <Table label={`${r.id} questions`} heads={['Question', 'Answer', 'Needed']}>
            {r.fields.map((x: any) => <tr key={x.key}><td>{x.label}</td><td>{x.options ? x.options.join(' / ') : x.type === 'number' ? `${x.min ?? ''}–${x.max ?? ''}` : tx('Text')}</td><td>{x.required ? tx('Yes') : tx('No')}</td></tr>)}
          </Table></section>)}
      </div>}
      {f.modal}
    </div>
  );
}

const levelPill = (l: string) => <span className={`pill ${l === 'High' ? 'red' : l === 'Medium' ? 'amber' : 'green'}`}>{tx(l)}</span>;
const OUTREACH: [string, string][] = [['ToContact', 'To contact'], ['Contacted', 'Contacted'], ['Booked', 'Booked'], ['Declined', 'Declined'], ['Unreachable', 'Unreachable']];

// Population health (0.77.0, ADR 0094): overdue screening and follow-up, risk, social needs, outreach lists.
export function PopulationHealth() {
  const { can } = useSession();
  const f = useFrame('overdue', [['overdue', 'Overdue'], ['risk', 'Highest risk'], ['needs', 'Social needs'], ['outreach', 'Outreach lists'], ['programmes', 'Programmes']]);
  const [tick, setTick] = useState(0);
  const meta = useLoad<any>('/api/pophealth/programmes', f.tick + tick);
  const programmes: any[] = meta.data?.programmes ?? [];
  const [programme, setProgramme] = useState('');
  const prog = programme || (programmes.find((p) => p.isActive)?.code ?? '');
  const overdue = useLoad<any[]>(f.current === 'overdue' && prog ? `/api/pophealth/overdue?programme=${prog}` : null, f.tick + tick);
  const risk = useLoad<any[]>(f.current === 'risk' ? '/api/pophealth/risk' : null, f.tick + tick);
  const needs = useLoad<any[]>(f.current === 'needs' ? '/api/pophealth/needs' : null, f.tick + tick);
  const lists = useLoad<any[]>(f.current === 'outreach' ? '/api/pophealth/outreach' : null, f.tick + tick);
  const [openList, setOpenList] = useState<string | null>(null);
  const list = useLoad<any>(f.current === 'outreach' && openList ? `/api/pophealth/outreach/${openList}` : null, f.tick + tick);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const outreach = can(Perm.PopOutreach);
  const manage = can(Perm.PopManage);
  const act = async (fn: () => Promise<any>, done?: (r: any) => string) => { setError(null); setMsg(null); try { const r = await fn(); if (done) setMsg(done(r)); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const opts = programmes.map((p) => [p.code, p.name] as [string, string]);
  const progForm = (p?: any): Form => ({ title: p ? tx('Change programme') : tx('Add a programme'), button: 'Save',
    fields: [{ k: 'code', label: 'Code', initial: p?.code ?? '' }, { k: 'name', label: 'Name', initial: p?.name ?? '' },
      { k: 'kind', label: 'Type', type: 'select', options: [['Screening', 'Screening'], ['FollowUp', 'Follow-up'], ['Vaccine', 'Vaccine']], initial: p?.kind ?? 'Screening' },
      { k: 'sex', label: 'For', type: 'select', options: [['', 'Everyone'], ['Female', 'Female'], ['Male', 'Male']], initial: p?.sex ?? '' },
      { k: 'minAge', label: 'From age', type: 'number', initial: String(p?.minAge ?? 0) }, { k: 'maxAge', label: 'To age', type: 'number', initial: String(p?.maxAge ?? 120) },
      { k: 'intervalMonths', label: 'Every (months)', type: 'number', initial: String(p?.intervalMonths ?? 24) },
      { k: 'doneWords', label: 'Counts as done (words, comma separated)', initial: p?.doneWords ?? '' },
      { k: 'afterWords', label: 'Follow-up starts after (words, follow-up only)', initial: p?.afterWords ?? '' },
      { k: 'isActive', label: 'In use', type: 'check', initial: String(p?.isActive ?? true) }],
    send: (v) => post('/api/pophealth/programmes', { id: p?.id ?? null, code: v.code, name: v.name, kind: v.kind, sex: v.sex || null, minAge: Number(v.minAge), maxAge: Number(v.maxAge),
      intervalMonths: Number(v.intervalMonths), doneWords: v.doneWords, afterWords: v.afterWords || null, isActive: v.isActive === 'true' }) });
  const doneForm = (r: any): Form => ({ title: `${tx('Done elsewhere')}: ${r.name}`, button: 'Save',
    fields: [{ k: 'day', label: 'Date done', type: 'date', initial: isoToday() }, { k: 'where', label: 'Where (e.g. GP practice) (optional)' }],
    send: (v) => post('/api/pophealth/done', { patientId: r.patientId, programme: prog, day: v.day, where: v.where || null }) });
  const listForm = (from: 'programme' | 'risk'): Form => ({ title: tx('Make an outreach list'), button: 'Make list',
    fields: [{ k: 'name', label: 'List name', initial: from === 'risk' ? tx('High risk – check in') : `${prog} ${isoToday()}` }],
    send: (v) => post('/api/pophealth/outreach', from === 'risk' ? { name: v.name, from: 'risk' } : { name: v.name, programme: prog }) });
  const needForm: Form = { title: tx('Record a social need'), button: 'Save',
    fields: [{ k: 'need', label: 'Need', type: 'select', options: (meta.data?.needs ?? []).map((n: string) => [n, n]) }, { k: 'notes', label: 'Notes (optional)', type: 'textarea' }],
    send: (v) => post('/api/pophealth/needs', { patientId: patient!.id, need: v.need, notes: v.notes || null }) };
  const needUpdate = (n: any): Form => ({ title: `${tx(n.need)}: ${n.patient}`, button: 'Save',
    fields: [{ k: 'status', label: 'Status', type: 'select', options: [['Open', 'Open'], ['Referred', 'Referred'], ['Resolved', 'Resolved']], initial: n.status },
      { k: 'referredTo', label: 'Referred to (e.g. social worker, food bank)', initial: n.referredTo ?? '' }, { k: 'notes', label: 'Notes', type: 'textarea', initial: n.notes ?? '' }],
    send: (v) => api(`/api/pophealth/needs/${n.id}`, { method: 'PUT', body: { status: v.status, referredTo: v.referredTo || null, notes: v.notes || null } }) });
  const itemForm = (i: any): Form => ({ title: `${tx('Contact')}: ${i.patient}`, button: 'Save',
    fields: [{ k: 'status', label: 'Result', type: 'select', options: OUTREACH, initial: i.status }, { k: 'notes', label: 'Notes', type: 'textarea', initial: i.notes ?? '' }],
    send: (v) => api(`/api/pophealth/outreach/items/${i.id}`, { method: 'PUT', body: { status: v.status, notes: v.notes || null } }) });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Population health')}</h1><p className="muted">{tx('Who is overdue for screening, follow-up or vaccines, who is at highest risk, and the lists to contact them. The risk score is a simple count to sort lists, not a clinical score.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice" role="status">{msg}</div>}
      {f.current === 'overdue' && <div className="stack">
        {programmes.length === 0 ? <p>{tx('No programmes yet. Load the starter programmes under Programmes.')}</p> : <div className="row">
          <label>{tx('Programme')}<select value={prog} onChange={(e) => setProgramme(e.target.value)}>{opts.map(([c, n]) => <option key={c} value={c}>{tx(n)}</option>)}</select></label>
          {outreach && <button className="btn" onClick={() => f.setForm(listForm('programme'))}>{tx('Make an outreach list')}</button>}
        </div>}
        {overdue.data && (overdue.data.length === 0 ? <p>{tx('Nobody is overdue.')}</p> : <Table label="Overdue patients" heads={['Patient', 'Age', 'Last done', 'Due', 'Days overdue', 'Phone', '']}>
          {overdue.data.map((r) => <tr key={r.patientId}><td>{r.name} ({r.mrn}){r.isTest && <span className="pill">{tx('Test')}</span>}</td><td>{r.age}</td><td>{r.lastDone ? day(r.lastDone) : tx('Never')}</td><td>{day(r.due)}</td>
            <td>{r.daysOverdue}</td><td>{r.phone ?? '–'}</td><td>{outreach && <button className="btn btn-light btn-small" onClick={() => f.setForm(doneForm(r))}>{tx('Done elsewhere')}</button>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'risk' && <div className="stack">
        {outreach && <div className="row"><button className="btn" onClick={() => f.setForm(listForm('risk'))}>{tx('Make a list of high-risk patients')}</button></div>}
        {risk.data && (risk.data.length === 0 ? <p>{tx('No one scored.')}</p> : <Table label="Highest risk patients" heads={['Patient', 'Age', 'Score', 'Level', 'Why']}>
          {risk.data.map((r) => <tr key={r.patientId}><td>{r.name} ({r.mrn})</td><td>{r.age}</td><td>{r.score}</td><td>{levelPill(r.level)}</td><td className="small">{r.reasons.join('; ')}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'needs' && <div className="stack">
        {outreach && <div className="row"><PatientPicker value={patient} onChange={setPatient} />{patient && <button className="btn" onClick={() => f.setForm(needForm)}>{tx('Record a social need')}</button>}</div>}
        {needs.data && (needs.data.length === 0 ? <p>{tx('No open social needs.')}</p> : <Table label="Open social needs" heads={['Patient', 'Need', 'Status', 'Referred to', 'Notes', 'Recorded', '']}>
          {needs.data.map((n) => <tr key={n.id}><td>{n.patient}</td><td>{tx(n.need)}</td><td>{tx(n.status)}</td><td>{n.referredTo ?? '–'}</td><td className="small">{n.notes ?? ''}</td><td>{nzDateTime(n.createdAt)} {n.createdBy}</td>
            <td>{outreach && <button className="btn btn-light btn-small" onClick={() => f.setForm(needUpdate(n))}>{tx('Update')}</button>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'outreach' && <div className="stack">
        {lists.data && (lists.data.length === 0 ? <p>{tx('No outreach lists yet. Make one from the Overdue or Highest risk tab.')}</p> : <Table label="Outreach lists" heads={['List', 'Made', 'People', 'Still to reach', '']}>
          {lists.data.map((l) => <tr key={l.id}><td>{l.name}</td><td>{nzDateTime(l.createdAt)} {l.createdBy}</td><td>{l.total}</td><td>{l.open}</td>
            <td><div className="row"><button className="btn btn-light btn-small" onClick={() => setOpenList(l.id)}>{tx('Open')}</button>
              {outreach && <ExportButton label={tx('Download')} path={`/api/pophealth/outreach/${l.id}/download`} body={{}} className="btn btn-light btn-small" />}</div></td></tr>)}
        </Table>)}
        {list.data && <section className="card stack"><h2>{list.data.name}</h2><p className="small muted">{tx('Downloads leave out test patients.')}</p>
          <Table label="People on the list" heads={['Patient', 'Phone', 'Why', 'Result', 'Tries', 'Notes', '']}>
            {list.data.items.map((i: any) => <tr key={i.id}><td>{i.patient}</td><td>{i.phone ?? '–'}</td><td>{i.reason}</td><td>{tx(OUTREACH.find((o) => o[0] === i.status)?.[1] ?? i.status)}</td><td>{i.attempts}</td><td className="small">{i.notes ?? ''}</td>
              <td>{outreach && <button className="btn btn-small" onClick={() => f.setForm(itemForm(i))}>{tx('Record contact')}</button>}</td></tr>)}
          </Table></section>}
      </div>}
      {f.current === 'programmes' && <div className="stack">
        {manage && <div className="row"><button className="btn" onClick={() => f.setForm(progForm())}>{tx('Add a programme')}</button>
          <button className="btn btn-light" onClick={() => act(() => post('/api/pophealth/programmes/starter', {}), (r) => tx('{0} programme(s) added.', String(r.added)))}>{tx('Load starter programmes')}</button></div>}
        <p className="small muted">{tx('Check ages, intervals and the words that count as done against your country’s current national programmes before use.')}</p>
        <Table label="Programmes" heads={['Code', 'Name', 'Type', 'For', 'Ages', 'Every', 'Counts as done', 'Starts after', 'In use', '']}>
          {programmes.map((p) => <tr key={p.id}><td>{p.code}</td><td>{tx(p.name)}</td><td>{tx(p.kind)}</td><td>{tx(p.sex ?? 'Everyone')}</td><td>{p.minAge}–{p.maxAge}</td><td>{tx('{0} months', String(p.intervalMonths))}</td>
            <td className="small">{p.doneWords}</td><td className="small">{p.afterWords ?? '–'}</td><td>{p.isActive ? tx('Yes') : tx('No')}</td>
            <td>{manage && <button className="btn btn-light btn-small" onClick={() => f.setForm(progForm(p))}>{tx('Change')}</button>}</td></tr>)}
        </Table>
      </div>}
      {f.modal}
    </div>
  );
}
