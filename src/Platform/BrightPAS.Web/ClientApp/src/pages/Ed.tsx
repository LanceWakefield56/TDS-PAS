import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

type Meta = { scaleName: string; targets: number[]; stayTargetHours: number; bays: string[]; modes: string[]; outcomes: string[]; triageWithinMinutes: number };
type Row = {
  id: string; number: string; patientId: string; patient: string; nhi: string | null; age: number | null; arrivedAt: string; arrivalMode: string;
  complaint: string; category: number | null; status: string; bay: string | null; clinician: string | null; seenAt: string | null; referredTo: string | null;
  minutesInEd: number; minutesToSee: number | null; triageOverdue: boolean; waitOverTarget: boolean; stayOverTarget: boolean;
};
type Stats = { from: string; to: string; attendances: number; departed: number; withinStayTarget: number; stayPercent: number; leftWithoutBeingSeen: number; admitted: number; medianMinutes: number | null; categories: { category: number; patients: number; seenInTime: number; percent: number }[] };

const modeLabel: Record<string, string> = { WalkIn: 'Walk-in', Ambulance: 'Ambulance', Helicopter: 'Helicopter', Police: 'Police', Referral: 'Referral (GP or other)', Other: 'Other' };
const outcomeLabel: Record<string, string> = { Discharged: 'Discharged home', Admitted: 'Admitted', Transferred: 'Transferred to another hospital', LeftWithoutBeingSeen: 'Left without being seen', LeftAgainstAdvice: 'Left against advice', Died: 'Died' };
const statusLabel: Record<string, string> = { Waiting: 'Waiting', InTreatment: 'In treatment', AwaitingBed: 'Awaiting bed', Departed: 'Departed' };
const hm = (m: number) => `${Math.floor(m / 60)}h ${String(m % 60).padStart(2, '0')}m`;

