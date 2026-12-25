import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { addDays, api, ApiError, errText, formatDate, nzDateTime, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import { Loans, Pathways, PatientPathway, Staff } from './NursingMore';
import CareTeam from './NursingCare';
import { tx } from '../i18n';

/** Nursing workforce and ward care (0.39.0, ADR 0055): staffing for the day, handover sheet, kitchen sheet, pathways, staff records, loans, reports, settings. */
export const errs = (e: unknown) => (e instanceof ApiError && e.body?.errors ? e.body.errors as string[] : [errText(e)]);
export function Errors({ list }: { list: string[] }) {
  return list.length > 0 ? <div className="error" role="alert"><ul>{list.map((e) => <li key={e}>{e}</li>)}</ul></div> : null;
}
export const hm = (t: string | null | undefined) => (t ? t.slice(0, 5) : '—');
const ANAES: Record<string, string> = { General: 'General', Sedation: 'Sedation', Regional: 'Regional', Local: 'Local', None: 'None' };
export const ROLE: Record<string, string> = { Nurse: 'Nurse', AnaestheticTechnician: 'Anaesthetic technician', HealthCareAssistant: 'Health care assistant', Reception: 'Reception', Cssd: 'CSSD', Administration: 'Administration', Manager: 'Manager', Other: 'Other' };

let metaCache: Promise<any> | null = null;
export const nursingMeta = () => (metaCache ??= api<any>('/api/nursing/meta').catch((e) => { metaCache = null; throw e; }));

/** Campus chosen in the page address (blank = every campus). The picker only shows when there is more than one campus. */
export function useSite() { const [p] = useSearchParams(); return p.get('site') ?? ''; }
export const sq = (site: string) => (site ? `&site=${site}` : '');

function CampusPicker() {
  const [params, setParams] = useSearchParams();
  const [sites, setSites] = useState<any[]>([]);
  useEffect(() => { nursingMeta().then((m) => setSites(m.sites ?? [])).catch(() => undefined); }, []);
  if (sites.length < 2) return null;
  const set = (v: string) => { const n = new URLSearchParams(params); if (v) n.set('site', v); else n.delete('site'); setParams(n); };
  return <label className="inline no-print">{tx('Campus')}{' '}<select value={params.get('site') ?? ''} onChange={(e) => set(e.target.value)}><option value="">{tx('All campuses')}</option>{sites.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>;
}

export function DayPicker({ date, onChange, label = 'Day' }: { date: string; onChange: (d: string) => void; label?: string }) {
  return (
    <div className="row no-print">
      <button type="button" className="btn btn-light btn-small" onClick={() => onChange(addDays(date, -1))} aria-label={tx('Previous day')}>‹</button>
      <label className="inline">{label} <input type="date" value={date} onChange={(e) => e.target.value && onChange(e.target.value)} /></label>
      <button type="button" className="btn btn-light btn-small" onClick={() => onChange(addDays(date, 1))} aria-label={tx('Next day')}>›</button>
      <button type="button" className="btn btn-light btn-small" onClick={() => onChange(todayIso())}>{tx('Today')}</button>
    </div>
  );
}

export default function Nursing() {
  const [params, setParams] = useSearchParams();
  const { can } = useSession();
  const ward = [Perm.NursingView, Perm.NursingWrite, Perm.NursingManage].some(can);
  const staffRecords = [Perm.NursingStaff, Perm.NursingManage, Perm.NursingStaffHealth].some(can);
  const workforce = ward || can(Perm.NursingStaff);
  const tabs: [string, string][] = [];
  if (workforce) tabs.push(['today', 'Staffing']);
  if (ward) tabs.push(['handover', 'Handover sheet'], ['kitchen', 'Kitchen sheet'], ['pathways', 'Pathways'], ['loans', 'Equipment loans'], ['reports', 'Capacity & discharges']);
  if ([Perm.NursingCareTeam, Perm.NursingView, Perm.NursingManage].some(can)) tabs.push(['care', 'Allied health & specialist nurses']);
  if (staffRecords) tabs.push(['staff', 'Staff records']);
  if (can(Perm.NursingManage)) tabs.push(['settings', 'Settings']);
  const tab = params.get('tab') ?? tabs[0]?.[0];
  const current = tabs.some(([k]) => k === tab) ? tab : tabs[0]?.[0];
  const date = params.get('date') ?? todayIso();
  const site = params.get('site');
  const go = (t: string, d = date) => setParams(site ? { tab: t, date: d, site } : { tab: t, date: d });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Ward & nursing')}</h1><p className="muted">{tx('How many nurses each part of the day needs from the theatre lists, against the roster and staff skills; the handover and kitchen sheets; nursing pathways; staff training and health; equipment lent to patients. BrightPAS suggests – the nurse in charge decides.')}</p></div>
      <CampusPicker />
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => go(k)}>{t}</button>)}</div>
      {current === 'today' && <Today date={date} onDate={(d) => go('today', d)} />}
      {current === 'handover' && <Handover date={date} onDate={(d) => go('handover', d)} />}
      {current === 'kitchen' && <Kitchen date={date} onDate={(d) => go('kitchen', d)} />}
      {current === 'pathways' && <Pathways />}
      {current === 'loans' && <Loans />}
      {current === 'reports' && <Capacity />}
      {current === 'staff' && <Staff />}
      {current === 'care' && <CareTeam />}
      {current === 'settings' && <Settings />}
    </div>
  );
}

