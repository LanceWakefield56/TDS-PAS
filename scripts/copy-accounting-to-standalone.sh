#!/usr/bin/env bash
# Copies the shared accounting library and its tests from here (the master copy) into the source folder of the standalone accounting app,
# so both run the same code. Usage: scripts/copy-accounting-to-standalone.sh "/c/.../BrightPas Accounting/Source"
# Then build and test there: dotnet test, deploy/build-release.sh. The standalone app keeps its own project files, version and web host.
set -euo pipefail
to="${1:?Give the standalone app\'s Source folder}"
cd "$(dirname "$0")/.."
[ -d "$to/src/BrightPas.Accounting.Web" ] || { echo "That is not the standalone app's Source folder: $to"; exit 1; }
rm -rf "$to/src/BrightPas.Accounting"
mkdir -p "$to/src/BrightPas.Accounting"
tar -C src/Modules/BrightPas.Accounting --exclude=./bin --exclude=./obj -cf - . | tar -C "$to/src/BrightPas.Accounting" -xf -
cp tests/BrightPas.Accounting.Tests/*.cs "$to/tests/BrightPas.Accounting.Tests/"
echo "Copied. Now build and test the standalone app in $to."
