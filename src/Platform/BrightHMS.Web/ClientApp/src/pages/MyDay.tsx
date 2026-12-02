import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, errText, formatDate, Perm, todayIso } from '../api';
import { useSession } from '../App';

interface Booking { id: string; patientId: string; patientName: string; nhi: string | null; procedure: string; laterality: string; status: string; plannedStart: string; plannedEnd: string; isTentative: boolean; checklist: string[]; anaesthetic: string; notes: string | null; phone: string | null }
interface List { id: string; locationName: string; date: string; startTime: string; endTime: string; type: string; surgeon: string; anaesthetist: string | null; bookings: Booking[] }
interface Appt { id: string; patientName: string; nhi: string | null; startTime: string; endTime: string; kind: string; clinician: string; locationName: string | null; status: string }
interface Shift { id: string; date: string; allDay: boolean; start: string | null; end: string | null; area: string | null; rosterRole: string | null; isTentative: boolean; onLeave: boolean; note: string | null }
interface TeamShift { id: string; staffName: string; rosterRole: string | null; area: string | null; allDay: boolean; start: string | null; end: string | null; isTentative: boolean }
interface Day { date: string; detail: 'full' | 'minimal'; lists: List[]; appointments: Appt[]; me: { id: string; name: string } | null; myShifts: Shift[] | null; team: TeamShift[] | null }

const hhmm = (t: string | null) => (t ? t.slice(0, 5) : '');
const addDays = (iso: string, n: number) => { const d = new Date(iso + 'T12:00'); d.setDate(d.getDate() + n); return d.toISOString().slice(0, 10); };
const dayName = (iso: string) => new Date(iso + 'T12:00').toLocaleDateString('en-NZ', { weekday: 'short', day: 'numeric', month: 'short' });
const gone = (s: string) => s === 'Cancelled' || s === 'DidNotAttend';

