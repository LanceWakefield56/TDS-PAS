import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { fileToBase64, formatDate, nzDateTime } from '../api';
import { orgCurrency, tx, uiLocale } from '../i18n';

async function post(path: string, body: unknown) {
  const res = await fetch(path, { method: 'POST', credentials: 'omit', headers: { 'X-BrightPAS-Request': '1', 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  const t = await res.text(); const data = t ? JSON.parse(t) : null;
  if (!res.ok) throw new Error(data?.errors?.join(' ') ?? (res.status === 404 ? 'This link is not valid. Please phone Tasman Day Surgery.' : res.status === 429 ? 'Too many tries – wait a minute.' : 'Something went wrong. Please try again.'));
  return data;
}

/** Patient portal (no account): the secret link plus the patient's date of birth. Nothing is kept in the browser. */
export default function MyPortal() {
  const { token } = useParams();
  const [dob, setDob] = useState('');
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [req, setReq] = useState({ kind: 'Question', bookingId: '', message: '' });
  const [busy, setBusy] = useState(false);
  const [slots, setSlots] = useState<any[] | null>(null);
  const [slotKind, setSlotKind] = useState('FollowUp');
  const nav = useNavigate();
  const findSlots = async () => { setError(null); setMsg(null); try { setSlots(await post(`${base}/slots`, { dateOfBirth: dob, kind: slotKind })); } catch (x: any) { setError(x.message); } };
  const book = async (s: any) => {
    setError(null); setMsg(null);
    try { const r = await post(`${base}/book`, { dateOfBirth: dob, sessionId: s.sessionId, time: s.time, kind: slotKind }); setMsg(tx('Booked – {0}. We look forward to seeing you.', r.number)); setSlots(null); await open(); } catch (x: any) { setError(x.message); }
  };
  const money = (n: number) => n.toLocaleString(uiLocale(), { style: 'currency', currency: orgCurrency() });
  const questionnaire = async () => { setError(null); try { const r = await post(`${base}/questionnaire`, { dateOfBirth: dob }); nav(r.path); } catch (x: any) { setError(x.message); } };
  const accept = async (id: string) => {
    setError(null); setMsg(null);
    try { await post(`${base}/estimates/${id}/accept`, { dateOfBirth: dob }); setMsg(tx('Thank you – we have your acceptance of the estimate.')); await open(); } catch (x: any) { setError(x.message); }
  };
  const base = `/api/my/${encodeURIComponent(token ?? '')}`;
  const open = async (e?: React.FormEvent) => { e?.preventDefault(); setError(null); try { setD(await post(`${base}/open`, { dateOfBirth: dob })); } catch (x: any) { setError(x.message); } };
  const send = async (e: React.FormEvent) => {
    e.preventDefault(); setError(null); setMsg(null);
    try { await post(`${base}/requests`, { dateOfBirth: dob, kind: req.kind, bookingId: req.bookingId || null, message: req.message }); setReq({ kind: 'Question', bookingId: '', message: '' }); setMsg(tx('Thank you – we will get back to you.')); await open(); }
    catch (x: any) { setError(x.message); }
  };
  const upload = async (f: File | undefined) => {
    if (!f) return; setError(null); setMsg(null); setBusy(true);
    try { await post(`${base}/documents`, { dateOfBirth: dob, fileName: f.name, contentBase64: await fileToBase64(f), title: f.name }); setMsg(tx('{0} uploaded – thank you.', f.name)); }
    catch (x: any) { setError(x.message); } finally { setBusy(false); }
  };
  return (
    <div className="portal-page stack-lg">
      <header><span className="brand-mark">{tx('BrightPAS')}</span> <strong>{tx('Tasman Day Surgery')}</strong></header>
      {!d ? (
        <form className="card stack" onSubmit={open}>
          <h1>{tx('Your appointments')}</h1>
          <p>{tx('To keep your information safe, please enter your date of birth.')}</p>
          <label>{tx('Date of birth')}<input type="date" value={dob} onChange={(e) => setDob(e.target.value)} required /></label>
          {error && <p className="error" role="alert">{error}</p>}
          <button className="btn btn-primary btn-big">{tx('Continue')}</button>
        </form>
      ) : (<>
        <h1>{tx('Kia ora')}{' '}{d.givenName}</h1>
        <section className="card stack"><h2>{tx('Your procedure')}</h2>
          {d.procedures.length === 0 ? <p className="muted">{tx('No procedure booked.')}</p> : d.procedures.map((p: any) => <div key={p.id}><strong>{formatDate(p.date)}</strong> – {p.procedure}{' '}{tx('with')}{' '}{p.surgeon}, {p.location}{!p.confirmed && tx(' – to be confirmed')}<div className="small muted">{tx('We will tell you your arrival time and fasting instructions before the day.')}</div></div>)}
        </section>
        {d.questionnaire && d.questionnaire !== 'none' && <section className="card stack"><h2>{tx('Pre-admission health questionnaire')}</h2>
          {d.questionnaire === 'submitted' ? <p>{tx('We have your questionnaire – thank you. If anything about your health changes before the day, please phone us.')}</p> : <>
            <p>{d.questionnaire === 'started' ? tx('You have started your questionnaire. Please finish and send it.') : tx('Please fill in your health questionnaire before your procedure. It takes about 10 minutes.')}</p>
            <div><button className="btn btn-primary" onClick={questionnaire}>{d.questionnaire === 'started' ? tx('Continue questionnaire') : tx('Start questionnaire')}</button></div></>}
        </section>}
        {d.estimate && <section className="card stack"><h2>{tx('Your estimate')}{' '}{d.estimate.number}</h2>
          <dl className="estimate-lines">{d.estimate.lines.map((l: any, i: number) => <div key={i}><dt>{l.description}</dt><dd>{money(l.amount)}</dd></div>)}
            <div><dt>{tx('GST')}</dt><dd>{money(d.estimate.gst)}</dd></div><div className="total"><dt>{tx('Total (incl. GST)')}</dt><dd>{money(d.estimate.total)}</dd></div></dl>
          <p className="small muted">{d.estimate.payerName ? tx('To be paid by {0}. ', d.estimate.payerName) : ''}{d.estimate.validUntil ? tx('Valid until {0}. ', formatDate(d.estimate.validUntil)) : ''}{tx('This is an estimate; the final account may differ if your care changes.')}</p>
          {d.estimate.status === 'Accepted' ? <p className="ok-text">{tx('You accepted this estimate.')}</p> : <div><button className="btn btn-primary" onClick={() => accept(d.estimate.id)}>{tx('I accept this estimate')}</button></div>}
        </section>}
        <section className="card stack"><h2>{tx('Clinic appointments')}</h2>
          {d.appointments.length === 0 ? <p className="muted">{tx('None booked.')}</p> : d.appointments.map((a: any) => <div key={a.id}>{formatDate(a.date)} {a.startTime.slice(0, 5)} – {a.kind === 'PhoneCall' ? tx('phone call') : a.kind.toLowerCase()}{' '}{tx('with')}{' '}{a.clinician}</div>)}
        </section>
        {d.onlineBooking && <section className="card stack"><h2>{tx('Book an appointment online')}</h2>
          <div className="row">
            <label>{tx('Visit')}<select value={slotKind} onChange={(e) => { setSlotKind(e.target.value); setSlots(null); }}><option value="FollowUp">{tx('Follow-up')}</option><option value="New">{tx('First visit')}</option></select></label>
            <button className="btn" onClick={findSlots}>{tx('Show free times')}</button>
          </div>
          {slots && slots.length === 0 && <p className="muted">{tx('No free times are available online. Please phone us.')}</p>}
          {slots && slots.length > 0 && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Free times')}>
            <table className="results"><thead><tr><th>{tx('When')}</th><th>{tx('Clinic')}</th><th>{tx('Book')}</th></tr></thead>
              <tbody>{slots.slice(0, 40).map((s: any) => <tr key={`${s.sessionId}${s.time}`}><td>{formatDate(s.date)} {s.time.slice(0, 5)}</td><td>{s.clinic}{s.clinician ? ` – ${s.clinician}` : ''}{s.location ? <div className="small muted">{s.location}</div> : null}</td>
                <td><button className="btn btn-light btn-small" onClick={() => book(s)}>{tx('Book this time')}</button></td></tr>)}</tbody>
            </table>
          </div>}
        </section>}
        {d.results && d.results.length > 0 && <section className="card stack"><h2>{tx('Your test results')}</h2>
          <p className="small muted">{tx('Your doctor has released these results for you. If you have questions, please ask us below.')}</p>
          {d.results.map((r: any, i: number) => <div key={i} className="stack">
            <strong>{r.test}</strong><span className="small muted">{r.laboratory}{r.reportedAt ? ` · ${nzDateTime(r.reportedAt)}` : ''}</span>
            {r.note && <p>{r.note}</p>}
            <div className="table-scroll" tabIndex={0} role="region" aria-label={r.test}><table className="results"><thead><tr><th>{tx('Test')}</th><th>{tx('Result')}</th><th>{tx('Normal range')}</th></tr></thead>
              <tbody>{r.lines.map((l: any, j: number) => <tr key={j}><td>{l.name}</td><td>{l.value}{l.units ? ` ${l.units}` : ''}{l.flag && l.flag !== 'N' ? ` (${l.flag === 'H' || l.flag === 'HH' ? tx('high') : l.flag === 'L' || l.flag === 'LL' ? tx('low') : l.flag})` : ''}</td><td>{l.range ?? ''}</td></tr>)}</tbody></table></div>
          </div>)}
        </section>}
        <form className="card stack" onSubmit={send}><h2>{tx('Ask us or request a change')}</h2>
          <label>{tx('What do you need?')}<select value={req.kind} onChange={(e) => setReq({ ...req, kind: e.target.value })}><option value="Question">{tx('A question')}</option><option value="ChangeAppointment">{tx('Change my appointment')}</option><option value="Cancel">{tx('Cancel my appointment')}</option><option value="UpdateDetails">{tx('Update my contact details')}</option></select></label>
          {d.procedures.length > 0 && (req.kind === 'ChangeAppointment' || req.kind === 'Cancel') && <label>{tx('Which booking?')}<select value={req.bookingId} onChange={(e) => setReq({ ...req, bookingId: e.target.value })}><option value="">—</option>{d.procedures.map((p: any) => <option key={p.id} value={p.id}>{formatDate(p.date)} {p.procedure}</option>)}</select></label>}
          <label>{tx('Message')}<textarea rows={4} value={req.message} onChange={(e) => setReq({ ...req, message: e.target.value })} required maxLength={1000} /></label>
          <p className="hint">{tx('On file: mobile')}{' '}{d.contact.mobile ?? '—'}{tx(', email')}{' '}{d.contact.email ?? '—'}{tx('. Urgent or unwell? Phone us or call 111.')}</p>
          <button className="btn btn-primary">{tx('Send')}</button>
        </form>
        <section className="card stack"><h2>{tx('Send us a document')}</h2>
          <p>{tx('For example a referral, insurance approval or a photo of a form (PDF or photo, up to 10 MB).')}</p>
          <label className="btn btn-light file-btn">{tx('Choose file or take a photo')}<input type="file" className="sr-only" accept="application/pdf,image/jpeg,image/png" disabled={busy} onChange={(e) => { upload(e.target.files?.[0]); e.target.value = ''; }} /></label>
        </section>
        {d.requests.length > 0 && <section className="card stack"><h2>{tx('Your messages')}</h2>{d.requests.map((r: any) => <div key={r.id}><div className="small muted">{new Date(r.createdAt).toLocaleDateString(uiLocale())} – {r.status === 'Open' ? tx('waiting for reply') : r.status.toLowerCase()}</div><div>{r.message}</div>{r.response && <div><strong>{tx('TDS:')}</strong> {r.response}</div>}</div>)}</section>}
        {msg && <p className="ok-text" role="status">{msg}</p>}
        {error && <p className="error" role="alert">{error}</p>}
        <button className="btn btn-light" onClick={() => { setD(null); setDob(''); }}>{tx('Finish')}</button>
      </>)}
    </div>
  );
}
