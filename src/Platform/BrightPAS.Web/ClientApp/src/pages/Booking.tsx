import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText, formatDate, nzDateTime, PatientSummary, Perm } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

type Entry = { id: string; patientId: string; patient: string; nhi: string | null; mobile: string | null; kind: string; clinicId: string | null; clinic: string | null; surgeon: string | null; procedure: string | null;
  minutes: number; noticeHours: number; days: string; note: string | null; status: string; addedAt: string; lastOfferAt: string | null; offers: number };
type Freed = { sessionId: string; clinicId: string; clinic: string; date: string; time: string; startsAt: string; minutes: number; candidates: number };
type Offer = { id: string; slot: string; at: string; by: string; outcome: string; appointmentId: string | null };
type Online = { clinicId: string; code: string; name: string; specialty: string; clinician: string | null; forPatients: boolean; forRooms: boolean; newPatients: boolean; daysAhead: number; minNoticeHours: number; note: string | null };
type Clinics = { online: Online[]; clinics: { id: string; code: string; name: string; specialty: string }[] };
type Slot = { sessionId: string; clinicId: string; clinic: string; specialty: string; clinician: string | null; location: string | null; date: string; time: string };

const dayNames = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
const hhmm = (t: string) => t.slice(0, 5);

/** Booking (0.80.0, ADR 0097): the short-notice list, online booking for patients and specialists' rooms. */
export default function Booking() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [];
  if (can(Perm.SbkBook) || can(Perm.SbkManage)) tabs.push(['shortnotice', 'Short-notice list'], ['bookings', 'Booked online']);
  if (can(Perm.SbkManage)) tabs.push(['online', 'Online booking set-up']);
  if (can(Perm.SbkRooms)) tabs.push(['rooms', 'Book for my patients']);
  const first = tabs[0]?.[0] ?? 'rooms';
  const tab = params.get('tab') ?? first;
  const current = tabs.some(([k]) => k === tab) ? tab : first;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Booking')}</h1><p className="muted">{tx('Fill cancelled times from the short-notice list, and let patients and specialists\' rooms book free clinic times online.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {current === 'shortnotice' && <ShortNotice />}
      {current === 'bookings' && <Bookings />}
      {current === 'online' && <OnlineSetup />}
      {current === 'rooms' && <Rooms />}
    </div>
  );
}

