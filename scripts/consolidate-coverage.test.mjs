import { test } from 'node:test';
import assert from 'node:assert/strict';
import { parseCobertura, mergeCoverage, parseVitestCoverage } from './consolidate-coverage.mjs';
const row = (file, values) => `<class name="C" filename="${file}"><methods><method name="M"><lines><line number="99" hits="1"/></lines></method></methods><lines>${values.map(([n,h])=>`<line number="${n}" hits="${h}"/>`).join('')}</lines></class>`;
const report = (a,b) => `<coverage lines-covered="2" lines-valid="4" branches-covered="1" branches-valid="2"><sources><source>C:\\synthetic</source></sources><packages><package name="App"><classes>${row('App/Service.cs',a)}${row('App/Migrations/Initial.cs',b)}${row('App/Service.cs',[[1,0]])}</classes></package></packages></coverage>`;
test('union uses exact source lines and excludes generated migrations only from functional metrics',()=>{
  const unit=parseCobertura(report([[1,1],[2,0]],[[3,0],[4,0]]));
  const sql=parseCobertura(report([[1,0],[2,2]],[[3,3],[4,4]]));
  const r=mergeCoverage(unit,sql);
  assert.deepEqual(r.union.uniqueAll,{covered:4,valid:4,percent:100});
  assert.deepEqual(r.union.functional,{covered:2,valid:2,percent:100});
  assert.deepEqual(r.unit.functional,{covered:1,valid:2,percent:50});
  assert.equal(r.union.branchUnion,null);
  assert.equal(r.union.identicalInstrumentedLines,true);
});
test('different instrumented source sets are explicitly flagged',()=>{
  const a=parseCobertura(report([[1,1]],[[3,1]]));
  const b=parseCobertura(report([[2,1]],[[3,1]]));
  assert.equal(mergeCoverage(a,b).union.identicalInstrumentedLines,false);
});
test('rejects malformed totals, paths, and external XML',()=>{
  assert.throws(()=>parseCobertura(report([[1,1]],[[3,1]]).replace('lines-covered="2"','lines-covered="99"')));
  assert.throws(()=>parseCobertura(report([[1,1]],[[3,1]]).replace('App/Service.cs','../Other.cs')));
  assert.throws(()=>parseCobertura('<!DOCTYPE coverage SYSTEM "https://invalid.test/a">'+report([[1,1]],[[3,1]])));
  assert.throws(()=>parseCobertura(report([[1,1]],[[3,1]]).replace('</coverage>','')));
});
test('V8 coverage uses the four totals without rounding them again',()=>{
  assert.deepEqual(parseVitestCoverage(' All files | 47.67 | 51.71 | 53.23 | 55.78 |'),{statements:47.67,branches:51.71,functions:53.23,lines:55.78});
  assert.throws(()=>parseVitestCoverage('All files | 101 | 0 | 0 | 0 |'));
});
