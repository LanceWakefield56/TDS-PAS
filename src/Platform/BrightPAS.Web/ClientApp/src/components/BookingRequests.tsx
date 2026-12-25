import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { api, ApiError, errText, fileToBase64, formatDate, nzDateTime } from '../api';
import { tx } from '../i18n';

/** Bookings from specialists' rooms (0.28.0): the request form, list and detail, shared by the specialist portal and the booking office. */

const errs = (e: unknown) => (e instanceof ApiError && e.body?.errors ? e.body.errors as string[] : [errText(e)]);
const num = (v: string) => (v.trim() === '' ? null : Number(v));
const CATEGORIES = [['Referral', 'Referral letter'], ['Consent', 'Signed consent'], ['Clinical', 'Results / clinical'], ['Insurance', 'Insurer approval'], ['Other', 'Other']];
export const STATUS_PILL: Record<string, string> = { Submitted: 'blue', Query: 'amber', Accepted: 'green', Declined: 'red', Withdrawn: 'grey' };
const STATUS_TEXT: Record<string, string> = { Submitted: 'With TDS', Query: 'Question for the rooms', Accepted: 'Accepted', Declined: 'Declined', Withdrawn: 'Withdrawn' };
const FUNDERS = [['Insurer', 'Health insurer'], ['Acc', 'ACC'], ['SelfPay', 'Self-funded'], ['HealthNz', 'Health NZ (publicly funded)'], ['Other', 'Other']];

interface Opts { specialists: { id: string; name: string; practiceName?: string; phone?: string; email?: string }[]; procedures: { id: string; code: string; name: string; service: string; defaultMinutes: number; defaultAnaesthetic: string }[]; instructions?: string; maxFileMegabytes: number; maxFiles: number }
interface Pending { category: string; fileName: string; contentBase64: string; size: number }

const blank = {
  specialistId: '', roomsName: '', contactName: '', contactPhone: '', contactEmail: '',
  nhi: '', familyName: '', givenNames: '', dateOfBirth: '', sex: 'Female', mobilePhone: '', email: '', addressLine1: '', suburb: '', city: '', postcode: '', interpreterLanguage: '',
  service: 'Surgical', procedureItemId: '', procedure: '', laterality: 'NotApplicable', anaesthetic: 'General', durationMinutes: '', priority: 'Routine', funder: 'Insurer', funderReference: '', insurerName: '',
  earliestDate: '', latestDate: '', availability: '', clinicalNotes: '',
  weightKg: '', heightCm: '', asa: '', diabetic: false, sleepApnoea: false, anticoagulated: false, anticoagulantDetails: '', allergies: '', comorbidities: '',
  responsibleAdultArranged: false, consentSigned: false, consentSignedOn: '',
};

