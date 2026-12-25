import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, downloadPost, errText, formatDate, nzDateTime, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import { tx } from '../i18n';

// Research 2 (0.89.0, ADR 0106): trial adverse events, trial medicines, biobank, research finance, research data (sponsor exports, monitors,
// trusted research environment, OMOP) and the outside monitor's own page.

function Tabs({ tabs, current, onPick }: { tabs: [string, string][]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function Buttons({ ok, label: l, onClose }: { ok: () => void; label: string; onClose: () => void }) {
  return <div className="row"><button className="btn btn-primary" onClick={ok}>{tx(l)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>;
}

function Table({ label: l, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(l)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

const label = (s: string) => s.replace(/([a-z])([A-Z])/g, '$1 $2');
const money = (n: number) => n.toLocaleString('en-NZ', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const daysFrom = (n: number) => { const d = new Date(todayIso() + 'T00:00:00Z'); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0, 10); };
const iso = (local: string) => (local ? new Date(local).toISOString() : null);

type Pick = { id: string; number: string; title: string };
type Part = { id: string; studyNumber: string; status: string; samplesForFutureUse: boolean };

function useStudies(base: string) {
  const [studies, setStudies] = useState<Pick[]>([]);
  const [study, setStudy] = useState('');
  useEffect(() => { api<Pick[]>(`${base}/studies`).then((s) => { setStudies(s); if (s.length > 0) setStudy((x) => x || s[0].id); }).catch(() => undefined); }, [base]);
  return { studies, study, setStudy };
}

function StudySelect({ studies, study, setStudy, any }: { studies: Pick[]; study: string; setStudy: (s: string) => void; any?: boolean }) {
  return <label>{tx('Study')}<select value={study} onChange={(e) => setStudy(e.target.value)}>{any && <option value="">{tx('All studies')}</option>}{studies.map((s) => <option key={s.id} value={s.id}>{s.number} {s.title}</option>)}</select></label>;
}

function useParticipants(base: string, study: string) {
  const [parts, setParts] = useState<Part[]>([]);
  useEffect(() => { if (study) api<Part[]>(`${base}/participants?studyId=${study}`).then(setParts).catch(() => setParts([])); }, [base, study]);
  return parts;
}

// ================================================================== adverse events
const severities = ['Mild', 'Moderate', 'Severe', 'LifeThreatening', 'Death'];
const causalities = ['NotRelated', 'Unlikely', 'Possible', 'Probable', 'Definite'];
const outcomes = ['Ongoing', 'Recovered', 'RecoveredWithSequelae', 'Fatal', 'Unknown'];
const regulators: [string, string][] = [['', 'None / not yet'], ['Medsafe', 'Medsafe (NZ)'], ['Tga', 'TGA (Australia)'], ['Mhra', 'MHRA (UK)'], ['Fda', 'FDA (US)'], ['Ema', 'EMA (EU)']];

export function TrialSafety() {
  const { can } = useSession();
  const write = can(Perm.TsafRecord) || can(Perm.TsafReport);
  const { studies, study, setStudy } = useStudies('/api/trialsafety');
  const [openOnly, setOpenOnly] = useState(false);
  const [list, setList] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [add, setAdd] = useState(false);
  const [outcome, setOutcome] = useState<any>(null);
  const [report, setReport] = useState<any>(null);
  const [text, setText] = useState<string | null>(null);
  const [cioms, setCioms] = useState<any>(null);
  const load = useCallback(() => {
    api<any[]>(`/api/trialsafety?open=${openOnly}${study ? `&studyId=${study}` : ''}`).then(setList).catch((e) => setError(errText(e)));
  }, [study, openOnly]);
  useEffect(load, [load]);
  const overdue = list.filter((e) => e.overdue.length > 0);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Trial adverse events')}</h1><p className="muted">{tx('Adverse events in research participants. Serious events go to the sponsor within 24 hours; a SUSAR (serious, possibly related and unexpected) also goes to the regulator within 7 or 15 days and to the ethics committee. BrightPAS keeps the clocks; the sponsor\'s own system still sends the report.')}</p></div>
      <Note error={error} />
      {overdue.length > 0 && <div className="warn-box" role="status"><strong>{tx('Reports overdue')}</strong><ul>{overdue.map((e) => <li key={e.id}>{e.number} {e.term}: {e.overdue.join(', ')}</li>)}</ul></div>}
      <section className="card stack">
        <div className="row">
          <StudySelect studies={studies} study={study} setStudy={setStudy} any />
          <label className="check"><input type="checkbox" checked={openOnly} onChange={(e) => setOpenOnly(e.target.checked)} />{tx('Ongoing only')}</label>
          <span className="grow" />
          {can(Perm.TsafRecord) && <button className="btn btn-primary" onClick={() => setAdd(true)}>{tx('Record adverse event')}</button>}
        </div>
        <Table label="Adverse events" heads={['Number', 'Participant', 'Event', 'Seriousness', 'Causality', 'Outcome', 'Sponsor due', 'Regulator due', 'Actions']} empty={list.length === 0}>
          {list.map((e) => <tr key={e.id}><td>{e.number}</td><td>{e.study} {e.studyNumber}</td><td>{e.term}<div className="muted">{tx('Onset')} {formatDate(e.onset)} · {tx(label(e.severity))}</div></td>
            <td>{e.susar ? <span className="badge warn">SUSAR</span> : e.serious ? <span className="badge warn">SAE</span> : tx('Not serious')}</td>
            <td>{tx(label(e.causality))}{e.expected ? '' : <div className="muted">{tx('Unexpected')}</div>}</td><td>{tx(label(e.outcome))}</td>
            <td>{e.sponsorDue ? (e.sponsorSent ? tx('Sent') : nzDateTime(e.sponsorDue)) : '—'}</td>
            <td>{e.regulatorDue ? (e.regulatorSent ? tx('Sent') : `${e.regulator ?? ''} ${nzDateTime(e.regulatorDue)}`) : '—'}</td>
            <td><div className="row">
              <button className="btn btn-light btn-small" onClick={() => api<any>(`/api/trialsafety/${e.id}/text`).then((r) => setText(r.text)).catch((x) => setError(errText(x)))}>{tx('Report text')}</button>
              {write && <button className="btn btn-light btn-small" onClick={() => setOutcome(e)}>{tx('Outcome')}</button>}
              {can(Perm.TsafReport) && e.serious && <button className="btn btn-light btn-small" onClick={() => setReport(e)}>{tx('Record report sent')}</button>}
              {can(Perm.TsafReport) && <button className="btn btn-light btn-small" onClick={() => setCioms(e)}>{tx('CIOMS form')}</button>}
            </div></td></tr>)}
        </Table>
      </section>
      {add && <AeEditor studies={studies} onClose={() => setAdd(false)} onSaved={() => { setAdd(false); load(); }} />}
      {outcome && <AeOutcomeEditor ev={outcome} onClose={() => setOutcome(null)} onSaved={() => { setOutcome(null); load(); }} />}
      {report && <AeReportEditor ev={report} onClose={() => setReport(null)} onSaved={() => { setReport(null); load(); }} />}
      {cioms && <CiomsPanel ev={cioms} canWrite={write} onClose={() => { setCioms(null); load(); }} />}
      {text && <Modal title={tx('Adverse event report')} onClose={() => setText(null)} wide><pre className="report-text" tabIndex={0}>{text}</pre></Modal>}
    </div>
  );
}

function AeEditor({ studies, onClose, onSaved }: { studies: Pick[]; onClose: () => void; onSaved: () => void }) {
  const [study, setStudy] = useState(studies[0]?.id ?? '');
  const parts = useParticipants('/api/trialsafety', study);
  const [f, setF] = useState<any>({ participantId: '', term: '', description: '', onset: todayIso(), awareAt: '', severity: 'Mild', serious: false, seriousReason: '', causality: 'NotRelated', expected: true, actionTaken: '', regulator: '' });
  const set = (k: string, v: unknown) => setF((x: any) => ({ ...x, [k]: v }));
  const [error, setError] = useState<string | null>(null);
  const save = () => api('/api/trialsafety', { method: 'POST', body: { ...f, participantId: f.participantId || parts[0]?.id, awareAt: iso(f.awareAt), regulator: f.regulator || null, seriousReason: f.seriousReason || null, description: f.description || null, actionTaken: f.actionTaken || null } })
    .then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Record adverse event')} onClose={onClose} wide>
      <div className="row"><StudySelect studies={studies} study={study} setStudy={setStudy} />
        <label>{tx('Participant')}<select value={f.participantId} onChange={(e) => set('participantId', e.target.value)}>{parts.map((p) => <option key={p.id} value={p.id}>{p.studyNumber} ({tx(p.status)})</option>)}</select></label></div>
      <label>{tx('Event')}<input value={f.term} onChange={(e) => set('term', e.target.value)} placeholder={tx('For example: low blood pressure')} /></label>
      <label>{tx('Description')}<textarea value={f.description} onChange={(e) => set('description', e.target.value)} /></label>
      <div className="row">
        <label>{tx('Onset')}<input type="date" value={f.onset} onChange={(e) => set('onset', e.target.value)} /></label>
        <label>{tx('Site first knew (blank = now)')}<input type="datetime-local" value={f.awareAt} onChange={(e) => set('awareAt', e.target.value)} /></label>
        <label>{tx('Severity')}<select value={f.severity} onChange={(e) => set('severity', e.target.value)}>{severities.map((s) => <option key={s} value={s}>{tx(label(s))}</option>)}</select></label>
      </div>
      <div className="row">
        <label className="check"><input type="checkbox" checked={f.serious} onChange={(e) => set('serious', e.target.checked)} />{tx('Serious')}</label>
        {f.serious && <label>{tx('Why serious')}<select value={f.seriousReason} onChange={(e) => set('seriousReason', e.target.value)}><option value="">—</option>{['Death', 'Life-threatening', 'Hospital stay', 'Disability', 'Birth defect', 'Important medical event'].map((r) => <option key={r} value={r}>{tx(r)}</option>)}</select></label>}
        <label>{tx('Causality')}<select value={f.causality} onChange={(e) => set('causality', e.target.value)}>{causalities.map((s) => <option key={s} value={s}>{tx(label(s))}</option>)}</select></label>
        <label className="check"><input type="checkbox" checked={f.expected} onChange={(e) => set('expected', e.target.checked)} />{tx('Expected (in the investigator brochure)')}</label>
      </div>
      <div className="row">
        <label>{tx('Action taken')}<input value={f.actionTaken} onChange={(e) => set('actionTaken', e.target.value)} /></label>
        <label>{tx('Regulator')}<select value={f.regulator} onChange={(e) => set('regulator', e.target.value)}>{regulators.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Save event" onClose={onClose} />
    </Modal>
  );
}

const yesNo: [string, string][] = [['Unknown', 'Not known'], ['Yes', 'Yes'], ['No', 'No'], ['NotApplicable', 'Not applicable']];

/** CIOMS I form (0.90): suspect medicine details, PDF download, and email or Outlook draft to Medsafe CARM, the sponsor or ethics. */
function CiomsPanel({ ev, canWrite, onClose }: { ev: any; canWrite: boolean; onClose: () => void }) {
  const [f, setF] = useState<any>(null);
  const [mail, setMail] = useState<any>({ to: 'carmreport@health.govt.nz', reportTo: 'Regulator', followUp: false, note: '' });
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => {
    api<any>(`/api/trialsafety/${ev.id}`).then((x) => setF({ suspectDrug: x.suspectDrug ?? '', dose: x.dose ?? '', route: x.route ?? '', indication: x.indication ?? '', therapyFrom: x.therapyFrom ?? '', therapyTo: x.therapyTo ?? '',
      dechallenge: x.dechallenge ?? 'Unknown', rechallenge: x.rechallenge ?? 'Unknown', concomitant: x.concomitant ?? '', history: x.history ?? '' })).catch((e) => setError(errText(e)));
  }, [ev.id]);
  const set = (k: string, v: unknown) => setF((x: any) => ({ ...x, [k]: v }));
  const blank = (v: string) => (v ? v : null);
  const saveDetails = async () => {
    setError(null); setMsg(null);
    try {
      await api(`/api/trialsafety/${ev.id}/drug`, { body: { suspectDrug: blank(f.suspectDrug), dose: blank(f.dose), route: blank(f.route), indication: blank(f.indication), therapyFrom: blank(f.therapyFrom), therapyTo: blank(f.therapyTo),
        dechallenge: f.dechallenge, rechallenge: f.rechallenge, concomitant: blank(f.concomitant), history: blank(f.history) } });
      setMsg(tx('Medicine details saved.'));
    } catch (e) { setError(errText(e)); }
  };
  const send = async (draft: boolean) => {
    setError(null); setMsg(null);
    const body = { to: mail.to, reportTo: mail.reportTo, followUp: mail.followUp, draft, note: blank(mail.note) };
    try {
      if (draft) { const name = await downloadPost(`/api/trialsafety/${ev.id}/cioms/email`, body); setMsg(tx('Outlook draft saved ({0}) – open it, check it and send it from Outlook. It is recorded as sent.', name)); }
      else { await api(`/api/trialsafety/${ev.id}/cioms/email`, { body }); setMsg(tx('CIOMS form emailed to {0} and recorded as sent.', mail.to)); }
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('CIOMS form')} ${ev.number}`} onClose={onClose} wide>
      <p className="small muted">{tx('The CIOMS I form is the international suspect adverse reaction report that Medsafe (CARM), sponsors and most regulators accept. The participant is shown by study number, age and sex only. In New Zealand the sponsor normally reports SUSARs to Medsafe – check the study\'s safety plan.')}</p>
      {f && <section className="stack">
        <h2>{tx('Suspect medicine')}</h2>
        <div className="row">
          <label>{tx('Suspect medicine (generic name)')}<input value={f.suspectDrug} onChange={(e) => set('suspectDrug', e.target.value)} maxLength={200} placeholder={tx('Blank = the study\'s investigational product (blinded)')} /></label>
          <label>{tx('Daily dose')}<input value={f.dose} onChange={(e) => set('dose', e.target.value)} maxLength={100} /></label>
          <label>{tx('Route')}<input value={f.route} onChange={(e) => set('route', e.target.value)} maxLength={60} /></label>
        </div>
        <div className="row">
          <label>{tx('Indication')}<input value={f.indication} onChange={(e) => set('indication', e.target.value)} maxLength={200} /></label>
          <label>{tx('Therapy from')}<input type="date" value={f.therapyFrom} onChange={(e) => set('therapyFrom', e.target.value)} /></label>
          <label>{tx('Therapy to (blank = continuing)')}<input type="date" value={f.therapyTo} onChange={(e) => set('therapyTo', e.target.value)} /></label>
        </div>
        <div className="row">
          <label>{tx('Did it stop when the medicine stopped?')}<select value={f.dechallenge} onChange={(e) => set('dechallenge', e.target.value)}>{yesNo.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
          <label>{tx('Did it come back when restarted?')}<select value={f.rechallenge} onChange={(e) => set('rechallenge', e.target.value)}>{yesNo.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        </div>
        <label>{tx('Other medicines and dates')}<textarea value={f.concomitant} onChange={(e) => set('concomitant', e.target.value)} maxLength={1000} /></label>
        <label>{tx('Other relevant history')}<textarea value={f.history} onChange={(e) => set('history', e.target.value)} maxLength={1000} /></label>
        {canWrite && <div className="row"><button className="btn" onClick={saveDetails}>{tx('Save medicine details')}</button></div>}
      </section>}
      <section className="stack">
        <h2>{tx('Send the form')}</h2>
        <label className="check"><input type="checkbox" checked={mail.followUp} onChange={(e) => setMail({ ...mail, followUp: e.target.checked })} />{tx('Follow-up report')}</label>
        <ExportButton label={tx('Download CIOMS form (PDF)')} path={`/api/trialsafety/${ev.id}/cioms`} body={{ followUp: mail.followUp }} formats={['pdf']} />
        <div className="row">
          <label>{tx('Email to')}<input type="email" value={mail.to} onChange={(e) => setMail({ ...mail, to: e.target.value })} maxLength={200} /></label>
          <label>{tx('Counts as the report to')}<select value={mail.reportTo} onChange={(e) => setMail({ ...mail, reportTo: e.target.value })}>{['Regulator', 'Sponsor', 'Ethics'].map((s) => <option key={s} value={s}>{tx(s)}</option>)}</select></label>
        </div>
        <label>{tx('Note in the email (optional)')}<input value={mail.note} onChange={(e) => setMail({ ...mail, note: e.target.value })} maxLength={500} /></label>
        <p className="small muted">{tx('Medsafe also takes the form through the NZ adverse reaction web form (attach the PDF), Ethics RM with the protocol number, or EFT – download the PDF and record the report as sent.')}</p>
        <div className="row"><button className="btn btn-primary" onClick={() => send(false)}>{tx('Email the CIOMS form')}</button><button className="btn btn-light" onClick={() => send(true)}>{tx('Make an Outlook draft')}</button></div>
      </section>
      <Note error={error} msg={msg} />
      <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function AeOutcomeEditor({ ev, onClose, onSaved }: { ev: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ outcome: ev.outcome, resolvedOn: todayIso(), actionTaken: '' });
  const [error, setError] = useState<string | null>(null);
  const save = () => api(`/api/trialsafety/${ev.id}/outcome`, { method: 'POST', body: { outcome: f.outcome, resolvedOn: f.outcome === 'Ongoing' || f.outcome === 'Unknown' ? null : f.resolvedOn, actionTaken: f.actionTaken || null } })
    .then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Outcome')} ${ev.number}`} onClose={onClose}>
      <div className="row">
        <label>{tx('Outcome')}<select value={f.outcome} onChange={(e) => setF({ ...f, outcome: e.target.value })}>{outcomes.map((s) => <option key={s} value={s}>{tx(label(s))}</option>)}</select></label>
        <label>{tx('Resolved on')}<input type="date" value={f.resolvedOn} onChange={(e) => setF({ ...f, resolvedOn: e.target.value })} /></label>
      </div>
      <label>{tx('Action taken')}<input value={f.actionTaken} onChange={(e) => setF({ ...f, actionTaken: e.target.value })} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save outcome" onClose={onClose} />
    </Modal>
  );
}

