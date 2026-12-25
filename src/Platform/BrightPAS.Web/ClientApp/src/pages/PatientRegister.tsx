// Register a new patient, with NHI check and possible duplicates.
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { api, ApiError, ETHNICITY_QUICK, formatDate } from '../api';
import { Tip } from '../components/Tip';
import { LANGUAGES, regionalInfo, tx, useLanguageVersion } from '../i18n';

interface Dup { id: string; mrn: string; nhi: string | null; familyName: string; givenNames: string; dateOfBirth: string }

const empty = {
  familyName: '', givenNames: '', preferredName: '', dateOfBirth: '', sex: 'Unknown', gender: '', nhi: '', nationalId: '', language: '',
  mobilePhone: '', homePhone: '', email: '', addressLine1: '', addressLine2: '', suburb: '', city: '', postcode: '',
};

export default function PatientRegister() {
  const navigate = useNavigate();
  useLanguageVersion();
  const region = regionalInfo(); const nz = region.country === 'NZ' || !region.pack; // 0.45.0 country packs
  const [f, setF] = useState(empty);
  const [ethnicities, setEthnicities] = useState<string[]>([]);
  const [otherCode, setOtherCode] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const [dups, setDups] = useState<Dup[]>([]);
  const [busy, setBusy] = useState(false);
  const set = (k: keyof typeof empty) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setF({ ...f, [k]: e.target.value });

  const toggleEthnicity = (code: string) =>
    setEthnicities((cur) => cur.includes(code) ? cur.filter((c) => c !== code) : cur.length < 6 ? [...cur, code] : cur);

  const submit = async (confirmedNotDuplicate = false) => {
    setBusy(true); setErrors([]);
    const clean = Object.fromEntries(Object.entries(f).map(([k, v]) => [k, v.trim() === '' ? null : v.trim()]));
    try {
      const p = await api<{ id: string }>('/api/patients', { body: { ...clean, ethnicityCodes: ethnicities, confirmedNotDuplicate } });
      navigate(`/patients/${p.id}`, { replace: true });
    } catch (e) {
      if (e instanceof ApiError && e.status === 400) { setErrors(e.body?.errors ?? []); setDups(e.body?.possibleDuplicates ?? []); }
      else setErrors(['The patient could not be saved. Please try again.']);
      window.scrollTo({ top: 0, behavior: 'smooth' });
    } finally { setBusy(false); }
  };

  return (
    <form className="stack-lg" onSubmit={(e) => { e.preventDefault(); submit(false); }}>
      <div className="page-head"><h1>{tx('Register a patient')}</h1><p className="muted">{tx('Fields marked * are required.')}</p></div>

      {errors.length > 0 && (
        <div className="card alert-box" role="alert">
          <ul>{errors.map((m) => <li key={m}>{m}</li>)}</ul>
          {dups.length > 0 && (
            <>
              <table className="results compact">
                <thead><tr><th>{tx('Possible match')}</th><th>{tx('NHI')}</th><th>{tx('Record no.')}</th><th>{tx('Date of birth')}</th><th></th></tr></thead>
                <tbody>{dups.map((d) => (
                  <tr key={d.id}><td><strong>{d.familyName.toUpperCase()}</strong>, {d.givenNames}</td><td>{d.nhi ?? '—'}</td><td>{d.mrn}</td>
                    <td>{formatDate(d.dateOfBirth)}</td><td><Link to={`/patients/${d.id}`}>{tx('Open record')}</Link></td></tr>))}
                </tbody>
              </table>
              {!dups.some((d) => d.nhi && d.nhi === f.nhi.trim().toUpperCase()) && (
                <button type="button" className="btn btn-warn" onClick={() => submit(true)} disabled={busy}>{tx('I have checked – this is a different person, register anyway')}</button>
              )}
            </>
          )}
        </div>
      )}

      <section className="card form-grid">
        <h2 className="span-all">{tx('Identity')}<Tip>{tx('Search first so nobody is registered twice. If an NHI is entered it is checked before saving; BrightPAS gives the record number itself.')}</Tip></h2>
        <label>{tx('Family name *')}<input value={f.familyName} onChange={set('familyName')} required autoFocus /></label>
        <label>{tx('Given name(s) *')}<input value={f.givenNames} onChange={set('givenNames')} required /></label>
        <label>{tx('Preferred name')}<input value={f.preferredName} onChange={set('preferredName')} /></label>
        <label>{tx('Date of birth *')}<input type="date" value={f.dateOfBirth} onChange={set('dateOfBirth')} required /></label>
        <label>{tx('Sex *')}
          <select value={f.sex} onChange={set('sex')}>
            <option value="Unknown">{tx('Not stated')}</option><option value="Female">{tx('Female')}</option><option value="Male">{tx('Male')}</option><option value="Indeterminate">{tx('Indeterminate')}</option>
          </select>
        </label>
        <label>{tx('Gender (as the patient describes it)')}<input value={f.gender} onChange={set('gender')} /></label>
        {nz ? <label>{tx('NHI number')}<input value={f.nhi} onChange={set('nhi')} maxLength={7} placeholder={tx('e.g. ZSC21TN')} className="upper" /></label>
          : <label>{tx(region.pack!.idName)}<input value={f.nationalId} onChange={set('nationalId')} maxLength={region.pack!.idMaxLength + 4} placeholder={tx('e.g. {0}', region.pack!.idExample)} className="upper" /></label>}
      </section>

      <section className="card">
        <h2>{tx('Ethnicity')}{' '}<span className="muted small">{tx('(up to 6, in the order the patient gives)')}</span></h2>
        <div className="chips">
          {ETHNICITY_QUICK.map(([code, label]) => (
            <button type="button" key={code} className={`chip ${ethnicities.includes(code) ? 'on' : ''}`} aria-pressed={ethnicities.includes(code)} onClick={() => toggleEthnicity(code)}>{label}</button>
          ))}
        </div>
        <div className="row">
          <label>{tx('Other code (HISO 10001, 5 digits)')}<input value={otherCode} onChange={(e) => setOtherCode(e.target.value.replace(/\D/g, ''))} maxLength={5} /></label>
          <button type="button" className="btn btn-light" disabled={otherCode.length !== 5} onClick={() => { toggleEthnicity(otherCode); setOtherCode(''); }}>{tx('Add')}</button>
        </div>
        {ethnicities.length > 0 && <p>{tx('Selected (in order):')}{' '}{ethnicities.map((c) => ETHNICITY_QUICK.find(([k]) => k === c)?.[1] ?? c).join(', ')}</p>}
      </section>

      <section className="card form-grid">
        <h2 className="span-all">{tx('Contact')}</h2>
        <label>{tx('Mobile phone')}<input type="tel" value={f.mobilePhone} onChange={set('mobilePhone')} /></label>
        <label>{tx('Home phone')}<input type="tel" value={f.homePhone} onChange={set('homePhone')} /></label>
        <label>{tx('Email')}<input type="email" value={f.email} onChange={set('email')} /></label>
        <label>{tx('Preferred language')}
          <select value={f.language} onChange={set('language')}>
            <option value="">{tx('Not recorded')}</option>{LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.name}{l.name === l.english ? '' : ` – ${l.english}`}</option>)}
          </select>
        </label>
        <label className="span-all">{tx('Address')}<input value={f.addressLine1} onChange={set('addressLine1')} placeholder={tx('Street address')} /></label>
        <label className="span-all"><span className="sr-only">{tx('Address line 2')}</span><input value={f.addressLine2} onChange={set('addressLine2')} placeholder={tx('Address line 2')} /></label>
        <label>{tx('Suburb')}<input value={f.suburb} onChange={set('suburb')} /></label>
        <label>{tx('Town / city')}<input value={f.city} onChange={set('city')} /></label>
        <label>{tx('Postcode')}<input value={f.postcode} onChange={set('postcode')} inputMode={region.country === 'GB' ? 'text' : 'numeric'} maxLength={nz ? 4 : 10} /></label>
      </section>

      <div className="row sticky-actions">
        <Link className="btn btn-light btn-big" to="/patients">{tx('Cancel')}</Link>
        <button className="btn btn-primary btn-big" disabled={busy}>{busy ? tx('Saving…') : tx('Register patient')}</button>
      </div>
    </form>
  );
}
