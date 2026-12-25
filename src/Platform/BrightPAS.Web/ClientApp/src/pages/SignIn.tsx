import { useEffect, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import { api } from '../api';
import { useSession } from '../App';
import TotpSetup, { RecoveryCodes } from '../components/TotpSetup';
import { tx } from '../i18n';
import LanguagePicker, { DraftLanguageNote } from '../components/LanguagePicker';
import { passkeysSupported, getPasskey } from '../components/passkeys';
import CardCheck from '../components/CardCheck';

type Stage = 'password' | 'mfa' | 'enrol' | 'codes' | 'badge';

export default function SignIn() {
  const { refresh } = useSession();
  const navigate = useNavigate();
  const location = useLocation();
  const [params] = useSearchParams();
  // 0.40.0: after "Sign in with Microsoft 365" the server sends people back here for the BrightPAS code (step=mfa) or enrolment (step=enrol).
  const msStep = params.get('step');
  const [stage, setStage] = useState<Stage>(msStep === 'mfa' ? 'mfa' : 'password');
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [code, setCode] = useState('');
  const [enrol, setEnrol] = useState<{ sharedKey: string; otpAuthUri: string } | null>(null);
  const [recovery, setRecovery] = useState<string[]>([]);
  const msMessages: Record<string, string> = {
    failed: 'Microsoft 365 sign-in did not work. Try again, or sign in with your BrightPAS username.',
    noaccount: 'There is no BrightPAS account for that Microsoft 365 account. Ask your administrator to add your email address to your BrightPAS account.',
    cancelled: 'Microsoft 365 sign-in was cancelled.',
    off: 'Microsoft 365 sign-in is not switched on.',
  };
  const ssoMessages: Record<string, string> = {
    failed: 'Single sign-on did not work. Try again, or sign in with your BrightPAS username.',
    noaccount: 'There is no BrightPAS account for that sign-on account. Ask your administrator to add your email address to your BrightPAS account.',
    cancelled: 'Single sign-on was cancelled.',
    off: 'Single sign-on is not switched on.',
  };
  const [error, setError] = useState<string | null>(params.get('expired') ? 'You were signed out. Please sign in again.' : msMessages[params.get('ms') ?? ''] ?? ssoMessages[params.get('sso') ?? ''] ?? null);
  const [microsoft, setMicrosoft] = useState(false);
  useEffect(() => { api<{ enabled: boolean }>('/api/auth/microsoft/info').then((r) => setMicrosoft(r.enabled)).catch(() => { /* not available */ }); }, []);
  const [sso, setSso] = useState<string | null>(null); // 0.48.0: button words for single sign-on
  useEffect(() => { api<{ enabled: boolean; button: string | null }>('/api/auth/oidc/info').then((r) => setSso(r.enabled ? r.button : null)).catch(() => { /* not available */ }); }, []);
  useEffect(() => {
    if (msStep !== 'enrol') return;
    api<{ sharedKey: string; otpAuthUri: string }>('/api/auth/enrol/begin', { body: {} }).then((e) => { setEnrol(e); setStage('enrol'); })
      .catch(() => setError(tx('Your sign-in timed out. Please start again.')));
  }, [msStep]);
  const [busy, setBusy] = useState(false);
  // 0.86.0: passkey, smart card and badge sign-in (each switched on by an administrator).
  const [opts, setOpts] = useState<{ passkeys: boolean; smartCard: boolean; badge: boolean }>({ passkeys: false, smartCard: false, badge: false });
  useEffect(() => { api<typeof opts>('/api/auth/options').then(setOpts).catch(() => { /* not available */ }); }, []);
  const [badge, setBadge] = useState('');
  const [pin, setPin] = useState('');
  const alt = async (run: () => Promise<{ next: string; message?: string }>) => {
    setBusy(true); setError(null);
    try { const r = await run(); if (r.next === 'done') await finish(); else setError(r.message ?? tx('Could not sign in. Please try again.')); }
    catch { setError(tx('Could not sign in. Please try again.')); } finally { setBusy(false); }
  };
  const signInWithPasskey = () => alt(async () => {
    const o = await api<{ options: string; state: string }>('/api/auth/passkey/options', { body: {} });
    let credential: string;
    try { credential = await getPasskey(o.options); } catch { return { next: 'retry', message: tx('Passkey sign-in was cancelled.') }; }
    return api('/api/auth/passkey/complete', { body: { state: o.state, credential } });
  });
  const signInWithCard = () => alt(() => api('/api/auth/card', { body: {} }));
  const submitBadge = (e: React.FormEvent) => { e.preventDefault(); void alt(async () => { const r = await api<{ next: string; message?: string }>('/api/auth/badge', { body: { badge, pin } }); setPin(''); return r; }); };

  // Demonstration systems only: the shared demo sign-in details (never shown on a real installation).
  const [demo, setDemo] = useState<DemoInfo | null>(null);
  useEffect(() => { api<{ demo: DemoInfo | null }>('/api/setup/status').then((s) => setDemo(s.demo)).catch(() => { /* ignore */ }); }, []);

  const finish = async () => { await refresh(); navigate((location.state as any)?.from ?? '/', { replace: true }); };

  const submitPassword = async (e: React.FormEvent) => {
    e.preventDefault(); setBusy(true); setError(null);
    try {
      const r = await api<{ next: string }>('/api/auth/login', { body: { userName, password } });
      setPassword('');
      if (r.next === 'mfa') setStage('mfa');
      else if (r.next === 'enrol') { setEnrol(await api('/api/auth/enrol/begin', { body: {} })); setStage('enrol'); }
      else if (r.next === 'locked') setError(tx('This account is locked for 15 minutes after too many attempts. Ask your manager if you need help.'));
      else setError(tx('Username or password is not correct.'));
    } catch { setError(tx('Could not sign in. Please try again.')); } finally { setBusy(false); }
  };

  const submitCode = async (e: React.FormEvent) => {
    e.preventDefault(); setBusy(true); setError(null);
    try {
      const r = await api<{ next: string }>('/api/auth/mfa', { body: { code } });
      if (r.next === 'done') await finish();
      else if (r.next === 'locked') { setStage('password'); setError(tx('Too many wrong codes – the account is locked for 15 minutes.')); }
      else { setCode(''); setError(tx('That code is not correct. Wait for a new code and try again.')); }
    } catch { setStage('password'); setError(tx('Your sign-in timed out. Please start again.')); } finally { setBusy(false); }
  };

  const submitEnrol = async (c: string) => {
    setBusy(true); setError(null);
    try {
      const r = await api<{ next: string; recoveryCodes?: string[] }>('/api/auth/enrol/complete', { body: { code: c } });
      if (r.next === 'done') { setRecovery(r.recoveryCodes ?? []); setStage('codes'); }
      else setError(tx('That code is not correct. Check the time on your phone and try the newest code.'));
    } catch { setStage('password'); setError(tx('Your set-up timed out. Please sign in again.')); } finally { setBusy(false); }
  };

  return (
    <div className="auth-page">
      <div className="auth-card">
        <div className="auth-brand"><span className="brand-mark">{tx('BP')}</span><div><h1>{tx('BrightPAS')}</h1><p className="muted small">{tx('Patient & Hospital Management System · Tasman Day Surgery')}</p></div></div>
        <div className="auth-lang"><LanguagePicker compact /><DraftLanguageNote /></div>
        {stage === 'password' && (
          <form className="stack" onSubmit={submitPassword}>
            <label>{tx('Username')}<input autoComplete="username" autoFocus value={userName} onChange={(e) => setUserName(e.target.value)} required /></label>
            <label>{tx('Password')}<input type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} required /></label>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="btn btn-primary btn-big" disabled={busy}>{busy ? tx('Signing in…') : tx('Next')}</button>
            {microsoft && <>
              <div className="or-line" aria-hidden="true">{tx('or')}</div>
              <a className="btn btn-light btn-big" href="/api/auth/microsoft/start">{tx('Sign in with Microsoft 365')}</a>
            </>}
            {sso && <>
              {!microsoft && <div className="or-line" aria-hidden="true">{tx('or')}</div>}
              <a className="btn btn-light btn-big" href="/api/auth/oidc/start">{sso}</a>
            </>}
            {(opts.passkeys && passkeysSupported() || opts.smartCard || opts.badge) && <div className="or-line" aria-hidden="true">{tx('or')}</div>}
            {opts.passkeys && passkeysSupported() && <button type="button" className="btn btn-light btn-big" disabled={busy} onClick={signInWithPasskey}>{tx('Sign in with a passkey')}</button>}
            {opts.smartCard && <button type="button" className="btn btn-light btn-big" disabled={busy} onClick={signInWithCard}>{tx('Sign in with smart card')}</button>}
            {opts.smartCard && <div className="row"><CardCheck className="btn btn-link" /></div>}
            {opts.badge && <button type="button" className="btn btn-light btn-big" disabled={busy} onClick={() => { setStage('badge'); setError(null); }}>{tx('Tap your badge')}</button>}
            {demo && <DemoPanel demo={demo} pick={setUserName} />}
          </form>
        )}
        {stage === 'badge' && (
          <form className="stack" onSubmit={submitBadge}>
            <p>{tx('Tap your badge on the reader, then type your PIN. Works only after you have signed in fully once this shift.')}</p>
            <label>{tx('Badge')}<input autoFocus autoComplete="off" type="password" value={badge} onChange={(e) => setBadge(e.target.value)} required /></label>
            <label>{tx('PIN')}<input inputMode="numeric" autoComplete="off" type="password" value={pin} onChange={(e) => setPin(e.target.value)} required /></label>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="btn btn-primary btn-big" disabled={busy}>{busy ? tx('Signing in…') : tx('Sign in')}</button>
            <button type="button" className="btn btn-link" onClick={() => { setStage('password'); setBadge(''); setPin(''); setError(null); }}>{tx('Back')}</button>
          </form>
        )}
        {stage === 'mfa' && (
          <form className="stack" onSubmit={submitCode}>
            <p>{tx('Enter the 6-digit code from your authenticator app.')}</p>
            <input className="code-input" inputMode="numeric" autoComplete="one-time-code" autoFocus aria-label={tx('Authenticator code')}
              value={code} onChange={(e) => setCode(e.target.value)} required />
            <p className="hint">{tx('Lost your phone? Type one of your recovery codes instead.')}</p>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="btn btn-primary btn-big" disabled={busy}>{busy ? tx('Checking…') : tx('Sign in')}</button>
            <button type="button" className="btn btn-link" onClick={() => { setStage('password'); setCode(''); setError(null); }}>{tx('Back')}</button>
          </form>
        )}
        {stage === 'enrol' && enrol && (
          <>
            <h2>{tx('Set up two-step sign-in')}</h2>
            <p>{tx('For patient privacy, every account needs a code from your phone as well as a password.')}</p>
            <TotpSetup {...enrol} busy={busy} error={error} onSubmit={submitEnrol} />
          </>
        )}
        {stage === 'codes' && (<><h2>{tx('You\'re set up')}</h2><RecoveryCodes codes={recovery} onContinue={finish} /></>)}
      </div>
      <p className="auth-footer">{tx('Authorised staff only. All access is recorded.')}</p>
    </div>
  );
}

