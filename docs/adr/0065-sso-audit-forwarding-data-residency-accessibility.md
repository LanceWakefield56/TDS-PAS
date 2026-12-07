# ADR 0065 – Single sign-on (any OIDC provider), audit copy to a SIEM, data residency, accessibility statement

Status: accepted (release 0.48.0, 7 December 2026)

## Context
Government-ready plan (Lance, 6 Dec 2026). Government and large hospital buyers ask for: staff sign-in through their own identity
service (not only Microsoft 365), the audit trail in their security monitoring (SIEM), a clear statement of where data goes with a way
to keep it in-country, and an accessibility statement against WCAG 2.2 AA.

## Decision
1. **Single sign-on with any OpenID Connect provider** (`OidcSignInService`, `/api/auth/oidc/*`), beside the Microsoft 365 button and
   following the same rules (ADR 0057): code flow with PKCE, provider found from `<issuer>/.well-known/openid-configuration`, ID token
   checked (keys, issuer, audience, nonce, lifetime), one-use state kept on the server for 10 minutes, links once by *verified* email to
   one active account, never creates accounts, roles only from BrightPAS. BrightPAS's own code is still asked unless the administrator
   trusts the provider's MFA and `amr` shows it. Secret encrypted at rest, never returned. Settings `auth.oidc.*`, off by default.
2. **Audit copy** (`AuditForwarder`, worker every 30 s): mode off / file (JSON lines per day in a folder – the file fallback) / syslog
   (RFC 5424, facility 13, TCP with RFC 6587 octet counting, TLS by default). Sent in sequence order, exactly once (last sequence kept
   in `audit.forward.lastSequence`; first switch-on starts from now). Ids, action, reason, workstation and the event hash only – no names
   or clinical text. Errors shown on the card.
3. **Data residency** (`DataResidencyService`, Administration › Data residency): register of every outside connection switched on
   (database, AI assistant, scribe engines, SMS, email, sign-in providers, SIEM, FHIR). Switch `residency.strict` (static
   `DataResidency.Strict`, refreshed by the regional worker) refuses cloud AI troubleshooting and cloud scribe engines, at save and at use.
4. **Accessibility statement** page (`/accessibility`, linked in the header) listing what BrightPAS does for WCAG 2.2 AA and known gaps.

## Not yet
SAML 2.0 (most providers offer OIDC; AD FS and CIS2 do), SCIM user provisioning, per-hospital residency, an external WCAG audit.
