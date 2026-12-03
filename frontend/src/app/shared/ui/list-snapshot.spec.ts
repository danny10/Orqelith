import { describe, expect, it } from 'vitest';
import { sameRows } from './list-snapshot';

describe('ordered list snapshots', () => {
  const rows = [
    { id: 1, label: 'A' },
    { id: 2, label: 'B' },
  ];
  const same = (a: (typeof rows)[number], b: (typeof rows)[number]) =>
    a.id === b.id && a.label === b.label;
  it('retains equal rows even when new objects are returned', () => {
    expect(
      sameRows(
        rows,
        rows.map((row) => ({ ...row })),
        same,
      ),
    ).toBe(true);
  });
  it('detects changes in order, length and content', () => {
    expect(sameRows(rows, [...rows].reverse(), same)).toBe(false);
    expect(sameRows(rows, rows.slice(1), same)).toBe(false);
    expect(sameRows(rows, [{ id: 1, label: 'Changed' }, rows[1]], same)).toBe(false);
  });
});