// ------------------------------------------------------------------ staffing for the day
function Today({ date, onDate }: { date: string; onDate: (d: string) => void }) {
  const { can } = useSession();
  const [day, setDay] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [action, setAction] = useState<{ kind: string; p: any } | null>(null);
  const site = useSite();
  const load = useCallback(() => { setErrors([]); api<any>(`/api/nursing/day?date=${date}${sq(site)}`).then(setDay).catch((e) => setErrors(errs(e))); }, [date, site]);
  useEffect(() => { setDay(null); load(); }, [load]);
  const write = can(Perm.NursingWrite);
  const shortSlots = day?.slots.filter((s: any) => s.short).length ?? 0;
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Staffing for')}{' '}{formatDate(date)}</h2><DayPicker date={date} onChange={onDate} /></div>
      <Errors list={errors} />
      {!day ? <p>{tx('Loading…')}</p> : <>
        <div className="tiles">
          <div className={`tile${shortSlots > 0 ? ' bad' : ''}`}><span className="big">{shortSlots}</span>{tx('half hours short')}</div>
          <div className="tile"><span className="big">{day.peakNeeded}</span>{tx('nurses at the busiest time')}</div>
          <div className={`tile${day.peakWardPatients > day.wardPlaces ? ' warn' : ''}`}><span className="big">{day.peakWardPatients}/{day.wardPlaces}</span>{tx('ward places at the busiest time')}</div>
          <div className="tile"><span className="big">{day.patients.length}</span>{tx('patients')}</div>
        </div>
        {day.warnings.length > 0 && <div className="notice warn" role="status"><ul>{day.warnings.map((w: string) => <li key={w}>{w}</li>)}</ul></div>}
        {day.slots.length === 0 ? <p className="muted">{tx('No theatre or endoscopy lists on this day.')}</p> : <>
          <h3>{tx('Needed against rostered, each half hour')}</h3>
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Nurses needed and rostered')}>
            <table className="results">
              <thead><tr><th>{tx('Time')}</th><th>{tx('Theatre')}</th><th>{tx('Recovery')}</th><th>{tx('Ward')}</th><th>{tx('Nurses needed')}</th><th>{tx('Nurses rostered')}</th><th>{tx('Anaesthetic techs needed / rostered')}</th><th>{tx('HCAs')}</th><th>{tx('Ward patients')}</th></tr></thead>
              <tbody>{day.slots.map((s: any) => (
                <tr key={s.start} className={s.short ? 'short' : undefined}>
                  <td>{hm(s.start)}</td><td>{s.theatreNurses}</td><td>{s.recoveryNurses}</td><td>{s.wardNurses}</td>
                  <td><strong>{s.nursesNeeded}</strong></td><td>{s.nursesRostered}{s.nursesRostered < s.nursesNeeded && <span className="pill red">{tx('short')}{' '}{s.nursesNeeded - s.nursesRostered}</span>}</td>
                  <td>{s.techniciansNeeded} / {s.techniciansRostered}</td><td>{s.assistantsRostered}</td><td>{s.wardPatients}{s.overPlaces && <span className="pill amber">{tx('over')}</span>}</td>
                </tr>))}</tbody>
            </table>
          </div>
          <p className="small muted">{tx('Theatre: nurses per running room. Recovery: first-stage patients ÷ patients per nurse. Ward: admission and second-stage patients ÷ patients per nurse. Patients marked for extra care (and those over the set age) count more. Change the numbers in Settings.')}</p>
        </>}
        <h3>{tx('Patients')}</h3>
        {day.patients.length === 0 ? <p className="muted">{tx('No patients booked.')}</p> :
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Patients and their day')}>
            <table className="results">
              <thead><tr><th>{tx('Patient')}</th><th>{tx('Procedure')}</th><th>{tx('Anaesthetic')}</th><th>{tx('Admit')}</th><th>{tx('Theatre')}</th><th>{tx('Expected home')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{day.patients.map((p: any) => (
                <tr key={p.bookingId}>
                  <td><Link to={`/patients/${p.patientId}`}>{p.patient}</Link><div className="small muted">{p.mrn} · {p.age} y{p.extraCare && <> · <span className="pill amber">{tx('extra care')}</span></>}</div></td>
                  <td>{p.procedure}<div className="small muted">{p.surgeon} · {p.room}</div></td>
                  <td>{ANAES[p.anaesthetic] ?? p.anaesthetic}</td>
                  <td>{hm(p.admit)}</td>
                  <td>{hm(p.theatreStart)}–{hm(p.theatreEnd)}</td>
                  <td>{hm(p.expectedDischarge)}{p.expectedSet && <span className="small muted">{' '}{tx('(set)')}</span>}{p.dischargedAt && <div className="small">{tx('Home')}{' '}{hm(p.dischargedAt)}{p.lateMinutes != null && <> · <span className="pill red">{p.lateMinutes}{' '}{tx('min late')}</span></>}</div>}{p.delayReason && <div className="small muted">{p.delayReason}</div>}</td>
                  <td>{p.stage ?? p.status}</td>
                  <td>{write && <div className="row">
                    <button className="btn btn-light btn-small" onClick={() => setAction({ kind: 'discharge', p })}>{tx('Discharge time')}</button>
                    <button className="btn btn-light btn-small" onClick={() => setAction({ kind: 'diet', p })}>{tx('Food order')}</button>
                    <button className="btn btn-light btn-small" onClick={() => setAction({ kind: 'handover', p })}>{tx('Add handover')}</button>
                  </div>}
                    <button className="btn btn-link" onClick={() => setAction({ kind: 'pathway', p })}>{tx('Pathway')}</button></td>
                </tr>))}</tbody>
            </table>
          </div>}
        <h3>{tx('Rostered')}</h3>
        {day.staff.length === 0 ? <p className="muted">{tx('No one rostered.')}</p> :
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Staff rostered')}>
            <table className="results">
              <thead><tr><th>{tx('Name')}</th><th>{tx('Role')}</th><th>{tx('Hours')}</th><th>{tx('Current skills')}</th><th>{tx('Out of date')}</th></tr></thead>
              <tbody>{day.staff.map((s: any) => (
                <tr key={s.staffId}><td>{s.name}</td><td>{ROLE[s.role] ?? s.role}</td><td>{s.hours}</td><td>{s.skills.join(', ') || '—'}</td>
                  <td>{s.outOfDate.length === 0 ? <span className="pill green">{tx('Up to date')}</span> : s.outOfDate.map((o: string) => <div key={o}><span className="pill red">{o}</span></div>)}</td></tr>))}</tbody>
            </table>
          </div>}
        <SkillOnShift date={date} />
      </>}
      {action?.kind === 'discharge' && <DischargeForm p={action.p} onClose={() => setAction(null)} onSaved={() => { setAction(null); load(); }} />}
      {action?.kind === 'diet' && <DietForm bookingId={action.p.bookingId} title={action.p.patient} onClose={() => setAction(null)} onSaved={() => { setAction(null); load(); }} />}
      {action?.kind === 'handover' && <HandoverForm date={date} patient={action.p} onClose={() => setAction(null)} onSaved={() => { setAction(null); load(); }} />}
      {action?.kind === 'pathway' && <PatientPathway bookingId={action.p.bookingId} procedure={action.p.procedure} title={action.p.patient} onClose={() => { setAction(null); load(); }} />}
    </section>
  );
}

