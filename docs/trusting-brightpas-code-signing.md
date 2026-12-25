# Trusting the BrightPAS code-signing certificate

BrightPAS programs (Setup.exe, the licence manager and the BrightPAS program files) are signed with a **BrightPAS self-signed
code-signing certificate** until BrightPAS moves to Azure Trusted Signing. The signature proves the files came from BrightPAS and were not
changed. Because the certificate is self-signed, Windows trusts it only after your IT team adds it once, as below.

**Certificate:** `BrightPAS-CodeSigning.cer` (in the release's "Code signing" folder)
**Subject:** BrightPAS Code Signing (self-signed), O=BrightPAS, C=NZ
**SHA-1 thumbprint:** D6CC A29C 4B93 B8E4 8A08 C424 04E6 60D4 BC4C A442 · **Valid to:** 19 December 2031

Check the thumbprint (double-click the .cer › Details › Thumbprint) matches the one above **and** the one BrightPAS gives you by phone or
email before trusting it.

## Whole organisation (Group Policy – recommended)
1. On a domain controller open **Group Policy Management**. Create or edit a GPO linked to the servers (and PCs) that run BrightPAS Setup.
2. Computer Configuration › Policies › Windows Settings › Security Settings › Public Key Policies.
3. Right-click **Trusted Root Certification Authorities** › Import… › choose `BrightPAS-CodeSigning.cer`.
4. Right-click **Trusted Publishers** › Import… › choose the same file.
5. On a server run `gpupdate /force`, then right-click Setup.exe › Properties › Digital Signatures: it should say "This digital signature is OK".

## One server only
Open PowerShell as administrator in the folder with the certificate:
```
Import-Certificate -FilePath .\BrightPAS-CodeSigning.cer -CertStoreLocation Cert:\LocalMachine\Root
Import-Certificate -FilePath .\BrightPAS-CodeSigning.cer -CertStoreLocation Cert:\LocalMachine\TrustedPublisher
```

## Intune
Devices › Configuration › Create › Windows 10 and later › Templates › **Trusted certificate**: upload the .cer twice – destination store
"Computer certificate store – Root", then a second profile for "Trusted Publisher".

## Good to know
- The certificate can only sign programs (code signing); it cannot be used for websites or email.
- Only the public certificate is shared. The private key stays with BrightPAS and is never in the source code.
- Signatures made when no timestamp server could be reached stop being valid when the certificate expires; BrightPAS will issue a
  replacement before 2031, or move to Azure Trusted Signing, whose signatures are trusted by Windows without this step.
- To stop trusting it, delete it from the same two stores (or the GPO).
