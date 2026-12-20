import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, errText, formatDate, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// Research 1 (0.88.0, ADR 0105): study register, approvals, consent, eligible patients, banner, study visits and billing split, Māori data sovereignty, publications.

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

const label = (s: string) => s.replace(/([a-z])([A-Z])/g, '$1 $2');
const num = (v: string) => (v === '' || v === null || v === undefined ? null : Number(v));
const daysFrom = (n: number) => { const d = new Date(todayIso() + 'T00:00:00Z'); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0, 10); };
const money = (n: number) => n.toLocaleString('en-NZ', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

const registries: [string, string][] = [['None', 'Not registered'], ['Anzctr', 'ANZCTR'], ['ClinicalTrialsGov', 'ClinicalTrials.gov'], ['EuCtr', 'EU clinical trials'], ['Isrctn', 'ISRCTN'], ['Other', 'Other']];
const statuses = ['SettingUp', 'Recruiting', 'Paused', 'ClosedToRecruitment', 'FollowUp', 'Completed', 'Stopped'];
const kinds = ['Interventional', 'Observational', 'Registry', 'Tissue', 'Other'];
const approvalKinds: [string, string][] = [['Ethics', 'Ethics'], ['Locality', 'Locality (site)'], ['MaoriConsultation', 'Māori consultation'], ['Amendment', 'Amendment'], ['ProgressReport', 'Progress report'], ['Other', 'Other']];
const methods: [string, string][] = [['Written', 'Written'], ['Electronic', 'Electronic'], ['VerbalWitnessed', 'Verbal, witnessed'], ['Proxy', 'By a legal representative']];

// ================================================================== studies
export function Studies() {
  const { can } = useSession();
  const manage = can(Perm.StdManage);
  const [tab, setTab] = useState('studies');
  const [list, setList] = useState<any[]>([]);
  const [reminders, setReminders] = useState<any[]>([]);
  const [open, setOpen] = useState<string | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<any[]>('/api/studies').then(setList).catch((e) => setError(errText(e)));
    api<any[]>('/api/studies/reminders').then(setReminders).catch(() => undefined);
  }, []);
  useEffect(load, [load]);
  const tabs: [string, string][] = [['studies', 'Studies']];
  if (manage) tabs.push(['sovereignty', 'Māori data sovereignty']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Research studies')}</h1><p className="muted">{tx('The study register, approvals, consent and participants. BrightPAS suggests patients who may be eligible; the research team and clinicians decide who is approached.')}</p></div>
      <Note error={error} />
      {reminders.length > 0 && <div className="warn-box" role="status"><strong>{tx('Approvals ending soon')}</strong><ul>{reminders.map((r) => <li key={r.studyId + r.kind + r.expiresOn}>{r.study}: {r.kind} {r.reference} {r.daysLeft < 0 ? tx('has expired') : `${tx('ends')} ${formatDate(r.expiresOn)} (${r.daysLeft} ${tx('days')})`}</li>)}</ul></div>}
      {tabs.length > 1 && <Tabs tabs={tabs} current={tab} onPick={setTab} />}
      {tab === 'studies' && (
        <section className="card stack">
          <div className="row"><h2 className="grow">{tx('Studies')}</h2>{manage && <button className="btn btn-primary" onClick={() => setEdit(blankStudy())}>{tx('Add study')}</button>}</div>
          <Table label="Studies" heads={['Number', 'Study', 'Status', 'Registry', 'Principal investigator', 'Enrolled', 'Needs attention']} empty={list.length === 0}>
            {list.map((s) => <tr key={s.id}><td>{s.number}</td><td><button className="link" onClick={() => setOpen(s.id)}>{s.shortTitle}</button></td><td>{tx(label(s.status))}</td>
              <td>{s.registryUrl ? <a href={s.registryUrl} target="_blank" rel="noreferrer noopener">{s.registryId}</a> : (s.registryId ?? tx('Not registered'))}</td><td>{s.principalInvestigator}</td>
              <td>{s.enrolled} / {s.targetRecruits}{s.needReconsent > 0 && <span className="badge"> {s.needReconsent} {tx('to re-consent')}</span>}</td>
              <td>{[...s.blockers, ...s.warnings].join(' ')}</td></tr>)}
          </Table>
        </section>
      )}
      {tab === 'sovereignty' && <Sovereignty />}
      {open && <StudyDetail id={open} onClose={() => { setOpen(null); load(); }} onEdit={(s) => setEdit(s)} />}
      {edit && <StudyEditor study={edit} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); load(); }} />}
    </div>
  );
}

function blankStudy() {
  return { shortTitle: '', title: '', registry: 'Anzctr', registryId: '', kind: 'Interventional', phase: '', sponsor: '', principalInvestigator: '', coordinatorContact: '', status: 'SettingUp', targetRecruits: 0,
    consentVersion: 'v1', minAge: '', maxAge: '', sex: 'Any', procedureContains: '', exclusions: '', maoriData: false, careStatement: '', dataGovernanceGroup: '', bannerNote: '' };
}