function SkillOnShift({ date }: { date: string }) {
  const [skills, setSkills] = useState<string[]>([]);
  const [skill, setSkill] = useState('');
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { nursingMeta().then((m) => setSkills(m.skills)).catch(() => setSkills([])); }, []);
  useEffect(() => { setRows(null); }, [date]);
  const find = async () => { setErrors([]); try { setRows(await api<any[]>(`/api/nursing/skills?date=${date}&skill=${encodeURIComponent(skill)}`)); } catch (e) { setErrors(errs(e)); } };
  return (
    <div className="stack no-print">
      <h3>{tx('Who on shift can…')}</h3>
      <div className="row"><label className="inline">{tx('Skill')}{' '}<select value={skill} onChange={(e) => setSkill(e.target.value)}><option value="">{tx('Choose…')}</option>{skills.map((s) => <option key={s}>{s}</option>)}</select></label>
        <button type="button" className="btn btn-light btn-small" disabled={!skill} onClick={find}>{tx('Find')}</button></div>
      <Errors list={errors} />
      {rows && (rows.length === 0 ? <p className="muted">{tx('No one rostered on this day has a current')}{' '}{skill}{' '}{tx('record.')}</p> :
        <ul className="plain">{rows.map((r) => <li key={r.staffId}><strong>{r.name}</strong> ({ROLE[r.role] ?? r.role}) {r.hours}{r.expiresOn && <span className="small muted">{' '}{tx('– current to')}{' '}{formatDate(r.expiresOn)}</span>}</li>)}</ul>)}
    </div>
  );
}

