#!/usr/bin/env bash
# Builds a release: UI, web package (BrightHMS-Web-<version>.zip), guided installer (BrightHMS-Setup-<version>.exe) and the installation guide (.docx).
set -euo pipefail
cd "$(dirname "$0")/.."
VERSION=$(grep -oP '(?<=<Version>)[^<]+' Directory.Build.props)
OUT=$(realpath -m "${1:-artifacts/$VERSION}")
rm -rf "$OUT" && mkdir -p "$OUT"

echo "== Source style"
dotnet restore BrightHMS.slnx --nologo -v q
dotnet format whitespace BrightHMS.slnx --verify-no-changes --no-restore >/dev/null || { echo "Release stopped: run dotnet format whitespace BrightHMS.slnx" >&2; exit 1; }

echo "== Dependency check (known vulnerabilities fail the release)"
dotnet restore BrightHMS.slnx --nologo -v q
if dotnet list BrightHMS.slnx package --vulnerable --include-transitive 2>&1 | grep -q "has the following vulnerable packages"; then
  dotnet list BrightHMS.slnx package --vulnerable --include-transitive; echo "Release stopped: update the vulnerable NuGet packages above." >&2; exit 1
fi
(cd src/Platform/BrightHMS.Web/ClientApp && npm ci --silent && npm audit --omit=dev --audit-level=moderate) || { echo "Release stopped: npm audit found vulnerable packages." >&2; exit 1; }

echo "== UI"
(cd src/Platform/BrightHMS.Web/ClientApp && npm ci --silent && npm run build --silent)

echo "== Web application"
PUB=$(mktemp -d)
dotnet publish src/Platform/BrightHMS.Web -c Release -o "$PUB" --nologo -v q
rm -f "$PUB"/appsettings.Development.json "$PUB"/*.pdb
(cd "$PUB" && zip -qr "$OUT/BrightHMS-Web-$VERSION.zip" .)

echo "== Patient gateway package (0.42, DMZ server)"
GPUB=$(mktemp -d)
dotnet publish src/Gateway/BrightHMS.Gateway -c Release -o "$GPUB" --nologo -v q
rm -f "$GPUB"/*.pdb
(cd "$GPUB" && zip -qr "$OUT/BrightHMS-Gateway-$VERSION.zip" .)
rm -rf "$GPUB"
rm -rf "$PUB"

echo "== Installer"
./scripts/generate-db-scripts.sh >/dev/null
SPUB=$(mktemp -d)
dotnet publish src/Installer/BrightHMS.Setup -c Release -r win-x64 -p:PublishTrimmed=false -o "$SPUB" --nologo -v q
cp "$SPUB/Setup.exe" "$OUT/BrightHMS-Setup-$VERSION.exe"
rm -rf "$SPUB"
cp docs/installer.md "$OUT/Installer guide.md"

echo "== Sandbox licence and vendor tools"
cp licensing/sandbox/BrightHMS-Sandbox-Licence.lic "$OUT/"
mkdir -p "$OUT/Vendor"
LPUB=$(mktemp -d)
dotnet publish tools/BrightHMS.LicenceManager -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=false -o "$LPUB" --nologo -v q
cp "$LPUB/BrightHMS-LicenceManager.exe" "$OUT/Vendor/BrightHMS-LicenceManager-$VERSION.exe"
rm -rf "$LPUB"

echo "== Test robot (demonstration systems only)"
TPUB=$(mktemp -d)
dotnet publish tools/BrightHMS.TestBot -c Release -r win-x64 --self-contained -p:PublishTrimmed=false -o "$TPUB/BrightHMSTestBot" --nologo -v q
rm -f "$TPUB"/BrightHMSTestBot/*.pdb
cp tools/BrightHMS.TestBot/README.md "$TPUB/BrightHMSTestBot/How to run the test robot.md"
(cd "$TPUB" && zip -qr "$OUT/BrightHMS-TestBot-$VERSION.zip" BrightHMSTestBot)
rm -rf "$TPUB"

echo "== Software bill of materials (every NuGet and npm package shipped)"
python3 scripts/sbom.py "$VERSION" "$OUT/BrightHMS-SBOM-$VERSION.cdx.json"

echo "== Support runbook and go-live checklist (Word)"
pandoc docs/support-runbook.md -o "$OUT/BrightHMS-Support-Runbook-$VERSION.docx"
pandoc docs/go-live-checklist.md -o "$OUT/BrightHMS-Go-Live-Checklist-$VERSION.docx"

echo "== Installation guide"
NODE_PATH=$(npm root -g) node scripts/docs/install-guide.js "$OUT/BrightHMS-Installation-Guide-$VERSION.docx" "$VERSION"
ls -la "$OUT"
