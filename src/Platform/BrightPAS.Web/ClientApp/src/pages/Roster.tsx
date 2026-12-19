import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, formatDate, nzDateTime, todayIso } from '../api';
import ExportButton from '../components/ExportButton';
import CalendarGrid, { AllDayItem, CalendarNav, CalItem, daysFor, weekStart } from '../components/CalendarGrid';
import Modal from '../components/Modal';
import { tx } from '../i18n';

interface Staff { id: string; name: string; role: string; colour: number; isActive: boolean; userName: string | null; contractedHours: number | null; phone: string | null; defaultRosterRoleId?: string | null }
interface RosterRole { id: string; name: string; sortOrder: number; isActive: boolean }
interface ShiftV { id: string; staffId: string; staffName: string; role: string; colour: number; date: string; allDay: boolean; start: string | null; end: string | null; breakMinutes: number; hours: number; area: string | null; siteId?: string | null; isTentative: boolean; note: string | null; onLeave: boolean; rosterRoleId?: string | null; rosterRole?: string | null }
interface LeaveV { id: string; staffId: string; staffName: string; from: string; to: string; type: string; status: string; note: string | null; requestedAt: string; requestedBy: string; decidedBy: string | null }
/** 0.40.0: suggested areas come from the server (the organisation's rooms plus Recovery, CSSD, Admin…); free text still allowed. */
function useAreas() {
  const [areas, setAreas] = useState<string[]>(['Theatre', 'Clinic', 'Recovery', 'CSSD', 'Admin']);
  useEffect(() => { api<string[]>('/api/roster/areas').then(setAreas).catch(() => undefined); }, []);
  return areas;
}
/** 0.40.0: roster roles (Scrub Nurse, Circulating Nurse…), admin-editable in the Roles tab. */
function useRosterRoles(all = false) {
  const [roles, setRoles] = useState<RosterRole[]>([]);
  const load = () => api<RosterRole[]>(`/api/roster/roles${all ? '?all=true' : ''}`).then(setRoles).catch(() => undefined);
  useEffect(() => { load(); }, []);
  return { roles, reload: load };
}
function RoleSelect({ roles, value, onChange, blank }: { roles: RosterRole[]; value: string | null | undefined; onChange: (v: string | null) => void; blank: string }) {
  return <label>{tx('Roster role')}<select value={value ?? ''} onChange={(e) => onChange(e.target.value || null)}><option value="">{blank}</option>{roles.filter((r) => r.isActive || r.id === value).map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}</select></label>;
}
const ROLES: [string, string][] = [['Nurse', 'Nurse'], ['AnaestheticTechnician', 'Anaesthetic technician'], ['HealthCareAssistant', 'Health care assistant'], ['Reception', 'Reception'], ['Cssd', 'CSSD'], ['Administration', 'Administration'], ['Manager', 'Manager'], ['Other', 'Other']];
const LEAVE: [string, string][] = [['Annual', 'Annual leave'], ['Sick', 'Sick leave'], ['Training', 'Training / study'], ['Parental', 'Parental leave'], ['Other', 'Other']];
const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
const errsOf = (x: any) => x?.body?.errors ?? [errText(x)];
function useSites() {
  const [sites, setSites] = useState<{ id: string; name: string }[]>([]);
  useEffect(() => { api<{ id: string; name: string }[]>('/api/roster/sites').then(setSites).catch(() => undefined); }, []);
  return sites;
}
function CampusField({ sites, value, onChange }: { sites: { id: string; name: string }[]; value: string | null | undefined; onChange: (v: string | null) => void }) {
  if (sites.length < 2) return null;
  return <label>{tx('Campus')}<select value={value ?? ''} onChange={(e) => onChange(e.target.value || null)}><option value="">{tx('Not set (counts at every campus)')}</option>{sites.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>;
}
function Errs({ list }: { list: string[] }) { return list.length ? <div className="error" role="alert">{list.map((e) => <div key={e}>{e}</div>)}</div> : null; }
const roleLabel = (r: string) => ROLES.find(([k]) => k === r)?.[1] ?? r;

/** Staff roster like TeamUp: shifts by day or week, a colour per person, all-day entries, tentative shifts striped; leave, staff, regular shifts and hours. */
export default function Roster() {
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? 'roster';
  const [me, setMe] = useState<{ staff: Staff | null; manager: boolean } | null>(null);
  useEffect(() => { api<any>('/api/roster/me').then(setMe).catch(() => setMe({ staff: null, manager: false })); }, []);
  if (!me) return <p>{tx('Loading…')}</p>;
  const tabs: [string, string][] = me.manager
    ? [['roster', 'Roster'], ['leave', 'Leave'], ['swaps', 'Swaps'], ['staff', 'Staff'], ['roles', 'Roles'], ['regular', 'Regular shifts'], ['hours', 'Hours & payroll']]
    : [['roster', 'Roster'], ['leave', 'My leave'], ['swaps', 'Swaps']];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Roster')}</h1><p className="muted">{me.manager ? tx('Click an empty time to add a shift; click a shift to change it.') : me.staff ? `You are ${me.staff.name} on the roster.` : 'Ask the roster manager to link your account to the roster to request leave here.'}</p></div>
      <div className="tabs no-print">{tabs.map(([k, t]) => <button key={k} className={tab === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{t}</button>)}</div>
      {tab === 'roster' && <RosterCalendar manager={me.manager} myId={me.staff?.id ?? null} />}
      {tab === 'leave' && <LeaveTab manager={me.manager} me={me.staff} />}
      {tab === 'swaps' && <SwapsTab manager={me.manager} me={me.staff} />}
      {tab === 'staff' && me.manager && <StaffTab />}
      {tab === 'roles' && me.manager && <RolesTab />}
      {tab === 'regular' && me.manager && <RegularTab />}
      {tab === 'hours' && me.manager && <HoursTab />}
    </div>
  );
}

function RosterCalendar({ manager, myId }: { manager: boolean; myId: string | null }) {
  const [params, setParams] = useSearchParams();
  const date = params.get('date') ?? todayIso();
  const view = (params.get('view') as 'day' | 'week') ?? 'week';
  const days = daysFor(date, view);
  const [shifts, setShifts] = useState<ShiftV[] | null>(null);
  const [leave, setLeave] = useState<LeaveV[]>([]);
  const [staff, setStaff] = useState<Staff[]>([]);
  const [edit, setEdit] = useState<any | null>(null);
  const [mine, setMine] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = () => {
    api<ShiftV[]>(`/api/roster/shifts?from=${days[0]}&to=${days[days.length - 1]}`).then(setShifts).catch((e) => setError(errText(e)));
    if (manager) api<LeaveV[]>('/api/roster/leave?view=upcoming').then(setLeave).catch(() => undefined);
  };
  useEffect(() => { load(); }, [date, view]);
  useEffect(() => { api<Staff[]>('/api/roster/staff').then(setStaff).catch(() => undefined); }, []);
  const go = (d: string, v = view) => setParams({ tab: 'roster', date: d, view: v });
  const shown = (shifts ?? []).filter((s) => !mine || s.staffId === myId);
  const items: CalItem[] = shown.filter((s) => !s.allDay).map((s) => ({ id: s.id, date: s.date, start: s.start!, end: s.end!, colour: s.colour, tentative: s.isTentative,
    title: s.staffName, sub: [s.rosterRole, s.area, s.note].filter(Boolean).join(' · '), badge: s.onLeave ? 'LEAVE' : undefined, onClick: manager ? () => setEdit({ ...s, start: s.start!.slice(0, 5), end: s.end!.slice(0, 5) }) : undefined }));
  const allDay: AllDayItem[] = shown.filter((s) => s.allDay).map((s) => ({ id: s.id, date: s.date, colour: s.colour, tentative: s.isTentative, title: `${s.staffName}${s.rosterRole ? ' · ' + s.rosterRole : ''}${s.area ? ' · ' + s.area : ''}`,
    onClick: manager ? () => setEdit({ ...s, start: '', end: '' }) : undefined }));
  for (const l of leave) for (const d of days) if (d >= l.from && d <= l.to) allDay.push({ id: l.id + d, date: d, colour: staff.find((x) => x.id === l.staffId)?.colour ?? 0, muted: true, title: `${l.staffName} – ${l.type} leave` });
  const totals = new Map<string, number>(); for (const s of shown) totals.set(s.staffName, (totals.get(s.staffName) ?? 0) + s.hours);
  return (
    <div className="stack">
      <div className="row-between no-print">
        <CalendarNav date={date} view={view} onDate={(d) => go(d)} onView={(v) => go(date, v)} />
        <div className="row">
          {myId && <label className="check"><input type="checkbox" checked={mine} onChange={(e) => setMine(e.target.checked)} />{' '}{tx('Only my shifts')}</label>}
          {manager && <button className="btn btn-primary btn-small" onClick={() => setEdit({ staffId: staff[0]?.id, date, allDay: false, start: '08:00', end: '16:30', breakMinutes: 30, area: 'Theatre', isTentative: false, note: '' })}>{tx('Add shift')}</button>}
          <button className="btn btn-light btn-small" onClick={() => window.print()}>{tx('Print')}</button>
        </div>
      </div>
      <div className="cal-legend no-print">{staff.map((s) => <span key={s.id} className={`cal-c${s.colour % 12}`}>{s.name}</span>)}<span className="cal-c0 tentative">{tx('Striped = tentative')}</span></div>
      {error && <p className="error">{error}</p>}
      {edit && <ShiftEditor value={edit} staff={staff} onDone={() => { setEdit(null); load(); }} onCancel={() => setEdit(null)} />}
      {!shifts ? <p>{tx('Loading…')}</p> : <CalendarGrid days={days} items={items} allDay={allDay} today={todayIso()} onSlot={manager ? (d, t) => setEdit({ staffId: staff[0]?.id, date: d, allDay: false, start: t, end: t < '15:00' ? addHours(t, 8) : '20:30', breakMinutes: 30, area: 'Theatre', isTentative: false, note: '' }) : undefined} />}
      {[...totals].some(([, h]) => h > 0) && <p className="small muted">{tx('Hours shown:')}{' '}{[...totals].filter(([, h]) => h > 0).sort().map(([n, h]) => `${n} ${h.toFixed(1)}`).join(' · ')}</p>}
    </div>
  );
}
const addHours = (t: string, h: number) => { const [a, b] = t.split(':').map(Number); return `${String(Math.min(a + h, 21)).padStart(2, '0')}:${String(b).padStart(2, '0')}`; };

function ShiftEditor({ value, staff, onDone, onCancel }: { value: any; staff: Staff[]; onDone: () => void; onCancel: () => void }) {
  const sites = useSites();
  const areas = useAreas();
  const { roles } = useRosterRoles();
  const [f, setF] = useState(value);
  const [errors, setErrors] = useState<string[]>([]);
  const [warnings, setWarnings] = useState<string[]>([]);
  useEffect(() => { setF(value); setErrors([]); setWarnings([]); }, [value]);
  const save = async (accept: boolean) => {
    setErrors([]);
    try {
      await api('/api/roster/shifts', { body: { id: f.id ?? null, staffId: f.staffId, date: f.date, allDay: f.allDay, start: f.allDay ? null : f.start + ':00', end: f.allDay ? null : f.end + ':00',
        breakMinutes: Number(f.breakMinutes ?? 0), area: f.area, isTentative: f.isTentative, note: f.note, acceptWarnings: accept, siteId: f.siteId ?? null, rosterRoleId: f.rosterRoleId ?? null } });
      onDone();
    } catch (x: any) { setWarnings(x?.body?.warnings ?? []); setErrors(x?.body?.errors ?? (x?.body?.warnings?.length ? [] : [errText(x)])); }
  };
  const del = async () => { try { await api(`/api/roster/shifts/${f.id}/delete`, { body: {} }); onDone(); } catch (x) { setErrors(errsOf(x)); } };
  return (
    <section className="card side-panel stack no-print">
      <h2>{f.id ? tx('Change shift') : tx('New shift')}</h2>
      <div className="form-grid">
        <label>{tx('Staff')}<select value={f.staffId} onChange={(e) => setF({ ...f, staffId: e.target.value })}>{staff.map((s) => <option key={s.id} value={s.id}>{s.name} ({roleLabel(s.role)})</option>)}</select></label>
        <label>{tx('Date')}<input type="date" value={f.date} onChange={(e) => setF({ ...f, date: e.target.value })} /></label>
        <label className="check"><input type="checkbox" checked={f.allDay} onChange={(e) => setF({ ...f, allDay: e.target.checked })} />{' '}{tx('All day (e.g. office or study day)')}</label>
        {!f.allDay && <>
          <label>{tx('Start')}<input type="time" step={900} value={f.start} onChange={(e) => setF({ ...f, start: e.target.value })} /></label>
          <label>{tx('Finish')}<input type="time" step={900} value={f.end} onChange={(e) => setF({ ...f, end: e.target.value })} /></label>
          <label>{tx('Break (minutes)')}<input type="number" min={0} max={120} step={5} value={f.breakMinutes} onChange={(e) => setF({ ...f, breakMinutes: e.target.value })} /></label>
        </>}
        <RoleSelect roles={roles} value={f.rosterRoleId} onChange={(v) => setF({ ...f, rosterRoleId: v })} blank={f.id ? 'Not set' : "Staff member's usual role"} />
        <label>{tx('Area')}<input list="dl-areas" value={f.area ?? ''} onChange={(e) => setF({ ...f, area: e.target.value })} /></label>
        <CampusField sites={sites} value={f.siteId} onChange={(v) => setF({ ...f, siteId: v })} />
        <label className="check"><input type="checkbox" checked={f.isTentative} onChange={(e) => setF({ ...f, isTentative: e.target.checked })} />{' '}{tx('Tentative (not confirmed)')}</label>
      </div>
      <datalist id="dl-areas">{areas.map((a) => <option key={a} value={a} />)}</datalist>
      <label>{tx('Note')}<input value={f.note ?? ''} onChange={(e) => setF({ ...f, note: e.target.value })} placeholder={tx('e.g. back if needed after 12')} /></label>
      <Errs list={errors} />
      {warnings.length > 0 && <div className="warn-box"><strong>{tx('Please check:')}</strong><ul>{warnings.map((w) => <li key={w}>{w}</li>)}</ul></div>}
      <div className="row">
        {warnings.length ? <button className="btn btn-warn" onClick={() => save(true)}>{tx('Save anyway')}</button> : <button className="btn btn-primary" onClick={() => save(false)}>{tx('Save shift')}</button>}
        <button className="btn btn-light" onClick={onCancel}>{tx('Cancel')}</button>
        {f.id && <button className="btn btn-link danger" onClick={del}>{tx('Delete shift')}</button>}
      </div>
    </section>
  );
}

function LeaveTab({ manager, me }: { manager: boolean; me: Staff | null }) {
  const [view, setView] = useState(manager ? 'requested' : 'all');
  const [rows, setRows] = useState<LeaveV[] | null>(null);
  const [staff, setStaff] = useState<Staff[]>([]);
  const [f, setF] = useState({ staffId: me?.id ?? '', from: todayIso(), to: todayIso(), type: 'Annual', note: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const load = () => api<LeaveV[]>(`/api/roster/leave?view=${view}`).then(setRows).catch((e) => setErrors(errsOf(e)));
  useEffect(() => { load(); }, [view]);
  useEffect(() => { if (manager) api<Staff[]>('/api/roster/staff').then((s) => { setStaff(s); setF((x) => ({ ...x, staffId: x.staffId || s[0]?.id || '' })); }).catch(() => undefined); }, []);
  const request = async () => { setErrors([]); setMsg(null); try { await api('/api/roster/leave', { body: f }); setMsg(tx('Leave requested.')); load(); } catch (x) { setErrors(errsOf(x)); } };
  const decide = async (id: string, decision: string) => {
    setErrors([]); setMsg(null);
    try { const r = await api<{ shiftsNeedingCover: number }>(`/api/roster/leave/${id}/decide`, { body: { decision } }); setMsg(r.shiftsNeedingCover ? `${decision}. ${r.shiftsNeedingCover} rostered shift(s) in that time need cover.` : `${decision}.`); load(); }
    catch (x) { setErrors(errsOf(x)); }
  };
  const canRequest = manager || !!me;
  return (
    <div className="stack">
      {canRequest && (
        <section className="card stack">
          <h2>{tx('Request leave')}</h2>
          <div className="form-grid">
            {manager ? <label>{tx('Staff')}<select value={f.staffId} onChange={(e) => setF({ ...f, staffId: e.target.value })}>{staff.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label> : <p>{tx('For:')}{' '}<strong>{me!.name}</strong></p>}
            <label>{tx('Type')}<select value={f.type} onChange={(e) => setF({ ...f, type: e.target.value })}>{LEAVE.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
            <label>{tx('First day')}<input type="date" value={f.from} onChange={(e) => setF({ ...f, from: e.target.value, to: e.target.value > f.to ? e.target.value : f.to })} /></label>
            <label>{tx('Last day')}<input type="date" value={f.to} min={f.from} onChange={(e) => setF({ ...f, to: e.target.value })} /></label>
          </div>
          <label>{tx('Note')}<input value={f.note} onChange={(e) => setF({ ...f, note: e.target.value })} /></label>
          <Errs list={errors} />{msg && <p className="notice" role="status">{msg}</p>}
          <div><button className="btn btn-primary" onClick={request}>{tx('Request leave')}</button></div>
        </section>
      )}
      <section className="card">
        {manager && <div className="tabs">{[['requested', 'To approve'], ['upcoming', 'Approved (upcoming)'], ['all', 'All recent']].map(([k, t]) => <button key={k} className={view === k ? 'on' : ''} onClick={() => setView(k)}>{t}</button>)}</div>}
        {rows?.length === 0 && <p className="muted">{tx('No leave here.')}</p>}
        {rows && rows.length > 0 && (
          <table className="results compact">
            <thead><tr><th>{tx('Staff')}</th><th>{tx('Dates')}</th><th>{tx('Type')}</th><th>{tx('Status')}</th><th></th></tr></thead>
            <tbody>{rows.map((l) => (
              <tr key={l.id}><td data-label="Staff"><strong>{l.staffName}</strong><div className="small muted">{tx('requested')}{' '}{nzDateTime(l.requestedAt)}</div></td>
                <td data-label="Dates">{formatDate(l.from)}{l.to !== l.from ? ` – ${formatDate(l.to)}` : ''}</td>
                <td data-label="Type">{LEAVE.find(([k]) => k === l.type)?.[1]}{l.note && <div className="small muted">{l.note}</div>}</td>
                <td data-label="Status"><span className={`pill ${l.status === 'Approved' ? 'green' : l.status === 'Requested' ? 'amber' : ''}`}>{l.status}</span>{l.decidedBy && <div className="small muted">{l.decidedBy}</div>}</td>
                <td>{manager && l.status === 'Requested' && <div className="status-actions"><button className="btn btn-primary btn-small" onClick={() => decide(l.id, 'Approved')}>{tx('Approve')}</button><button className="btn btn-link" onClick={() => decide(l.id, 'Declined')}>{tx('Decline')}</button></div>}
                  {l.status === 'Approved' && manager && <button className="btn btn-link" onClick={() => decide(l.id, 'Cancelled')}>{tx('Cancel')}</button>}</td></tr>
            ))}</tbody>
          </table>
        )}
      </section>
    </div>
  );
}

function StaffTab() {
  const { roles } = useRosterRoles(true);
  const [rows, setRows] = useState<Staff[] | null>(null);
  const [edit, setEdit] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = () => api<Staff[]>('/api/roster/staff?all=true').then(setRows).catch((e) => setErrors(errsOf(e)));
  useEffect(() => { load(); }, []);
  const save = async () => { setErrors([]); try { await api('/api/roster/staff', { body: { ...edit, contractedHours: edit.contractedHours === '' || edit.contractedHours == null ? null : Number(edit.contractedHours), colour: Number(edit.colour ?? -1) } }); setEdit(null); load(); } catch (x) { setErrors(errsOf(x)); } };
  return (
    <div className="stack">
      <div className="row-between"><p className="hint">{tx('Everyone who is rostered. Link a staff member to their BrightPAS username so they can see the roster and request leave.')}</p>
        {!edit && <button className="btn btn-primary" onClick={() => setEdit({ role: 'Nurse', isActive: true, colour: -1 })}>{tx('Add staff member')}</button>}</div>
      {edit && (
        <Modal title={edit.id ? `Edit ${edit.name}` : tx('New staff member')} onClose={() => setEdit(null)}>
          <div className="form-grid">
            <label>{tx('Name')}<input value={edit.name ?? ''} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
            <label>{tx('Staff type (for staffing levels)')}<select value={edit.role} onChange={(e) => setEdit({ ...edit, role: e.target.value })}>{ROLES.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
            <RoleSelect roles={roles} value={edit.defaultRosterRoleId} onChange={(v) => setEdit({ ...edit, defaultRosterRoleId: v })} blank="None – choose on each shift" />
            <label>{tx('Contracted hours a week')}<input type="number" min={0} max={80} step={0.5} value={edit.contractedHours ?? ''} onChange={(e) => setEdit({ ...edit, contractedHours: e.target.value })} /></label>
            <label>{tx('Phone')}<input value={edit.phone ?? ''} onChange={(e) => setEdit({ ...edit, phone: e.target.value })} /></label>
            <label>{tx('BrightPAS username (optional)')}<input value={edit.userName ?? ''} onChange={(e) => setEdit({ ...edit, userName: e.target.value })} /></label>
            <label>{tx('Payroll / Xero employee ID')}<input value={edit.payrollCode ?? ''} onChange={(e) => setEdit({ ...edit, payrollCode: e.target.value })} /></label>
            <label>{tx('Xero earnings rate')}<input value={edit.earningsRate ?? ''} placeholder={tx('Ordinary Hours')} onChange={(e) => setEdit({ ...edit, earningsRate: e.target.value })} /></label>
            <label>{tx('Colour')}<div className="row">{Array.from({ length: 12 }, (_, i) => <button type="button" key={i} aria-label={tx('Colour {0}', i + 1)} className={`swatch cal-c${i} ${edit.colour === i ? 'on' : ''}`} onClick={() => setEdit({ ...edit, colour: i })} />)}</div></label>
            <label className="check"><input type="checkbox" checked={!!edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('Active')}</label>
          </div>
          <Errs list={errors} />
          <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
        </Modal>
      )}
      {rows && rows.length > 0 && (
        <table className="results compact">
          <thead><tr><th>{tx('Name')}</th><th>{tx('Staff type')}</th><th>{tx('Usual roster role')}</th><th>{tx('Hours')}</th><th>{tx('Account')}</th><th><span className="sr-only">{tx('Actions')}</span></th></tr></thead>
          <tbody>{rows.map((s) => (
            <tr key={s.id} className={s.isActive ? '' : 'muted'}><td data-label="Name"><span className={`dot-c cal-c${s.colour % 12}`} /> <strong>{s.name}</strong></td><td data-label="Staff type">{roleLabel(s.role)}</td>
              <td data-label="Usual roster role">{roles.find((r) => r.id === s.defaultRosterRoleId)?.name ?? '—'}</td>
              <td data-label="Hours">{s.contractedHours ?? '—'}</td><td data-label="Account">{s.userName ?? '—'}</td><td><button className="btn btn-link" onClick={() => setEdit(s)}>{tx('Edit')}</button></td></tr>
          ))}</tbody>
        </table>
      )}
      {rows?.length === 0 && <p className="muted">{tx('No staff yet.')}</p>}
    </div>
  );
}

function RegularTab() {
  const sites = useSites();
  const areas = useAreas();
  const { roles } = useRosterRoles();
  const [rows, setRows] = useState<any[] | null>(null);
  const [staff, setStaff] = useState<Staff[]>([]);
  const [edit, setEdit] = useState<any | null>(null);
  const [gen, setGen] = useState({ from: weekStart(todayIso()), to: addDays(weekStart(todayIso()), 27) });
  const [result, setResult] = useState<{ created: number; skipped: string[] } | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = () => api<any[]>('/api/roster/templates').then(setRows).catch((e) => setErrors(errsOf(e)));
  useEffect(() => { load(); api<Staff[]>('/api/roster/staff').then(setStaff).catch(() => undefined); }, []);
  const save = async () => {
    setErrors([]);
    try { await api('/api/roster/templates', { body: { ...edit, start: edit.allDay ? null : edit.start.slice(0, 5) + ':00', end: edit.allDay ? null : edit.end.slice(0, 5) + ':00', everyWeeks: Number(edit.everyWeeks), breakMinutes: Number(edit.breakMinutes ?? 0), endsOn: edit.endsOn || null } }); setEdit(null); load(); }
    catch (x) { setErrors(errsOf(x)); }
  };
  const name = (id: string) => staff.find((s) => s.id === id)?.name ?? '?';
  return (
    <div className="stack">
      <div className="row-between"><p className="hint">{tx('Each person\'s usual weekly shifts. Create the roster for the coming weeks in one step; existing shifts and approved leave are respected.')}</p>
        {!edit && <button className="btn btn-primary" onClick={() => setEdit({ staffId: staff[0]?.id, dayOfWeek: 'Monday', allDay: false, start: '08:00', end: '16:30', breakMinutes: 30, area: 'Theatre', everyWeeks: 1, startsOn: weekStart(todayIso()), endsOn: '', isActive: true })}>{tx('Add regular shift')}</button>}</div>
      {edit && (
        <Modal title={edit.id ? tx('Edit regular shift') : tx('New regular shift')} onClose={() => setEdit(null)}>
          <div className="form-grid">
            <label>{tx('Staff')}<select value={edit.staffId} onChange={(e) => setEdit({ ...edit, staffId: e.target.value })}>{staff.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
            <label>{tx('Day')}<select value={edit.dayOfWeek} onChange={(e) => setEdit({ ...edit, dayOfWeek: e.target.value })}>{DAYS.map((d) => <option key={d}>{d}</option>)}</select></label>
            <label className="check"><input type="checkbox" checked={edit.allDay} onChange={(e) => setEdit({ ...edit, allDay: e.target.checked })} />{' '}{tx('All day')}</label>
            {!edit.allDay && <><label>{tx('Start')}<input type="time" value={(edit.start ?? '').slice(0, 5)} onChange={(e) => setEdit({ ...edit, start: e.target.value })} /></label>
              <label>{tx('Finish')}<input type="time" value={(edit.end ?? '').slice(0, 5)} onChange={(e) => setEdit({ ...edit, end: e.target.value })} /></label>
              <label>{tx('Break')}<input type="number" min={0} max={120} value={edit.breakMinutes} onChange={(e) => setEdit({ ...edit, breakMinutes: e.target.value })} /></label></>}
            <RoleSelect roles={roles} value={edit.rosterRoleId} onChange={(v) => setEdit({ ...edit, rosterRoleId: v })} blank="Staff member's usual role" />
            <label>{tx('Area')}<input list="dl-areas-r" value={edit.area ?? ''} onChange={(e) => setEdit({ ...edit, area: e.target.value })} /></label>
            <datalist id="dl-areas-r">{areas.map((a) => <option key={a} value={a} />)}</datalist>
            <CampusField sites={sites} value={edit.siteId} onChange={(v) => setEdit({ ...edit, siteId: v })} />
            <label>{tx('Repeat')}<select value={edit.everyWeeks} onChange={(e) => setEdit({ ...edit, everyWeeks: e.target.value })}>{[1, 2, 3, 4].map((n) => <option key={n} value={n}>{n === 1 ? tx('Every week') : tx('Every {0} weeks', n)}</option>)}</select></label>
            <label>{tx('From')}<input type="date" value={edit.startsOn} onChange={(e) => setEdit({ ...edit, startsOn: e.target.value })} /></label>
            <label>{tx('Until (optional)')}<input type="date" value={edit.endsOn ?? ''} onChange={(e) => setEdit({ ...edit, endsOn: e.target.value })} /></label>
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('Active')}</label>
          </div>
          <Errs list={errors} />
          <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
        </Modal>
      )}
      {rows && rows.length > 0 && <>
        <table className="results compact">
          <thead><tr><th>{tx('Staff')}</th><th>{tx('Day')}</th><th>{tx('Time')}</th><th>{tx('Area')}</th><th>{tx('Repeat')}</th><th></th></tr></thead>
          <tbody>{rows.map((t) => (
            <tr key={t.id} className={t.isActive ? '' : 'muted'}><td data-label="Staff"><strong>{name(t.staffId)}</strong></td><td data-label="Day">{t.dayOfWeek}</td>
              <td data-label="Time">{t.allDay ? tx('All day') : `${t.start.slice(0, 5)}–${t.end.slice(0, 5)}`}</td><td data-label="Area">{t.area ?? ''}</td>
              <td data-label="Repeat">{t.everyWeeks === 1 ? tx('Weekly') : tx('Every {0} weeks', t.everyWeeks)}</td><td><button className="btn btn-link" onClick={() => setEdit({ ...t, start: t.start ?? '', end: t.end ?? '', endsOn: t.endsOn ?? '' })}>{tx('Edit')}</button></td></tr>
          ))}</tbody>
        </table>
        <section className="card stack">
          <h2>{tx('Create the roster from regular shifts')}</h2>
          <div className="row"><label>{tx('From')}<input type="date" value={gen.from} onChange={(e) => setGen({ ...gen, from: e.target.value })} /></label>
            <label>{tx('To')}<input type="date" value={gen.to} onChange={(e) => setGen({ ...gen, to: e.target.value })} /></label>
            <button className="btn btn-primary" onClick={async () => { setResult(null); try { setResult(await api('/api/roster/templates/generate', { body: gen })); } catch (x) { setErrors(errsOf(x)); } }}>{tx('Create shifts')}</button></div>
          {result && <div className="notice"><strong>{result.created}{' '}{tx('shift(s) created.')}</strong>{result.skipped.length > 0 && <> {result.skipped.length}{' '}{tx('skipped:')}<ul>{result.skipped.slice(0, 12).map((s) => <li key={s}>{s}</li>)}</ul></>}</div>}
        </section>
      </>}
    </div>
  );
}

function HoursTab() {
  const [from, setFrom] = useState(weekStart(todayIso()));
  const [rows, setRows] = useState<any[] | null>(null);
  const to = addDays(from, 13);
  useEffect(() => { setRows(null); api<any[]>(`/api/roster/hours?from=${from}&to=${to}`).then(setRows).catch(() => setRows([])); }, [from]);
  return (
    <section className="card stack">
      <div className="row"><label>{tx('Fortnight starting')}<input type="date" value={from} onChange={(e) => e.target.value && setFrom(weekStart(e.target.value))} /></label><span className="muted">{tx('to')}{' '}{formatDate(to)}</span>
        <ExportButton label={tx('Export timesheet for Xero payroll')} path="/api/roster/payroll-export" body={{ from, to }} /></div>
      <p className="hint">{tx('The export has a Xero-style timesheet (hours per person per day, by earnings rate) and a shift detail sheet. Tentative shifts are left out. Set each person\'s payroll ID and earnings rate on the Staff tab.')}</p>
      {rows && (
        <table className="results compact">
          <thead><tr><th>{tx('Staff')}</th><th>{tx('Role')}</th><th className="money">{tx('Rostered')}</th><th className="money">{tx('Contracted')}</th><th className="money">{tx('Shifts')}</th><th className="money">{tx('Leave days')}</th></tr></thead>
          <tbody>{rows.map((r) => {
            const diff = r.contracted != null ? r.rostered - r.contracted : null;
            return <tr key={r.staffId}><td data-label="Staff"><strong>{r.staffName}</strong></td><td data-label="Role">{roleLabel(r.role)}</td>
              <td data-label="Rostered" className="money">{r.rostered.toFixed(2)}</td>
              <td data-label="Contracted" className="money">{r.contracted ?? '—'}{diff != null && Math.abs(diff) >= 1 && <div className={`small ${diff > 0 ? 'warn-text' : 'muted'}`}>{diff > 0 ? '+' : ''}{diff.toFixed(1)}</div>}</td>
              <td data-label="Shifts" className="money">{r.shifts}</td><td data-label="Leave days" className="money">{r.leaveDays}</td></tr>;
          })}</tbody>
        </table>
      )}
      <p className="hint">{tx('Hours exclude breaks. A payroll export (Xero) comes later.')}</p>
    </section>
  );
}

function SwapsTab({ manager, me }: { manager: boolean; me: Staff | null }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [all, setAll] = useState(false);
  const [mine, setMine] = useState<ShiftV[]>([]);
  const [staff, setStaff] = useState<Staff[]>([]);
  const [theirs, setTheirs] = useState<ShiftV[]>([]);
  const [f, setF] = useState({ shiftId: '', toStaffId: '', offeredShiftId: '', note: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const from = todayIso(), to = addDays(todayIso(), 56);
  const load = () => api<any[]>(`/api/roster/swaps?all=${all}`).then(setRows).catch((e) => setErrors(errsOf(e)));
  useEffect(() => { load(); }, [all]); // eslint-disable-line react-hooks/exhaustive-deps
  useEffect(() => {
    api<Staff[]>('/api/roster/staff').then(setStaff).catch(() => undefined);
    if (me) api<ShiftV[]>(`/api/roster/shifts?from=${from}&to=${to}&staffId=${me.id}`).then(setMine).catch(() => undefined);
  }, [me]); // eslint-disable-line react-hooks/exhaustive-deps
  useEffect(() => { setTheirs([]); if (f.toStaffId) api<ShiftV[]>(`/api/roster/shifts?from=${from}&to=${to}&staffId=${f.toStaffId}`).then(setTheirs).catch(() => undefined); }, [f.toStaffId]); // eslint-disable-line react-hooks/exhaustive-deps
  const act = async (path: string, body: unknown) => { setErrors([]); try { await api(path, { body }); load(); return true; } catch (x) { setErrors(errsOf(x)); return false; } };
  const ask = async () => { if (await act('/api/roster/swaps', { shiftId: f.shiftId, toStaffId: f.toStaffId || null, offeredShiftId: f.offeredShiftId || null, note: f.note || null })) setF({ shiftId: '', toStaffId: '', offeredShiftId: '', note: '' }); };
  const label = (s: ShiftV) => `${formatDate(s.date)} ${s.allDay ? 'all day' : `${s.start?.slice(0, 5)}–${s.end?.slice(0, 5)}`} ${s.area ?? ''}`;
  return (
    <div className="stack">
      {me && <section className="card subtle stack"><h2>{tx('Offer one of my shifts')}</h2>
        <div className="form-grid">
          <label>{tx('My shift')}<select value={f.shiftId} onChange={(e) => setF({ ...f, shiftId: e.target.value })}><option value="">{tx('Choose…')}</option>{mine.map((s) => <option key={s.id} value={s.id}>{label(s)}</option>)}</select></label>
          <label>{tx('To')}<select value={f.toStaffId} onChange={(e) => setF({ ...f, toStaffId: e.target.value, offeredShiftId: '' })}><option value="">{tx('Anyone (open offer)')}</option>{staff.filter((s) => s.id !== me.id).map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          {f.toStaffId && <label>{tx('In exchange for (optional)')}<select value={f.offeredShiftId} onChange={(e) => setF({ ...f, offeredShiftId: e.target.value })}><option value="">{tx('Nothing – they just take it')}</option>{theirs.map((s) => <option key={s.id} value={s.id}>{label(s)}</option>)}</select></label>}
          <label>{tx('Note')}<input value={f.note} onChange={(e) => setF({ ...f, note: e.target.value })} /></label>
        </div>
        <button className="btn btn-primary" disabled={!f.shiftId} onClick={ask}>{tx('Ask')}</button>
        <p className="hint">{tx('Your colleague accepts, then the roster manager approves – only then do the shifts change.')}</p>
      </section>}
      <label className="check"><input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} />{' '}{tx('Show closed requests')}</label>
      <Errs list={errors} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No swap requests.')}</p> : (
        <table className="results compact"><thead><tr><th>{tx('Shift')}</th><th>{tx('From')}</th><th>{tx('To')}</th><th>{tx('Exchange')}</th><th>{tx('Status')}</th><th></th></tr></thead>
          <tbody>{rows.map((r) => <tr key={r.id}><td>{r.shiftText}{r.note && <div className="small muted">{r.note}</div>}</td><td>{r.fromName}</td><td>{r.toName ?? tx('anyone')}</td><td>{r.offeredText ?? '—'}</td>
            <td>{r.status}{r.decisionNote && <div className="small muted">{r.decisionNote}</div>}</td>
            <td className="actions">
              {r.status === 'Requested' && me && r.fromStaffId !== me.id && (!r.toStaffId || r.toStaffId === me.id) && <button className="btn btn-link" onClick={() => act(`/api/roster/swaps/${r.id}/accept`, {})}>{tx('Accept')}</button>}
              {r.status === 'Accepted' && manager && <button className="btn btn-link" onClick={() => act(`/api/roster/swaps/${r.id}/decide`, { decision: 'Approved', note: null })}>{tx('Approve')}</button>}
              {['Requested', 'Accepted'].includes(r.status) && (manager || r.toStaffId === me?.id) && <button className="btn btn-link" onClick={() => act(`/api/roster/swaps/${r.id}/decide`, { decision: 'Declined', note: null })}>{tx('Decline')}</button>}
              {['Requested', 'Accepted'].includes(r.status) && r.fromStaffId === me?.id && <button className="btn btn-link" onClick={() => act(`/api/roster/swaps/${r.id}/decide`, { decision: 'Cancelled', note: null })}>{tx('Cancel')}</button>}
            </td></tr>)}</tbody></table>)}
    </div>
  );
}

/** 0.40.0: roster roles – the jobs people do on a shift. Retired roles stay on old shifts but cannot be chosen for new ones. */
function RolesTab() {
  const { roles, reload } = useRosterRoles(true);
  const [edit, setEdit] = useState<{ id?: string; name: string; sortOrder: number; isActive: boolean } | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const save = async () => {
    if (!edit) return;
    setErrors([]);
    try { await api('/api/roster/roles', { body: { id: edit.id ?? null, name: edit.name, sortOrder: Number(edit.sortOrder || 0), isActive: edit.isActive } }); setEdit(null); reload(); }
    catch (x) { setErrors(errsOf(x)); }
  };
  return (
    <div className="stack">
      <div className="row-between"><p className="hint">{tx('The job someone does on a shift. A roster role never gives access to patient information – that comes from the person\'s BrightPAS account.')}</p>
        {!edit && <button className="btn btn-primary" onClick={() => setEdit({ name: '', sortOrder: 0, isActive: true })}>{tx('Add roster role')}</button>}</div>
      {edit && (
        <Modal title={edit.id ? `Edit ${edit.name}` : tx('New roster role')} onClose={() => setEdit(null)}>
          <div className="form-grid">
            <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} maxLength={60} /></label>
            <label>{tx('Order in lists')}<input type="number" min={0} step={10} value={edit.sortOrder} onChange={(e) => setEdit({ ...edit, sortOrder: Number(e.target.value) })} /></label>
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('In use (untick to retire)')}</label>
          </div>
          <Errs list={errors} />
          <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
        </Modal>
      )}
      <table className="results compact">
        <thead><tr><th>{tx('Roster role')}</th><th>{tx('Status')}</th><th><span className="sr-only">{tx('Actions')}</span></th></tr></thead>
        <tbody>{roles.map((r) => (
          <tr key={r.id} className={r.isActive ? '' : 'muted'}><td data-label="Roster role"><strong>{r.name}</strong></td><td data-label="Status">{r.isActive ? tx('In use') : tx('Retired')}</td>
            <td><button className="btn btn-link" onClick={() => setEdit({ id: r.id, name: r.name, sortOrder: r.sortOrder, isActive: r.isActive })}>{tx('Edit')}</button></td></tr>
        ))}</tbody>
      </table>
    </div>
  );
}
