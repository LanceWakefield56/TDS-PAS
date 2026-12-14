import { useEffect, useState } from 'react';
import { useParams } from 'react-router';
import { api, errText, fileToText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import { day, Field, Form, post, Table, useFrame, useLoad } from '../components/SpecKit';
import { orgZone, tx } from '../i18n';

// Security awareness, training, helpdesk, data migration and finance/HR links (0.79.0, ADR 0096).

const isoToday = () => new Date().toISOString().slice(0, 10);
const isoDaysAgo = (n: number) => new Date(Date.now() - n * 86400000).toISOString().slice(0, 10);
const pill = (ok: boolean, yes: string, no: string) => <span className={`pill ${ok ? 'green' : 'red'}`}>{tx(ok ? yes : no)}</span>;
/** A timestamp shown as the organisation's local date. */
const dayOf = (iso: string | null | undefined) => (iso ? day(new Intl.DateTimeFormat('en-CA', { timeZone: orgZone(), year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date(iso))) : '–');
const opt = (xs: string[]): [string, string][] => xs.map((x) => [x, x]);

type QuizQuestion = { text: string; choices: { value: number; text: string }[] };
type QuizView = { title: string; summary: string; points?: string[]; paragraphs?: string[]; questions: QuizQuestion[]; passMark: number };
type QuizResult = { score: number; total: number; passed: boolean; wrong: number[] };

/** A lesson or course: read it, answer the questions, see the mark. */
function QuizModal({ url, onClose, onDone }: { url: string; onClose: () => void; onDone: () => void }) {
  const [view, setView] = useState<QuizView | null>(null);
  const [answers, setAnswers] = useState<Record<number, number>>({});
  const [result, setResult] = useState<QuizResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<QuizView>(url).then(setView).catch((e) => setError(errText(e))); }, [url]);
  const send = async () => {
    setError(null);
    try { const r = await post(url, { answers: view!.questions.map((_, i) => answers[i] ?? -1) }) as QuizResult; setResult(r); if (r.passed) onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={view ? tx(view.title) : tx('Loading…')} onClose={onClose} wide>
      {view && <div className="stack">
        <p>{tx(view.summary)}</p>
        {view.points && <ul>{view.points.map((p) => <li key={p}>{tx(p)}</li>)}</ul>}
        {view.paragraphs?.map((p) => <p key={p}>{p}</p>)}
        <h2>{tx('Questions')}</h2>
        <p className="small muted">{tx('You need {0} of {1} right to pass.', String(view.passMark), String(view.questions.length))}</p>
        {view.questions.map((q, i) => <fieldset key={q.text} className={result?.wrong.includes(i) ? 'quiz-wrong' : ''}>
          <legend>{i + 1}. {tx(q.text)}</legend>
          {q.choices.map((c) => <label key={c.value} className="check"><input type="radio" name={`q${i}`} checked={answers[i] === c.value} onChange={() => { setAnswers((a) => ({ ...a, [i]: c.value })); setResult(null); }} />{tx(c.text)}</label>)}
        </fieldset>)}
        {result && (result.passed
          ? <div className="notice" role="status">{tx('Passed – {0} of {1}. Thank you.', String(result.score), String(result.total))}</div>
          : <div className="error" role="alert">{tx('{0} of {1} – not yet a pass. The questions marked need another look.', String(result.score), String(result.total))}</div>)}
      </div>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row">
        {!result?.passed && view && <button className="btn" disabled={view.questions.some((_, i) => answers[i] === undefined)} onClick={send}>{tx('Check my answers')}</button>}
        <button className="btn btn-light" onClick={onClose}>{tx('Close')}</button>
      </div>
    </Modal>
  );
}

// ---------------- Security awareness ----------------

const kinds: [string, string][] = [['Email', 'An email'], ['Link', 'A link or website'], ['Phone', 'A phone call'], ['Text', 'A text message'], ['Usb', 'A USB stick or device'], ['Person', 'Someone in person'], ['Other', 'Something else']];

/** "Report something suspicious": in the top bar for everyone, and on the awareness page. */
export function ReportSuspicious({ small }: { small?: boolean }) {
  const [open, setOpen] = useState(false);
  const [kind, setKind] = useState('Email');
  const [details, setDetails] = useState('');
  const [code, setCode] = useState('');
  const [done, setDone] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const close = () => { setOpen(false); setDone(null); setError(null); setDetails(''); setCode(''); };
  const send = async () => {
    setError(null);
    try {
      const r = await post('/api/awareness/reports', { kind, details, practiceCode: code.trim() || null }) as { practice: boolean; ticket: string | null };
      setDone(r.practice ? tx('Well spotted – that was a practice message. Thank you for reporting it.') : r.ticket ? tx('Thank you. The IT team has it as ticket {0} and will check it straight away.', r.ticket) : tx('Thank you. The security team will check it.'));
    } catch (e) { setError(errText(e)); }
  };
  return <>
    <button className={`btn ${small ? 'btn-light btn-small' : ''} report-btn`} onClick={() => setOpen(true)}>{tx('Report something suspicious')}</button>
    {open && <Modal title={tx('Report something suspicious')} onClose={close}>
      {done ? <div className="notice" role="status">{done}</div> : <div className="stack">
        <p>{tx('Not sure? Report it anyway – it is never a nuisance. Do not click links, open attachments, reply, or give out codes or passwords while you wait.')}</p>
        <label>{tx('What was it?')}<select value={kind} onChange={(e) => setKind(e.target.value)}>{kinds.map(([k, l]) => <option key={k} value={k}>{tx(l)}</option>)}</select></label>
        <label>{tx('What happened? (who it came from, what it asked for, any link or number)')}<textarea rows={4} maxLength={2000} value={details} onChange={(e) => setDetails(e.target.value)} /></label>
        <label>{tx('Code at the bottom of the message, if there is one (like PR-ABC123)')}<input value={code} maxLength={12} onChange={(e) => setCode(e.target.value)} /></label>
      </div>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row">{!done && <button className="btn" disabled={!details.trim()} onClick={send}>{tx('Send report')}</button>}<button className="btn btn-light" onClick={close}>{tx('Close')}</button></div>
    </Modal>}
  </>;
}

/** Overdue security lessons: a reminder bar at the top of every page. */
export function AwarenessDue() {
  const { mod, can } = useSession();
  const on = mod('awareness') && can(Perm.AwLearn);
  const d = useLoad<{ overdue: number }>(on ? '/api/awareness/lessons' : null, 0);
  if (!on || !d.data?.overdue) return null;
  return <div className="licence-bar warn" role="status">{tx('{0} security lessons are due. They take a few minutes and protect everyone.', String(d.data.overdue))} <a href="/awareness">{tx('Do them now')}</a></div>;
}

/** Links that leave BrightPAS ask first – a fake link is the commonest way in. */
export function LinkGuard() {
  const { mod } = useSession();
  const [href, setHref] = useState<string | null>(null);
  const on = mod('awareness');
  useEffect(() => {
    if (!on) return undefined;
    const click = (e: MouseEvent) => {
      const a = (e.target as HTMLElement | null)?.closest?.('a[href]') as HTMLAnchorElement | null;
      if (!a || a.hasAttribute('download')) return;
      let url: URL;
      try { url = new URL(a.href, window.location.href); } catch { return; }
      if ((url.protocol === 'http:' || url.protocol === 'https:') && url.origin !== window.location.origin) { e.preventDefault(); setHref(url.href); }
    };
    document.addEventListener('click', click, true);
    return () => document.removeEventListener('click', click, true);
  }, [on]);
  if (!href) return null;
  const host = new URL(href).host;
  return <Modal title={tx('You are leaving BrightPAS')} onClose={() => setHref(null)}>
    <p>{tx('This link goes to {0}.', host)}</p>
    <p>{tx('Only continue if you expected this website. Never type your BrightPAS password or code on another site.')}</p>
    <div className="row"><button className="btn" onClick={() => { window.open(href, '_blank', 'noopener,noreferrer'); setHref(null); }}>{tx('Continue to {0}', host)}</button><button className="btn btn-light" onClick={() => setHref(null)}>{tx('Stay here')}</button></div>
  </Modal>;
}

export function Practice() {
  const { token } = useParams();
  const [data, setData] = useState<{ name: string; subject: string; clues: string[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { post(`/api/awareness/practice/${token}`, {}).then((r) => setData(r as never)).catch((e) => setError(errText(e))); }, [token]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('This was a practice message')}</h1><p className="muted">{tx('No harm done – it came from your own security team. A real one could have stolen your password or put patients at risk.')}</p></div>
      {error && <p>{tx('This practice link has closed. Nothing happened to your account.')}</p>}
      {data && <section className="card stack">
        <h2>{tx('How to spot it next time')}: “{data.subject}”</h2>
        <ul>{data.clues.map((c) => <li key={c}>{tx(c)}</li>)}</ul>
        <p>{tx('Next time, use “Report something suspicious” instead of clicking.')}</p>
        <div className="row"><ReportSuspicious /><a className="btn btn-light" href="/awareness">{tx('My security lessons')}</a></div>
      </section>}
    </div>
  );
}

export function Awareness() {
  const { can } = useSession();
  const manage = can(Perm.AwManage);
  const tabs: [string, string][] = [['mine', 'My lessons'], ...(manage ? [['progress', 'Staff progress'], ['practice', 'Practice emails'], ['reports', 'Reports'], ['alerts', 'Unusual activity'], ['settings', 'Settings']] as [string, string][] : [])];
  const f = useFrame('mine', tabs);
  const [tick, setTick] = useState(0);
  const [lesson, setLesson] = useState<string | null>(null);
  const t = f.tick + tick;
  const mine = useLoad<any>(f.current === 'mine' ? '/api/awareness/lessons' : null, t);
  const progress = useLoad<any[]>(f.current === 'progress' ? '/api/awareness/progress' : null, t);
  const campaigns = useLoad<any[]>(f.current === 'practice' ? '/api/awareness/campaigns' : null, t);
  const templates = useLoad<any[]>(f.current === 'practice' ? '/api/awareness/templates' : null, 0);
  const reports = useLoad<any[]>(f.current === 'reports' ? '/api/awareness/reports' : null, t);
  const alerts = useLoad<any[]>(f.current === 'alerts' ? '/api/awareness/alerts' : null, t);
  const settings = useLoad<any>(f.current === 'settings' ? '/api/awareness/settings' : null, t);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const act = async (p: Promise<unknown>, done: (r: any) => string) => { setError(null); setMsg(null); try { setMsg(done(await p)); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const campaignForm: Form = templates.data && {
    title: tx('New practice email'), button: 'Create',
    fields: [{ k: 'name', label: 'Name (staff do not see this)' }, { k: 'template', label: 'Message', type: 'select', options: templates.data.map((x: any) => [x.key, x.name]) }, { k: 'role', label: 'Only this role (blank for everyone)' }],
    send: (v) => post('/api/awareness/campaigns', { name: v.name, template: v.template, role: v.role || null }),
  };
  const settingsForm = (s: any): Form => ({
    title: tx('Awareness settings'), button: 'Save',
    fields: [{ k: 'refreshMonths', label: 'Repeat lessons every (months)', type: 'number', initial: String(s.refreshMonths) }, { k: 'alertsOn', label: 'Watch for unusual activity', type: 'check', initial: String(s.alertsOn) },
      { k: 'viewsPerHour', label: 'Alert when one person opens more patients an hour than', type: 'number', initial: String(s.viewsPerHour) }, { k: 'exportsPerHour', label: 'Alert when one person exports more an hour than', type: 'number', initial: String(s.exportsPerHour) },
      { k: 'failedSignInsPerHour', label: 'Alert on failed sign-ins an hour over', type: 'number', initial: String(s.failedSignInsPerHour) }],
    send: (v) => api('/api/awareness/settings', { method: 'PUT', body: { refreshMonths: Number(v.refreshMonths), alertsOn: v.alertsOn === 'true', viewsPerHour: Number(v.viewsPerHour), exportsPerHour: Number(v.exportsPerHour), failedSignInsPerHour: Number(v.failedSignInsPerHour) } }),
  });
  const checkForm = (r: any): Form => ({
    title: tx('Check report'), button: 'Save',
    fields: [{ k: 'status', label: 'Status', type: 'select', options: [['Checked', 'Checked – being dealt with'], ['Closed', 'Closed']] }, { k: 'outcome', label: 'What it was and what was done', type: 'textarea', initial: r.outcome ?? '' }],
    send: (v) => api(`/api/awareness/reports/${r.id}`, { method: 'PUT', body: { status: v.status, outcome: v.outcome } }),
  });
  const alertForm = (a: any): Form => ({ title: tx('Close alert'), button: 'Close alert', fields: [{ k: 'note', label: 'What you found', type: 'textarea' }], send: (v) => api(`/api/awareness/alerts/${a.id}`, { method: 'PUT', body: { note: v.note } }) });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Security awareness')}</h1><p className="muted">{tx('It takes one click on a fake email, one phone call or one USB stick to bring a hospital down. Short lessons, practice emails and an easy way to report anything odd.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice" role="status">{msg}</div>}
      {f.current === 'mine' && <>
        <div className="row"><ReportSuspicious /></div>
        {mine.data && <Table label="My security lessons" heads={['Lesson', 'Minutes', 'Passed', 'Due', '']}>
          {mine.data.lessons.map((l: any) => <tr key={l.key}><td>{tx(l.title)}<div className="small muted">{tx(l.summary)}</div></td><td>{l.minutes}</td><td>{l.passed ? dayOf(l.passed) : '–'}</td>
            <td>{l.overdue ? <span className="pill red">{tx(l.passed ? 'Due again' : 'To do')}</span> : dayOf(l.due)}</td>
            <td><button className="btn btn-light btn-small" onClick={() => setLesson(l.key)}>{tx(l.overdue ? 'Start' : 'Do again')}</button></td></tr>)}
        </Table>}
      </>}
      {f.current === 'progress' && progress.data && <Table label="Security lessons by person" heads={['Person', 'Lessons done', 'Overdue', 'Last done', 'Practice emails opened', 'Reported']}>
        {progress.data.map((p: any) => <tr key={p.userName}><td>{p.displayName}</td><td>{p.done} / {p.total}</td><td>{p.overdue ? <span className="pill red">{p.overdue}</span> : pill(true, 'None', '')}</td><td>{dayOf(p.last)}</td><td>{p.practiceOpened}</td><td>{p.practiceReported}</td></tr>)}
      </Table>}
      {f.current === 'practice' && <>
        <p>{tx('Practice emails look like real scams. Anyone who clicks sees how to spot it next time – nobody is named and shamed. Download the list to send through your own email system, or send them from BrightPAS.')}</p>
        <div className="row"><button className="btn" disabled={!campaignForm} onClick={() => f.setForm(campaignForm)}>{tx('New practice email')}</button></div>
        {campaigns.data && <Table label="Practice emails" heads={['Name', 'Message', 'Status', 'People', 'Opened', 'Reported', '']}>
          {campaigns.data.map((c: any) => <tr key={c.id}><td>{c.name}<div className="small muted">{nzDateTime(c.createdAt)} · {c.createdBy}</div></td><td>{c.template}</td><td>{tx(c.status)}</td><td>{c.people}</td><td>{c.opened}</td><td>{c.reported}</td>
            <td className="row">{c.status === 'Draft' && <button className="btn btn-light btn-small" onClick={() => act(post(`/api/awareness/campaigns/${c.id}/send`, {}), (r) => tx('{0} sent, {1} without an email address.', String(r.sent), String(r.noEmail)))}>{tx('Send')}</button>}
              <ExportButton label={tx('Download list')} path={`/api/awareness/campaigns/${c.id}/download`} body={{}} className="btn btn-light btn-small" />
              {c.status !== 'Closed' && <button className="btn btn-light btn-small" onClick={() => act(post(`/api/awareness/campaigns/${c.id}/close`, {}), () => tx('Closed.'))}>{tx('Close')}</button>}</td></tr>)}
        </Table>}
      </>}
      {f.current === 'reports' && reports.data && <Table label="Suspicious things reported" heads={['When', 'What', 'By', 'Details', 'Status', '']}>
        {reports.data.map((r: any) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{tx(r.kind)}{r.isPractice && <div className="pill green">{tx('Practice – well spotted')}</div>}</td><td>{r.reportedBy}</td>
          <td className="small">{r.details}{r.ticketNumber && <div>{tx('Ticket')} {r.ticketNumber}</div>}{r.outcome && <div className="muted">{r.outcome}</div>}</td><td>{tx(r.status)}</td>
          <td>{r.status !== 'Closed' && <button className="btn btn-light btn-small" onClick={() => f.setForm(checkForm(r))}>{tx('Check')}</button>}</td></tr>)}
      </Table>}
      {f.current === 'alerts' && <>
        <p>{tx('Someone opening far more records or exporting far more than usual may mean a stolen password. Check with them, then close the alert.')}</p>
        <div className="row"><button className="btn" onClick={() => act(post('/api/awareness/alerts/scan', {}), (r) => tx('{0} new alerts.', String(r.added)))}>{tx('Check now')}</button></div>
        {alerts.data && <Table label="Unusual activity" heads={['When', 'Person', 'What', 'Count', 'Status', '']}>
          {alerts.data.map((a: any) => <tr key={a.id}><td>{nzDateTime(a.at)}</td><td>{a.userName}</td><td>{tx(a.kind)}<div className="small muted">{a.detail}</div></td><td>{a.count}</td><td>{tx(a.status)}{a.note && <div className="small muted">{a.note}</div>}</td>
            <td>{a.status === 'Open' && <button className="btn btn-light btn-small" onClick={() => f.setForm(alertForm(a))}>{tx('Close alert')}</button>}</td></tr>)}
        </Table>}
      </>}
      {f.current === 'settings' && settings.data && <section className="card stack">
        <p>{tx('Lessons repeat every {0} months. Unusual activity: {1}.', String(settings.data.refreshMonths), tx(settings.data.alertsOn ? 'watched' : 'not watched'))}</p>
        <p className="small muted">{tx('Last checked')}: {nzDateTime(settings.data.lastScan)}</p>
        <div className="row"><button className="btn" onClick={() => f.setForm(settingsForm(settings.data))}>{tx('Change settings')}</button></div>
      </section>}
      {lesson && <QuizModal url={`/api/awareness/lessons/${lesson}`} onClose={() => { setLesson(null); setTick((n) => n + 1); }} onDone={() => undefined} />}
      {f.modal}
    </div>
  );
}

// ---------------- Training ----------------

/** Questions typed one per line: question | right answer | wrong answer | wrong answer. */
const parseQuestions = (text: string) => text.split('\n').map((l) => l.split('|').map((x) => x.trim())).filter((p) => p.length >= 3 && p[0]).map((p) => ({ text: p[0], choices: p.slice(1), answer: 0 }));
const questionsText = (qs: { text: string; choices: string[]; answer: number }[]) => qs.map((q) => [q.text, q.choices[q.answer], ...q.choices.filter((_, i) => i !== q.answer)].join(' | ')).join('\n');

function CourseModal({ course, onClose, onSaved }: { course: any | null; onClose: () => void; onSaved: () => void }) {
  const [v, setV] = useState({ code: course?.code ?? '', title: course?.title ?? '', summary: course?.summary ?? '', body: course?.body ?? '', questions: course ? questionsText(course.questions) : '', roles: course?.roles ?? '', refreshMonths: String(course?.refreshMonths ?? 12), active: course?.active ?? true });
  const [error, setError] = useState<string | null>(null);
  const set = (k: string, x: unknown) => setV((o) => ({ ...o, [k]: x }));
  const save = async () => {
    setError(null);
    try { await post('/api/training/admin/courses', { id: course?.id ?? null, code: v.code, title: v.title, summary: v.summary, body: v.body, questions: parseQuestions(v.questions), roles: v.roles || null, refreshMonths: Number(v.refreshMonths), active: v.active }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={course ? tx('Change course') : tx('New course')} onClose={onClose} wide>
      <div className="form-grid">
        <label>{tx('Code')}<input value={v.code} maxLength={20} onChange={(e) => set('code', e.target.value)} /></label>
        <label>{tx('Title')}<input value={v.title} maxLength={120} onChange={(e) => set('title', e.target.value)} /></label>
        <label>{tx('Summary')}<input value={v.summary} maxLength={300} onChange={(e) => set('summary', e.target.value)} /></label>
        <label>{tx('Roles that must do it (comma separated, blank for everyone)')}<input value={v.roles} onChange={(e) => set('roles', e.target.value)} /></label>
        <label>{tx('Repeat every (months, 0 = once)')}<input type="number" value={v.refreshMonths} onChange={(e) => set('refreshMonths', e.target.value)} /></label>
        <label className="check"><input type="checkbox" checked={v.active} onChange={(e) => set('active', e.target.checked)} />{tx('In use')}</label>
      </div>
      <label>{tx('Course text (a blank line starts a new paragraph)')}<textarea rows={8} maxLength={20000} value={v.body} onChange={(e) => set('body', e.target.value)} /></label>
      <label>{tx('Questions – one per line: question | right answer | wrong answer | wrong answer')}<textarea rows={5} maxLength={10000} value={v.questions} onChange={(e) => set('questions', e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

export function Training() {
  const { can } = useSession();
  const manage = can(Perm.LmsManage);
  const f = useFrame('mine', [['mine', 'My training'], ...(manage ? [['courses', 'Courses'], ['matrix', 'Who has done what']] as [string, string][] : [])]);
  const [tick, setTick] = useState(0);
  const t = f.tick + tick;
  const mine = useLoad<any>(f.current === 'mine' ? '/api/training/courses' : null, t);
  const courses = useLoad<any[]>(f.current === 'courses' ? '/api/training/admin/courses' : null, t);
  const matrix = useLoad<any[]>(f.current === 'matrix' ? '/api/training/admin/matrix' : null, t);
  const [open, setOpen] = useState<string | null>(null);
  const [edit, setEdit] = useState<any | null | undefined>(undefined);
  const [msg, setMsg] = useState<string | null>(null);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Training')}</h1><p className="muted">{tx('Short courses with a few questions at the end. Your manager sees what is done and what is due.')}</p></div>
      {f.head}{f.note}
      {msg && <div className="notice" role="status">{msg}</div>}
      {f.current === 'mine' && mine.data && (mine.data.courses.length === 0 ? <p>{tx('No courses for you yet.')}</p> : <Table label="My courses" heads={['Course', 'Passed', 'Due', '']}>
        {mine.data.courses.map((c: any) => <tr key={c.id}><td>{c.title}<div className="small muted">{c.summary}</div></td><td>{c.passed ? dayOf(c.passed) : '–'}</td>
          <td>{c.overdue ? <span className="pill red">{tx(c.passed ? 'Due again' : 'To do')}</span> : dayOf(c.due)}</td>
          <td><button className="btn btn-light btn-small" onClick={() => setOpen(c.id)}>{tx(c.overdue ? 'Start' : 'Do again')}</button></td></tr>)}
      </Table>)}
      {f.current === 'courses' && <>
        <div className="row"><button className="btn" onClick={() => setEdit(null)}>{tx('New course')}</button>
          <button className="btn btn-light" onClick={async () => { const r: any = await post('/api/training/admin/starter', {}); setMsg(tx('{0} starter courses added.', String(r.added))); setTick((n) => n + 1); }}>{tx('Add starter courses')}</button></div>
        {courses.data && <Table label="Courses" heads={['Code', 'Course', 'Roles', 'Repeat', 'In use', '']}>
          {courses.data.map((c: any) => <tr key={c.id}><td>{c.code}</td><td>{c.title}</td><td>{c.roles || tx('Everyone')}</td><td>{c.refreshMonths ? tx('{0} months', String(c.refreshMonths)) : tx('Once')}</td><td>{pill(c.active, 'Yes', 'No')}</td>
            <td><button className="btn btn-light btn-small" onClick={() => setEdit(c)}>{tx('Change')}</button></td></tr>)}
        </Table>}
      </>}
      {f.current === 'matrix' && matrix.data && <Table label="Training by person" heads={['Person', 'Done', 'Still to do']}>
        {matrix.data.map((p: any) => <tr key={p.userName}><td>{p.displayName}</td><td>{p.done} / {p.required}</td><td>{p.overdue.length ? p.overdue.join(', ') : pill(true, 'All done', '')}</td></tr>)}
      </Table>}
      {open && <QuizModal url={`/api/training/courses/${open}`} onClose={() => { setOpen(null); setTick((n) => n + 1); }} onDone={() => undefined} />}
      {edit !== undefined && <CourseModal course={edit} onClose={() => setEdit(undefined)} onSaved={() => { setEdit(undefined); setTick((n) => n + 1); }} />}
      {f.modal}
    </div>
  );
}

// ---------------- Helpdesk ----------------

const priorityPill = (p: string) => <span className={`pill ${p === 'Urgent' || p === 'High' ? 'red' : p === 'Normal' ? 'amber' : ''}`}>{tx(p)}</span>;

function TicketModal({ id, work, onClose }: { id: string; work: boolean; onClose: () => void }) {
  const [tick, setTick] = useState(0);
  const d = useLoad<any>(`/api/helpdesk/tickets/${id}`, tick);
  const staff = useLoad<any[]>(work ? '/api/helpdesk/staff' : null, 0);
  const [note, setNote] = useState('');
  const [internal, setInternal] = useState(false);
  const [upd, setUpd] = useState<any | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (d.data) setUpd({ status: d.data.status, priority: d.data.priority, assignedTo: d.data.assignedTo ?? '', resolution: d.data.resolution ?? '' }); }, [d.data]);
  const run = async (p: Promise<unknown>) => { setError(null); try { await p; setTick((n) => n + 1); setNote(''); } catch (e) { setError(errText(e)); } };
  const t = d.data;
  return (
    <Modal title={t ? `${t.number} – ${t.subject}` : tx('Loading…')} onClose={onClose} wide>
      {t && <div className="stack">
        <p>{tx(t.category)} · {priorityPill(t.priority)} · {tx(t.status)} · {tx('raised by {0}', t.raisedBy)} {nzDateTime(t.createdAt)} · {tx('due')} {nzDateTime(t.dueAt)}</p>
        <p className="pre-wrap">{t.details}</p>
        {t.supportInfo && <p className="small muted">{t.supportInfo}</p>}
        {t.resolution && <div className="notice" role="status">{t.resolution}</div>}
        <Table label="Ticket notes" heads={['When', 'Who', 'Note']}>
          {t.notes.map((n: any) => <tr key={n.at + n.by}><td>{nzDateTime(n.at)}</td><td>{n.by}{n.internal && <div className="pill">{tx('IT only')}</div>}</td><td>{n.text}</td></tr>)}
        </Table>
        <label>{tx('Add a note')}<textarea rows={2} maxLength={2000} value={note} onChange={(e) => setNote(e.target.value)} /></label>
        <div className="row">{work && <label className="check"><input type="checkbox" checked={internal} onChange={(e) => setInternal(e.target.checked)} />{tx('IT only')}</label>}
          <button className="btn btn-light" disabled={!note.trim()} onClick={() => run(post(`/api/helpdesk/tickets/${id}/notes`, { text: note, internal }))}>{tx('Add note')}</button></div>
        {work && upd && <div className="form-grid">
          <label>{tx('Status')}<select value={upd.status} onChange={(e) => setUpd({ ...upd, status: e.target.value })}>{opt(['New', 'InProgress', 'Waiting', 'Resolved', 'Closed']).map(([k]) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
          <label>{tx('Priority')}<select value={upd.priority} onChange={(e) => setUpd({ ...upd, priority: e.target.value })}>{opt(['Low', 'Normal', 'High', 'Urgent']).map(([k]) => <option key={k} value={k}>{tx(k)}</option>)}</select></label>
          <label>{tx('Assigned to')}<select value={upd.assignedTo} onChange={(e) => setUpd({ ...upd, assignedTo: e.target.value })}><option value="">{tx('Nobody yet')}</option>{staff.data?.map((s: any) => <option key={s.userName} value={s.userName}>{s.displayName}</option>)}</select></label>
          <label>{tx('Resolution')}<input value={upd.resolution} maxLength={1000} onChange={(e) => setUpd({ ...upd, resolution: e.target.value })} /></label>
          <button className="btn" onClick={() => run(api(`/api/helpdesk/tickets/${id}`, { method: 'PUT', body: { ...upd, assignedTo: upd.assignedTo || null, resolution: upd.resolution || null } }))}>{tx('Save ticket')}</button>
        </div>}
      </div>}
      {(error || d.error) && <div className="error" role="alert">{error ?? d.error}</div>}
      <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

export function Helpdesk() {
  const { can } = useSession();
  const work = can(Perm.HdWork);
  const f = useFrame('mine', [['mine', 'My tickets'], ...(work ? [['all', 'All open tickets'], ['summary', 'Summary']] as [string, string][] : [])]);
  const list = useLoad<any[]>(f.current === 'summary' ? null : `/api/helpdesk/tickets?all=${f.current === 'all'}&open=${f.current === 'all'}`, f.tick);
  const summary = useLoad<any>(f.current === 'summary' ? '/api/helpdesk/summary' : null, f.tick);
  const [open, setOpen] = useState<string | null>(null);
  const fields: Field[] = [{ k: 'subject', label: 'What is the problem?' }, { k: 'details', label: 'Details (what you were doing, any message shown)', type: 'textarea' },
    { k: 'category', label: 'Kind', type: 'select', options: [['Fault', 'Something is not working'], ['Access', 'I need access'], ['Question', 'A question'], ['Request', 'A request'], ['Security', 'Security worry']] },
    { k: 'priority', label: 'How urgent?', type: 'select', options: [['Normal', 'Normal'], ['Low', 'Low'], ['High', 'High – stops my work'], ['Urgent', 'Urgent – affects patients now']] }];
  const raise: Form = { title: tx('Ask IT for help'), button: 'Send', fields, send: (v) => post('/api/helpdesk/tickets', { subject: v.subject, details: v.details, category: v.category, priority: v.priority, supportInfo: `${navigator.userAgent} · ${window.location.pathname}` }) };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('IT helpdesk')}</h1><p className="muted">{tx('Ask for help, see progress and add notes. Urgent tickets are due within 2 hours, high within 8.')}</p></div>
      {f.head}{f.note}
      <div className="row"><button className="btn" onClick={() => f.setForm(raise)}>{tx('Ask IT for help')}</button></div>
      {f.current !== 'summary' && list.data && (list.data.length === 0 ? <p>{tx('No tickets.')}</p> : <Table label="Helpdesk tickets" heads={['Ticket', 'Subject', 'Kind', 'Priority', 'Status', 'Raised by', 'Due', '']}>
        {list.data.map((t: any) => <tr key={t.id}><td>{t.number}</td><td>{t.subject}</td><td>{tx(t.category)}</td><td>{priorityPill(t.priority)}</td><td>{tx(t.status)}</td><td>{t.raisedBy}</td><td>{nzDateTime(t.dueAt)}</td>
          <td><button className="btn btn-light btn-small" onClick={() => setOpen(t.id)}>{tx('Open')}</button></td></tr>)}
      </Table>)}
      {f.current === 'summary' && summary.data && <div className="tiles">
        {([['open', 'Open'], ['late', 'Past due'], ['urgent', 'High or urgent'], ['security', 'Security'], ['resolved30', 'Resolved in 30 days']] as [string, string][]).map(([k, l]) => <div key={k} className="tile"><span className="big">{summary.data[k]}</span>{tx(l)}</div>)}
        <div className="tile"><span className="big">{summary.data.onTime30}%</span>{tx('Resolved on time')}</div>
      </div>}
      {open && <TicketModal id={open} work={work} onClose={() => setOpen(null)} />}
      {f.modal}
    </div>
  );
}

// ---------------- Data migration ----------------

export function Migration() {
  const [tick, setTick] = useState(0);
  const d = useLoad<any[]>('/api/migration/batches', tick);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const run = async (p: Promise<unknown>, done: (r: any) => string) => { setError(null); setMsg(null); try { setMsg(done(await p)); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Data migration')}</h1><p className="muted">{tx('Bring patients across from an old system: download the template, fill it from the old system, check it, then import. Nothing is added until you press Import, and an import can be undone for 30 days.')}</p></div>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice" role="status">{msg}</div>}
      <section className="card stack">
        <div className="row"><a className="btn btn-light" href="/api/migration/template" download>{tx('Download the patient template')}</a>
          <label>{tx('Check a patient file (CSV)')}<input type="file" accept=".csv,.txt" onChange={async (e) => { const file = e.target.files?.[0]; e.target.value = ''; if (file) await run(post('/api/migration/check', { fileName: file.name, text: await fileToText(file) }), (r) => tx('{0} rows: {1} ready, {2} already here, {3} with problems.', String(r.rows), String(r.ready), String(r.duplicates), String(r.errors))); }} /></label></div>
      </section>
      {d.data && <Table label="Migration batches" heads={['File', 'Checked', 'Status', 'Rows', 'Ready', 'Already here', 'Problems', '']}>
        {d.data.map((b: any) => <tr key={b.id}><td>{b.fileName}</td><td>{nzDateTime(b.checkedAt)}<div className="small muted">{b.checkedBy}</div></td><td>{tx(b.status)}{b.imported ? ` (${b.imported})` : ''}</td><td>{b.rows}</td><td>{b.ready}</td><td>{b.duplicates}</td>
          <td className="small">{b.errors}{b.problems.slice(0, 5).map((p: string) => <div key={p}>{p}</div>)}</td>
          <td>{b.status === 'Checked' && b.ready > 0 && <button className="btn btn-small" onClick={() => run(post(`/api/migration/batches/${b.id}/import`, {}), (r) => tx('{0} patients imported.', String(r.imported)))}>{tx('Import')}</button>}
            {b.status === 'Imported' && <button className="btn btn-light btn-small" onClick={() => run(post(`/api/migration/batches/${b.id}/undo`, {}), (r) => tx('{0} removed, {1} kept because they have been used since.', String(r.removed), String(r.kept)))}>{tx('Undo import')}</button>}</td></tr>)}
      </Table>}
    </div>
  );
}

// ---------------- Finance, HR and payroll links ----------------

const systems: [string, string][] = [['Oracle', 'Oracle Fusion'], ['Sap', 'SAP S/4HANA'], ['Workday', 'Workday'], ['Generic', 'Other (plain CSV)']];
const erpLabels: [string, string][] = [['company', 'Company / business unit code'], ['currency', 'Currency'], ['receivablesAccount', 'Receivables account'], ['salesAccount', 'Sales account'], ['taxAccount', 'Tax (GST) account'], ['bankAccount', 'Bank account'], ['costCentre', 'Cost centre'], ['journalSource', 'Journal source'], ['timeCode', 'Time type code']];

export function Erp() {
  const { can } = useSession();
  const manage = can(Perm.ErpManage);
  const f = useFrame('files', [['files', 'Files'], ['settings', 'Settings']]);
  const s = useLoad<any>('/api/erp/settings', f.tick);
  const ex = useLoad<any[]>('/api/erp/exports', f.tick);
  const [from, setFrom] = useState(isoDaysAgo(30));
  const [to, setTo] = useState(isoToday());
  const settingsForm = (x: any): Form => ({
    title: tx('Finance and payroll settings'), button: 'Save',
    fields: [{ k: 'system', label: 'System', type: 'select', options: systems, initial: x.system },
      ...erpLabels.map(([k, label]) => ({ k, label, initial: x[k] ?? '' }))],
    send: (v) => api('/api/erp/settings', { method: 'PUT', body: v }),
  });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Finance, HR and payroll links')}</h1><p className="muted">{tx('Journal files for the general ledger and worked-hours files for payroll, laid out for Oracle, SAP or Workday. Xero stays on its own link.')}</p></div>
      {f.head}{f.note}
      {f.current === 'files' && <section className="card stack">
        {s.data && <p>{tx('Files are made for {0}.', systems.find(([k]) => k === s.data.system)?.[1] ?? s.data.system)} {s.data.company && `(${s.data.company})`}</p>}
        <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label></div>
        <div className="row"><ExportButton label={tx('Download journal (invoices and payments)')} path="/api/erp/journal" body={{ from, to }} />
          <ExportButton label={tx('Download worked hours for payroll')} path="/api/erp/time" body={{ from, to }} /></div>
        {ex.data && <Table label="Files made" heads={['When', 'Kind', 'System', 'Period', 'Lines', 'Total', 'By']}>
          {ex.data.map((e: any) => <tr key={e.id}><td>{nzDateTime(e.createdAt)}</td><td>{tx(e.kind)}</td><td>{e.system}</td><td>{day(e.fromDay)} – {day(e.toDay)}</td><td>{e.lines}</td><td>{e.total}</td><td>{e.createdBy}</td></tr>)}
        </Table>}
      </section>}
      {f.current === 'settings' && s.data && <section className="card stack">
        <Table label="Finance settings" heads={['Setting', 'Value']}>
          <tr><td>{tx('System')}</td><td>{tx(systems.find(([k]) => k === s.data.system)?.[1] ?? s.data.system)}</td></tr>
          {erpLabels.map(([k, label]) => <tr key={k}><td>{tx(label)}</td><td>{s.data[k] || '–'}</td></tr>)}
          <tr><td>{tx('Last changed')}</td><td>{nzDateTime(s.data.updatedAt)}</td></tr>
        </Table>
        {manage && <div className="row"><button className="btn" onClick={() => f.setForm(settingsForm(s.data))}>{tx('Change settings')}</button></div>}
      </section>}
      {f.modal}
    </div>
  );
}
