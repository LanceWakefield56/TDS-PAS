import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { api, ApiError, errText, formatDate, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import { tx } from '../i18n';

interface Meta {
  outcomes: { value: string; label: string }[]; staffFacts: { fact: string; label: string }[]; ruleFacts: { fact: string; label: string }[];
  canAssess: boolean; canReview: boolean; canRules: boolean; canApprove: boolean;
}
const errs = (e: unknown) => (e instanceof ApiError && e.body?.errors ? e.body.errors as string[] : [errText(e)]);
export const outcomeClass = (o: string | null | undefined) =>
  o === 'Suitable' ? 'green' : o === 'SuitableWithPrecautions' ? 'blue' : o === 'MoreInformation' ? 'amber' : o === 'AnaesthetistReview' ? 'amber' : o === 'NotSuitable' ? 'red' : '';
const TRIGGERS: Record<string, string> = { Initial: 'First triage', NewAnswers: 'New answers', NewResult: 'New results', BookingChanged: 'Booking changed', Stale: 'Re-check due', Manual: 'Re-run', Observations: 'Observations on the day' };

function useMeta() {
  const [meta, setMeta] = useState<Meta | null>(null);
  useEffect(() => { api<Meta>('/api/triage/meta').then(setMeta).catch(() => setMeta(null)); }, []);
  return meta;
}

const VIEWS: [string, string][] = [['open', 'To sign off'], ['review', 'Anaesthetist review'], ['moreinfo', 'More information'], ['worse', 'Got worse'], ['overdue', 'Overdue for surgery date'], ['signedoff', 'Signed off'], ['reviews', 'Reviews booked']];

/** Triage worklists. */
export default function Triage() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const view = params.get('view') ?? 'open';
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setRows(null); if (view === 'reviews') return; api<any[]>(`/api/triage/worklist?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  return (
    <div className="stack-lg">
      <div className="page-head row-between">
        <div><h1>{tx('Triage')}</h1><p className="muted">{tx('Day-surgery suitability before booking and again when anything changes. BrightPAS suggests; a clinician decides.')}</p></div>
        <div className="row">
          <Link className="btn btn-light" to="/triage/report">{tx('Report')}</Link>
          {(can(Perm.TriageRules) || can(Perm.TriageView)) && <Link className="btn btn-light" to="/triage/rules">{tx('Rules')}</Link>}
        </div>
      </div>
      <div className="tabs" role="tablist">{VIEWS.map(([k, t]) => <button key={k} role="tab" aria-selected={view === k} className={view === k ? 'on' : ''} onClick={() => setParams({ view: k })}>{t}</button>)}</div>
      {error && <p className="error" role="alert">{error}</p>}
      {view === 'reviews' ? <ReviewList /> : <section className="card">
        {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('Nothing here.')}</p> : (
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Procedure')}</th><th>{tx('Surgery')}</th><th>{tx('Suggested')}</th><th>{tx('Outcome')}</th><th>{tx('Why')}</th><th>{tx('Missing')}</th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.id}>
                <td><Link to={`/triage/${r.id}`}><strong>{r.patient}</strong></Link><div className="muted small">{r.nhi ?? '—'}</div></td>
                <td>{r.procedure || '—'}</td>
                <td>{r.procedureDate ? formatDate(r.procedureDate) : '—'}{r.overdue && <span className="pill red">{tx('overdue')}</span>}</td>
                <td><span className={`pill ${outcomeClass(r.suggested)}`}>{label(r.suggested)}</span>{!r.rulesApproved && <div className="small muted">{tx('no approved rules')}</div>}</td>
                <td>{r.final ? <span className={`pill ${outcomeClass(r.final)}`}>{label(r.final)}</span> : '—'}</td>
                <td className="small">{TRIGGERS[r.trigger] ?? r.trigger}{r.worse && <span className="pill red">{tx('worse')}</span>}</td>
                <td className="small muted">{r.missing ? r.missing.split('\n').length + ' item(s)' : '—'}</td>
              </tr>))}</tbody>
          </table>
        )}
      </section>}
    </div>
  );
}

const MODES: Record<string, string> = { Video: 'Video', Phone: 'Phone', InPerson: 'In person' };
const RSTATUS: Record<string, string> = { Booked: 'Booked', Done: 'Done', DidNotAttend: 'Did not attend', Cancelled: 'Cancelled' };

/** Anaesthetist reviews in the next two weeks (0.36.0). */
function ReviewList() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/triage/reviews?days=14').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card">
      {error && <p className="error" role="alert">{error}</p>}
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No anaesthetist reviews in the next two weeks.')}</p> : (
        <table className="results">
          <thead><tr><th>{tx('When')}</th><th>{tx('Patient')}</th><th>{tx('Anaesthetist')}</th><th>{tx('How')}</th><th>{tx('Surgery')}</th><th>{tx('Status')}</th></tr></thead>
          <tbody>{rows.map((r) => (
            <tr key={r.id}>
              <td>{nzDateTime(r.startsAt)}<div className="small muted">{r.minutes}{' '}{tx('min')}</div></td>
              <td><Link to={`/triage/${r.assessmentId}`}><strong>{r.patient}</strong></Link><div className="small muted">{r.nhi ?? '—'}</div></td>
              <td>{r.anaesthetist}</td>
              <td>{MODES[r.mode]}{r.joinLink && <div className="small"><a href={r.joinLink} target="_blank" rel="noreferrer">{tx('Join link')}</a></div>}{r.phone && <div className="small">{r.phone}</div>}</td>
              <td>{r.procedure}{r.procedureDate && <div className="small muted">{formatDate(r.procedureDate)}</div>}</td>
              <td>{RSTATUS[r.status]}</td>
            </tr>))}</tbody>
        </table>)}
    </section>
  );
}

/** Reviews for one assessment: book a video/phone/in-person review; the anaesthetist records it. */
function Reviews({ assessmentId, canAssess, canReview, open }: { assessmentId: string; canAssess: boolean; canReview: boolean; open: boolean }) {
  const [rows, setRows] = useState<any[]>([]);
  const [docs, setDocs] = useState<{ id: string; name: string }[]>([]);
  const [book, setBook] = useState<any>(null);
  const [finish, setFinish] = useState<any>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(`/api/triage/reviews?assessmentId=${assessmentId}`).then(setRows).catch((e) => setErrors(errs(e))); }, [assessmentId]);
  useEffect(() => { load(); api<any[]>('/api/triage/anaesthetists').then(setDocs).catch(() => setDocs([])); }, [load]);
  const go = async (f: () => Promise<unknown>, done: string) => {
    setErrors([]); setMsg(null);
    try { await f(); setMsg(done); setBook(null); setFinish(null); load(); } catch (e) { setErrors(errs(e)); }
  };
  const booked = rows.some((r) => r.status === 'Booked');
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Anaesthetist review')}</h2>
        {canAssess && open && !booked && <button className="btn btn-light" onClick={() => { setErrors([]); setBook({ anaesthetistId: docs[0]?.id ?? '', mode: 'Video', startsAt: '', minutes: '', phone: '', reason: '' }); }}>{tx('Book review')}</button>}</div>
      {errors.length > 0 && !book && !finish && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
      {msg && <p className="notice" role="status">{msg}</p>}
      {rows.length === 0 ? <p className="muted">{tx('No review booked.')}</p> : (
        <table className="results compact"><thead><tr><th>{tx('When')}</th><th>{tx('Anaesthetist')}</th><th>{tx('How')}</th><th>{tx('Status')}</th><th></th></tr></thead>
          <tbody>{rows.map((r) => (
            <tr key={r.id}>
              <td>{nzDateTime(r.startsAt)} ({r.minutes}{' '}{tx('min)')}{r.reason && <div className="small muted">{r.reason}</div>}</td>
              <td>{r.anaesthetist}</td>
              <td>{MODES[r.mode]}{r.joinLink && <div className="small"><a href={r.joinLink} target="_blank" rel="noreferrer">{r.joinLink}</a></div>}{r.phone && <div className="small">{r.phone}</div>}</td>
              <td>{RSTATUS[r.status]}{r.outcome && <div className="small">{r.outcome}</div>}{r.doneBy && <div className="small muted">{r.doneBy} {nzDateTime(r.doneAt)}</div>}</td>
              <td>{r.status === 'Booked' && canAssess && <button className="btn btn-link" onClick={() => { setErrors([]); setFinish({ id: r.id, status: canReview ? 'Done' : 'DidNotAttend', outcome: '' }); }}>{tx('Record review')}</button>}</td>
            </tr>))}</tbody></table>)}
      {book && (
        <Modal title={tx('Book an anaesthetist review')} onClose={() => setBook(null)}>
          <div className="stack">
            {errors.length > 0 && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
            <div className="form-grid">
              <label>{tx('Anaesthetist')}<select value={book.anaesthetistId} onChange={(e) => setBook({ ...book, anaesthetistId: e.target.value })}>{docs.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label>
              <label>{tx('How')}<select value={book.mode} onChange={(e) => setBook({ ...book, mode: e.target.value })}>{Object.entries(MODES).map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
              <label>{tx('Date and time')}<input type="datetime-local" value={book.startsAt} onChange={(e) => setBook({ ...book, startsAt: e.target.value })} /></label>
              <label>{tx('Minutes (blank = usual length)')}<input type="number" min={5} max={120} value={book.minutes} onChange={(e) => setBook({ ...book, minutes: e.target.value })} /></label>
              {book.mode === 'Phone' && <label>{tx('Number to ring (blank = patient\'s mobile)')}<input value={book.phone} onChange={(e) => setBook({ ...book, phone: e.target.value })} /></label>}
              <label>{tx('Reason (optional)')}<input value={book.reason} onChange={(e) => setBook({ ...book, reason: e.target.value })} /></label>
            </div>
            <div className="row"><button className="btn btn-primary" onClick={() => void go(() => api('/api/triage/reviews', { body: { assessmentId, anaesthetistId: book.anaesthetistId, mode: book.mode, startsAt: book.startsAt || null, minutes: book.minutes ? Number(book.minutes) : null, phone: book.phone || null, reason: book.reason || null } }), 'Review booked.')}>{tx('Book')}</button>
              <button className="btn btn-link" onClick={() => setBook(null)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>)}
      {finish && (
        <Modal title={tx('Record the review')} onClose={() => setFinish(null)}>
          <div className="stack">
            {errors.length > 0 && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
            <label>{tx('What happened')}<select value={finish.status} onChange={(e) => setFinish({ ...finish, status: e.target.value })}>
              {canReview && <option value="Done">{tx('Review done')}</option>}<option value="DidNotAttend">{tx('Patient did not attend')}</option><option value="Cancelled">{tx('Cancel the review')}</option></select></label>
            <label>{finish.status === 'Done' ? tx('What the review found') : finish.status === 'Cancelled' ? 'Why it is cancelled' : 'Notes (optional)'}<textarea value={finish.outcome} onChange={(e) => setFinish({ ...finish, outcome: e.target.value })} /></label>
            <div className="row"><button className="btn btn-primary" onClick={() => void go(() => api(`/api/triage/reviews/${finish.id}/finish`, { body: { status: finish.status, outcome: finish.outcome || null } }), 'Review recorded.')}>{tx('Save')}</button>
              <button className="btn btn-link" onClick={() => setFinish(null)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>)}
    </section>
  );
}

const LABELS: Record<string, string> = { Suitable: 'Suitable', SuitableWithPrecautions: 'Suitable with precautions', MoreInformation: 'More information needed', AnaesthetistReview: 'Anaesthetist review', NotSuitable: 'Not suitable for day surgery at TDS' };
const label = (o: string) => LABELS[o] ?? o;

/** One patient's risk profile: scores, findings, missing information, precautions, findings form and sign-off. */
export function TriageAssessment() {
  const { id } = useParams();
  const navigate = useNavigate();
  const meta = useMeta();
  const [a, setA] = useState<any>(null);
  const [history, setHistory] = useState<any[]>([]);
  const [inputs, setInputs] = useState<Record<string, string>>({});
  const [reasons, setReasons] = useState<Record<string, string>>({});
  const [sign, setSign] = useState<{ outcome: string; asa: string; precautions: string; notes: string; overrideReason: string }>({ outcome: '', asa: '', precautions: '', notes: '', overrideReason: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(async () => {
    try {
      const x = await api<any>(`/api/triage/assessments/${id}`);
      setA(x); setInputs(x.staff ?? {}); setReasons({});
      setSign({ outcome: x.suggested, asa: x.confirmedAsa ? String(x.confirmedAsa) : '', precautions: x.precautions ?? '', notes: '', overrideReason: '' });
      const hist = await api<any[]>(`/api/triage/patients/${x.patientId}`);
      setHistory(hist);
      // A link to a triage that has since been re-run (e.g. new answers arrived) opens the current one instead.
      if (x.status === 'Superseded') {
        const current = hist.filter((h) => h.status === 'Open' && (x.bookingId ? h.bookingId === x.bookingId : h.procedure === x.procedure)).sort((p, q) => String(q.createdAt).localeCompare(String(p.createdAt)))[0];
        if (current && current.id !== x.id) { navigate(`/triage/${current.id}`, { replace: true }); setMsg(tx('This triage was re-run since the link was made – showing the current one.')); }
      }
    } catch (e) { setErrors(errs(e)); }
  }, [id, navigate]);
  useEffect(() => { void load(); }, [load]);
  if (!a || !meta) return <p>{errors.length ? errors.join(' ') : tx('Loading…')}</p>;
  const open = a.status === 'Open';
  const saveInputs = async () => {
    setErrors([]); setMsg(null);
    const changed = Object.keys({ ...a.staff, ...inputs }).filter((k) => (inputs[k] ?? '') !== (a.staff?.[k] ?? '')).map((k) => ({ fact: k, value: inputs[k] ?? '', reason: reasons[k] || null }));
    if (changed.length === 0) { setMsg(tx('No changes.')); return; }
    try { const r = await api<any>(`/api/triage/assessments/${id}/inputs`, { body: { inputs: changed } }); navigate(`/triage/${r.id}`); setMsg(tx('Findings saved and triage re-run.')); }
    catch (e) { setErrors(errs(e)); }
  };
  const signOff = async () => {
    setErrors([]); setMsg(null);
    try {
      await api(`/api/triage/assessments/${id}/sign-off`, { body: { outcome: sign.outcome, confirmedAsa: sign.asa ? Number(sign.asa) : null, precautions: sign.precautions || null, notes: sign.notes || null, overrideReason: sign.overrideReason || null } });
      setMsg(tx('Signed off.')); await load();
    } catch (e) { setErrors(errs(e)); }
  };
  const rerun = async () => { try { const r = await api<any>('/api/triage/run', { body: { patientId: a.patientId, bookingId: a.bookingId } }); navigate(`/triage/${r.id}`); } catch (e) { setErrors(errs(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head row-between">
        <div>
          <h1>{tx('Triage –')}{' '}<Link to={`/patients/${a.patientId}`}>{tx('patient record')}</Link></h1>
          <p className="muted">{a.procedure || tx('No booking')}{a.anaesthetic && ` · ${a.anaesthetic}`}{a.procedureDate && ` · ${formatDate(a.procedureDate)}`} · {TRIGGERS[a.trigger]}{a.triggerDetail && ` (${a.triggerDetail})`} · {nzDateTime(a.createdAt)}
            {a.ruleSetVersion ? tx(' · rules v{0}', a.ruleSetVersion) : ''}</p>
        </div>
        <div className="row"><Link className="btn btn-light" to="/triage">{tx('Worklist')}</Link>{meta.canAssess && <button className="btn btn-light" onClick={() => void rerun()}>{tx('Run triage again')}</button>}</div>
      </div>
      {errors.length > 0 && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
      {msg && <p className="notice" role="status">{msg}</p>}
      {!a.rulesApproved && <p className="warn-box">{tx('No clinically approved rule set – the scores are shown, but suitability must be judged by the clinician.')}</p>}
      {a.status === 'Superseded' && <p className="warn-box">{tx('This triage has been replaced by a newer one – see the history below.')}</p>}
      <section className="card stack">
        <div className="row-between">
          <div><span className="muted">{tx('Suggested')}</span><h2><span className={`pill big ${outcomeClass(a.suggested)}`}>{a.suggestedLabel}</span></h2></div>
          {a.final && <div><span className="muted">{tx('Signed off')}</span><h2><span className={`pill big ${outcomeClass(a.final)}`}>{a.finalLabel}</span></h2><p className="small muted">{a.signedOffBy} ({a.signedOffRole}) {nzDateTime(a.signedOffAt)}</p></div>}
        </div>
        {a.worse && <p className="error">{tx('Worse than the last triage.')}</p>}
        {a.changeSummary && a.previousId && <details><summary>{tx('What changed since the last triage')}</summary><pre className="prewrap">{a.changeSummary}</pre></details>}
        {a.precautions && <div><strong>{tx('Precautions')}</strong><ul>{a.precautions.split('\n').map((p: string) => <li key={p}>{p}</li>)}</ul></div>}
        {a.overrideReason && <p><strong>{tx('Reason for a different outcome:')}</strong> {a.overrideReason}</p>}
        {a.notes && <p className="prewrap"><strong>{tx('Notes:')}</strong> {a.notes}</p>}
      </section>
      <div className="grid-2">
        <section className="card stack">
          <h2>{tx('Scores')}</h2>
          <table className="results compact"><tbody>{a.scores.map((s: any) => <tr key={s.name}><th scope="row">{s.name}</th><td><strong>{s.value}</strong></td><td className="small muted">{s.detail}</td></tr>)}</tbody></table>
          <h2>{tx('Why')}</h2>
          {a.findings.length === 0 ? <p className="muted">{tx('No rule or medicine prompt applied.')}</p> : (
            <ul className="plain">{a.findings.map((f: any, i: number) => <li key={i}><span className={`pill ${outcomeClass(f.outcome)}`}>{f.label}</span> {f.text}{f.precaution && <div className="small muted">{tx('Precaution:')}{' '}{f.precaution}</div>}</li>)}</ul>
          )}
          {a.missing && <><h2>{tx('Missing information')}</h2><ul>{a.missing.split('\n').map((m: string) => <li key={m}>{m}</li>)}</ul></>}
        </section>
        <section className="card stack">
          <h2>{tx('Findings from staff')}</h2>
          <p className="hint">{tx('These override what the patient entered. Give a reason when you correct an answer. Saving re-runs triage.')}</p>
          <div className="form-grid">{meta.staffFacts.filter((f) => f.fact !== 'asa_confirmed' || meta.canReview).map((f) => (
            <label key={f.fact}>{f.label}<input value={inputs[f.fact] ?? ''} placeholder={a.facts?.[f.fact] ?? ''} disabled={!meta.canAssess} onChange={(e) => setInputs({ ...inputs, [f.fact]: e.target.value })} />
              {(inputs[f.fact] ?? '') !== (a.staff?.[f.fact] ?? '') && a.facts?.[f.fact] && <input className="small" placeholder={tx('Reason for the correction')} value={reasons[f.fact] ?? ''} onChange={(e) => setReasons({ ...reasons, [f.fact]: e.target.value })} />}
            </label>))}</div>
          {meta.canAssess && <div><button className="btn btn-light" onClick={() => void saveInputs()}>{tx('Save findings and re-run')}</button></div>}
        </section>
      </div>
      {(open || a.suggested === 'AnaesthetistReview' || a.final === 'AnaesthetistReview') && <Reviews assessmentId={a.id} canAssess={meta.canAssess} canReview={meta.canReview} open={open} />}
      {open && meta.canAssess && (
        <section className="card stack">
          <h2>{tx('Sign off')}</h2>
          <div className="form-grid">
            <label>{tx('Outcome')}<select value={sign.outcome} onChange={(e) => setSign({ ...sign, outcome: e.target.value })}>{meta.outcomes.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}</select></label>
            {meta.canReview && <label>{tx('ASA grade (confirmed)')}<select value={sign.asa} onChange={(e) => setSign({ ...sign, asa: e.target.value })}><option value="">{tx('– not confirmed –')}</option>{[1, 2, 3, 4, 5].map((n) => <option key={n} value={n}>{tx('ASA')}{' '}{n}{n === a.suggestedAsa ? tx(' (suggested)') : ''}</option>)}</select></label>}
            {sign.outcome !== a.suggested && <label>{tx('Reason for a different outcome')}<input value={sign.overrideReason} onChange={(e) => setSign({ ...sign, overrideReason: e.target.value })} /></label>}
          </div>
          <label>{tx('Precautions (shown on the booking and theatre list)')}<textarea value={sign.precautions} onChange={(e) => setSign({ ...sign, precautions: e.target.value })} /></label>
          <label>{tx('Notes')}<textarea value={sign.notes} onChange={(e) => setSign({ ...sign, notes: e.target.value })} /></label>
          <div><button className="btn btn-primary" onClick={() => void signOff()}>{tx('Sign off')}</button></div>
        </section>
      )}
      <section className="card">
        <h2>{tx('History')}</h2>
        <table className="results compact"><thead><tr><th>{tx('When')}</th><th>{tx('Why')}</th><th>{tx('Procedure')}</th><th>{tx('Suggested')}</th><th>{tx('Signed off')}</th><th>{tx('Status')}</th></tr></thead>
          <tbody>{history.map((h) => <tr key={h.id}><td><Link to={`/triage/${h.id}`}>{nzDateTime(h.createdAt)}</Link></td><td>{TRIGGERS[h.trigger]}{h.worse && <span className="pill red">{tx('worse')}</span>}</td><td>{h.procedure}</td><td>{h.suggested}</td><td>{h.final ? `${h.final} – ${h.signedOffBy}` : '—'}</td><td>{h.status}</td></tr>)}</tbody></table>
      </section>
    </div>
  );
}

/** Triage panel on the patient record. */
export function PatientTriage({ patientId }: { patientId: string }) {
  const { can } = useSession();
  const navigate = useNavigate();
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>(`/api/triage/patients/${patientId}`).then(setRows).catch(() => setRows([])); }, [patientId]);
  const run = async () => { try { const r = await api<any>('/api/triage/run', { body: { patientId } }); navigate(`/triage/${r.id}`); } catch (e) { setError(errText(e)); } };
  if (!rows) return null;
  const current = rows.find((r) => r.status === 'Open' || r.status === 'SignedOff');
  return (
    <section className="card">
      <div className="row-between"><h2>{tx('Triage')}</h2>{can(Perm.TriageAssess) && <button className="btn btn-light btn-small" onClick={() => void run()}>{tx('Run triage')}</button>}</div>
      {error && <p className="error">{error}</p>}
      {!current ? <p className="muted">{tx('Not triaged.')}</p> : (
        <p><Link to={`/triage/${current.id}`}>{current.procedure || tx('Triage')}</Link>{current.procedureDate && ` · ${formatDate(current.procedureDate)}`}{' '}{tx('· suggested')}{' '}<strong>{current.suggested}</strong>
          {current.final ? <>{' '}{tx('· signed off')}{' '}<strong>{current.final}</strong>{' '}{tx('by')}{' '}{current.signedOffBy}</> : <span className="pill amber">{tx('waiting for sign-off')}</span>}
          {current.precautions && <span className="small muted"><br />{tx('Precautions:')}{' '}{current.precautions.split('\n').join('; ')}</span>}</p>
      )}
    </section>
  );
}

/** Triage outcome badge for a theatre booking. */
export function TriageBadge({ t }: { t: { assessmentId: string; status: string; outcome: string; label: string; precautions: string | null } | undefined }) {
  if (!t) return <div className="small muted">{tx('Triage: not done')}</div>;
  return (
    <div className="small"><Link to={`/triage/${t.assessmentId}`}><span className={`pill ${outcomeClass(t.outcome)}`}>{tx('Triage:')}{' '}{t.label}{t.status === 'Open' ? tx(' (to sign off)') : ''}</span></Link>
      {t.precautions && <div className="muted">{t.precautions.split('\n').join('; ')}</div>}</div>
  );
}

// ------------------------------------------------------------------ rules
const OPS: [string, string][] = [['AtLeast', 'is at least'], ['AtMost', 'is at most'], ['Above', 'is above'], ['Below', 'is below'], ['IsYes', 'is yes'], ['Equals', 'equals'], ['Missing', 'is missing']];

export function TriageRules() {
  const meta = useMeta();
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? 'rules';
  const [sets, setSets] = useState<any[]>([]);
  const [sel, setSel] = useState<any>(null);
  const [settings, setSettings] = useState<any>(null);
  const [note, setNote] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const loadSets = useCallback(async () => { const s = await api<any[]>('/api/triage/rulesets'); setSets(s); return s; }, []);
  const open = async (id: string) => setSel(await api<any>(`/api/triage/rulesets/${id}`));
  useEffect(() => { void loadSets().then((s) => { const pick = s.find((x) => x.status === 'Draft') ?? s.find((x) => x.status === 'Approved'); if (pick) void open(pick.id); }); api('/api/triage/settings').then(setSettings).catch(() => undefined); }, [loadSets]);
  const run = async (f: () => Promise<unknown>, ok: string) => { setErrors([]); setMsg(null); try { await f(); setMsg(ok); return true; } catch (e) { setErrors(errs(e)); return false; } };
  if (!meta) return <p>{tx('Loading…')}</p>;
  const draft = sel?.status === 'Draft';
  const editable = draft && meta.canRules;
  const setRule = (i: number, p: any) => setSel({ ...sel, rules: sel.rules.map((r: any, j: number) => (j === i ? { ...r, ...p } : r)) });
  const setMed = (i: number, p: any) => setSel({ ...sel, medicines: sel.medicines.map((r: any, j: number) => (j === i ? { ...r, ...p } : r)) });
  const save = () => run(() => api(`/api/triage/rulesets/${sel.id}`, { method: 'PUT', body: { name: sel.name, notes: sel.notes, rules: sel.rules.map((r: any) => ({ ...r, operator: r.op })), medicines: sel.medicines } }), 'Draft saved.');
  return (
    <div className="stack-lg">
      <div className="page-head row-between"><div><h1>{tx('Triage rules')}</h1><p className="muted">{tx('Suitability rules and medicine prompts are versioned. Only an approved version is used for patients; changes start a new draft.')}</p></div><Link className="btn btn-light" to="/triage">{tx('Worklist')}</Link></div>
      <div className="tabs" role="tablist">{[['rules', 'Rule sets'], ['settings', 'Settings']].map(([k, t]) => <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{t}</button>)}</div>
      {errors.length > 0 && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
      {msg && <p className="notice" role="status">{msg}</p>}
      {tab === 'settings' && settings && (
        <section className="card stack">
          <label className="check"><input type="checkbox" disabled={!meta.canRules} checked={settings.holdBookingUntilSignedOff} onChange={(e) => setSettings({ ...settings, holdBookingUntilSignedOff: e.target.checked })} />{' '}{tx('Bookings can\'t be confirmed until triage is signed off as suitable')}</label>
          <div className="form-grid">
            <label>{tx('Only for procedures containing (comma separated; blank = all)')}<input disabled={!meta.canRules} value={settings.holdProcedures ?? ''} onChange={(e) => setSettings({ ...settings, holdProcedures: e.target.value })} /></label>
            <label>{tx('Re-triage when the sign-off is older than (days, on the day of surgery)')}<input type="number" disabled={!meta.canRules} value={settings.retriageAfterDays} onChange={(e) => setSettings({ ...settings, retriageAfterDays: Number(e.target.value) })} /></label>
            <label>{tx('Sign off at least this many days before surgery')}<input type="number" disabled={!meta.canRules} value={settings.signOffDaysBefore} onChange={(e) => setSettings({ ...settings, signOffDaysBefore: Number(e.target.value) })} /></label>
          </div>
          <h3>{tx('Early warning score on the day')}</h3>
          <label className="check"><input type="checkbox" disabled={!meta.canRules} checked={settings.ewsOnTheDay} onChange={(e) => setSettings({ ...settings, ewsOnTheDay: e.target.checked })} />{' '}{tx('Use the early warning score from observations taken on the day of surgery (re-runs triage)')}</label>
          <div className="form-grid">
            <label>{tx('Suggest an anaesthetist review at a score of')}<input type="number" min={1} max={20} disabled={!meta.canRules} value={settings.ewsReviewAt} onChange={(e) => setSettings({ ...settings, ewsReviewAt: Number(e.target.value) })} /></label>
          </div>
          <p className="hint">{tx('Any single observation scoring 3 also suggests a review. The bands follow the HQSC adult vital signs chart; TDS\'s anaesthetists must confirm them before use.')}</p>
          <h3>{tx('Anaesthetist reviews')}</h3>
          <div className="form-grid">
            <label>{tx('Video meeting link (use')}{' '}{tx('{code}')}{' '}{tx('for the meeting code)')}<input disabled={!meta.canRules} value={settings.videoLinkTemplate ?? ''} placeholder={tx('https://meet.example.nz/tds-{code}')} onChange={(e) => setSettings({ ...settings, videoLinkTemplate: e.target.value })} /></label>
            <label>{tx('Usual review length (minutes)')}<input type="number" min={5} max={120} disabled={!meta.canRules} value={settings.reviewMinutes} onChange={(e) => setSettings({ ...settings, reviewMinutes: Number(e.target.value) })} /></label>
          </div>
          {meta.canRules && <div><button className="btn btn-primary" onClick={() => void run(() => api('/api/triage/settings', { method: 'PUT', body: settings }), 'Settings saved.')}>{tx('Save settings')}</button></div>}
        </section>
      )}
      {tab === 'rules' && <>
        <section className="card stack">
          {sets.length === 0 ? <><p className="muted">{tx('No rule sets yet.')}</p>{meta.canRules && <div><button className="btn btn-primary" onClick={() => void run(async () => { await api('/api/triage/rulesets/example', { body: {} }); const s = await loadSets(); await open(s[0].id); }, 'Example rules added as a draft – review every limit before approval.')}>{tx('Start from the example rules')}</button></div>}</> : (
            <table className="results compact"><thead><tr><th>{tx('Version')}</th><th>{tx('Name')}</th><th>{tx('Status')}</th><th>{tx('Approved')}</th><th></th></tr></thead>
              <tbody>{sets.map((s) => <tr key={s.id}><td>v{s.version}</td><td>{s.name}</td><td><span className={`pill ${s.status === 'Approved' ? 'green' : s.status === 'Draft' ? 'amber' : 'muted'}`}>{s.status}</span></td>
                <td className="small">{s.approvedBy ? `${s.approvedBy} (${s.approvedRole}) ${nzDateTime(s.approvedAt)} – ${s.approvalNote}` : '—'}</td>
                <td><div className="row"><button className="btn btn-link" onClick={() => void open(s.id)}>{tx('Open')}</button>{meta.canRules && s.status !== 'Draft' && <button className="btn btn-link" onClick={() => void run(async () => { const r = await api<any>(`/api/triage/rulesets/${s.id}/copy`, { body: {} }); await loadSets(); await open(r.id); }, 'New draft made.')}>{tx('New draft from this')}</button>}</div></td></tr>)}</tbody></table>
          )}
        </section>
        {sel && (
          <section className="card stack">
            <h2>v{sel.version} – {sel.status}{sel.isExample && tx(' (example rules)')}</h2>
            {sel.isExample && sel.status === 'Draft' && <p className="warn-box">{tx('Example rules: change every limit to TDS\'s agreed criteria before approving.')}</p>}
            <div className="form-grid">
              <label>{tx('Name')}<input disabled={!editable} value={sel.name} onChange={(e) => setSel({ ...sel, name: e.target.value })} /></label>
              <label>{tx('Notes')}<input disabled={!editable} value={sel.notes ?? ''} onChange={(e) => setSel({ ...sel, notes: e.target.value })} /></label>
            </div>
            <h3>{tx('Suitability rules')}</h3>
            <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Suitability rules')}><table className="results compact">
              <thead><tr><th>{tx('Code')}</th><th>{tx('Rule')}</th><th>{tx('Checks')}</th><th>{tx('Test')}</th><th>{tx('Limit')}</th><th>{tx('Procedures')}</th><th>{tx('Anaesthetic')}</th><th>{tx('Outcome')}</th><th>{tx('Precaution')}</th><th>{tx('On')}</th>{editable && <th></th>}</tr></thead>
              <tbody>{sel.rules.map((r: any, i: number) => (
                <tr key={i}>
                  <td><input aria-label={tx('Code')} disabled={!editable} value={r.code} onChange={(e) => setRule(i, { code: e.target.value.toUpperCase() })} /></td>
                  <td><input aria-label={tx('Rule name')} disabled={!editable} value={r.name} onChange={(e) => setRule(i, { name: e.target.value })} /></td>
                  <td><select aria-label={tx('Checks')} disabled={!editable} value={r.fact} onChange={(e) => setRule(i, { fact: e.target.value })}>{meta.ruleFacts.map((f) => <option key={f.fact} value={f.fact}>{f.label}</option>)}</select></td>
                  <td><select aria-label={tx('Test')} disabled={!editable} value={r.op} onChange={(e) => setRule(i, { op: e.target.value })}>{OPS.map(([v, t]) => <option key={v} value={v}>{t}</option>)}</select></td>
                  <td>{r.op === 'Equals' ? <input aria-label={tx('Value')} disabled={!editable} value={r.textValue ?? ''} onChange={(e) => setRule(i, { textValue: e.target.value })} />
                    : ['IsYes', 'Missing'].includes(r.op) ? '—' : <input aria-label={tx('Limit')} type="number" step="0.1" disabled={!editable} value={r.threshold ?? ''} onChange={(e) => setRule(i, { threshold: e.target.value === '' ? null : Number(e.target.value) })} />}</td>
                  <td><input aria-label={tx('Procedures')} disabled={!editable} value={r.procedureContains ?? ''} placeholder={tx('all')} onChange={(e) => setRule(i, { procedureContains: e.target.value })} /></td>
                  <td><select aria-label={tx('Anaesthetic')} disabled={!editable} value={r.anaesthetic ?? ''} onChange={(e) => setRule(i, { anaesthetic: e.target.value || null })}><option value="">{tx('Any')}</option>{['General', 'Sedation', 'Regional', 'Local'].map((x) => <option key={x}>{x}</option>)}</select></td>
                  <td><select aria-label={tx('Outcome')} disabled={!editable} value={r.outcome} onChange={(e) => setRule(i, { outcome: e.target.value })}>{meta.outcomes.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}</select></td>
                  <td><input aria-label={tx('Precaution')} disabled={!editable} value={r.precaution ?? ''} onChange={(e) => setRule(i, { precaution: e.target.value })} /></td>
                  <td><input aria-label={tx('Active')} type="checkbox" disabled={!editable} checked={r.isActive} onChange={(e) => setRule(i, { isActive: e.target.checked })} /></td>
                  {editable && <td><button className="btn btn-link danger" onClick={() => setSel({ ...sel, rules: sel.rules.filter((_: any, j: number) => j !== i) })}>{tx('Remove')}</button></td>}
                </tr>))}</tbody>
            </table></div>
            {editable && <div><button className="btn btn-light btn-small" onClick={() => setSel({ ...sel, rules: [...sel.rules, { code: '', name: '', fact: 'bmi', op: 'AtLeast', threshold: null, textValue: null, procedureContains: '', anaesthetic: null, outcome: 'AnaesthetistReview', precaution: '', explanation: '', sortOrder: (sel.rules.length + 1) * 10, isActive: true }] })}>{tx('Add a rule')}</button></div>}
            <h3>{tx('Medicine prompts')}</h3>
            <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Medicine prompts')}><table className="results compact">
              <thead><tr><th>{tx('Medicine')}</th><th>{tx('Words to look for (comma separated)')}</th><th>{tx('Instruction')}</th><th>{tx('Outcome')}</th><th>{tx('On')}</th>{editable && <th></th>}</tr></thead>
              <tbody>{sel.medicines.map((m: any, i: number) => (
                <tr key={i}>
                  <td><input aria-label={tx('Medicine')} disabled={!editable} value={m.name} onChange={(e) => setMed(i, { name: e.target.value })} /></td>
                  <td><input aria-label={tx('Words')} disabled={!editable} value={m.keywords} onChange={(e) => setMed(i, { keywords: e.target.value })} /></td>
                  <td><input aria-label={tx('Instruction')} disabled={!editable} value={m.instruction} onChange={(e) => setMed(i, { instruction: e.target.value })} /></td>
                  <td><select aria-label={tx('Medicine outcome')} disabled={!editable} value={m.outcome} onChange={(e) => setMed(i, { outcome: e.target.value })}>{meta.outcomes.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}</select></td>
                  <td><input aria-label={tx('Medicine active')} type="checkbox" disabled={!editable} checked={m.isActive} onChange={(e) => setMed(i, { isActive: e.target.checked })} /></td>
                  {editable && <td><button className="btn btn-link danger" onClick={() => setSel({ ...sel, medicines: sel.medicines.filter((_: any, j: number) => j !== i) })}>{tx('Remove')}</button></td>}
                </tr>))}</tbody>
            </table></div>
            {editable && <div><button className="btn btn-light btn-small" onClick={() => setSel({ ...sel, medicines: [...sel.medicines, { name: '', keywords: '', instruction: '', outcome: 'SuitableWithPrecautions', isActive: true }] })}>{tx('Add a medicine prompt')}</button></div>}
            {editable && <div className="row"><button className="btn btn-primary" onClick={() => void save()}>{tx('Save draft')}</button>
              <button className="btn btn-link danger" onClick={() => void run(async () => { await api(`/api/triage/rulesets/${sel.id}`, { method: 'DELETE' }); setSel(null); await loadSets(); }, 'Draft deleted.')}>{tx('Delete draft')}</button></div>}
            {draft && meta.canApprove && (
              <div className="card subtle stack">
                <h3>{tx('Clinical approval')}</h3>
                <p className="hint">{tx('Approving makes this version the one used for every patient and retires the current one. Save any changes first.')}</p>
                <label>{tx('Approval record (who reviewed the rules and where it was agreed)')}<input value={note} onChange={(e) => setNote(e.target.value)} /></label>
                <div><button className="btn btn-warn" disabled={!note.trim()} onClick={() => void run(async () => { await api(`/api/triage/rulesets/${sel.id}/approve`, { body: { note } }); await loadSets(); await open(sel.id); setNote(''); }, 'Rule set approved.')}>{tx('Approve version')}{' '}{sel.version}</button></div>
              </div>
            )}
          </section>
        )}
      </>}
    </div>
  );
}

export function TriageReport() {
  const [r, setR] = useState<any>(null);
  useEffect(() => { api('/api/triage/report').then(setR).catch(() => undefined); }, []);
  return (
    <div className="stack-lg">
      <div className="page-head row-between"><div><h1>{tx('Triage report')}</h1><p className="muted">{tx('Last 3 months.')}</p></div><Link className="btn btn-light" to="/triage">{tx('Worklist')}</Link></div>
      {!r ? <p>{tx('Loading…')}</p> : <>
        <section className="card stack">
          <p>{r.signedOff}{' '}{tx('signed off ·')}{' '}{r.overridden}{' '}{tx('with a different outcome from the suggestion ·')}{' '}{r.retriaged}{' '}{tx('re-triaged ·')}{' '}{r.worse}{' '}{tx('got worse · median')}{' '}{r.medianDaysToSignOff ?? '—'}{' '}{tx('day(s) from first triage to sign-off.')}</p>
          <table className="results compact"><thead><tr><th>{tx('Outcome')}</th><th>{tx('Patients')}</th></tr></thead><tbody>{r.outcomes.map((o: any) => <tr key={o.outcome}><td>{o.outcome}</td><td>{o.count}</td></tr>)}</tbody></table>
        </section>
        <section className="card"><h2>{tx('By procedure')}</h2>
          <table className="results compact"><thead><tr><th>{tx('Procedure')}</th><th>{tx('Signed off')}</th><th>{tx('Anaesthetist review')}</th><th>{tx('Not suitable')}</th></tr></thead><tbody>{r.byProcedure.map((p: any) => <tr key={p.procedure}><td>{p.procedure || '—'}</td><td>{p.count}</td><td>{p.review}</td><td>{p.notSuitable}</td></tr>)}</tbody></table>
        </section>
      </>}
    </div>
  );
}