function AeReportEditor({ ev, onClose, onSaved }: { ev: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ to: ev.sponsorSent ? 'Regulator' : 'Sponsor', followUp: false, sentAt: '', reference: '', method: '' });
  const [error, setError] = useState<string | null>(null);
  const save = () => api(`/api/trialsafety/${ev.id}/reports`, { method: 'POST', body: { to: f.to, followUp: f.followUp, sentAt: iso(f.sentAt), reference: f.reference || null, method: f.method || null } })
    .then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Record report sent')} ${ev.number}`} onClose={onClose}>
      <div className="row">
        <label>{tx('Sent to')}<select value={f.to} onChange={(e) => setF({ ...f, to: e.target.value })}>{['Sponsor', 'Regulator', 'Ethics'].map((s) => <option key={s} value={s}>{tx(s)}</option>)}</select></label>
        <label>{tx('Sent (blank = now)')}<input type="datetime-local" value={f.sentAt} onChange={(e) => setF({ ...f, sentAt: e.target.value })} /></label>
      </div>
      <div className="row">
        <label>{tx('Their reference')}<input value={f.reference} onChange={(e) => setF({ ...f, reference: e.target.value })} /></label>
        <label>{tx('How it was sent')}<select value={f.method} onChange={(e) => setF({ ...f, method: e.target.value })}><option value="">—</option>{['CARM web form', 'Ethics RM', 'EFT', 'Sponsor portal', 'Email', 'Other'].map((m) => <option key={m} value={m}>{tx(m)}</option>)}</select></label>
        <label className="check"><input type="checkbox" checked={f.followUp} onChange={(e) => setF({ ...f, followUp: e.target.checked })} />{tx('Follow-up report')}</label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Save report" onClose={onClose} />
    </Modal>
  );
}