function StudyEditor({ study, onClose, onSaved }: { study: any; onClose: () => void; onSaved: () => void }) {
  const [s, setS] = useState<any>({ ...study, minAge: study.minAge ?? '', maxAge: study.maxAge ?? '' });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setS({ ...s, [k]: v });
  const save = () => api('/api/studies', { method: 'POST', body: { ...s, targetRecruits: Number(s.targetRecruits) || 0, minAge: num(s.minAge), maxAge: num(s.maxAge) } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx(s.id ? 'Study' : 'Add study')} onClose={onClose} wide>
      <div className="row">
        <label>{tx('Short title')}<input value={s.shortTitle} onChange={(e) => set('shortTitle', e.target.value)} /></label>
        <label>{tx('Status')}<select value={s.status} onChange={(e) => set('status', e.target.value)}>{statuses.map((x) => <option key={x} value={x}>{tx(label(x))}</option>)}</select></label>
        <label>{tx('Kind of study')}<select value={s.kind} onChange={(e) => set('kind', e.target.value)}>{kinds.map((x) => <option key={x}>{x}</option>)}</select></label>
      </div>
      <label>{tx('Full title')}<input value={s.title} onChange={(e) => set('title', e.target.value)} /></label>
      <div className="row">
        <label>{tx('Registry')}<select value={s.registry} onChange={(e) => set('registry', e.target.value)}>{registries.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
        <label>{tx('Registry number')}<input value={s.registryId ?? ''} onChange={(e) => set('registryId', e.target.value)} placeholder="ACTRN12626000123456" /></label>
        <label>{tx('Phase')}<input value={s.phase ?? ''} onChange={(e) => set('phase', e.target.value)} /></label>
      </div>
      <div className="row">
        <label>{tx('Sponsor')}<input value={s.sponsor} onChange={(e) => set('sponsor', e.target.value)} /></label>
        <label>{tx('Principal investigator')}<input value={s.principalInvestigator} onChange={(e) => set('principalInvestigator', e.target.value)} /></label>
        <label>{tx('Research team contact')}<input value={s.coordinatorContact ?? ''} onChange={(e) => set('coordinatorContact', e.target.value)} /></label>
      </div>
      <div className="row">
        <label>{tx('Recruitment target')}<input type="number" min={0} value={s.targetRecruits} onChange={(e) => set('targetRecruits', e.target.value)} /></label>
        <label>{tx('Consent form version')}<input value={s.consentVersion} onChange={(e) => set('consentVersion', e.target.value)} /></label>
      </div>
      <fieldset className="stack"><legend>{tx('Who may be eligible')}</legend>
        <div className="row">
          <label>{tx('Youngest age')}<input type="number" min={0} value={s.minAge} onChange={(e) => set('minAge', e.target.value)} /></label>
          <label>{tx('Oldest age')}<input type="number" min={0} value={s.maxAge} onChange={(e) => set('maxAge', e.target.value)} /></label>
          <label>{tx('Sex')}<select value={s.sex} onChange={(e) => set('sex', e.target.value)}>{['Any', 'Female', 'Male'].map((x) => <option key={x}>{x}</option>)}</select></label>
        </div>
        <label>{tx('Booked procedure contains (separate with commas)')}<input value={s.procedureContains ?? ''} onChange={(e) => set('procedureContains', e.target.value)} placeholder="colonoscopy, polypectomy" /></label>
        <label>{tx('Exclusions (for the research team to check)')}<textarea value={s.exclusions ?? ''} onChange={(e) => set('exclusions', e.target.value)} /></label>
      </fieldset>
      <fieldset className="stack"><legend>{tx('Māori data sovereignty')}</legend>
        <label className="check"><input type="checkbox" checked={s.maoriData} onChange={(e) => set('maoriData', e.target.checked)} />{tx('This study collects or uses Māori data')}</label>
        <label>{tx('CARE statement (collective benefit, authority to control, responsibility, ethics)')}<textarea value={s.careStatement ?? ''} onChange={(e) => set('careStatement', e.target.value)} /></label>
        <label>{tx('Data governance group')}<input value={s.dataGovernanceGroup ?? ''} onChange={(e) => set('dataGovernanceGroup', e.target.value)} /></label>
      </fieldset>
      <label>{tx('Note on the patient banner')}<input value={s.bannerNote ?? ''} onChange={(e) => set('bannerNote', e.target.value)} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save study" onClose={onClose} />
    </Modal>
  );
}

function StudyDetail({ id, onClose, onEdit }: { id: string; onClose: () => void; onEdit: (s: any) => void }) {
  const { can, mod } = useSession();
  const manage = can(Perm.StdManage); const enrol = can(Perm.StdEnrol) || manage;
  const [d, setD] = useState<any>(null);
  const [tab, setTab] = useState('participants');
  const [form, setForm] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/studies/${id}`).then(setD).catch((e) => setError(errText(e))); }, [id]);
  useEffect(load, [load]);
  if (!d) return <Modal title={tx('Study')} onClose={onClose}><Note error={error} /></Modal>;
  const s = d.study;
  const tabs: [string, string][] = [['participants', 'Participants'], ['approvals', 'Approvals'], ['publications', 'Publications'], ['about', 'About']];
  if (enrol) tabs.splice(1, 0, ['find', 'Find patients']);
  const done = (text: string) => { setForm(null); setMsg(tx(text)); load(); };
  return (
    <Modal title={`${s.number} ${s.shortTitle}`} onClose={onClose} wide>
      <p className="muted">{s.title} · {tx(label(s.status))} · {tx('Consent form')} {s.consentVersion}</p>
      {d.blockers.length + d.warnings.length > 0 && <div className="warn-box" role="status"><ul>{[...d.blockers, ...d.warnings].map((b: string) => <li key={b}>{b}</li>)}</ul></div>}
      <Note error={error} msg={msg} />
      <Tabs tabs={tabs} current={tab} onPick={(k) => { setTab(k); setMsg(null); setError(null); }} />
      {tab === 'participants' && <>
        {enrol && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'enrol', patient: null, consentVersion: s.consentVersion, consentedOn: todayIso(), method: 'Written', consentTakenBy: '', futureContact: true, samplesForFutureUse: false, arm: '' })}>{tx('Enrol a patient')}</button></div>}
        <Table label="Participants" heads={['Study number', 'Patient', 'Status', 'Arm', 'Consent', 'Ended', '']} empty={d.participants.length === 0}>
          {d.participants.map((p: any) => <tr key={p.id}><td>{p.studyNumber}</td><td>{p.name} ({p.mrn})</td><td>{tx(label(p.status))}{p.needsReconsent && <span className="badge"> {tx('Re-consent needed')}</span>}</td><td>{p.arm}</td>
            <td>{p.consentVersion ? `${p.consentVersion}, ${formatDate(p.consentedOn)}` : ''}</td><td>{p.endedOn ? `${formatDate(p.endedOn)} ${p.scope ? label(p.scope) : ''}` : ''}</td>
            <td>{enrol && <div className="row">
              {p.status === 'Screening' && <button className="btn btn-light" onClick={() => setForm({ kind: 'enrol', patient: { id: p.patientId, name: p.name }, consentVersion: s.consentVersion, consentedOn: todayIso(), method: 'Written', consentTakenBy: '', futureContact: true, samplesForFutureUse: false, arm: '' })}>{tx('Record consent')}</button>}
              {p.needsReconsent && <button className="btn btn-light" onClick={() => setForm({ kind: 'reconsent', id: p.id, consentVersion: s.consentVersion, consentedOn: todayIso(), method: 'Written', consentTakenBy: '' })}>{tx('Re-consent')}</button>}
              {(p.status === 'Enrolled' || p.status === 'Screening') && <button className="btn btn-light" onClick={() => setForm({ kind: 'end', id: p.id, status: p.status === 'Screening' ? 'ScreenFailed' : 'Withdrawn', on: todayIso(), scope: 'NoMoreVisits', reason: '' })}>{tx('End participation')}</button>}
            </div>}</td></tr>)}
        </Table>
      </>}
      {tab === 'find' && <Candidates studyId={id} onScreened={() => { setMsg(tx('Added to screening.')); load(); }} />}
      {tab === 'approvals' && <>
        {manage && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'approval', studyId: id, approvalKind: 'Ethics', committee: '', reference: '', version: '', submittedOn: '', decidedOn: '', expiresOn: '', status: 'Approved', notes: '' })}>{tx('Add approval')}</button></div>}
        <Table label="Approvals" heads={['Kind', 'Committee', 'Reference', 'Status', 'Decided', 'Ends', 'Current']} empty={d.approvals.length === 0}>
          {d.approvals.map((a: any) => <tr key={a.id}><td>{manage ? <button className="link" onClick={() => setForm({ kind: 'approval', id: a.id, studyId: id, approvalKind: a.kind, committee: a.committee, reference: a.reference ?? '', version: a.version ?? '', submittedOn: a.submittedOn ?? '', decidedOn: a.decidedOn ?? '', expiresOn: a.expiresOn ?? '', status: a.status, notes: a.notes ?? '' })}>{tx(label(a.kind))}</button> : tx(label(a.kind))}</td>
            <td>{a.committee}</td><td>{a.reference}</td><td>{tx(a.status)}</td><td>{a.decidedOn ? formatDate(a.decidedOn) : ''}</td><td>{a.expiresOn ? `${formatDate(a.expiresOn)} (${a.daysLeft} ${tx('days')})` : ''}</td><td>{a.current ? tx('Yes') : tx('No')}</td></tr>)}
        </Table>
      </>}
      {tab === 'publications' && <>
        {manage && <div className="row"><button className="btn btn-primary" onClick={() => setForm({ kind: 'publication', studyId: id, title: '', journal: '', year: new Date().getFullYear(), doi: '', maoriAcknowledged: false, sharedWithParticipants: false, sharedWithCommunity: false, notes: '' })}>{tx('Add publication')}</button></div>}
        <Table label="Publications" heads={['Title', 'Journal', 'Year', 'DOI', 'Māori acknowledged', 'Shared back']} empty={d.publications.length === 0}>
          {d.publications.map((p: any) => <tr key={p.id}><td>{p.title}</td><td>{p.journal}</td><td>{p.year}</td><td>{p.doi && <a href={`https://doi.org/${p.doi}`} target="_blank" rel="noreferrer noopener">{p.doi}</a>}</td>
            <td>{p.maoriAcknowledged ? tx('Yes') : tx('No')}</td><td>{[p.sharedWithParticipants && tx('participants'), p.sharedWithCommunity && tx('iwi or community')].filter(Boolean).join(', ') || tx('No')}</td></tr>)}
        </Table>
      </>}
      {tab === 'about' && <div className="stack">
        <p><b>{tx('Sponsor')}</b> {s.sponsor} · <b>{tx('Principal investigator')}</b> {s.principalInvestigator}{s.coordinatorContact && <> · <b>{tx('Contact')}</b> {s.coordinatorContact}</>}</p>
        <p><b>{tx('Registry')}</b> {d.registryUrl ? <a href={d.registryUrl} target="_blank" rel="noreferrer noopener">{s.registryId}</a> : (s.registryId ?? tx('Not registered'))}</p>
        <p><b>{tx('Eligible')}</b> {[s.minAge != null && `${tx('from')} ${s.minAge}`, s.maxAge != null && `${tx('to')} ${s.maxAge}`, s.sex !== 'Any' && s.sex, s.procedureContains].filter(Boolean).join(', ') || tx('anyone booked')}</p>
        {s.exclusions && <p><b>{tx('Exclusions')}</b> {s.exclusions}</p>}
        {s.maoriData && <p><b>{tx('CARE statement')}</b> {s.careStatement ?? tx('Not written yet.')} {s.dataGovernanceGroup && <>({s.dataGovernanceGroup})</>}</p>}
        {manage && <div className="row"><button className="btn btn-light" onClick={() => onEdit(s)}>{tx('Edit study')}</button></div>}
        {mod('studyvisits') && <p className="muted">{tx('The visit schedule and who pays are on the Study visits page.')}</p>}
      </div>}
      {form?.kind === 'enrol' && <EnrolForm studyId={id} form={form} onClose={() => setForm(null)} onDone={(v) => done(v > 0 ? `Enrolled. ${v} study visits made.` : 'Enrolled.')} />}
      {form?.kind === 'reconsent' && <ConsentForm title="Re-consent" form={form} path={`/api/studies/participants/${form.id}/reconsent`} onClose={() => setForm(null)} onDone={() => done('Re-consent recorded.')} />}
      {form?.kind === 'end' && <EndForm form={form} onClose={() => setForm(null)} onDone={() => done('Participation ended.')} />}
      {form?.kind === 'approval' && <ApprovalForm form={form} onClose={() => setForm(null)} onDone={() => done('Approval saved.')} />}
      {form?.kind === 'publication' && <PublicationForm form={form} onClose={() => setForm(null)} onDone={() => done('Publication saved.')} />}
    </Modal>
  );
}

