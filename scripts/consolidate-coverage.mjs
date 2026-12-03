import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

const check = (ok, message) => { if (!ok) throw new Error(message); };
const count = (value, label) => {
  check(typeof value === 'string' && /^\d+$/.test(value) && Number.isSafeInteger(Number(value)), `Invalid coverage count: ${label}`);
  return Number(value);
};
const pct = (covered, total) => total === 0 ? null : Math.round(10000 * covered / total) / 100;
const sha = bytes => createHash('sha256').update(bytes).digest('hex');
const excluded = file => /(?:^|\/)(?:migrations|obj)\//i.test(file) || /(?:\.designer|\.g|\.generated|\.g\.i)\.cs$/i.test(file);
function decode(value) {
  return value.replace(/&(?:amp|lt|gt|quot|apos|#\d+|#x[0-9a-f]+);/gi, entity => {
    const known = { '&amp;':'&', '&lt;':'<', '&gt;':'>', '&quot;':'"', '&apos;':"'" };
    return known[entity] ?? String.fromCodePoint(entity.startsWith('&#x') ? parseInt(entity.slice(3,-1),16) : parseInt(entity.slice(2,-1),10));
  });
}
function attributes(text) {
  const result = {};
  const match = /^<\/?[\w:.-]+/.exec(text);
  let rest = text.slice(match[0].length).replace(/\/?\s*>$/, '');
  while (rest.trim()) {
    const m = /^\s+([\w:.-]+)\s*=\s*(?:"([^"]*)"|'([^']*)')/.exec(rest);
    check(m && !Object.hasOwn(result,m[1]), 'Invalid or duplicate XML attribute.');
    result[m[1]] = decode(m[2] ?? m[3]);
    rest = rest.slice(m[0].length);
  }
  return result;
}
/** Restricted parser for local Coverlet Cobertura output. No DTDs, external entities or network. */
export function parseCobertura(xml) {
  check(typeof xml === 'string' && !/<!DOCTYPE|<!ENTITY/i.test(xml), 'External XML definitions are not accepted.');
  const stack = [];
  const lines = new Map();
  const filesExcluded = new Set();
  const packageNames = new Set();
  let packageName, file, totals, last = 0, closed = false;
  const tags = /<!--[\s\S]*?-->|<\?[\s\S]*?\?>|<\/?[A-Za-z_][\w:.-]*(?:\s+(?:[^<>"']|"[^"]*"|'[^']*')*)?\s*\/?>/g;
  for (const match of xml.matchAll(tags)) {
    const between = xml.slice(last, match.index);
    check(!between.includes('<') && (!between.trim() || stack.at(-1) === 'source'), 'Unsupported XML text.');
    last = match.index + match[0].length;
    const tag = match[0];
    if (tag.startsWith('<?') || tag.startsWith('<!--')) continue;
    const name = /^<\/?([\w:.-]+)/.exec(tag)[1];
    if (tag.startsWith('</')) {
      check(stack.pop() === name, 'Unbalanced Cobertura XML.');
      if (name === 'class') file = undefined;
      if (name === 'package') packageName = undefined;
      if (name === 'coverage') closed = true;
      continue;
    }
    check(!closed, 'Unexpected second XML root.');
    const attrs = attributes(tag);
    const parent = stack.join('/');
    const empty = /\/\s*>$/.test(tag);
    if (parent === '' && name === 'coverage') {
      check(!totals && !empty, 'Invalid Cobertura root.');
      totals = { linesCovered:count(attrs['lines-covered'],'lines-covered'), linesValid:count(attrs['lines-valid'],'lines-valid'),
        branchesCovered:count(attrs['branches-covered'],'branches-covered'), branchesValid:count(attrs['branches-valid'],'branches-valid') };
      check(totals.linesCovered <= totals.linesValid && totals.branchesCovered <= totals.branchesValid && totals.linesValid > 0, 'Invalid raw coverage totals.');
    } else if (parent === 'coverage/packages' && name === 'package') {
      check(attrs.name, 'Missing package name.'); packageName = attrs.name; packageNames.add(packageName);
    } else if (parent === 'coverage/packages/package/classes' && name === 'class') {
      check(packageName && attrs.filename, 'Missing source filename.');
      file = attrs.filename.replaceAll('\\','/').replace(/^\.\//,'');
      check(file && !file.startsWith('/') && !/^[a-z]:/i.test(file) && !file.split('/').includes('..'), 'Expected project-relative Coverlet filenames.');
      if (excluded(file)) filesExcluded.add(`${packageName}/${file}`);
    } else if (parent === 'coverage/packages/package/classes/class/lines' && name === 'line') {
      check(packageName && file, 'Missing source context.');
      const number = count(attrs.number,'line number');
      const hits = count(attrs.hits,'line hits');
      check(number > 0, 'Invalid source line.');
      const key = JSON.stringify([packageName,file,number]);
      lines.set(key, (lines.get(key) ?? false) || hits > 0);
    }
    if (!empty) stack.push(name);
    else {
      if (name === 'class') file = undefined;
      if (name === 'package') packageName = undefined;
    }
  }
  check(!xml.slice(last).trim() && closed && !stack.length && totals && lines.size && packageNames.size, 'Incomplete Cobertura XML.');
  return { totals, lines, filesExcluded, packageNames };
}
function measure(lines, functionalOnly) {
  let valid = 0, covered = 0;
  for (const [key, hit] of lines) {
    const [, file] = JSON.parse(key);
    if (functionalOnly && excluded(file)) continue;
    valid++; if (hit) covered++;
  }
  return { covered, valid, percent:pct(covered,valid) };
}
export function mergeCoverage(unit, sql) {
  const combined = new Map(unit.lines);
  for (const [key, hit] of sql.lines) combined.set(key, (combined.get(key) ?? false) || hit);
  const identicalInstrumentedLines = unit.lines.size === sql.lines.size && [...unit.lines.keys()].every(key => sql.lines.has(key));
  const suite = report => ({ raw:report.totals, uniqueAll:measure(report.lines,false), functional:measure(report.lines,true), excludedFiles:report.filesExcluded.size });
  return { unit:suite(unit), sql:suite(sql), union:{ uniqueAll:measure(combined,false), functional:measure(combined,true),
      excludedFiles:new Set([...unit.filesExcluded,...sql.filesExcluded]).size, identicalInstrumentedLines,
      branchUnion:null },
    limits:'Unique lines are keyed by assembly, relative path and line. Branch counts are reported per suite only; no branch union is inferred. Generated/migration exclusions apply only to functional metrics.' };
}
export function parseVitestCoverage(log) {
  const clean = log.replace(/\x1b\[[0-?]*[ -/]*[@-~]/g,'');
  const match = [...clean.matchAll(/^\s*All files\s*\|\s*(\d+(?:\.\d+)?)\s*\|\s*(\d+(?:\.\d+)?)\s*\|\s*(\d+(?:\.\d+)?)\s*\|\s*(\d+(?:\.\d+)?)\s*\|/gm)].at(-1);
  check(match, 'Vitest V8 coverage totals not found.');
  const [statements, branches, functions, lines] = match.slice(1).map(Number);
  check([statements,branches,functions,lines].every(x => Number.isFinite(x) && x >= 0 && x <= 100), 'Invalid Vitest coverage totals.');
  return { statements, branches, functions, lines };
}
function walk(dir, out = []) {
  for (const item of fs.readdirSync(dir,{withFileTypes:true})) {
    const file = path.join(dir,item.name);
    if (item.isSymbolicLink()) continue;
    if (item.isDirectory()) walk(file,out); else if (item.isFile() && item.name === 'coverage.cobertura.xml') out.push(file);
  }
  return out;
}
function readSuite(dir) {
  const paths = walk(dir).sort();
  check(paths.length, `Coverage attachment missing: ${dir}`);
  const reports = paths.map(p => fs.readFileSync(p));
  const hashes = new Set(reports.map(sha));
  check(hashes.size === 1, `Multiple different coverage reports in a single suite: ${dir}`);
  return { parsed:parseCobertura(reports[0].toString('utf8')), sha256:[...hashes][0], identicalAttachments:reports.length };
}
export function summarizeEvidence(evidence) {
  const services = {};
  for (const name of ['Auth','Clientes','Cobros']) {
    const unit = readSuite(path.join(evidence,`Orqelith${name}.Tests-unit`));
    const sql = readSuite(path.join(evidence,`Orqelith${name}.Tests-sql`));
    services[name] = { ...mergeCoverage(unit.parsed,sql.parsed), attachments:{ unit:{sha256:unit.sha256,count:unit.identicalAttachments},sql:{sha256:sql.sha256,count:sql.identicalAttachments} } };
    check(services[name].union.functional.valid > 0, `Missing functional lines for ${name}`);
  }
  const frontend = parseVitestCoverage(fs.readFileSync(path.join(evidence,'vitest.log'),'utf8'));
  return { services, frontend, threshold:'No threshold imposed by the approved local policy.', limits:'Coverage is not correctness; Common may appear in more than one service report and is never summed across services.' };
}
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const [evidence,output] = process.argv.slice(2);
    check(evidence && output && process.argv.length === 4,'Usage: node scripts/consolidate-coverage.mjs <evidence> <output.json>');
    fs.writeFileSync(output,JSON.stringify(summarizeEvidence(evidence),null,2),{flag:'wx'});
    console.log(`Coverage saved to ${output}`);
  } catch (error) { console.error(error.message); process.exitCode=1; }
}
