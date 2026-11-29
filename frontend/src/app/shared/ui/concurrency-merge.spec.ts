import { describe, expect, it } from 'vitest';
import { planMerge, resolveMerge } from './concurrency-merge';
import type { MergeGroup } from './concurrency-merge';

function group<K extends string>(
  key: K,
  original: MergeGroup<K>['original'],
  draft: MergeGroup<K>['draft'],
  current: MergeGroup<K>['current'],
): MergeGroup<K> {
  return { key, label: key, original, draft, current };
}

describe('Three-way concurrency merge', () => {
  it('keeps independent local and remote edits', () => {
    const plan = planMerge([
      group('name', ['Original'], ['My name'], ['Original']),
      group('phone', ['1'], ['1'], ['2']),
    ]);
    expect(plan.conflicts).toEqual([]);
    expect([...resolveMerge(plan, new Map())]).toEqual([
      ['name', ['My name']],
      ['phone', ['2']],
    ]);
  });

  it('requires an explicit choice for competing edits', () => {
    const plan = planMerge([group('name', ['Original'], ['B'], ['A'])]);
    expect(plan.conflicts).toEqual(['name']);
    expect(() => resolveMerge(plan, new Map())).toThrow();
    expect(resolveMerge(plan, new Map([['name', 'current']])).get('name')).toEqual(['A']);
    expect(resolveMerge(plan, new Map([['name', 'draft']])).get('name')).toEqual(['B']);
  });

  it('does not report identical changes as conflicts', () => {
    const plan = planMerge([group('name', ['Original'], ['A'], ['A'])]);
    expect(plan.conflicts).toEqual([]);
    expect(resolveMerge(plan, new Map()).get('name')).toEqual(['A']);
  });

  it('preserves dependent fields as an atomic group', () => {
    const plan = planMerge([
      group('location', ['CO', 'ATL', 'BAQ'], ['CO', 'ATL', 'SOLEDAD'], ['CO', 'ANT', 'MED']),
    ]);
    expect(plan.conflicts).toEqual(['location']);
    expect(resolveMerge(plan, new Map([['location', 'current']])).get('location')).toEqual([
      'CO',
      'ANT',
      'MED',
    ]);
  });

  it('distinguishes empty values from null and preserves false and zero', () => {
    const plan = planMerge([group('fields', [null, true, 1], ['', false, 0], [null, true, 1])]);
    expect(resolveMerge(plan, new Map()).get('fields')).toEqual(['', false, 0]);
  });

  it('rejects duplicate groups and mismatched tuple sizes', () => {
    expect(() => planMerge([group('x', [1], [1], [1]), group('x', [1], [1], [1])])).toThrow();
    expect(() => planMerge([group('x', [1], [], [1])])).toThrow();
  });

  it('rejects decisions for fields without conflicts', () => {
    const plan = planMerge([group('name', ['A'], ['A'], ['B'])]);
    expect(() => resolveMerge(plan, new Map([['name', 'draft']]))).toThrow();
  });

  it('snapshots the inputs before the user resolves differences', () => {
    const draft = ['B'];
    const plan = planMerge([group('name', ['Original'], draft, ['A'])]);
    draft[0] = 'Changed later';
    expect(resolveMerge(plan, new Map([['name', 'draft']])).get('name')).toEqual(['B']);
  });
});
