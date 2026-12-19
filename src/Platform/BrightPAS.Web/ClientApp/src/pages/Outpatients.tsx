import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, formatDate, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type ClinicMeta = { id: string; code: string; name: string; specialty: string; defaultMode: string };
type Meta = { clinics: ClinicMeta[]; modes: string[]; kinds: string[]; outcomes: string[]; videoReady: boolean };
type Appt = { id: string; number: string; patientId: string; patient: string; nhi: string | null; age: number | null; startsAt: string; minutes: number; kind: string; mode: string; status: string; reason: string | null; arrivedAt: string | null; waitingMinutes: number | null; outcome: string | null; followUpWeeks: number | null; hasVideoLink: boolean };
type Session = { id: string; clinicId: string; clinic: string; specialty: string; clinician: string | null; location: string | null; date: string; start: string; end: string; status: string; cancelReason: string | null; booked: number; freeSlots: number; appointments: Appt[] };
type Due = { appointmentId: string; patientId: string; patient: string; nhi: string | null; clinic: string; lastSeen: string; due: string; overdue: boolean };
type Stats = { booked: number; attended: number; didNotAttend: number; dnaPercent: number; cancelled: number; new: number; followUp: number; video: number; phone: number; inPerson: number; medianWaitMinutes: number | null; byOutcome: { key: string; value: number }[] };
type Clinic = { id: string; code: string; name: string; specialty: string; clinician: string | null; location: string | null; siteId: string | null; defaultMode: string; newMinutes: number; followUpMinutes: number; isActive: boolean };

const modeLabel: Record<string, string> = { InPerson: 'In person', Video: 'Video', Phone: 'Phone' };
const kindLabel: Record<string, string> = { New: 'New', FollowUp: 'Follow-up', Procedure: 'Procedure' };
const statusLabel: Record<string, string> = { Booked: 'Booked', Arrived: 'Arrived', InConsult: 'With clinician', Completed: 'Done', DidNotAttend: 'Did not attend', Cancelled: 'Cancelled' };
const outcomeLabel: Record<string, string> = { Discharged: 'Discharged back to GP', FollowUp: 'Follow-up', AddedToWaitingList: 'Added to waiting list', AdmissionRequested: 'Admission (bed requested)', ReferredOn: 'Referred on' };
const time = (iso: string) => new Date(iso).toLocaleTimeString(uiLocale(), { hour: '2-digit', minute: '2-digit', hour12: false, timeZone: orgZone() });
const hhmm = (t: string) => t.slice(0, 5);

/** Outpatients and telehealth (0.56.0, ADR 0073): clinic day, booking, arrivals, video and phone visits, outcomes, follow-ups due, figures, clinics and settings. */
export default function Outpatients() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['day', 'Clinic day'], ['followups', 'Follow-ups due'], ['figures', 'Figures']];
  if (can(Perm.OpdManage)) tabs.push(['clinics', 'Clinics and sessions'], ['settings', 'Settings']);
  const tab = params.get('tab') ?? 'day';
  const current = tabs.some(([k]) => k === tab) ? tab : 'day';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/outpatients/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Outpatient clinics')}</h1><p className="muted">{tx('Clinic sessions and appointments – in person, by video or by phone – arrivals, outcomes and follow-ups that are due.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'day' && <Day meta={meta} />}
      {current === 'followups' && <FollowUps />}
      {current === 'figures' && <Figures />}
      {current === 'clinics' && <Clinics onSaved={loadMeta} />}
      {current === 'settings' && <Settings />}
    </div>
  );
}

type Act = { kind: 'outcome' | 'cancel'; appt: Appt } | { kind: 'video'; appt: Appt; link: string } | { kind: 'cancelSession'; session: Session };

