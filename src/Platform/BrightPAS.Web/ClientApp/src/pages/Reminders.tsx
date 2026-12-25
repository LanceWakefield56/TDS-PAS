// Reminders to patients: what was sent, what failed and the replies.
import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, errText, formatDate, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import { tx } from '../i18n';

export const msgStatusClass = (s: string) =>
  s === 'Sent' || s === 'Delivered' ? 'green' : s === 'Failed' ? 'red' : s === 'Suppressed' ? 'amber' : s === 'Queued' || s === 'Sending' ? 'blue' : '';
const kindLabel: Record<string, string> = {
  BookingConfirmation: 'Booking confirmation', DayBeforeReminder: 'Day-before reminder', FormLink: 'Questionnaire link', PortalLink: 'Patient portal link', FollowUpCheckIn: 'Follow-up check-in',
  ReplyConfirmed: 'Reply: confirmed', ReplyCancelRequested: 'Reply: cannot come', OptOutConfirmed: 'Opt-out confirmation', Test: 'Test',
};
export const kindName = (k: string) => kindLabel[k] ?? k;

export default function Reminders() {
  const { can, writable } = useSession();
  const manage = can(Perm.RemindersManage);
  const [params] = useSearchParams();
  const wanted = params.get('tab');
  const [tab, setTab] = useState<'replies' | 'outbox' | 'templates' | 'settings'>(manage && (wanted === 'settings' || wanted === 'templates') ? wanted : wanted === 'outbox' ? 'outbox' : 'replies');
  const [status, setStatus] = useState<{ problems: string[]; counts: { newReplies: number; failed: number; queued: number } } | null>(null);
  const loadStatus = useCallback(() => api('/api/reminders/status').then(setStatus).catch(() => {}), []);
  useEffect(() => { loadStatus(); }, [loadStatus]);
  const tabs: [typeof tab, string, number?][] = [
    ['replies', 'Replies', status?.counts.newReplies], ['outbox', 'Messages sent', status?.counts.failed],
    ...(manage ? [['templates', 'Message wording'] as [typeof tab, string], ['settings', 'Settings & vendors'] as [typeof tab, string]] : []),
  ];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('SMS & email reminders')}</h1><p className="muted">{tx('Booking confirmations, next-day reminders, questionnaire links and patients\' text replies.')}</p></div>
      {!writable('reminders') && <p className="warn-box">{tx('Reminders are read-only because of a licence problem. No messages are being sent.')}</p>}
      {status && status.problems.length > 0 && <div className="warn-box"><strong>{tx('Check before relying on reminders:')}</strong><ul>{status.problems.map((p) => <li key={p}>{p}</li>)}</ul></div>}
      <section className="card">
        <div className="tabs" role="tablist">{tabs.map(([k, t, n]) => <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{t}{n ? <span className="count">{n}</span> : null}</button>)}</div>
        {tab === 'replies' && <Replies onChange={loadStatus} />}
        {tab === 'outbox' && <Outbox onChange={loadStatus} />}
        {tab === 'templates' && <Templates />}
        {tab === 'settings' && <Settings onChange={loadStatus} />}
      </section>
    </div>
  );
}

function Replies({ onChange }: { onChange: () => void }) {
  const [view, setView] = useState('new');
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => api<any[]>(`/api/reminders/replies?view=${view}`).then(setRows).catch((e) => setError(errText(e))), [view]);
  useEffect(() => { load(); }, [load]);
  const done = async (id: string) => {
    const note = window.prompt('What did you do? (optional note)') ?? undefined;
    try { await api(`/api/reminders/replies/${id}/handled`, { body: { note } }); await load(); onChange(); } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      <div className="chips">{[['new', 'Needs action'], ['all', 'All replies']].map(([k, t]) => <button key={k} className={`chip ${view === k ? 'on' : ''}`} onClick={() => setView(k)}>{t}</button>)}</div>
      {error && <p className="error">{error}</p>}
      {rows?.length === 0 && <p className="muted">{view === 'new' ? tx('No replies need action.') : tx('No replies yet.')}</p>}
      {rows && rows.length > 0 && (
        <table className="results compact"><thead><tr><th>{tx('Received')}</th><th>{tx('From')}</th><th>{tx('Message')}</th><th>{tx('What happened')}</th><th></th></tr></thead>
          <tbody>{rows.map((r) => (
            <tr key={r.id}>
              <td data-label="Received" className="time">{nzDateTime(r.receivedAt)}</td>
              <td data-label="From">{r.patientId ? <Link to={`/patients/${r.patientId}`}><strong>{r.patientName}</strong></Link> : <span className="muted">{tx('Unknown sender')}</span>}<div className="muted small">{r.from}</div></td>
              <td data-label="Message">“{r.body}” <span className="pill">{r.meaning}</span></td>
              <td data-label="What happened">{r.actionTaken}{r.note && <div className="muted small">{tx('Note:')}{' '}{r.note} ({r.handledBy})</div>}</td>
              <td className="actions">{r.status === 'New' ? <button className="btn btn-light btn-small" onClick={() => done(r.id)}>{tx('Mark done')}</button> : <span className="pill green">{tx('Done')}</span>}</td>
            </tr>))}</tbody></table>
      )}
    </div>
  );
}