function ShortNotice() {
  const { can } = useSession();
  const [rows, setRows] = useState<Entry[] | null>(null);
  const [freed, setFreed] = useState<Freed[] | null>(null);
  const [clinics, setClinics] = useState<Clinics | null>(null);
  const [adding, setAdding] = useState(false);
  const [offer, setOffer] = useState<{ entry: Entry; slot?: Freed } | null>(null);
  const [offers, setOffers] = useState<Entry | null>(null);
  const [pick, setPick] = useState<Freed | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    setError(null);
    api<Entry[]>('/api/selfbook/shortnotice').then(setRows).catch((e) => setError(errText(e)));
    api<Freed[]>('/api/selfbook/freed?days=7').then(setFreed).catch((e) => setError(errText(e)));
    api<Clinics>('/api/selfbook/clinics').then(setClinics).catch(() => setClinics(null));
  }, []);
  useEffect(load, [load]);
  const remove = async (e: Entry) => { setError(null); try { await api(`/api/selfbook/shortnotice/${e.id}/remove`, { body: {} }); load(); } catch (x) { setError(errText(x)); } };
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <h2>{tx('Cancelled times in the next 7 days')}</h2>
        {freed && freed.length === 0 && <p className="muted">{tx('No cancelled clinic times are free at the moment.')}</p>}
        {freed && freed.length > 0 && (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Cancelled times')}>
            <table className="results">
              <thead><tr><th>{tx('When')}</th><th>{tx('Clinic')}</th><th>{tx('Could come')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{freed.map((f) => (
                <tr key={`${f.sessionId}${f.time}`}>
                  <td>{formatDate(f.date)} {hhmm(f.time)}</td><td>{f.clinic}</td><td>{f.candidates}</td>
                  <td className="actions">{f.candidates > 0 && <button className="btn btn-link" onClick={() => setPick(f)}>{tx('Who could come')}</button>}</td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Patients who can come at short notice')}</h2>{can(Perm.SbkBook) && <button className="btn" onClick={() => setAdding(true)}>{tx('Add to short-notice list')}</button>}</div>
        {rows && rows.length === 0 && <p className="muted">{tx('Nobody is on the list.')}</p>}
        {rows && rows.length > 0 && (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Short-notice list')}>
            <table className="results">
              <thead><tr><th>{tx('Patient')}</th><th>{tx('For')}</th><th>{tx('Can come')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{rows.map((e) => (
                <tr key={e.id}>
                  <td><strong>{e.patient}</strong><div className="small muted">{e.nhi ?? tx('no NHI')}{e.mobile ? ` · ${e.mobile}` : ''}</div></td>
                  <td>{e.kind === 'Clinic' ? e.clinic : `${tx('Theatre')}: ${e.procedure}`}{e.surgeon && <div className="small muted">{e.surgeon}</div>}{e.note && <div className="small muted">{e.note}</div>}</td>
                  <td>{e.days.split('').map((d) => tx(dayNames[Number(d) - 1])).join(', ')}<div className="small muted">{e.noticeHours}{' '}{tx('hours\' notice')} · {e.minutes}{' '}{tx('min')}</div></td>
                  <td>{tx(e.status)}{e.lastOfferAt && <div className="small muted">{tx('last offer')}{' '}{nzDateTime(e.lastOfferAt)}</div>}</td>
                  <td className="actions">
                    {can(Perm.SbkBook) && e.status === 'Waiting' && e.kind === 'Theatre' && <button className="btn btn-link" onClick={() => setOffer({ entry: e })}>{tx('Record an offer')}</button>}
                    {e.offers > 0 && <button className="btn btn-link" onClick={() => setOffers(e)}>{tx('Offers')}</button>}
                    {can(Perm.SbkBook) && (e.status === 'Waiting' || e.status === 'Offered') && <button className="btn btn-link" onClick={() => remove(e)}>{tx('Take off list')}</button>}
                  </td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
      </section>
      {adding && <AddEntry clinics={clinics} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {pick && <Candidates slot={pick} onClose={() => setPick(null)} onOffer={(e) => { setPick(null); setOffer({ entry: e, slot: pick }); }} />}
      {offer && <MakeOffer entry={offer.entry} slot={offer.slot} onClose={() => setOffer(null)} onDone={() => { setOffer(null); load(); }} />}
      {offers && <Offers entry={offers} onClose={() => setOffers(null)} onDone={() => { setOffers(null); load(); }} />}
    </div>
  );
}

function AddEntry({ clinics, onClose, onDone }: { clinics: Clinics | null; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [kind, setKind] = useState('Clinic');
  const [clinicId, setClinicId] = useState(clinics?.clinics[0]?.id ?? '');
  const [procedure, setProcedure] = useState('');
  const [surgeon, setSurgeon] = useState('');
  const [minutes, setMinutes] = useState('15');
  const [notice, setNotice] = useState('24');
  const [days, setDays] = useState('12345');
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const toggle = (d: string) => setDays((x) => x.includes(d) ? x.replace(d, '') : x + d);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try {
      await api('/api/selfbook/shortnotice', { body: { patientId: patient.id, kind, clinicId: kind === 'Clinic' ? clinicId || null : null, surgeon: surgeon || null, procedure: procedure || null, minutes: Number(minutes), noticeHours: Number(notice), days, note: note || null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Add to short-notice list')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('For')}<select value={kind} onChange={(e) => setKind(e.target.value)}><option value="Clinic">{tx('Clinic appointment')}</option><option value="Theatre">{tx('Theatre (operation or procedure)')}</option></select></label>
      {kind === 'Clinic' ? <label>{tx('Clinic')}<select value={clinicId} onChange={(e) => setClinicId(e.target.value)}>{clinics?.clinics.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
        : <div className="row"><label>{tx('Procedure')}<input value={procedure} onChange={(e) => setProcedure(e.target.value)} maxLength={200} /></label><label>{tx('Surgeon')}<input value={surgeon} onChange={(e) => setSurgeon(e.target.value)} maxLength={150} /></label></div>}
      <div className="row">
        <label>{tx('Time needed (minutes)')}<input type="number" min={5} max={600} value={minutes} onChange={(e) => setMinutes(e.target.value)} /></label>
        <label>{tx('Notice needed (hours)')}<input type="number" min={1} max={336} value={notice} onChange={(e) => setNotice(e.target.value)} /></label>
      </div>
      <fieldset><legend>{tx('Days they can come')}</legend><div className="row">{dayNames.map((d, i) => <label key={d} className="check"><input type="checkbox" checked={days.includes(String(i + 1))} onChange={() => toggle(String(i + 1))} />{' '}{tx(d)}</label>)}</div></fieldset>
      <label>{tx('Note')}<input value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Add')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Candidates({ slot, onClose, onOffer }: { slot: Freed; onClose: () => void; onOffer: (e: Entry) => void }) {
  const [rows, setRows] = useState<Entry[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Entry[]>(`/api/selfbook/candidates?sessionId=${slot.sessionId}&time=${slot.time}&minutes=${slot.minutes}`).then(setRows).catch((e) => setError(errText(e))); }, [slot]);
  return (
    <Modal title={`${tx('Who could come')} – ${slot.clinic} ${formatDate(slot.date)} ${hhmm(slot.time)}`} onClose={onClose}>
      {error && <div className="error" role="alert">{error}</div>}
      <p className="small muted">{tx('Longest waiting first. Phone or text the patient, then record their answer.')}</p>
      {rows?.map((e) => <div key={e.id} className="row-between"><span><strong>{e.patient}</strong>{e.mobile ? ` · ${e.mobile}` : ''}</span><button className="btn btn-light btn-small" onClick={() => onOffer(e)}>{tx('Offer this time')}</button></div>)}
      <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function MakeOffer({ entry, slot, onClose, onDone }: { entry: Entry; slot?: Freed; onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState(slot ? `${slot.clinic} ${formatDate(slot.date)} ${hhmm(slot.time)}` : '');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api(`/api/selfbook/shortnotice/${entry.id}/offer`, { body: { slot: text, sessionId: slot?.sessionId ?? null, time: slot?.time ?? null } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Record an offer')} – ${entry.patient}`} onClose={onClose}>
      <label>{tx('Time offered')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={200} disabled={!!slot} /></label>
      {entry.kind === 'Theatre' && <p className="small muted">{tx('If they accept, book the theatre time in the theatre list as usual.')}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Record offer')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Offers({ entry, onClose, onDone }: { entry: Entry; onClose: () => void; onDone: () => void }) {
  const { can } = useSession();
  const [rows, setRows] = useState<Offer[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Offer[]>(`/api/selfbook/shortnotice/${entry.id}/offers`).then(setRows).catch((e) => setError(errText(e))); }, [entry.id]);
  const answer = async (o: Offer, outcome: string) => { setError(null); try { await api(`/api/selfbook/offers/${o.id}/answer`, { body: { outcome } }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={`${tx('Offers')} – ${entry.patient}`} onClose={onClose}>
      {error && <div className="error" role="alert">{error}</div>}
      {rows?.map((o) => (
        <div key={o.id} className="stack">
          <div><strong>{o.slot}</strong> <span className="small muted">{nzDateTime(o.at)} · {o.by} · {tx(o.outcome)}</span></div>
          {can(Perm.SbkBook) && o.outcome === 'Waiting' && <div className="row">
            <button className="btn btn-small" onClick={() => answer(o, 'Accepted')}>{tx('Accepted – book it')}</button>
            <button className="btn btn-light btn-small" onClick={() => answer(o, 'Declined')}>{tx('Declined')}</button>
            <button className="btn btn-light btn-small" onClick={() => answer(o, 'NoAnswer')}>{tx('No answer')}</button>
          </div>}
        </div>
      ))}
      <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function Bookings() {
  const [rows, setRows] = useState<{ id: string; appointmentId: string; via: string; by: string; at: string }[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/selfbook/bookings?days=30').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Booked online in the last 30 days')}</h2>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && rows.length === 0 && <p className="muted">{tx('None yet.')}</p>}
      {rows && rows.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Online bookings')}>
          <table className="results"><thead><tr><th>{tx('When booked')}</th><th>{tx('By')}</th></tr></thead>
            <tbody>{rows.map((b) => <tr key={b.id}><td>{nzDateTime(b.at)}</td><td>{b.via === 'patient' ? tx('The patient (portal)') : `${tx('Specialist\'s rooms')} – ${b.by}`}</td></tr>)}</tbody>
          </table>
        </div>
      )}
      <p className="small muted">{tx('The appointments themselves are on the clinic day in Outpatient clinics.')}</p>
    </section>
  );
}

function OnlineSetup() {
  const [data, setData] = useState<Clinics | null>(null);
  const [settings, setSettings] = useState<{ patientsOn: boolean; roomsOn: boolean } | null>(null);
  const [edit, setEdit] = useState<Online | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    api<Clinics>('/api/selfbook/clinics').then(setData).catch((e) => setError(errText(e)));
    api('/api/selfbook/settings').then(setSettings).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  const saveSettings = async () => { setError(null); setMsg(null); try { await api('/api/selfbook/settings', { method: 'PUT', body: settings }); setMsg(tx('Saved.')); } catch (e) { setError(errText(e)); } };
  const remove = async (o: Online) => { setError(null); try { await api(`/api/selfbook/clinics/${o.clinicId}`, { method: 'DELETE' }); load(); } catch (e) { setError(errText(e)); } };
  const fresh = (id: string): Online => { const c = data!.clinics.find((x) => x.id === id)!; return { clinicId: id, code: c.code, name: c.name, specialty: c.specialty, clinician: null, forPatients: true, forRooms: false, newPatients: false, daysAhead: 28, minNoticeHours: 24, note: null }; };
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      {settings && <section className="card stack">
        <h2>{tx('Online booking')}</h2>
        <label className="check"><input type="checkbox" checked={settings.patientsOn} onChange={(e) => setSettings({ ...settings, patientsOn: e.target.checked })} />{' '}{tx('Patients can book from their portal link')}</label>
        <label className="check"><input type="checkbox" checked={settings.roomsOn} onChange={(e) => setSettings({ ...settings, roomsOn: e.target.checked })} />{' '}{tx('Specialists\' rooms can book for their patients')}</label>
        {msg && <p className="ok-text" role="status">{msg}</p>}
        <div className="row"><button className="btn" onClick={saveSettings}>{tx('Save')}</button></div>
      </section>}
      {data && <section className="card stack">
        <h2>{tx('Clinics open for online booking')}</h2>
        {data.online.length === 0 && <p className="muted">{tx('None yet.')}</p>}
        {data.online.length > 0 && (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Online clinics')}>
            <table className="results"><thead><tr><th>{tx('Clinic')}</th><th>{tx('Who can book')}</th><th>{tx('Rules')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{data.online.map((o) => (
                <tr key={o.clinicId}>
                  <td>{o.name}<div className="small muted">{o.specialty}</div></td>
                  <td>{[o.forPatients ? tx('Patients') : null, o.forRooms ? tx('Rooms') : null].filter(Boolean).join(', ') || '—'}{o.newPatients ? ` · ${tx('new patients too')}` : ''}</td>
                  <td className="small">{o.daysAhead}{' '}{tx('days ahead')} · {o.minNoticeHours}{' '}{tx('hours\' notice')}</td>
                  <td className="actions"><button className="btn btn-link" onClick={() => setEdit(o)}>{tx('Edit')}</button><button className="btn btn-link" onClick={() => remove(o)}>{tx('Close to online booking')}</button></td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
        <label>{tx('Open another clinic')}<select value="" onChange={(e) => e.target.value && setEdit(fresh(e.target.value))}><option value="">{tx('Choose…')}</option>
          {data.clinics.filter((c) => !data.online.some((o) => o.clinicId === c.id)).map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
      </section>}
      {edit && <EditOnline o={edit} onClose={() => setEdit(null)} onDone={() => { setEdit(null); load(); }} />}
    </div>
  );
}

function EditOnline({ o, onClose, onDone }: { o: Online; onClose: () => void; onDone: () => void }) {
  const [x, setX] = useState(o);
  const [error, setError] = useState<string | null>(null);
  const save = async () => { setError(null); try { await api('/api/selfbook/clinics', { method: 'PUT', body: x }); onDone(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={`${tx('Online booking')} – ${o.name}`} onClose={onClose}>
      <label className="check"><input type="checkbox" checked={x.forPatients} onChange={(e) => setX({ ...x, forPatients: e.target.checked })} />{' '}{tx('Patients can book')}</label>
      <label className="check"><input type="checkbox" checked={x.forRooms} onChange={(e) => setX({ ...x, forRooms: e.target.checked })} />{' '}{tx('Specialists\' rooms can book')}</label>
      <label className="check"><input type="checkbox" checked={x.newPatients} onChange={(e) => setX({ ...x, newPatients: e.target.checked })} />{' '}{tx('New patients too (not only follow-ups)')}</label>
      <div className="row">
        <label>{tx('Show times up to (days ahead)')}<input type="number" min={1} max={180} value={x.daysAhead} onChange={(e) => setX({ ...x, daysAhead: Number(e.target.value) })} /></label>
        <label>{tx('Notice we need (hours)')}<input type="number" min={0} max={336} value={x.minNoticeHours} onChange={(e) => setX({ ...x, minNoticeHours: Number(e.target.value) })} /></label>
      </div>
      <label>{tx('Note shown when booking')}<input value={x.note ?? ''} onChange={(e) => setX({ ...x, note: e.target.value || null })} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Rooms() {
  const [kind, setKind] = useState('FollowUp');
  const [slots, setSlots] = useState<Slot[] | null>(null);
  const [chosen, setChosen] = useState<Slot | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { setError(null); api<Slot[]>(`/api/selfbook/rooms/slots?kind=${kind}`).then(setSlots).catch((e) => setError(errText(e))); }, [kind]);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      <section className="card stack">
        <p className="small muted">{tx('Free times in the clinics open to specialists\' rooms. You identify your patient by NHI, date of birth and family name.')}</p>
        <label>{tx('Visit')}<select value={kind} onChange={(e) => setKind(e.target.value)}><option value="FollowUp">{tx('Follow-up')}</option><option value="New">{tx('New patient')}</option></select></label>
      </section>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok-text" role="status">{msg}</p>}
      {slots && slots.length === 0 && <p className="muted">{tx('No free times are open for online booking.')}</p>}
      {slots && slots.length > 0 && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Free times')}>
          <table className="results"><thead><tr><th>{tx('When')}</th><th>{tx('Clinic')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{slots.slice(0, 80).map((s) => <tr key={`${s.sessionId}${s.time}`}><td>{formatDate(s.date)} {hhmm(s.time)}</td><td>{s.clinic}<div className="small muted">{s.clinician ?? ''}{s.location ? ` · ${s.location}` : ''}</div></td>
              <td className="actions"><button className="btn btn-link" onClick={() => setChosen(s)}>{tx('Book this time')}</button></td></tr>)}</tbody>
          </table>
        </div>
      )}
      {chosen && <RoomsBook slot={chosen} kind={kind} onClose={() => setChosen(null)} onDone={(n) => { setChosen(null); setMsg(`${tx('Booked')} ${n}.`); load(); }} />}
    </div>
  );
}

function RoomsBook({ slot, kind, onClose, onDone }: { slot: Slot; kind: string; onClose: () => void; onDone: (number: string) => void }) {
  const [nhi, setNhi] = useState('');
  const [dob, setDob] = useState('');
  const [family, setFamily] = useState('');
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { const r = await api<{ number: string }>('/api/selfbook/rooms/book', { body: { nhi, dateOfBirth: dob || null, familyName: family, sessionId: slot.sessionId, time: slot.time, kind, reason: reason || null } }); onDone(r.number); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Book')} – ${slot.clinic} ${formatDate(slot.date)} ${hhmm(slot.time)}`} onClose={onClose}>
      <div className="row">
        <label>{tx('NHI')}<input value={nhi} onChange={(e) => setNhi(e.target.value.toUpperCase())} maxLength={7} /></label>
        <label>{tx('Date of birth')}<input type="date" value={dob} onChange={(e) => setDob(e.target.value)} /></label>
        <label>{tx('Family name')}<input value={family} onChange={(e) => setFamily(e.target.value)} maxLength={100} /></label>
      </div>
      <label>{tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Book')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}
