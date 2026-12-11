// Languages helper (0.43.0). Uses the TypeScript compiler to find every tx('…') / t('…') text in src.
//   node scripts/i18n.mjs keys            – write src/i18n/keys.json (the English list, for translators)
//   node scripts/i18n.mjs check           – how much of each language is translated; fails on {0} placeholders that don't match
import ts from 'typescript';
import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '../src');
const keys = new Set();
const walk = (d) => { for (const f of fs.readdirSync(d)) { const p = path.join(d, f); if (fs.statSync(p).isDirectory()) walk(p); else if (/\.tsx?$/.test(p)) scan(p); } };
function scan(file) {
  const sf = ts.createSourceFile(file, fs.readFileSync(file, 'utf8'), ts.ScriptTarget.Latest, true, file.endsWith('x') ? ts.ScriptKind.TSX : ts.ScriptKind.TS);
  const visit = (n) => {
    if (ts.isCallExpression(n) && ts.isIdentifier(n.expression) && (n.expression.text === 'tx' || n.expression.text === 't') && n.arguments.length > 0) {
      const a = n.arguments[0];
      if (ts.isStringLiteral(a) || ts.isNoSubstitutionTemplateLiteral(a)) keys.add(a.text);
    }
    ts.forEachChild(n, visit);
  };
  visit(sf);
}
walk(root);
// 0.46.0: texts printed on patient documents (server side) – translated in the same catalogues.
for (const k of JSON.parse(fs.readFileSync(path.resolve(root, '../../Localisation/document-texts.json'), 'utf8'))) keys.add(k);
const sorted = [...keys].sort((a, b) => a.localeCompare(b, 'en'));
const locales = path.join(root, 'i18n/locales');
const holes = (s) => (s.match(/\{\w+\}/g) ?? []).sort().join(',');

if (process.argv[2] === 'keys') {
  fs.writeFileSync(path.join(root, 'i18n/keys.json'), JSON.stringify(sorted, null, 1) + '\n');
  console.log(`${sorted.length} texts written to src/i18n/keys.json`);
} else {
  let bad = 0;
  for (const f of fs.readdirSync(locales).filter((x) => x.endsWith('.json')).sort()) {
    const cat = JSON.parse(fs.readFileSync(path.join(locales, f), 'utf8'));
    const done = sorted.filter((k) => cat[k]).length;
    for (const [k, v] of Object.entries(cat)) if (v && holes(k) !== holes(v)) { bad++; console.error(`${f}: placeholders differ: ${k}`); }
    console.log(`${f.padEnd(12)} ${String(done).padStart(5)} / ${sorted.length}  (${Math.round(100 * done / sorted.length)}%)`);
  }
  if (bad) process.exit(1);
}
