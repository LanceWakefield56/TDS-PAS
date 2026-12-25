import { useState } from 'react';
import { api, errText, formatDate } from '../api';
import { tx } from '../i18n';
import Modal from './Modal';

type Check = { read: boolean; subject: string | null; issuer: string | null; thumbprint: string | null; validFrom: string | null; validTo: string | null; inDate: boolean; trusted: boolean;
  cardAuthoritySet: boolean; revocation: string; forSignIn: boolean; registered: boolean; smartCardOn: boolean; problems: string[]; wouldSignIn: boolean };

/** 0.90 "Check my card": shows what the server reads from a smart card and whether it would sign in. No account name is shown. */
export default function CardCheck({ className = 'btn btn-light' }: { className?: string }) {
  const [c, setC] = useState<Check | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const run = async () => {
    setError(null); setC(null); setOpen(true);
    try { setC(await api<Check>('/api/auth/card/check', { body: {} })); } catch (e) { setError(errText(e)); }
  };
  const yes = (b: boolean) => tx(b ? 'Yes' : 'No');
  return (
    <>
      <button type="button" className={className} onClick={run}>{tx('Check my card')}</button>
      {open && (
        <Modal title={tx('Check my card')} onClose={() => setOpen(false)}>
          <div className="stack">
            {error && <div className="error" role="alert">{error}</div>}
            {c && <>
              {c.wouldSignIn ? <p className="ok-text" role="status">{tx('This card would sign you in.')}</p> : <div className="warn-box" role="status"><strong>{tx('This card would not sign in yet:')}</strong><ul>{c.problems.map((p) => <li key={p}>{p}</li>)}</ul></div>}
              {c.read && <dl className="facts">
                <dt>{tx('Card holder')}</dt><dd>{c.subject}</dd>
                <dt>{tx('Issued by')}</dt><dd>{c.issuer}</dd>
                <dt>{tx('Valid')}</dt><dd>{c.validFrom ? formatDate(c.validFrom) : '—'} – {c.validTo ? formatDate(c.validTo) : '—'} ({yes(c.inDate)})</dd>
                <dt>{tx('Trusted by this server')}</dt><dd>{yes(c.trusted)}{c.cardAuthoritySet ? ` (${tx('card authority set in BrightPAS')})` : ''}</dd>
                <dt>{tx('Revocation')}</dt><dd>{tx(c.revocation)}</dd>
                <dt>{tx('Meant for signing in')}</dt><dd>{yes(c.forSignIn)}</dd>
                <dt>{tx('Registered in BrightPAS')}</dt><dd>{yes(c.registered)}</dd>
                <dt>{tx('Thumbprint (to register the card)')}</dt><dd className="small">{c.thumbprint}</dd>
              </dl>}
            </>}
            <div className="row"><button className="btn btn-light" onClick={() => setOpen(false)}>{tx('Close')}</button></div>
          </div>
        </Modal>
      )}
    </>
  );
}
