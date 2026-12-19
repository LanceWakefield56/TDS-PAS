import { useState } from 'react';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import PatientPicker from '../components/PatientPicker';
import { Field, post, Table, useFrame, useLoad, usePatient, warn } from '../components/SpecKit';
import { tx } from '../i18n';

// Surgical and clinic packs (0.72.0, ADR 0089): one page for every specialty pack. The forms come from the server catalogue.

type PackField = { key: string; label: string; type: 'number' | 'select' | 'check' | 'text'; options: [string, string][] | null; min: number | null; max: number | null; required: boolean };
type PackForm = { code: string; name: string; help: string; fields: PackField[] };
type Pack = { code: string; name: string; specialty: string; isOn: boolean; forms: PackForm[] };
type PackRecord = { id: string; patientId: string; patient?: string; pack: string; form: string; score: number | null; result: string; warnings: string | null; note: string | null; at: string; by: string };

const toField = (f: PackField): Field => ({ k: f.key, label: f.required || f.type === 'check' ? f.label : `${f.label} (${tx('optional')})`, type: f.type, options: f.options ?? undefined });

export default function Packs() {
  const { can } = useSession();
  const tabs: [string, string][] = [['patient', 'Patient'], ['recent', 'Recent'], ...(can(Perm.PacksManage) ? [['settings', 'Packs in use'] as [string, string]] : [])];
  const f = useFrame('patient', tabs);
  const [ver, setVer] = useState(0);
  const [saveError, setSaveError] = useState<string | null>(null);
  const { data: packs, error } = useLoad<Pack[]>('/api/packs/catalogue', f.tick + ver);
  const on = (packs ?? []).filter((p) => p.isOn);
  const pack = on.find((p) => p.code === f.params.get('pack')) ?? on[0];
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const forPatient = useLoad<PackRecord[]>(patient && pack ? `/api/packs/patients/${patient.id}?pack=${pack.code}` : null, f.tick);
  const recent = useLoad<PackRecord[]>(f.current === 'recent' && pack ? `/api/packs/recent/${pack.code}` : null, f.tick);
  const formName = (code: string) => pack?.forms.find((x) => x.code === code)?.name ?? code;
  const choose = (code: string) => { const p = new URLSearchParams(f.params); p.set('pack', code); f.setParams(p); };

  const open = (form: PackForm) => f.setForm({
    title: tx(form.name),
    button: 'Save',
    fields: [...form.fields.map(toField), { k: 'note', label: 'Note (optional)', type: 'textarea' }],
    send: async (v) => {
      const answers = Object.fromEntries(form.fields.map((x) => [x.key, v[x.key] ?? '']));
      const r = await post('/api/packs/records', { patientId: patient!.id, pack: pack!.code, form: form.code, answers, note: v.note || null }) as { result: string; warnings: string | null };
      return r.warnings ? { warnings: `${r.result}. ${r.warnings}` } : { advice: r.result, result: '' };
    },
  });

  const setOn = async (code: string, isOn: boolean) => {
    setSaveError(null);
    try { await api(`/api/packs/settings/${code}`, { body: { isOn } }); setVer((n) => n + 1); } catch (e) { setSaveError(errText(e)); }
  };

  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Specialty packs')}</h1><p className="muted">{tx('Forms and scores for surgical and clinic specialties, kept in the patient’s record. BrightPAS works out the score and flags warning signs; the clinician decides.')}</p></div>
      {f.head}
      {f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {packs && f.current !== 'settings' && (on.length === 0 ? <p>{tx('No packs are turned on.')}</p> :
        <div className="card row">
          <label>{tx('Pack')}<select value={pack?.code} onChange={(e) => choose(e.target.value)}>{on.map((p) => <option key={p.code} value={p.code}>{tx(p.name)}</option>)}</select></label>
        </div>)}
      {f.current === 'patient' && pack && <>
        <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
        {patient && <>
          {can(Perm.PacksRecord) && <div className="row">{pack.forms.map((x) => <button key={x.code} className="btn btn-light" title={tx(x.help)} onClick={() => open(x)}>{tx(x.name)}</button>)}</div>}
          {forPatient.error && <div className="error" role="alert">{forPatient.error}</div>}
          {forPatient.data && <section className="card stack">
            {forPatient.data.length === 0 ? <p>{tx('Nothing recorded in this pack yet.')}</p> : <Table label="Pack records" heads={['When', 'Form', 'Result', 'Warning signs', 'Note', 'By']}>
              {forPatient.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{tx(formName(r.form))}</td><td>{r.result}</td><td>{warn(r.warnings)}</td><td>{r.note ?? '–'}</td><td>{r.by}</td></tr>)}
            </Table>}
          </section>}
        </>}
      </>}
      {f.current === 'recent' && pack && <section className="card stack">
        <h2>{tx('Last 14 days')}</h2>
        {recent.error && <div className="error" role="alert">{recent.error}</div>}
        {recent.data && (recent.data.length === 0 ? <p>{tx('Nothing recorded in this pack in the last 14 days.')}</p> : <Table label="Recent pack records" heads={['When', 'Patient', 'Form', 'Result', 'Warning signs', 'By']}>
          {recent.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{r.patient}</td><td>{tx(formName(r.form))}</td><td>{r.result}</td><td>{warn(r.warnings)}</td><td>{r.by}</td></tr>)}
        </Table>)}
      </section>}
      {f.current === 'settings' && packs && <section className="card stack">
        <p className="muted">{tx('Turn off the packs your hospital doesn’t use. Records already made stay in the patient’s record.')}</p>
        {saveError && <div className="error" role="alert">{saveError}</div>}
        <Table label="Packs" heads={['Pack', 'Forms', 'In use', '']}>
          {packs.map((p) => <tr key={p.code}><td>{tx(p.name)}</td><td>{p.forms.map((x) => tx(x.name)).join(', ')}</td><td>{p.isOn ? tx('Yes') : tx('No')}</td>
            <td><button className="btn btn-light" onClick={() => setOn(p.code, !p.isOn)}>{p.isOn ? tx('Turn off') : tx('Turn on')}</button></td></tr>)}
        </Table>
      </section>}
      {f.modal}
    </div>
  );
}
