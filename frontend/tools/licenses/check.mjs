import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { resolve, relative, isAbsolute, sep } from 'node:path';
import { spawnSync } from 'node:child_process';

const allowed = new Set([
  'MIT', 'Apache-2.0', 'BSD-2-Clause', 'BSD-3-Clause', 'ISC', '0BSD',
  'BlueOak-1.0.0', 'MPL-2.0', 'Python-2.0', 'CC-BY-4.0', 'CC-BY-3.0', 'CC0-1.0',
]);
// Preserve the existing explicit compound-expression policy. New expressions
// require review; never infer approval from individual approved identifiers.
const compounds = new Set(['Apache-2.0 AND BSD-3-Clause', 'MIT AND CC-BY-3.0']);
export function isAllowed(value) {
  if (typeof value !== 'string') return false;
  const expression = value.trim();
  return allowed.has(expression) || compounds.has(expression) ||
    (expression.startsWith('(') && expression.endsWith(')') && compounds.has(expression.slice(1, -1)));
}
export function inspectLock(lock) {
  if (lock?.lockfileVersion !== 3 || !lock.packages || typeof lock.packages !== 'object' || Array.isArray(lock.packages) || !Object.hasOwn(lock.packages, '')) {
    throw new Error('Expected npm lockfile v3 with root package');
  }
  const entries = Object.entries(lock.packages).filter(([path]) => path !== '');
  if (!entries.length) throw new Error('Empty dependency inventory');
  return entries.map(([path, pkg]) => {
    if (!/^(?:node_modules\/(?:@[a-z0-9._~-]+\/)?[a-z0-9._~-]+)(?:\/node_modules\/(?:@[a-z0-9._~-]+\/)?[a-z0-9._~-]+)*$/i.test(path) ||
        path.split('/').some(part => part === '.' || part === '..') ||
        !pkg || typeof pkg !== 'object' || Array.isArray(pkg) ||
        typeof pkg.version !== 'string' || !/^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?$/.test(pkg.version) ||
        (pkg.optional !== undefined && typeof pkg.optional !== 'boolean')) {
      throw new Error(`Invalid lock record: ${path}`);
    }
    return { path, version: pkg.version, optional: pkg.optional === true,
      license: pkg.license ?? null, approved: isAllowed(pkg.license) };
  });
}
export function inspectInstalled(entries, root, read = readFileSync) {
  return entries.flatMap(entry => {
    const path = resolve(root, entry.path, 'package.json');
    const fromRoot = relative(resolve(root), path);
    if (!fromRoot || isAbsolute(fromRoot) || fromRoot === '..' || fromRoot.startsWith(`..${sep}`)) throw new Error('Invalid package path');
    let pkg;
    try { pkg = JSON.parse(read(path, 'utf8')); }
    catch (error) { if (error.code === 'ENOENT') return entry.optional ? [] : [{ ...entry, reason: 'missing required package' }]; throw error; }
    return pkg.version !== entry.version || !isAllowed(pkg.license) || pkg.license !== entry.license
      ? [{ ...entry, installedVersion: pkg.version, installedLicense: pkg.license }] : [];
  });
}
// npm resolves platform-specific optional dependencies and checks the actual tree.
// Invoke its JS entry point without a shell (including on Windows).
export function inspectTree(root, npmPath, run = spawnSync) {
  if (!npmPath) throw new Error('Run via npm run licenses');
  const result = run(process.execPath, [npmPath, 'ls', '--all', '--json', '--include=dev', '--include=optional', '--include=peer'], {
    cwd: root, encoding: 'utf8', maxBuffer: 32 * 1024 * 1024, windowsHide: true,
  });
  if (result.error) throw result.error;
  const tree = JSON.parse(result.stdout);
  const problems = tree.problems ?? [];
  if (!Array.isArray(problems) || problems.some(p => typeof p !== 'string')) throw new Error('Invalid npm tree report');
  if (result.status !== 0 || problems.length) return { status: result.status, problems, error: result.stderr };
  return null;
}
function main() {
  const root = fileURLToPath(new URL('../../', import.meta.url));
  const lock = JSON.parse(readFileSync(resolve(root, 'package-lock.json'), 'utf8'));
  const entries = inspectLock(lock);
  const rejected = entries.filter(entry => !entry.approved);
  const mismatches = inspectInstalled(entries, root);
  const treeProblem = inspectTree(root, process.env.npm_execpath);
  console.log(JSON.stringify({ total: entries.length, rejected, mismatches, treeProblem, entries }, null, 2));
  if (rejected.length || mismatches.length || treeProblem) process.exitCode = 1;
}
if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { main(); } catch (error) { console.error(error.message); process.exitCode = 1; }
}
