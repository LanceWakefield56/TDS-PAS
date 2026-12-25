import { useState } from 'react';
import { errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import PatientPicker from '../components/PatientPicker';
import { day, Form, localNow, num, post, Table, useFrame, useLoad, usePatient, warn, when } from '../components/SpecKit';
import { tx } from '../i18n';

// Flow, community and care (0.74.0, ADR 0091): patient flow command centre, home care and virtual wards, end of life
// (care plans, resuscitation decisions, deaths, mortuary, donation) and pastoral care (chaplaincy, volunteers, feedback).

const LEVELS: [string, string][] = [['Normal', 'Normal'], ['Busy', 'Busy'], ['Pressure', 'Pressure'], ['Critical', 'Critical']];
const levelPill = (l: string | null | undefined) => (l ? <span className={`pill ${l === 'Normal' ? 'green' : l === 'Busy' ? 'amber' : 'red'}`}>{tx(l)}</span> : '–');
const today = () => localNow().slice(0, 10);
const Stat = ({ n, label }: { n: React.ReactNode; label: string }) => <div className="stat"><strong>{n}</strong><span>{tx(label)}</span></div>;

export function FlowCentre() {
  const { can } = useSession();
  const f = useFrame('centre', [['centre', 'Command centre'], ['history', 'Escalation history']]);
  const v = useLoad<any>(f.current === 'centre' ? '/api/flow/centre' : null, f.tick);
  const hist = useLoad<any[]>(f.current === 'history' ? '/api/flow/history?days=30' : null, f.tick);
  const setLevel = (suggested?: string): Form => ({ title: tx('Set the escalation level'), button: 'Set level',
    fields: [{ k: 'level', label: 'Level', type: 'select', options: LEVELS, initial: suggested }, { k: 'reason', label: 'Reason', type: 'textarea' }, { k: 'actions', label: 'Actions agreed (optional)', type: 'textarea' }],
    send: (x) => post('/api/flow/level', { level: x.level, reason: x.reason, actions: x.actions || null }) });
  const d = v.data;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Patient flow command centre')}</h1><p className="muted">{tx('Beds, ED, clinics and home care on one screen. BrightPAS suggests an escalation level; the duty manager sets it.')}</p></div>
      {f.head}{f.note}
      {v.error && <div className="error" role="alert">{v.error}</div>}
      {f.current === 'centre' && d && <div className="stack">
        <section className="card stack">
          <h2>{tx('Escalation level')}</h2>
          <p>{tx('Now:')} {levelPill(d.current?.level ?? 'Normal')} {d.current && <span className="small muted">{d.current.reason} – {d.current.by}, {nzDateTime(d.current.at)}</span>}</p>
          <p>{tx('Suggested from today’s figures:')} {levelPill(d.suggested)}</p>
          {d.current?.actions && <p className="small">{tx('Actions:')} {d.current.actions}</p>}
          {can(Perm.FlowManage) && <div className="row"><button className="btn" onClick={() => f.setForm(setLevel(d.suggested))}>{tx('Set the escalation level')}</button></div>}
        </section>
        {d.hasBeds && <section className="card stack">
          <h2>{tx('Beds')}</h2>
          <div className="stat-row"><Stat n={`${d.occupancyPercent}%`} label="occupied" /><Stat n={d.free} label="free beds" /><Stat n={d.dueOutToday} label="due home today" /><Stat n={d.pastExpected} label="past expected discharge" /><Stat n={d.waitingForBed} label="waiting for a bed" /><Stat n={d.bedWaitOverdue} label="waiting too long" /></div>
          {d.wards.length > 0 && <Table label="Ward capacity" heads={['Ward', 'Beds', 'Occupied', 'Free', 'Occupancy', 'Due home today']}>
            {d.wards.map((w: any) => <tr key={w.code}><td>{w.name}</td><td>{w.beds}</td><td>{w.occupied}</td><td>{w.free}</td><td>{w.busy ? warn(`${w.occupancyPercent}%`) : `${w.occupancyPercent}%`}</td><td>{w.dueOutToday}</td></tr>)}
          </Table>}
        </section>}
        <div className="stat-row">
          {d.hasEd && <><Stat n={d.inEd} label="in ED" /><Stat n={d.edWaitOverTarget} label="ED waits over target" /><Stat n={d.edStayOverTarget} label="ED stays over target" /></>}
          {d.hasClinics && <><Stat n={d.clinicsToday} label="clinics today" /><Stat n={d.clinicPatientsToday} label="clinic patients today" /><Stat n={d.clinicPatientsWaiting} label="waiting in clinic" /></>}
          {d.hasCommunity && <><Stat n={d.atHome} label="cared for at home" /><Stat n={d.homeContactsDue} label="home visits and calls due" /><Stat n={d.homeWarnings} label="home warning readings (24 h)" /></>}
        </div>
        {!d.hasBeds && !d.hasEd && !d.hasClinics && !d.hasCommunity && <p>{tx('Bed management, ED, outpatients or home care must be licensed for figures to show here.')}</p>}
      </div>}
      {f.current === 'history' && hist.data && (hist.data.length === 0 ? <p>{tx('No escalation changes in the last 30 days.')}</p> : <Table label="Escalation history" heads={['When', 'Level', 'Reason', 'Actions', 'By']}>
        {hist.data.map((h) => <tr key={h.id}><td>{nzDateTime(h.at)}</td><td>{levelPill(h.level)}</td><td>{h.reason}</td><td>{h.actions ?? '–'}</td><td>{h.by}</td></tr>)}
      </Table>)}
      {f.modal}
    </div>
  );
}

