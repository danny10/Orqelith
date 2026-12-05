import { test } from 'node:test';
import assert from 'node:assert/strict';
import { resolve, parse, sep } from 'node:path';
import { isAllowed, inspectLock, inspectInstalled, inspectTree } from './check.mjs';
test('approved licenses and explicit compounds', () => {
  for (const value of ['MIT','BlueOak-1.0.0','MPL-2.0','(Apache-2.0 AND BSD-3-Clause)','(MIT AND CC-BY-3.0)']) assert.equal(isAllowed(value), true);
});
test('unknown, missing and unapproved expressions fail closed', () => {
  for (const value of [null, undefined, '', 'GPL-3.0-only','MIT OR GPL-3.0-only','MIT AND ISC','SEE LICENSE IN LICENSE', ['MIT'], 'MIT*']) assert.equal(isAllowed(value), false);
});
test('only root is excluded; nested and optional dependencies checked', () => {
  const entries = inspectLock({lockfileVersion:3, packages:{'':{},'node_modules/a':{version:'1.0.0',license:'MIT'},'node_modules/a/node_modules/b':{version:'1.0.0',optional:true,license:'GPL-3.0-only'},'node_modules/orqelith-admin':{version:'1.0.0'}}});
  assert.deepEqual(entries.map(x=>x.approved),[true,false,false]);
});
test('invalid or empty inventory fails', () => {
  for (const value of [{},{lockfileVersion:3,packages:{'':{}}}]) assert.throws(()=>inspectLock(value));
});
test('installed metadata mismatch is rejected', () => {
  const entries=[{path:'node_modules/a',version:'1.0.0',license:'MIT'}];
  assert.equal(inspectInstalled(entries,process.cwd(),()=>JSON.stringify({version:'1.0.0',license:'GPL-3.0-only'})).length,1);
  assert.equal(inspectInstalled(entries,process.cwd(),()=>JSON.stringify({version:'1.0.0',license:'MIT'})).length,0);
});

test('missing required package fails; missing optional package is allowed', () => {
  const missing = () => { throw Object.assign(new Error('missing'), {code:'ENOENT'}); };
  const entry = {path:'node_modules/a',version:'1.0.0',license:'MIT'};
  assert.equal(inspectInstalled([entry],process.cwd(),missing).length,1);
  assert.equal(inspectInstalled([{...entry,optional:true}],process.cwd(),missing).length,0);
});
test('invalid paths and versions fail closed', () => {
  for (const [path,pkg] of [['node_modules/../a',{version:'1.0.0'}],['outside/a',{version:'1.0.0'}],['node_modules/a',{}],['node_modules/a',{version:'invalid'}]]) {
    assert.throws(()=>inspectLock({lockfileVersion:3,packages:{'':{},[path]:pkg}}));
  }
});
test('npm tree problems and unsuccessful execution fail', () => {
  const run = (status,problems) => () => ({status,stdout:JSON.stringify({problems}),stderr:''});
  assert.equal(inspectTree('.', 'npm-cli.js',run(0,[])),null);
  assert.ok(inspectTree('.', 'npm-cli.js',run(1,['extraneous: a'])));
  assert.ok(inspectTree('.', 'npm-cli.js',run(0,['missing: a'])));
  assert.ok(inspectTree('.', 'npm-cli.js',run(1,[])));
  assert.throws(()=>inspectTree('.',undefined));
});

test('filesystem root and trailing separators are supported; escape is rejected', () => {
  const root = resolve(parse(process.cwd()).root);
  const entry = {path:'node_modules/a',version:'1.0.0',license:'MIT'};
  const read = () => JSON.stringify({version:'1.0.0',license:'MIT'});
  assert.equal(inspectInstalled([entry],root,read).length,0);
  assert.equal(inspectInstalled([entry],process.cwd() + sep,read).length,0);
  const nestedRoot = resolve(root, 'tramavirel-test-root');
  assert.throws(() => inspectInstalled([{...entry,path:'../outside'}],nestedRoot,read), /Invalid package path/);
});