// ================================================================== trial medicines
export function TrialMeds() {
  const { can } = useSession();
  const manage = can(Perm.TmedManage);
  const work = manage || can(Perm.TmedDispense);
  const { studies, study, setStudy } = useStudies('/api/trialmeds');
  const parts = useParticipants('/api/trialmeds', work ? study : '');
  const [kits, setKits] = useState<any[]>([]);
  const [acc, setAcc] = useState<any>(null);
  const [unblindings, setUnblindings] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [modal, setModal] = useState<{ kind: string; kit?: any } | null>(null);
  const load = useCallback(() => {
    if (!study) return;
    api<any[]>(`/api/trialmeds/kits?studyId=${study}`).then(setKits).catch((e) => setError(errText(e)));
    api<any>(`/api/trialmeds/accountability?studyId=${study}`).then(setAcc).catch(() => undefined);
    api<any[]>(`/api/trialmeds/unblindings?studyId=${study}`).then(setUnblindings).catch(() => undefined);
  }, [study]);
  useEffect(load, [load]);
  const done = (m: string | null) => { setModal(null); setMsg(m); load(); };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Trial medicines')}</h1><p className="muted">{tx('Trial kits are kept apart from hospital stock. Labels are blinded; the real treatment shows only through an emergency unblinding, which is recorded.')}</p></div>
      <Note error={error} msg={msg} />
      <section className="card stack">
        <div className="row"><StudySelect studies={studies} study={study} setStudy={setStudy} /><span className="grow" />
          {manage && <button className="btn btn-primary" onClick={() => setModal({ kind: 'receive' })}>{tx('Receive kits')}</button>}
          {manage && <button className="btn btn-light" onClick={() => setModal({ kind: 'excursion' })}>{tx('Temperature excursion')}</button>}
          {manage && <button className="btn btn-light" onClick={() => setModal({ kind: 'release' })}>{tx('Sponsor decision on quarantined kits')}</button>}
        </div>
        {acc && <p>{tx('Received')} {acc.received} · {tx('In stock')} {acc.inStock} · {tx('Quarantined')} {acc.quarantined} · {tx('Dispensed')} {acc.dispensed} · {tx('Returned')} {acc.returned} · {tx('Destroyed')} {acc.destroyed} · {tx('Expired')} {acc.expired} · {tx('Units dispensed')} {acc.unitsDispensed}, {tx('returned')} {acc.unitsReturned}</p>}
        <Table label="Trial kits" heads={['Kit', 'Label', 'Lot / expiry', 'Where', 'Status', 'Participant', 'Actions']} empty={kits.length === 0}>
          {kits.map((k) => <tr key={k.id}><td>{k.kitNumber}</td><td>{k.blindedLabel}</td><td>{k.lot ?? ''} {k.expiry ? formatDate(k.expiry) : ''}</td><td>{k.location}</td><td>{tx(label(k.status))}</td>
            <td>{k.studyNumber ?? ''}{k.unitsReturned != null && <div className="muted">{tx('Returned')} {k.unitsReturned}</div>}</td>
            <td><div className="row">
              {work && k.status === 'InStock' && <button className="btn btn-light btn-small" onClick={() => setModal({ kind: 'dispense', kit: k })}>{tx('Dispense')}</button>}
              {work && k.status === 'Dispensed' && <button className="btn btn-light btn-small" onClick={() => setModal({ kind: 'return', kit: k })}>{tx('Return')}</button>}
              {manage && k.status !== 'Destroyed' && k.status !== 'Dispensed' && <button className="btn btn-light btn-small" onClick={() => setModal({ kind: 'destroy', kit: k })}>{tx('Destroy')}</button>}
              {can(Perm.TmedUnblind) && <button className="btn btn-warn btn-small" onClick={() => setModal({ kind: 'unblind', kit: k })}>{tx('Emergency unblind')}</button>}
            </div></td></tr>)}
        </Table>
      </section>
      <section className="card stack"><h2>{tx('Unblinding log')}</h2>
        <Table label="Unblinding log" heads={['When', 'Kit', 'Who', 'Reason']} empty={unblindings.length === 0}>
          {unblindings.map((u) => <tr key={u.id}><td>{nzDateTime(u.at)}</td><td>{kits.find((k) => k.id === u.kitId)?.kitNumber ?? ''}</td><td>{u.by}</td><td>{u.reason}</td></tr>)}
        </Table>
      </section>
      {modal?.kind === 'receive' && <KitReceive study={study} onClose={() => setModal(null)} onDone={done} />}
      {modal?.kind === 'excursion' && <KitExcursion study={study} onClose={() => setModal(null)} onDone={done} />}
      {modal?.kind === 'release' && <KitRelease study={study} onClose={() => setModal(null)} onDone={done} />}
      {modal?.kind === 'dispense' && <KitDispense kit={modal.kit} parts={parts.filter((p) => p.status === 'Enrolled')} onClose={() => setModal(null)} onDone={done} />}
      {modal?.kind === 'return' && <KitSimple kit={modal.kit} title="Return kit" path="return" field="unitsReturned" onClose={() => setModal(null)} onDone={done} />}
      {modal?.kind === 'destroy' && <KitSimple kit={modal.kit} title="Destroy kit" path="destroy" field="reason" onClose={() => setModal(null)} onDone={done} />}
      {modal?.kind === 'unblind' && <KitUnblind kit={modal.kit} onClose={() => { setModal(null); load(); }} />}
    </div>
  );
}

