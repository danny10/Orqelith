import { describe, expect, it } from 'vitest';
import { planMerge, resolveMerge } from './concurrency-merge';
import { stateIntentPlan } from './state-intent-review';

describe('Explicit review of state changes', () => {
  it.each([true, false])('does not reverse an already applied operation (%s)', (original) => {
    expect(stateIntentPlan('Estado', original, !original, 'Activa', 'Inactiva')).toBeNull();
  });
  it('requires explicit reconfirmation even if the latest state is unchanged', () => {
    const plan = stateIntentPlan('Estado', true, true, 'Activa', 'Inactiva')!;
    expect(plan.conflicts).toEqual(['state']);
    expect(() => resolveMerge(plan, new Map())).toThrow();
    expect(resolveMerge(plan, new Map([['state', 'draft']])).get('state')).toEqual(['Inactiva']);
    expect(resolveMerge(plan, new Map([['state', 'current']])).get('state')).toEqual(['Activa']);
  });
  it('requires an explicit state choice while merging independent editable text', () => {
    const plan = planMerge([
      { key: 'name', label: 'Nombre', original: ['A'], draft: ['B'], current: ['A'] },
      {
        key: 'state',
        label: 'Estado',
        original: [true],
        draft: [false],
        current: [true],
        requireChoice: true,
      },
    ]);
    expect(plan.conflicts).toEqual(['state']);
    expect([...resolveMerge(plan, new Map([['state', 'current']]))]).toEqual([
      ['name', ['B']],
      ['state', [true]],
    ]);
  });
  it('does not force a choice if the proposed and saved values already match', () => {
    const plan = planMerge([
      {
        key: 'state',
        label: 'Estado',
        original: [true],
        draft: [false],
        current: [false],
        requireChoice: true,
      },
    ]);
    expect(plan.conflicts).toEqual([]);
    expect(resolveMerge(plan, new Map()).get('state')).toEqual([false]);
  });
});
