import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, writeFileSync, rmSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';
import { scanFrontend, compareFrontend, contractChanges, scanPostman, comparePostman } from './route-contracts.mjs';

function fixture(code, action) {
  const root = mkdtempSync(join(tmpdir(), 'orq-routes-'));
  try {
    writeFileSync(join(root, 'api.ts'), code);
    action(root);
  } finally { rmSync(root, { recursive: true, force: true }); }
}

test('route scanner resolves property, helper, dynamic segment and conditional literal', () => {
  fixture(`class Api {
    base = \`\${environment.authApi}/api/organizations\`;
    url(id: string) { return \`\${this.base}/\${encodeURIComponent(id)}\`; }
    read(id: string) { return this.http.get(id ? this.url(id) : \`\${this.base}/current\`); }
    update(id: string) { return this.http.patch(this.url(id), {}); }
  }`, (root) => {
    const routes = scanFrontend(ts, root);
    assert.deepEqual(routes.map(({method,path}) => [method,path]).sort(), [
      ['GET','/api/organizations/{param}'], ['GET','/api/organizations/current'], ['PATCH','/api/organizations/{param}'],
    ].sort());
  });
});

test('route scanner resolves dynamic full path from both call sites', () => {
  fixture(`class Api {
    select(id: string) { return this.context(\`context/\${encodeURIComponent(id)}\`); }
    leave() { return this.context('context/leave'); }
    context(path: string) { return this.http.post(\`\${environment.authApi}/api/\${path}\`, {}); }
  }`, (root) => {
    assert.deepEqual(scanFrontend(ts,root).map(r=>r.path).sort(), ['/api/context/{param}','/api/context/leave'].sort());
  });
});

test('unsupported request expression is not silently excluded', () => {
  fixture('class Api { get(url: string) { return this.http.get(url); } }', (root) => {
    assert.throws(() => scanFrontend(ts, root), /Unsupported route expression/);
  });
});

test('HTTP verb, service and literal/parameter path must match', () => {
  const requested = [
    {service:'auth', method:'PATCH', path:'/api/items/{param}'},
    {service:'auth', method:'GET', path:'/api/items/{param}'},
    {service:'auth', method:'PATCH', path:'/api/items/current'},
    {service:'cobros', method:'PATCH', path:'/api/items/{param}'},
  ];
  const documents = [{ name:'auth', document:{paths:{'/api/items/{id}':{patch:{}}}} }];
  assert.deepEqual(compareFrontend(requested,documents), requested.slice(1));
});

test('all current source routes are readable without manually registered route lists', () => {
  const root = join(dirname(fileURLToPath(import.meta.url)), '../../src/app');
  const routes = scanFrontend(ts,root);
  assert.ok(routes.length > 0);
  assert.ok(routes.some(r => r.method === 'POST' && r.path === '/api/auth/contexto/{param}'));
  assert.ok(routes.some(r => r.method === 'POST' && r.path === '/api/auth/contexto/salir'));
});


test('contract drift includes DTO changes and ignores JSON member order', () => {
  const previous = {paths:{'/api/items':{get:{responses:{'200':{description:'ok'}}}}}, components:{schemas:{Item:{type:'object',properties:{id:{type:'string'},name:{type:'string'}}}}}};
  const reordered = {components:{schemas:{Item:{properties:{name:{type:'string'},id:{type:'string'}},type:'object'}}}, paths:previous.paths};
  assert.deepEqual(contractChanges(previous, reordered), []);
  reordered.components.schemas.Item.properties.id.type = 'integer';
  assert.deepEqual(contractChanges(previous, reordered), ['components']);
  reordered.paths = {};
  assert.deepEqual(contractChanges(previous, reordered), ['paths','components']);
});