function KitReceive({ study, onClose, onDone }: { study: string; onClose: () => void; onDone: (m: string) => void }) {
  const [f, setF] = useState<any>({ kitNumbers: '', treatment: '', lot: '', expiry: daysFrom(180), units: 1, location: 'Pharmacy trial cupboard' });
  const [error, setError] = useState<string | null>(null);
  const save = () => api<any>('/api/trialmeds/receive', { method: 'POST', body: { studyId: study, kitNumbers: f.kitNumbers.split(/[\s,]+/).filter((x: string) => x), treatment: f.treatment, lot: f.lot || null, expiry: f.expiry || null, units: Number(f.units) || 1, location: f.location } })
    .then((r) => onDone(`${r.added} ${tx('kit(s) received.')}`)).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Receive kits')} onClose={onClose} wide>
      <label>{tx('Kit numbers (one per line or separated by commas)')}<textarea value={f.kitNumbers} onChange={(e) => setF({ ...f, kitNumbers: e.target.value })} /></label>
      <label>{tx('Treatment (hidden – shown only when unblinding)')}<input value={f.treatment} onChange={(e) => setF({ ...f, treatment: e.target.value })} /></label>
      <div className="row">
        <label>{tx('Lot')}<input value={f.lot} onChange={(e) => setF({ ...f, lot: e.target.value })} /></label>
        <label>{tx('Expiry')}<input type="date" value={f.expiry} onChange={(e) => setF({ ...f, expiry: e.target.value })} /></label>
        <label>{tx('Units per kit')}<input type="number" min={1} value={f.units} onChange={(e) => setF({ ...f, units: e.target.value })} /></label>
        <label>{tx('Kept in')}<input value={f.location} onChange={(e) => setF({ ...f, location: e.target.value })} /></label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Receive" onClose={onClose} />
    </Modal>
  );
}

function KitExcursion({ study, onClose, onDone }: { study: string; onClose: () => void; onDone: (m: string) => void }) {
  const [f, setF] = useState<any>({ location: 'Pharmacy trial cupboard', from: '', to: '', maxTemp: 30 });
  const [error, setError] = useState<string | null>(null);
  const save = () => api<any>('/api/trialmeds/excursions', { method: 'POST', body: { studyId: study, location: f.location, from: iso(f.from), to: iso(f.to), maxTemp: Number(f.maxTemp) } })
    .then((r) => onDone(`${r.quarantined} ${tx('kit(s) quarantined until the sponsor decides.')}`)).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Temperature excursion')} onClose={onClose}>
      <label>{tx('Where')}<input value={f.location} onChange={(e) => setF({ ...f, location: e.target.value })} /></label>
      <div className="row">
        <label>{tx('From')}<input type="datetime-local" value={f.from} onChange={(e) => setF({ ...f, from: e.target.value })} /></label>
        <label>{tx('To')}<input type="datetime-local" value={f.to} onChange={(e) => setF({ ...f, to: e.target.value })} /></label>
        <label>{tx('Highest temperature (°C)')}<input type="number" value={f.maxTemp} onChange={(e) => setF({ ...f, maxTemp: e.target.value })} /></label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Quarantine kits" onClose={onClose} />
    </Modal>
  );
}

function KitRelease({ study, onClose, onDone }: { study: string; onClose: () => void; onDone: (m: string) => void }) {
  const [f, setF] = useState<any>({ location: 'Pharmacy trial cupboard', usable: true, decision: '' });
  const [error, setError] = useState<string | null>(null);
  const save = () => api<any>('/api/trialmeds/release', { method: 'POST', body: { studyId: study, ...f } })
    .then((r) => onDone(`${r.kits} ${tx('kit(s) updated.')}`)).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Sponsor decision on quarantined kits')} onClose={onClose}>
      <label>{tx('Where')}<input value={f.location} onChange={(e) => setF({ ...f, location: e.target.value })} /></label>
      <label className="check"><input type="checkbox" checked={f.usable} onChange={(e) => setF({ ...f, usable: e.target.checked })} />{tx('Sponsor says the kits can still be used')}</label>
      <label>{tx('Sponsor decision and reference')}<input value={f.decision} onChange={(e) => setF({ ...f, decision: e.target.value })} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save decision" onClose={onClose} />
    </Modal>
  );
}

function KitDispense({ kit, parts, onClose, onDone }: { kit: any; parts: Part[]; onClose: () => void; onDone: (m: string) => void }) {
  const [pid, setPid] = useState(parts[0]?.id ?? '');
  const [error, setError] = useState<string | null>(null);
  const save = () => api(`/api/trialmeds/kits/${kit.id}/dispense`, { method: 'POST', body: { participantId: pid } }).then(() => onDone(`${kit.kitNumber} ${tx('dispensed.')}`)).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Dispense')} ${kit.kitNumber}`} onClose={onClose}>
      <label>{tx('Participant')}<select value={pid} onChange={(e) => setPid(e.target.value)}>{parts.map((p) => <option key={p.id} value={p.id}>{p.studyNumber}</option>)}</select></label>
      <Note error={error} />
      <Buttons ok={save} label="Dispense" onClose={onClose} />
    </Modal>
  );
}

