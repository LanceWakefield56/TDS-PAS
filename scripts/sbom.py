#!/usr/bin/env python3
"""0.41.0: software bill of materials (CycloneDX 1.5 JSON) for a BrightHMS release, from the .NET SDK's own package list and the
UI's package-lock.json – no extra tools. Usage: scripts/sbom.py <version> <output.json>
Lists every NuGet package (direct and transitive) of the shipped projects and every npm package bundled into the web UI."""
import json, subprocess, sys, uuid, datetime, pathlib

root = pathlib.Path(__file__).resolve().parent.parent
version, out = sys.argv[1], sys.argv[2]
projects = ["src/Platform/BrightHMS.Web/BrightHMS.Web.csproj", "src/Installer/BrightHMS.Setup/BrightHMS.Setup.csproj"]
components, seen = [], set()

for proj in projects:
    raw = subprocess.run(["dotnet", "list", str(root / proj), "package", "--include-transitive", "--format", "json"],
                         check=True, capture_output=True, text=True).stdout
    for p in json.loads(raw).get("projects", []):
        for fw in p.get("frameworks", []):
            for kind in ("topLevelPackages", "transitivePackages"):
                for pkg in fw.get(kind, []):
                    name, ver = pkg["id"], pkg.get("resolvedVersion") or pkg.get("requestedVersion")
                    purl = f"pkg:nuget/{name}@{ver}"
                    if purl in seen: continue
                    seen.add(purl)
                    components.append({"type": "library", "name": name, "version": ver, "purl": purl, "bom-ref": purl,
                                       "properties": [{"name": "brighthms:scope", "value": "direct" if kind == "topLevelPackages" else "transitive"}]})

lock = json.loads((root / "src/Platform/BrightHMS.Web/ClientApp/package-lock.json").read_text())
for path, pkg in lock.get("packages", {}).items():
    if not path or pkg.get("dev"): continue          # the root project and build-only tools are not shipped
    name = path.split("node_modules/")[-1]
    ver = pkg.get("version")
    purl = f"pkg:npm/{name.replace('@', '%40', 1) if name.startswith('@') else name}@{ver}"
    if purl in seen: continue
    seen.add(purl)
    c = {"type": "library", "name": name, "version": ver, "purl": purl, "bom-ref": purl}
    if pkg.get("license"): c["licenses"] = [{"expression": pkg["license"]}]
    components.append(c)

bom = {"bomFormat": "CycloneDX", "specVersion": "1.5", "serialNumber": f"urn:uuid:{uuid.uuid4()}", "version": 1,
       "metadata": {"timestamp": datetime.datetime.now(datetime.timezone.utc).isoformat(timespec="seconds"),
                    "component": {"type": "application", "name": "BrightHMS", "version": version, "bom-ref": "brighthms"}},
       "components": sorted(components, key=lambda c: c["purl"])}
pathlib.Path(out).write_text(json.dumps(bom, indent=1))
print(f"SBOM: {len(components)} components -> {out}")
