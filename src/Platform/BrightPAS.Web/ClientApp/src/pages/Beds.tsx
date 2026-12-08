import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

type Meta = { sources: string[]; destinations: string[]; states: string[]; requestWaitHours: number; occupancyWarnPercent: number };
type Occupant = { admissionId: string; number: string; patientId: string; patient: string; nhi: string | null; age: number | null; specialty: string; consultant: string | null; admittedAt: string; days: number; expectedDischarge: string | null; dueToday: boolean; pastExpected: boolean };
type BedRow = { id: string; code: string; features: string | null; state: string; closedReason: string | null; stateSince: string | null; patient: Occupant | null };
type WardRow = { id: string; code: string; name: string; specialty: string | null; beds: number; occupied: number; free: number; cleaning: number; closed: number; occupancyPercent: number; busy: boolean; bedList: BedRow[] };
type RequestRow = { id: string; number: string; patientId: string; patient: string; nhi: string | null; source: string; specialty: string; consultant: string | null; reason: string | null; needs: string | null; requestedAt: string; waitMinutes: number; overdue: boolean; edAttendanceId: string | null };
type Board = { wards: WardRow[]; requests: RequestRow[]; beds: number; occupied: number; free: number; occupancyPercent: number; dueOutToday: number };
type Stats = { admissions: number; discharges: number; averageStayDays: number | null; medianWaitMinutes: number | null; dischargedBeforeEleven: number; bedDaysUsed: number; bedDaysAvailable: number; occupancyPercent: number; byDestination: { key: string; value: number }[] };
type Ward = { id: string; code: string; name: string; specialty: string | null; siteId: string | null; isActive: boolean; sortOrder: number };
type Bed = { id: string; wardId: string; code: string; features: string | null; isActive: boolean; sortOrder: number };

const sourceLabel: Record<string, string> = { Emergency: 'Emergency department', Elective: 'Planned (elective)', Theatre: 'From theatre', Clinic: 'From a clinic', Transfer: 'Transfer from another hospital', Direct: 'Direct (GP or other)' };
const destLabel: Record<string, string> = { Home: 'Home', OtherHospital: 'Another hospital', CareFacility: 'Rest home or care facility', Hospice: 'Hospice', SelfDischarge: 'Self-discharge (against advice)', Died: 'Died', Other: 'Other' };
const stateLabel: Record<string, string> = { Available: 'Free', Occupied: 'Occupied', Cleaning: 'Being cleaned', Closed: 'Closed' };
const hm = (m: number) => m >= 1440 ? `${Math.floor(m / 1440)}d ${Math.floor((m % 1440) / 60)}h` : `${Math.floor(m / 60)}h ${String(m % 60).padStart(2, '0')}m`;