export function MessageTable({ rows, onRetry, onCancel, showPatient = true }: { rows: any[]; onRetry?: (id: string) => void; onCancel?: (id: string) => void; showPatient?: boolean }) {
  return (
    <table className="results compact"><thead><tr><th>{tx('Created')}</th>{showPatient && <th>{tx('Patient')}</th>}<th>{tx('Message')}</th><th>{tx('To')}</th><th>{tx('Status')}</th><th></th></tr></thead>
      <tbody>{rows.map((m) => (
        <tr key={m.id}>
          <td data-label="Created" className="time">{nzDateTime(m.createdAt)}</td>
          {showPatient && <td data-label="Patient">{m.patientId ? <Link to={`/patients/${m.patientId}`}>{m.patientName}</Link> : m.patientName}</td>}
          <td data-label="Message"><strong>{kindName(m.kind)}</strong> · {m.channel === 'Sms' ? tx('SMS') : tx('Email')}{m.appointmentDate && <>{' '}{tx('· for')}{' '}{formatDate(m.appointmentDate)}</>}
            <details><summary className="small">{tx('Show text')}</summary>{m.subject && <p className="small"><b>{m.subject}</b></p>}<p className="small pre">{m.body}</p></details></td>
          <td data-label="To" className="small">{m.address}</td>
          <td data-label="Status"><span className={`pill ${msgStatusClass(m.status)}`}>{m.status}</span>{m.lastError && <div className="small warn-text">{m.lastError}</div>}
            {m.sentAt && <div className="muted small">{tx('Sent')}{' '}{nzDateTime(m.sentAt)}{m.provider ? tx(' via {0}', m.provider) : ''}</div>}</td>
          <td className="actions">
            {onRetry && (m.status === 'Failed' || m.status === 'Suppressed') && <button className="btn-link" onClick={() => onRetry(m.id)}>{tx('Retry')}</button>}
            {onCancel && m.status === 'Queued' && <button className="btn-link danger" onClick={() => onCancel(m.id)}>{tx('Cancel')}</button>}
          </td>
        </tr>))}</tbody></table>
  );
}

function Outbox({ onChange }: { onChange: () => void }) {
  const [filter, setFilter] = useState('');
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => api<any[]>(`/api/reminders/messages${filter ? `?status=${filter}` : ''}`).then(setRows).catch((e) => setError(errText(e))), [filter]);
  useEffect(() => { load(); }, [load]);
  const act = async (id: string, what: 'retry' | 'cancel') => {
    setError(null);
    try { await api(`/api/reminders/messages/${id}/${what}`, { body: {} }); await load(); onChange(); } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      <div className="chips">{[['', 'All'], ['Queued', 'Waiting'], ['Failed', 'Failed'], ['Suppressed', 'Held (not sent)'], ['Sent', 'Sent']].map(([k, t]) =>
        <button key={k} className={`chip ${filter === k ? 'on' : ''}`} onClick={() => setFilter(k)}>{t}</button>)}</div>
      {error && <p className="error">{error}</p>}
      {rows?.length === 0 && <p className="muted">{tx('No messages.')}</p>}
      {rows && rows.length > 0 && <MessageTable rows={rows} onRetry={(id) => act(id, 'retry')} onCancel={(id) => act(id, 'cancel')} />}
    </div>
  );
}