function DischargeForm({ p, onClose, onSaved }: { p: any; onClose: () => void; onSaved: () => void }) {
  const [meta, setMeta] = useState<any | null>(null);
  const [f, setF] = useState({ expected: p.expectedSet ? hm(p.expectedDischarge) : '', extraCare: p.extraCare, delayReason: p.delayReason ?? '', delayNote: p.delayNote ?? '' });
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { nursingMeta().then(setMeta).catch((e) => setErrors(errs(e))); }, []);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api('/api/nursing/discharge', { method: 'PUT', body: { bookingId: p.bookingId, expectedTime: f.expected || null, extraCare: f.extraCare, delayReason: f.delayReason || null, delayNote: f.delayNote || null } }); onSaved(); }
    catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Discharge – {0}', p.patient)} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <p className="muted">{tx('Worked out from the list: home about')}{' '}{hm(p.expectedDischarge)}{tx('. Set a time to override it; leave blank to keep the worked-out time.')}</p>
        <div className="form-grid">
          <label>{tx('Expected home time')}<input type="time" value={f.expected} onChange={(e) => setF({ ...f, expected: e.target.value })} /></label>
          <label>{tx('Delay reason (if late)')}<select value={f.delayReason} onChange={(e) => setF({ ...f, delayReason: e.target.value })}><option value="">{tx('None')}</option>{meta?.delayReasons.map((r: string) => <option key={r}>{r}</option>)}</select></label>
        </div>
        <label className="check"><input type="checkbox" checked={f.extraCare} onChange={(e) => setF({ ...f, extraCare: e.target.checked })} />{' '}{tx('Needs extra nursing care (counts more in the staffing numbers)')}</label>
        <label>{tx('Note')}<textarea rows={2} value={f.delayNote} onChange={(e) => setF({ ...f, delayNote: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save discharge')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

export function DietForm({ bookingId, title, current, onClose, onSaved }: { bookingId: string; title: string; current?: any; onClose: () => void; onSaved: () => void }) {
  const [meta, setMeta] = useState<any | null>(null);
  const [f, setF] = useState({ diet: current?.diet ?? 'Normal', extras: (current?.extras ?? '').split(', ').filter(Boolean) as string[], drink: current?.drink ?? '', nilByMouth: current?.nilByMouth ?? false, notes: current?.notes ?? '' });
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { nursingMeta().then(setMeta).catch((e) => setErrors(errs(e))); }, []);
  const toggle = (x: string) => setF({ ...f, extras: f.extras.includes(x) ? f.extras.filter((y) => y !== x) : [...f.extras, x] });
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api('/api/nursing/diet', { method: 'PUT', body: { bookingId, diet: f.diet, extras: f.extras, drink: f.drink || null, nilByMouth: f.nilByMouth, notes: f.notes || null } }); onSaved(); }
    catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Food and drink – {0}', title)} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <p className="muted">{tx('Allergies come from the patient\'s alerts and print on the kitchen sheet – record a new allergy as an alert on the patient.')}</p>
        <div className="form-grid">
          <label>{tx('Diet')}<select value={f.diet} onChange={(e) => setF({ ...f, diet: e.target.value })}>{meta?.diets.map((d: string) => <option key={d}>{d}</option>)}</select></label>
          <label>{tx('Drink')}<input value={f.drink} placeholder={tx('e.g. Tea, milk, no sugar')} onChange={(e) => setF({ ...f, drink: e.target.value })} /></label>
        </div>
        <fieldset><legend>{tx('Extra needs')}</legend><div className="row">{meta?.extras.map((x: string) => <label key={x} className="check"><input type="checkbox" checked={f.extras.includes(x)} onChange={() => toggle(x)} /> {x}</label>)}</div></fieldset>
        <label className="check"><input type="checkbox" checked={f.nilByMouth} onChange={(e) => setF({ ...f, nilByMouth: e.target.checked })} />{' '}{tx('Nil by mouth until told')}</label>
        <label>{tx('Notes')}<textarea rows={2} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save food order')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function HandoverForm({ date, patient, onClose, onSaved }: { date: string; patient?: any; onClose: () => void; onSaved: () => void }) {
  const [meta, setMeta] = useState<any | null>(null);
  const [f, setF] = useState({ area: patient ? 'Ward' : 'Shift', priority: 'Routine', situation: '', background: '', assessment: '', recommendation: '', ongoing: false });
  const [errors, setErrors] = useState<string[]>([]);
  const site = useSite();
  useEffect(() => { nursingMeta().then(setMeta).catch((e) => setErrors(errs(e))); }, []);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try {
      await api('/api/nursing/handover', { body: { patientId: patient?.patientId ?? null, bookingId: patient?.bookingId ?? null, date, area: f.area, priority: f.priority, situation: f.situation,
        background: f.background || null, assessment: f.assessment || null, recommendation: f.recommendation || null, ongoing: f.ongoing, siteId: site || null } });
      onSaved();
    } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={patient ? `Handover – ${patient.patient}` : tx('Handover note for the unit')} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <div className="form-grid">
          <label>{tx('Area')}<select value={f.area} onChange={(e) => setF({ ...f, area: e.target.value })}>{meta?.areas.filter((a: string) => patient || a === 'Shift').map((a: string) => <option key={a}>{a}</option>)}</select></label>
          <label>{tx('Priority')}<select value={f.priority} onChange={(e) => setF({ ...f, priority: e.target.value })}>{meta?.priorities.map((a: string) => <option key={a}>{a}</option>)}</select></label>
        </div>
        <label>{tx('Situation')}<textarea rows={2} value={f.situation} onChange={(e) => setF({ ...f, situation: e.target.value })} /></label>
        <label>{tx('Background')}<textarea rows={2} value={f.background} onChange={(e) => setF({ ...f, background: e.target.value })} /></label>
        <label>{tx('Assessment')}<textarea rows={2} value={f.assessment} onChange={(e) => setF({ ...f, assessment: e.target.value })} /></label>
        <label>{tx('Recommendation')}<textarea rows={2} value={f.recommendation} onChange={(e) => setF({ ...f, recommendation: e.target.value })} /></label>
        <label className="check"><input type="checkbox" checked={f.ongoing} onChange={(e) => setF({ ...f, ongoing: e.target.checked })} />{' '}{tx('Ongoing – show on later sheets until ended')}</label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save handover')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