/** Bed management and admissions (0.55.0, ADR 0072): bed board, bed requests, admit / move / discharge, wards and beds, figures and settings. */
export default function Beds() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['board', 'Bed board'], ['figures', 'Figures']];
  if (can(Perm.BedsManage)) tabs.push(['wards', 'Wards and beds'], ['settings', 'Settings']);
  const tab = params.get('tab') ?? 'board';
  const current = tabs.some(([k]) => k === tab) ? tab : 'board';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/beds/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Beds & admissions')}</h1><p className="muted">{tx('Every ward and bed, who is in each, who is waiting for a bed, and who is due to go home. BrightPAS shows the beds – the bed manager decides who goes where.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'board' && <BoardView meta={meta} />}
      {current === 'figures' && <Figures />}
      {current === 'wards' && <Wards />}
      {meta && current === 'settings' && <Settings meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

type Act = { kind: 'admit'; req: RequestRow } | { kind: 'cancel'; req: RequestRow } | { kind: 'move' | 'expected' | 'discharge'; bed: BedRow } | { kind: 'close'; bed: BedRow };

function BoardView({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const write = can(Perm.BedsWrite);
  const [board, setBoard] = useState<Board | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [ask, setAsk] = useState(false);
  const [act, setAct] = useState<Act | null>(null);
  const load = useCallback(() => { api<Board>('/api/beds/board').then(setBoard).catch((e) => setError(errText(e))); }, []);
  useEffect(() => { load(); const t = window.setInterval(load, 60000); return () => window.clearInterval(t); }, [load]);
  const state = async (bed: BedRow, s: string) => {
    setError(null);
    try { await api(`/api/beds/beds/${bed.id}/state`, { body: { state: s, reason: null } }); load(); } catch (e) { setError(errText(e)); }
  };
  const freeBeds = board ? board.wards.flatMap((w) => w.bedList.filter((b) => b.state === 'Available').map((b) => ({ id: b.id, label: `${w.name} – ${b.code}${b.features ? ` (${b.features})` : ''}` }))) : [];
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <div className="row-between">
          {board ? <p><strong>{board.occupied}</strong>{' '}{tx('of')}{' '}{board.beds}{' '}{tx('beds occupied')} ({board.occupancyPercent}%) · {board.free}{' '}{tx('free')} · {board.dueOutToday}{' '}{tx('due home today')} · {board.requests.length}{' '}{tx('waiting for a bed')}</p> : <p>{tx('Loading…')}</p>}
          <div className="row">
            <button className="btn btn-light btn-small" onClick={load}>{tx('Refresh')}</button>
            {(can(Perm.BedsRequest) || write) && <button className="btn" onClick={() => setAsk(true)}>{tx('Ask for a bed')}</button>}
          </div>
        </div>
      </section>
      {board && <section className="card stack">
        <h2>{tx('Waiting for a bed')}</h2>
        {board.requests.length === 0 ? <p className="muted">{tx('Nobody is waiting for a bed.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Patients waiting for a bed')}>
            <table className="results">
              <thead><tr><th>{tx('Patient')}</th><th>{tx('From')}</th><th>{tx('Specialty')}</th><th>{tx('Needs')}</th><th>{tx('Waiting')}</th>{write && <th>{tx('Actions')}</th>}</tr></thead>
              <tbody>{board.requests.map((r) => (
                <tr key={r.id} className={r.overdue ? 'row-warn' : ''}>
                  <td><strong>{r.patient}</strong><div className="small muted">{r.number} · {r.nhi ?? tx('no NHI')}</div></td>
                  <td>{tx(sourceLabel[r.source] ?? r.source)}</td>
                  <td>{r.specialty}{r.consultant && <div className="small muted">{r.consultant}</div>}{r.reason && <div className="small muted">{r.reason}</div>}</td>
                  <td>{r.needs ?? '—'}</td>
                  <td>{hm(r.waitMinutes)}{r.overdue && <div className="small">{tx('Longer than')}{' '}{meta.requestWaitHours}{' '}{tx('hours')}</div>}</td>
                  {write && <td className="actions">
                    <button className="btn btn-link" onClick={() => setAct({ kind: 'admit', req: r })}>{tx('Place in bed')}</button>
                    <button className="btn btn-link" onClick={() => setAct({ kind: 'cancel', req: r })}>{tx('Cancel request')}</button>
                  </td>}
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
      </section>}
      {board?.wards.map((w) => (
        <section key={w.id} className="card stack">
          <div className="row-between">
            <h2>{w.name}{w.specialty ? ` · ${w.specialty}` : ''}</h2>
            <span className={w.busy ? 'badge warn' : 'badge'}>{w.occupied}/{w.beds - w.closed} · {w.occupancyPercent}%</span>
          </div>
          <div className="table-scroll" tabIndex={0} role="region" aria-label={`${tx('Beds on')} ${w.name}`}>
            <table className="results">
              <thead><tr><th>{tx('Bed')}</th><th>{tx('State')}</th><th>{tx('Patient')}</th><th>{tx('Specialty')}</th><th>{tx('Admitted')}</th><th>{tx('Expected home')}</th>{write && <th>{tx('Actions')}</th>}</tr></thead>
              <tbody>{w.bedList.map((b) => (
                <tr key={b.id} className={b.patient?.pastExpected ? 'row-warn' : ''}>
                  <td><strong>{b.code}</strong>{b.features && <div className="small muted">{b.features}</div>}</td>
                  <td>{tx(stateLabel[b.state] ?? b.state)}{b.closedReason && <div className="small muted">{b.closedReason}</div>}</td>
                  <td>{b.patient ? <><strong>{b.patient.patient}</strong><div className="small muted">{b.patient.number} · {b.patient.nhi ?? tx('no NHI')}{b.patient.age !== null ? ` · ${b.patient.age}` : ''}</div></> : '—'}</td>
                  <td>{b.patient ? <>{b.patient.specialty}{b.patient.consultant && <div className="small muted">{b.patient.consultant}</div>}</> : '—'}</td>
                  <td>{b.patient ? <>{nzDateTime(b.patient.admittedAt)}<div className="small muted">{tx('day')}{' '}{b.patient.days + 1}</div></> : '—'}</td>
                  <td>{b.patient?.expectedDischarge ? <>{formatDate(b.patient.expectedDischarge)}{b.patient.dueToday && <div className="small">{tx('Today')}</div>}{b.patient.pastExpected && <div className="small">{tx('Past the expected date')}</div>}</> : '—'}</td>
                  {write && <td className="actions">
                    {b.patient && <>
                      <button className="btn btn-link" onClick={() => setAct({ kind: 'move', bed: b })}>{tx('Move')}</button>
                      <button className="btn btn-link" onClick={() => setAct({ kind: 'expected', bed: b })}>{tx('Expected home')}</button>
                      <button className="btn btn-link" onClick={() => setAct({ kind: 'discharge', bed: b })}>{tx('Discharge')}</button>
                    </>}
                    {b.state === 'Cleaning' && <button className="btn btn-link" onClick={() => state(b, 'Available')}>{tx('Mark clean')}</button>}
                    {b.state === 'Available' && <button className="btn btn-link" onClick={() => setAct({ kind: 'close', bed: b })}>{tx('Close bed')}</button>}
                    {b.state === 'Closed' && <button className="btn btn-link" onClick={() => state(b, 'Available')}>{tx('Reopen bed')}</button>}
                  </td>}
                </tr>
              ))}</tbody>
            </table>
          </div>
        </section>
      ))}
      {board && board.wards.length === 0 && <p className="muted">{tx('No wards yet – add them under Wards and beds.')}</p>}
      {ask && <Ask meta={meta} freeBeds={write ? freeBeds : []} onClose={() => setAsk(false)} onDone={() => { setAsk(false); load(); }} />}
      {act && <Action meta={meta} act={act} freeBeds={freeBeds} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </div>
  );
}

function Ask({ meta, freeBeds, onClose, onDone }: { meta: Meta; freeBeds: { id: string; label: string }[]; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [source, setSource] = useState('Direct');
  const [specialty, setSpecialty] = useState('');
  const [consultant, setConsultant] = useState('');
  const [reason, setReason] = useState('');
  const [needs, setNeeds] = useState('');
  const [bedId, setBedId] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/beds/requests', { body: { patientId: patient.id, source, specialty, consultant, reason, needs, bedId: bedId || null } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Ask for a bed')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Comes from')}<select value={source} onChange={(e) => setSource(e.target.value)}>{meta.sources.map((s) => <option key={s} value={s}>{tx(sourceLabel[s] ?? s)}</option>)}</select></label>
      <label>{tx('Specialty or team')}<input value={specialty} onChange={(e) => setSpecialty(e.target.value)} maxLength={100} /></label>
      <label>{tx('Consultant')}<input value={consultant} onChange={(e) => setConsultant(e.target.value)} maxLength={150} /></label>
      <label>{tx('Reason for admission')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
      <label>{tx('Needs (e.g. single room, isolation)')}<input value={needs} onChange={(e) => setNeeds(e.target.value)} maxLength={200} /></label>
      {freeBeds.length > 0 && <label>{tx('Admit now into (optional)')}<select value={bedId} onChange={(e) => setBedId(e.target.value)}><option value="">{tx('Not yet – put on the waiting list')}</option>{freeBeds.map((b) => <option key={b.id} value={b.id}>{b.label}</option>)}</select></label>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save request')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Action({ meta, act, freeBeds, onClose, onDone }: { meta: Meta; act: Act; freeBeds: { id: string; label: string }[]; onClose: () => void; onDone: () => void }) {
  const [bedId, setBedId] = useState('');
  const [reason, setReason] = useState('');
  const [date, setDate] = useState(act.kind === 'expected' ? act.bed.patient?.expectedDischarge ?? '' : '');
  const [dest, setDest] = useState('Home');
  const [error, setError] = useState<string | null>(null);
  const who = 'req' in act ? act.req.patient : act.bed.patient?.patient ?? act.bed.code;
  const titles = { admit: 'Place in bed', cancel: 'Cancel bed request', move: 'Move to another bed', expected: 'Expected discharge date', discharge: 'Discharge', close: 'Close bed' };
  const save = async () => {
    setError(null);
    try {
      if (act.kind === 'admit') await api(`/api/beds/admissions/${act.req.id}/admit`, { body: { bedId, reason: null } });
      if (act.kind === 'cancel') await api(`/api/beds/admissions/${act.req.id}/cancel`, { body: { reason } });
      if (act.kind === 'move') await api(`/api/beds/admissions/${act.bed.patient!.admissionId}/move`, { body: { bedId, reason } });
      if (act.kind === 'expected') await api(`/api/beds/admissions/${act.bed.patient!.admissionId}/expected`, { body: { date: date || null } });
      if (act.kind === 'discharge') await api(`/api/beds/admissions/${act.bed.patient!.admissionId}/discharge`, { body: { destination: dest, note: reason } });
      if (act.kind === 'close') await api(`/api/beds/beds/${act.bed.id}/state`, { body: { state: 'Closed', reason } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx(titles[act.kind])} – ${who}`} onClose={onClose}>
      {(act.kind === 'admit' || act.kind === 'move') && (freeBeds.length === 0 ? <p className="muted">{tx('No free beds. Mark a bed clean or reopen one first.')}</p> :
        <label>{tx('Bed')}<select value={bedId} onChange={(e) => setBedId(e.target.value)}><option value="">{tx('Choose…')}</option>{freeBeds.map((b) => <option key={b.id} value={b.id}>{b.label}</option>)}</select></label>)}
      {act.kind === 'expected' && <label>{tx('Expected discharge date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>}
      {act.kind === 'discharge' && <label>{tx('Went to')}<select value={dest} onChange={(e) => setDest(e.target.value)}>{meta.destinations.map((d) => <option key={d} value={d}>{tx(destLabel[d] ?? d)}</option>)}</select></label>}
      {(act.kind === 'move' || act.kind === 'cancel' || act.kind === 'discharge' || act.kind === 'close') && <label>{act.kind === 'discharge' ? tx('Note') : tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -29));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/beds/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.admissions}{' '}{tx('admissions')} · {stats.discharges}{' '}{tx('discharges')}{stats.averageStayDays !== null ? ` · ${tx('average stay')} ${stats.averageStayDays} ${tx('days')}` : ''}{stats.medianWaitMinutes !== null ? ` · ${tx('median wait for a bed')} ${hm(stats.medianWaitMinutes)}` : ''} · {stats.dischargedBeforeEleven}{' '}{tx('home before 11 am')} · {tx('occupancy')} {stats.occupancyPercent}% ({stats.bedDaysUsed}/{stats.bedDaysAvailable}{' '}{tx('bed-days')})</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Discharges by destination')}>
          <table className="results">
            <thead><tr><th>{tx('Went to')}</th><th>{tx('Patients')}</th></tr></thead>
            <tbody>{stats.byDestination.map((d) => <tr key={d.key}><td>{tx(destLabel[d.key] ?? d.key)}</td><td>{d.value}</td></tr>)}</tbody>
          </table>
        </div>
      </>}
    </section>
  );
}

function Wards() {
  const [data, setData] = useState<{ wards: Ward[]; beds: Bed[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [ward, setWard] = useState<Partial<Ward> | null>(null);
  const [bed, setBed] = useState<Partial<Bed> | null>(null);
  const load = useCallback(() => { api<{ wards: Ward[]; beds: Bed[] }>('/api/beds/wards').then(setData).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Wards and beds')}</h2><button className="btn" onClick={() => setWard({ isActive: true, sortOrder: 0 })}>{tx('Add ward')}</button></div>
      {error && <div className="error" role="alert">{error}</div>}
      {data && (data.wards.length === 0 ? <p className="muted">{tx('No wards yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Wards and their beds')}>
          <table className="results">
            <thead><tr><th>{tx('Ward')}</th><th>{tx('Specialty')}</th><th>{tx('Beds')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{data.wards.map((w) => (
              <tr key={w.id}>
                <td><strong>{w.code}</strong> {w.name}{!w.isActive && <span className="badge off">{tx('Closed')}</span>}</td>
                <td>{w.specialty ?? '—'}</td>
                <td>{data.beds.filter((b) => b.wardId === w.id).map((b) => <button key={b.id} className="btn btn-link" onClick={() => setBed(b)}>{b.code}{b.isActive ? '' : ` (${tx('off')})`}</button>)}</td>
                <td className="actions"><button className="btn btn-link" onClick={() => setWard(w)}>{tx('Edit ward')}</button><button className="btn btn-link" onClick={() => setBed({ wardId: w.id, isActive: true, sortOrder: 0 })}>{tx('Add bed')}</button></td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {ward && <WardForm ward={ward} onClose={() => setWard(null)} onDone={() => { setWard(null); load(); }} />}
      {bed && data && <BedForm bed={bed} wards={data.wards} onClose={() => setBed(null)} onDone={() => { setBed(null); load(); }} />}
    </section>
  );
}

function WardForm({ ward, onClose, onDone }: { ward: Partial<Ward>; onClose: () => void; onDone: () => void }) {
  const [w, setW] = useState(ward);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/beds/wards', { body: { id: w.id ?? null, code: w.code ?? '', name: w.name ?? '', specialty: w.specialty ?? null, siteId: w.siteId ?? null, isActive: w.isActive ?? true, sortOrder: Number(w.sortOrder ?? 0) } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={w.id ? tx('Edit ward') : tx('Add ward')} onClose={onClose}>
      <label>{tx('Code')}<input value={w.code ?? ''} onChange={(e) => setW((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
      <label>{tx('Name')}<input value={w.name ?? ''} onChange={(e) => setW((x) => ({ ...x, name: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Specialty')}<input value={w.specialty ?? ''} onChange={(e) => setW((x) => ({ ...x, specialty: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Order on the board')}<input type="number" value={w.sortOrder ?? 0} onChange={(e) => setW((x) => ({ ...x, sortOrder: Number(e.target.value) }))} /></label>
      <label className="check"><input type="checkbox" checked={w.isActive ?? true} onChange={(e) => setW((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('Open')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save ward')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function BedForm({ bed, wards, onClose, onDone }: { bed: Partial<Bed>; wards: Ward[]; onClose: () => void; onDone: () => void }) {
  const [b, setB] = useState(bed);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/beds/beds', { body: { id: b.id ?? null, wardId: b.wardId, code: b.code ?? '', features: b.features ?? null, isActive: b.isActive ?? true, sortOrder: Number(b.sortOrder ?? 0) } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={b.id ? tx('Edit bed') : tx('Add bed')} onClose={onClose}>
      <label>{tx('Ward')}<select value={b.wardId ?? ''} onChange={(e) => setB((x) => ({ ...x, wardId: e.target.value }))}>{wards.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}</select></label>
      <label>{tx('Bed name or number')}<input value={b.code ?? ''} onChange={(e) => setB((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
      <label>{tx('Features (e.g. single room, isolation)')}<input value={b.features ?? ''} onChange={(e) => setB((x) => ({ ...x, features: e.target.value }))} maxLength={200} /></label>
      <label>{tx('Order on the board')}<input type="number" value={b.sortOrder ?? 0} onChange={(e) => setB((x) => ({ ...x, sortOrder: Number(e.target.value) }))} /></label>
      <label className="check"><input type="checkbox" checked={b.isActive ?? true} onChange={(e) => setB((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save bed')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Settings({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [wait, setWait] = useState(String(meta.requestWaitHours));
  const [busy, setBusy] = useState(String(meta.occupancyWarnPercent));
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/beds/settings', { method: 'PUT', body: { requestWaitHours: Number(wait), occupancyWarnPercent: Number(busy) } }); setMsg(tx('Saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <label>{tx('Flag a bed request waiting longer than (hours)')}<input type="number" min={1} max={72} value={wait} onChange={(e) => setWait(e.target.value)} /></label>
      <label>{tx('Show a ward as busy at (percent occupied)')}<input type="number" min={50} max={100} value={busy} onChange={(e) => setBusy(e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save bed settings')}</button></div>
    </section>
  );
}
