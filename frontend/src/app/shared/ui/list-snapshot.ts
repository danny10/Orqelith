/** Compare ordered snapshots by the fields that affect the current list. */
export function sameRows<T>(
  previous: readonly T[],
  next: readonly T[],
  same: (a: T, b: T) => boolean,
): boolean {
  return (
    previous.length === next.length &&
    previous.every((row, index) => {
      const other = next[index];
      return other !== undefined && same(row, other);
    })
  );
}
