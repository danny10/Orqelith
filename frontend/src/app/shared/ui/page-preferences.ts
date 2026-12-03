const sizes = [10, 20, 50, 100] as const;
export function validPageSize(value: number): boolean {
  return sizes.some((size) => size === value);
}
export function readPageSize(key: string, fallback = 20): number {
  try {
    const value = Number(window.localStorage.getItem(`orqelith.page-size.${key}`));
    return validPageSize(value) ? value : fallback;
  } catch {
    return fallback;
  }
}
export function writePageSize(key: string, value: number): void {
  if (!validPageSize(value)) return;
  try {
    window.localStorage.setItem(`orqelith.page-size.${key}`, String(value));
  } catch {
    /* private mode */
  }
}
