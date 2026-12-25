#!/usr/bin/env bash
# Builds a release: UI, web package (BrightPAS-Web-<version>.zip), guided installer (BrightPAS-Setup-<version>.exe) and the installation guide (.docx).
set -euo pipefail
cd "$(dirname "$0")/.."
VERSION=$(grep -oP '(?<=<Version>)[^<]+' Directory.Build.props)
OUT=$(realpath -m "${1:-artifacts/$VERSION}")
rm -rf "$OUT" && mkdir -p "$OUT"

echo "== Source style"
dotnet restore BrightPAS.slnx --nologo -v q
dotnet format whitespace BrightPAS.slnx --verify-no-changes --no-restore >/dev/null || { echo "Release stopped: run dotnet format whitespace BrightPAS.slnx" >&2; exit 1; }

echo "== Notes for developers and data dictionary (every build, see docs/developer-guide.md section 4)"
./scripts/generate-docs.sh check || { echo "Release stopped: add the notes listed above, then run scripts/generate-docs.sh." >&2; exit 1; }
dotnet run --project tools/BrightPAS.DocGen -- excel "$OUT/BrightPAS-Data-Dictionary-$VERSION.xlsx"

echo "== Dependency check (known vulnerabilities fail the release)"
dotnet restore BrightPAS.slnx --nologo -v q
if dotnet list BrightPAS.slnx package --vulnerable --include-transitive 2>&1 | grep -q "has the following vulnerable packages"; then
  dotnet list BrightPAS.slnx package --vulnerable --include-transitive; echo "Release stopped: update the vulnerable NuGet packages above." >&2; exit 1
fi
(cd src/Platform/BrightPAS.Web/ClientApp && npm ci --silent && npm audit --omit=dev --audit-level=moderate) || { echo "Release stopped: npm audit found vulnerable packages." >&2; exit 1; }
# 0.86.0: keep the result with the release, so buyers and auditors can see what was checked and when.
{
  echo "BrightPAS $VERSION – vulnerability scan report"
  echo "Made: $(date -u +%Y-%m-%dT%H:%M:%SZ) (UTC) by scripts/build-release.sh"
  echo "A release is stopped if any NuGet package has a known vulnerability, or any npm package one of moderate level or above."
  echo; echo "== NuGet (dotnet list package --vulnerable --include-transitive)"
  dotnet list BrightPAS.slnx package --vulnerable --include-transitive 2>&1 | grep -E "Project|vulnerable|>" || true
  echo; echo "== npm (npm audit --omit=dev)"
  (cd src/Platform/BrightPAS.Web/ClientApp && npm audit --omit=dev 2>&1) || true
  echo; echo "Not covered here: an independent penetration test (booked separately before go-live)."
} > "$OUT/BrightPAS-Vulnerability-Report-$VERSION.txt"