function ConsentFields({ f, set }: { f: any; set: (k: string, v: unknown) => void }) {
  return <div className="row">
    <label>{tx('Consent form version')}<input value={f.consentVersion} onChange={(e) => set('consentVersion', e.target.value)} /></label>
    <label>{tx('Consent date')}<input type="date" value={f.consentedOn} onChange={(e) => set('consentedOn', e.target.value)} /></label>
    <label>{tx('How')}<select value={f.method} onChange={(e) => set('method', e.target.value)}>{methods.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
    <label>{tx('Taken by or witness')}<input value={f.consentTakenBy} onChange={(e) => set('consentTakenBy', e.target.value)} /></label>
  </div>;
}

function EnrolForm({ studyId, form, onClose, onDone }: { studyId: string; form: any; onClose: () => void; onDone: (visits: number) => void }) {
  const [f, setF] = useState<any>(form);
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const patientId = form.patient?.id ?? patient?.id;
  const save = () => {
    if (!patientId) { setError(tx('Choose a patient.')); return; }
    api<any>('/api/studies/enrol', { method: 'POST', body: { studyId, patientId, consentVersion: f.consentVersion, consentedOn: f.consentedOn, method: f.method, consentTakenBy: f.consentTakenBy || null, futureContact: f.futureContact, samplesForFutureUse: f.samplesForFutureUse, arm: f.arm || null } })
      .then((r) => onDone(r?.visits ?? 0)).catch((e) => setError(errText(e)));
  };
  return (
    <Modal title={tx('Record consent and enrol')} onClose={onClose}>
      {form.patient ? <p><b>{form.patient.name}</b></p> : <PatientPicker value={patient} onChange={setPatient} />}
      <ConsentFields f={f} set={set} />
      <label>{tx('Arm (if known)')}<input value={f.arm} onChange={(e) => set('arm', e.target.value)} /></label>
      <label className="check"><input type="checkbox" checked={f.futureContact} onChange={(e) => set('futureContact', e.target.checked)} />{tx('Agrees to be contacted about future research')}</label>
      <label className="check"><input type="checkbox" checked={f.samplesForFutureUse} onChange={(e) => set('samplesForFutureUse', e.target.checked)} />{tx('Agrees samples may be kept for future research')}</label>
      <Note error={error} />
      <Buttons ok={save} label="Enrol" onClose={onClose} />
    </Modal>
  );
}

function ConsentForm({ title, form, path, onClose, onDone }: { title: string; form: any; path: string; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>(form);
  const [error, setError] = useState<string | null>(null);
  const save = () => api(path, { method: 'POST', body: { consentVersion: f.consentVersion, consentedOn: f.consentedOn, method: f.method, consentTakenBy: f.consentTakenBy || null } }).then(onDone).catch((e) => setError(errText(e)));
  return <Modal title={tx(title)} onClose={onClose}><ConsentFields f={f} set={(k, v) => setF({ ...f, [k]: v })} /><Note error={error} /><Buttons ok={save} label="Save" onClose={onClose} /></Modal>;
}

function EndForm({ form, onClose, onDone }: { form: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>(form);
  const [error, setError] = useState<string | null>(null);
  const save = () => api(`/api/studies/participants/${f.id}/end`, { method: 'POST', body: { status: f.status, on: f.on, scope: f.status === 'Withdrawn' ? f.scope : null, reason: f.reason || null } }).then(onDone).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('End participation')} onClose={onClose}>
      <div className="row">
        <label>{tx('Outcome')}<select value={f.status} onChange={(e) => setF({ ...f, status: e.target.value })}>{[['Withdrawn', 'Withdrawn'], ['Completed', 'Completed the study'], ['ScreenFailed', 'Screen failure']].map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        <label>{tx('Date')}<input type="date" value={f.on} onChange={(e) => setF({ ...f, on: e.target.value })} /></label>
      </div>
      {f.status === 'Withdrawn' && <label>{tx('How far the withdrawal goes')}<select value={f.scope} onChange={(e) => setF({ ...f, scope: e.target.value })}>
        {[['NoMoreVisits', 'No more visits – data so far may be used'], ['NoMoreData', 'No more visits or new data'], ['RemoveAll', 'Remove samples and data where possible']].map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>}
      <label>{tx('Reason')}<input value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save" onClose={onClose} />
    </Modal>
  );
}

function ApprovalForm({ form, onClose, onDone }: { form: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>(form);
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const d = (v: string) => (v ? v : null);
  const save = () => api('/api/studies/approvals', { method: 'POST', body: { id: f.id ?? null, studyId: f.studyId, kind: f.approvalKind, committee: f.committee, reference: f.reference || null, version: f.version || null, submittedOn: d(f.submittedOn), decidedOn: d(f.decidedOn), expiresOn: d(f.expiresOn), status: f.status, notes: f.notes || null } }).then(onDone).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx(f.id ? 'Approval' : 'Add approval')} onClose={onClose}>
      <div className="row">
        <label>{tx('Kind')}<select value={f.approvalKind} onChange={(e) => set('approvalKind', e.target.value)}>{approvalKinds.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        <label>{tx('Status')}<select value={f.status} onChange={(e) => set('status', e.target.value)}>{['Pending', 'Approved', 'Declined', 'Withdrawn'].map((x) => <option key={x}>{x}</option>)}</select></label>
      </div>
      <label>{tx('Committee or group')}<input value={f.committee} onChange={(e) => set('committee', e.target.value)} /></label>
      <div className="row">
        <label>{tx('Reference')}<input value={f.reference} onChange={(e) => set('reference', e.target.value)} /></label>
        <label>{tx('Version')}<input value={f.version} onChange={(e) => set('version', e.target.value)} /></label>
      </div>
      <div className="row">
        <label>{tx('Sent')}<input type="date" value={f.submittedOn} onChange={(e) => set('submittedOn', e.target.value)} /></label>
        <label>{tx('Decided')}<input type="date" value={f.decidedOn} onChange={(e) => set('decidedOn', e.target.value)} /></label>
        <label>{tx('Ends')}<input type="date" value={f.expiresOn} onChange={(e) => set('expiresOn', e.target.value)} /></label>
      </div>
      <label>{tx('Notes')}<input value={f.notes} onChange={(e) => set('notes', e.target.value)} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save approval" onClose={onClose} />
    </Modal>
  );
}

function PublicationForm({ form, onClose, onDone }: { form: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>(form);
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, v: unknown) => setF({ ...f, [k]: v });
  const save = () => api('/api/studies/publications', { method: 'POST', body: { ...f, year: Number(f.year), doi: f.doi || null, journal: f.journal || null, notes: f.notes || null } }).then(onDone).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Add publication')} onClose={onClose}>
      <label>{tx('Title')}<input value={f.title} onChange={(e) => set('title', e.target.value)} /></label>
      <div className="row">
        <label>{tx('Journal')}<input value={f.journal} onChange={(e) => set('journal', e.target.value)} /></label>
        <label>{tx('Year')}<input type="number" value={f.year} onChange={(e) => set('year', e.target.value)} /></label>
        <label>{tx('DOI')}<input value={f.doi} onChange={(e) => set('doi', e.target.value)} placeholder="10.1234/abcd" /></label>
      </div>
      <label className="check"><input type="checkbox" checked={f.maoriAcknowledged} onChange={(e) => set('maoriAcknowledged', e.target.checked)} />{tx('Acknowledges Māori participation and data')}</label>
      <label className="check"><input type="checkbox" checked={f.sharedWithParticipants} onChange={(e) => set('sharedWithParticipants', e.target.checked)} />{tx('Results shared with participants')}</label>
      <label className="check"><input type="checkbox" checked={f.sharedWithCommunity} onChange={(e) => set('sharedWithCommunity', e.target.checked)} />{tx('Results shared with iwi or the community')}</label>
      <Note error={error} />
      <Buttons ok={save} label="Save publication" onClose={onClose} />
    </Modal>
  );
}

function Candidates({ studyId, onScreened }: { studyId: string; onScreened: () => void }) {
  const [days, setDays] = useState('90');
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const search = () => { setError(null); api(`/api/studies/${studyId}/candidates?days=${Number(days) || 90}`).then(setR).catch((e) => setError(errText(e))); };
  const screen = (patientId: string) => api('/api/studies/screen', { method: 'POST', body: { studyId, patientId } }).then(() => { onScreened(); search(); }).catch((e) => setError(errText(e)));
  return (
    <div className="stack">
      <p className="muted">{tx('Patients booked for theatre who match the age, sex and procedure. People who said no to research contact and current participants are left out; test patients are marked. Each search is recorded.')}</p>
      <div className="row"><label>{tx('Days ahead')}<input type="number" min={1} max={365} value={days} onChange={(e) => setDays(e.target.value)} /></label><button className="btn btn-primary" onClick={search}>{tx('Find patients')}</button></div>
      <Note error={error} />
      {r && <>
        <p role="status">{r.candidates.length} {tx('possible')} · {r.noContact} {tx('not to be contacted')} · {r.excluded} {tx('left out')}</p>
        <Table label="Possible participants" heads={['Patient', 'Age', 'Sex', 'Procedure', 'Date', 'Research contact', '']} empty={r.candidates.length === 0}>
          {r.candidates.map((c: any) => <tr key={c.patientId}><td>{c.name} ({c.mrn}){c.testPatient && <span className="badge test"> {tx('TEST PATIENT')}</span>}</td><td>{c.age}</td><td>{c.sex}</td><td>{c.procedure}</td><td>{formatDate(c.date)}</td><td>{tx(c.contact)}</td>
            <td><button className="btn btn-light" onClick={() => screen(c.patientId)}>{tx('Add to screening')}</button></td></tr>)}
        </Table>
      </>}
    </div>
  );
}

function Sovereignty() {
  const [rows, setRows] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/studies/sovereignty').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Māori data sovereignty')}</h2>
      <p className="muted">{tx('Studies that use Māori data, checked against the CARE principles and Te Mana Raraunga: consultation, governance, Māori participants and whether results went back.')}</p>
      <Note error={error} />
      <Table label="Māori data sovereignty" heads={['Study', 'Consultation', 'CARE statement', 'Governance group', 'Participants', 'Māori', 'Publications', 'To do']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.studyId}><td>{r.number} {r.shortTitle}</td><td>{r.maoriConsultation ? tx('Yes') : tx('No')}</td><td>{r.careStatement ? tx('Yes') : tx('No')}</td><td>{r.dataGovernanceGroup}</td>
          <td>{r.participants}</td><td>{r.maoriParticipants}</td><td>{r.publicationsAcknowledging} / {r.publications} {tx('acknowledge')}</td><td>{r.gaps.join(' ')}</td></tr>)}
      </Table>
    </section>
  );
}