function Day({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const book = can(Perm.OpdBook) || can(Perm.OpdManage);
  const clinical = can(Perm.OpdClinical);
  const [date, setDate] = useState(todayIso());
  const [clinic, setClinic] = useState('');
  const [rows, setRows] = useState<Session[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [booking, setBooking] = useState<Session | null>(null);
  const [act, setAct] = useState<Act | null>(null);
  const load = useCallback(() => { setError(null); api<Session[]>(`/api/outpatients/day?date=${date}${clinic ? `&clinic=${clinic}` : ''}`).then(setRows).catch((e) => setError(errText(e))); }, [date, clinic]);
  useEffect(load, [load]);
  const post = async (a: Appt, what: string) => {
    setError(null);
    try { await api(`/api/outpatients/appointments/${a.id}/${what}`, { body: {} }); load(); } catch (e) { setError(errText(e)); }
  };
  const video = async (a: Appt) => {
    setError(null);
    try { const r = await api<{ link: string }>(`/api/outpatients/appointments/${a.id}/video`); setAct({ kind: 'video', appt: a, link: r.link }); } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row">
          <label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
          <button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, -1))}>{tx('Previous day')}</button>
          <button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, 1))}>{tx('Next day')}</button>
          <label>{tx('Clinic')}<select value={clinic} onChange={(e) => setClinic(e.target.value)}><option value="">{tx('All clinics')}</option>{meta.clinics.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
        </div>
        {!meta.videoReady && <p className="small muted">{tx('Video visits can be booked, but no video link is shown until your video service is set in Settings.')}</p>}
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && rows.length === 0 && <p className="muted">{tx('No clinic sessions on this day.')}</p>}
      {rows?.map((s) => (
        <section key={s.id} className="card stack">
          <div className="row-between">
            <div><h2>{s.clinic} · {hhmm(s.start)}–{hhmm(s.end)}</h2><p className="small muted">{s.specialty}{s.clinician ? ` · ${s.clinician}` : ''}{s.location ? ` · ${s.location}` : ''}</p></div>
            <div className="row">
              {s.status === 'Cancelled' ? <span className="badge off">{tx('Cancelled')}: {s.cancelReason}</span> : <span className="badge">{s.booked}{' '}{tx('booked')} · {s.freeSlots}{' '}{tx('free')}</span>}
              {s.status === 'Open' && book && <button className="btn" onClick={() => setBooking(s)}>{tx('Book appointment')}</button>}
              {s.status === 'Open' && can(Perm.OpdManage) && <button className="btn btn-light btn-small" onClick={() => setAct({ kind: 'cancelSession', session: s })}>{tx('Cancel session')}</button>}
            </div>
          </div>
          {s.appointments.length > 0 && (
            <div className="table-scroll" tabIndex={0} role="region" aria-label={`${tx('Appointments')} ${s.clinic} ${hhmm(s.start)}`}>
              <table className="results">
                <thead><tr><th>{tx('Time')}</th><th>{tx('Patient')}</th><th>{tx('Visit')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
                <tbody>{s.appointments.map((a) => (
                  <tr key={a.id} className={a.waitingMinutes !== null && a.waitingMinutes > 30 ? 'row-warn' : ''}>
                    <td>{time(a.startsAt)}<div className="small muted">{a.minutes} {tx('min')}</div></td>
                    <td><strong>{a.patient}</strong><div className="small muted">{a.number} · {a.nhi ?? tx('no NHI')}{a.age !== null ? ` · ${a.age}` : ''}</div>{a.reason && <div className="small muted">{a.reason}</div>}</td>
                    <td>{tx(kindLabel[a.kind] ?? a.kind)}<div className="small muted">{tx(modeLabel[a.mode] ?? a.mode)}</div></td>
                    <td>{tx(statusLabel[a.status] ?? a.status)}{a.waitingMinutes !== null && <div className="small">{tx('waiting')}{' '}{a.waitingMinutes}{' '}{tx('min')}</div>}{a.outcome && <div className="small muted">{tx(outcomeLabel[a.outcome] ?? a.outcome)}{a.followUpWeeks ? ` – ${a.followUpWeeks} ${tx('weeks')}` : ''}</div>}</td>
                    <td className="actions">
                      {book && a.status === 'Booked' && a.mode === 'InPerson' && <button className="btn btn-link" onClick={() => post(a, 'arrive')}>{tx('Arrived')}</button>}
                      {clinical && ((a.mode === 'InPerson' && a.status === 'Arrived') || (a.mode !== 'InPerson' && a.status === 'Booked')) && <button className="btn btn-link" onClick={() => post(a, 'start')}>{tx('Start visit')}</button>}
                      {a.hasVideoLink && (a.status === 'Booked' || a.status === 'InConsult') && (book || clinical) && <button className="btn btn-link" onClick={() => video(a)}>{tx('Video link')}</button>}
                      {clinical && a.status === 'InConsult' && <button className="btn btn-link" onClick={() => setAct({ kind: 'outcome', appt: a })}>{tx('Outcome')}</button>}
                      {book && a.status === 'Booked' && <button className="btn btn-link" onClick={() => post(a, 'dna')}>{tx('Did not attend')}</button>}
                      {book && a.status === 'Booked' && <button className="btn btn-link" onClick={() => setAct({ kind: 'cancel', appt: a })}>{tx('Cancel appointment')}</button>}
                    </td>
                  </tr>
                ))}</tbody>
              </table>
            </div>
          )}
        </section>
      ))}
      {booking && <Book meta={meta} session={booking} onClose={() => setBooking(null)} onDone={() => { setBooking(null); load(); }} />}
      {act && <Action meta={meta} act={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </div>
  );
}

function Book({ meta, session, onClose, onDone }: { meta: Meta; session: Session; onClose: () => void; onDone: () => void }) {
  const clinic = meta.clinics.find((c) => c.id === session.clinicId);
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [kind, setKind] = useState('New');
  const [mode, setMode] = useState(clinic?.defaultMode ?? 'InPerson');
  const [times, setTimes] = useState<string[]>([]);
  const [at, setAt] = useState('');
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<string[]>(`/api/outpatients/sessions/${session.id}/free?kind=${kind}`).then((t) => { setTimes(t); setAt(t[0] ?? ''); }).catch((e) => setError(errText(e))); }, [session.id, kind]);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    if (!at) { setError(tx('Choose a time.')); return; }
    try { await api('/api/outpatients/appointments', { body: { sessionId: session.id, patientId: patient.id, time: at, kind, mode, reason } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Book appointment')} – ${session.clinic} ${formatDate(session.date)}`} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Visit')}<select value={kind} onChange={(e) => setKind(e.target.value)}>{meta.kinds.map((k) => <option key={k} value={k}>{tx(kindLabel[k] ?? k)}</option>)}</select></label>
      <label>{tx('How')}<select value={mode} onChange={(e) => setMode(e.target.value)}>{meta.modes.map((m) => <option key={m} value={m}>{tx(modeLabel[m] ?? m)}</option>)}</select></label>
      {times.length === 0 ? <p className="muted">{tx('No free times left in this session.')}</p> :
        <label>{tx('Time')}<select value={at} onChange={(e) => setAt(e.target.value)}>{times.map((t) => <option key={t} value={t}>{t}</option>)}</select></label>}
      <label>{tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Book')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Action({ meta, act, onClose, onDone }: { meta: Meta; act: Act; onClose: () => void; onDone: () => void }) {
  const [outcome, setOutcome] = useState('FollowUp');
  const [weeks, setWeeks] = useState('6');
  const [note, setNote] = useState('');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      if (act.kind === 'outcome') {
        const r = await api<{ bedRequest: string | null }>(`/api/outpatients/appointments/${act.appt.id}/complete`, { body: { outcome, followUpWeeks: outcome === 'FollowUp' ? Number(weeks) : null, note } });
        if (r.bedRequest) { setMsg(`${tx('Bed requested')}: ${r.bedRequest}`); return; }
      }
      if (act.kind === 'cancel') await api(`/api/outpatients/appointments/${act.appt.id}/cancel`, { body: { reason: note } });
      if (act.kind === 'cancelSession') await api(`/api/outpatients/sessions/${act.session.id}/cancel`, { body: { reason: note } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const title = act.kind === 'outcome' ? tx('Outcome') : act.kind === 'cancel' ? tx('Cancel appointment') : act.kind === 'video' ? tx('Video link') : tx('Cancel session');
  const who = act.kind === 'cancelSession' ? `${act.session.clinic} ${hhmm(act.session.start)}` : act.appt.patient;
  return (
    <Modal title={`${title} – ${who}`} onClose={onClose}>
      {act.kind === 'video' && <>
        <p>{tx('Open this link to join, and send it to the patient (for example by text or email).')}</p>
        <p><a href={act.link} target="_blank" rel="noopener noreferrer">{act.link}</a></p>
        <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
      </>}
      {act.kind === 'outcome' && <>
        <label>{tx('Outcome')}<select value={outcome} onChange={(e) => setOutcome(e.target.value)}>{meta.outcomes.map((o) => <option key={o} value={o}>{tx(outcomeLabel[o] ?? o)}</option>)}</select></label>
        {outcome === 'FollowUp' && <label>{tx('Follow up in (weeks)')}<input type="number" min={1} max={104} value={weeks} onChange={(e) => setWeeks(e.target.value)} /></label>}
        <label>{tx('Note')}<textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={1000} /></label>
      </>}
      {act.kind === 'cancelSession' && <p>{tx('Booked patients are cancelled too and need rebooking.')}</p>}
      {(act.kind === 'cancel' || act.kind === 'cancelSession') && <label>{tx('Reason')}<input value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      {msg ? <><p className="ok">{msg}</p><div className="row"><button className="btn" onClick={onDone}>{tx('Close')}</button></div></> :
        act.kind !== 'video' && <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>}
    </Modal>
  );
}

function FollowUps() {
  const [rows, setRows] = useState<Due[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Due[]>('/api/outpatients/followups').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Follow-ups due')}</h2>
      <p className="muted">{tx('Patients asked to come back who have no later appointment in the same clinic yet.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No follow-ups due.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Follow-ups due')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Clinic')}</th><th>{tx('Last seen')}</th><th>{tx('Due')}</th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.appointmentId} className={r.overdue ? 'row-warn' : ''}>
                <td><strong>{r.patient}</strong><div className="small muted">{r.nhi ?? tx('no NHI')}</div></td>
                <td>{r.clinic}</td><td>{formatDate(r.lastSeen)}</td><td>{formatDate(r.due)}{r.overdue && <div className="small">{tx('Overdue')}</div>}</td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
    </section>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -29));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/outpatients/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.booked}{' '}{tx('appointments')} · {stats.attended}{' '}{tx('attended')} · {stats.didNotAttend}{' '}{tx('did not attend')} ({stats.dnaPercent}%) · {stats.cancelled}{' '}{tx('cancelled')}</p>
        <p>{stats.new}{' '}{tx('new')} · {stats.followUp}{' '}{tx('follow-up')} · {stats.inPerson}{' '}{tx('in person')} · {stats.video}{' '}{tx('video')} · {stats.phone}{' '}{tx('phone')}{stats.medianWaitMinutes !== null ? ` · ${tx('median wait after arriving')} ${stats.medianWaitMinutes} ${tx('min')}` : ''}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Visit outcomes')}>
          <table className="results">
            <thead><tr><th>{tx('Outcome')}</th><th>{tx('Patients')}</th></tr></thead>
            <tbody>{stats.byOutcome.map((o) => <tr key={o.key}><td>{tx(outcomeLabel[o.key] ?? o.key)}</td><td>{o.value}</td></tr>)}</tbody>
          </table>
        </div>
      </>}
    </section>
  );
}

function Clinics({ onSaved }: { onSaved: () => void }) {
  const [rows, setRows] = useState<Clinic[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [edit, setEdit] = useState<Partial<Clinic> | null>(null);
  const [session, setSession] = useState<Clinic | null>(null);
  const load = useCallback(() => { api<Clinic[]>('/api/outpatients/clinics').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Clinics and sessions')}</h2><button className="btn" onClick={() => setEdit({ defaultMode: 'InPerson', newMinutes: 30, followUpMinutes: 15, isActive: true })}>{tx('Add clinic')}</button></div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No clinics yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Clinics')}>
          <table className="results">
            <thead><tr><th>{tx('Clinic')}</th><th>{tx('Specialty')}</th><th>{tx('Clinician')}</th><th>{tx('Usual visit')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((c) => (
              <tr key={c.id}>
                <td><strong>{c.code}</strong> {c.name}{!c.isActive && <span className="badge off">{tx('Closed')}</span>}<div className="small muted">{c.location ?? ''}</div></td>
                <td>{c.specialty}</td><td>{c.clinician ?? '—'}</td><td>{tx(modeLabel[c.defaultMode] ?? c.defaultMode)} · {c.newMinutes}/{c.followUpMinutes} {tx('min')}</td>
                <td className="actions"><button className="btn btn-link" onClick={() => setEdit(c)}>{tx('Edit clinic')}</button>{c.isActive && <button className="btn btn-link" onClick={() => setSession(c)}>{tx('Add session')}</button>}</td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {edit && <ClinicForm clinic={edit} onClose={() => setEdit(null)} onDone={() => { setEdit(null); load(); onSaved(); }} />}
      {session && <SessionForm clinic={session} onClose={() => setSession(null)} onDone={() => setSession(null)} />}
    </section>
  );
}

function ClinicForm({ clinic, onClose, onDone }: { clinic: Partial<Clinic>; onClose: () => void; onDone: () => void }) {
  const [c, setC] = useState(clinic);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/outpatients/clinics', { body: { id: c.id ?? null, code: c.code ?? '', name: c.name ?? '', specialty: c.specialty ?? '', clinician: c.clinician ?? null, location: c.location ?? null, siteId: c.siteId ?? null, defaultMode: c.defaultMode ?? 'InPerson', newMinutes: Number(c.newMinutes ?? 30), followUpMinutes: Number(c.followUpMinutes ?? 15), isActive: c.isActive ?? true } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={c.id ? tx('Edit clinic') : tx('Add clinic')} onClose={onClose}>
      <label>{tx('Code')}<input value={c.code ?? ''} onChange={(e) => setC((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
      <label>{tx('Name')}<input value={c.name ?? ''} onChange={(e) => setC((x) => ({ ...x, name: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Specialty')}<input value={c.specialty ?? ''} onChange={(e) => setC((x) => ({ ...x, specialty: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Clinician')}<input value={c.clinician ?? ''} onChange={(e) => setC((x) => ({ ...x, clinician: e.target.value }))} maxLength={150} /></label>
      <label>{tx('Place')}<input value={c.location ?? ''} onChange={(e) => setC((x) => ({ ...x, location: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Usual visit')}<select value={c.defaultMode ?? 'InPerson'} onChange={(e) => setC((x) => ({ ...x, defaultMode: e.target.value }))}>{Object.keys(modeLabel).map((m) => <option key={m} value={m}>{tx(modeLabel[m])}</option>)}</select></label>
      <div className="row">
        <label>{tx('New visit (minutes)')}<input type="number" min={5} max={240} value={c.newMinutes ?? 30} onChange={(e) => setC((x) => ({ ...x, newMinutes: Number(e.target.value) }))} /></label>
        <label>{tx('Follow-up (minutes)')}<input type="number" min={5} max={240} value={c.followUpMinutes ?? 15} onChange={(e) => setC((x) => ({ ...x, followUpMinutes: Number(e.target.value) }))} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={c.isActive ?? true} onChange={(e) => setC((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('Open')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save clinic')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function SessionForm({ clinic, onClose, onDone }: { clinic: Clinic; onClose: () => void; onDone: () => void }) {
  const [date, setDate] = useState(todayIso());
  const [start, setStart] = useState('09:00');
  const [end, setEnd] = useState('12:00');
  const [clinician, setClinician] = useState(clinic.clinician ?? '');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/outpatients/sessions', { body: { clinicId: clinic.id, date, start, end, clinician } }); setMsg(`${tx('Session added for')} ${formatDate(date)}.`); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Add session')} – ${clinic.name}`} onClose={onClose}>
      <label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
      <div className="row">
        <label>{tx('Starts')}<input type="time" value={start} onChange={(e) => setStart(e.target.value)} /></label>
        <label>{tx('Ends')}<input type="time" value={end} onChange={(e) => setEnd(e.target.value)} /></label>
      </div>
      <label>{tx('Clinician')}<input value={clinician} onChange={(e) => setClinician(e.target.value)} maxLength={150} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save session')}</button><button className="btn btn-light" onClick={onDone}>{tx('Close')}</button></div>
    </Modal>
  );
}

function Settings() {
  const [video, setVideo] = useState('');
  const [days, setDays] = useState('28');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<{ videoUrlTemplate: string | null; followUpLookAheadDays: number }>('/api/outpatients/settings').then((s) => { setVideo(s.videoUrlTemplate ?? ''); setDays(String(s.followUpLookAheadDays)); }).catch((e) => setError(errText(e))); }, []);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/outpatients/settings', { method: 'PUT', body: { videoUrlTemplate: video, followUpLookAheadDays: Number(days) } }); setMsg(tx('Saved.')); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <label>{tx('Video service link, with {room} where the room name goes')}<input value={video} onChange={(e) => setVideo(e.target.value)} placeholder="https://video.example.org/{room}" maxLength={300} /></label>
      <p className="small muted">{tx('BrightPAS makes a new random room name for each video visit and puts it into this link. Use your organisation’s own video service (for example Teams, Zoom or Jitsi). Leave empty if you do not use video visits yet.')}</p>
      <label>{tx('Show follow-ups due within (days)')}<input type="number" min={1} max={365} value={days} onChange={(e) => setDays(e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save outpatient settings')}</button></div>
    </section>
  );
}