# Code signing (0.86.0 hook, 0.87.0 Azure + self-signed). In order of preference:
#  1. Azure Trusted Signing (Artifact Signing): AZURE_SIGNING_ENDPOINT (e.g. https://eus.codesigning.azure.net), AZURE_SIGNING_ACCOUNT,
#     AZURE_SIGNING_PROFILE. Windows: signtool with the Azure code signing dlib (AZURE_SIGNING_DLIB = path to Azure.CodeSigning.Dlib.dll);
#     elsewhere: jsign (signs with a token from 'az account get-access-token'). Signed in Microsoft's name chain – trusted everywhere.
#  2. A certificate file: SIGN_PFX + SIGN_PASSWORD – e.g. the BrightPAS self-signed certificate (never kept in the repository). With a
#     self-signed certificate also set SIGN_CER (the public .cer): it ships with the release with the guide for trusting it (Group Policy).
# Uses signtool on Windows, osslsigncode elsewhere; always timestamped so signatures outlive the certificate.
SIGN_TS="${SIGN_TIMESTAMP_URL:-http://timestamp.digicert.com}"
# Real signtool only exists on Windows (a Linux package also installs an unrelated "signtool").
win_signtool() { case "$(uname -s)" in MINGW*|MSYS*|CYGWIN*) command -v signtool >/dev/null 2>&1 ;; *) return 1 ;; esac; }
signing_mode() {
  if [ -n "${AZURE_SIGNING_ENDPOINT:-}" ] && [ -n "${AZURE_SIGNING_ACCOUNT:-}" ] && [ -n "${AZURE_SIGNING_PROFILE:-}" ]; then echo azure
  elif [ -n "${SIGN_PFX:-}" ]; then echo pfx
  else echo none; fi
}
sign_exe() {
  local f="$1" mode; mode=$(signing_mode)
  case "$mode" in
    azure)
      if win_signtool; then
        local meta; meta=$(mktemp --suffix=.json)
        printf '{"Endpoint":"%s","CodeSigningAccountName":"%s","CertificateProfileName":"%s"}' "$AZURE_SIGNING_ENDPOINT" "$AZURE_SIGNING_ACCOUNT" "$AZURE_SIGNING_PROFILE" > "$meta"
        signtool sign /v /fd SHA256 /tr "http://timestamp.acs.microsoft.com" /td SHA256 /dlib "${AZURE_SIGNING_DLIB:?set AZURE_SIGNING_DLIB}" /dmdf "$meta" "$f"
        rm -f "$meta"
      elif command -v jsign >/dev/null 2>&1; then
        local token; token=$(az account get-access-token --resource https://codesigning.azure.net --query accessToken -o tsv)
        jsign --storetype TRUSTEDSIGNING --keystore "${AZURE_SIGNING_ENDPOINT#https://}" --storepass "$token" \
          --alias "$AZURE_SIGNING_ACCOUNT/$AZURE_SIGNING_PROFILE" --tsaurl "http://timestamp.acs.microsoft.com" --tsmode RFC3161 "$f"
      else
        echo "Release stopped: Azure signing is set but neither signtool nor jsign is installed." >&2; exit 1
      fi ;;
    pfx)
      if win_signtool; then
        signtool sign /fd SHA256 /f "$SIGN_PFX" /p "$SIGN_PASSWORD" /tr "$SIGN_TS" /td SHA256 /d "BrightPAS" "$f"
      elif command -v osslsigncode >/dev/null 2>&1; then
        rm -f "$f.signed"
        if ! osslsigncode sign -pkcs12 "$SIGN_PFX" -pass "$SIGN_PASSWORD" -h sha256 -n "BrightPAS" -ts "$SIGN_TS" -in "$f" -out "$f.signed" >/dev/null 2>&1; then
          rm -f "$f.signed"
          echo "WARNING: timestamp server not reachable - $(basename "$f") signed without a timestamp" >&2
          osslsigncode sign -pkcs12 "$SIGN_PFX" -pass "$SIGN_PASSWORD" -h sha256 -n "BrightPAS" -in "$f" -out "$f.signed" >/dev/null \
            || { echo "Release stopped: could not sign $f (check SIGN_PFX and SIGN_PASSWORD)." >&2; rm -f "$f.signed"; exit 1; }
        fi
        mv "$f.signed" "$f"
      else
        echo "Release stopped: SIGN_PFX is set but neither signtool nor osslsigncode is installed." >&2; exit 1
      fi ;;
    *) return 0 ;;
  esac
  echo "Signed $(basename "$f") ($mode)"
}

echo "== UI"
(cd src/Platform/BrightPAS.Web/ClientApp && npm ci --silent && npm run build --silent)