function KitSimple({ kit, title, path, field, onClose, onDone }: { kit: any; title: string; path: string; field: string; onClose: () => void; onDone: (m: string) => void }) {
  const [v, setV] = useState(field === 'unitsReturned' ? '0' : '');
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const body = field === 'unitsReturned' ? { unitsReturned: Number(v) || 0, note: note || null } : { reason: v };
  const save = () => api(`/api/trialmeds/kits/${kit.id}/${path}`, { method: 'POST', body }).then(() => onDone(`${kit.kitNumber}: ${tx('saved.')}`)).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx(title)} ${kit.kitNumber}`} onClose={onClose}>
      {field === 'unitsReturned'
        ? <div className="row"><label>{tx('Units returned (not used)')}<input type="number" min={0} value={v} onChange={(e) => setV(e.target.value)} /></label><label>{tx('Note')}<input value={note} onChange={(e) => setNote(e.target.value)} /></label></div>
        : <label>{tx('Reason')}<input value={v} onChange={(e) => setV(e.target.value)} /></label>}
      <Note error={error} />
      <Buttons ok={save} label="Save" onClose={onClose} />
    </Modal>
  );
}

function KitUnblind({ kit, onClose }: { kit: any; onClose: () => void }) {
  const [reason, setReason] = useState('');
  const [treatment, setTreatment] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const go = () => api<any>(`/api/trialmeds/kits/${kit.id}/unblind`, { method: 'POST', body: { reason } }).then((r) => setTreatment(r.treatment)).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Emergency unblind')} ${kit.kitNumber}`} onClose={onClose}>
      {treatment ? <div className="warn-box" role="status"><strong>{tx('Treatment')}: {treatment}</strong><p>{tx('Recorded. Tell the sponsor and the principal investigator.')}</p></div> : <>
        <p className="muted">{tx('Only unblind when knowing the treatment changes the care needed now. The unblinding is recorded with your name and reason.')}</p>
        <label>{tx('Clinical reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} /></label>
        <Note error={error} />
        <Buttons ok={go} label="Unblind" onClose={onClose} />
      </>}
      {treatment && <button className="btn btn-light" onClick={onClose}>{tx('Close')}</button>}
    </Modal>
  );
}

// ================================================================== biobank
const sampleKinds = ['Blood', 'Serum', 'Plasma', 'Tissue', 'Stool', 'Urine', 'Dna', 'Other'];
const sampleMoves = ['Stored', 'Out', 'Used', 'Shipped', 'Destroyed'];

export function Biobank() {
  const { can } = useSession();
  const manage = can(Perm.BioManage);
  const collect = manage || can(Perm.BioCollect);
  const { studies, study, setStudy } = useStudies('/api/biobank');
  const [freezer, setFreezer] = useState('');
  const [list, setList] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [add, setAdd] = useState(false);
  const [move, setMove] = useState<any>(null);
  const [history, setHistory] = useState<any[] | null>(null);
  const load = useCallback(() => {
    api<any[]>(`/api/biobank?${study ? `studyId=${study}&` : ''}${freezer ? `freezer=${encodeURIComponent(freezer)}` : ''}`).then(setList).catch((e) => setError(errText(e)));
  }, [study, freezer]);
  useEffect(load, [load]);
  const check = () => api<any>('/api/biobank/consent-check', { method: 'POST' }).then((r) => { setMsg(`${r.flagged} ${tx('sample(s) flagged to destroy.')}`); load(); }).catch((e) => setError(errText(e)));
  const toDestroy = list.filter((s) => s.status === 'ToDestroy');
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Samples and biobank')}</h1><p className="muted">{tx('Research samples by freezer, rack, box and position. Every move is logged. A sample kept for future research needs the participant\'s consent for that; when consent is withdrawn the sample is flagged to destroy.')}</p></div>
      <Note error={error} msg={msg} />
      {toDestroy.length > 0 && <div className="warn-box" role="status"><strong>{tx('Samples to destroy (consent withdrawn)')}</strong><ul>{toDestroy.map((s) => <li key={s.id}>{s.barcode} {s.freezer} {s.rack}/{s.box}/{s.position}</li>)}</ul></div>}
      <section className="card stack">
        <div className="row">
          <StudySelect studies={studies} study={study} setStudy={setStudy} any />
          <label>{tx('Freezer')}<input value={freezer} onChange={(e) => setFreezer(e.target.value)} /></label>
          <span className="grow" />
          {collect && <button className="btn btn-primary" onClick={() => setAdd(true)}>{tx('Store sample')}</button>}
          {manage && <button className="btn btn-light" onClick={check}>{tx('Run consent check')}</button>}
        </div>
        <Table label="Samples" heads={['Barcode', 'Participant', 'Kind', 'Collected', 'Where', 'Future use', 'Status', 'Actions']} empty={list.length === 0}>
          {list.map((s) => <tr key={s.id}><td>{s.barcode}</td><td>{s.study} {s.studyNumber}</td><td>{tx(s.kind)} {s.volume ?? ''} {s.unit ?? ''}</td><td>{nzDateTime(s.collectedAt)}</td>
            <td>{s.freezer} {s.rack}/{s.box}/{s.position}</td><td>{s.futureUse ? tx('Yes') : tx('No')}</td><td>{tx(label(s.status))}{s.flag && <div className="muted">{s.flag}</div>}</td>
            <td><div className="row">
              <button className="btn btn-light btn-small" onClick={() => api<any[]>(`/api/biobank/${s.id}/history`).then(setHistory).catch((e) => setError(errText(e)))}>{tx('History')}</button>
              {manage && <button className="btn btn-light btn-small" onClick={() => setMove(s)}>{tx('Move')}</button>}
            </div></td></tr>)}
        </Table>
      </section>
      {add && <SampleEditor studies={studies} onClose={() => setAdd(false)} onSaved={() => { setAdd(false); load(); }} />}
      {move && <SampleMover sample={move} onClose={() => setMove(null)} onSaved={() => { setMove(null); load(); }} />}
      {history && <Modal title={tx('Sample history')} onClose={() => setHistory(null)}>
        <Table label="Sample history" heads={['When', 'Status', 'Where', 'Who', 'Note']} empty={history.length === 0}>
          {history.map((h) => <tr key={h.id}><td>{nzDateTime(h.at)}</td><td>{tx(label(h.to))}</td><td>{h.where ?? ''}</td><td>{h.by}</td><td>{h.note ?? ''}</td></tr>)}
        </Table></Modal>}
    </div>
  );
}

