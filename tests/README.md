# Tests

xUnit projects, one per part of the system. Set `PAS_TEST_SQLSERVER` so they run against SQL Server (see `docs/developer-guide.md`); each run makes and drops its own databases.

`BrightPAS.DocGen.Tests` fails when a developer note is missing or the data dictionary or code guide is out of date. Run `scripts/generate-docs.sh` to fix it.
