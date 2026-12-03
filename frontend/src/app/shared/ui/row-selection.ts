/** A page-local selection; identity is supplied by each feature. */
export function allRowsSelected<T>(rows: readonly T[], checked: (row: T) => boolean): boolean {
  return rows.length > 0 && rows.every(checked);
}

export function toggleRow<T>(rows: readonly T[], row: T, key: (row: T) => string): T[] {
  const identity = key(row);
  return rows.some((item) => key(item) === identity)
    ? rows.filter((item) => key(item) !== identity)
    : [...rows, row];
}