// ================================================================== participant banner (patient record)
export function StudyBanner({ patientId }: { patientId: string }) {
  const { can } = useSession();
  const [b, setB] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/studies/banner/${patientId}`).then(setB).catch(() => undefined); }, [patientId]);
  useEffect(load, [load]);
  if (!b) return null;
  const setContact = (happy: boolean) => api('/api/studies/contact', { method: 'POST', body: { patientId, happy, note: null } }).then(load).catch((e) => setError(errText(e)));
  const contact = b.happyToBeContacted === true ? 'Happy to be contacted about research' : b.happyToBeContacted === false ? 'Not to be contacted about research' : 'Research contact not asked';
  return (
    <section className="research-banner" aria-label={tx('Research')}>
      {b.studies.map((s: any) => <p key={s.studyId}><b>{tx('Research participant')}</b> {s.study} ({s.studyNumber}, {tx(s.status)}){s.arm && ` · ${tx('Arm')}: ${s.arm}`} · {s.principalInvestigator}{s.contact && ` · ${s.contact}`}
        {s.note && <> · {s.note}</>}{s.needsReconsent && <span className="badge"> {tx('Re-consent needed')}</span>}</p>)}
      <p className="small">{tx(contact)}{can(Perm.PatientEdit) && <> <button className="link" onClick={() => setContact(true)}>{tx('Mark happy to be contacted')}</button> · <button className="link" onClick={() => setContact(false)}>{tx('Mark not to be contacted')}</button></>}</p>
      <Note error={error} />
    </section>
  );
}

// ================================================================== study visits
export function StudyVisits() {
  const { can } = useSession();
  const manage = can(Perm.StvManage);
  const [tab, setTab] = useState('visits');
  const tabs: [string, string][] = [['visits', 'Visits'], ['whopays', 'Who pays']];
  if (manage) tabs.push(['schedule', 'Visit schedule'], ['split', 'Billing split']);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Study visits')}</h1><p className="muted">{tx('Visits from each study protocol with their windows. Each test or procedure is paid by the sponsor or by the hospital, so trial work is not charged to the patient.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'visits' && <Visits canRecord={can(Perm.StvRecord) || manage} />}
      {tab === 'whopays' && <WhoPays />}
      {tab === 'schedule' && <Schedule />}
      {tab === 'split' && <Split />}
    </div>
  );
}

function Visits({ canRecord }: { canRecord: boolean }) {
  const [from, setFrom] = useState(daysFrom(-30));
  const [to, setTo] = useState(daysFrom(60));
  const [rows, setRows] = useState<any[]>([]);
  const [rec, setRec] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(`/api/studyvisits?from=${from}&to=${to}`).then(setRows).catch((e) => setError(errText(e))); }, [from, to]);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label></div>
      <Note error={error} />
      <Table label="Study visits" heads={['Due', 'Window', 'Study', 'Participant', 'Visit', 'Status', '']} empty={rows.length === 0}>
        {rows.map((v) => <tr key={v.id}><td>{formatDate(v.due)}</td><td>{formatDate(v.windowFrom)} – {formatDate(v.windowTo)}</td><td>{v.study}</td><td>{v.patient} ({v.studyNumber})</td><td>{v.name}</td>
          <td>{tx(v.status)}{v.doneOn && ` ${formatDate(v.doneOn)}`}{v.outOfWindow && <span className="badge"> {tx('Out of window')}</span>}</td>
          <td>{canRecord && v.status === 'Due' && <button className="btn btn-light" onClick={() => setRec({ ...v, status: 'Done', doneOn: todayIso(), done: v.items.map((i: any) => i.id), notes: '' })}>{tx('Record visit')}</button>}</td></tr>)}
      </Table>
      {rec && <RecordVisit v={rec} onClose={() => setRec(null)} onDone={() => { setRec(null); load(); }} />}
    </section>
  );
}

function RecordVisit({ v, onClose, onDone }: { v: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>(v);
  const [error, setError] = useState<string | null>(null);
  const toggle = (id: string) => setF({ ...f, done: f.done.includes(id) ? f.done.filter((x: string) => x !== id) : [...f.done, id] });
  const save = () => api(`/api/studyvisits/${v.id}/record`, { method: 'POST', body: { status: f.status, doneOn: f.status === 'Done' ? f.doneOn : null, itemsDone: f.status === 'Done' ? f.done : [], notes: f.notes || null } }).then(onDone).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Record visit')}: ${v.name}`} onClose={onClose}>
      <p className="muted">{v.patient} · {v.study} · {tx('Window')} {formatDate(v.windowFrom)} – {formatDate(v.windowTo)}</p>
      <div className="row">
        <label>{tx('Outcome')}<select value={f.status} onChange={(e) => setF({ ...f, status: e.target.value })}>{['Done', 'Missed', 'Cancelled'].map((x) => <option key={x}>{x}</option>)}</select></label>
        {f.status === 'Done' && <label>{tx('Date done')}<input type="date" value={f.doneOn} onChange={(e) => setF({ ...f, doneOn: e.target.value })} /></label>}
      </div>
      {f.status === 'Done' && <fieldset className="stack"><legend>{tx('Items done')}</legend>{v.items.map((i: any) => <label key={i.id} className="check"><input type="checkbox" checked={f.done.includes(i.id)} onChange={() => toggle(i.id)} />{i.item} ({tx(i.paidBy === 'Sponsor' ? 'sponsor pays' : 'hospital pays')})</label>)}</fieldset>}
      <label>{tx('Notes (needed if missed, cancelled or out of window)')}<input value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save visit" onClose={onClose} />
    </Modal>
  );
}