function SampleEditor({ studies, onClose, onSaved }: { studies: Pick[]; onClose: () => void; onSaved: () => void }) {
  const [study, setStudy] = useState(studies[0]?.id ?? '');
  const parts = useParticipants('/api/biobank', study).filter((p) => p.status === 'Enrolled');
  const [f, setF] = useState<any>({ participantId: '', kind: 'Serum', volume: '2', unit: 'mL', collectedAt: '', futureUse: false, freezer: 'Freezer A (-80)', rack: '', box: '', position: '', barcode: '' });
  const set = (k: string, v: unknown) => setF((x: any) => ({ ...x, [k]: v }));
  const [error, setError] = useState<string | null>(null);
  const pid = f.participantId || parts[0]?.id;
  const chosen = parts.find((p) => p.id === pid);
  const save = () => api('/api/biobank', { method: 'POST', body: { ...f, participantId: pid, volume: f.volume === '' ? null : Number(f.volume), collectedAt: iso(f.collectedAt), rack: f.rack || null, box: f.box || null, barcode: f.barcode || null, unit: f.unit || null } })
    .then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Store sample')} onClose={onClose} wide>
      <div className="row"><StudySelect studies={studies} study={study} setStudy={setStudy} />
        <label>{tx('Participant')}<select value={pid ?? ''} onChange={(e) => set('participantId', e.target.value)}>{parts.map((p) => <option key={p.id} value={p.id}>{p.studyNumber}</option>)}</select></label></div>
      <div className="row">
        <label>{tx('Kind')}<select value={f.kind} onChange={(e) => set('kind', e.target.value)}>{sampleKinds.map((k) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
        <label>{tx('Volume')}<input value={f.volume} onChange={(e) => set('volume', e.target.value)} /></label>
        <label>{tx('Unit')}<input value={f.unit} onChange={(e) => set('unit', e.target.value)} /></label>
        <label>{tx('Collected (blank = now)')}<input type="datetime-local" value={f.collectedAt} onChange={(e) => set('collectedAt', e.target.value)} /></label>
      </div>
      <div className="row">
        <label>{tx('Freezer')}<input value={f.freezer} onChange={(e) => set('freezer', e.target.value)} /></label>
        <label>{tx('Rack')}<input value={f.rack} onChange={(e) => set('rack', e.target.value)} /></label>
        <label>{tx('Box')}<input value={f.box} onChange={(e) => set('box', e.target.value)} /></label>
        <label>{tx('Position')}<input value={f.position} onChange={(e) => set('position', e.target.value)} /></label>
        <label>{tx('Barcode (blank = make one)')}<input value={f.barcode} onChange={(e) => set('barcode', e.target.value)} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={f.futureUse} disabled={!chosen?.samplesForFutureUse} onChange={(e) => set('futureUse', e.target.checked)} />{tx('Keep for future research')}{chosen && !chosen.samplesForFutureUse && <span className="muted"> – {tx('not agreed by this participant')}</span>}</label>
      <Note error={error} />
      <Buttons ok={save} label="Store" onClose={onClose} />
    </Modal>
  );
}

function SampleMover({ sample, onClose, onSaved }: { sample: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ to: 'Stored', where: '', note: '', freezer: sample.freezer ?? '', rack: sample.rack ?? '', box: sample.box ?? '', position: sample.position ?? '' });
  const set = (k: string, v: unknown) => setF((x: any) => ({ ...x, [k]: v }));
  const [error, setError] = useState<string | null>(null);
  const save = () => api(`/api/biobank/${sample.id}/move`, { method: 'POST', body: { ...f, where: f.where || null, note: f.note || null, rack: f.rack || null, box: f.box || null } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Move')} ${sample.barcode}`} onClose={onClose} wide>
      <div className="row">
        <label>{tx('What happens')}<select value={f.to} onChange={(e) => set('to', e.target.value)}>{sampleMoves.map((k) => <option key={k} value={k}>{tx(k === 'Stored' ? 'Stored (new place)' : k)}</option>)}</select></label>
        <label>{tx('Where to (lab, courier)')}<input value={f.where} onChange={(e) => set('where', e.target.value)} /></label>
        <label>{tx('Note')}<input value={f.note} onChange={(e) => set('note', e.target.value)} /></label>
      </div>
      {f.to === 'Stored' && <div className="row">
        <label>{tx('Freezer')}<input value={f.freezer} onChange={(e) => set('freezer', e.target.value)} /></label>
        <label>{tx('Rack')}<input value={f.rack} onChange={(e) => set('rack', e.target.value)} /></label>
        <label>{tx('Box')}<input value={f.box} onChange={(e) => set('box', e.target.value)} /></label>
        <label>{tx('Position')}<input value={f.position} onChange={(e) => set('position', e.target.value)} /></label>
      </div>}
      <Note error={error} />
      <Buttons ok={save} label="Save move" onClose={onClose} />
    </Modal>
  );
}

// ================================================================== research finance
const budgetKinds: [string, string][] = [['PerParticipant', 'Per participant'], ['PerVisit', 'Per visit'], ['Fixed', 'Fixed'], ['Overhead', 'Overhead']];

export function ResearchFinance() {
  const { can } = useSession();
  const manage = can(Perm.RfinManage);
  const { studies, study, setStudy } = useStudies('/api/researchfinance');
  const [sum, setSum] = useState<any>(null);
  const [invoices, setInvoices] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [line, setLine] = useState<any>(null);
  const [inv, setInv] = useState(false);
  const [lines, setLines] = useState<any>(null);
  const load = useCallback(() => {
    if (!study) return;
    api<any>(`/api/researchfinance/summary?studyId=${study}`).then(setSum).catch((e) => setError(errText(e)));
    api<any[]>(`/api/researchfinance/invoices?studyId=${study}`).then(setInvoices).catch(() => undefined);
  }, [study]);
  useEffect(load, [load]);
  const status = (id: string, s: string) => api(`/api/researchfinance/invoices/${id}/status`, { method: 'POST', body: { status: s, paidOn: s === 'Paid' ? todayIso() : null } }).then(load).catch((e) => setError(errText(e)));
  const del = (id: string) => api(`/api/researchfinance/lines/${id}`, { method: 'DELETE' }).then(load).catch((e) => setError(errText(e)));
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Research finance')}</h1><p className="muted">{tx('Each study\'s budget against the work done, and sponsor invoices made from the sponsor-paid study visit items – each item billed once.')}</p></div>
      <Note error={error} />
      <section className="card stack">
        <div className="row"><StudySelect studies={studies} study={study} setStudy={setStudy} /><span className="grow" />
          {manage && <button className="btn btn-primary" onClick={() => setLine({ id: null, item: '', kind: 'PerParticipant', amount: '', quantity: 1, funder: '' })}>{tx('Add budget line')}</button>}
          {manage && <button className="btn btn-light" onClick={() => setInv(true)}>{tx('Make sponsor invoice')}</button>}
        </div>
        {sum && <div className="stat-row">
          <div className="stat"><span>{tx('Budget')}</span><strong>{money(sum.budget)}</strong></div>
          <div className="stat"><span>{tx('Sponsor-paid work done')}</span><strong>{money(sum.sponsorWorkDone)}</strong></div>
          <div className="stat"><span>{tx('Hospital-paid work done')}</span><strong>{money(sum.hospitalWorkDone)}</strong></div>
          <div className="stat"><span>{tx('Invoiced')}</span><strong>{money(sum.invoiced)}</strong></div>
          <div className="stat"><span>{tx('Paid')}</span><strong>{money(sum.paid)}</strong></div>
          <div className="stat"><span>{tx('Not yet invoiced')}</span><strong>{money(sum.notYetInvoiced)}</strong></div>
        </div>}
        {sum && <Table label="Budget lines" heads={['Item', 'Kind', 'Amount', 'Quantity', 'Total', 'Paid by', 'Actions']} empty={sum.lines.length === 0}>
          {sum.lines.map((l: any) => <tr key={l.id}><td>{l.item}</td><td>{tx(label(l.kind))}</td><td>{money(l.amount)}</td><td>{l.quantity}</td><td>{money(l.amount * l.quantity)}</td><td>{l.funder ?? tx('Sponsor')}</td>
            <td>{manage && <div className="row"><button className="btn btn-light btn-small" onClick={() => setLine({ ...l, funder: l.funder ?? '' })}>{tx('Edit')}</button><button className="btn btn-light btn-small" onClick={() => del(l.id)}>{tx('Delete')}</button></div>}</td></tr>)}
        </Table>}
        {sum && sum.funders.length > 0 && <p>{tx('By funder')}: {sum.funders.map((f: any) => `${f.funder} ${money(f.budget)}`).join(' · ')}</p>}
      </section>
      <section className="card stack"><h2>{tx('Sponsor invoices')}</h2>
        <Table label="Sponsor invoices" heads={['Number', 'Period', 'Total', 'Status', 'Actions']} empty={invoices.length === 0}>
          {invoices.map((i) => <tr key={i.id}><td>{i.number}</td><td>{formatDate(i.from)} – {formatDate(i.to)}</td><td>{money(i.total)}</td><td>{tx(i.status)}{i.paidOn && ` ${formatDate(i.paidOn)}`}</td>
            <td><div className="row">
              <button className="btn btn-light btn-small" onClick={() => api<any>(`/api/researchfinance/invoices/${i.id}`).then(setLines).catch((e) => setError(errText(e)))}>{tx('Lines')}</button>
              {manage && i.status === 'Draft' && <button className="btn btn-light btn-small" onClick={() => status(i.id, 'Sent')}>{tx('Mark sent')}</button>}
              {manage && i.status === 'Sent' && <button className="btn btn-light btn-small" onClick={() => status(i.id, 'Paid')}>{tx('Mark paid')}</button>}
              {manage && (i.status === 'Draft' || i.status === 'Sent') && <button className="btn btn-light btn-small" onClick={() => status(i.id, 'Cancelled')}>{tx('Cancel invoice')}</button>}
            </div></td></tr>)}
        </Table>
      </section>
      {line && <BudgetEditor line={line} study={study} onClose={() => setLine(null)} onSaved={() => { setLine(null); load(); }} />}
      {inv && <InvoiceMaker study={study} onClose={() => setInv(false)} onSaved={() => { setInv(false); load(); }} />}
      {lines && <Modal title={`${tx('Invoice')} ${lines.number}`} onClose={() => setLines(null)} wide>
        <Table label="Invoice lines" heads={['Participant', 'Visit', 'Item', 'Done', 'Amount']} empty={lines.lines.length === 0}>
          {lines.lines.map((l: any) => <tr key={l.id}><td>{l.studyNumber}</td><td>{l.visit}</td><td>{l.item}</td><td>{formatDate(l.doneOn)}</td><td>{money(l.amount)}</td></tr>)}
        </Table></Modal>}
    </div>
  );
}