// ------------------------------------------------------------------ handover sheet
function Entry({ n, onAck, onEnd }: { n: any; onAck?: (id: string) => void; onEnd?: (id: string) => void }) {
  return (
    <div className={`handover-entry ${n.priority}`}>
      <div className="small muted">{n.area} · {n.priority}{n.ongoing && !n.endedAt ? tx(' · ongoing') : ''} · {nzDateTime(n.writtenAt)} {n.writtenBy}</div>
      <div><strong>S</strong> {n.situation}</div>
      {n.background && <div><strong>B</strong> {n.background}</div>}
      {n.assessment && <div><strong>A</strong> {n.assessment}</div>}
      {n.recommendation && <div><strong>R</strong> {n.recommendation}</div>}
      <div className="row">
        {n.acknowledgedAt ? <span className="small muted">{tx('Read by')}{' '}{n.acknowledgedBy} {nzDateTime(n.acknowledgedAt)}</span> : onAck && <button className="btn btn-light btn-small" onClick={() => onAck(n.id)}>{tx('Acknowledge')}</button>}
        {n.ongoing && !n.endedAt && onEnd && <button className="btn btn-link" onClick={() => onEnd(n.id)}>{tx('End ongoing')}</button>}
      </div>
    </div>
  );
}

function Handover({ date, onDate }: { date: string; onDate: (d: string) => void }) {
  const { can } = useSession();
  const write = can(Perm.NursingWrite);
  const [sheet, setSheet] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [adding, setAdding] = useState<any | 'unit' | null>(null);
  const site = useSite();
  const load = useCallback(() => { api<any>(`/api/nursing/handover?date=${date}${sq(site)}`).then(setSheet).catch((e) => setErrors(errs(e))); }, [date, site]);
  useEffect(() => { setSheet(null); setErrors([]); load(); }, [load]);
  const act = async (path: string) => { setErrors([]); try { await api(path, { body: {} }); load(); } catch (e) { setErrors(errs(e)); } };
  const ack = write ? (id: string) => act(`/api/nursing/handover/${id}/acknowledge`) : undefined;
  const end = write ? (id: string) => act(`/api/nursing/handover/${id}/end`) : undefined;
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Handover sheet –')}{' '}{formatDate(date)}</h2><DayPicker date={date} onChange={onDate} /></div>
      <div className="row no-print">{write && <button className="btn btn-primary btn-small" onClick={() => setAdding('unit')}>{tx('Note for the unit')}</button>}<button className="btn btn-light btn-small" onClick={() => window.print()}>{tx('Print sheet')}</button></div>
      <Errors list={errors} />
      {!sheet ? <p>{tx('Loading…')}</p> : <>
        {sheet.warnings.length > 0 && <div className="notice warn" role="status"><ul>{sheet.warnings.map((w: string) => <li key={w}>{w}</li>)}</ul></div>}
        <p className="small muted">{sheet.unacknowledged}{' '}{tx('entr')}{sheet.unacknowledged === 1 ? 'y' : tx('ies')}{' '}{tx('not yet acknowledged.')}</p>
        {sheet.shiftNotes.length > 0 && <div className="card inset stack"><h3>{tx('The unit')}</h3>{sheet.shiftNotes.map((n: any) => <Entry key={n.id} n={n} onAck={ack} onEnd={end} />)}</div>}
        {sheet.patients.length === 0 ? <p className="muted">{tx('No patients on the lists.')}</p> : sheet.patients.map((sp: any) => (
          <div key={sp.plan.bookingId} className="card inset stack">
            <div className="row-between"><h3><Link to={`/patients/${sp.plan.patientId}`}>{sp.plan.patient}</Link> <span className="small muted">{sp.plan.mrn} · {sp.plan.age} y</span></h3>
              {write && <button className="btn btn-light btn-small" onClick={() => setAdding(sp.plan)}>{tx('Add handover')}</button>}</div>
            <div className="small">{sp.plan.procedure} · {sp.plan.anaesthetic} · {sp.plan.surgeon}{' '}{tx('· theatre')}{' '}{hm(sp.plan.theatreStart)}{' '}{tx('· home about')}{' '}{hm(sp.plan.expectedDischarge)} · {sp.plan.stage ?? sp.plan.status}</div>
            {sp.alerts.length > 0 && <div>{sp.alerts.map((a: string) => <span key={a} className="pill red">{a}</span>)}</div>}
            <div className="small">{tx('Food:')}{' '}{sp.nilByMouth ? <strong>{tx('Nil by mouth')}</strong> : sp.diet ?? <span className="muted">{tx('no order')}</span>}{sp.pathway && <>{' '}{tx('· Pathway:')}{' '}{sp.pathway}{sp.pathwayOutstanding > 0 && <span className="pill amber">{sp.pathwayOutstanding}{' '}{tx('to do')}</span>}</>}{sp.loans.length > 0 && <>{' '}{tx('· On loan:')}{' '}{sp.loans.join(', ')}</>}</div>
            {sp.notes.length === 0 ? <p className="small muted">{tx('No handover entries.')}</p> : sp.notes.map((n: any) => <Entry key={n.id} n={n} onAck={ack} onEnd={end} />)}
          </div>))}
      </>}
      {adding && <HandoverForm date={date} patient={adding === 'unit' ? undefined : adding} onClose={() => setAdding(null)} onSaved={() => { setAdding(null); load(); }} />}
    </section>
  );
}