function WhoPays() {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [date, setDate] = useState(todayIso());
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (patient) api(`/api/studyvisits/whopays/${patient.id}?date=${date}`).then(setR).catch((e) => setError(errText(e))); else setR(null); }, [patient, date]);
  return (
    <section className="card stack">
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
      <Note error={error} />
      {r && <>
        <p role="status"><b>{tx(r.advice)}</b></p>
        <Table label="Study items" heads={['Study', 'Visit', 'Item', 'Paid by']} empty={r.items.length === 0}>
          {r.items.map((i: any, n: number) => <tr key={n}><td>{i.study}</td><td>{i.visit}</td><td>{i.item}</td><td>{tx(i.paidBy)}</td></tr>)}
        </Table>
      </>}
    </section>
  );
}

function StudyChooser({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const [list, setList] = useState<any[]>([]);
  useEffect(() => { api<any[]>('/api/studies?closed=false').then((l) => { setList(l); if (!value && l.length > 0) onChange(l[0].id); }).catch(() => undefined); }, []); // eslint-disable-line react-hooks/exhaustive-deps
  return <label>{tx('Study')}<select value={value} onChange={(e) => onChange(e.target.value)}>{list.map((s) => <option key={s.id} value={s.id}>{s.number} {s.shortTitle}</option>)}</select></label>;
}

function Schedule() {
  const [study, setStudy] = useState('');
  const [rows, setRows] = useState<any[]>([]);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { if (study) api<any[]>(`/api/studyvisits/schedule/${study}`).then(setRows).catch((e) => setError(errText(e))); }, [study]);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row"><StudyChooser value={study} onChange={setStudy} />{study && <button className="btn btn-primary" onClick={() => setEdit({ studyId: study, name: '', day: 0, windowBefore: 0, windowAfter: 0, items: [{ item: '', paidBy: 'Sponsor', price: 0 }] })}>{tx('Add visit to schedule')}</button>}</div>
      <Note error={error} />
      <Table label="Visit schedule" heads={['Day', 'Visit', 'Window', 'Items']} empty={rows.length === 0}>
        {rows.map((v) => <tr key={v.id}><td>{v.day}</td><td><button className="link" onClick={() => setEdit({ ...v, items: v.items.map((i: any) => ({ item: i.item, paidBy: i.paidBy, price: i.price })) })}>{v.name}</button></td><td>−{v.windowBefore} / +{v.windowAfter} {tx('days')}</td>
          <td>{v.items.map((i: any) => `${i.item} (${i.paidBy === 'Sponsor' ? tx('sponsor') : tx('hospital')} $${money(i.price)})`).join('; ')}</td></tr>)}
      </Table>
      {edit && <ScheduleForm v={edit} onClose={() => setEdit(null)} onDone={() => { setEdit(null); load(); }} />}
    </section>
  );
}

