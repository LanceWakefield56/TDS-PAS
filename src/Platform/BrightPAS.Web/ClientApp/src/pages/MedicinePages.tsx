import { useState } from 'react';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import PatientPicker from '../components/PatientPicker';
import { day, Form, num, post, Table, useFrame, useLoad, usePatient, warn } from '../components/SpecKit';
import { tx } from '../i18n';

// Medical specialties 2 (0.71.0, ADR 0088): renal dialysis, blood bank and transfusion, cardiology, general medicine scores.
// BrightPAS suggests; clinicians decide.

const yesNo = (v: boolean) => (v ? tx('Yes') : tx('No'));
const flags = (keys: [string, string][]) => keys.map(([k, l]) => ({ k, label: l, type: 'check' as const }));
const answers = (v: Record<string, string>) => Object.fromEntries(Object.entries(v).filter(([k]) => k !== 'kind'));

// ---------------- Renal ----------------
export function Renal() {
  const { can } = useSession();
  const write = can(Perm.RenWrite);
  const f = useFrame('day', [['day', 'Today’s dialysis'], ['all', 'Dialysis patients'], ['patient', 'Patient']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Renal dialysis')}</h1><p className="muted">{tx('Dialysis patients, today’s chairs and sessions with URR, Kt/V and warnings. Targets are suggestions for the renal team to check.')}</p></div>
      {f.head}{f.note}
      {f.current === 'day' && <RenDay tick={f.tick} onOpen={open} />}
      {f.current === 'all' && <RenAll tick={f.tick} onOpen={open} />}
      {f.current === 'patient' && <RenPatient id={f.params.get('patient')} write={write} tick={f.tick} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

function RenDay({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any>('/api/renal/day', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.patients.length === 0 ? <p>{tx('Nobody is due for dialysis today.')}</p> : (
        <Table label="Today’s dialysis" heads={['Shift', 'Chair', 'Patient', 'Type', 'Dry weight (kg)', 'Session', 'Warning signs', 'Actions']}>
          {data.patients.map((p: any) => <tr key={p.id}><td>{p.shift ?? '–'}</td><td>{p.chair ?? '–'}</td><td>{p.patient}</td><td>{tx(p.modality)}</td><td>{p.dryWeightKg}</td>
            <td>{p.session ? `${tx('Done')} · URR ${p.session.urr ?? '–'}% · Kt/V ${p.session.ktV ?? '–'}` : <span className="pill">{tx('Due')}</span>}</td><td>{warn(p.session?.warnings)}</td>
            <td><button className="btn btn-light btn-small" onClick={() => onOpen(p.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function RenAll({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/renal/patients', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('No dialysis patients.')}</p> : (
        <Table label="Dialysis patients" heads={['Patient', 'Type', 'Access', 'Days', 'Shift', 'Chair', 'Status', 'Actions']}>
          {data.map((p) => <tr key={p.id}><td>{p.patient}</td><td>{tx(p.modality)}</td><td>{p.access}</td><td>{p.days || '–'}</td><td>{p.shift ?? '–'}</td><td>{p.chair ?? '–'}</td><td>{tx(p.status)}</td>
            <td><button className="btn btn-light btn-small" onClick={() => onOpen(p.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

function RenPatient({ id, write, tick, setForm }: { id: string | null; write: boolean; tick: number; setForm: (f: Form) => void }) {
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any>(patient ? `/api/renal/patients/${patient.id}` : null, tick);
  const r = data?.renal;
  const setup = () => setForm({
    title: tx('Dialysis details'), button: 'Save dialysis details',
    fields: [{ k: 'mod', label: 'Dialysis type', type: 'select', options: [['Haemodialysis', 'Haemodialysis'], ['Haemodiafiltration', 'Haemodiafiltration'], ['Peritoneal', 'Peritoneal dialysis']], initial: r?.modality },
      { k: 'access', label: 'Access (e.g. left arm fistula)', initial: r?.access ?? '' }, { k: 'dry', label: 'Dry weight (kg)', type: 'number', initial: r ? String(r.dryWeightKg) : '' },
      { k: 'days', label: 'Days (e.g. Mon,Wed,Fri)', initial: r?.days ?? 'Mon,Wed,Fri' }, { k: 'shift', label: 'Shift', initial: r?.shift ?? '' }, { k: 'chair', label: 'Chair', initial: r?.chair ?? '' },
      { k: 'status', label: 'Status', type: 'select', options: [['Active', 'On dialysis'], ['Transplanted', 'Transplanted'], ['Stopped', 'Stopped'], ['Died', 'Died']], initial: r?.status ?? 'Active' }, { k: 'notes', label: 'Notes', type: 'textarea', initial: r?.notes ?? '' }],
    send: (v) => post('/api/renal/patients', { patientId: patient!.id, modality: v.mod, access: v.access, dryWeightKg: num(v.dry) ?? 0, days: v.days, shift: v.shift, chair: v.chair, notes: v.notes, status: v.status }),
  });
  const session = () => setForm({
    title: tx('Dialysis session'), button: 'Save session',
    fields: [{ k: 'date', label: 'Date', type: 'date' }, { k: 'chair', label: 'Chair', initial: r?.chair ?? '' }, { k: 'pre', label: 'Weight before (kg)', type: 'number' }, { k: 'postW', label: 'Weight after (kg)', type: 'number' },
      { k: 'min', label: 'Minutes', type: 'number', initial: '240' }, { k: 'ps', label: 'Systolic BP before', type: 'number' }, { k: 'qs', label: 'Systolic BP after', type: 'number' },
      { k: 'pu', label: 'Urea before (mmol/L)', type: 'number' }, { k: 'qu', label: 'Urea after (mmol/L)', type: 'number' }, { k: 'comp', label: 'Complications', type: 'textarea' }],
    send: (v) => post(`/api/renal/patients/${r.id}/sessions`, { date: v.date, chair: v.chair, preWeightKg: num(v.pre) ?? 0, postWeightKg: num(v.postW) ?? 0, minutes: num(v.min) ?? 0, preSystolic: num(v.ps), postSystolic: num(v.qs), preUrea: num(v.pu), postUrea: num(v.qu), complications: v.comp }),
  });
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {write && <div className="row"><button className="btn" onClick={setup}>{r ? tx('Change dialysis details') : tx('Start dialysis care')}</button>{r?.status === 'Active' && <button className="btn btn-light" onClick={session}>{tx('Record session')}</button>}</div>}
        {!r && <p>{tx('Not a dialysis patient.')}</p>}
        {r && <section className="card stack">
          <h2>{tx(r.modality)} <span className="muted small">{r.access} · {tx('dry weight')} {r.dryWeightKg} kg · {r.days} {r.shift ?? ''} · {tx(r.status)}</span></h2>
          {r.sessions.length === 0 ? <p>{tx('No sessions yet.')}</p> : (
            <Table label="Dialysis sessions" heads={['Date', 'Weight before/after', 'Minutes', 'BP before/after', 'URR %', 'Kt/V', 'Warning signs']}>
              {r.sessions.map((s: any) => <tr key={s.id}><td>{day(s.date)}</td><td>{s.preWeightKg} / {s.postWeightKg}</td><td>{s.minutes}</td><td>{s.preSystolic ?? '–'} / {s.postSystolic ?? '–'}</td><td>{s.urr ?? '–'}</td><td>{s.ktV ?? '–'}</td><td>{warn(s.warnings)}</td></tr>)}
            </Table>
          )}
        </section>}
      </>}
    </section>
  );
}

// ---------------- Blood bank ----------------
export function BloodBank() {
  const f = useFrame('active', [['active', 'Transfusions in progress'], ['stock', 'Blood stock'], ['patient', 'Patient']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Blood bank and transfusion')}</h1><p className="muted">{tx('Group and screen, blood stock, issue of compatible units only, two-person bedside check and transfusion observations.')}</p></div>
      {f.head}{f.note}
      {f.current === 'active' && <BbActive tick={f.tick} onOpen={open} setForm={f.setForm} />}
      {f.current === 'stock' && <BbStock tick={f.tick} setForm={f.setForm} />}
      {f.current === 'patient' && <BbPatient id={f.params.get('patient')} tick={f.tick} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

const obsForm = (t: any): Form => ({
  title: tx('Transfusion observations'), button: 'Save observations',
  fields: [{ k: 'stage', label: 'When', type: 'select', options: [['Before', 'Before'], ['15 minutes', '15 minutes'], ['Hourly', 'Hourly'], ['End', 'End']] }, { k: 'temp', label: 'Temperature (°C)', type: 'number' },
    { k: 'pulse', label: 'Pulse', type: 'number' }, { k: 'sys', label: 'Systolic BP', type: 'number' }, { k: 'resp', label: 'Breathing rate', type: 'number' }],
  send: (v) => post(`/api/bloodbank/transfusions/${t.id}/observations`, { stage: v.stage, temperature: num(v.temp), pulse: num(v.pulse), systolic: num(v.sys), respRate: num(v.resp) }),
});
const startForm = (t: any): Form => ({
  title: tx('Bedside check'), button: 'Start transfusion',
  fields: [{ k: 'second', label: 'Second checker (user name)' }, { k: 'pn', label: 'NHI or MRN read from the wristband' }, { k: 'un', label: 'Unit number read from the bag' }],
  send: (v) => post(`/api/bloodbank/transfusions/${t.id}/start`, { secondChecker: v.second, patientNumberRead: v.pn, unitNumberRead: v.un }),
});
const finishForm = (t: any): Form => ({
  title: tx('End transfusion'), button: 'Save',
  fields: [{ k: 'done', label: 'What happened', type: 'select', options: t.status === 'Issued' ? [['return', 'Not started – return the unit']] : [['done', 'Completed'], ['stop', 'Stopped']] },
    { k: 'vol', label: 'Volume given (ml)', type: 'number' }, { k: 'reaction', label: 'Reaction (if any)', type: 'textarea' }, { k: 'note', label: 'Note', type: 'textarea' }],
  send: (v) => post(`/api/bloodbank/transfusions/${t.id}/finish`, { completed: v.done === 'done', volumeMl: num(v.vol), reaction: v.reaction, note: v.note }),
});

function TransfusionRows({ rows, setForm, showPatient }: { rows: any[]; setForm: (f: Form) => void; showPatient: boolean }) {
  const { can } = useSession();
  const give = can(Perm.BbTransfuse);
  return (
    <Table label="Transfusions" heads={[...(showPatient ? ['Patient'] : []), 'Unit', 'Product', 'Status', 'Issued', 'Checked by', 'Latest observations', 'Actions']}>
      {rows.map(({ transfusion: t, patient }: any) => {
        const last = [...t.observations].sort((a: any, b: any) => (a.at < b.at ? -1 : a.at > b.at ? 1 : 0)).pop();
        const live = t.status === 'Issued' || t.status === 'Started';
        return (
          <tr key={t.id}>{showPatient && <td>{patient}</td>}<td>{t.unitNumber}</td><td>{tx(t.product)}</td><td>{tx(t.status)}{t.reaction && <div className="small">{t.reaction}</div>}</td><td>{nzDateTime(t.issuedAt)}</td>
            <td>{t.checkedBy ? `${t.checkedBy} + ${t.secondCheckBy}` : '–'}</td><td>{last ? <>{tx(last.stage)} {last.temperature ?? '–'}° {last.pulse ?? '–'} {last.systolic ?? '–'} {warn(last.warnings)}</> : '–'}</td>
            <td className="row">{give && live && <>
              {t.status === 'Issued' && <button className="btn btn-small" onClick={() => setForm(startForm(t))}>{tx('Bedside check')}</button>}
              <button className="btn btn-light btn-small" onClick={() => setForm(obsForm(t))}>{tx('Observations')}</button>
              <button className="btn btn-light btn-small" onClick={() => setForm(finishForm(t))}>{tx('End transfusion')}</button>
            </>}</td></tr>
        );
      })}
    </Table>
  );
}

function BbActive({ tick, onOpen, setForm }: { tick: number; onOpen: (id: string) => void; setForm: (f: Form) => void }) {
  const { data, error } = useLoad<any[]>('/api/bloodbank/active', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {data.length === 0 ? <p>{tx('No transfusions in progress.')}</p> : <TransfusionRows rows={data} setForm={setForm} showPatient />}
      {data.length > 0 && <div className="row">{[...new Set(data.map((r) => r.transfusion.patientId))].map((pid) => <button key={pid as string} className="btn btn-light btn-small" onClick={() => onOpen(pid as string)}>{tx('Open patient')} {data.find((r) => r.transfusion.patientId === pid)?.patient}</button>)}</div>}
    </section>
  );
}

function BbStock({ tick, setForm }: { tick: number; setForm: (f: Form) => void }) {
  const { can } = useSession();
  const lab = can(Perm.BbLab);
  const { data, error } = useLoad<any[]>('/api/bloodbank/stock', tick);
  const groups: [string, string][] = ['O Neg', 'O Pos', 'A Neg', 'A Pos', 'B Neg', 'B Pos', 'AB Neg', 'AB Pos'].map((g) => [g, g]);
  const receive = () => setForm({
    title: tx('Receive a unit'), button: 'Receive unit',
    fields: [{ k: 'num', label: 'Unit number' }, { k: 'prod', label: 'Product', type: 'select', options: [['RedCells', 'Red cells'], ['Plasma', 'Plasma'], ['Platelets', 'Platelets'], ['Cryoprecipitate', 'Cryoprecipitate']] },
      { k: 'grp', label: 'Blood group', type: 'select', options: groups }, { k: 'exp', label: 'Expires', type: 'date' }],
    send: (v) => post('/api/bloodbank/units', { unitNumber: v.num, product: v.prod, bloodGroup: v.grp, expires: v.exp }),
  });
  const discard = (u: any) => setForm({ title: `${tx('Discard unit')} ${u.unitNumber}`, button: 'Discard unit', fields: [{ k: 'r', label: 'Reason', type: 'textarea' }], send: (v) => post(`/api/bloodbank/units/${u.id}/discard`, { reason: v.r }) });
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      {lab && <div className="row"><button className="btn" onClick={receive}>{tx('Receive a unit')}</button></div>}
      {data.length === 0 ? <p>{tx('No blood in stock.')}</p> : (
        <Table label="Blood stock" heads={['Unit', 'Product', 'Group', 'Expires', 'Status', 'Actions']}>
          {data.map((u) => <tr key={u.id}><td>{u.unitNumber}</td><td>{tx(u.product)}</td><td>{u.bloodGroup}</td><td>{day(u.expires)}{u.expiringSoon && <span className="pill amber">{tx('Expires soon')}</span>}</td><td>{tx(u.status)}</td>
            <td>{lab && <button className="btn btn-light btn-small" onClick={() => discard(u)}>{tx('Discard unit')}</button>}</td></tr>)}
        </Table>
      )}
    </section>
  );
}

function BbPatient({ id, tick, setForm }: { id: string | null; tick: number; setForm: (f: Form) => void }) {
  const { can } = useSession();
  const lab = can(Perm.BbLab);
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any>(patient ? `/api/bloodbank/patients/${patient.id}` : null, tick);
  const [offer, setOffer] = useState<{ problem: string | null; units: any[] } | null>(null);
  const [offerError, setOfferError] = useState<string | null>(null);
  const groups: [string, string][] = ['O Neg', 'O Pos', 'A Neg', 'A Pos', 'B Neg', 'B Pos', 'AB Neg', 'AB Pos'].map((g) => [g, g]);
  const group = () => setForm({
    title: tx('Group and screen result'), button: 'Save result',
    fields: [{ k: 'grp', label: 'Blood group', type: 'select', options: groups }, { k: 'ab', label: 'Antibodies found', type: 'check' }, { k: 'abs', label: 'Antibodies' }, { k: 'at', label: 'Sample taken', type: 'datetime' }, { k: 'sr', label: 'Special requirements (e.g. irradiated)' }],
    send: (v) => post('/api/bloodbank/groups', { patientId: patient!.id, bloodGroup: v.grp, antibodiesFound: v.ab === 'true', antibodies: v.abs, sampleAt: new Date(v.at).toISOString(), specialRequirements: v.sr }),
  });
  const find = async (product: string) => { setOfferError(null); try { setOffer(await api(`/api/bloodbank/patients/${patient!.id}/compatible?product=${product}`)); } catch (e) { setOfferError(errText(e)); } };
  const issue = (u: any) => setForm({ title: `${tx('Issue unit')} ${u.unitNumber}`, button: 'Issue unit', fields: [{ k: 'ind', label: 'Reason for transfusion', type: 'textarea' }], send: async (v) => { const r = await post('/api/bloodbank/issue', { patientId: patient!.id, unitId: u.id, indication: v.ind }); setOffer(null); return r; } });
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        <section className="card stack">
          <h2>{tx('Blood group')}: {data.group ? `${data.group.bloodGroup}` : tx('not known')} {data.group && <span className="muted small">{tx('valid until')} {nzDateTime(data.group.validUntil)}{data.group.antibodiesFound && ` · ${tx('antibodies')}: ${data.group.antibodies}`}</span>}</h2>
          {data.warning && <div className="notice" role="status">{tx(data.warning)}</div>}
          {lab && <div className="row"><button className="btn" onClick={group}>{tx('Group and screen result')}</button>
            {['RedCells', 'Plasma', 'Platelets', 'Cryoprecipitate'].map((p) => <button key={p} className="btn btn-light" onClick={() => find(p)}>{tx('Find')} {tx(p === 'RedCells' ? 'red cells' : p.toLowerCase())}</button>)}</div>}
          {offerError && <div className="error" role="alert">{offerError}</div>}
          {offer && (offer.problem ? <div className="error" role="alert">{tx(offer.problem)}</div> : offer.units.length === 0 ? <p>{tx('No compatible units in stock.')}</p> : (
            <Table label="Compatible units" heads={['Unit', 'Product', 'Group', 'Expires', 'Actions']}>
              {offer.units.map((u) => <tr key={u.id}><td>{u.unitNumber}</td><td>{tx(u.product)}</td><td>{u.bloodGroup}</td><td>{day(u.expires)}</td><td><button className="btn btn-small" onClick={() => issue(u)}>{tx('Issue unit')}</button></td></tr>)}
            </Table>
          ))}
        </section>
        <section className="card stack"><h2>{tx('Transfusions')}</h2>
          {data.transfusions.length === 0 ? <p>{tx('No transfusions.')}</p> : <TransfusionRows rows={data.transfusions.map((t: any) => ({ transfusion: t }))} setForm={setForm} showPatient={false} />}
        </section>
      </>}
    </section>
  );
}

// ---------------- Cardiology ----------------
export function Cardiology() {
  const f = useFrame('recent', [['recent', 'Recent tests'], ['devices', 'Device checks due'], ['patient', 'Patient']]);
  const open = (id: string) => f.setParams({ tab: 'patient', patient: id });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Cardiology')}</h1><p className="muted">{tx('Cardiac tests and procedures, implanted devices with checks due, and stroke, bleeding and chest pain scores.')}</p></div>
      {f.head}{f.note}
      {f.current === 'recent' && <CardRecent tick={f.tick} onOpen={open} />}
      {f.current === 'devices' && <CardDevicesDue tick={f.tick} onOpen={open} setForm={f.setForm} />}
      {f.current === 'patient' && <CardPatient id={f.params.get('patient')} tick={f.tick} setForm={f.setForm} />}
      {f.modal}
    </div>
  );
}

const KIND_NAMES: Record<string, string> = { Ecg: 'ECG', Echo: 'Echo', ExerciseTest: 'Exercise test', Holter: 'Holter', Angiogram: 'Angiogram', Pci: 'PCI (stent)', Pacemaker: 'Pacemaker', Icd: 'ICD', Cardioversion: 'Cardioversion', Ablation: 'Ablation' };

function CardRecent({ tick, onOpen }: { tick: number; onOpen: (id: string) => void }) {
  const { data, error } = useLoad<any[]>('/api/cardiology/recent', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      <p className="muted">{tx('Last 30 days.')}</p>
      {data.length === 0 ? <p>{tx('No tests recorded.')}</p> : (
        <Table label="Recent tests" heads={['Date', 'Patient', 'Test', 'LVEF', 'Findings', 'Warning signs', 'Actions']}>
          {data.map(({ procedure: p, patient }) => <tr key={p.id}><td>{day(p.date)}</td><td>{patient}</td><td>{tx(KIND_NAMES[p.kind] ?? p.kind)}</td><td>{p.lvef ?? '–'}</td><td>{p.findings}</td><td>{warn(p.warnings)}</td>
            <td><button className="btn btn-light btn-small" onClick={() => onOpen(p.patientId)}>{tx('Open patient')}</button></td></tr>)}
        </Table>
      )}
    </section>
  );
}

const checkedForm = (d: any): Form => ({ title: `${tx('Device checked')} ${d.serial}`, button: 'Save check', fields: [{ k: 'on', label: 'Checked on', type: 'date' }], send: (v) => post(`/api/cardiology/devices/${d.id}/checked`, { on: v.on }) });

function CardDevicesDue({ tick, onOpen, setForm }: { tick: number; onOpen: (id: string) => void; setForm: (f: Form) => void }) {
  const { can } = useSession();
  const { data, error } = useLoad<any[]>('/api/cardiology/devices/due', tick);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!data) return null;
  return (
    <section className="card stack">
      <p className="muted">{tx('Device checks due in the next 30 days or overdue.')}</p>
      {data.length === 0 ? <p>{tx('No device checks due.')}</p> : (
        <Table label="Device checks due" heads={['Due', 'Patient', 'Device', 'Serial', 'MRI conditional', 'Actions']}>
          {data.map(({ device: d, patient }) => <tr key={d.id}><td>{day(d.nextCheck)}</td><td>{patient}</td><td>{d.kind} · {d.maker} {d.model}</td><td>{d.serial}</td><td>{yesNo(d.mriConditional)}</td>
            <td className="row"><button className="btn btn-light btn-small" onClick={() => onOpen(d.patientId)}>{tx('Open patient')}</button>{can(Perm.CardWrite) && <button className="btn btn-light btn-small" onClick={() => setForm(checkedForm(d))}>{tx('Device checked')}</button>}</td></tr>)}
        </Table>
      )}
    </section>
  );
}

function CardPatient({ id, tick, setForm }: { id: string | null; tick: number; setForm: (f: Form) => void }) {
  const { can } = useSession();
  const write = can(Perm.CardWrite);
  const [patient, setPatient] = usePatient(id);
  const { data, error } = useLoad<any>(patient ? `/api/cardiology/patients/${patient.id}` : null, tick);
  const proc = () => setForm({
    title: tx('Test or procedure'), button: 'Save test',
    fields: [{ k: 'kind', label: 'Test or procedure', type: 'select', options: Object.entries(KIND_NAMES) }, { k: 'date', label: 'Date', type: 'date' }, { k: 'rhythm', label: 'Rhythm' }, { k: 'lvef', label: 'LVEF (%)', type: 'number' },
      { k: 'find', label: 'Findings', type: 'textarea' }, { k: 'op', label: 'Done by' }],
    send: (v) => post('/api/cardiology/procedures', { patientId: patient!.id, kind: v.kind, date: v.date, rhythm: v.rhythm, lvef: num(v.lvef), findings: v.find, operator: v.op }),
  });
  const device = () => setForm({
    title: tx('Implanted device'), button: 'Save device',
    fields: [{ k: 'kind', label: 'Device', type: 'select', options: [['Pacemaker', 'Pacemaker'], ['ICD', 'ICD'], ['CRT', 'CRT'], ['Loop recorder', 'Loop recorder']] }, { k: 'maker', label: 'Maker' }, { k: 'model', label: 'Model' }, { k: 'serial', label: 'Serial number' },
      { k: 'imp', label: 'Implanted', type: 'date' }, { k: 'mri', label: 'MRI conditional', type: 'check' }, { k: 'every', label: 'Check every (months)', type: 'number', initial: '12' }],
    send: (v) => post('/api/cardiology/devices', { id: null, patientId: patient!.id, kind: v.kind, maker: v.maker, model: v.model, serial: v.serial, implanted: v.imp, mriConditional: v.mri === 'true', checkMonths: num(v.every) ?? 12, lastCheck: null, isActive: true, note: null }),
  });
  const SCORE_FORMS: Record<string, [string, NonNullable<Form>]> = {
    Cha2ds2Vasc: ['CHA₂DS₂-VASc', { title: 'CHA₂DS₂-VASc', button: 'Work out score', fields: flags([['chf', 'Heart failure'], ['hypertension', 'High blood pressure'], ['diabetes', 'Diabetes'], ['stroke', 'Stroke, TIA or clot'], ['vascular', 'Vascular disease']]), send: (v) => post('/api/cardiology/scores', { patientId: patient!.id, kind: 'Cha2ds2Vasc', answers: answers(v) }) }],
    HasBled: ['HAS-BLED', { title: 'HAS-BLED', button: 'Work out score', fields: flags([['hypertension', 'Uncontrolled high blood pressure'], ['renal', 'Abnormal kidney function'], ['liver', 'Abnormal liver function'], ['stroke', 'Stroke'], ['bleeding', 'Bleeding history'], ['labileInr', 'Unstable INR'], ['drugs', 'Antiplatelets or NSAIDs'], ['alcohol', 'Alcohol 8+ drinks a week']]), send: (v) => post('/api/cardiology/scores', { patientId: patient!.id, kind: 'HasBled', answers: answers(v) }) }],
    Heart: ['HEART', { title: 'HEART score', button: 'Work out score', fields: [['history', 'History (0 slightly, 1 moderately, 2 highly suspicious)'], ['ecg', 'ECG (0 normal, 1 non-specific, 2 ST deviation)'], ['riskFactors', 'Risk factors (0 none, 1 one or two, 2 three or more)'], ['troponin', 'Troponin (0 normal, 1 up to 3×, 2 over 3×)']].map(([k, l]) => ({ k, label: l, type: 'select' as const, options: [['0', '0'], ['1', '1'], ['2', '2']] as [string, string][] })), send: (v) => post('/api/cardiology/scores', { patientId: patient!.id, kind: 'Heart', answers: answers(v) }) }],
  };
  return (
    <section className="stack">
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {write && <div className="row"><button className="btn" onClick={proc}>{tx('Add test or procedure')}</button><button className="btn btn-light" onClick={device}>{tx('Add device')}</button>
          {Object.entries(SCORE_FORMS).map(([k, [l, form]]) => <button key={k} className="btn btn-light" onClick={() => setForm({ ...form, title: tx(form.title) })}>{l}</button>)}</div>}
        <section className="card stack"><h2>{tx('Tests and procedures')}</h2>
          {data.procedures.length === 0 ? <p>{tx('None recorded.')}</p> : <Table label="Tests and procedures" heads={['Date', 'Test', 'Rhythm', 'LVEF', 'Findings', 'Warning signs']}>
            {data.procedures.map((p: any) => <tr key={p.id}><td>{day(p.date)}</td><td>{tx(KIND_NAMES[p.kind] ?? p.kind)}</td><td>{p.rhythm ?? '–'}</td><td>{p.lvef ?? '–'}</td><td>{p.findings}</td><td>{warn(p.warnings)}</td></tr>)}
          </Table>}
        </section>
        {data.devices.length > 0 && <section className="card stack"><h2>{tx('Devices')}</h2>
          <Table label="Devices" heads={['Device', 'Serial', 'Implanted', 'Next check', 'MRI conditional', 'Actions']}>
            {data.devices.map((d: any) => <tr key={d.id}><td>{d.kind} · {d.maker} {d.model}</td><td>{d.serial}</td><td>{day(d.implanted)}</td><td>{day(d.nextCheck)}</td><td>{yesNo(d.mriConditional)}</td><td>{write && <button className="btn btn-light btn-small" onClick={() => setForm(checkedForm(d))}>{tx('Device checked')}</button>}</td></tr>)}
          </Table></section>}
        {data.scores.length > 0 && <section className="card stack"><h2>{tx('Scores')}</h2>
          <Table label="Scores" heads={['When', 'Score', 'Result', 'Advice']}>
            {data.scores.map((s: any) => <tr key={s.id}><td>{nzDateTime(s.at)}</td><td>{SCORE_FORMS[s.kind]?.[0] ?? s.kind}</td><td>{s.score}</td><td>{s.advice}</td></tr>)}
          </Table></section>}
      </>}
    </section>
  );
}

// ---------------- General medicine ----------------
export function GeneralMedicine() {
  const { can } = useSession();
  const f = useFrame('patient', [['patient', 'Patient scores']]);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const { data, error } = useLoad<any[]>(patient ? `/api/medscores/patients/${patient.id}` : null, f.tick);
  const send = (kind: string) => (v: Record<string, string>) => post('/api/medscores/scores', { patientId: patient!.id, kind, answers: answers(v) });
  const n = (k: string, label: string) => ({ k, label, type: 'number' as const });
  const FORMS: Record<string, [string, NonNullable<Form>]> = {
    Curb65: ['CURB-65', { title: 'CURB-65 (pneumonia)', button: 'Work out score', fields: [...flags([['confusion', 'New confusion']]), n('urea', 'Urea (mmol/L)'), n('resp', 'Breathing rate'), n('systolic', 'Systolic BP'), n('diastolic', 'Diastolic BP')], send: send('Curb65') }],
    Abcd2: ['ABCD²', { title: 'ABCD² (TIA)', button: 'Work out score', fields: [n('systolic', 'Systolic BP'), n('diastolic', 'Diastolic BP'), ...flags([['weakness', 'One-sided weakness'], ['speechOnly', 'Speech problem without weakness'], ['diabetes', 'Diabetes']]), n('minutes', 'How long it lasted (minutes)')], send: send('Abcd2') }],
    ChildPugh: ['Child-Pugh', { title: 'Child-Pugh (liver)', button: 'Work out score', fields: [n('bilirubin', 'Bilirubin (µmol/L)'), n('albumin', 'Albumin (g/L)'), n('inr', 'INR'), { k: 'ascites', label: 'Ascites', type: 'select', options: [['0', 'None'], ['1', 'Mild'], ['2', 'Moderate to severe']] }, { k: 'encephalopathy', label: 'Encephalopathy', type: 'select', options: [['0', 'None'], ['1', 'Mild'], ['2', 'Moderate to severe']] }], send: send('ChildPugh') }],
    Egfr: ['eGFR', { title: 'eGFR (CKD-EPI 2021)', button: 'Work out score', fields: [n('creatinine', 'Creatinine (µmol/L)')], send: send('Egfr') }],
    WellsPe: ['Wells PE', { title: 'Wells score (PE)', button: 'Work out score', fields: flags([['dvtSigns', 'Signs of DVT'], ['peMostLikely', 'PE is the most likely diagnosis'], ['hr100', 'Heart rate over 100'], ['immobile', 'Immobile or surgery in last 4 weeks'], ['previous', 'Previous DVT or PE'], ['haemoptysis', 'Coughing blood'], ['cancer', 'Cancer']]), send: send('WellsPe') }],
  };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('General medicine scores')}</h1><p className="muted">{tx('Scores for respiratory, stroke, liver, kidney and clotting care, worked out from the patient’s age and sex and kept in their record. The clinician decides.')}</p></div>
      {f.note}
      <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
      {error && <div className="error" role="alert">{error}</div>}
      {patient && data && <>
        {can(Perm.MedScore) && <div className="row">{Object.entries(FORMS).map(([k, [l, form]]) => <button key={k} className="btn btn-light" onClick={() => f.setForm({ ...form, title: tx(form.title) })}>{l}</button>)}</div>}
        <section className="card stack">
          {data.length === 0 ? <p>{tx('No scores yet.')}</p> : <Table label="Scores" heads={['When', 'Score', 'Value', 'Result', 'Advice', 'By']}>
            {data.map((s) => <tr key={s.id}><td>{nzDateTime(s.at)}</td><td>{FORMS[s.kind]?.[0] ?? s.kind}</td><td>{s.value}</td><td>{s.result}</td><td>{s.advice}</td><td>{s.by}</td></tr>)}
          </Table>}
        </section>
      </>}
      {f.modal}
    </div>
  );
}