// ------------------------------------------------------------------ kitchen sheet
function Kitchen({ date, onDate }: { date: string; onDate: (d: string) => void }) {
  const { can } = useSession();
  const write = can(Perm.NursingWrite);
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [editing, setEditing] = useState<any | null>(null);
  const site = useSite();
  const load = useCallback(() => { api<any[]>(`/api/nursing/kitchen?date=${date}${sq(site)}`).then(setRows).catch((e) => setErrors(errs(e))); }, [date, site]);
  useEffect(() => { setRows(null); setErrors([]); load(); }, [load]);
  const served = async (id: string) => { setErrors([]); try { await api(`/api/nursing/diet/${id}/served`, { body: {} }); load(); } catch (e) { setErrors(errs(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Kitchen sheet –')}{' '}{formatDate(date)}</h2><DayPicker date={date} onChange={onDate} /></div>
      <div className="row no-print"><button className="btn btn-light btn-small" onClick={() => window.print()}>{tx('Print sheet')}</button></div>
      <Errors list={errors} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No patients on the lists.')}</p> :
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Kitchen sheet')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Out of theatre')}</th><th>{tx('Diet')}</th><th>{tx('Extra needs')}</th><th>{tx('Drink')}</th><th>{tx('Allergies')}</th><th>{tx('Notes')}</th><th>{tx('Served')}</th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.bookingId}>
                <td>{r.patient}<div className="small muted">{r.mrn} · {r.room}</div></td>
                <td>{hm(r.theatreEnd)}</td>
                <td>{r.nilByMouth ? <span className="pill red">{tx('Nil by mouth')}</span> : r.diet ?? <span className="muted">{tx('No order')}{r.previousDiet && <div className="small">{tx('Last time:')}{' '}{r.previousDiet}</div>}</span>}</td>
                <td>{r.extras ?? '—'}</td><td>{r.drink ?? '—'}</td>
                <td>{r.allergies.length === 0 ? '—' : r.allergies.map((a: string) => <div key={a}><span className="pill red">{a}</span></div>)}</td>
                <td className="small">{r.notes ?? ''}</td>
                <td>{r.served ? <span className="pill green">{tx('Served')}</span> : write && <div className="row no-print">
                  <button className="btn btn-light btn-small" onClick={() => setEditing(r)}>{r.diet ? tx('Change') : tx('Order')}</button>
                  {r.diet && !r.nilByMouth && <button className="btn btn-light btn-small" onClick={() => served(r.bookingId)}>{tx('Served')}</button>}</div>}</td>
              </tr>))}</tbody>
          </table>
        </div>}
      {editing && <DietForm bookingId={editing.bookingId} title={editing.patient} current={editing} onClose={() => setEditing(null)} onSaved={() => { setEditing(null); load(); }} />}
    </section>
  );
}