function Templates() {
  const [data, setData] = useState<{ templates: any[]; placeholders: string[] } | null>(null);
  const [edit, setEdit] = useState<any | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = () => api('/api/reminders/templates').then(setData).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  const save = async () => {
    setError(null);
    try { await api('/api/reminders/templates', { method: 'PUT', body: edit }); setEdit(null); await load(); } catch (e) { setError(errText(e)); }
  };
  if (!data) return error ? <p className="error">{error}</p> : <p className="muted">{tx('Loading…')}</p>;
  return (
    <div className="stack">
      <p className="hint">{tx('Keep texts short and free of clinical detail (no procedure names). Placeholders:')}{' '}{data.placeholders.join(' ')}{tx('. Te reo Māori versions (language “mi”) are used for patients who prefer te reo – have them written or checked by a fluent speaker before switching them on.')}</p>
      {error && <p className="error">{error}</p>}
      {edit && (
        <Modal title={<>{kindName(edit.kind)} · {edit.channel === 'Sms' ? tx('SMS') : tx('Email')} · {edit.language === 'mi' ? tx('te reo Māori') : tx('English')}</>} onClose={() => setEdit(null)}>
          {edit.channel === 'Email' && <label>{tx('Subject')}<input value={edit.subject ?? ''} onChange={(e) => setEdit({ ...edit, subject: e.target.value })} /></label>}
          <label>{tx('Text')}<textarea rows={edit.channel === 'Sms' ? 4 : 10} value={edit.body} onChange={(e) => setEdit({ ...edit, body: e.target.value })} /></label>
          {edit.channel === 'Sms' && <p className="hint">{edit.body.length}{' '}{tx('characters (about')}{' '}{Math.max(1, Math.ceil(edit.body.length / 153))}{' '}{tx('SMS part')}{edit.body.length > 160 ? 's' : ''}{' '}{tx('before placeholders are filled in).')}</p>}
          <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('In use')}</label>
          <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
        </Modal>
      )}
      <table className="results compact"><thead><tr><th>{tx('Message')}</th><th>{tx('Channel')}</th><th>{tx('Language')}</th><th>{tx('Text')}</th><th></th></tr></thead>
        <tbody>{data.templates.map((t) => (
          <tr key={t.id}><td>{kindName(t.kind)}</td><td>{t.channel === 'Sms' ? tx('SMS') : tx('Email')}</td><td>{t.language}</td>
            <td className="small">{t.subject && <b>{t.subject}<br /></b>}{t.body.length > 140 ? t.body.slice(0, 140) + '…' : t.body} {!t.isActive && <span className="pill">{tx('Off')}</span>}</td>
            <td className="actions"><button className="btn-link" onClick={() => setEdit({ ...t })}>{tx('Edit')}</button>
              {t.language === 'en' && !data.templates.some((x) => x.kind === t.kind && x.channel === t.channel && x.language === 'mi') &&
                <button className="btn-link" onClick={() => setEdit({ ...t, id: undefined, language: 'mi', isActive: false })}>{tx('Add te reo')}</button>}</td></tr>))}</tbody></table>
    </div>
  );
}

