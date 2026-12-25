import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import { tx } from '../i18n';

// Resilience (0.85.0, ADR 0102): the business's critical systems recovery order, recoveries with recovery mode, disaster recovery drills,
// web servers (drain for upgrades without downtime) and monitoring (/metrics token and alert rules).

function Tabs({ tabs, current, onPick }: { tabs: [string, string][]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function Buttons({ ok, label, onClose }: { ok: () => void; label: string; onClose: () => void }) {
  return <div className="row"><button className="btn btn-primary" onClick={ok}>{tx(label)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>;
}

function Table({ label, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

const duration = (m: number) => (m < 120 ? `${m} min` : m < 2880 ? `${Math.round(m / 6) / 10} h` : `${Math.round(m / 144) / 10} days`);
const statusClass = (s: string) => (s === 'Down' ? 'pill red' : s === 'Restoring' ? 'pill amber' : 'pill green');

export default function Resilience() {
  const { can } = useSession();
  const [tab, setTab] = useState('order');
  const tabs: [string, string][] = [['order', 'Recovery order'], ['recovery', 'Recovery'], ['drills', 'Drills'], ['servers', 'Web servers'], ['monitoring', 'Monitoring']];
  const manage = can(Perm.ResilienceManage);
  const recover = manage || can(Perm.ResilienceRecover);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Resilience')}</h1>
        <p className="muted">{tx('Which systems come back first after an outage or cyber attack, recoveries and drills, upgrades without stopping everyone, and monitoring.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'order' && <Order manage={manage} />}
      {tab === 'recovery' && <Recovery recover={recover} />}
      {tab === 'drills' && <Drills recover={recover} manage={manage} />}
      {tab === 'servers' && <Servers manage={manage} />}
      {tab === 'monitoring' && <Monitoring manage={manage} />}
    </div>
  );
}

// ================================================================== recovery order
function Order({ manage }: { manage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/resilience/systems').then(setV).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const suggested = async () => {
    setError(null);
    try { const r = await api<{ added: number }>('/api/resilience/systems/suggested', { method: 'POST', body: {} }); setMsg(`${r.added} ${tx('systems added. Change the order, tiers and owners to suit your hospital.')}`); load(); }
    catch (e) { setError(errText(e)); }
  };
  const move = async (i: number, d: number) => {
    const ids: string[] = v.systems.map((s: any) => s.id);
    const j = i + d;
    if (j < 0 || j >= ids.length) return;
    [ids[i], ids[j]] = [ids[j], ids[i]];
    try { await api('/api/resilience/systems/order', { method: 'PUT', body: { order: ids } }); load(); } catch (e) { setError(errText(e)); }
  };
  const save = async () => {
    setError(null);
    try { await api('/api/resilience/systems', { method: 'POST', body: { ...edit, tier: Number(edit.tier), rtoMinutes: Number(edit.rtoMinutes), rpoMinutes: Number(edit.rpoMinutes) } }); setEdit(null); load(); }
    catch (e) { setError(errText(e)); }
  };
  if (!v) return <Note error={error} />;
  return (
    <section className="card stack">
      <div className="row"><h2 className="grow">{tx('Critical systems recovery order')}</h2>
        {manage && <button className="btn btn-light" onClick={suggested}>{tx('Load the suggested list')}</button>}
        {manage && <button className="btn btn-light" onClick={() => setEdit({ kind: 'area', name: '', tier: 2, rtoMinutes: 240, rpoMinutes: 60, owner: '', fallback: '', routes: '', isActive: true })}>{tx('Add system')}</button>}
        <ExportButton label={tx('Print the runbook')} path="/api/resilience/runbook" body={{}} />
      </div>
      <p className="muted">{tx('Your hospital chooses this order. After an outage or attack, tier 1 comes back first. Print the runbook and keep it with the downtime pack.')}</p>
      <Note error={error} msg={msg} />
      <Table label="Recovery order" heads={['Step', 'System', 'Kind', 'Tier', 'Back within', 'Data loss', 'Owner', 'Meanwhile (by hand)', 'Status', '']} empty={v.systems.length === 0}>
        {v.systems.map((s: any, i: number) => (
          <tr key={s.id} className={s.isActive ? '' : 'muted'}>
            <td>{i + 1}</td>
            <td>{manage ? <button className="link" onClick={() => setEdit({ ...s, owner: s.owner ?? '', fallback: s.fallback ?? '', routes: s.routes ?? '' })}>{s.name}</button> : s.name}</td>
            <td>{s.kind === 'area' ? tx('BrightPAS') : tx('Outside')}</td><td>{s.tier}</td><td>{duration(s.rtoMinutes)}</td><td>{duration(s.rpoMinutes)}</td>
            <td>{s.owner}</td><td>{s.fallback}</td><td><span className={statusClass(s.status)}>{tx(s.status)}</span></td>
            <td>{manage && <><button className="btn btn-light btn-small" aria-label={`${tx('Move up')} ${s.name}`} onClick={() => move(i, -1)}>↑</button>{' '}<button className="btn btn-light btn-small" aria-label={`${tx('Move down')} ${s.name}`} onClick={() => move(i, 1)}>↓</button></>}</td>
          </tr>
        ))}
      </Table>
      {edit && (
        <Modal title={tx(edit.id ? 'Change system' : 'Add system')} onClose={() => setEdit(null)}>
          <div className="stack">
            <Note error={error} />
            <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
            <label>{tx('Kind')}<select value={edit.kind} onChange={(e) => setEdit({ ...edit, kind: e.target.value })}><option value="area">{tx('Part of BrightPAS')}</option><option value="outside">{tx('Outside system')}</option></select></label>
            <label>{tx('Tier')}<select value={edit.tier} onChange={(e) => setEdit({ ...edit, tier: e.target.value })}><option value={1}>{tx('1 – critical')}</option><option value={2}>{tx('2 – important')}</option><option value={3}>{tx('3 – can wait')}</option></select></label>
            <label>{tx('Back within (minutes)')}<input type="number" min={5} value={edit.rtoMinutes} onChange={(e) => setEdit({ ...edit, rtoMinutes: e.target.value })} /></label>
            <label>{tx('Data loss allowed (minutes)')}<input type="number" min={0} value={edit.rpoMinutes} onChange={(e) => setEdit({ ...edit, rpoMinutes: e.target.value })} /></label>
            <label>{tx('Owner')}<input value={edit.owner} onChange={(e) => setEdit({ ...edit, owner: e.target.value })} /></label>
            <label>{tx('Meanwhile, by hand')}<textarea value={edit.fallback} onChange={(e) => setEdit({ ...edit, fallback: e.target.value })} /></label>
            {edit.kind === 'area' && <label>{tx('BrightPAS addresses (comma separated)')}<input value={edit.routes} onChange={(e) => setEdit({ ...edit, routes: e.target.value })} /></label>}
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{tx('In use')}</label>
            <Buttons ok={save} label="Save" onClose={() => setEdit(null)} />
          </div>
        </Modal>
      )}
    </section>
  );
}

// ================================================================== recovery
function Recovery({ recover }: { recover: boolean }) {
  const [v, setV] = useState<any>(null);
  const [past, setPast] = useState<any[]>([]);
  const [report, setReport] = useState<any>(null);
  const [start, setStart] = useState<any>(null);
  const [note, setNote] = useState('');
  const [end, setEnd] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api('/api/resilience/systems').then(setV).catch((e) => setError(errText(e)));
    api<any[]>('/api/resilience/recoveries').then(setPast).catch(() => { /* ignore */ });
  }, []);
  useEffect(load, [load]);
  const call = async (path: string, method: string, body: unknown, after?: () => void) => {
    setError(null);
    try { await api(path, { method, body: body }); after?.(); load(); } catch (e) { setError(errText(e)); }
  };
  const open = async (id: string) => { try { setReport({ id, ...(await api(`/api/resilience/recoveries/${id}`)) }); } catch (e) { setError(errText(e)); } };
  if (!v) return <Note error={error} />;
  const cur = v.current;
  return (
    <div className="stack">
      <Note error={error} />
      <section className="card stack">
        {cur ? (
          <>
            <div className="row"><h2 className="grow">{cur.number}: {cur.title}</h2>
              {recover && <button className="btn btn-light" onClick={() => call('/api/resilience/recoveries/mode', 'PUT', { on: !v.recoveryMode })}>{tx(v.recoveryMode ? 'Recovery mode off' : 'Recovery mode on')}</button>}
              {recover && <button className="btn btn-primary" onClick={() => setEnd('')}>{tx('End recovery')}</button>}
            </div>
            <p className="muted">{tx(cur.kind)} · {tx('started')} {nzDateTime(cur.startedAt)} · {v.recoveryMode ? tx('Recovery mode is on: parts not yet restored say "coming back soon".') : tx('Recovery mode is off: every part can be used.')}</p>
            <Table label="Systems in recovery order" heads={['Step', 'System', 'Tier', 'Back within', 'Status', 'Since', '']} empty={v.systems.length === 0}>
              {v.systems.filter((s: any) => s.isActive).map((s: any, i: number) => (
                <tr key={s.id}><td>{i + 1}</td><td>{s.name}</td><td>{s.tier}</td><td>{duration(s.rtoMinutes)}</td>
                  <td><span className={statusClass(s.status)}>{tx(s.status)}</span></td><td>{s.statusAt ? nzDateTime(s.statusAt) : ''}</td>
                  <td>{recover && <>
                    {s.status !== 'Down' && s.status !== 'Restoring' && <button className="btn btn-light btn-small" onClick={() => call(`/api/resilience/systems/${s.id}/status`, 'PUT', { status: 'Down' })}>{tx('Mark down')}</button>}
                    {s.status === 'Down' && <button className="btn btn-light btn-small" onClick={() => call(`/api/resilience/systems/${s.id}/status`, 'PUT', { status: 'Restoring' })}>{tx('Restoring')}</button>}
                    {(s.status === 'Down' || s.status === 'Restoring') && <>{' '}<button className="btn btn-primary btn-small" onClick={() => call(`/api/resilience/systems/${s.id}/status`, 'PUT', { status: 'Restored' })}>{tx('Restored')}</button></>}
                  </>}</td></tr>
              ))}
            </Table>
            {recover && <div className="row"><label className="grow">{tx('Note for the log')}<input value={note} onChange={(e) => setNote(e.target.value)} /></label><button className="btn btn-light" onClick={() => call('/api/resilience/recoveries/note', 'POST', { text: note }, () => setNote(''))}>{tx('Add note')}</button></div>}
          </>
        ) : (
          <div className="row"><h2 className="grow">{tx('No recovery running')}</h2>
            {recover && <button className="btn btn-primary" onClick={() => setStart({ title: '', kind: 'Rehearsal', holdAreas: true })}>{tx('Start recovery')}</button>}</div>
        )}
      </section>
      <section className="card stack">
        <h2>{tx('Past recoveries')}</h2>
        <Table label="Past recoveries" heads={['Number', 'What happened', 'Kind', 'Started', 'Ended']} empty={past.length === 0}>
          {past.map((p) => <tr key={p.id}><td><button className="link" onClick={() => open(p.id)}>{p.number}</button></td><td>{p.title}</td><td>{tx(p.kind)}</td><td>{nzDateTime(p.startedAt)}</td><td>{p.endedAt ? nzDateTime(p.endedAt) : tx('Running')}</td></tr>)}
        </Table>
      </section>
      {report && (
        <Modal title={tx('How the recovery went')} onClose={() => setReport(null)}>
          <div className="stack">
            <Table label="Against the targets" heads={['Step', 'System', 'Tier', 'Back within', 'Took', 'On time', 'In order']} empty={report.report.length === 0}>
              {report.report.map((r: any) => <tr key={r.systemId}><td>{r.step}</td><td>{r.name}</td><td>{r.tier}</td><td>{duration(r.rtoMinutes)}</td><td>{r.minutes == null ? '' : duration(r.minutes)}</td>
                <td>{r.metRto == null ? '' : r.metRto ? tx('Yes') : tx('No')}</td><td>{r.inOrder ? tx('Yes') : tx('No – a less critical system came back first')}</td></tr>)}
            </Table>
            <Table label="Recovery log" heads={['When', 'What', 'By', 'Note']} empty={report.events.length === 0}>
              {report.events.map((e: any) => <tr key={e.id}><td>{nzDateTime(e.at)}</td><td>{tx(e.kind)}{e.systemId ? ': ' + (v.systems.find((s: any) => s.id === e.systemId)?.name ?? '') : ''}</td><td>{e.by}</td><td>{e.note}</td></tr>)}
            </Table>
          </div>
        </Modal>
      )}
      {start && (
        <Modal title={tx('Start recovery')} onClose={() => setStart(null)}>
          <div className="stack">
            <Note error={error} />
            <label>{tx('What happened')}<input value={start.title} onChange={(e) => setStart({ ...start, title: e.target.value })} /></label>
            <label>{tx('Kind')}<select value={start.kind} onChange={(e) => setStart({ ...start, kind: e.target.value })}>{['Rehearsal', 'Outage', 'Cyber attack'].map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
            <label className="check"><input type="checkbox" checked={start.holdAreas} onChange={(e) => setStart({ ...start, holdAreas: e.target.checked })} />{tx('Mark every part of BrightPAS down and switch recovery mode on (parts come back as they are marked restored)')}</label>
            <Buttons ok={() => call('/api/resilience/recoveries', 'POST', start, () => setStart(null))} label="Start recovery" onClose={() => setStart(null)} />
          </div>
        </Modal>
      )}
      {end !== null && (
        <Modal title={tx('End recovery')} onClose={() => setEnd(null)}>
          <div className="stack">
            <Note error={error} />
            <p>{tx('Every system is marked back and recovery mode goes off.')}</p>
            <label>{tx('Summary')}<textarea value={end} onChange={(e) => setEnd(e.target.value)} /></label>
            <Buttons ok={() => call('/api/resilience/recoveries/end', 'POST', { text: end }, () => setEnd(null))} label="End recovery" onClose={() => setEnd(null)} />
          </div>
        </Modal>
      )}
    </div>
  );
}

// ================================================================== drills
function Drills({ recover, manage }: { recover: boolean; manage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [edit, setEdit] = useState<any>(null);
  const [every, setEvery] = useState('');
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/resilience/drills').then((d: any) => { setV(d); setEvery(String(d.targets.everyDays)); }).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => {
    setError(null);
    try { await api('/api/resilience/drills', { method: 'POST', body: { ...edit, minutes: Number(edit.minutes), dataLossMinutes: Number(edit.dataLossMinutes), startedAt: null } }); setEdit(null); load(); }
    catch (e) { setError(errText(e)); }
  };
  const saveEvery = async () => { setError(null); try { await api('/api/resilience/drills/every', { method: 'PUT', body: { days: Number(every) } }); load(); } catch (e) { setError(errText(e)); } };
  if (!v) return <Note error={error} />;
  const t = v.targets;
  return (
    <div className="stack">
      <Note error={error} />
      <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Disaster recovery drills')}</h2>
          {recover && <button className="btn btn-primary" onClick={() => setEdit({ kind: v.kinds[0], minutes: 0, dataLossMinutes: 0, passed: true, notes: '' })}>{tx('Record a drill')}</button>}</div>
        <p className="muted">{tx('Targets (from tier 1 of the recovery order)')}: {tx('back within')} {duration(t.rtoMinutes)}, {tx('data loss at most')} {duration(t.rpoMinutes)}, {tx('a drill every')} {t.everyDays} {tx('days')}.</p>
        {manage && <div className="row"><label>{tx('Drill every (days)')}<input type="number" min={7} max={400} value={every} onChange={(e) => setEvery(e.target.value)} /></label><button className="btn btn-light" onClick={saveEvery}>{tx('Save')}</button></div>}
        <Table label="Drills" heads={['When', 'What was practised', 'Took', 'Data lost', 'Within targets', 'Result', 'By', 'Notes']} empty={v.drills.length === 0}>
          {v.drills.map((d: any) => <tr key={d.id}><td>{nzDateTime(d.startedAt)}</td><td>{tx(d.kind)}</td><td>{duration(d.minutes)}</td><td>{duration(d.dataLossMinutes)}</td>
            <td>{d.minutes <= t.rtoMinutes && d.dataLossMinutes <= t.rpoMinutes ? tx('Yes') : tx('No')}</td><td>{d.passed ? tx('Passed') : tx('Failed')}</td><td>{d.by}</td><td>{d.notes}</td></tr>)}
        </Table>
      </section>
      <section className="card stack">
        <h2>{tx('Standby database (SQL Server Always On)')}</h2>
        {v.replicas.note && <p className="muted">{v.replicas.note}</p>}
        {v.replicas.automaticFailover === true && <p className="ok-text">{tx('Automatic failover is ready.')} {v.replicas.failoverNote}</p>}
        {v.replicas.automaticFailover === false && <p className="warn-box">{tx('Automatic failover is not ready.')} {v.replicas.failoverNote}</p>}
        {v.replicas.replicas.length > 0 && (
          <Table label="Database copies" heads={['Group', 'Server', 'Role', 'Health', 'Connected', 'Commit', 'Failover']} empty={false}>
            {v.replicas.replicas.map((r: any) => <tr key={r.group + r.replica}><td>{r.group}</td><td>{r.replica}</td><td>{r.role}</td><td>{r.health}</td><td>{r.connected}</td><td>{r.mode}</td><td>{r.failover}</td></tr>)}
          </Table>
        )}
      </section>
      {edit && (
        <Modal title={tx('Record a drill')} onClose={() => setEdit(null)}>
          <div className="stack">
            <Note error={error} />
            <label>{tx('What was practised')}<select value={edit.kind} onChange={(e) => setEdit({ ...edit, kind: e.target.value })}>{v.kinds.map((k: string) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
            <label>{tx('Minutes until it was working again')}<input type="number" min={0} value={edit.minutes} onChange={(e) => setEdit({ ...edit, minutes: e.target.value })} /></label>
            <label>{tx('Minutes of data that would be lost')}<input type="number" min={0} value={edit.dataLossMinutes} onChange={(e) => setEdit({ ...edit, dataLossMinutes: e.target.value })} /></label>
            <label className="check"><input type="checkbox" checked={edit.passed} onChange={(e) => setEdit({ ...edit, passed: e.target.checked })} />{tx('It worked')}</label>
            <label>{tx('Notes')}<textarea value={edit.notes} onChange={(e) => setEdit({ ...edit, notes: e.target.value })} /></label>
            <Buttons ok={save} label="Save" onClose={() => setEdit(null)} />
          </div>
        </Modal>
      )}
    </div>
  );
}

// ================================================================== web servers
function Servers({ manage }: { manage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/resilience/servers').then(setV).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const drain = async (name: string, draining: boolean) => {
    setError(null);
    try { await api(`/api/resilience/servers/${encodeURIComponent(name)}/drain`, { method: 'PUT', body: { draining } }); load(); } catch (e) { setError(errText(e)); }
  };
  if (!v) return <Note error={error} />;
  return (
    <section className="card stack">
      <h2>{tx('Web servers')}</h2>
      <p className="muted">{tx('To upgrade without stopping everyone: take one server out (the load balancer stops sending new users to it), upgrade it with Setup, bring it back, then do the next. Setup keeps the previous version, so "Setup.exe rollback" puts it back if something is wrong.')}</p>
      <p className="muted">{tx('Mode')}: {v.mode === 'farm' ? tx('several servers (web farm)') : tx('single server')} · {tx('this server')}: {v.thisServer}</p>
      <Note error={error} />
      <Table label="Web servers" heads={['Server', 'Version', 'Jobs', 'Last seen', 'State', '']} empty={v.servers.length === 0}>
        {v.servers.map((s: any) => <tr key={s.name}><td>{s.name}</td><td>{s.version}</td><td>{s.runsBackground ? tx('Background jobs') : tx('Screens')}</td><td>{nzDateTime(s.lastSeenAt)}</td>
          <td>{!s.online ? tx('Offline') : s.draining ? tx('Taken out') : tx('In service')}</td>
          <td>{manage && s.online && (s.draining ? <button className="btn btn-light btn-small" onClick={() => drain(s.name, false)}>{tx('Back in service')}</button> : <button className="btn btn-light btn-small" onClick={() => drain(s.name, true)}>{tx('Take out for upgrade')}</button>)}</td></tr>)}
      </Table>
    </section>
  );
}

// ================================================================== monitoring
function Monitoring({ manage }: { manage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [token, setToken] = useState<string | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/resilience/monitoring').then(setV).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const post = async (path: string, body: unknown = {}) => { setError(null); try { const r: any = await api(path, { method: 'POST', body: body }); load(); return r; } catch (e) { setError(errText(e)); return null; } };
  if (!v) return <Note error={error} />;
  return (
    <div className="stack">
      <Note error={error} msg={msg} />
      <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Numbers for monitoring tools')}</h2>
          {manage && <button className="btn btn-light" onClick={async () => { const r = await post('/api/resilience/monitoring/token'); if (r) setToken(r.token); }}>{tx(v.tokenSet ? 'Make a new monitoring token' : 'Make a monitoring token')}</button>}</div>
        <p className="muted">{tx('Monitoring tools (Prometheus, Zabbix, PRTG…) read /metrics with the token, from inside the hospital network only. BrightPAS does not send to OpenTelemetry collectors.')}</p>
        {token && <div className="warn-box" role="status"><strong>{tx('Copy this token now – it is not shown again')}:</strong> <code>{token}</code></div>}
        <Table label="Current numbers" heads={['Number', 'Value', 'Meaning']} empty={v.metrics.length === 0}>
          {v.metrics.map((m: any) => <tr key={m.name}><td><code>{m.name}</code></td><td>{m.value}</td><td>{m.help}</td></tr>)}
        </Table>
      </section>
      <section className="card stack">
        <div className="row"><h2 className="grow">{tx('Alert rules')}</h2>
          {manage && <button className="btn btn-light" onClick={async () => { const r = await post('/api/resilience/monitoring/rules/suggested'); if (r) setMsg(`${r.added} ${tx('rules added.')}`); }}>{tx('Load the suggested rules')}</button>}
          {manage && <button className="btn btn-light" onClick={() => setEdit({ name: '', metric: v.known[1], op: '>', threshold: 0, severity: 'Warning', isActive: true })}>{tx('Add rule')}</button>}
          {manage && <button className="btn btn-light" onClick={async () => { const r = await post('/api/resilience/monitoring/check'); if (r) setMsg(tx('Checked now.')); }}>{tx('Check now')}</button>}
          <ExportButton label={tx('Prometheus rules file')} path="/api/resilience/monitoring/rules-file" body={{}} />
        </div>
        <p className="muted">{tx('Checked every 5 minutes. Firing alerts show on System health and are written to the audit log.')}</p>
        <Table label="Alert rules" heads={['Rule', 'Number', 'When', 'Severity', 'Last value', 'State']} empty={v.rules.length === 0}>
          {v.rules.map((r: any) => <tr key={r.id} className={r.isActive ? '' : 'muted'}><td>{manage ? <button className="link" onClick={() => setEdit({ ...r })}>{r.name}</button> : r.name}</td><td><code>{r.metric}</code></td><td>{r.op} {r.threshold}</td>
            <td>{tx(r.severity)}</td><td>{r.lastValue ?? ''}</td><td>{!r.isActive ? tx('Off') : r.firingSince ? <span className="pill red">{tx('Firing since')} {nzDateTime(r.firingSince)}</span> : r.checkedAt ? tx('OK') : tx('Not checked yet')}</td></tr>)}
        </Table>
      </section>
      {edit && (
        <Modal title={tx(edit.id ? 'Change alert rule' : 'Add alert rule')} onClose={() => setEdit(null)}>
          <div className="stack">
            <Note error={error} />
            <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
            <label>{tx('Number')}<select value={edit.metric} onChange={(e) => setEdit({ ...edit, metric: e.target.value })}>{v.known.map((k: string) => <option key={k} value={k}>{k}</option>)}</select></label>
            <label>{tx('Alert when it is')}<select value={edit.op} onChange={(e) => setEdit({ ...edit, op: e.target.value })}><option value=">">{tx('above')}</option><option value="<">{tx('below')}</option></select></label>
            <label>{tx('Threshold')}<input type="number" value={edit.threshold} onChange={(e) => setEdit({ ...edit, threshold: e.target.value })} /></label>
            <label>{tx('Severity')}<select value={edit.severity} onChange={(e) => setEdit({ ...edit, severity: e.target.value })}><option>Warning</option><option>Critical</option></select></label>
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{tx('In use')}</label>
            <Buttons ok={async () => { const r = await post('/api/resilience/monitoring/rules', { ...edit, threshold: Number(edit.threshold) }); if (r) setEdit(null); }} label="Save" onClose={() => setEdit(null)} />
          </div>
        </Modal>
      )}
    </div>
  );
}
