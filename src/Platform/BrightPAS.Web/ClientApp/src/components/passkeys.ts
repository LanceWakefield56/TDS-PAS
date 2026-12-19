// 0.86.0: passkeys (WebAuthn). The server sends the standard JSON options; the browser's built-in passkey prompt does the rest.
const b64 = (s: string) => Uint8Array.from(atob(s.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(s.length / 4) * 4, '=')), (c) => c.charCodeAt(0));
const unb64 = (b: ArrayBuffer | null) => b ? btoa(String.fromCharCode(...new Uint8Array(b))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '') : null;

export const passkeysSupported = () => typeof window !== 'undefined' && !!window.PublicKeyCredential && !!navigator.credentials;

function toJson(c: PublicKeyCredential): string {
  if (typeof (c as any).toJSON === 'function') return JSON.stringify((c as any).toJSON());
  const r: any = c.response;
  const response: any = { clientDataJSON: unb64(r.clientDataJSON) };
  if (r.attestationObject) { response.attestationObject = unb64(r.attestationObject); response.transports = r.getTransports?.() ?? []; }
  if (r.authenticatorData) { response.authenticatorData = unb64(r.authenticatorData); response.signature = unb64(r.signature); response.userHandle = unb64(r.userHandle); }
  return JSON.stringify({ id: c.id, rawId: unb64(c.rawId), type: c.type, response, clientExtensionResults: c.getClientExtensionResults(), authenticatorAttachment: (c as any).authenticatorAttachment ?? null });
}

export async function getPasskey(optionsJson: string): Promise<string> {
  const o = JSON.parse(optionsJson);
  const P: any = PublicKeyCredential;
  const publicKey = P.parseRequestOptionsFromJSON ? P.parseRequestOptionsFromJSON(o)
    : { ...o, challenge: b64(o.challenge), allowCredentials: (o.allowCredentials ?? []).map((c: any) => ({ ...c, id: b64(c.id) })) };
  const c = await navigator.credentials.get({ publicKey }) as PublicKeyCredential | null;
  if (!c) throw new Error('cancelled');
  return toJson(c);
}

export async function makePasskey(optionsJson: string): Promise<string> {
  const o = JSON.parse(optionsJson);
  const P: any = PublicKeyCredential;
  const publicKey = P.parseCreationOptionsFromJSON ? P.parseCreationOptionsFromJSON(o)
    : { ...o, challenge: b64(o.challenge), user: { ...o.user, id: b64(o.user.id) }, excludeCredentials: (o.excludeCredentials ?? []).map((c: any) => ({ ...c, id: b64(c.id) })) };
  const c = await navigator.credentials.create({ publicKey }) as PublicKeyCredential | null;
  if (!c) throw new Error('cancelled');
  return toJson(c);
}