/** The booking request form. base is /api/ebookings/rooms (specialist portal) or /api/ebookings (booking office entering a phoned or faxed request). */
export function BookingRequestForm({ base, onDone }: { base: string; onDone: (id: string, number: string) => void }) {
  const [opts, setOpts] = useState<Opts | null>(null);
  const [f, setF] = useState({ ...blank });
  const [files, setFiles] = useState<Pending[]>([]);
  const [fileCat, setFileCat] = useState('Referral');
  const [errors, setErrors] = useState<string[]>([]);
  const [confirm, setConfirm] = useState<string[] | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    api<Opts>(`${base}/options`).then((o) => {
      setOpts(o);
      if (o.specialists.length === 1) { const s = o.specialists[0]; setF((x) => ({ ...x, specialistId: s.id, roomsName: s.practiceName ?? '', contactPhone: s.phone ?? '', contactEmail: s.email ?? '' })); }
    }).catch((e) => setErrors(errs(e)));
  }, [base]);
  const set = (k: keyof typeof blank, v: string | boolean) => setF((x) => ({ ...x, [k]: v }));
  const pickSpecialist = (id: string) => {
    const s = opts?.specialists.find((x) => x.id === id);
    setF((x) => ({ ...x, specialistId: id, roomsName: x.roomsName || s?.practiceName || '', contactPhone: x.contactPhone || s?.phone || '', contactEmail: x.contactEmail || s?.email || '' }));
  };
  const pickProcedure = (id: string) => {
    const p = opts?.procedures.find((x) => x.id === id);
    setF((x) => ({ ...x, procedureItemId: id, procedure: p ? p.name : x.procedure, durationMinutes: p ? String(p.defaultMinutes) : x.durationMinutes, anaesthetic: p?.defaultAnaesthetic ?? x.anaesthetic, service: p?.service ?? x.service }));
  };
  const addFile = async (file: File | undefined) => {
    if (!file) return;
    if (opts && file.size > opts.maxFileMegabytes * 1024 * 1024) { setErrors([`${file.name} is larger than ${opts.maxFileMegabytes} MB.`]); return; }
    if (files.reduce((n, p) => n + p.size, 0) + file.size > 40 * 1024 * 1024) { setErrors(['The files together must be 40 MB or smaller – send the request, then add large scans one at a time.']); return; }
    setFiles((x) => [...x, { category: fileCat, fileName: file.name, size: file.size, contentBase64: '' }]);
    const b64 = await fileToBase64(file);
    setFiles((x) => x.map((p) => (p.fileName === file.name && p.contentBase64 === '' ? { ...p, contentBase64: b64 } : p)));
  };
  const submit = async (confirmDuplicate: boolean) => {
    setErrors([]); setBusy(true);
    try {
      const body = {
        ...f, specialistId: f.specialistId || '00000000-0000-0000-0000-000000000000', procedureItemId: f.procedureItemId || null, dateOfBirth: f.dateOfBirth || null,
        durationMinutes: num(f.durationMinutes), weightKg: num(f.weightKg), heightCm: num(f.heightCm), asa: num(f.asa),
        earliestDate: f.earliestDate || null, latestDate: f.latestDate || null, consentSignedOn: f.consentSigned ? (f.consentSignedOn || null) : null,
        files: files.map(({ category, fileName, contentBase64 }) => ({ category, fileName, contentBase64 })), confirmDuplicate,
      };
      const r = await api<{ id: string; number: string }>(base, { body });
      setConfirm(null); setF({ ...blank }); setFiles([]);
      onDone(r.id, r.number);
    } catch (e) {
      if (e instanceof ApiError && e.body?.needsConfirm) setConfirm(e.body.warnings as string[]);
      else setErrors(errs(e));
    } finally { setBusy(false); }
  };
  if (!opts) return errors.length ? <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div> : <p>{tx('Loading…')}</p>;
  if (opts.specialists.length === 0) return <p className="warn-box">{tx('Your account is not linked to a specialist yet – ask the TDS administrator to link you.')}</p>;
  const bmi = num(f.weightKg) && num(f.heightCm) ? (Number(f.weightKg) / ((Number(f.heightCm) / 100) ** 2)).toFixed(1) : null;
  return (
    <div className="stack">
      {opts.instructions && <p className="hint">{opts.instructions}</p>}
      <fieldset className="stack"><legend>{tx('Specialist and rooms')}</legend>
        <div className="form-grid">
          <label>{tx('Specialist')}<select value={f.specialistId} onChange={(e) => pickSpecialist(e.target.value)}><option value="">{tx('Choose…')}</option>{opts.specialists.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          <label>{tx('Rooms / practice')}<input value={f.roomsName} onChange={(e) => set('roomsName', e.target.value)} /></label>
          <label>{tx('Contact person')}<input value={f.contactName} onChange={(e) => set('contactName', e.target.value)} autoComplete="name" /></label>
          <label>{tx('Contact phone')}<input value={f.contactPhone} onChange={(e) => set('contactPhone', e.target.value)} type="tel" /></label>
          <label>{tx('Contact email')}<input value={f.contactEmail} onChange={(e) => set('contactEmail', e.target.value)} type="email" /></label>
        </div>
      </fieldset>
      <fieldset className="stack"><legend>{tx('Patient')}</legend>
        <div className="form-grid">
          <label>{tx('NHI')}<input value={f.nhi} onChange={(e) => set('nhi', e.target.value.toUpperCase())} maxLength={7} /></label>
          <label>{tx('Family name')}<input value={f.familyName} onChange={(e) => set('familyName', e.target.value)} /></label>
          <label>{tx('Given names')}<input value={f.givenNames} onChange={(e) => set('givenNames', e.target.value)} /></label>
          <label>{tx('Date of birth')}<input type="date" value={f.dateOfBirth} onChange={(e) => set('dateOfBirth', e.target.value)} /></label>
          <label>{tx('Sex')}<select value={f.sex} onChange={(e) => set('sex', e.target.value)}><option value="Female">{tx('Female')}</option><option value="Male">{tx('Male')}</option><option value="Indeterminate">{tx('Indeterminate')}</option><option value="Unknown">{tx('Not known')}</option></select></label>
          <label>{tx('Patient mobile')}<input value={f.mobilePhone} onChange={(e) => set('mobilePhone', e.target.value)} type="tel" /></label>
          <label>{tx('Patient email')}<input value={f.email} onChange={(e) => set('email', e.target.value)} type="email" /></label>
          <label>{tx('Street address')}<input value={f.addressLine1} onChange={(e) => set('addressLine1', e.target.value)} /></label>
          <label>{tx('Suburb')}<input value={f.suburb} onChange={(e) => set('suburb', e.target.value)} /></label>
          <label>{tx('Town / city')}<input value={f.city} onChange={(e) => set('city', e.target.value)} /></label>
          <label>{tx('Postcode')}<input value={f.postcode} onChange={(e) => set('postcode', e.target.value)} inputMode="numeric" /></label>
          <label>{tx('Interpreter language (if needed)')}<input value={f.interpreterLanguage} onChange={(e) => set('interpreterLanguage', e.target.value)} /></label>
        </div>
      </fieldset>
      <fieldset className="stack"><legend>{tx('Procedure and funding')}</legend>
        <div className="form-grid">
          <label>{tx('From TDS\'s procedure list')}<select value={f.procedureItemId} onChange={(e) => pickProcedure(e.target.value)}><option value="">{tx('(type it below)')}</option>{opts.procedures.map((p) => <option key={p.id} value={p.id}>{p.name}{p.code ? ` (${p.code})` : ''}</option>)}</select></label>
          <label className="span-all">{tx('Procedure')}<input value={f.procedure} onChange={(e) => set('procedure', e.target.value)} /></label>
          <label>{tx('Side')}<select value={f.laterality} onChange={(e) => set('laterality', e.target.value)}><option value="NotApplicable">{tx('Not applicable')}</option><option value="Left">{tx('Left')}</option><option value="Right">{tx('Right')}</option><option value="Bilateral">{tx('Both')}</option></select></label>
          <label>{tx('Anaesthetic')}<select value={f.anaesthetic} onChange={(e) => set('anaesthetic', e.target.value)}>{['General', 'Sedation', 'Regional', 'Local', 'None'].map((a) => <option key={a} value={a}>{a}</option>)}</select></label>
          <label>{tx('Expected minutes')}<input value={f.durationMinutes} onChange={(e) => set('durationMinutes', e.target.value)} inputMode="numeric" /></label>
          <label>{tx('Service')}<select value={f.service} onChange={(e) => set('service', e.target.value)}><option value="Surgical">{tx('Surgical')}</option><option value="Endoscopy">{tx('Endoscopy')}</option></select></label>
          <label>{tx('Urgency')}<select value={f.priority} onChange={(e) => set('priority', e.target.value)}><option value="Routine">{tx('Routine')}</option><option value="SemiUrgent">{tx('Semi-urgent')}</option><option value="Urgent">{tx('Urgent')}</option></select></label>
          <label>{tx('Funding')}<select value={f.funder} onChange={(e) => set('funder', e.target.value)}>{FUNDERS.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
          {f.funder === 'Insurer' && <label>{tx('Insurer')}<input value={f.insurerName} onChange={(e) => set('insurerName', e.target.value)} /></label>}
          <label>{f.funder === 'Acc' ? tx('ACC claim number') : f.funder === 'Insurer' ? 'Approval number' : 'Funding reference'}<input value={f.funderReference} onChange={(e) => set('funderReference', e.target.value)} /></label>
          <label>{tx('Earliest date')}<input type="date" value={f.earliestDate} onChange={(e) => set('earliestDate', e.target.value)} /></label>
          <label>{tx('Latest date')}<input type="date" value={f.latestDate} onChange={(e) => set('latestDate', e.target.value)} /></label>
          <label className="span-all">{tx('Dates or days to avoid')}<input value={f.availability} onChange={(e) => set('availability', e.target.value)} /></label>
          <label className="span-all">{tx('Clinical notes for TDS')}<textarea rows={3} value={f.clinicalNotes} onChange={(e) => set('clinicalNotes', e.target.value)} /></label>
        </div>
      </fieldset>
      <fieldset className="stack"><legend>{tx('Before surgery')}</legend>
        <div className="form-grid">
          <label>{tx('Weight (kg)')}<input value={f.weightKg} onChange={(e) => set('weightKg', e.target.value)} inputMode="decimal" /></label>
          <label>{tx('Height (cm)')}<input value={f.heightCm} onChange={(e) => set('heightCm', e.target.value)} inputMode="decimal" /></label>
          <label>{tx('ASA grade')}<select value={f.asa} onChange={(e) => set('asa', e.target.value)}><option value="">{tx('Not known')}</option>{[1, 2, 3, 4, 5].map((n) => <option key={n} value={n}>{tx('ASA')}{' '}{n}</option>)}</select></label>
          {bmi && <p className="small muted">{tx('BMI')}{' '}{bmi}</p>}
          <label className="span-all">{tx('Allergies')}<input value={f.allergies} onChange={(e) => set('allergies', e.target.value)} placeholder={tx('Medicine – reaction')} /></label>
          <label className="span-all">{tx('Other conditions')}<input value={f.comorbidities} onChange={(e) => set('comorbidities', e.target.value)} /></label>
        </div>
        <div className="check-grid">
          <label className="check"><input type="checkbox" checked={f.diabetic} onChange={(e) => set('diabetic', e.target.checked)} />{' '}{tx('Diabetic')}</label>
          <label className="check"><input type="checkbox" checked={f.sleepApnoea} onChange={(e) => set('sleepApnoea', e.target.checked)} />{' '}{tx('Sleep apnoea')}</label>
          <label className="check"><input type="checkbox" checked={f.anticoagulated} onChange={(e) => set('anticoagulated', e.target.checked)} />{' '}{tx('Takes blood thinners')}</label>
          <label className="check"><input type="checkbox" checked={f.responsibleAdultArranged} onChange={(e) => set('responsibleAdultArranged', e.target.checked)} />{' '}{tx('Adult to take them home and stay overnight')}</label>
          <label className="check"><input type="checkbox" checked={f.consentSigned} onChange={(e) => set('consentSigned', e.target.checked)} />{' '}{tx('Consent signed')}</label>
        </div>
        {f.anticoagulated && <label>{tx('Which blood thinner, and the stopping plan')}<input value={f.anticoagulantDetails} onChange={(e) => set('anticoagulantDetails', e.target.value)} /></label>}
        {f.consentSigned && <label>{tx('Consent signed on')}<input type="date" value={f.consentSignedOn} onChange={(e) => set('consentSignedOn', e.target.value)} /></label>}
      </fieldset>
      <fieldset className="stack"><legend>{tx('Letters and documents')}</legend>
        <div className="row">
          <label>{tx('What is it')}<select value={fileCat} onChange={(e) => setFileCat(e.target.value)}>{CATEGORIES.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
          {files.length < opts.maxFiles && <label className="btn btn-light file-pick">{tx('Attach a PDF or scan…')}<input type="file" accept="application/pdf,image/jpeg,image/png,image/tiff,.pdf,.jpg,.jpeg,.png,.tif,.tiff" className="sr-only" onChange={(e) => { void addFile(e.target.files?.[0]); e.target.value = ''; }} /></label>}
        </div>
        {files.length > 0 && <ul className="plain">{files.map((p, i) => <li key={i}>{CATEGORIES.find(([k]) => k === p.category)?.[1]}: {p.fileName} <span className="small muted">({Math.round(p.size / 1024)}{' '}{tx('KB)')}</span> <button className="btn btn-link" onClick={() => setFiles(files.filter((_, j) => j !== i))}>{tx('Remove')}{' '}{p.fileName}</button></li>)}</ul>}
      </fieldset>
      {errors.length > 0 && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
      {confirm && <div className="warn-box" role="alert"><ul>{confirm.map((w) => <li key={w}>{w}</li>)}</ul><div className="row"><button className="btn btn-primary" disabled={busy} onClick={() => void submit(true)}>{tx('Send anyway')}</button><button className="btn btn-light" onClick={() => setConfirm(null)}>{tx('Go back')}</button></div></div>}
      {!confirm && <div><button className="btn btn-primary" disabled={busy || files.some((p) => p.contentBase64 === '')} onClick={() => void submit(false)}>{busy ? tx('Sending…') : tx('Send booking request')}</button></div>}
    </div>
  );
}

export interface RequestRow { id: string; number: string; status: string; source: string; submittedAt: string; specialist: string; roomsName?: string; patientName: string; nhi?: string; dateOfBirth: string; patientMatched: boolean; procedure: string; priority: string; funder: string; earliestDate?: string; latestDate?: string; files: number; awaitingRooms: boolean; awaitingTds: boolean; flags: number; waitlistStatus?: string; bookedFor?: string; daysOpen: number }

export function RequestList({ rows, onOpen, office, label }: { rows: RequestRow[]; onOpen: (id: string) => void; office: boolean; label: string }) {
  if (rows.length === 0) return <p className="muted">{tx('No booking requests here.')}</p>;
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={label}>
      <table className="results">
        <thead><tr><th>{tx('Request')}</th><th>{tx('Patient')}</th><th>{tx('Procedure')}</th><th>{tx('Specialist')}</th><th>{tx('Dates wanted')}</th><th>{tx('Status')}</th></tr></thead>
        <tbody>{rows.map((r) => (
          <tr key={r.id}>
            <td><button className="btn btn-link" onClick={() => onOpen(r.id)}>{r.number}</button><div className="small muted">{nzDateTime(r.submittedAt)}{r.source !== 'Portal' ? ` · ${r.source}` : ''}</div></td>
            <td>{r.patientName}<div className="small muted">{r.nhi ?? tx('no NHI')}{' '}{tx('· born')}{' '}{formatDate(r.dateOfBirth)}{office && !r.patientMatched && r.status !== 'Declined' && r.status !== 'Withdrawn' ? tx(' · not matched') : ''}</div></td>
            <td>{r.procedure}<div className="small muted">{r.priority} · {r.funder}{r.files ? tx(' · {0} file{1}', r.files, r.files > 1 ? 's' : '') : ''}</div></td>
            <td>{r.specialist}{office && r.roomsName && <div className="small muted">{r.roomsName}</div>}</td>
            <td className="small">{r.earliestDate ? formatDate(r.earliestDate) : tx('any')} – {r.latestDate ? formatDate(r.latestDate) : tx('any')}</td>
            <td><span className={`pill ${STATUS_PILL[r.status] ?? ''}`}>{STATUS_TEXT[r.status] ?? r.status}</span>
              {office && r.flags > 0 && r.status !== 'Accepted' && <div className="small">{r.flags}{' '}{tx('point')}{r.flags > 1 ? 's' : ''}{' '}{tx('to check')}</div>}
              {r.status === 'Query' && !office && <div className="small"><strong>{tx('Please answer')}</strong></div>}
              {r.status === 'Query' && office && r.awaitingTds && <div className="small"><strong>{tx('Rooms replied')}</strong></div>}
              {r.waitlistStatus && <div className="small">{r.waitlistStatus === 'Booked' && r.bookedFor ? tx('Booked {0}', formatDate(r.bookedFor)) : tx('Waitlist: {0}', r.waitlistStatus.toLowerCase())}</div>}</td>
          </tr>))}</tbody>
      </table>
    </div>
  );
}

/** One request: details, points to check, files, the conversation, and (booking office) match / accept / decline. */
export function RequestDetail({ id, base, office, onChanged, onClose }: { id: string; base: string; office: boolean; onChanged: () => void; onClose: () => void }) {
  const [r, setR] = useState<any>(null);
  const [text, setText] = useState('');
  const [reason, setReason] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const [acc, setAcc] = useState<any>(null);
  const [dupes, setDupes] = useState<any[] | null>(null);
  const [fileCat, setFileCat] = useState('Referral');
  const load = () => api(`${base}/${id}`).then((x) => { setR(x); setAcc({ procedure: x.procedure, laterality: x.laterality, anaesthetic: x.anaesthetic, durationMinutes: String(x.durationMinutes), priority: x.priority, notes: '' }); }).catch((e) => setErrors(errs(e)));
  useEffect(() => { setR(null); setErrors([]); setMsg(null); setDupes(null); void load(); }, [id]); // eslint-disable-line react-hooks/exhaustive-deps
  const act = async (fn: () => Promise<unknown>, done: string) => {
    setErrors([]); setMsg(null);
    try { await fn(); setMsg(done); setText(''); setReason(''); await load(); onChanged(); } catch (e) { setErrors(errs(e)); }
  };
  const register = async (confirm: boolean) => {
    setErrors([]); setMsg(null);
    try { await api(`${base}/${id}/register`, { body: { confirmNotDuplicate: confirm } }); setDupes(null); setMsg(tx('Patient registered.')); await load(); onChanged(); }
    catch (e) { if (e instanceof ApiError && e.body?.duplicates?.length) setDupes(e.body.duplicates); setErrors(errs(e)); }
  };
  const addFile = async (file: File | undefined) => {
    if (!file) return;
    await act(async () => api(`${base}/${id}/files`, { body: { category: fileCat, fileName: file.name, contentBase64: await fileToBase64(file) } }), 'File added.');
  };
  if (!r) return errors.length ? <section className="card"><div className="error" role="alert">{errors.join(' ')}</div></section> : <section className="card"><p>{tx('Loading…')}</p></section>;
  const open = r.status === 'Submitted' || r.status === 'Query';
  const yes = (b: boolean) => (b ? 'Yes' : 'No');
  return (
    <section className="card stack" aria-label={tx('Booking request {0}', r.number)}>
      <div className="row-between"><h2>{r.number} · {r.familyName.toUpperCase()}, {r.givenNames}</h2><button className="btn btn-light btn-small" onClick={onClose}>{tx('Close')}{' '}{r.number}</button></div>
      <p><span className={`pill ${STATUS_PILL[r.status] ?? ''}`}>{STATUS_TEXT[r.status] ?? r.status}</span>{' '}{tx('Sent')}{' '}{nzDateTime(r.submittedAt)}{' '}{tx('by')}{' '}{r.submittedBy}{r.source !== 'Portal' ? tx(' ({0} file)', r.source) : ''}{r.externalRef ? tx(' · rooms ref {0}', r.externalRef) : ''}</p>
      {r.declineReason && <p className="warn-box">{r.status === 'Declined' ? tx('Declined') : tx('Withdrawn')}: {r.declineReason}</p>}
      {r.waitlist && <p className="notice" role="status">{tx('On the waitlist (')}{r.waitlist.priority}{tx(', target')}{' '}{formatDate(r.waitlist.targetDate)}) – {r.waitlist.status === 'Booked' && r.waitlist.bookedFor ? tx('booked for {0}', formatDate(r.waitlist.bookedFor)) : r.waitlist.status.toLowerCase()}.
        {office && <> <Link to="/waitlist">{tx('Open the waitlist to book a date')}</Link></>}</p>}
      {msg && <p className="notice" role="status">{msg}</p>}
      {errors.length > 0 && <div className="error" role="alert"><ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul></div>}
      {r.flags.length > 0 && <div className="warn-box"><strong>{tx('Points to check')}</strong><ul>{r.flags.map((x: string) => <li key={x}>{x}</li>)}</ul></div>}
      <div className="form-grid">
        <div><h3>{tx('Patient')}</h3><p>{tx('NHI')}{' '}{r.nhi ?? '—'}{' '}{tx('· born')}{' '}{formatDate(r.dateOfBirth)} · {r.sex}<br />{[r.addressLine1, r.suburb, r.city, r.postcode].filter(Boolean).join(', ') || tx('No address')}<br />{r.mobilePhone ?? ''} {r.email ?? ''}{r.interpreterLanguage && <><br />{tx('Interpreter:')}{' '}{r.interpreterLanguage}</>}</p></div>
        <div><h3>{tx('Procedure')}</h3><p>{r.procedure}{r.laterality !== 'NotApplicable' ? ` (${r.laterality.toLowerCase()})` : ''}<br />{r.anaesthetic} · {r.durationMinutes}{' '}{tx('min ·')}{' '}{r.service} · {r.priority}<br />{r.specialist}</p></div>
        <div><h3>{tx('Funding and dates')}</h3><p>{FUNDERS.find(([k]) => k === r.funder)?.[1] ?? r.funder}{r.insurerName ? ` – ${r.insurerName}` : ''}{r.funderReference ? ` · ${r.funderReference}` : ''}<br />{r.earliestDate ? formatDate(r.earliestDate) : tx('any')} – {r.latestDate ? formatDate(r.latestDate) : tx('any')}{r.availability && <><br />{r.availability}</>}</p></div>
        <div><h3>{tx('Before surgery')}</h3><p>{r.weightKg ? tx('{0} kg', r.weightKg) : ''}{r.heightCm ? tx(' · {0} cm', r.heightCm) : ''}{r.bmi ? tx(' · BMI {0}', r.bmi) : ''}{r.asa ? tx(' · ASA {0}', r.asa) : ''}<br />{tx('Diabetic')}{' '}{yes(r.diabetic)}{' '}{tx('· sleep apnoea')}{' '}{yes(r.sleepApnoea)}{' '}{tx('· blood thinners')}{' '}{yes(r.anticoagulated)}{r.anticoagulantDetails ? ` (${r.anticoagulantDetails})` : ''}<br />{tx('Allergies:')}{' '}{r.allergies ?? tx('none sent')}{r.comorbidities && <><br />{r.comorbidities}</>}<br />{tx('Adult home overnight')}{' '}{yes(r.responsibleAdultArranged)}{' '}{tx('· consent')}{' '}{r.consentSigned ? tx('signed{0}', r.consentSignedOn ? ' ' + formatDate(r.consentSignedOn) : '') : tx('not signed')}</p></div>
        <div><h3>{tx('Rooms')}</h3><p>{r.roomsName ?? '—'}<br />{r.contactName}{r.contactPhone ? ` · ${r.contactPhone}` : ''}{r.contactEmail && <><br />{r.contactEmail}</>}</p></div>
      </div>
      {r.clinicalNotes && <><h3>{tx('Clinical notes')}</h3><p className="pre-wrap">{r.clinicalNotes}</p></>}
      <h3>{tx('Files')}</h3>
      {r.files.length === 0 ? <p className="muted">{tx('None.')}</p> : <ul className="plain">{r.files.map((x: any) => <li key={x.id}><a href={`${base}/${id}/files/${x.id}`} target="_blank" rel="noopener noreferrer">{x.fileName}</a> <span className="small muted">{x.category} · {Math.round(x.sizeBytes / 1024)}{' '}{tx('KB')}{x.filed ? tx(' · filed in the patient record') : ''}</span></li>)}</ul>}
      {open && <div className="row"><label>{tx('What is it')}<select value={fileCat} onChange={(e) => setFileCat(e.target.value)}>{CATEGORIES.map(([k, t]) => <option key={k} value={k}>{t}</option>)}</select></label>
        <label className="btn btn-light file-pick">{tx('Add a file…')}<input type="file" accept="application/pdf,image/jpeg,image/png,image/tiff,.pdf,.jpg,.jpeg,.png,.tif,.tiff" className="sr-only" onChange={(e) => { void addFile(e.target.files?.[0]); e.target.value = ''; }} /></label></div>}

      <h3>{tx('Messages')}</h3>
      {r.messages.length === 0 ? <p className="muted">{tx('No messages.')}</p> : <ul className="plain stack">{r.messages.map((m: any) => <li key={m.id} className={m.fromTds ? 'msg-tds' : 'msg-rooms'}><strong>{m.fromTds ? (office ? `TDS – ${m.author}` : m.author) : tx('Rooms – {0}', m.author)}</strong> <span className="small muted">{nzDateTime(m.at)}</span><div className="pre-wrap">{m.text}</div></li>)}</ul>}
      {open && <div className="stack"><label>{office ? tx('Question for the rooms') : tx('Message to the TDS booking office')}<textarea rows={2} value={text} onChange={(e) => setText(e.target.value)} /></label>
        <div><button className="btn btn-light" onClick={() => void act(() => api(`${base}/${id}/messages`, { body: { text } }), 'Message sent.')}>{office ? tx('Ask the rooms') : tx('Send message')}</button></div></div>}

      {office && open && <>
        <h3>{tx('Patient record')}</h3>
        {r.patient ? <p className="notice" role="status">{tx('Matched to')}{' '}<Link to={`/patients/${r.patient.id}`}>{r.patient.familyName.toUpperCase()}, {r.patient.givenNames}</Link> ({r.patient.mrn}{r.patient.nhi ? tx(', NHI {0}', r.patient.nhi) : ''}).</p> : <>
          {r.matches?.length > 0 ? <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Possible patient matches')}><table className="results compact"><thead><tr><th>{tx('Registered patient')}</th><th>{tx('NHI')}</th><th>{tx('Born')}</th><th>{tx('Why')}</th><th>{tx('Use')}</th></tr></thead>
            <tbody>{r.matches.map((m: any) => <tr key={m.id}><td>{m.familyName.toUpperCase()}, {m.givenNames} <span className="small muted">{m.mrn}</span></td><td>{m.nhi ?? '—'}</td><td>{formatDate(m.dateOfBirth)}</td><td className="small">{m.reason}</td>
              <td><button className="btn btn-light btn-small" onClick={() => void act(() => api(`${base}/${id}/match`, { body: { patientId: m.id } }), 'Patient matched.')}>{tx('Use')}{' '}{m.mrn}</button></td></tr>)}</tbody></table></div>
            : <p className="muted">{tx('No registered patient matches these details.')}</p>}
          <div className="row"><button className="btn btn-light" onClick={() => void register(false)}>{tx('Register as a new patient')}</button>
            {dupes && <button className="btn btn-light" onClick={() => void register(true)}>{tx('They are a different person – register')}</button>}</div>
        </>}
        <h3>{tx('Decision')}</h3>
        {acc && <div className="form-grid">
          <label className="span-all">{tx('Procedure for the waitlist')}<input value={acc.procedure} onChange={(e) => setAcc({ ...acc, procedure: e.target.value })} /></label>
          <label>{tx('Side')}<select value={acc.laterality} onChange={(e) => setAcc({ ...acc, laterality: e.target.value })}><option value="NotApplicable">{tx('Not applicable')}</option><option value="Left">{tx('Left')}</option><option value="Right">{tx('Right')}</option><option value="Bilateral">{tx('Both')}</option></select></label>
          <label>{tx('Anaesthetic')}<select value={acc.anaesthetic} onChange={(e) => setAcc({ ...acc, anaesthetic: e.target.value })}>{['General', 'Sedation', 'Regional', 'Local', 'None'].map((a) => <option key={a} value={a}>{a}</option>)}</select></label>
          <label>{tx('Minutes')}<input value={acc.durationMinutes} onChange={(e) => setAcc({ ...acc, durationMinutes: e.target.value })} inputMode="numeric" /></label>
          <label>{tx('Urgency')}<select value={acc.priority} onChange={(e) => setAcc({ ...acc, priority: e.target.value })}><option value="Routine">{tx('Routine')}</option><option value="SemiUrgent">{tx('Semi-urgent')}</option><option value="Urgent">{tx('Urgent')}</option></select></label>
          <label className="span-all">{tx('Note for the waitlist')}<input value={acc.notes} onChange={(e) => setAcc({ ...acc, notes: e.target.value })} /></label>
        </div>}
        <div className="row"><button className="btn btn-primary" disabled={!r.patientMatched} title={r.patientMatched ? undefined : tx('Match or register the patient first')}
          onClick={() => void act(() => api(`${base}/${id}/accept`, { body: { ...acc, durationMinutes: num(acc.durationMinutes) ?? 0 } }), 'Accepted onto the waitlist. The rooms can see this in the portal.')}>{tx('Accept onto the waitlist')}</button></div>
        <div className="row"><label>{tx('Reason for declining')}<input value={reason} onChange={(e) => setReason(e.target.value)} /></label>
          <button className="btn btn-light" onClick={() => void act(() => api(`${base}/${id}/decline`, { body: { reason } }), 'Declined. The rooms can see the reason in the portal.')}>{tx('Decline the request')}</button></div>
      </>}
      {!office && open && <div className="row"><label>{tx('Reason for withdrawing')}<input value={reason} onChange={(e) => setReason(e.target.value)} /></label>
        <button className="btn btn-light" onClick={() => void act(() => api(`${base}/${id}/withdraw`, { body: { reason } }), 'Request withdrawn.')}>{tx('Withdraw the request')}</button></div>}
    </section>
  );
}
