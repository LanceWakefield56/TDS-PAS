import { useEffect, useState } from 'react';
import { api, errText } from '../api';
import { tx } from '../i18n';

interface Item { area: string; name: string; level: 'ok' | 'warn' | 'fail' | 'info'; detail: string; fix: string | null }
const LABEL: Record<Item['level'], string> = { ok: 'OK', warn: 'Check', fail: 'Action needed', info: 'Info' };

/** 0.41.0 (ADR 0058): backups, restore test, encryption at rest, key recovery, licence, messages and disk space at a glance. */
export default function SystemHealth() {
  const [data, setData] = useState<{ items: Item[]; worst: string } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = () => api<{ items: Item[]; worst: string }>('/api/admin/health').then(setData).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  const areas = [...new Set((data?.items ?? []).map((i) => i.area))];
  return (
    <div className="stack">
      <div className="page-head"><h1>{tx('System health')}</h1>
        <p className="muted">{tx('Backups, encryption and the other things that must be right before BrightPAS holds real patients. Backups and the restore test are run on the server by BrightPAS Setup\'s scheduled tasks and reported here.')}</p></div>
      {error && <div className="error" role="alert">{error}</div>}
      {!data && !error && <p>{tx('Checking…')}</p>}
      {data && <p className={`health-summary health-${data.worst}`} role="status">{data.worst === 'ok' ? tx('Everything checked is in order.') : data.worst === 'warn' ? 'Some things need checking.' : 'Something needs action – see the red items.'}</p>}
      {areas.map((a) => (
        <section key={a} className="card stack" aria-label={a}>
          <h2>{a}</h2>
          <table className="results compact">
            <thead><tr><th scope="col">{tx('Check')}</th><th scope="col">{tx('Status')}</th><th scope="col">{tx('Detail')}</th></tr></thead>
            <tbody>{data!.items.filter((i) => i.area === a).map((i) => (
              <tr key={i.name}>
                <td data-label="Check"><strong>{i.name}</strong></td>
                <td data-label="Status"><span className={`pill health-${i.level}`}>{LABEL[i.level]}</span></td>
                <td data-label="Detail">{i.detail}{i.fix && <div className="small"><strong>{tx('What to do:')}</strong> {i.fix}</div>}</td>
              </tr>
            ))}</tbody>
          </table>
        </section>
      ))}
      {data && <KeyRecovery onDone={load} />}
    </div>
  );
}

function KeyRecovery({ onDone }: { onDone: () => void }) {
  const [open, setOpen] = useState(false);
  const [pass, setPass] = useState('');
  const [confirm, setConfirm] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const [done, setDone] = useState<{ fingerprint: string; fileName: string; url: string } | null>(null);
  const make = async () => {
    setErrors([]);
    try {
      const r = await api<{ fingerprint: string; fileName: string; privateKey: string }>('/api/admin/health/key-recovery', { body: { passphrase: pass, confirm } });
      const url = URL.createObjectURL(new Blob([r.privateKey], { type: 'application/x-pem-file' }));
      setDone({ fingerprint: r.fingerprint, fileName: r.fileName, url });
      setPass(''); setConfirm('');
      onDone();
    } catch (x: any) { setErrors(x?.body?.errors ?? [errText(x)]); }
  };
  return (
    <section className="card stack" aria-label={tx('Key recovery')}>
      <h2>{tx('Key recovery')}</h2>
      <p className="small">{tx('Patient documents and stored passwords are encrypted with keys that only work on this server. Key recovery keeps a sealed copy of those keys inside the database, so every backup carries them. Only the')}{' '}<strong>{tx('recovery file')}</strong>{' '}{tx('you download here, together with its')}{' '}<strong>{tx('passphrase')}</strong>{tx(', can open it on a replacement server (BrightPAS Setup → 9). BrightPAS never keeps either.')}</p>
      {done ? (
        <div className="stack">
          <p className="notice" role="status">{tx('Recovery key')}{' '}<strong>{done.fingerprint}</strong>{' '}{tx('is set up. Download the file now – it is shown only once.')}</p>
          <div><a className="btn btn-primary" href={done.url} download={done.fileName}>{tx('Download')}{' '}{done.fileName}</a></div>
          <p className="small">{tx('Store the file on two USB sticks (or print it) and keep them with the written passphrase in the safe, away from the server. Do not leave it on this computer.')}</p>
        </div>
      ) : !open ? (
        <div><button className="btn btn-light" onClick={() => setOpen(true)}>{tx('Set up key recovery')}</button> <span className="small muted">{tx('Doing it again makes a new recovery file; the old one stops working for new keys.')}</span></div>
      ) : (
        <div className="stack">
          <div className="form-grid">
            <label>{tx('Recovery passphrase (16+ characters – a few words is fine)')}<input type="password" autoComplete="new-password" value={pass} onChange={(e) => setPass(e.target.value)} /></label>
            <label>{tx('Type it again')}<input type="password" autoComplete="new-password" value={confirm} onChange={(e) => setConfirm(e.target.value)} /></label>
          </div>
          {errors.length > 0 && <div className="error" role="alert">{errors.map((e) => <div key={e}>{e}</div>)}</div>}
          <div className="row"><button className="btn btn-primary" onClick={make}>{tx('Make the recovery file')}</button><button className="btn btn-light" onClick={() => setOpen(false)}>{tx('Cancel')}</button></div>
        </div>
      )}
    </section>
  );
}