/** Emergency department (0.54.0, ADR 0071): the board, arrivals, triage, bays, seen by, decision to admit, departure, figures and settings. */
export default function Ed() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['board', 'Board'], ['figures', 'Figures']];
  if (can(Perm.EdManage)) tabs.push(['settings', 'Settings']);
  const tab = params.get('tab') ?? 'board';
  const current = tabs.some(([k]) => k === tab) ? tab : 'board';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/ed/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Emergency department')}</h1><p className="muted">{tx('Who is in the department, their triage category, where they are and how long they have waited. BrightPAS shows the targets – clinicians decide.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'board' && <Board meta={meta} />}
      {current === 'figures' && <Figures />}
      {meta && current === 'settings' && <Settings meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

function Board({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const write = can(Perm.EdWrite);
  const [rows, setRows] = useState<Row[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [arrive, setArrive] = useState(false);
  const [act, setAct] = useState<{ row: Row; kind: 'triage' | 'assign' | 'seen' | 'admit' | 'depart' } | null>(null);
  const load = useCallback(() => { api<Row[]>('/api/ed/board').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(() => { load(); const t = window.setInterval(load, 60000); return () => window.clearInterval(t); }, [load]);
  const waiting = rows?.filter((r) => r.status === 'Waiting').length ?? 0;
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('In the department now')}{rows ? ` (${rows.length})` : ''}</h2>
        <div className="row">
          {rows && <span className="muted">{waiting}{' '}{tx('waiting to be seen')}</span>}
          <button className="btn btn-light btn-small" onClick={load}>{tx('Refresh')}</button>
          {(can(Perm.EdArrive) || write) && <button className="btn" onClick={() => setArrive(true)}>{tx('Book in a patient')}</button>}
        </div>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('Nobody in the department.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Emergency department board')}>
          <table className="results">
            <thead><tr><th>{tx('Cat.')}</th><th>{tx('Patient')}</th><th>{tx('Arrived')}</th><th>{tx('Complaint')}</th><th>{tx('Bay')}</th><th>{tx('Seen by')}</th><th>{tx('Status')}</th><th>{tx('Time in ED')}</th>{write && <th>{tx('Actions')}</th>}</tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.id} className={r.triageOverdue || r.waitOverTarget || r.stayOverTarget ? 'row-warn' : ''}>
                <td>{r.category ? <strong>{r.category}</strong> : <span className="badge warn">{tx('Not triaged')}</span>}</td>
                <td><strong>{r.patient}</strong><div className="small muted">{r.number} · {r.nhi ?? tx('no NHI')}{r.age !== null ? ` · ${r.age}` : ''}</div></td>
                <td>{nzDateTime(r.arrivedAt)}<div className="small muted">{tx(modeLabel[r.arrivalMode] ?? r.arrivalMode)}</div></td>
                <td>{r.complaint}</td>
                <td>{r.bay ?? '—'}</td>
                <td>{r.clinician ?? '—'}{r.minutesToSee !== null && <div className="small muted">{tx('after')}{' '}{hm(r.minutesToSee)}</div>}</td>
                <td>{tx(statusLabel[r.status] ?? r.status)}{r.referredTo && <div className="small muted">{r.referredTo}</div>}
                  {r.triageOverdue && <div className="small">{tx('Triage overdue')}</div>}
                  {r.waitOverTarget && <div className="small">{tx('Waiting longer than the category target')}</div>}</td>
                <td>{hm(r.minutesInEd)}{r.stayOverTarget && <div className="small">{tx('Over the stay target')}</div>}</td>
                {write && <td className="actions">
                  <button className="btn btn-link" onClick={() => setAct({ row: r, kind: 'triage' })}>{tx('Triage')}</button>
                  <button className="btn btn-link" onClick={() => setAct({ row: r, kind: 'assign' })}>{tx('Bay')}</button>
                  {!r.seenAt && <button className="btn btn-link" onClick={() => setAct({ row: r, kind: 'seen' })}>{tx('Seen')}</button>}
                  {r.status !== 'AwaitingBed' && <button className="btn btn-link" onClick={() => setAct({ row: r, kind: 'admit' })}>{tx('Admit')}</button>}
                  <button className="btn btn-link" onClick={() => setAct({ row: r, kind: 'depart' })}>{tx('Depart')}</button>
                </td>}
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {arrive && <Arrive meta={meta} onClose={() => setArrive(false)} onDone={() => { setArrive(false); load(); }} />}
      {act && <Action meta={meta} row={act.row} kind={act.kind} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </section>
  );
}

function Arrive({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [mode, setMode] = useState('WalkIn');
  const [complaint, setComplaint] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/ed/arrive', { body: { patientId: patient.id, mode, complaint } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Book in a patient')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Arrived by')}<select value={mode} onChange={(e) => setMode(e.target.value)}>{meta.modes.map((m) => <option key={m} value={m}>{tx(modeLabel[m] ?? m)}</option>)}</select></label>
      <label>{tx('Presenting complaint')}<input value={complaint} onChange={(e) => setComplaint(e.target.value)} maxLength={200} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Book in')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Action({ meta, row, kind, onClose, onDone }: { meta: Meta; row: Row; kind: 'triage' | 'assign' | 'seen' | 'admit' | 'depart'; onClose: () => void; onDone: () => void }) {
  const [category, setCategory] = useState(String(row.category ?? ''));
  const [note, setNote] = useState('');
  const [bay, setBay] = useState(row.bay ?? '');
  const [clinician, setClinician] = useState(row.clinician ?? '');
  const [referredTo, setReferredTo] = useState(row.referredTo ?? '');
  const [outcome, setOutcome] = useState(row.status === 'AwaitingBed' ? 'Admitted' : 'Discharged');
  const [error, setError] = useState<string | null>(null);
  const titles = { triage: 'Triage', assign: 'Bay and clinician', seen: 'Seen by a clinician', admit: 'Decision to admit', depart: 'Leaves the department' };
  const save = async () => {
    setError(null);
    try {
      if (kind === 'triage') await api(`/api/ed/${row.id}/triage`, { body: { category: Number(category), note } });
      if (kind === 'assign') await api(`/api/ed/${row.id}/assign`, { body: { bay: bay || null, clinician: clinician || null } });
      if (kind === 'seen') await api(`/api/ed/${row.id}/seen`, { body: { clinician } });
      if (kind === 'admit') await api(`/api/ed/${row.id}/admit`, { body: { referredTo } });
      if (kind === 'depart') await api(`/api/ed/${row.id}/depart`, { body: { outcome, note, referredTo: referredTo || null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx(titles[kind])} – ${row.patient}`} onClose={onClose}>
      {kind === 'triage' && <>
        <label>{tx('Triage category')} ({meta.scaleName})<select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="">{tx('Choose…')}</option>
          {[1, 2, 3, 4, 5].map((c) => <option key={c} value={c}>{c} – {tx('seen within')} {meta.targets[c - 1] === 0 ? tx('immediately') : `${meta.targets[c - 1]} ${tx('minutes')}`}</option>)}
        </select></label>
        <label>{tx('Triage note')}<textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={1000} /></label>
      </>}
      {kind === 'assign' && <>
        <label>{tx('Bay')}<select value={bay} onChange={(e) => setBay(e.target.value)}><option value="">{tx('None')}</option>{meta.bays.map((b) => <option key={b} value={b}>{b}</option>)}</select></label>
        <label>{tx('Clinician')}<input value={clinician} onChange={(e) => setClinician(e.target.value)} maxLength={100} /></label>
      </>}
      {kind === 'seen' && <label>{tx('Seen by')}<input value={clinician} onChange={(e) => setClinician(e.target.value)} maxLength={100} /></label>}
      {kind === 'admit' && <label>{tx('Admitting team or ward')}<input value={referredTo} onChange={(e) => setReferredTo(e.target.value)} maxLength={100} /></label>}
      {kind === 'depart' && <>
        <label>{tx('Outcome')}<select value={outcome} onChange={(e) => setOutcome(e.target.value)}>{meta.outcomes.map((o) => <option key={o} value={o}>{tx(outcomeLabel[o] ?? o)}</option>)}</select></label>
        {(outcome === 'Admitted' || outcome === 'Transferred') && <label>{tx('To (ward, team or hospital)')}<input value={referredTo} onChange={(e) => setReferredTo(e.target.value)} maxLength={100} /></label>}
        <label>{tx('Note')}<textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={1000} /></label>
      </>}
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
  useEffect(() => { setError(null); api<Stats>(`/api/ed/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.attendances}{' '}{tx('attendances')} · {stats.departed}{' '}{tx('left the department')} · {stats.stayPercent}%{' '}{tx('within the stay target')} · {stats.admitted}{' '}{tx('admitted')} · {stats.leftWithoutBeingSeen}{' '}{tx('left without being seen')}{stats.medianMinutes !== null ? ` · ${tx('median stay')} ${hm(stats.medianMinutes)}` : ''}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Seen in time by triage category')}>
          <table className="results">
            <thead><tr><th>{tx('Category')}</th><th>{tx('Patients')}</th><th>{tx('Seen in time')}</th><th>%</th></tr></thead>
            <tbody>{stats.categories.map((c) => <tr key={c.category}><td>{c.category}</td><td>{c.patients}</td><td>{c.seenInTime}</td><td>{c.percent}%</td></tr>)}</tbody>
          </table>
        </div>
      </>}
    </section>
  );
}

function Settings({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [scale, setScale] = useState(meta.scaleName);
  const [targets, setTargets] = useState(meta.targets.join(', '));
  const [stay, setStay] = useState(String(meta.stayTargetHours));
  const [bays, setBays] = useState(meta.bays.join(', '));
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null); setMsg(null);
    try {
      await api('/api/ed/settings', { method: 'PUT', body: { scaleName: scale, targetMinutes: targets.split(',').map((t) => Number(t.trim())), stayTargetHours: Number(stay), bays } });
      setMsg(tx('Saved.')); onSaved();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <label>{tx('Triage scale')}<input value={scale} onChange={(e) => setScale(e.target.value)} maxLength={100} /></label>
      <label>{tx('Longest wait to be seen, minutes, for categories 1 to 5 (comma separated)')}<input value={targets} onChange={(e) => setTargets(e.target.value)} /></label>
      <label>{tx('Time-in-department target, hours')}<input type="number" min={1} max={24} value={stay} onChange={(e) => setStay(e.target.value)} /></label>
      <label>{tx('Bays and areas (comma separated)')}<textarea value={bays} onChange={(e) => setBays(e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save settings')}</button></div>
    </section>
  );
}