const READINGS: [string, string][] = [['HeartRate', 'Heart rate'], ['SpO2', 'Oxygen saturation (%)'], ['Temperature', 'Temperature (°C)'], ['RespRate', 'Breathing rate'], ['Systolic', 'Systolic blood pressure'], ['Weight', 'Weight (kg)']];

export function Community() {
  const { can } = useSession();
  const f = useFrame('patients', [['patients', 'Patients at home'], ['due', 'Visits and calls due'], ['warnings', 'Warning readings']]);
  const active = useLoad<any[]>('/api/community/active', f.tick);
  const due = useLoad<any[]>(f.current === 'due' ? '/api/community/due' : null, f.tick);
  const warnings = useLoad<any[]>(f.current === 'warnings' ? '/api/community/warnings?hours=48' : null, f.tick);
  const [openId, setOpenId] = useState<string | null>(null);
  const [tick, setTick] = useState(0);
  const detail = useLoad<any>(openId ? `/api/community/enrolments/${openId}` : null, f.tick + tick);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const [error, setError] = useState<string | null>(null);
  const names = new Map((active.data ?? []).map((r) => [r.enrolment.id as string, r.patient as string]));
  const act = async (fn: () => Promise<unknown>) => { setError(null); try { await fn(); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const enrol: Form = { title: tx('Enrol in home care or a virtual ward'), button: 'Enrol',
    fields: [{ k: 'kind', label: 'Type', type: 'select', options: [['VirtualWard', 'Virtual ward'], ['HomeCare', 'Home care']] }, { k: 'programme', label: 'Programme (e.g. Respiratory virtual ward)' }, { k: 'startedOn', label: 'Started', type: 'date', initial: today() },
      { k: 'plan', label: 'Care plan', type: 'textarea' }, { k: 'escalationPlan', label: 'When to escalate (optional)', type: 'textarea' }, { k: 'lead', label: 'Lead clinician (optional)' }],
    send: (v) => post('/api/community/enrolments', { patientId: patient!.id, kind: v.kind, programme: v.programme, startedOn: v.startedOn, plan: v.plan, escalationPlan: v.escalationPlan || null, lead: v.lead || null }) };
  const contact = (id: string): Form => ({ title: tx('Plan a visit or call'), button: 'Save',
    fields: [{ k: 'kind', label: 'Type', type: 'select', options: [['HomeVisit', 'Home visit'], ['Phone', 'Phone call'], ['Video', 'Video call']] }, { k: 'dueAt', label: 'When', type: 'datetime', initial: localNow() }],
    send: (v) => post(`/api/community/enrolments/${id}/contacts`, { kind: v.kind, dueAt: when(v.dueAt) }) });
  const reading = (id: string): Form => ({ title: tx('Add a home reading'), button: 'Save',
    fields: [{ k: 'kind', label: 'Reading', type: 'select', options: READINGS }, { k: 'value', label: 'Value', type: 'number' }, { k: 'at', label: 'Taken at', type: 'datetime', initial: localNow() }],
    send: (v) => post(`/api/community/enrolments/${id}/readings`, { kind: v.kind, value: num(v.value), at: when(v.at) }) });
  const e = detail.data?.enrolment;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Home care and virtual wards')}</h1><p className="muted">{tx('Patients cared for at home: their plan, planned visits and calls, and home readings with warning signs.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {f.current === 'patients' && <div className="stack">
        {can(Perm.CommWrite) && <div className="card stack"><PatientPicker value={patient} onChange={setPatient} />
          {patient && <div className="row"><button className="btn" onClick={() => f.setForm(enrol)}>{tx('Enrol in home care or a virtual ward')}</button></div>}</div>}
        {active.data && (active.data.length === 0 ? <p>{tx('Nobody is enrolled.')}</p> : <Table label="Patients at home" heads={['Patient', 'Programme', 'Started', 'Status', 'Lead', '']}>
          {active.data.map(({ enrolment: r, patient: name }) => <tr key={r.id}><td>{name}</td><td>{r.programme} <span className="small muted">{r.kind === 'VirtualWard' ? tx('Virtual ward') : tx('Home care')}</span></td><td>{day(r.startedOn)}</td>
            <td>{r.status === 'Escalated' ? warn(tx('Escalated')) : tx(r.status)}</td><td>{r.lead ?? '–'}</td><td><button className="btn btn-light btn-small" onClick={() => setOpenId(r.id)}>{tx('Open')}</button></td></tr>)}
        </Table>)}
        {openId && e && <section className="card stack">
          <h2>{names.get(e.id) ?? ''} – {e.programme}</h2>
          <p>{e.plan}</p>{e.escalationPlan && <p className="small">{tx('Escalate when:')} {e.escalationPlan}</p>}
          {can(Perm.CommWrite) && <div className="row">
            <button className="btn" onClick={() => f.setForm(reading(e.id))}>{tx('Add a home reading')}</button>
            <button className="btn btn-light" onClick={() => f.setForm(contact(e.id))}>{tx('Plan a visit or call')}</button>
            {e.status === 'Active' && <button className="btn btn-light" onClick={() => act(() => post(`/api/community/enrolments/${e.id}/status`, { status: 'Escalated' }))}>{tx('Escalate to hospital')}</button>}
            {e.status === 'Escalated' && <button className="btn btn-light" onClick={() => act(() => post(`/api/community/enrolments/${e.id}/status`, { status: 'Active' }))}>{tx('Back to home care')}</button>}
            <button className="btn btn-light" onClick={() => act(async () => { await post(`/api/community/enrolments/${e.id}/status`, { status: 'Discharged' }); setOpenId(null); })}>{tx('Discharge from home care')}</button>
          </div>}
          <Table label="Home readings" heads={['Taken', 'Reading', 'Value', 'Warning', 'By']}>
            {detail.data.readings.map((r: any) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{tx(READINGS.find(([k]) => k === r.kind)?.[1] ?? r.kind)}</td><td>{r.value}</td><td>{warn(r.warning)}</td><td>{r.by}</td></tr>)}
          </Table>
          <Table label="Visits and calls" heads={['Due', 'Type', 'Done', 'Note']}>
            {detail.data.contacts.map((c: any) => <tr key={c.id}><td>{nzDateTime(c.dueAt)}</td><td>{tx(c.kind)}</td><td>{c.doneAt ? `${nzDateTime(c.doneAt)} ${c.doneBy}` : '–'}</td><td>{c.note ?? '–'}</td></tr>)}
          </Table>
        </section>}
      </div>}
      {f.current === 'due' && due.data && (due.data.length === 0 ? <p>{tx('No visits or calls due.')}</p> : <Table label="Visits and calls due" heads={['Due', 'Patient', 'Type', '']}>
        {due.data.map((c) => <tr key={c.id}><td>{nzDateTime(c.dueAt)}</td><td>{names.get(c.enrolmentId) ?? '–'}</td><td>{tx(c.kind)}</td>
          <td>{can(Perm.CommWrite) && <button className="btn btn-small" onClick={() => act(() => post(`/api/community/contacts/${c.id}/done`, { note: null, close: false }))}>{tx('Mark done')}</button>}</td></tr>)}
      </Table>)}
      {f.current === 'warnings' && warnings.data && (warnings.data.length === 0 ? <p>{tx('No warning readings in the last 2 days.')}</p> : <Table label="Warning readings" heads={['Taken', 'Patient', 'Reading', 'Value', 'Warning']}>
        {warnings.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{names.get(r.enrolmentId) ?? '–'}</td><td>{tx(READINGS.find(([k]) => k === r.kind)?.[1] ?? r.kind)}</td><td>{r.value}</td><td>{warn(r.warning)}</td></tr>)}
      </Table>)}
      {f.modal}
    </div>
  );
}

