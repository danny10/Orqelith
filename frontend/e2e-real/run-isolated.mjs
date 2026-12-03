import fs from 'node:fs';
import path from 'node:path';
import http from 'node:http';
import net from 'node:net';
import { spawn, spawnSync } from 'node:child_process';
import { generateKeyPairSync, randomBytes } from 'node:crypto';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const work = path.dirname(root);
const origin = 'http://127.0.0.1:4318';
const check = (condition, message) => { if (!condition) throw new Error(message); };
const source = ['browser', ''].map(part => path.join(root, 'frontend', 'dist', 'orqelith-admin', part)).find(dir => fs.existsSync(path.join(dir, 'index.html')));
const fixtureProject = 'tools/IsolatedBrowserFixture/IsolatedBrowserFixture.csproj';
const expectedNames = ['OrqelithAuth', 'OrqelithClientes', 'OrqelithCobros'];
const aliases = ['auth', 'clientes', 'cobros'];
const safeDatabase = (name, service) => typeof name === 'string' && new RegExp(`^${service}Tests_[a-f0-9]{32}$`).test(name);

function run(command, args, cwd, env, log) {
  const fd = fs.openSync(log, 'wx');
  let result;
  try { result = spawnSync(command, args, { cwd, env, stdio: ['ignore', fd, fd], windowsHide: true }); }
  finally { fs.closeSync(fd); }
  if (result.error) throw result.error;
  check(result.status === 0, `${command} ${args[0]} falló; consulte ${log}`);
}
export async function runBrowserProcess(command, args, cwd, env, log) {
  const state = start(command, args, cwd, env, log);
  const code = await state.done;
  if (state.error) throw state.error;
  check(code === 0, `${command} ${args[0]} falló; consulte ${log}`);
}
function start(command, args, cwd, env, log, input = 'ignore') {
  const fd = fs.openSync(log, 'wx');
  let child;
  try { child = spawn(command, args, { cwd, env, stdio: [input, fd, fd], windowsHide: true }); }
  finally { fs.closeSync(fd); }
  const state = { child, log, error: null, closed: false, code: null };
  state.done = new Promise(resolve => {
    child.once('error', error => { state.error = error; });
    child.once('close', code => { state.closed = true; state.code = code; resolve(code); });
  });
  child.stdin?.on('error', error => { state.error = error; });
  return state;
}
async function waitFor(predicate, state, message, timeout = 180_000) {
  const stopAt = Date.now() + timeout;
  while (Date.now() < stopAt) {
    if (state?.error) throw state.error;
    check(!state?.closed, `${message}; proceso terminó. ${state?.log ?? ''}`);
    if (await predicate()) return;
    await delay(500);
  }
  throw new Error(`${message}; tiempo de espera agotado. ${state?.log ?? ''}`);
}
function port() {
  return new Promise((resolve, reject) => {
    const socket = net.createServer();
    socket.once('error', reject);
    socket.listen(0, '127.0.0.1', () => { const chosen = socket.address().port; socket.close(e => e ? reject(e) : resolve(chosen)); });
  });
}
function localEnvironment(home) {
  const keys = ['PATH','Path','SystemRoot','SYSTEMROOT','WINDIR','windir','COMSPEC','ComSpec','TEMP','TMP','DOTNET_ROOT','ProgramFiles','ProgramFiles(x86)','ProgramData','PROCESSOR_ARCHITECTURE','NUMBER_OF_PROCESSORS'];
  const env = Object.fromEntries(keys.filter(key => process.env[key] !== undefined).map(key => [key, process.env[key]]));
  return { ...env, HOME: home, USERPROFILE: home, APPDATA: home, LOCALAPPDATA: home, DOTNET_CLI_HOME: home,
    DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1', ASPNETCORE_ENVIRONMENT: 'Development', DOTNET_ENVIRONMENT: 'Development' };
}
function buildEnvironment() {
  const env = { ...process.env };
  for (const key of Object.keys(env)) if (/^(ORQELITH_|ORQ_|TRAMAVIREL_|ConnectionStrings__|Jwt__|Security__|Mail__|Auth__|Services__|ASPNETCORE_|DOTNET_STARTUP_HOOKS$|DOTNET_ADDITIONAL_DEPS$|DOTNET_SHARED_STORE$|DOTNET_HOSTING_STARTUP_ASSEMBLIES$|(?:AUTH|CLIENTES|COBROS)_DB_CONNECTION_STRING$)/i.test(key)) delete env[key];
  return { ...env, DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1' };
}
const media = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript; charset=utf-8', '.mjs': 'application/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.json': 'application/json; charset=utf-8', '.svg': 'image/svg+xml', '.png': 'image/png', '.ico': 'image/x-icon', '.jpg': 'image/jpeg', '.webp': 'image/webp', '.woff': 'font/woff', '.woff2': 'font/woff2', '.ttf': 'font/ttf' };
export function sameOriginServer(staticRoot, destinations) {
  return http.createServer((req, res) => {
    // Never act as an open proxy. Only the three owned loopback endpoints are eligible.
    let url;
    try { url = new URL(req.url, origin); } catch { res.writeHead(400).end(); return; }
    if (url.origin !== origin || !req.url.startsWith('/') || req.url.startsWith('//')) { res.writeHead(400).end(); return; }
    const match = url.pathname.match(/^\/(auth|clientes|cobros)-api(?=\/|$)/);
    if (match) {
      const target = destinations[match[1]];
      if (!Number.isInteger(target) || target < 1 || target > 65535) { res.writeHead(503).end(); return; }
      const forwarded = http.request({ hostname: '127.0.0.1', port: target,
        method: req.method, path: (url.pathname.slice(match[0].length) || '/') + url.search,
        headers: { ...req.headers, host: '127.0.0.1:4318' }, timeout: 30_000 }, upstream => {
        res.writeHead(upstream.statusCode, upstream.headers); upstream.pipe(res);
      });
      forwarded.on('timeout', () => forwarded.destroy());
      forwarded.on('error', () => { if (!res.headersSent) res.writeHead(502); res.end(); });
      req.on('aborted', () => forwarded.destroy()); req.pipe(forwarded); return;
    }
    if (!['GET','HEAD'].includes(req.method)) { res.writeHead(405).end(); return; }
    let relative;
    try { relative = decodeURIComponent(url.pathname).slice(1); } catch { res.writeHead(400).end(); return; }
    if (relative.includes('\\') || relative.includes('\0') || relative.split('/').some(s => s === '..')) { res.writeHead(400).end(); return; }
    let file = path.resolve(staticRoot, relative || 'index.html');
    if (!file.startsWith(path.resolve(staticRoot) + path.sep)) { res.writeHead(400).end(); return; }
    if (!fs.existsSync(file) || !fs.statSync(file).isFile()) {
      if (path.extname(relative)) { res.writeHead(404).end(); return; }
      file = path.join(staticRoot, 'index.html');
    }
    res.writeHead(200, { 'Content-Type': media[path.extname(file)] ?? 'application/octet-stream', 'Cache-Control': 'no-store' });
    if (req.method === 'HEAD') res.end(); else fs.createReadStream(file).on('error', () => res.destroy()).pipe(res);
  });
}
function inspectFixture(fixture) {
  [fixture.authDb, fixture.clientesDb, fixture.cobrosDb].forEach((name, index) => check(safeDatabase(name, expectedNames[index]), 'Base E2E no autorizada.'));
  check(new Set([fixture.authDb, fixture.clientesDb, fixture.cobrosDb]).size === 3, 'Bases E2E duplicadas.');
  check(JSON.stringify(fixture.migrationCounts) === '[20,8,10]', 'Inventario de migraciones inesperado.');
  for (const k of ['adminEmail','operatorEmail','companyEmail','globalEmail']) check(/^e2e-[a-z]+@example\.test$/.test(fixture[k]), 'Cuenta E2E no sintética.');
  for (const k of ['orgA','orgB','orgC','personA','personB','chargeA','chargeB']) check(/^[a-f0-9-]{36}$/i.test(fixture[k]), 'Identificador E2E inválido.');
}
function decoded(token, part) { return JSON.parse(Buffer.from(token.split('.')[part], 'base64url').toString('utf8')); }

async function main() {
  check(process.env.TRAMAVIREL_REAL_E2E === 'ISOLATED_TEST_DATABASES_CONFIRMED' && path.basename(root) === 'candidato' && path.basename(work).startsWith('validacion_aislada_'), 'Solo se admite la candidata aislada.');
  check(source, 'Falta build Angular de producción.');
  const privateHome = path.join(work, 'real-e2e-private'); fs.mkdirSync(privateHome, { recursive: false });
  const evidence = path.join(work, 'real_e2e_evidencia'); fs.mkdirSync(evidence);
  const resultFile = path.join(evidence, 'RESULTADO_E2E.json');
  const result = { status: 'INICIADO', phases: [], browser: null, cleanup: false, limits: 'HTTP local de Development; claves, usuarios y bases sintéticas. No certifica HTTPS o producción.' };
  const save = () => fs.writeFileSync(resultFile, JSON.stringify(result, null, 2));
  save();
  const password = 'E2E-' + randomBytes(24).toString('hex') + 'Aa1!';
  const recovery = randomBytes(16).toString('hex').toUpperCase();
  const key = randomBytes(48).toString('base64');
  const deliveryKey = randomBytes(48).toString('base64');
  const { privateKey, publicKey } = generateKeyPairSync('rsa', { modulusLength: 2048,
    privateKeyEncoding: {type:'pkcs8',format:'der'}, publicKeyEncoding: {type:'spki',format:'der'} });
  const kid = 'e2e-rsa-v1';
  const homeEnv = localEnvironment(privateHome);
  const buildEnv = buildEnvironment();
  let seeder, server, fixture;
  const children = [];
  const ports = {};
  async function stopHosts() {
    for (const s of [...children].reverse()) if (!s.closed) s.child.kill();
    await Promise.all(children.map(s => s.done)); children.length = 0;
    for (const alias of aliases) delete ports[alias];
  }
  async function startHosts(mode) {
    await stopHosts();
    for (const alias of aliases) ports[alias] = await port();
    // Distinct ephemeral ports, no routing to the user's running APIs.
    check(new Set(Object.values(ports)).size === 3 && !Object.values(ports).includes(4318), 'Puertos aislados duplicados.');
    const cutoff = new Date(Date.now() + 20 * 60_000).toISOString();
    const dbs = [fixture.authDb, fixture.clientesDb, fixture.cobrosDb];
    for (let i = 0; i < aliases.length; i++) {
      const alias = aliases[i], service = expectedNames[i];
      const connection = `Server=localhost;Database=${dbs[i]};Integrated Security=true;Encrypt=true;TrustServerCertificate=true;Pooling=false;`;
      const env = { ...homeEnv, ASPNETCORE_URLS: `http://127.0.0.1:${ports[alias]}`,
        [`TRAMAVIREL_${alias.toUpperCase()}_DB_CONNECTION_STRING`]: connection,
        ConnectionStrings__DefaultConnection: connection,
        Jwt__Issuer: 'OrqelithAuth', Jwt__Audience: 'OrqelithApis',
        Jwt__SigningAlgorithm: mode === 'HS256' ? 'HS256' : 'RS256',
        Jwt__Key: mode === 'Final' ? 'disabled' : key,
        Auth__BaseUrl: `http://127.0.0.1:${ports.auth}/`, Services__ClientesBaseUrl: `http://127.0.0.1:${ports.clientes}/`,
        Security__MfaKeyDirectory: path.join(privateHome, 'mfa'), Mail__SecurityFlowsEnabled: 'false',
        Mail__Mode: 'Mailpit', Mail__Mailpit__Host: '127.0.0.1', Mail__Mailpit__Port: '1',
        BrowserSession__AllowedOrigins__0: origin,
        Serilog__MinimumLevel__Default: 'Warning' };
      if (mode !== 'HS256') {
        env[`Jwt__RsaPublicKeys__${kid}`] = publicKey.toString('base64');
        if (mode === 'Dual') env.Jwt__AcceptLegacyUntilUtc = cutoff;
        if (alias === 'auth') { env.Jwt__RsaSigningKeyId = kid; env.Jwt__RsaPrivateKey = privateKey.toString('base64'); env.Jwt__RefreshDeliveryKey = deliveryKey; }
      }
      const binary = path.join(root, service, 'bin', 'Release', 'net10.0', `${service}.dll`);
      check(fs.existsSync(binary), 'Falta API compilada.');
      const state = start('dotnet', [binary], path.join(root, service), env, path.join(evidence, `${mode}-${alias}.log`));
      children.push(state);
      await waitFor(async () => {
        try { const r = await fetch(`http://127.0.0.1:${ports[alias]}/health/ready`, { signal: AbortSignal.timeout(4000) }); return r.ok; } catch { return false; }
      }, state, `API ${service} no lista`, 120_000);
    }
    result.phases.push({ mode, readiness: '3/3' }); save();
  }
  async function request(service, route, { method = 'GET', token, data, expected } = {}) {
    const r = await fetch(`http://127.0.0.1:${ports[service]}${route}`, {
      method, headers: { ...(token ? { Authorization: `Bearer ${token}` } : {}), ...(data !== undefined ? { 'Content-Type': 'application/json' } : {}) },
      ...(data === undefined ? {} : { body: JSON.stringify(data) }), redirect: 'error', signal: AbortSignal.timeout(30_000) });
    check(r.status === expected, `${service} ${method} ${route}: HTTP ${r.status}, esperado ${expected}.`);
    return r.status === 204 || r.status >= 400 ? null : (await r.json()).data;
  }
  async function validate(token, expected) {
    await request('auth', '/api/auth/session/validate', { token, expected: expected === 200 ? 204 : expected });
    await request('clientes', '/api/personas/listar', { method:'POST', data:{}, token, expected });
    await request('cobros', '/api/cobros/listar', { method:'POST', data:{}, token, expected });
  }
  try {
    server = sameOriginServer(source, ports);
    // Fail if occupied; never reuse an existing listener.
    await new Promise((resolve, reject) => { server.once('error', reject); server.listen(4318, '127.0.0.1', resolve); });
    run('dotnet', ['restore', fixtureProject], root, buildEnv, path.join(evidence, 'fixture-restore.log'));
    run('dotnet', ['build', fixtureProject, '-c', 'Release', '--no-restore'], root, buildEnv, path.join(evidence, 'fixture-build.log'));
    const fixtureBinary = path.join(root, 'tools','IsolatedBrowserFixture','bin','Release','net10.0','IsolatedBrowserFixture.dll');
    seeder = start('dotnet', [fixtureBinary], root, { ...homeEnv, ORQELITH_E2E_ISOLATED:'1', ORQELITH_E2E_PASSWORD:password, ORQELITH_E2E_RECOVERY:recovery }, path.join(evidence,'fixture.log'), 'pipe');
    const fixturePath = path.join(work, 'real-e2e-fixture.json');
    await waitFor(() => fs.existsSync(fixturePath) && fs.readFileSync(seeder.log,'utf8').includes('E2E_FIXTURE_READY'), seeder, 'No se crearon las bases sintéticas', 300_000);
    fixture = JSON.parse(fs.readFileSync(fixturePath,'utf8')); inspectFixture(fixture);
    result.databases = { auth:fixture.authDb, clientes:fixture.clientesDb, cobros:fixture.cobrosDb, migrations:fixture.migrationCounts }; save();
    await startHosts('HS256');
    const browserEnv = { ...buildEnv, CI:'true', NO_COLOR:'1', FORCE_COLOR:'0', TRAMAVIREL_REAL_E2E:'ISOLATED_TEST_DATABASES_CONFIRMED',
      PLAYWRIGHT_BROWSERS_PATH:path.join(work,'browser-cache'),
      TRAMAVIREL_E2E_EMAIL:fixture.operatorEmail, TRAMAVIREL_E2E_PASSWORD:password,
      TRAMAVIREL_E2E_GLOBAL_EMAIL:fixture.globalEmail, TRAMAVIREL_E2E_GLOBAL_PASSWORD:password, TRAMAVIREL_E2E_GLOBAL_RECOVERY:recovery,
      TRAMAVIREL_E2E_GLOBAL_ORG_NAME:'E2E Empresa A',
      TRAMAVIREL_E2E_COMPANY_EMAIL:fixture.companyEmail, TRAMAVIREL_E2E_COMPANY_PASSWORD:password,
      TRAMAVIREL_E2E_COMPANY_ORG_ID:fixture.orgA, TRAMAVIREL_E2E_COMPANY_OTHER_ORG_ID:fixture.orgB,
      TRAMAVIREL_E2E_MULTI_EMAIL:fixture.adminEmail, TRAMAVIREL_E2E_MULTI_PASSWORD:password,
      TRAMAVIREL_E2E_ORG_A:fixture.orgA, TRAMAVIREL_E2E_ORG_B:fixture.orgB, TRAMAVIREL_E2E_PERSON_A:fixture.personA, TRAMAVIREL_E2E_CHARGE_A:fixture.chargeA };
    await runBrowserProcess(process.execPath, ['node_modules/@playwright/test/cli.js','test','--config','playwright.real.config.ts'], path.join(root,'frontend'), browserEnv, path.join(evidence,'playwright-real.log'));
    const browserReport = JSON.parse(fs.readFileSync(path.join(root,'frontend','test-results','real-browser-results.json'),'utf8'));
    const stats = browserReport.stats;
    check(stats.expected === 4 && stats.unexpected === 0 && stats.skipped === 0 && stats.flaky === 0, 'Playwright real incompleto.');
    result.browser = { passed:stats.expected, failed:stats.unexpected, skipped:stats.skipped, flaky:stats.flaky }; save();
    // Use a separate synthetic session; no browser or real account credentials are persisted.
    const old = await request('auth','/api/auth/login',{method:'POST',data:{email:fixture.companyEmail,password,codigoMfa:null},expected:200});
    check(decoded(old.accessToken,0).alg === 'HS256' && old.organizationId.toLowerCase() === fixture.orgA.toLowerCase(), 'Emisión inicial HS256 inválida.');
    await validate(old.accessToken,200);
    const claims = decoded(old.accessToken,1);
    await startHosts('Dual');
    await validate(old.accessToken,200);
    const next = await request('auth','/api/auth/refresh',{method:'POST',data:{refreshToken:old.refreshToken},expected:200});
    const nextHeader = decoded(next.accessToken,0), nextClaims = decoded(next.accessToken,1);
    check(nextHeader.alg === 'RS256' && nextHeader.kid === kid && nextClaims.sid === claims.sid && nextClaims.ctx === claims.ctx && nextClaims.org_id === claims.org_id, 'La renovación cambió la sesión, contexto o algoritmo.');
    await validate(next.accessToken,200);
    await validate(old.accessToken,200);
    // Explicit isolated final configuration, not a cutover of the real installation.
    await startHosts('Final');
    await validate(old.accessToken,401);
    await validate(next.accessToken,200);
    const final = await request('auth','/api/auth/refresh',{method:'POST',data:{refreshToken:next.refreshToken},expected:200});
    const finalClaims = decoded(final.accessToken,1);
    check(decoded(final.accessToken,0).alg === 'RS256' && finalClaims.sid === claims.sid && finalClaims.ctx === claims.ctx, 'Renovación final no conservó la sesión.');
    await request('auth','/api/auth/logout',{method:'POST',token:final.accessToken,data:{},expected:204});
    await validate(final.accessToken,401);
    result.transition = { legacyCoexistence:true, rsaRefreshSameSession:true, legacyRejectedFinal:true, rsaRefreshAfterFinal:true, revokedAcrossThreeApis:true }; save();
    result.status = 'PRUEBAS_APROBADAS';
  } catch (error) {
    result.status = 'BLOQUEADO'; result.error = error.message; throw error;
  } finally {
    // Stop only processes created by this harness; never kill by process name.
    await stopHosts();
    if (server?.listening) { server.closeAllConnections(); await new Promise(resolve => server.close(resolve)); }
    if (seeder) {
      if (!seeder.closed && !seeder.child.stdin.destroyed) seeder.child.stdin.end();
      const code = await seeder.done;
      result.cleanup = code === 0 && fs.readFileSync(seeder.log,'utf8').includes('E2E_FIXTURE_CLEANED');
      if (!result.cleanup && result.status !== 'BLOQUEADO') result.status = 'LIMPIEZA_O_PRUEBA_PENDIENTE';
    }
    save();
  }
  check(result.status === 'PRUEBAS_APROBADAS' && result.cleanup, `E2E o limpieza no aprobada: ${resultFile}`);
  result.status = 'APROBADO'; save();
  console.log(`E2E real: ${result.browser.passed}/${result.browser.passed}, transición JWT y aislamiento aprobados; bases sintéticas retiradas.`);
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main().catch(error => { console.error(error.message); process.exitCode = 1; });
