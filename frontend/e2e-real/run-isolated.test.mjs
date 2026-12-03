import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import http from 'node:http';
import { sameOriginServer, runBrowserProcess } from './run-isolated.mjs';
const listen = server => new Promise((resolve,reject) => { server.once('error',reject); server.listen(0,'127.0.0.1',()=>resolve(server.address().port)); });
const close = server => new Promise(resolve => { server.closeAllConnections(); server.close(resolve); });
test('isolated proxy preserves API route, cookie headers and SPA fallback without external targets', async () => {
  const root = fs.mkdtempSync(path.join(os.tmpdir(),'orq-proxy-test-'));
  fs.writeFileSync(path.join(root,'index.html'),'SPA');
  fs.writeFileSync(path.join(root,'main.js'),'console.log(1)');
  const upstream = http.createServer((req,res)=>{res.setHeader('Set-Cookie',['test=a; HttpOnly','proof=b; HttpOnly']);res.end(req.url);});
  const up = await listen(upstream);
  const proxy = sameOriginServer(root,{auth:up}); const port = await listen(proxy);
  const base = `http://127.0.0.1:${port}`;
  try {
    const route = await fetch(base+'/auth-api/api/example?q=1');
    assert.equal(await route.text(),'/api/example?q=1');
    assert.equal(route.headers.getSetCookie().length,2);
    assert.equal(await (await fetch(base+'/dashboard')).text(),'SPA');
    assert.match((await fetch(base+'/main.js')).headers.get('content-type'),/javascript/);
    assert.equal((await fetch(base+'/missing.js')).status,404);
    assert.equal((await fetch(base+'/clientes-api/api/example')).status,503);
    const status = await new Promise((resolve,reject)=>{const req=http.request({host:'127.0.0.1',port,path:'http://example.test/api',method:'GET'},res=>{res.resume();resolve(res.statusCode);});req.on('error',reject);req.end();});
    assert.equal(status,400);
  } finally { await close(proxy); await close(upstream); fs.rmSync(root,{recursive:true,force:true}); }
});

// A browser is a child process of the runner; it must be able to reach the
// in-process proxy while the parent waits for the child to finish.
test('browser child can load the SPA and API through the parent proxy without blocking its event loop', async () => {
  const root = fs.mkdtempSync(path.join(os.tmpdir(),'orq-proxy-child-'));
  fs.writeFileSync(path.join(root,'index.html'),'SPA');
  const upstream = http.createServer((req,res)=>res.end(req.url));
  const up = await listen(upstream);
  const proxy = sameOriginServer(root,{auth:up});
  const proxyPort = await listen(proxy);
  const base = `http://127.0.0.1:${proxyPort}`;
  const child = `const base=process.argv[1]; const timeout=()=>AbortSignal.timeout(3000);
    (async()=>{ const spa=await fetch(base+'/usuarios',{signal:timeout()});
    if(spa.status!==200 || await spa.text()!=='SPA') throw Error('SPA unavailable');
    const api=await fetch(base+'/auth-api/api/example',{signal:timeout()});
    if(api.status!==200 || await api.text()!=='/api/example') throw Error('API unavailable');
    })().catch(e=>{console.error(e.message);process.exitCode=1;});`;
  try {
    await runBrowserProcess(process.execPath,['-e',child,base],root,process.env,path.join(root,'child.log'));
    assert.equal(fs.readFileSync(path.join(root,'child.log'),'utf8'),'');
  } finally { await close(proxy); await close(upstream); fs.rmSync(root,{recursive:true,force:true}); }
});

test('browser child failure remains a blocking error', async () => {
  const root = fs.mkdtempSync(path.join(os.tmpdir(),'orq-proxy-child-failure-'));
  try {
    await assert.rejects(runBrowserProcess(process.execPath,['-e','process.exitCode=7'],root,process.env,path.join(root,'child.log')),/falló/);
  } finally { fs.rmSync(root,{recursive:true,force:true}); }
});
