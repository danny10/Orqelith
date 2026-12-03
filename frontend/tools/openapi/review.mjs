import { readFileSync, mkdirSync, writeFileSync, realpathSync, existsSync } from 'node:fs';
import { resolve, relative, isAbsolute, dirname, join, basename } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import ts from 'typescript';
import { checkDtoContracts } from './dto-contracts.mjs';
import { compareFrontend, scanFrontend, contractChanges, scanPostman, comparePostman } from './route-contracts.mjs';

const frontend = realpathSync(resolve(dirname(fileURLToPath(import.meta.url)), '../..'));
const project = dirname(frontend);
const [inputArgument, outputArgument, baselineArgument] = process.argv.slice(2);
if (!inputArgument || !outputArgument || ![4,5].includes(process.argv.length)) {
  throw new Error('Usage: npm run openapi:review -- <directory with 3 approved JSON files> <new output directory outside project> [previous approved review directory]');
}
const input = realpathSync(resolve(inputArgument));
const output = resolve(outputArgument);
const outputParent = realpathSync(dirname(output));
const canonicalOutput = join(outputParent, basename(output));
const relation = relative(project, canonicalOutput);
if (!relation || (relation !== '..' && !relation.startsWith(`..${process.platform === 'win32' ? '\\' : '/'}`) && !isAbsolute(relation)) || existsSync(output)) {
  throw new Error('Output must be a new directory outside the project.');
}
// Never let the generator resolve a remote or filesystem reference from a document.
function checkRefs(value) {
  if (value === null || typeof value !== 'object') return;
  for (const [key, item] of Object.entries(value)) {
    if (['$ref', '$dynamicRef', '$recursiveRef'].includes(key) && (typeof item !== 'string' || !item.startsWith('#/'))) {
      throw new Error('Only in-document references are permitted');
    }
    if (key === 'externalValue') throw new Error('External example references are prohibited');
    checkRefs(item);
  }
}
const names = ['auth', 'clientes', 'cobros'];
const documents = names.map((name) => {
  const bytes = readFileSync(join(input, `${name}.json`));
  const document = JSON.parse(bytes.toString('utf8').replace(/^\uFEFF/, ''));
  if (!/^3\.[01]\./.test(document.openapi) || !document.paths || typeof document.paths !== 'object') {
    throw new Error(`Invalid OpenAPI 3 document: ${name}`);
  }
  checkRefs(document);
  return { name, document, sha256: createHash('sha256').update(bytes).digest('hex') };
});
const packageDirectory = join(frontend, 'node_modules', 'ng-openapi-gen');
const pkg = JSON.parse(readFileSync(join(packageDirectory, 'package.json'), 'utf8'));
if (pkg.version !== '1.1.0') throw new Error('Expected the approved ng-openapi-gen 1.1.0');
const binary = typeof pkg.bin === 'string' ? pkg.bin : pkg.bin?.['ng-openapi-gen'];
if (typeof binary !== 'string') throw new Error('Generator entry point not found');
const frontendRoutes = scanFrontend(ts, join(frontend, 'src', 'app'));
const missing = compareFrontend(frontendRoutes, documents);
mkdirSync(output);
writeFileSync(join(output, 'frontend-contract-report.json'), JSON.stringify({
  checked: frontendRoutes.length, missing, routes: frontendRoutes,
}, null, 2), { flag: 'wx' });
const collectionNames = ['Orqelith.postman_collection.json'];
const postmanRoutes = collectionNames.flatMap(name => scanPostman(JSON.parse(readFileSync(join(project, 'postman', name), 'utf8').replace(/^\uFEFF/, ''))).map(route => ({...route, collection: name})));
const missingPostman = comparePostman(postmanRoutes, documents);
writeFileSync(join(output, 'postman-contract-report.json'), JSON.stringify({checked: postmanRoutes.length, missing: missingPostman, routes: postmanRoutes}, null, 2), {flag:'wx'});
if (missing.length || missingPostman.length) throw new Error(`OpenAPI route mismatch: frontend ${missing.length}, Postman ${missingPostman.length}. See contract reports.`);
const dtoReport = checkDtoContracts(ts, frontend, frontendRoutes, documents);
writeFileSync(join(output, 'dto-contract-report.json'), JSON.stringify(dtoReport, null, 2), { flag: 'wx' });
if (dtoReport.issues.length) throw new Error(`DTO contract differences: ${dtoReport.issues.length}. See dto-contract-report.json.`);
if (baselineArgument) {
  const baseline = realpathSync(resolve(baselineArgument));
  const changes = documents.map(({name, document}) => {
    const previous = JSON.parse(readFileSync(join(baseline, `${name}.json`), 'utf8').replace(/^\uFEFF/, ''));
    if (!previous.paths || !/^3\.[01]\./.test(previous.openapi)) throw new Error(`Invalid baseline: ${name}`);
    checkRefs(previous);
    return {name, changedAreas: contractChanges(previous, document)};
  });
  writeFileSync(join(output, 'contract-drift.json'), JSON.stringify(changes, null, 2), { flag: 'wx' });
  if (changes.some(item => item.changedAreas.length)) throw new Error('Contract drift detected. Review contract-drift.json and approve a new baseline before generation.');
}

for (const { name, document } of documents) {
  const inputFile = join(output, `${name}.json`);
  const outputFolder = join(output, name);
  writeFileSync(inputFile, JSON.stringify(document, null, 2), { flag: 'wx' });
  // Use a fresh absolute output directory, never the app source or the existing generated clients.
  const configuration = JSON.parse(readFileSync(join(frontend, 'tools', 'openapi', `${name}.config.json`), 'utf8'));
  const configFile = join(output, `${name}.config.json`);
  writeFileSync(configFile, JSON.stringify({ ...configuration, input: inputFile, output: outputFolder }, null, 2), { flag: 'wx' });
  const result = spawnSync(process.execPath, [resolve(packageDirectory, binary), '--config', configFile], { cwd: output, stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) throw new Error(`Generator failed for ${name}: ${result.status}`);
}
writeFileSync(join(output, 'review-manifest.json'), JSON.stringify(documents.map(({ name, sha256, document }) => ({ name, sha256, paths: Object.keys(document.paths).sort() })), null, 2), { flag: 'wx' });
console.log(`Checked ${frontendRoutes.length} frontend call routes; generated contract review artifacts only. No application contracts changed.`);
