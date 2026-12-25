import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router';
import { api, errText, formatDate, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// Aged care and rehabilitation (0.91.0, ADR 0108). No interRAI or FIM wording is held here: only dates, assessors and results.

// Pages: AgedCare (/agedcare), Rehab (/rehab) and AgedCareBanner (patient record). Rules live in AgedCareService.cs and RehabService.cs;
// the screens only show what the server sends. Every visible text goes through tx() so it can be translated (i18n/keys.json).
// An option is [value the server uses, label].
type Opt = [string, string];

function Tabs({ tabs, current, onPick }: { tabs: Opt[]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

/** Error or success line. The robot looks for role="alert" and .ok-text. */
function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function Buttons({ ok, label, onClose }: { ok: () => void; label: string; onClose: () => void }) {
  return <div className="row"><button className="btn btn-primary" onClick={ok}>{tx(label)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>;
}

/** Table with a labelled, scrollable frame (keyboard users can scroll it) and a line for "nothing here". */
function Table({ label, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

function Pick({ label, value, onChange, options }: { label: string; value: string; onChange: (v: string) => void; options: Opt[] }) {
  return <label>{tx(label)}<select value={value} onChange={(e) => onChange(e.target.value)}>{options.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>;
}

function DateBox({ label, value, onChange }: { label: string; value: string | null; onChange: (v: string) => void }) {
  return <label>{tx(label)}<input type="date" value={value ?? ''} onChange={(e) => onChange(e.target.value)} /></label>;
}

const name = (list: Opt[], k: string | null | undefined) => tx(list.find((x) => x[0] === k)?.[1] ?? k ?? '');
const orNull = (v: string | null | undefined) => (v ? v : null);
const signed = (n: number | null | undefined) => (n === null || n === undefined ? '–' : n > 0 ? `+${n}` : String(n));
// Works in UTC on a plain date, so daylight saving can't shift it.
const plusDays = (iso: string, n: number) => { const d = new Date(iso + 'T00:00:00Z'); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0, 10); };

// Values must match the enums in AgedCareModel.cs.
const levels: Opt[] = [['RestHome', 'Rest home'], ['Hospital', 'Hospital level'], ['Dementia', 'Dementia'], ['Psychogeriatric', 'Specialist hospital (psychogeriatric)'], ['ShortStay', 'Short stay or respite']];
const fundings: Opt[] = [['Subsidised', 'Residential care subsidy'], ['Private', 'Private'], ['Acc', 'ACC'], ['YoungerDisabled', 'Disability support (under 65)'], ['Respite', 'Funded respite'], ['Other', 'Other']];
const leftReasons: Opt[] = [['Home', 'Went home'], ['OtherFacility', 'Moved to another facility'], ['PublicHospital', 'Moved to a public hospital'], ['Died', 'Died'], ['Other', 'Other']];
const instruments: Opt[] = [['LongTermCare', 'Long-term care (LTCF)'], ['HomeCare', 'Home care (HC)'], ['ContactAssessment', 'Contact assessment (CA)'], ['CommunityHealth', 'Community health (CHA)'], ['PalliativeCare', 'Palliative care (PC)']];
const reasons: Opt[] = [['Admission', 'Admission'], ['Routine', 'Routine'], ['ChangeInCondition', 'Change in condition'], ['Leaving', 'Leaving'], ['BeforeAdmission', 'Before admission']];
// Must match AgedCareService.ImportHeader.
const importHeader = 'nhi,instrument,reason,date,assessor,reference,result,score,flagged';

/** What is due for a resident, with a mark when it is overdue. */
function Due({ due }: { due: any[] }) {
  const show = due.filter((d) => d.state !== 'Later');
  const list = show.length > 0 ? show : due.slice(0, 1);
  return <>{list.map((d) => <div key={d.what}>{tx(d.what)}: {formatDate(d.due)} {d.state === 'Overdue' ? <span className="badge warn">{tx('Overdue')}</span> : d.state === 'Soon' ? <span className="muted">({d.daysLeft} {tx('days')})</span> : null}</div>)}</>;
}

// ================================================================== aged care
/** Aged care page: residents, results file and settings (the last two for people with agedcare.manage). */
export function AgedCare() {
  const { can } = useSession();
  const write = can(Perm.AgeWrite) || can(Perm.AgeSign);
  const [tab, setTab] = useState('residents');
  const [left, setLeft] = useState(false);
  const [list, setList] = useState<any[]>([]);
  const [sum, setSum] = useState<any>(null);
  const [open, setOpen] = useState<string | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<any[]>(`/api/agedcare?left=${left}`).then(setList).catch((e) => setError(errText(e)));
    api('/api/agedcare/summary').then(setSum).catch(() => undefined);
  }, [left]);
  useEffect(load, [load]);
  const tabs: Opt[] = [['residents', 'Residents']];
  if (can(Perm.AgeManage)) tabs.push(['import', 'Bring in interRAI results'], ['settings', 'When things are due']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Aged care')}</h1><p className="muted">{tx('Residents, when their interRAI assessments and care plans are due, and their care plans. The interRAI assessment itself is done in your licensed interRAI software.')}</p></div>
      <Note error={error} />
      {tabs.length > 1 && <Tabs tabs={tabs} current={tab} onPick={setTab} />}
      {tab === 'residents' && (
        <section className="card stack">
          <div className="row"><h2 className="grow">{tx('Residents')}</h2>
            <label className="check"><input type="checkbox" checked={left} onChange={(e) => setLeft(e.target.checked)} /> {tx('Show people who have left')}</label>
            {write && <button className="btn btn-primary" onClick={() => setEdit({})}>{tx('Add resident')}</button>}</div>
          {sum && <p role="status">{sum.residents} {tx('residents')} · {sum.overdue} {tx('overdue')} · {sum.soon} {tx('due soon')} · {tx('interRAI assessments up to date')}: {sum.assessmentsOnTime} / {sum.assessmentsExpected}</p>}
          <Table label="Residents" heads={['Number', 'Resident', 'Room', 'Level of care', 'Last assessment', 'Due next', 'To know']} empty={list.length === 0}>
            {list.map((r) => <tr key={r.id}><td>{r.number}</td><td><button className="btn btn-link" onClick={() => setOpen(r.id)}>{r.name}</button> <span className="muted">{r.age} · {r.mrn}</span></td><td>{r.room ?? '–'}</td><td>{name(levels, r.level)}</td>
              <td>{r.lastAssessment ? formatDate(r.lastAssessment) : tx('None')}</td><td>{r.status === 'Left' ? `${tx('Left')} ${formatDate(r.leftOn)}` : <Due due={r.due} />}</td><td>{r.notes.map((n: string) => <div key={n}>{n}</div>)}</td></tr>)}
          </Table>
        </section>
      )}
      {tab === 'import' && <ImportResults onDone={load} />}
      {tab === 'settings' && <AgeSettings onSaved={load} />}
      {open && <ResidentDetail id={open} onClose={() => { setOpen(null); load(); }} />}
      {edit && <ResidentEditor resident={edit} onClose={() => setEdit(null)} onSaved={(id) => { setEdit(null); load(); setOpen(id); }} />}
    </div>
  );
}

/** Add a resident or change their details. The level of care is only chosen when adding. */
function ResidentEditor({ resident, onClose, onSaved }: { resident: any; onClose: () => void; onSaved: (id: string) => void }) {
  const [p, setP] = useState<PatientSummary | null>(null);
  const [f, setF] = useState<any>({ room: '', level: 'RestHome', funding: 'Subsidised', nascReference: '', admittedOn: todayIso(), agreementSignedOn: '', doctor: '', attorney: '', attorneyActive: false, ...resident });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const save = () => {
    const patientId = f.patientId ?? p?.id;
    if (!patientId) { setError(tx('Choose a patient.')); return; }
    api<{ id: string }>('/api/agedcare', { method: 'POST', body: { ...f, patientId, agreementSignedOn: orNull(f.agreementSignedOn) } }).then((r) => onSaved(r.id)).catch((e) => setError(errText(e)));
  };
  return (
    <Modal title={tx(f.id ? 'Resident details' : 'Add resident')} onClose={onClose} wide>
      {!f.id && <PatientPicker value={p} onChange={setP} />}
      <div className="row">
        <DateBox label="Admitted on" value={f.admittedOn} onChange={(v) => set('admittedOn', v)} />
        <label>{tx('Room')}<input value={f.room ?? ''} onChange={(e) => set('room', e.target.value)} /></label>
        {!f.id && <Pick label="Level of care" value={f.level} onChange={(v) => set('level', v)} options={levels} />}
      </div>
      <div className="row">
        <Pick label="Funding" value={f.funding} onChange={(v) => set('funding', v)} options={fundings} />
        <label>{tx('Needs assessment (NASC) reference')}<input value={f.nascReference ?? ''} onChange={(e) => set('nascReference', e.target.value)} /></label>
        <DateBox label="Agreement signed on" value={f.agreementSignedOn} onChange={(v) => set('agreementSignedOn', v)} />
      </div>
      <div className="row">
        <label>{tx('Doctor or nurse practitioner')}<input value={f.doctor ?? ''} onChange={(e) => set('doctor', e.target.value)} /></label>
        <label>{tx('Attorney or welfare guardian')}<input value={f.attorney ?? ''} onChange={(e) => set('attorney', e.target.value)} /></label>
        <label className="check"><input type="checkbox" checked={f.attorneyActive} onChange={(e) => set('attorneyActive', e.target.checked)} /> {tx('In force now')}</label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Save resident" onClose={onClose} />
    </Modal>
  );
}

/** One resident in a pop-up: what is due, assessments, care plan, level of care. */
function ResidentDetail({ id, onClose }: { id: string; onClose: () => void }) {
  const { can } = useSession();
  const write = can(Perm.AgeWrite) || can(Perm.AgeSign);
  const [d, setD] = useState<any>(null);
  const [tab, setTab] = useState('due');
  const [form, setForm] = useState<string | null>(null);
  const [plan, setPlan] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/agedcare/${id}`).then(setD).catch((e) => setError(errText(e))); }, [id]);
  useEffect(load, [load]);
  const done = (m: string) => { setForm(null); setPlan(null); setError(null); setMsg(tx(m)); load(); };
  if (!d) return <Modal title={tx('Resident')} onClose={onClose} wide><Note error={error} /></Modal>;
  const here = d.row.status === 'Current' && write;
  const draft = d.plans.find((p: any) => p.plan.status === 'Draft');
  const sign = (pid: string) => api(`/api/agedcare/plans/${pid}/sign`, { method: 'POST', body: {} }).then(() => done('Care plan signed.')).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${d.row.name} (${d.row.number})`} onClose={onClose} wide>
      <p>{name(levels, d.row.level)} · {name(fundings, d.row.funding)}{d.row.room && ` · ${tx('Room')} ${d.row.room}`} · {tx('Admitted on')} {formatDate(d.row.admittedOn)}{d.resident.doctor && ` · ${d.resident.doctor}`} · <Link to={`/patients/${d.row.patientId}`}>{tx('Open patient record')}</Link></p>
      <Note error={error} msg={msg} />
      <Tabs tabs={[['due', 'What is due'], ['assessments', 'interRAI assessments'], ['plan', 'Care plan'], ['history', 'Level of care']]} current={tab} onPick={(k) => { setTab(k); setMsg(null); setError(null); }} />
      {tab === 'due' && <>
        {d.row.notes.length > 0 && <ul>{d.row.notes.map((n: string) => <li key={n}>{n}</li>)}</ul>}
        <Table label="What is due" heads={['What', 'Due', 'State']} empty={d.row.due.length === 0}>
          {d.row.due.map((x: any) => <tr key={x.what}><td>{tx(x.what)}</td><td>{formatDate(x.due)}</td><td>{x.state === 'Overdue' ? <span className="badge warn">{tx('Overdue')}</span> : x.state === 'Soon' ? tx('Due soon') : tx('Later')}</td></tr>)}
        </Table>
        {here && <div className="row"><button className="btn btn-light" onClick={() => setForm('edit')}>{tx('Edit resident')}</button><button className="btn btn-light" onClick={() => setForm('change')}>{tx('Record change in condition')}</button><button className="btn btn-light" onClick={() => setForm('leave')}>{tx('Resident has left')}</button></div>}
      </>}
      {tab === 'assessments' && <>
        {here && <div className="row"><button className="btn btn-primary" onClick={() => setForm('assess')}>{tx('Record assessment')}</button></div>}
        {d.assessments.length === 0 && <p className="muted">{tx('None yet.')}</p>}
        {d.assessments.map((a: any) => (
          <section key={a.id} className="stack">
            <h3>{name(instruments, a.kind)} · {formatDate(a.assessedOn)}</h3>
            <p className="small">{name(reasons, a.reason)} · {a.assessor}{a.reference && ` · ${a.reference}`}{a.imported && ` · ${tx('from a results file')}`}</p>
            {a.summary && <p>{a.summary}</p>}
            <Table label="Assessment results" heads={['Result', 'Score', 'For the care plan']} empty={a.results.length === 0}>
              {a.results.map((x: any) => <tr key={x.id}><td>{x.name}</td><td>{x.score ?? '–'}</td><td>{x.flagged ? <span className="badge warn">{tx('Flagged')}</span> : ''}</td></tr>)}
            </Table>
          </section>))}
      </>}
      {tab === 'plan' && <>
        {here && !draft && <div className="row"><button className="btn btn-primary" onClick={() => setPlan({ from: d.plans.find((p: any) => p.plan.status === 'Active')?.plan })}>{tx(d.plans.length > 0 ? 'Start a new version' : 'Start care plan')}</button></div>}
        {d.plans.length === 0 && <p className="muted">{tx('None yet.')}</p>}
        {d.plans.map((v: any) => (
          <section key={v.plan.id} className="stack">
            <h3>{tx(v.plan.kind === 'Initial' ? 'Initial care plan' : 'Long-term care plan')} {v.plan.version} · {tx(v.plan.status === 'Active' ? 'In use' : v.plan.status)}</h3>
            {v.plan.signedOn && <p className="small">{tx('Signed')} {formatDate(v.plan.signedOn)} · {v.plan.signedBy}{v.plan.status === 'Active' && ` · ${tx('Next review')} ${formatDate(v.plan.reviewDue)}`}</p>}
            {v.notCovered.length > 0 && <div className="warn-box" role="status"><strong>{tx('Flagged by the last assessment, not yet in this plan')}:</strong> {v.notCovered.join(', ')}</div>}
            {v.plan.aboutMe && <p><b>{tx('About me')}:</b> {v.plan.aboutMe}</p>}
            {v.plan.familyInvolved && <p><b>{tx('Family or whānau involved')}:</b> {v.plan.familyInvolved}</p>}
            <Table label="Care plan" heads={['Need', 'Goal', 'Support']} empty={v.plan.items.length === 0}>
              {v.plan.items.map((i: any) => <tr key={i.id}><td>{i.need}{i.fromResult && <div className="small muted">{i.fromResult}</div>}</td><td>{i.goal}</td><td>{i.support}</td></tr>)}
            </Table>
            {v.reviews.map((r: any) => <p key={r.id} className="small">{tx('Reviewed')} {formatDate(r.on)} · {r.recordedBy}: {r.outcome}{r.familyInvolved && ` · ${r.familyInvolved}`}</p>)}
            <div className="row">
              {here && v.plan.status === 'Draft' && <button className="btn btn-light" onClick={() => setPlan({ id: v.plan.id, from: v.plan })}>{tx('Edit care plan')}</button>}
              {d.row.status === 'Current' && can(Perm.AgeSign) && v.plan.status === 'Draft' && <button className="btn btn-primary" onClick={() => sign(v.plan.id)}>{tx('Sign care plan')}</button>}
              {d.row.status === 'Current' && can(Perm.AgeSign) && v.plan.status === 'Active' && <button className="btn btn-light" onClick={() => setForm(v.plan.id)}>{tx('Review care plan')}</button>}
            </div>
          </section>))}
      </>}
      {tab === 'history' && <>
        {here && <div className="row"><button className="btn btn-primary" onClick={() => setForm('level')}>{tx('Change level of care')}</button></div>}
        <Table label="Level of care" heads={['Date', 'From', 'To', 'Reason', 'NASC reference', 'By']} empty={d.levels.length === 0}>
          {d.levels.map((l: any) => <tr key={l.id}><td>{formatDate(l.on)}</td><td>{name(levels, l.from)}</td><td>{name(levels, l.to)}</td><td>{l.reason}</td><td>{l.nascReference ?? '–'}</td><td>{l.recordedBy}</td></tr>)}
        </Table>
      </>}
      {form === 'edit' && <ResidentEditor resident={d.resident} onClose={() => setForm(null)} onSaved={() => done('Saved.')} />}
      {form === 'assess' && <AssessmentEditor residentId={id} onClose={() => setForm(null)} onSaved={() => done('Assessment recorded.')} />}
      {form && ['change', 'leave', 'level'].includes(form) && <SmallForm id={id} kind={form} level={d.row.level} onClose={() => setForm(null)} onSaved={() => done('Saved.')} />}
      {form && !['edit', 'assess', 'change', 'leave', 'level'].includes(form) && <SmallForm id={form} kind="review" level="" onClose={() => setForm(null)} onSaved={() => done('Review recorded.')} />}
      {plan && <PlanEditor residentId={id} draft={plan} last={d.assessments[0]} hasLongTerm={d.plans.length > 0} onClose={() => setPlan(null)} onSaved={() => done('Care plan saved as a draft.')} />}
    </Modal>
  );
}

/** The short forms that share a date and a note: change in condition, level of care, leaving and plan review. */
function SmallForm({ id, kind, level, onClose, onSaved }: { id: string; kind: string; level: string; onClose: () => void; onSaved: () => void }) {
  const [on, setOn] = useState(todayIso());
  const [text, setText] = useState('');
  const [extra, setExtra] = useState('');
  const [pick, setPick] = useState(kind === 'leave' ? 'Home' : levels.find((l) => l[0] !== level)![0]);
  const [error, setError] = useState<string | null>(null);
  const [title, path, body, ask]: [string, string, any, string] = kind === 'change' ? ['Change in condition', `/api/agedcare/${id}/change`, { on, note: text }, 'What has changed']
    : kind === 'leave' ? ['Resident has left', `/api/agedcare/${id}/leave`, { on, reason: pick }, '']
      : kind === 'level' ? ['Change level of care', `/api/agedcare/${id}/level`, { on, level: pick, nascReference: orNull(extra), reason: text }, 'Reason']
        : ['Review care plan', `/api/agedcare/plans/${id}/review`, { on, outcome: text, familyInvolved: orNull(extra) }, 'What the review found'];
  const save = () => api(path, { method: 'POST', body }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx(title)} onClose={onClose}>
      <DateBox label="Date" value={on} onChange={setOn} />
      {kind === 'leave' && <Pick label="Where the resident went" value={pick} onChange={setPick} options={leftReasons} />}
      {kind === 'level' && <><Pick label="New level of care" value={pick} onChange={setPick} options={levels.filter((l) => l[0] !== level)} /><label>{tx('Needs assessment (NASC) reference')}<input value={extra} onChange={(e) => setExtra(e.target.value)} /></label></>}
      {ask && <label>{tx(ask)}<textarea rows={3} value={text} onChange={(e) => setText(e.target.value)} /></label>}
      {kind === 'review' && <label>{tx('Family or whānau involved')}<input value={extra} onChange={(e) => setExtra(e.target.value)} /></label>}
      <Note error={error} />
      <Buttons ok={save} label="Save" onClose={onClose} />
    </Modal>
  );
}

/** Record an assessment done in the licensed interRAI system. Results are typed as that system shows them. */
function AssessmentEditor({ residentId, onClose, onSaved }: { residentId: string; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ kind: 'LongTermCare', reason: 'Routine', assessedOn: todayIso(), assessor: '', reference: '', summary: '' });
  const [rows, setRows] = useState<any[]>([{ name: '', score: '', flagged: false }]);
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const row = (i: number, k: string, v: unknown) => setRows(rows.map((r, n) => (n === i ? { ...r, [k]: v } : r)));
  const save = () => api('/api/agedcare/assessments', { method: 'POST', body: { ...f, residentId, results: rows.filter((r) => r.name.trim() || r.score.trim()) } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Record interRAI assessment')} onClose={onClose} wide>
      <p className="muted">{tx('Copy the date, assessor and results from your interRAI software. Tick the areas it flagged for the care plan.')}</p>
      <div className="row">
        <Pick label="Assessment" value={f.kind} onChange={(v) => set('kind', v)} options={instruments} />
        <Pick label="Reason" value={f.reason} onChange={(v) => set('reason', v)} options={reasons} />
        <DateBox label="Assessed on" value={f.assessedOn} onChange={(v) => set('assessedOn', v)} />
      </div>
      <div className="row">
        <label>{tx('Assessor')}<input value={f.assessor} onChange={(e) => set('assessor', e.target.value)} /></label>
        <label>{tx('Reference')}<input value={f.reference} onChange={(e) => set('reference', e.target.value)} /></label>
      </div>
      {rows.map((r, i) => <div className="row" key={i}>
        <label className="grow">{tx('Result')} {i + 1}<input value={r.name} onChange={(e) => row(i, 'name', e.target.value)} /></label>
        <label>{tx('Score')} {i + 1}<input value={r.score} onChange={(e) => row(i, 'score', e.target.value)} /></label>
        <label className="check"><input type="checkbox" checked={r.flagged} onChange={(e) => row(i, 'flagged', e.target.checked)} /> {tx('Flagged')} {i + 1}</label>
      </div>)}
      <div className="row"><button className="btn btn-light" onClick={() => setRows([...rows, { name: '', score: '', flagged: false }])}>{tx('Add result')}</button></div>
      <label>{tx('Summary')}<textarea rows={2} value={f.summary} onChange={(e) => set('summary', e.target.value)} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save assessment" onClose={onClose} />
    </Modal>
  );
}

/** Write a draft care plan. A new version starts from the last one. */
function PlanEditor({ residentId, draft, last, hasLongTerm, onClose, onSaved }: { residentId: string; draft: any; last: any; hasLongTerm: boolean; onClose: () => void; onSaved: () => void }) {
  const from = draft.from;
  const blank = { need: '', goal: '', support: '', fromResult: '' };
  const [f, setF] = useState<any>({ kind: draft.id ? from.kind : hasLongTerm ? 'LongTerm' : 'Initial', aboutMe: from?.aboutMe ?? '', familyInvolved: from?.familyInvolved ?? '' });
  const [items, setItems] = useState<any[]>(from?.items?.length ? from.items.map((i: any) => ({ ...i, fromResult: i.fromResult ?? '' })) : [blank]);
  const [error, setError] = useState<string | null>(null);
  const flagged: string[] = (last?.results ?? []).filter((r: any) => r.flagged).map((r: any) => r.name);
  const item = (i: number, k: string, v: string) => setItems(items.map((x, n) => (n === i ? { ...x, [k]: v } : x)));
  const save = () => api('/api/agedcare/plans', { method: 'POST', body: { id: draft.id ?? null, residentId, ...f, items: items.filter((x) => x.need || x.goal || x.support).map((x) => ({ need: x.need, goal: x.goal, support: x.support, fromResult: orNull(x.fromResult) })) } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Care plan')} onClose={onClose} wide>
      <Pick label="Kind of plan" value={f.kind} onChange={(v) => setF({ ...f, kind: v })} options={[['Initial', 'Initial care plan'], ['LongTerm', 'Long-term care plan']]} />
      <label>{tx('About me')}<textarea rows={2} value={f.aboutMe} onChange={(e) => setF({ ...f, aboutMe: e.target.value })} placeholder={tx('What matters to me, my routines, my culture and beliefs')} /></label>
      <label>{tx('Family or whānau involved')}<input value={f.familyInvolved} onChange={(e) => setF({ ...f, familyInvolved: e.target.value })} /></label>
      {items.map((x, i) => <fieldset className="stack" key={i}><legend>{tx('Line')} {i + 1}</legend>
        <div className="row">
          <label className="grow">{tx('Need')} {i + 1}<input value={x.need} onChange={(e) => item(i, 'need', e.target.value)} /></label>
          <label className="grow">{tx('Goal')} {i + 1}<input value={x.goal} onChange={(e) => item(i, 'goal', e.target.value)} /></label>
          {(flagged.length > 0 || x.fromResult) && <Pick label="Answers flagged area" value={x.fromResult} onChange={(v) => item(i, 'fromResult', v)} options={[['', 'None'], ...[...new Set([...flagged, ...(x.fromResult ? [x.fromResult] : [])])].map((r): Opt => [r, r])]} />}
        </div>
        <label>{tx('Support')} {i + 1}<textarea rows={2} value={x.support} onChange={(e) => item(i, 'support', e.target.value)} /></label>
        {items.length > 1 && <div className="row"><button className="btn btn-light btn-small" onClick={() => setItems(items.filter((_, n) => n !== i))}>{tx('Remove line')} {i + 1}</button></div>}
      </fieldset>)}
      <div className="row"><button className="btn btn-light" onClick={() => setItems([...items, blank])}>{tx('Add line')}</button></div>
      <Note error={error} />
      <Buttons ok={save} label="Save care plan" onClose={onClose} />
    </Modal>
  );
}

/** Bring in results from a file: check first, then save. */
function ImportResults({ onDone }: { onDone: () => void }) {
  const [text, setText] = useState('');
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const pick = (f?: File) => { setR(null); setMsg(null); setError(null); if (f) f.text().then(setText).catch((e) => setError(errText(e))); };
  const run = (apply: boolean) => { setError(null); setMsg(null); api<any>('/api/agedcare/import', { method: 'POST', body: { text, apply } }).then((x) => { setR(apply ? null : x); if (apply) { setText(''); setMsg(`${x.saved} ${tx('assessment(s) saved.')}`); onDone(); } }).catch((e) => { setR(null); setError(errText(e)); }); };
  return (
    <section className="card stack">
      <h2>{tx('Bring in interRAI results')}</h2>
      <p className="muted">{tx('Use a CSV file with one line per result. The first line must be:')} <code>{importHeader}</code></p>
      <p className="muted">{tx('Instrument is LTCF, HC, CA, CHA or PC. Reason is admission, routine, change, leaving or before admission. Dates look like 2026-12-31. Flagged is yes or no.')}</p>
      <label>{tx('Results file (CSV)')}<input type="file" accept=".csv,.txt" onChange={(e) => pick(e.target.files?.[0])} /></label>
      <label>{tx('Or paste the lines here')}<textarea rows={5} value={text} onChange={(e) => { setText(e.target.value); setR(null); }} /></label>
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-light" disabled={!text.trim()} onClick={() => run(false)}>{tx('Check results file')}</button>{r && r.ready > 0 && <button className="btn btn-primary" onClick={() => run(true)}>{tx('Save results')} ({r.ready})</button>}</div>
      {r && <Table label="Results file" heads={['Line', 'NHI', 'Resident', 'Assessment', 'Date', 'Results', 'Problem']} empty={r.lines.length === 0}>
        {r.lines.map((l: any) => <tr key={l.line}><td>{l.line}</td><td>{l.nhi}</td><td>{l.resident ?? '–'}</td><td>{l.kind}</td><td>{l.date}</td><td>{l.results}</td><td>{l.problem ? <span className="badge warn">{l.problem}</span> : tx('Ready')}</td></tr>)}
      </Table>}
    </section>
  );
}

const settingFields: Opt[] = [['firstAssessmentDays', 'First interRAI assessment: days after admission'], ['routineMonths', 'Then every: months'], ['changeDays', 'After a change in condition: days'], ['planDays', 'Long-term care plan: days after admission'],
  ['planReviewMonths', 'Care plan review every: months'], ['preAdmissionMonths', 'Assessment before admission: within months'], ['warnDays', 'Show as due soon: days before']];

/** Change the periods used for due dates. */
function AgeSettings({ onSaved }: { onSaved: () => void }) {
  const [s, setS] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => { api('/api/agedcare/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  const save = () => { setMsg(null); setError(null); api('/api/agedcare/settings', { method: 'POST', body: Object.fromEntries(settingFields.map(([k]) => [k, Number(s[k])])) }).then(() => { setMsg(tx('Saved.')); onSaved(); }).catch((e) => setError(errText(e))); };
  return (
    <section className="card stack">
      <h2>{tx('When things are due')}</h2>
      <p className="muted">{tx('The starting values follow the New Zealand age-related residential care agreement (21 days, then every 6 months). The change-in-condition days are a suggestion: set your own policy.')}</p>
      {s && settingFields.map(([k, t]) => <label key={k}>{tx(t)}<input type="number" min={0} max={90} value={s[k]} onChange={(e) => setS({ ...s, [k]: e.target.value })} /></label>)}
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save due dates')}</button></div>
    </section>
  );
}

// ================================================================== rehab
const settings: Opt[] = [['Inpatient', 'Inpatient'], ['DayProgramme', 'Day programme'], ['Community', 'Community']];
const conditions: Opt[] = [['Stroke', 'Stroke'], ['BrainInjury', 'Brain injury'], ['SpinalCord', 'Spinal cord injury'], ['Neurological', 'Other neurological'], ['Amputation', 'Amputation'], ['Fracture', 'Fracture'], ['JointReplacement', 'Joint replacement'], ['Cardiac', 'Heart'], ['Respiratory', 'Lungs'], ['Pain', 'Pain'], ['Reconditioning', 'Regaining strength after illness'], ['Other', 'Other']];
const funders: Opt[] = [['HealthNz', 'Health New Zealand'], ['Acc', 'ACC'], ['Insurer', 'Insurer'], ['Private', 'Private'], ['Other', 'Other']];
const places: Opt[] = [['OwnHome', 'Own home'], ['WithFamily', 'With family or whānau'], ['RetirementVillage', 'Retirement village'], ['RestHome', 'Rest home'], ['AgedCareHospital', 'Aged care hospital'], ['OtherHospital', 'Another hospital'], ['Other', 'Other']];
const disciplines: Opt[] = [['Physiotherapy', 'Physiotherapy'], ['OccupationalTherapy', 'Occupational therapy'], ['SpeechLanguage', 'Speech-language therapy'], ['Nursing', 'Nursing'], ['Medical', 'Medical'], ['SocialWork', 'Social work'], ['Psychology', 'Psychology'], ['Dietetics', 'Dietetics'], ['Prosthetics', 'Prosthetics'], ['KaiawhinaOrAide', 'Kaiāwhina or therapy aide']];
const areas: Opt[] = [['Moving', 'Moving around'], ['SelfCare', 'Looking after myself'], ['Communication', 'Communication'], ['ThinkingAndMemory', 'Thinking and memory'], ['HomeAndCommunity', 'Home and community'], ['WorkOrStudy', 'Work or study'], ['WellbeingAndCulture', 'Wellbeing and culture'], ['Other', 'Other']];
const outcomes: Opt[] = [['Done', 'Done'], ['PatientUnwell', 'Patient unwell'], ['PatientDeclined', 'Patient declined'], ['NoTherapist', 'No therapist'], ['Other', 'Other']];
const measures: Opt[] = [['FimMotorTotal', 'FIM motor total (13–91)'], ['FimCognitiveTotal', 'FIM cognitive total (5–35)'], ['TimedUpAndGo', 'Timed up and go (seconds)'], ['TenMetreWalk', '10 metre walk (seconds)'], ['SixMinuteWalk', '6 minute walk (metres)'], ['GripStrength', 'Grip strength (kg)'], ['PainScore', 'Pain (0–10)']];
const points: Opt[] = [['Start', 'Start'], ['Progress', 'Progress'], ['End', 'End']];
const scores: Opt[] = [['-2', '-2 Much less than expected'], ['-1', '-1 Less than expected'], ['0', '0 As expected'], ['1', '+1 More than expected'], ['2', '+2 Much more than expected']];
const weights: Opt[] = [['0', 'Not used'], ['1', 'A little'], ['2', 'Moderate'], ['3', 'Very']];

/** Rehab page: episodes, and the outcomes report for people with rehab.manage. */
export function Rehab() {
  const { can } = useSession();
  const write = can(Perm.RehWrite) || can(Perm.RehManage);
  const [tab, setTab] = useState('episodes');
  const [ended, setEnded] = useState(false);
  const [list, setList] = useState<any[]>([]);
  const [open, setOpen] = useState<string | null>(null);
  const [add, setAdd] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(`/api/rehab?ended=${ended}`).then(setList).catch((e) => setError(errText(e))); }, [ended]);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Rehab')}</h1><p className="muted">{tx('Rehab episodes, the goals patients set with the team, therapy, measures and team meetings.')}</p></div>
      <Note error={error} />
      {can(Perm.RehManage) && <Tabs tabs={[['episodes', 'Rehab episodes'], ['outcomes', 'Outcomes']]} current={tab} onPick={setTab} />}
      {tab === 'episodes' && (
        <section className="card stack">
          <div className="row"><h2 className="grow">{tx('Rehab episodes')}</h2><label className="check"><input type="checkbox" checked={ended} onChange={(e) => setEnded(e.target.checked)} /> {tx('Show ended episodes')}</label>
            {write && <button className="btn btn-primary" onClick={() => setAdd(true)}>{tx('Start rehab episode')}</button>}</div>
          <Table label="Rehab episodes" heads={['Number', 'Patient', 'Rehab for', 'Lead', 'Day', 'Goals met', 'Therapy, last 7 days', 'Next meeting', 'Needs attention']} empty={list.length === 0}>
            {list.map((e) => <tr key={e.id}><td>{e.number}</td><td><button className="btn btn-link" onClick={() => setOpen(e.id)}>{e.name}</button> <span className="muted">{e.age} · {e.mrn}</span></td><td>{name(conditions, e.condition)}<div className="small muted">{name(settings, e.setting)}</div></td><td>{e.leadClinician}</td>
              <td>{e.status === 'Ended' ? `${tx('Ended')} ${formatDate(e.endedOn)}` : e.days}</td><td>{e.goalsMet} / {e.goals}</td><td>{e.weekMinutes}{e.weeklyMinutes > 0 && ` / ${e.weeklyMinutes}`} {tx('min')}</td><td>{e.nextMeeting ? formatDate(e.nextMeeting) : '–'}</td><td>{e.attention.join(' ')}</td></tr>)}
          </Table>
        </section>
      )}
      {tab === 'outcomes' && <Outcomes />}
      {open && <EpisodeDetail id={open} onClose={() => { setOpen(null); load(); }} />}
      {add && <EpisodeEditor episode={null} onClose={() => setAdd(false)} onSaved={(id) => { setAdd(false); load(); setOpen(id); }} />}
    </div>
  );
}

/** Start or change a rehab episode. */
function EpisodeEditor({ episode, onClose, onSaved }: { episode: any; onClose: () => void; onSaved: (id: string) => void }) {
  const [p, setP] = useState<PatientSummary | null>(null);
  const [f, setF] = useState<any>(episode ?? { setting: 'Inpatient', condition: 'Stroke', diagnosis: '', onsetOn: '', referredOn: '', startedOn: todayIso(), plannedEnd: plusDays(todayIso(), 21), leadClinician: '', funder: 'HealthNz', funderReference: '', livedBefore: 'OwnHome', weeklyMinutes: 0 });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const save = () => {
    const patientId = f.patientId ?? p?.id;
    if (!patientId) { setError(tx('Choose a patient.')); return; }
    api<{ id: string }>('/api/rehab', { method: 'POST', body: { ...f, patientId, onsetOn: orNull(f.onsetOn), referredOn: orNull(f.referredOn), plannedEnd: orNull(f.plannedEnd), weeklyMinutes: Number(f.weeklyMinutes) || 0 } }).then((r) => onSaved(r.id)).catch((e) => setError(errText(e)));
  };
  return (
    <Modal title={tx(episode ? 'Rehab episode' : 'Start rehab episode')} onClose={onClose} wide>
      {!episode && <PatientPicker value={p} onChange={setP} />}
      <div className="row"><Pick label="Rehab for" value={f.condition} onChange={(v) => set('condition', v)} options={conditions} /><label className="grow">{tx('Details')}<input value={f.diagnosis ?? ''} onChange={(e) => set('diagnosis', e.target.value)} /></label><Pick label="Where" value={f.setting} onChange={(v) => set('setting', v)} options={settings} /></div>
      <div className="row"><DateBox label="Injury or illness date" value={f.onsetOn} onChange={(v) => set('onsetOn', v)} /><DateBox label="Referred on" value={f.referredOn} onChange={(v) => set('referredOn', v)} /><DateBox label="Started on" value={f.startedOn} onChange={(v) => set('startedOn', v)} /><DateBox label="Planned end" value={f.plannedEnd} onChange={(v) => set('plannedEnd', v)} /></div>
      <div className="row"><label>{tx('Lead clinician')}<input value={f.leadClinician} onChange={(e) => set('leadClinician', e.target.value)} /></label><Pick label="Paid by" value={f.funder} onChange={(v) => set('funder', v)} options={funders} /><label>{tx('Claim or approval number')}<input value={f.funderReference ?? ''} onChange={(e) => set('funderReference', e.target.value)} /></label></div>
      <div className="row"><Pick label="Lived before" value={f.livedBefore} onChange={(v) => set('livedBefore', v)} options={places} /><label>{tx('Therapy minutes a week (0 = no target)')}<input type="number" min={0} value={f.weeklyMinutes} onChange={(e) => set('weeklyMinutes', e.target.value)} /></label></div>
      <Note error={error} />
      <Buttons ok={save} label="Save rehab episode" onClose={onClose} />
    </Modal>
  );
}

/** One episode in a pop-up: goals, therapy, measures and team meetings. */
function EpisodeDetail({ id, onClose }: { id: string; onClose: () => void }) {
  const { can } = useSession();
  const [d, setD] = useState<any>(null);
  const [tab, setTab] = useState('goals');
  const [form, setForm] = useState<{ kind: string; goal?: any } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/rehab/${id}`).then(setD).catch((e) => setError(errText(e))); }, [id]);
  useEffect(load, [load]);
  const done = () => { setForm(null); setError(null); setMsg(tx('Saved.')); load(); };
  if (!d) return <Modal title={tx('Rehab episode')} onClose={onClose} wide><Note error={error} /></Modal>;
  const write = d.row.status === 'Active' && (can(Perm.RehWrite) || can(Perm.RehManage));
  return (
    <Modal title={`${d.row.name} (${d.row.number})`} onClose={onClose} wide>
      <p>{name(conditions, d.row.condition)}{d.episode.diagnosis && ` – ${d.episode.diagnosis}`} · {name(settings, d.row.setting)} · {d.row.leadClinician} · {tx('Started on')} {formatDate(d.row.startedOn)}{d.row.plannedEnd && ` · ${tx('Planned end')} ${formatDate(d.row.plannedEnd)}`} · <Link to={`/patients/${d.row.patientId}`}>{tx('Open patient record')}</Link></p>
      {d.row.status === 'Ended' && <p><b>{tx('Ended')} {formatDate(d.row.endedOn)}</b> · {name(places, d.episode.wentTo)} · {d.episode.endSummary}</p>}
      {d.row.attention.length > 0 && <div className="warn-box" role="status">{d.row.attention.join(' ')}</div>}
      <Note error={error} msg={msg} />
      {write && <div className="row"><button className="btn btn-light" onClick={() => setForm({ kind: 'edit' })}>{tx('Edit episode')}</button><button className="btn btn-light" onClick={() => setForm({ kind: 'end' })}>{tx('End rehab episode')}</button></div>}
      <Tabs tabs={[['goals', 'Goals'], ['therapy', 'Therapy'], ['measures', 'Measures'], ['meetings', 'Team meetings']]} current={tab} onPick={(k) => { setTab(k); setMsg(null); }} />
      {tab === 'goals' && <>
        <p>{tx('Goal score at the start')}: <b>{d.gasStart ?? '–'}</b> · {tx('now')}: <b>{d.gasNow ?? '–'}</b> <span className="muted">{tx('(50 means goals were met as expected)')}</span></p>
        {write && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'goal' })}>{tx('Add goal')}</button></div>}
        <Table label="Goals" heads={['In their words', 'Agreed goal', 'By', 'Start', 'Now', 'Actions']} empty={d.goals.length === 0}>
          {d.goals.map((g: any) => <tr key={g.id}><td>“{g.ownWords}”<div className="small muted">{name(areas, g.area)}</div></td><td>{g.goal}<div className="small muted">{name(disciplines, g.lead)}</div></td><td>{formatDate(g.targetOn)}</td><td>{signed(g.baseline)}</td>
            <td>{g.stopped ? `${tx('Stopped')}: ${g.stopReason}` : <>{signed(g.current)}{g.scoredOn && <div className="small muted">{formatDate(g.scoredOn)}</div>}</>}</td>
            <td>{write && !g.stopped && <><button className="btn btn-link" onClick={() => setForm({ kind: 'score', goal: g })}>{tx('Score goal')}</button> · <button className="btn btn-link" onClick={() => setForm({ kind: 'goal', goal: g })}>{tx('Edit goal')}</button> · <button className="btn btn-link" onClick={() => setForm({ kind: 'stop', goal: g })}>{tx('Stop goal')}</button></>}</td></tr>)}
        </Table>
      </>}
      {tab === 'therapy' && <>
        {write && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'session' })}>{tx('Record therapy')}</button></div>}
        <Table label="Therapy" heads={['Date', 'Discipline', 'Minutes', 'Outcome', 'Note', 'By']} empty={d.sessions.length === 0}>
          {d.sessions.map((s: any) => <tr key={s.id}><td>{formatDate(s.on)}</td><td>{name(disciplines, s.discipline)}</td><td>{s.minutes}</td><td>{name(outcomes, s.outcome)}</td><td>{s.note}</td><td>{s.recordedBy}</td></tr>)}
        </Table>
      </>}
      {tab === 'measures' && <>
        {write && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'measure' })}>{tx('Record measure')}</button></div>}
        <Table label="Measures" heads={['Measure', 'Start', 'Latest', 'Change']} empty={d.measureSummary.length === 0}>
          {d.measureSummary.map((m: any) => <tr key={m.kind}><td>{name(measures, m.kind)}</td><td>{m.start ?? '–'}</td><td>{m.latest ?? '–'}</td><td>{signed(m.change)}{m.better !== null && ` (${tx(m.better ? 'better' : 'worse')})`}</td></tr>)}
        </Table>
        <Table label="All measures" heads={['Date', 'Measure', 'Point', 'Value', 'Assessor']} empty={d.measures.length === 0}>
          {d.measures.map((m: any) => <tr key={m.id}><td>{formatDate(m.on)}</td><td>{name(measures, m.kind)}</td><td>{name(points, m.point)}</td><td>{m.value}</td><td>{m.assessor}</td></tr>)}
        </Table>
      </>}
      {tab === 'meetings' && <>
        {write && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'meeting' })}>{tx('Record team meeting')}</button></div>}
        {d.meetings.length === 0 && <p className="muted">{tx('None yet.')}</p>}
        {d.meetings.map((m: any) => <section key={m.id}><h3>{formatDate(m.on)}{m.withFamily && ` · ${tx('with family or whānau')}`}</h3><p className="small">{m.present}{m.nextOn && ` · ${tx('Next meeting')} ${formatDate(m.nextOn)}`}</p><p>{m.notes}</p></section>)}
      </>}
      {form?.kind === 'edit' && <EpisodeEditor episode={d.episode} onClose={() => setForm(null)} onSaved={done} />}
      {form && form.kind !== 'edit' && <RehabForm id={id} kind={form.kind} goal={form.goal} onClose={() => setForm(null)} onSaved={done} />}
    </Modal>
  );
}

/** One pop-up for every rehab entry; kind chooses the fields and the address it is sent to. */
function RehabForm({ id, kind, goal, onClose, onSaved }: { id: string; kind: string; goal: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ on: todayIso(), area: 'Moving', ownWords: '', goal: '', targetOn: plusDays(todayIso(), 14), lead: 'Physiotherapy', importance: '0', difficulty: '0', baseline: '-1', score: '0', note: '', reason: '', discipline: 'Physiotherapy', minutes: '30', outcome: 'Done',
    kind: 'TimedUpAndGo', point: 'Start', value: '', assessor: '', present: '', notes: '', nextOn: '', withFamily: false, wentTo: 'OwnHome', summary: '', ...(kind === 'goal' && goal ? { ...goal, importance: String(goal.importance), difficulty: String(goal.difficulty), baseline: String(goal.baseline) } : {}) });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const text = (label: string, k: string, rows = 0) => <label>{tx(label)}{rows ? <textarea rows={rows} value={f[k]} onChange={(e) => set(k, e.target.value)} /> : <input value={f[k]} onChange={(e) => set(k, e.target.value)} />}</label>;
  const forms: Record<string, [string, string, any]> = {
    goal: [goal ? 'Edit goal' : 'Add goal', '/api/rehab/goals', { id: goal?.id ?? null, episodeId: id, area: f.area, ownWords: f.ownWords, goal: f.goal, targetOn: f.targetOn, lead: f.lead, importance: Number(f.importance), difficulty: Number(f.difficulty), baseline: Number(f.baseline) }],
    score: ['Score goal', `/api/rehab/goals/${goal?.id}/score`, { on: f.on, score: Number(f.score), note: orNull(f.note) }],
    stop: ['Stop goal', `/api/rehab/goals/${goal?.id}/stop`, { reason: f.reason }],
    session: ['Record therapy', '/api/rehab/sessions', { episodeId: id, on: f.on, discipline: f.discipline, minutes: f.outcome === 'Done' ? Number(f.minutes) || 0 : 0, outcome: f.outcome, note: orNull(f.note) }],
    measure: ['Record measure', '/api/rehab/measures', { episodeId: id, kind: f.kind, point: f.point, on: f.on, value: Number(f.value), assessor: f.assessor }],
    meeting: ['Record team meeting', '/api/rehab/meetings', { episodeId: id, on: f.on, withFamily: f.withFamily, present: f.present, notes: f.notes, nextOn: orNull(f.nextOn) }],
    end: ['End rehab episode', `/api/rehab/${id}/end`, { on: f.on, wentTo: f.wentTo, summary: f.summary }],
  };
  const [title, path, body] = forms[kind];
  const save = () => {
    if (kind === 'measure' && String(f.value).trim() === '') { setError(tx('Give the value.')); return; }
    api(path, { method: 'POST', body }).then(onSaved).catch((e) => setError(errText(e)));
  };
  return (
    <Modal title={tx(title)} onClose={onClose} wide={kind === 'goal'}>
      {(kind === 'score' || kind === 'stop') && <p><b>{goal.goal}</b></p>}
      {!['goal', 'stop'].includes(kind) && <DateBox label="Date" value={f.on} onChange={(v) => set('on', v)} />}
      {kind === 'goal' && <>
        {text('What matters, in the patient’s own words', 'ownWords', 2)}
        {text('Agreed goal', 'goal', 2)}
        <div className="row"><Pick label="Area" value={f.area} onChange={(v) => set('area', v)} options={areas} /><Pick label="Led by" value={f.lead} onChange={(v) => set('lead', v)} options={disciplines} /><DateBox label="By" value={f.targetOn} onChange={(v) => set('targetOn', v)} /></div>
        <div className="row"><Pick label="How important" value={f.importance} onChange={(v) => set('importance', v)} options={weights} /><Pick label="How hard" value={f.difficulty} onChange={(v) => set('difficulty', v)} options={weights} />
          <Pick label="Where they are now" value={f.baseline} onChange={(v) => set('baseline', v)} options={[['-1', '-1 Some ability'], ['-2', '-2 Could not get worse']]} /></div>
      </>}
      {kind === 'score' && <><Pick label="Score" value={f.score} onChange={(v) => set('score', v)} options={scores} />{text('Note', 'note', 2)}</>}
      {kind === 'stop' && text('Reason', 'reason', 2)}
      {kind === 'session' && <><Pick label="Discipline" value={f.discipline} onChange={(v) => set('discipline', v)} options={disciplines} /><Pick label="Outcome" value={f.outcome} onChange={(v) => set('outcome', v)} options={outcomes} />
        {f.outcome === 'Done' && <label>{tx('Minutes')}<input type="number" min={1} value={f.minutes} onChange={(e) => set('minutes', e.target.value)} /></label>}{text('Note', 'note', 2)}</>}
      {kind === 'measure' && <><Pick label="Measure" value={f.kind} onChange={(v) => set('kind', v)} options={measures} /><Pick label="Point" value={f.point} onChange={(v) => set('point', v)} options={points} />
        <label>{tx('Value')}<input type="number" step="any" value={f.value} onChange={(e) => set('value', e.target.value)} /></label>{text('Assessor', 'assessor')}
        {f.kind.startsWith('Fim') && <p className="muted">{tx('Only an accredited FIM assessor may score the FIM. Copy the total from their own score sheet.')}</p>}</>}
      {kind === 'meeting' && <>{text('Who was there', 'present')}<label className="check"><input type="checkbox" checked={f.withFamily} onChange={(e) => set('withFamily', e.target.checked)} /> {tx('With family or whānau')}</label>{text('What was decided', 'notes', 4)}<DateBox label="Next meeting" value={f.nextOn} onChange={(v) => set('nextOn', v)} /></>}
      {kind === 'end' && <><Pick label="Where the patient went" value={f.wentTo} onChange={(v) => set('wentTo', v)} options={[...places, ['Died', 'Died']]} />{text('Summary', 'summary', 3)}</>}
      <Note error={error} />
      <Buttons ok={save} label={kind === 'end' ? 'End episode' : 'Save'} onClose={onClose} />
    </Modal>
  );
}

/** Outcomes of finished episodes by condition, with a CSV download. */
function Outcomes() {
  const [to, setTo] = useState(todayIso());
  const [from, setFrom] = useState(plusDays(todayIso(), -365));
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (from && to) api(`/api/rehab/outcomes?from=${from}&to=${to}`).then((x) => { setR(x); setError(null); }).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Rehab outcomes')}</h2>
      <div className="row"><DateBox label="Ended from" value={from} onChange={setFrom} /><DateBox label="Ended to" value={to} onChange={setTo} /></div>
      <Note error={error} />
      {r && <Table label="Rehab outcomes" heads={['Rehab for', 'Episodes', 'Average days', 'Goals met', 'Goal score change', 'FIM motor change', 'Went home']} empty={r.groups.length === 0}>
        {r.groups.map((g: any) => <tr key={g.condition}><td>{name(conditions, g.condition)}</td><td>{g.episodes}</td><td>{g.averageDays}</td><td>{g.goalsMet} / {g.goals}</td><td>{signed(g.averageGasChange)}</td><td>{signed(g.averageFimMotorChange)}</td><td>{g.wentHome} / {g.episodes}</td></tr>)}
      </Table>}
      <p className="muted">{tx('The export has one line per episode, without names. It is not the AROC file format.')}</p>
      <div className="row"><ExportButton label={tx('Download outcomes')} path="/api/rehab/outcomes/download" body={{ from, to }} /></div>
    </section>
  );
}

// ================================================================== patient record banner
/** Shown on the patient record. Nothing appears without the licence, the permission or a current stay or episode. */
export function AgedCareBanner({ patientId }: { patientId: string }) {
  const { can, mod } = useSession();
  const age = mod('agedcare') && [Perm.AgeView, Perm.AgeWrite, Perm.AgeSign, Perm.AgeManage].some(can);
  const reh = mod('rehab') && [Perm.RehView, Perm.RehWrite, Perm.RehManage].some(can);
  const [r, setR] = useState<any>(null);
  const [e, setE] = useState<any>(null);
  useEffect(() => {
    setR(null); setE(null);
    if (age) api<any>(`/api/agedcare/patient/${patientId}`).then((x) => setR(x.resident)).catch(() => undefined);
    if (reh) api<any>(`/api/rehab/patient/${patientId}`).then((x) => setE(x.episode)).catch(() => undefined);
  }, [patientId, age, reh]);
  if (!r && !e) return null;
  return (
    <section className="research-banner" aria-label={tx('Aged care and rehab')}>
      {r && <div><b>{tx('Resident')}</b> <Link to="/agedcare">{r.number}</Link> · {name(levels, r.level)}{r.room && ` · ${tx('Room')} ${r.room}`}<Due due={r.due} /></div>}
      {e && <p><b>{tx('In rehab')}</b> <Link to="/rehab">{e.number}</Link> · {name(conditions, e.condition)} · {tx('Goals met')} {e.goalsMet} / {e.goals} · {e.leadClinician}</p>}
    </section>
  );
}