echo "== Web application"
PUB=$(mktemp -d)
dotnet publish src/Platform/BrightPAS.Web -c Release -o "$PUB" --nologo -v q
rm -f "$PUB"/appsettings.Development.json "$PUB"/*.pdb "$PUB"/BrightPAS.*.xml
# 0.78.0: sign the list of program files (production key when present, else the development key) – BrightPAS checks it at start-up.
SIGNKEY="${BRIGHTPAS_SIGNING_KEY:-licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem}"
for f in "$PUB"/BrightPAS*.dll; do sign_exe "$f"; done
dotnet run --project tools/BrightPAS.LicenceManager -c Release -- sign-integrity --folder "$PUB" --key "$SIGNKEY" --version "$VERSION"
(cd "$PUB" && zip -qr "$OUT/BrightPAS-Web-$VERSION.zip" .)

echo "== Patient gateway package (0.42, DMZ server)"
GPUB=$(mktemp -d)
dotnet publish src/Gateway/BrightPAS.Gateway -c Release -o "$GPUB" --nologo -v q
rm -f "$GPUB"/*.pdb
for f in "$GPUB"/BrightPAS*.dll; do sign_exe "$f"; done
dotnet run --project tools/BrightPAS.LicenceManager -c Release -- sign-integrity --folder "$GPUB" --key "$SIGNKEY" --version "$VERSION"
(cd "$GPUB" && zip -qr "$OUT/BrightPAS-Gateway-$VERSION.zip" .)
rm -rf "$GPUB"
rm -rf "$PUB"

echo "== Installer"
./scripts/generate-db-scripts.sh >/dev/null
SPUB=$(mktemp -d)
dotnet publish src/Installer/BrightPAS.Setup -c Release -r win-x64 -p:PublishTrimmed=false -o "$SPUB" --nologo -v q
cp "$SPUB/Setup.exe" "$OUT/BrightPAS-Setup-$VERSION.exe"
sign_exe "$OUT/BrightPAS-Setup-$VERSION.exe"
rm -rf "$SPUB"
cp docs/installer.md "$OUT/Installer guide.md"

echo "== Linux database tool and deployment files (0.87.0: containers, Kubernetes, hosted customers)"
LSPUB=$(mktemp -d)
dotnet publish src/Installer/BrightPAS.Setup -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=false -o "$LSPUB" --nologo -v q
cp "$LSPUB/Setup" "$OUT/BrightPAS-Setup-$VERSION-linux-x64"
rm -rf "$LSPUB"
(cd deploy && zip -qr "$OUT/BrightPAS-Deploy-$VERSION.zip" docker kubernetes hosting README.md -x '*/customers/*' '*/.env' '*/secret.yaml')

echo "== Sandbox licence and vendor tools"
cp licensing/sandbox/BrightPAS-Sandbox-Licence.lic "$OUT/"
mkdir -p "$OUT/Vendor"
LPUB=$(mktemp -d)
dotnet publish tools/BrightPAS.LicenceManager -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=false -o "$LPUB" --nologo -v q
cp "$LPUB/BrightPAS-LicenceManager.exe" "$OUT/Vendor/BrightPAS-LicenceManager-$VERSION.exe"
sign_exe "$OUT/Vendor/BrightPAS-LicenceManager-$VERSION.exe"
rm -rf "$LPUB"

echo "== Test robot (demonstration systems only)"
TPUB=$(mktemp -d)
dotnet publish tools/BrightPAS.TestBot -c Release -r win-x64 --self-contained -p:PublishTrimmed=false -o "$TPUB/BrightPASTestBot" --nologo -v q
rm -f "$TPUB"/BrightPASTestBot/*.pdb
cp tools/BrightPAS.TestBot/README.md "$TPUB/BrightPASTestBot/How to run the test robot.md"
(cd "$TPUB" && zip -qr "$OUT/BrightPAS-TestBot-$VERSION.zip" BrightPASTestBot)
rm -rf "$TPUB"

echo "== Software bill of materials (every NuGet and npm package shipped)"
python3 scripts/sbom.py "$VERSION" "$OUT/BrightPAS-SBOM-$VERSION.cdx.json"

echo "== Support runbook and go-live checklist (Word)"
pandoc docs/support-runbook.md -o "$OUT/BrightPAS-Support-Runbook-$VERSION.docx"
pandoc docs/go-live-checklist.md -o "$OUT/BrightPAS-Go-Live-Checklist-$VERSION.docx"

case "$(signing_mode)" in
  none) echo "NOTE: not code-signed (set the Azure signing variables, or SIGN_PFX and SIGN_PASSWORD)" | tee "$OUT/NOT-CODE-SIGNED.txt" ;;
  pfx) if [ -n "${SIGN_CER:-}" ]; then mkdir -p "$OUT/Code signing"; cp "$SIGN_CER" "$OUT/Code signing/BrightPAS-CodeSigning.cer"
         pandoc docs/trusting-brightpas-code-signing.md -o "$OUT/Code signing/Trusting the BrightPAS code-signing certificate.docx"; fi ;;
esac

echo "== Installation guide"
NODE_PATH=$(npm root -g) node scripts/docs/install-guide.js "$OUT/BrightPAS-Installation-Guide-$VERSION.docx" "$VERSION"
ls -la "$OUT"