function BudgetEditor({ line, study, onClose, onSaved }: { line: any; study: string; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>(line);
  const set = (k: string, v: unknown) => setF((x: any) => ({ ...x, [k]: v }));
  const [error, setError] = useState<string | null>(null);
  const save = () => api('/api/researchfinance/lines', { method: 'POST', body: { id: f.id, studyId: study, item: f.item, kind: f.kind, amount: Number(f.amount) || 0, quantity: Number(f.quantity) || 1, funder: f.funder || null } })
    .then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx(f.id ? 'Budget line' : 'Add budget line')} onClose={onClose}>
      <label>{tx('Item')}<input value={f.item} onChange={(e) => set('item', e.target.value)} /></label>
      <div className="row">
        <label>{tx('Kind')}<select value={f.kind} onChange={(e) => set('kind', e.target.value)}>{budgetKinds.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        <label>{tx('Amount')}<input value={f.amount} onChange={(e) => set('amount', e.target.value)} /></label>
        <label>{tx('Quantity')}<input type="number" min={1} value={f.quantity} onChange={(e) => set('quantity', e.target.value)} /></label>
      </div>
      <label>{tx('Grant or funder (blank = sponsor)')}<input value={f.funder} onChange={(e) => set('funder', e.target.value)} /></label>
      <Note error={error} />
      <Buttons ok={save} label="Save line" onClose={onClose} />
    </Modal>
  );
}

function InvoiceMaker({ study, onClose, onSaved }: { study: string; onClose: () => void; onSaved: () => void }) {
  const [from, setFrom] = useState(daysFrom(-90));
  const [to, setTo] = useState(todayIso());
  const [error, setError] = useState<string | null>(null);
  const save = () => api('/api/researchfinance/invoices', { method: 'POST', body: { studyId: study, from, to } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Make sponsor invoice')} onClose={onClose}>
      <p className="muted">{tx('Adds every sponsor-paid study visit item done in the period that is not on another invoice.')}</p>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Make invoice" onClose={onClose} />
    </Modal>
  );
}

// ================================================================== research data
const treGroups: [string, string][] = [['ageBand', 'Age band'], ['sex', 'Sex'], ['region', 'Region'], ['procedure', 'Procedure'], ['year', 'Year'], ['arm', 'Study arm'], ['status', 'Participant status']];

export function ResearchData() {
  const { can } = useSession();
  const manage = can(Perm.RdatManage);
  const tabs: [string, string][] = [];
  if (can(Perm.RdatExport)) tabs.push(['exports', 'Sponsor exports']);
  if (can(Perm.RdatAnalyse) || manage) tabs.push(['tre', 'Research projects']);
  if (manage) tabs.push(['monitors', 'Monitor access'], ['omop', 'OMOP export']);
  const [tab, setTab] = useState(tabs[0]?.[0] ?? 'tre');
  const { studies, study, setStudy } = useStudies('/api/researchdata');
  const [withVisits, setWithVisits] = useState(true);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Research data')}</h1><p className="muted">{tx('Exports for sponsors, time-limited access for outside monitors, and a trusted research environment where only counts leave and groups under 5 are hidden.')}</p></div>
      {tabs.length > 1 && <Tabs tabs={tabs} current={tab} onPick={setTab} />}
      {tab === 'exports' && <section className="card stack">
        <h2>{tx('Sponsor exports')}</h2>
        <p className="muted">{tx('Participants by study number only – no names or NHI. REDCap import CSV or CDISC ODM XML.')}</p>
        <div className="row"><StudySelect studies={studies} study={study} setStudy={setStudy} />
          <label className="check"><input type="checkbox" checked={withVisits} onChange={(e) => setWithVisits(e.target.checked)} />{tx('Include study visits')}</label></div>
        <div className="row">
          <ExportButton label={tx('Download REDCap CSV')} path="/api/researchdata/redcap" body={{ studyId: study, withVisits }} disabled={!study} />
          <ExportButton label={tx('Download CDISC ODM')} path="/api/researchdata/odm" body={{ studyId: study, withVisits }} disabled={!study} />
        </div>
      </section>}
      {tab === 'tre' && <TrePanel studies={studies} manage={manage} analyse={can(Perm.RdatAnalyse)} />}
      {tab === 'monitors' && <MonitorGrants studies={studies} />}
      {tab === 'omop' && <OmopPanel />}
    </div>
  );
}