function ScheduleForm({ v, onClose, onDone }: { v: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState<any>(v);
  const [error, setError] = useState<string | null>(null);
  const setItem = (n: number, k: string, val: unknown) => setF({ ...f, items: f.items.map((i: any, j: number) => (j === n ? { ...i, [k]: val } : i)) });
  const save = () => api('/api/studyvisits/schedule', { method: 'POST', body: { id: f.id ?? null, studyId: f.studyId, name: f.name, day: Number(f.day), windowBefore: Number(f.windowBefore), windowAfter: Number(f.windowAfter), items: f.items.filter((i: any) => i.item.trim()).map((i: any) => ({ ...i, price: Number(i.price) || 0 })) } }).then(onDone).catch((e) => setError(errText(e)));
  const remove = () => api(`/api/studyvisits/schedule/${f.id}`, { method: 'DELETE' }).then(onDone).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx(f.id ? 'Scheduled visit' : 'Add visit to schedule')} onClose={onClose} wide>
      <div className="row">
        <label>{tx('Visit name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} /></label>
        <label>{tx('Day after enrolment')}<input type="number" min={0} value={f.day} onChange={(e) => setF({ ...f, day: e.target.value })} /></label>
        <label>{tx('Days early allowed')}<input type="number" min={0} value={f.windowBefore} onChange={(e) => setF({ ...f, windowBefore: e.target.value })} /></label>
        <label>{tx('Days late allowed')}<input type="number" min={0} value={f.windowAfter} onChange={(e) => setF({ ...f, windowAfter: e.target.value })} /></label>
      </div>
      <fieldset className="stack"><legend>{tx('Tests and procedures')}</legend>
        {f.items.map((i: any, n: number) => <div className="row" key={n}>
          <label>{tx('Item')}<input value={i.item} onChange={(e) => setItem(n, 'item', e.target.value)} /></label>
          <label>{tx('Paid by')}<select value={i.paidBy} onChange={(e) => setItem(n, 'paidBy', e.target.value)}><option value="Sponsor">{tx('Sponsor')}</option><option value="Hospital">{tx('Hospital (standard care)')}</option></select></label>
          <label>{tx('Price')}<input type="number" min={0} step="0.01" value={i.price} onChange={(e) => setItem(n, 'price', e.target.value)} /></label>
        </div>)}
        <div className="row"><button className="btn btn-light" onClick={() => setF({ ...f, items: [...f.items, { item: '', paidBy: 'Sponsor', price: 0 }] })}>{tx('Add item')}</button></div>
      </fieldset>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save visit')}</button>{f.id && <button className="btn btn-light" onClick={remove}>{tx('Remove from schedule')}</button>}<button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Split() {
  const [from, setFrom] = useState(daysFrom(-30));
  const [to, setTo] = useState(todayIso());
  const [r, setR] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api(`/api/studyvisits/split?from=${from}&to=${to}`).then(setR).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
        <ExportButton label={tx('Download the split')} path="/api/studyvisits/split/download" body={{ from, to }} /></div>
      <Note error={error} />
      {r && <>
        <p role="status"><b>{tx('Sponsor pays')}</b> ${money(r.sponsorTotal)} · <b>{tx('Hospital pays')}</b> ${money(r.hospitalTotal)}</p>
        <Table label="Billing split" heads={['Study', 'Sponsor', 'Item', 'Paid by', 'Count', 'Total']} empty={r.studies.length === 0}>
          {r.studies.flatMap((s: any) => s.items.map((i: any) => <tr key={s.studyId + i.item + i.paidBy}><td>{s.study}</td><td>{s.sponsor}</td><td>{i.item}</td><td>{tx(i.paidBy)}</td><td>{i.count}</td><td>${money(i.total)}</td></tr>))}
        </Table>
      </>}
    </section>
  );
}
