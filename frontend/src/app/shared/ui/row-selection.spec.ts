import { describe, expect, it } from 'vitest';
import { allRowsSelected, toggleRow } from './row-selection';

describe('Page selection', () => {
  const a = { id: 'a' },
    b = { id: 'b' };
  const key = (row: { id: string }) => row.id;
  it('adds and removes by stable identity without mutating the source', () => {
    const initial = [a];
    expect(toggleRow(initial, b, key)).toEqual([a, b]);
    expect(toggleRow(initial, { id: 'a' }, key)).toEqual([]);
    expect(initial).toEqual([a]);
  });
  it('never reports all selected on an empty page', () => {
    expect(allRowsSelected([], () => true)).toBe(false);
    expect(allRowsSelected([a, b], (row) => row.id === 'a')).toBe(false);
    expect(allRowsSelected([a, b], () => true)).toBe(true);
  });
});