const OUTCOMES: [string, string][] = [['Pending', 'Pending'], ['Proceeded', 'Proceeded'], ['NotSuitable', 'Not suitable'], ['Declined', 'Declined']];

export function EndOfLife() {
  const { can } = useSession();
  const clinical = can(Perm.EolView) || can(Perm.EolWrite);
  const f = useFrame(clinical ? 'patient' : 'mortuary', clinical ? [['patient', 'Patient'], ['reviews', 'Decisions due for review'], ['mortuary', 'Mortuary register'], ['donation', 'Donation referrals']] : [['mortuary', 'Mortuary register']]);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const [tick, setTick] = useState(0);
  const sum = useLoad<any>(f.current === 'patient' && patient ? `/api/endoflife/patients/${patient.id}` : null, f.tick + tick);
  const reviews = useLoad<any[]>(f.current === 'reviews' ? '/api/endoflife/reviews?days=14' : null, f.tick);
  const mortuary = useLoad<any[]>(f.current === 'mortuary' ? '/api/endoflife/mortuary' : null, f.tick);
  const donations = useLoad<any[]>(f.current === 'donation' ? '/api/endoflife/donations' : null, f.tick);
  const [error, setError] = useState<string | null>(null);
  const act = async (fn: () => Promise<unknown>) => { setError(null); try { await fn(); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const write = can(Perm.EolWrite);
  const s = sum.data;
  const planForm = (p?: any): Form => ({ title: tx('Advance care plan'), button: 'Save',
    fields: [{ k: 'wishes', label: 'Wishes (in the patient’s words)', type: 'textarea', initial: p?.wishes }, { k: 'preferredPlace', label: 'Preferred place of care and death (optional)', initial: p?.preferredPlace ?? '' },
      { k: 'spokesperson', label: 'Spokesperson or attorney (optional)', initial: p?.spokesperson ?? '' }, { k: 'documentRef', label: 'Where the signed plan is kept (optional)', initial: p?.documentRef ?? '' }, { k: 'reviewedOn', label: 'Reviewed on', type: 'date', initial: today() }],
    send: (v) => post('/api/endoflife/plans', { patientId: patient!.id, wishes: v.wishes, preferredPlace: v.preferredPlace || null, spokesperson: v.spokesperson || null, documentRef: v.documentRef || null, reviewedOn: v.reviewedOn }) });
  const resusForm: Form = { title: tx('Resuscitation decision'), button: 'Save decision',
    fields: [{ k: 'decision', label: 'Decision', type: 'select', options: [['ForCpr', 'For CPR'], ['NotForCpr', 'Not for CPR']] }, { k: 'limits', label: 'Other limits of treatment (optional)', type: 'textarea' },
      { k: 'reason', label: 'Clinical reason', type: 'textarea' }, { k: 'discussedWith', label: 'Discussed with' }, { k: 'reviewOn', label: 'Review by (optional)', type: 'date' }],
    send: (v) => post('/api/endoflife/resus', { patientId: patient!.id, decision: v.decision, limits: v.limits || null, reason: v.reason, discussedWith: v.discussedWith, reviewOn: v.reviewOn || null }) };
  const deathForm: Form = { title: tx('Record a death'), button: 'Record death',
    fields: [{ k: 'diedAt', label: 'Time of death', type: 'datetime', initial: localNow() }, { k: 'place', label: 'Place (ward or location)' }, { k: 'expected', label: 'Expected death', type: 'check', initial: 'true' },
      { k: 'verifiedAt', label: 'Verified at', type: 'datetime', initial: localNow() }, { k: 'coroner', label: 'Referred to the coroner', type: 'check', initial: 'false' }, { k: 'notes', label: 'Notes (optional)', type: 'textarea' }],
    send: (v) => post('/api/endoflife/deaths', { patientId: patient!.id, diedAt: when(v.diedAt), place: v.place, expected: v.expected === 'true', verifiedAt: when(v.verifiedAt), coronerReferred: v.coroner === 'true', notes: v.notes || null }) };
  const donationForm = (d?: any): Form => ({ title: tx(d ? 'Update donation referral' : 'Refer for donation'), button: 'Save',
    fields: [{ k: 'kind', label: 'Type', type: 'select', options: [['Organ', 'Organ'], ['Tissue', 'Tissue'], ['Eye', 'Eye']], initial: d?.kind }, { k: 'coordinator', label: 'Donation coordinator (optional)', initial: d?.coordinator ?? '' },
      { k: 'outcome', label: 'Outcome', type: 'select', options: OUTCOMES, initial: d?.outcome }, { k: 'note', label: 'Note (optional)', type: 'textarea', initial: d?.note ?? '' }],
    send: (v) => post('/api/endoflife/donations', { id: d?.id ?? null, patientId: d?.patientId ?? patient!.id, kind: v.kind, coordinator: v.coordinator || null, outcome: v.outcome, note: v.note || null }) });
  const mortForm = (d: any): Form => ({ title: tx('Mortuary'), button: 'Save',
    fields: [{ k: 'in', label: 'Into the mortuary', type: 'datetime', initial: d.mortuaryIn ? localIso(d.mortuaryIn) : localNow() }, { k: 'place', label: 'Place (fridge or bay)', initial: d.mortuaryPlace ?? '' },
      { k: 'certifiedBy', label: 'Certified by (doctor, or coroner’s release)', initial: d.certifiedBy ?? '' }, { k: 'releasedAt', label: 'Released at (when released)', type: 'datetime', initial: d.releasedAt ? localIso(d.releasedAt) : '' }, { k: 'releasedTo', label: 'Released to (e.g. funeral director)', initial: d.releasedTo ?? '' }],
    send: (v) => post(`/api/endoflife/mortuary/${d.id}`, { in: v.in ? when(v.in) : null, place: v.place || null, certifiedBy: v.certifiedBy || null, releasedAt: v.releasedAt ? when(v.releasedAt) : null, releasedTo: v.releasedTo || null }) });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('End of life, deaths and donation')}</h1><p className="muted">{tx('Advance care plans, resuscitation decisions, recording a death, the mortuary register and donation referrals. Clinicians decide; BrightPAS records.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {f.current === 'patient' && <div className="stack">
        <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
        {patient && s && <>
          {s.death && <div className="notice" role="status">{tx('Died')} {nzDateTime(s.death.diedAt)} – {s.death.place}{s.death.coronerReferred ? ` (${tx('coroner')})` : ''}</div>}
          <section className="card stack">
            <h2>{tx('Resuscitation decision')}</h2>
            {s.resus ? <p><strong>{s.resus.decision === 'NotForCpr' ? tx('Not for CPR') : tx('For CPR')}</strong> – {s.resus.reason}{s.resus.limits && <><br />{tx('Limits:')} {s.resus.limits}</>}<br />
              <span className="small muted">{s.resus.madeBy}, {nzDateTime(s.resus.madeAt)}; {tx('discussed with')} {s.resus.discussedWith}; {tx('review by')} {day(s.resus.reviewOn)}</span></p> : <p>{tx('No resuscitation decision recorded.')}</p>}
            {write && !s.death && <div className="row"><button className="btn" onClick={() => f.setForm(resusForm)}>{tx('Record a resuscitation decision')}</button>
              {s.resus && <button className="btn btn-light" onClick={() => act(() => post(`/api/endoflife/resus/${s.resus.id}/end`, { reason: 'Reviewed and withdrawn' }))}>{tx('Withdraw decision')}</button>}</div>}
          </section>
          <section className="card stack">
            <h2>{tx('Advance care plan')}</h2>
            {s.plan ? <p>{s.plan.wishes}<br /><span className="small muted">{tx('Preferred place:')} {s.plan.preferredPlace ?? '–'}; {tx('spokesperson:')} {s.plan.spokesperson ?? '–'}; {tx('reviewed')} {day(s.plan.reviewedOn)}</span></p> : <p>{tx('No advance care plan recorded.')}</p>}
            {write && <div className="row"><button className="btn btn-light" onClick={() => f.setForm(planForm(s.plan))}>{tx(s.plan ? 'Update the plan' : 'Add an advance care plan')}</button></div>}
          </section>
          {write && <div className="row">
            {!s.death && <button className="btn btn-light" onClick={() => f.setForm(deathForm)}>{tx('Record a death')}</button>}
            <button className="btn btn-light" onClick={() => f.setForm(donationForm())}>{tx('Refer for donation')}</button>
          </div>}
          {s.pastResus.length > 0 && <Table label="Earlier decisions" heads={['Made', 'Decision', 'Ended', 'Why']}>
            {s.pastResus.map((o: any) => <tr key={o.id}><td>{nzDateTime(o.madeAt)}</td><td>{o.decision === 'NotForCpr' ? tx('Not for CPR') : tx('For CPR')}</td><td>{nzDateTime(o.endedAt)}</td><td>{o.endReason}</td></tr>)}
          </Table>}
        </>}
      </div>}
      {f.current === 'reviews' && reviews.data && (reviews.data.length === 0 ? <p>{tx('No decisions due for review in the next 14 days.')}</p> : <Table label="Decisions due for review" heads={['Review by', 'Patient', 'Decision', 'Made by']}>
        {reviews.data.map(({ order: o, patient: name }) => <tr key={o.id}><td>{warn(day(o.reviewOn))}</td><td>{name}</td><td>{o.decision === 'NotForCpr' ? tx('Not for CPR') : tx('For CPR')}</td><td>{o.madeBy}</td></tr>)}
      </Table>)}
      {f.current === 'mortuary' && mortuary.data && (mortuary.data.length === 0 ? <p>{tx('No deaths in the last 30 days.')}</p> : <Table label="Mortuary register" heads={['Died', 'Patient', 'Place', 'Coroner', 'In mortuary', 'Released', '']}>
        {mortuary.data.map(({ death: d, patient: name }) => <tr key={d.id}><td>{nzDateTime(d.diedAt)}</td><td>{name}</td><td>{d.place}</td><td>{d.coronerReferred ? warn(tx('Yes')) : tx('No')}</td>
          <td>{d.mortuaryIn ? `${nzDateTime(d.mortuaryIn)} ${d.mortuaryPlace ?? ''}` : '–'}</td><td>{d.releasedAt ? `${nzDateTime(d.releasedAt)} – ${d.releasedTo}` : '–'}</td>
          <td>{(write || can(Perm.EolMortuary)) && <button className="btn btn-light btn-small" onClick={() => f.setForm(mortForm(d))}>{tx('Update')}</button>}</td></tr>)}
      </Table>)}
      {f.current === 'donation' && donations.data && (donations.data.length === 0 ? <p>{tx('No donation referrals.')}</p> : <Table label="Donation referrals" heads={['Referred', 'Patient', 'Type', 'Coordinator', 'Outcome', '']}>
        {donations.data.map(({ referral: d, patient: name }) => <tr key={d.id}><td>{nzDateTime(d.referredAt)}</td><td>{name}</td><td>{tx(d.kind)}</td><td>{d.coordinator ?? '–'}</td>
          <td>{d.outcome === 'Pending' ? warn(tx('Pending')) : tx(OUTCOMES.find(([k]) => k === d.outcome)?.[1] ?? d.outcome)}</td><td>{write && <button className="btn btn-light btn-small" onClick={() => f.setForm(donationForm(d))}>{tx('Update')}</button>}</td></tr>)}
      </Table>)}
      {f.modal}
    </div>
  );
}

const localIso = (iso: string) => { const d = new Date(iso); d.setMinutes(d.getMinutes() - d.getTimezoneOffset()); return d.toISOString().slice(0, 16); };

export function Pastoral() {
  const { can } = useSession();
  const f = useFrame('requests', [['requests', 'Chaplaincy requests'], ['volunteers', 'Volunteers'], ['feedback', 'Compliments and feedback']]);
  const requests = useLoad<any[]>(f.current === 'requests' ? '/api/pastoral/requests' : null, f.tick);
  const vols = useLoad<any[]>(f.current === 'volunteers' ? '/api/pastoral/volunteers' : null, f.tick);
  const fb = useLoad<any>(f.current === 'feedback' ? '/api/pastoral/responses?days=90' : null, f.tick);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const ask = can(Perm.PastRequest) || can(Perm.PastManage);
  const manage = can(Perm.PastManage);
  const reqForm: Form = { title: tx('Ask for a chaplain'), button: 'Send request',
    fields: [{ k: 'faith', label: 'Faith or belief (optional)' }, { k: 'request', label: 'What the patient or whānau would like', type: 'textarea' }, { k: 'urgent', label: 'Urgent (end of life)', type: 'check', initial: 'false' }],
    send: (v) => post('/api/pastoral/requests', { patientId: patient!.id, faith: v.faith || null, request: v.request, urgent: v.urgent === 'true' }) };
  const visitForm = (id: string): Form => ({ title: tx('Record a visit'), button: 'Save',
    fields: [{ k: 'note', label: 'Note (optional)', type: 'textarea' }, { k: 'close', label: 'No more visits needed', type: 'check', initial: 'false' }],
    send: (v) => post(`/api/pastoral/requests/${id}/visited`, { note: v.note || null, close: v.close === 'true' }) });
  const volForm = (x?: any): Form => ({ title: tx(x ? 'Change volunteer' : 'Add a volunteer'), button: 'Save',
    fields: [{ k: 'name', label: 'Name', initial: x?.name }, { k: 'phone', label: 'Phone (optional)', initial: x?.phone ?? '' }, { k: 'roles', label: 'Roles (e.g. ward visitor, guide)', initial: x?.roles },
      { k: 'checkedOn', label: 'Safety check done on', type: 'date', initial: x?.checkedOn ?? '' }, { k: 'checkExpires', label: 'Safety check expires', type: 'date', initial: x?.checkExpires ?? '' }, { k: 'isActive', label: 'Active', type: 'check', initial: String(x?.isActive ?? true) }],
    send: (v) => post('/api/pastoral/volunteers', { id: x?.id ?? null, name: v.name, phone: v.phone || null, roles: v.roles, checkedOn: v.checkedOn || null, checkExpires: v.checkExpires || null, isActive: v.isActive === 'true' }) });
  const shiftForm = (id: string): Form => ({ title: tx('Log volunteer hours'), button: 'Save',
    fields: [{ k: 'date', label: 'Date', type: 'date', initial: today() }, { k: 'hours', label: 'Hours', type: 'number', initial: '3' }, { k: 'area', label: 'Area' }],
    send: (v) => post(`/api/pastoral/volunteers/${id}/shifts`, { date: v.date, hours: Number(v.hours), area: v.area }) });
  const fbForm: Form = { title: tx('Record a compliment or feedback'), button: 'Save',
    fields: [{ k: 'kind', label: 'Type', type: 'select', options: [['Compliment', 'Compliment'], ['Survey', 'Survey response']] }, { k: 'area', label: 'Ward or area' }, { k: 'rating', label: 'Rating 1–5 (optional)', type: 'number' },
      { k: 'recommend', label: 'Would recommend', type: 'select', options: [['', 'Not asked'], ['true', 'Yes'], ['false', 'No']] }, { k: 'comment', label: 'Comment (optional)', type: 'textarea' }, { k: 'staff', label: 'Staff named (optional)' }],
    send: (v) => post('/api/pastoral/responses', { kind: v.kind, area: v.area, rating: num(v.rating), wouldRecommend: v.recommend === '' ? null : v.recommend === 'true', comment: v.comment || null, staffNamed: v.staff || null, patientId: null }) };
  const st = fb.data?.stats;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Chaplaincy, volunteers and feedback')}</h1><p className="muted">{tx('Requests for a chaplain or spiritual care, the volunteer register with safety checks and hours, and compliments and patient feedback.')}</p></div>
      {f.head}{f.note}
      {f.current === 'requests' && <div className="stack">
        {ask && <div className="card stack"><PatientPicker value={patient} onChange={setPatient} />{patient && <div className="row"><button className="btn" onClick={() => f.setForm(reqForm)}>{tx('Ask for a chaplain')}</button></div>}</div>}
        {requests.data && (requests.data.length === 0 ? <p>{tx('No open requests.')}</p> : <Table label="Chaplaincy requests" heads={['Asked', 'Patient', 'Faith', 'Request', 'Status', '']}>
          {requests.data.map(({ request: r, patient: name }) => <tr key={r.id}><td>{nzDateTime(r.requestedAt)} {r.urgent && warn(tx('Urgent'))}</td><td>{name}</td><td>{r.faith ?? '–'}</td><td>{r.request}</td>
            <td>{tx(r.status)}{r.visitedBy && <div className="small">{r.visitedBy} {nzDateTime(r.visitedAt)}</div>}</td><td>{manage && <button className="btn btn-light btn-small" onClick={() => f.setForm(visitForm(r.id))}>{tx('Record a visit')}</button>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'volunteers' && <div className="stack">
        {manage && <div className="row"><button className="btn" onClick={() => f.setForm(volForm())}>{tx('Add a volunteer')}</button></div>}
        {vols.data && (vols.data.length === 0 ? <p>{tx('No volunteers yet.')}</p> : <Table label="Volunteers" heads={['Name', 'Roles', 'Safety check expires', 'Hours this year', 'Active', '']}>
          {vols.data.map(({ volunteer: x, hoursThisYear, checkDue }) => <tr key={x.id}><td>{x.name}</td><td>{x.roles}</td><td>{checkDue ? warn(day(x.checkExpires)) : day(x.checkExpires)}</td><td>{hoursThisYear}</td><td>{x.isActive ? tx('Yes') : tx('No')}</td>
            <td>{manage && <><button className="btn btn-light btn-small" onClick={() => f.setForm(shiftForm(x.id))}>{tx('Log hours')}</button> <button className="btn btn-light btn-small" onClick={() => f.setForm(volForm(x))}>{tx('Change')}</button></>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'feedback' && <div className="stack">
        {ask && <div className="row"><button className="btn" onClick={() => f.setForm(fbForm)}>{tx('Record a compliment or feedback')}</button></div>}
        {st && <div className="stat-row"><Stat n={st.responses} label="responses (90 days)" /><Stat n={st.compliments} label="compliments" /><Stat n={st.averageRating ?? '–'} label="average rating (1–5)" /><Stat n={st.recommendPercent != null ? `${st.recommendPercent}%` : '–'} label="would recommend" /></div>}
        {fb.data && (fb.data.items.length === 0 ? <p>{tx('No feedback in the last 90 days.')}</p> : <Table label="Compliments and feedback" heads={['When', 'Type', 'Area', 'Rating', 'Comment', 'Staff named']}>
          {fb.data.items.map((x: any) => <tr key={x.id}><td>{nzDateTime(x.at)}</td><td>{tx(x.kind === 'Survey' ? 'Survey response' : 'Compliment')}</td><td>{x.area}</td><td>{x.rating ?? '–'}</td><td>{x.comment ?? '–'}</td><td>{x.staffNamed ?? '–'}</td></tr>)}
        </Table>)}
      </div>}
      {f.modal}
    </div>
  );
}
