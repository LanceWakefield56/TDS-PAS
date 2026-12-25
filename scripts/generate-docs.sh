#!/usr/bin/env bash
# Rewrites the data dictionary (docs/data-dictionary*) and the code guide (docs/code-guide) from the source code.
# Run it after any change to a table, class, screen or address. The build stops when a note is missing or a page is out of date.
#   scripts/generate-docs.sh          rewrite the pages
#   scripts/generate-docs.sh check    only say what is missing or out of date
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet run --project tools/BrightPAS.DocGen -- "${1:-write}"