// ------------------------------------------------------------------ capacity and discharge report
function Capacity() {
  const [range, setRange] = useState({ from: addDays(todayIso(), -27), to: todayIso() });
  const [r, setR] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const site = useSite();
  const load = useCallback(() => { setErrors([]); setR(null); api<any>(`/api/nursing/capacity?from=${range.from}&to=${range.to}${sq(site)}`).then(setR).catch((e) => setErrors(errs(e))); }, [range, site]);
  useEffect(() => { load(); }, [load]);
  const totals = r ? r.days.reduce((a: any, d: any) => ({ patients: a.patients + d.patients, late: a.late + d.late, onTime: a.onTime + d.onTime, dna: a.dna + d.didNotAttend, cancelled: a.cancelled + d.cancelledOnDay }), { patients: 0, late: 0, onTime: 0, dna: 0, cancelled: 0 }) : null;
  return (
    <section className="card stack">
      <h2>{tx('Day capacity and discharge delays')}</h2>
      <div className="row no-print"><label className="inline">{tx('From')}{' '}<input type="date" value={range.from} onChange={(e) => setRange({ ...range, from: e.target.value })} /></label>
        <label className="inline">{tx('To')}{' '}<input type="date" value={range.to} onChange={(e) => setRange({ ...range, to: e.target.value })} /></label></div>
      <Errors list={errors} />
      {!r ? <p>{tx('Loading…')}</p> : <>
        <div className="tiles">
          <div className="tile"><span className="big">{totals.patients}</span>{tx('patients')}</div>
          <div className={`tile${totals.late > 0 ? ' warn' : ''}`}><span className="big">{totals.late}</span>{tx('late discharges')}</div>
          <div className="tile"><span className="big">{totals.onTime}</span>{tx('home on time')}</div>
          <div className="tile"><span className="big">{totals.dna}</span>{tx('did not attend')}</div>
          <div className="tile"><span className="big">{totals.cancelled}</span>{tx('cancelled on the day')}</div>
        </div>
        <div className="grid-2">
          <div className="stack"><h3>{tx('Why discharges were late')}</h3>{r.lateReasons.length === 0 ? <p className="muted">{tx('No late discharges.')}</p> :
            <table className="results"><thead><tr><th>{tx('Reason')}</th><th>{tx('Patients')}</th></tr></thead><tbody>{r.lateReasons.map((x: any) => <tr key={x.reason}><td>{x.reason}</td><td>{x.count}</td></tr>)}</tbody></table>}</div>
          <div className="stack"><h3>{tx('Late discharges by surgeon')}</h3>{r.bySurgeon.length === 0 ? <p className="muted">{tx('No discharges yet.')}</p> :
            <table className="results"><thead><tr><th>{tx('Surgeon')}</th><th>{tx('Discharges')}</th><th>{tx('Late')}</th><th>{tx('Average minutes late')}</th></tr></thead><tbody>{r.bySurgeon.map((x: any) => <tr key={x.surgeon}><td>{x.surgeon || '—'}</td><td>{x.discharges}</td><td>{x.late}</td><td>{x.late > 0 ? x.averageLateMinutes : '—'}</td></tr>)}</tbody></table>}</div>
        </div>
        <h3>{tx('Average time in the unit by anaesthetic')}</h3>
        {r.stay.length === 0 ? <p className="muted">{tx('No discharges yet.')}</p> :
          <table className="results"><thead><tr><th>{tx('Anaesthetic')}</th><th>{tx('Patients')}</th><th>{tx('Average stay')}</th></tr></thead><tbody>{r.stay.map((x: any) => <tr key={x.anaesthetic}><td>{ANAES[x.anaesthetic] ?? x.anaesthetic}</td><td>{x.patients}</td><td>{Math.floor(x.averageMinutes / 60)} h {x.averageMinutes % 60}{' '}{tx('min')}</td></tr>)}</tbody></table>}
        <h3>{tx('Average patients in the unit by hour (out of')}{' '}{r.wardPlaces}{' '}{tx('places)')}</h3>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Patients by hour')}>
          <table className="results"><thead><tr>{r.hourlyAverage.map((_: number, i: number) => <th key={i}>{String(r.firstHour + i).padStart(2, '0')}:00</th>)}</tr></thead>
            <tbody><tr>{r.hourlyAverage.map((n: number, i: number) => <td key={i} className={n > r.wardPlaces ? 'warn-text' : undefined}>{n}</td>)}</tr></tbody></table>
        </div>
        <h3>{tx('Each day')}</h3>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Capacity each day')}>
          <table className="results"><thead><tr><th>{tx('Date')}</th><th>{tx('Patients')}</th><th>{tx('Did not attend')}</th><th>{tx('Cancelled on the day')}</th><th>{tx('Transferred')}</th><th>{tx('Busiest (ward)')}</th><th>{tx('Late')}</th><th>{tx('On time')}</th></tr></thead>
            <tbody>{r.days.map((d: any) => <tr key={d.date}><td>{formatDate(d.date)}</td><td>{d.patients}</td><td>{d.didNotAttend}</td><td>{d.cancelledOnDay}</td><td>{d.transferred}</td><td>{d.peakWard}{d.peakAt && <span className="small muted">{' '}{tx('at')}{' '}{hm(d.peakAt)}</span>}</td><td>{d.late}</td><td>{d.onTime}</td></tr>)}</tbody></table>
        </div>
      </>}
    </section>
  );
}