/** 0.40.0 My day: phone-first view of today's lists and clinics (patient detail per role), my shifts this week and who is on today. */
export default function MyDay() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const date = params.get('date') ?? todayIso();
  const [tab, setTab] = useState<'lists' | 'shifts' | 'team'>('lists');
  const [data, setData] = useState<Day | null>(null);
  const [room, setRoom] = useState('');
  const [open, setOpen] = useState<{ list: List; b: Booking } | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setData(null); setError(null); api<Day>(`/api/theatre/myday?date=${date}`).then(setData).catch((e) => setError(errText(e))); }, [date]);
  const rooms = [...new Set([...(data?.lists ?? []).map((l) => l.locationName), ...(data?.appointments ?? []).map((a) => a.locationName ?? 'Clinic')])].sort();
  const lists = (data?.lists ?? []).filter((l) => !room || l.locationName === room);
  const appts = (data?.appointments ?? []).filter((a) => !room || (a.locationName ?? 'Clinic') === room);
  const roster = data?.team !== null && data?.team !== undefined;

  return (
    <div className="stack myday">
      <div className="row-between">
        <div className="page-head"><h1>My day</h1><p className="muted">{new Date(date + 'T12:00').toLocaleDateString('en-NZ', { weekday: 'long', day: 'numeric', month: 'long' })}</p></div>
        <div className="row">
          <button className="btn btn-light btn-small" aria-label="Previous day" onClick={() => setParams({ date: addDays(date, -1) })}>‹</button>
          <button className="btn btn-light btn-small" onClick={() => setParams({})}>Today</button>
          <button className="btn btn-light btn-small" aria-label="Next day" onClick={() => setParams({ date: addDays(date, 1) })}>›</button>
        </div>
      </div>
      {roster && (
        <div className="segmented" role="tablist" aria-label="Show">
          <button role="tab" aria-selected={tab === 'lists'} className={tab === 'lists' ? 'on' : ''} onClick={() => setTab('lists')}>Lists</button>
          <button role="tab" aria-selected={tab === 'shifts'} className={tab === 'shifts' ? 'on' : ''} onClick={() => setTab('shifts')}>My shifts</button>
          <button role="tab" aria-selected={tab === 'team'} className={tab === 'team' ? 'on' : ''} onClick={() => setTab('team')}>On today</button>
        </div>
      )}
      {error && <div className="error" role="alert">{error}</div>}
      {!data && !error && <p>Loading…</p>}

      {data && tab === 'lists' && <>
        {data.myShifts && data.myShifts.filter((s) => s.date === date).map((s) => (
          <p key={s.id} className="notice" role="status"><strong>You: {s.rosterRole ?? 'Rostered'}{s.area ? ` · ${s.area}` : ''}</strong> · {s.allDay ? 'all day' : `${hhmm(s.start)}–${hhmm(s.end)}`}{s.onLeave ? ' (on leave)' : ''}</p>
        ))}
        {data.detail === 'minimal' && <p className="small muted">Patients are shown by initials for your role. Your own lists show in full.</p>}
        {rooms.length > 1 && (
          <div className="chips" role="group" aria-label="Room">
            <button className={!room ? 'chip on' : 'chip'} aria-pressed={!room} onClick={() => setRoom('')}>All rooms</button>
            {rooms.map((r) => <button key={r} className={room === r ? 'chip on' : 'chip'} aria-pressed={room === r} onClick={() => setRoom(r)}>{r}</button>)}
          </div>
        )}
        {lists.length === 0 && appts.length === 0 && <p className="muted">Nothing booked{room ? ` in ${room}` : ''} on this day.</p>}
        {lists.map((l) => {
          const cases = l.bookings.filter((b) => !gone(b.status)).sort((a, b) => a.plannedStart.localeCompare(b.plannedStart));
          return (
            <section key={l.id} className="card day-list" aria-label={`${l.locationName} list`}>
              <div className="day-list-head">
                <h2>{l.locationName} · {l.type}</h2>
                <p className="small muted">{l.surgeon}{l.anaesthetist ? ` · Anaesthetist ${l.anaesthetist}` : ''} · {hhmm(l.startTime)}–{hhmm(l.endTime)} · {cases.length} case{cases.length === 1 ? '' : 's'}</p>
              </div>
              <ul className="case-list">
                {cases.map((b) => (
                  <li key={b.id}>
                    <button className="case-row" onClick={() => setOpen({ list: l, b })}>
                      <span className="case-time">{hhmm(b.plannedStart)}</span>
                      <span className="case-main">
                        <strong>{b.patientName}</strong> <span className="small muted">{b.nhi ?? ''}</span>
                        <span className="case-proc">{b.procedure}{b.laterality !== 'NotApplicable' ? ` (${b.laterality})` : ''}</span>
                        <span className="case-badges">
                          <span className="pill">{b.status}</span>
                          {b.isTentative && <span className="pill amber">Tentative</span>}
                          {b.checklist.length > 0 && <span className="pill green">✓ {b.checklist.length}</span>}
                        </span>
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            </section>
          );
        })}
        {appts.length > 0 && (
          <section className="card day-list" aria-label="Clinic appointments">
            <div className="day-list-head"><h2>Clinic appointments</h2></div>
            <ul className="case-list">
              {appts.sort((a, b) => a.startTime.localeCompare(b.startTime)).map((a) => (
                <li key={a.id} className="case-row static">
                  <span className="case-time">{hhmm(a.startTime)}</span>
                  <span className="case-main"><strong>{a.patientName}</strong> <span className="small muted">{a.nhi ?? ''}</span>
                    <span className="case-proc">{a.kind} · {a.clinician}{a.locationName ? ` · ${a.locationName}` : ''}</span></span>
                </li>
              ))}
            </ul>
          </section>
        )}
      </>}

      {data && tab === 'shifts' && (
        !data.me ? <p className="muted">Your account is not linked to a roster entry yet – ask the roster manager.</p> :
        <ul className="shift-list">
          {Array.from({ length: 7 }, (_, i) => addDays(date, i)).map((d) => {
            const mine = (data.myShifts ?? []).filter((s) => s.date === d);
            return (
              <li key={d} className={d === todayIso() ? 'today' : ''}>
                <span className="shift-day">{dayName(d)}</span>
                <span className="shift-what">{mine.length === 0 ? <span className="muted">Off</span> : mine.map((s) => (
                  <span key={s.id} className="block"><strong>{s.rosterRole ?? 'Shift'}{s.area ? ` · ${s.area}` : ''}</strong> {s.allDay ? 'all day' : `${hhmm(s.start)}–${hhmm(s.end)}`}
                    {s.isTentative && <span className="pill amber">Tentative</span>}{s.onLeave && <span className="pill">On leave</span>}</span>))}</span>
              </li>
            );
          })}
        </ul>
      )}
      {data && tab === 'shifts' && can(Perm.RosterView) && <p><Link to="/roster">Open the roster</Link> to ask for leave or swap a shift.</p>}

      {data && tab === 'team' && (() => {
        const team = data.team ?? [];
        const areas = [...new Set(team.map((t) => t.area ?? 'Other'))].sort();
        return team.length === 0 ? <p className="muted">No one is rostered on this day.</p> : areas.map((a) => (
          <section key={a} className="card day-list" aria-label={a}>
            <div className="day-list-head"><h2>{a}</h2></div>
            <table className="compact"><thead><tr><th scope="col">Name</th><th scope="col">Role</th><th scope="col">Hours</th></tr></thead>
              <tbody>{team.filter((t) => (t.area ?? 'Other') === a).map((t) => (
                <tr key={t.id}><td data-label="Name">{t.staffName}</td><td data-label="Role">{t.rosterRole ?? '—'}</td><td data-label="Hours">{t.allDay ? 'All day' : `${hhmm(t.start)}–${hhmm(t.end)}`}{t.isTentative ? ' (tentative)' : ''}</td></tr>
              ))}</tbody></table>
          </section>
        ));
      })()}

      {open && <CaseDetail list={open.list} first={open.b} onClose={() => setOpen(null)} />}
    </div>
  );
}

function CaseDetail({ list, first, onClose }: { list: List; first: Booking; onClose: () => void }) {
  const { can } = useSession();
  const [b, setB] = useState<Booking>(first);
  const [detail, setDetail] = useState<'full' | 'minimal' | null>(null);
  const [error, setError] = useState<string | null>(null);
  // Fetched from the server so the view is logged against the patient (when details are shown).
  useEffect(() => { api<{ booking: Booking; detail: 'full' | 'minimal' }>(`/api/theatre/bookings/${first.id}`).then((r) => { setB(r.booking); setDetail(r.detail); }).catch((x) => setError(errText(x))); }, [first.id]);
  return (
    <section className="card side-panel stack" aria-label="Case">
      <div className="row-between"><h2>{b.patientName}</h2><button className="btn btn-link" onClick={onClose}>Close</button></div>
      <p>{formatDate(list.date)} {hhmm(b.plannedStart)}–{hhmm(b.plannedEnd)} · {list.locationName}</p>
      <dl className="facts">
        <dt>Procedure</dt><dd>{b.procedure}{b.laterality !== 'NotApplicable' ? ` (${b.laterality})` : ''}</dd>
        <dt>Anaesthetic</dt><dd>{b.anaesthetic}</dd>
        <dt>Surgeon</dt><dd>{list.surgeon}</dd>
        {list.anaesthetist && <><dt>Anaesthetist</dt><dd>{list.anaesthetist}</dd></>}
        <dt>NHI</dt><dd>{b.nhi ?? '—'}</dd>
        <dt>Status</dt><dd>{b.status}{b.isTentative ? ' · tentative' : ''}</dd>
        <dt>Checklist</dt><dd>{b.checklist.length} done</dd>
        {b.phone && <><dt>Phone</dt><dd><a href={`tel:${b.phone}`}>{b.phone}</a></dd></>}
        {b.notes && <><dt>Notes</dt><dd>{b.notes}</dd></>}
      </dl>
      {detail === 'minimal' && <p className="small muted">Patient details are hidden for your role.</p>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row">
        {detail === 'full' && can(Perm.PatientView) && <Link className="btn btn-light btn-small" to={`/patients/${b.patientId}`}>Patient record</Link>}
        {detail === 'full' && can(Perm.EmrView) && <Link className="btn btn-light btn-small" to={`/emr?date=${list.date}`}>Clinical record</Link>}
      </div>
    </section>
  );
}