function TrePanel({ studies, manage, analyse }: { studies: Pick[]; manage: boolean; analyse: boolean }) {
  const { me } = useSession();
  const [list, setList] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [ask, setAsk] = useState(false);
  const [decide, setDecide] = useState<any>(null);
  const [query, setQuery] = useState<any>(null);
  const load = useCallback(() => { api<any[]>('/api/researchdata/projects').then(setList).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const mine = (p: any) => p.researcher.toLowerCase() === (me?.userName ?? '').toLowerCase();
  return (
    <section className="card stack">
      <div className="row"><h2 className="grow">{tx('Research projects')}</h2>{analyse && <button className="btn btn-primary" onClick={() => setAsk(true)}>{tx('Ask for a research project')}</button>}</div>
      <Note error={error} />
      <Table label="Research projects" heads={['Project', 'Researcher', 'Status', 'Until', 'Analyses', 'Actions']} empty={list.length === 0}>
        {list.map((p) => <tr key={p.id}><td>{p.title}<div className="muted">{p.purpose}</div></td><td>{p.researcher}</td><td>{tx(p.status)}</td><td>{p.until ? formatDate(p.until) : ''}</td><td>{p.queries}</td>
          <td><div className="row">
            {manage && p.status === 'Requested' && !mine(p) && <button className="btn btn-light btn-small" onClick={() => setDecide(p)}>{tx('Decide')}</button>}
            {analyse && mine(p) && p.status === 'Approved' && <button className="btn btn-light btn-small" onClick={() => setQuery(p)}>{tx('Count')}</button>}
          </div></td></tr>)}
      </Table>
      {ask && <TreAsk studies={studies} onClose={() => setAsk(false)} onSaved={() => { setAsk(false); load(); }} />}
      {decide && <TreDecide project={decide} onClose={() => setDecide(null)} onSaved={() => { setDecide(null); load(); }} />}
      {query && <TreQueryPanel project={query} onClose={() => { setQuery(null); load(); }} />}
    </section>
  );
}

function TreAsk({ studies, onClose, onSaved }: { studies: Pick[]; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ title: '', purpose: '', ethicsReference: '', studyId: '' });
  const [error, setError] = useState<string | null>(null);
  const save = () => api('/api/researchdata/projects', { method: 'POST', body: { ...f, ethicsReference: f.ethicsReference || null, studyId: f.studyId || null } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Ask for a research project')} onClose={onClose}>
      <label>{tx('Title')}<input value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} /></label>
      <label>{tx('Purpose')}<textarea value={f.purpose} onChange={(e) => setF({ ...f, purpose: e.target.value })} /></label>
      <div className="row">
        <label>{tx('Ethics reference')}<input value={f.ethicsReference} onChange={(e) => setF({ ...f, ethicsReference: e.target.value })} /></label>
        <label>{tx('Study (optional)')}<select value={f.studyId} onChange={(e) => setF({ ...f, studyId: e.target.value })}><option value="">—</option>{studies.map((s) => <option key={s.id} value={s.id}>{s.number}</option>)}</select></label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Send request" onClose={onClose} />
    </Modal>
  );
}

function TreDecide({ project, onClose, onSaved }: { project: any; onClose: () => void; onSaved: () => void }) {
  const [until, setUntil] = useState(daysFrom(180));
  const [error, setError] = useState<string | null>(null);
  const go = (approve: boolean) => api(`/api/researchdata/projects/${project.id}/decide`, { method: 'POST', body: { approve, until: approve ? until : null } }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Decide')}: ${project.title}`} onClose={onClose}>
      <p>{project.purpose}</p>{project.ethicsReference && <p className="muted">{tx('Ethics reference')} {project.ethicsReference}</p>}
      <label>{tx('Access ends')}<input type="date" value={until} onChange={(e) => setUntil(e.target.value)} /></label>
      <Note error={error} />
      <div className="row"><button className="btn btn-primary" onClick={() => go(true)}>{tx('Approve project')}</button><button className="btn btn-light" onClick={() => go(false)}>{tx('Decline project')}</button></div>
    </Modal>
  );
}

function TreQueryPanel({ project, onClose }: { project: any; onClose: () => void }) {
  const [population, setPopulation] = useState(project.studyId ? 'study' : 'theatre');
  const [groups, setGroups] = useState<string[]>(['ageBand']);
  const [from, setFrom] = useState(daysFrom(-365));
  const [to, setTo] = useState(todayIso());
  const [result, setResult] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const toggle = (g: string) => setGroups((x) => (x.includes(g) ? x.filter((y) => y !== g) : [...x, g]));
  const run = () => api<any>(`/api/researchdata/projects/${project.id}/query`, { method: 'POST', body: { population, groupBy: groups, from, to } }).then(setResult).catch((e) => setError(errText(e)));
  return (
    <Modal title={`${tx('Count')}: ${project.title}`} onClose={onClose} wide>
      <div className="row">
        <label>{tx('Who')}<select value={population} onChange={(e) => setPopulation(e.target.value)}>{project.studyId && <option value="study">{tx('Study participants')}</option>}<option value="theatre">{tx('Theatre cases')}</option></select></label>
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      <fieldset><legend>{tx('Count by (one to three)')}</legend><div className="row">{treGroups.map(([k, t]) => <label key={k} className="check"><input type="checkbox" checked={groups.includes(k)} onChange={() => toggle(k)} />{tx(t)}</label>)}</div></fieldset>
      <Note error={error} />
      <button className="btn btn-primary" onClick={run}>{tx('Run count')}</button>
      {result && <>
        <p className="muted">{result.note}</p>
        <Table label="Counts" heads={[...result.headers]} empty={result.rows.length === 0}>
          {result.rows.map((r: string[], i: number) => <tr key={i}>{r.map((c, j) => <td key={j}>{c}</td>)}</tr>)}
        </Table>
        <p>{tx('Total shown')} {result.total} · {tx('Groups hidden (under 5)')} {result.suppressed}</p>
      </>}
    </Modal>
  );
}

function MonitorGrants({ studies }: { studies: Pick[] }) {
  const [list, setList] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [add, setAdd] = useState(false);
  const load = useCallback(() => { api<any[]>('/api/researchdata/monitors').then(setList).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const revoke = (id: string) => api(`/api/researchdata/monitors/${id}/revoke`, { method: 'POST' }).then(load).catch((e) => setError(errText(e)));
  return (
    <section className="card stack">
      <div className="row"><h2 className="grow">{tx('Monitor access')}</h2><button className="btn btn-primary" onClick={() => setAdd(true)}>{tx('Grant monitor access')}</button></div>
      <p className="muted">{tx('An outside monitor sees one study\'s participants by study number, initials and year of birth, until the date set. Every look is recorded.')}</p>
      <Note error={error} />
      <Table label="Monitor access" heads={['Monitor', 'Organisation', 'Study', 'Until', 'Status', 'Actions']} empty={list.length === 0}>
        {list.map((g) => <tr key={g.id}><td>{g.userName}</td><td>{g.organisation}</td><td>{studies.find((s) => s.id === g.studyId)?.number ?? ''}</td><td>{formatDate(g.until)}</td>
          <td>{g.revoked ? tx('Revoked') : g.until < todayIso() ? tx('Ended') : tx('Active')}</td>
          <td>{!g.revoked && <button className="btn btn-light btn-small" onClick={() => revoke(g.id)}>{tx('Revoke')}</button>}</td></tr>)}
      </Table>
      {add && <GrantEditor studies={studies} onClose={() => setAdd(false)} onSaved={() => { setAdd(false); load(); }} />}
    </section>
  );
}

function GrantEditor({ studies, onClose, onSaved }: { studies: Pick[]; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState<any>({ studyId: studies[0]?.id ?? '', userName: '', organisation: '', until: daysFrom(90) });
  const [error, setError] = useState<string | null>(null);
  const save = () => api('/api/researchdata/monitors', { method: 'POST', body: f }).then(onSaved).catch((e) => setError(errText(e)));
  return (
    <Modal title={tx('Grant monitor access')} onClose={onClose}>
      <label>{tx('Study')}<select value={f.studyId} onChange={(e) => setF({ ...f, studyId: e.target.value })}>{studies.map((s) => <option key={s.id} value={s.id}>{s.number} {s.title}</option>)}</select></label>
      <div className="row">
        <label>{tx('Monitor\'s user name')}<input value={f.userName} onChange={(e) => setF({ ...f, userName: e.target.value })} /></label>
        <label>{tx('Organisation')}<input value={f.organisation} onChange={(e) => setF({ ...f, organisation: e.target.value })} /></label>
        <label>{tx('Access ends')}<input type="date" value={f.until} onChange={(e) => setF({ ...f, until: e.target.value })} /></label>
      </div>
      <Note error={error} />
      <Buttons ok={save} label="Grant access" onClose={onClose} />
    </Modal>
  );
}

function OmopPanel() {
  const [from, setFrom] = useState(daysFrom(-365));
  const [to, setTo] = useState(todayIso());
  return (
    <section className="card stack">
      <h2>{tx('OMOP export')}</h2>
      <p className="muted">{tx('OMOP CDM 5.4 tables (person, observation period, visit and procedure occurrence) for theatre cases in the period. Person numbers are made up for this export; test patients are left out.')}</p>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
        <ExportButton label={tx('Download OMOP tables')} path="/api/researchdata/omop" body={{ from, to }} />
      </div>
    </section>
  );
}

// ================================================================== outside monitor
export function StudyMonitor() {
  const [views, setViews] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/researchdata/monitor').then(setViews).catch((e) => setError(errText(e))); }, []);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Study monitoring')}</h1><p className="muted">{tx('The studies you are granted, until the date shown. Participants show by study number, initials and year of birth. Every look is recorded.')}</p></div>
      <Note error={error} />
      {views.length === 0 && !error && <p className="muted">{tx('You have no current monitoring access.')}</p>}
      {views.map((v) => <section key={v.studyId} className="card stack">
        <h2>{v.study}</h2><p className="muted">{tx('Access until')} {formatDate(v.until)}</p>
        <Table label={`${v.study} participants`} heads={['Study number', 'Initials', 'Year of birth', 'Status', 'Consent version', 'Consented', 'Enrolled', 'Ended']} empty={v.participants.length === 0}>
          {v.participants.map((p: any) => <tr key={p.studyNumber}><td>{p.studyNumber}</td><td>{p.initials}</td><td>{p.yearOfBirth}</td><td>{tx(p.status)}</td><td>{p.consentVersion ?? ''}</td>
            <td>{p.consentedOn ? formatDate(p.consentedOn) : ''}</td><td>{p.enrolledOn ? formatDate(p.enrolledOn) : ''}</td><td>{p.endedOn ? formatDate(p.endedOn) : ''}</td></tr>)}
        </Table>
      </section>)}
    </div>
  );
}
