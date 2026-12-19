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

# 0.86.0: code signing hook. Runs only when SIGN_PFX (code-signing certificate, .pfx) and SIGN_PASSWORD are set – the certificate is the
# owner's and never kept in the repository. Uses signtool on Windows, osslsigncode elsewhere; timestamped so signatures outlive the certificate.
sign_exe() {
  [ -n "${SIGN_PFX:-}" ] || return 0
  local f="$1" ts="${SIGN_TIMESTAMP_URL:-http://timestamp.digicert.com}"
  if command -v signtool >/dev/null 2>&1; then
    signtool sign /fd SHA256 /f "$SIGN_PFX" /p "$SIGN_PASSWORD" /tr "$ts" /td SHA256 /d "BrightPAS" "$f"
  elif command -v osslsigncode >/dev/null 2>&1; then
    osslsigncode sign -pkcs12 "$SIGN_PFX" -pass "$SIGN_PASSWORD" -h sha256 -n "BrightPAS" -ts "$ts" -in "$f" -out "$f.signed" && mv "$f.signed" "$f"
  else
    echo "Release stopped: SIGN_PFX is set but neither signtool nor osslsigncode is installed." >&2; exit 1
  fi
  echo "Signed $(basename "$f")"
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

if [ -z "${SIGN_PFX:-}" ]; then echo "NOTE: not code-signed (set SIGN_PFX and SIGN_PASSWORD to sign)" | tee "$OUT/NOT-CODE-SIGNED.txt"; fi

echo "== Installation guide"
NODE_PATH=$(npm root -g) node scripts/docs/install-guide.js "$OUT/BrightPAS-Installation-Guide-$VERSION.docx" "$VERSION"
ls -la "$OUT"