interface DemoInfo { state: string; password: string | null; authenticatorSecret: string | null; accounts: { userName: string; displayName: string; purpose: string }[] | null }

function DemoPanel({ demo, pick }: { demo: DemoInfo; pick: (u: string) => void }) {
  if (demo.state !== 'done') return <div className="demo-panel"><strong>{tx('Demonstration system')}</strong><p className="small">{tx('Demonstration data is')}{' '}{demo.state === 'failed' ? tx('NOT loaded – see the website log') : tx('being loaded – try again in a minute')}.</p></div>;
  return (
    <details className="demo-panel">
      <summary><strong>{tx('Demonstration system')}</strong>{' '}{tx('– sign-in details')}</summary>
      <p className="small">{tx('Every account uses the password')}{' '}<code>{demo.password}</code>{tx('. Add this key once to your authenticator app (it is the same for every demo account):')}{' '}<code>{demo.authenticatorSecret}</code></p>
      <table className="small"><tbody>
        {demo.accounts?.map((a) => (
          <tr key={a.userName}><td><button type="button" className="btn btn-link" onClick={() => pick(a.userName)}>{a.userName}</button></td><td>{a.displayName}<div className="muted">{a.purpose}</div></td></tr>
        ))}
      </tbody></table>
    </details>
  );
}