test('Postman checks nested folders, verb, service and concrete or variable route segments', () => {
  const collection = {item:[{item:[{name:'read', request:{method:'POST',url:'{{clientesUrl}}/api/personas/buscar'}}, {name:'patch',request:{method:'PATCH',url:{raw:'{{clientesUrl}}/api/personas/{{id}}'}}}, {name:'literal',request:{method:'GET',url:'{{authUrl}}/api/catalogos/geografia/CO?x=1'}}, {name:'health',request:{method:'GET',url:'{{authUrl}}/health'}}]}]};
  const routes=scanPostman(collection);
  assert.equal(routes.length,3);
  const docs=[{name:'clientes',document:{paths:{'/api/personas/buscar':{post:{}},'/api/personas/{id}':{patch:{}}}}},{name:'auth',document:{paths:{'/api/catalogos/geografia/{pais}':{get:{}}}}}];
  assert.deepEqual(comparePostman(routes,docs),[]);
  assert.deepEqual(comparePostman([{...routes[0],method:'GET'}],docs).length,1);
  assert.deepEqual(comparePostman([{...routes[0],service:'auth'}],docs).length,1);
  assert.throws(()=>scanPostman({item:[{name:'invalid',request:{method:'GET',url:'https://example.invalid/api/foo'}}]}),/Unsupported Postman/);
});

test('consolidated collection retains isolation guard, admin-only general customer reads and restricted charge reference', () => {
  const root=join(dirname(fileURLToPath(import.meta.url)), '../../../postman');
  const collection=JSON.parse(readFileSync(join(root,'Orqelith.postman_collection.json'),'utf8').replace(/^\uFEFF/,''));
  const routes=scanPostman(collection);
  const flatten=items=>items.flatMap(item=>item.item?flatten(item.item):[item]);
  const items=flatten(collection.item);
  assert.ok(routes.length>0);
  assert.equal(new Set(items.map(item=>item.name.split(' ·')[0])).size,items.length);
  assert.match(collection.event.filter(e=>e.listen==='prerequest').flatMap(e=>e.script.exec).join('\n'),/BD_AISLADA_VERIFICADA/);
  const operator=items.filter(item=>item.request?.auth?.bearer?.some(token=>token.value==='{{operadorToken}}') && (typeof item.request.url==='string'?item.request.url:item.request.url.raw).startsWith('{{clientesUrl}}/api/'));
  assert.ok(operator.length>1);
  const reduced=operator.filter(item=>item.request.method==='GET' && (typeof item.request.url==='string'?item.request.url:item.request.url.raw).endsWith('/cobro'));
  assert.equal(reduced.length,1);
  for (const item of operator) {
    const script=item.event.filter(e=>e.listen==='test').flatMap(e=>e.script.exec).join('\n');
    assert.match(script,reduced.includes(item)?/status\(200\)/:/status\(403\)/);
  }
  const ids=new Set(items.map(item=>item.name.split(' ·')[0]));
  for(const required of ['03.01a','15.08','16.02','22.02','22.04','11.06','11.06a','23.02','23.03','17.05','17.07','03.05a','03.05c','03.08b','03.08d','04.04','04.05','04.07','04.08','04.09','04.11','04.12','04.17a','04.17c','15.10','18.04','18.07','24.05','24.06','25.02','25.03']) assert.ok(ids.has(required),`Missing critical case ${required}`);
});

test('essential Postman scenarios preserve dependencies and do not hide extra HTTP calls', () => {
 const root=join(dirname(fileURLToPath(import.meta.url)), '../../../postman');
 const collection=JSON.parse(readFileSync(join(root,'Orqelith.postman_collection.json'),'utf8'));
 const items=collection.item.flatMap(f=>f.item); const ids=items.map(i=>i.name.split(' ·')[0]);
 const before=(x,y)=>assert.ok(ids.indexOf(x)>=0 && ids.indexOf(x)<ids.indexOf(y),`${x} before ${y}`);
 for(const pair of [['03.01','03.01a'],['03.01','03.05'],['03.02','03.08'],['04.09','04.11'],['04.11','04.10'],['09.01','15.08'],['15.08','15.10'],['09.09','09.07'],['12.03','24.04'],['22.02','16.02'],['16.02','22.04']])before(...pair);
 assert.doesNotMatch(JSON.stringify(collection),/pm\.sendRequest|pm\.execution\.runRequest/);
 const scripts=id=>items.find(i=>i.name.startsWith(id+' ·')).event.flatMap(e=>e.script.exec).join('\n');
 assert.match(scripts('12.03'),/__auditDocumentoB/);assert.match(scripts('09.01'),/orgContextToken/);
 assert.match(scripts('06.06'),/sucursalId/);
});