// ------------------------------------------------------------------ settings
const SETTINGS: [string, string, string][] = [
  ['theatreNurses', 'Nurses per running theatre or endoscopy room', '1'], ['anaestheticTechnicians', 'Anaesthetic technicians per room with an anaesthetist', '1'],
  ['stage1PatientsPerNurse', 'Recovery patients per nurse after general or regional', '0.5'], ['sedationPatientsPerNurse', 'Recovery patients per nurse after sedation', '0.5'],
  ['wardPatientsPerNurse', 'Ward (admission and stage 2) patients per nurse', '0.5'], ['admitMinutesBefore', 'Admit this many minutes before theatre', '5'],
  ['stage1MinutesGeneral', 'Recovery minutes – general', '5'], ['stage1MinutesRegional', 'Recovery minutes – regional', '5'], ['stage1MinutesSedation', 'Recovery minutes – sedation', '5'], ['stage1MinutesLocal', 'Recovery minutes – local', '5'],
  ['stage2MinutesGeneral', 'Stage 2 minutes – general', '5'], ['stage2MinutesRegional', 'Stage 2 minutes – regional', '5'], ['stage2MinutesSedation', 'Stage 2 minutes – sedation', '5'], ['stage2MinutesLocal', 'Stage 2 minutes – local', '5'],
  ['extraCareAge', 'Extra care from this age', '1'], ['extraCareFactor', 'Extra care workload (times)', '0.1'], ['minimumNurses', 'Minimum nurses whenever patients are in', '1'],
  ['wardPlaces', 'Ward places (recliners and beds)', '1'], ['lateDischargeMinutes', 'Late if home this many minutes after expected', '5'], ['dueSoonDays', 'Staff records due soon – days before expiry', '1'],
];

function Settings() {
  const [f, setF] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [saved, setSaved] = useState(false);
  const site = useSite();
  useEffect(() => { setF(null); api<any>(`/api/nursing/settings${site ? `?site=${site}` : ''}`).then(setF).catch((e) => setErrors(errs(e))); }, [site]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]); setSaved(false);
    const body: any = { dietOrderRequired: f.dietOrderRequired };
    for (const [k] of SETTINGS) body[k] = Number(f[k]);
    try { await api(`/api/nursing/settings${site ? `?site=${site}` : ''}`, { method: 'PUT', body }); setSaved(true); } catch (x) { setErrors(errs(x)); }
  };
  if (!f) return <section className="card"><Errors list={errors} />{errors.length === 0 && <p>{tx('Loading…')}</p>}</section>;
  return (
    <section className="card stack">
      <h2>{tx('Staffing rules and ward settings')}</h2>
      <p className="muted">{tx('BrightPAS uses these to suggest how many nurses each half hour needs. They are your own numbers – set them with the nurse manager. Clinical judgement always comes first.')}</p>
      <p className="muted">{site ? (f.siteId ? 'These rules are for the chosen campus.' : 'This campus uses the default rules; saving here gives it its own.') : tx('These are the default rules, used by every campus without its own.')}</p>
      <form className="stack" onSubmit={save}>
        <div className="form-grid">{SETTINGS.map(([k, label, step]) => <label key={k}>{label}<input type="number" step={step} min="0" value={f[k]} onChange={(e) => setF({ ...f, [k]: e.target.value })} /></label>)}</div>
        <label className="check"><input type="checkbox" checked={f.dietOrderRequired} onChange={(e) => setF({ ...f, dietOrderRequired: e.target.checked })} />{' '}{tx('Warn on the handover sheet when a patient has no food and drink order')}</label>
        <Errors list={errors} />
        {saved && <p className="notice" role="status">{tx('Settings saved.')}</p>}
        <div className="row"><button className="btn btn-primary">{tx('Save settings')}</button></div>
      </form>
    </section>
  );
}