function Settings({ onChange }: { onChange: () => void }) {
  const [s, setS] = useState<any | null>(null);
  const [secrets, setSecrets] = useState({ modicaPassword: '', genericAuthValue: '', smtpPassword: '' });
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState<string | null>(null);
  const [test, setTest] = useState({ channel: 'Sms', to: '' });
  const [reply, setReply] = useState({ from: '', body: 'YES' });
  const load = () => api('/api/reminders/settings').then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  if (!s) return error ? <p className="error">{error}</p> : <p className="muted">{tx('Loading…')}</p>;
  const set = (k: string, v: unknown) => setS({ ...s, [k]: v });
  const save = async () => {
    setError(null); setSaved(null);
    try {
      const t = (v: string) => (v.length === 5 ? `${v}:00` : v);
      await api('/api/reminders/settings', { method: 'PUT', body: { ...s, ...secrets, quietStart: t(s.quietStart), quietEnd: t(s.quietEnd) } });
      setSecrets({ modicaPassword: '', genericAuthValue: '', smtpPassword: '' }); setSaved(tx('Settings saved.')); await load(); onChange();
    } catch (e) { setError(errText(e)); }
  };
  const sendTest = async () => {
    setError(null); setSaved(null);
    try { const r = await api<any>('/api/reminders/test', { body: test }); setSaved(tx('Test {0}{1}{2}.', r.status, r.lastError ? ': ' + r.lastError : '', r.provider ? ` (via ${r.provider})` : '')); }
    catch (e) { setError(errText(e)); }
  };
  const simulate = async () => {
    setError(null); setSaved(null);
    try { const r = await api<any>('/api/reminders/simulate-reply', { body: reply }); setSaved(tx('Reply understood as {0}: {1}', r.meaning, r.actionTaken)); onChange(); }
    catch (e) { setError(errText(e)); }
  };
  const rotate = async () => { if (!window.confirm(tx('Make a new secret callback key? You must then update the callback addresses in your SMS vendor’s settings.'))) return; await api('/api/reminders/settings/rotate-callback-key', { body: {} }); await load(); };
  const secretField = (label: string, key: keyof typeof secrets, isSet: boolean) => (
    <label>{label}<input type="password" autoComplete="new-password" placeholder={isSet ? tx('Saved – type to replace') : tx('Not set')} value={secrets[key]} onChange={(e) => setSecrets({ ...secrets, [key]: e.target.value })} /></label>
  );
  return (
    <div className="stack">
      {error && <p className="error">{error}</p>}
      {saved && <p className="notice">{saved}</p>}
      <h3>{tx('What to send')}</h3>
      <div className="form-grid">
        <label className="check"><input type="checkbox" checked={s.sendBookingConfirmation} onChange={(e) => set('sendBookingConfirmation', e.target.checked)} />{' '}{tx('Confirmation when a booking is made')}</label>
        <label className="check"><input type="checkbox" checked={s.sendDayBeforeReminder} onChange={(e) => set('sendDayBeforeReminder', e.target.checked)} />{' '}{tx('Reminder the day before')}</label>
        <label className="check"><input type="checkbox" checked={s.sendEmailCopies} onChange={(e) => set('sendEmailCopies', e.target.checked)} />{' '}{tx('Also email patients who have an email address')}</label>
        <label>{tx('Send next-day reminders from (hour, 24-h)')}<input type="number" min={6} max={19} value={s.dayBeforeHour} onChange={(e) => set('dayBeforeHour', Number(e.target.value))} /></label>
        <label>{tx('Arrival time = planned start minus (minutes)')}<input type="number" min={0} max={240} value={s.arrivalLeadMinutes} onChange={(e) => set('arrivalLeadMinutes', Number(e.target.value))} /></label>
        <label>{tx('No automatic messages from')}<input type="time" value={s.quietStart} onChange={(e) => set('quietStart', e.target.value)} /></label>
        <label>{tx('… until')}<input type="time" value={s.quietEnd} onChange={(e) => set('quietEnd', e.target.value)} /></label>
        <label>{tx('Clinic name in messages')}<input value={s.clinicName} onChange={(e) => set('clinicName', e.target.value)} /></label>
        <label>{tx('Clinic phone in messages')}<input value={s.clinicPhone ?? ''} onChange={(e) => set('clinicPhone', e.target.value)} /></label>
      </div>

      <h3>{tx('SMS vendor')}</h3>
      <label>{tx('Send text messages with')}
        <select value={s.smsProvider} onChange={(e) => set('smsProvider', e.target.value)}>
          <option value="Modica">{tx('Modica (recommended – NZ)')}</option>
          <option value="GenericHttp">{tx('Another SMS vendor (HTTP API)')}</option>
          <option value="TestOutbox">{tx('Test mode – record only, nothing is sent')}</option>
          <option value="Off">{tx('Off')}</option>
        </select></label>
      {s.smsProvider === 'Modica' && (
        <div className="form-grid">
          <label>{tx('Modica application name')}<input value={s.modicaApplication ?? ''} onChange={(e) => set('modicaApplication', e.target.value)} /></label>
          {secretField('Modica password', 'modicaPassword', s.modicaPasswordSet)}
          <label>{tx('Sender name (mask, optional)')}<input value={s.modicaMask ?? ''} onChange={(e) => set('modicaMask', e.target.value)} /></label>
          <label>{tx('Modica address')}<input value={s.modicaBaseUrl} onChange={(e) => set('modicaBaseUrl', e.target.value)} /></label>
        </div>
      )}
      {s.smsProvider === 'GenericHttp' && (
        <div className="form-grid">
          <label className="span-all">{tx('Vendor address (https://…)')}<input value={s.genericUrl ?? ''} onChange={(e) => set('genericUrl', e.target.value)} /></label>
          <label>{tx('Authentication header name')}<input value={s.genericAuthHeader ?? ''} onChange={(e) => set('genericAuthHeader', e.target.value)} /></label>
          {secretField('Authentication header value', 'genericAuthValue', s.genericAuthValueSet)}
          <label className="span-all">{tx('JSON body (')}{tx('{to}')}, {tx('{message}')}, {tx('{reference}')}{' '}{tx('are filled in)')}<textarea rows={3} value={s.genericBodyTemplate} onChange={(e) => set('genericBodyTemplate', e.target.value)} /></label>
        </div>
      )}
      {(s.smsProvider === 'Modica' || s.smsProvider === 'GenericHttp') && (
        <div className="card subtle stack">
          <p className="small"><strong>{tx('Callback addresses for your SMS vendor')}</strong>{' '}{tx('(so replies and delivery receipts reach BrightPAS). They contain a secret key – treat them like passwords. The vendor must be able to reach this server over HTTPS with a public certificate (through the DMZ reverse proxy).')}</p>
          <div className="copy-box"><code>{s.callbacks.replies}</code><button className="btn btn-light btn-small" onClick={() => navigator.clipboard?.writeText(s.callbacks.replies)}>{tx('Copy')}</button></div>
          <div className="copy-box"><code>{s.callbacks.deliveryReceipts}</code><button className="btn btn-light btn-small" onClick={() => navigator.clipboard?.writeText(s.callbacks.deliveryReceipts)}>{tx('Copy')}</button></div>
          <div><button className="btn btn-light btn-small" onClick={rotate}>{tx('Make a new callback key')}</button></div>
        </div>
      )}

      <h3>{tx('Email')}</h3>
      <label>{tx('Send email with')}
        <select value={s.emailProvider} onChange={(e) => set('emailProvider', e.target.value)}>
          <option value="Smtp">{tx('SMTP server (e.g. Microsoft 365 relay)')}</option>
          <option value="TestOutbox">{tx('Test mode – record only, nothing is sent')}</option>
          <option value="Off">{tx('Off')}</option>
        </select></label>
      {s.emailProvider === 'Smtp' && (
        <div className="form-grid">
          <label>{tx('SMTP server')}<input value={s.smtpHost ?? ''} onChange={(e) => set('smtpHost', e.target.value)} /></label>
          <label>{tx('Port')}<input type="number" value={s.smtpPort} onChange={(e) => set('smtpPort', Number(e.target.value))} /></label>
          <label className="check"><input type="checkbox" checked={s.smtpStartTls} onChange={(e) => set('smtpStartTls', e.target.checked)} />{' '}{tx('Encrypt (STARTTLS)')}</label>
          <label>{tx('User name (blank for an IP-allowed relay)')}<input value={s.smtpUser ?? ''} onChange={(e) => set('smtpUser', e.target.value)} /></label>
          {secretField('Password', 'smtpPassword', s.smtpPasswordSet)}
          <label>{tx('From address')}<input value={s.fromAddress ?? ''} onChange={(e) => set('fromAddress', e.target.value)} /></label>
          <label>{tx('From name')}<input value={s.fromName ?? ''} onChange={(e) => set('fromName', e.target.value)} /></label>
        </div>
      )}
      <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save settings')}</button><span className="muted small">{tx('Last changed')}{' '}{nzDateTime(s.updatedAt)}{' '}{tx('by')}{' '}{s.updatedBy}</span></div>

      <h3>{tx('Try it')}</h3>
      <div className="row">
        <label>{tx('Send a test')}<select value={test.channel} onChange={(e) => setTest({ ...test, channel: e.target.value })}><option value="Sms">{tx('SMS to')}</option><option value="Email">{tx('Email to')}</option></select></label>
        <label className="grow">{tx('Mobile or email')}<input value={test.to} onChange={(e) => setTest({ ...test, to: e.target.value })} /></label>
        <button className="btn btn-light" onClick={sendTest}>{tx('Send test')}</button>
      </div>
      {s.smsProvider === 'TestOutbox' && (
        <div className="row">
          <label>{tx('Pretend a reply from')}<input placeholder="021 123 4567" value={reply.from} onChange={(e) => setReply({ ...reply, from: e.target.value })} /></label>
          <label>{tx('saying')}<input value={reply.body} onChange={(e) => setReply({ ...reply, body: e.target.value })} /></label>
          <button className="btn btn-light" onClick={simulate}>{tx('Simulate reply')}</button>
        </div>
      )}
    </div>
  );
}
