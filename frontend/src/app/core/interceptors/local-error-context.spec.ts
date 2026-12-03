import { describe, expect, it } from 'vitest';
import { LOCAL_ERROR_PRESENTATION } from './error.interceptor';
import { localErrorContext } from './local-error-context';

describe('Local error presentation context', () => {
  it('creates an independent context for every request', () => {
    const first = localErrorContext();
    const second = localErrorContext();
    expect(first).not.toBe(second);
    expect(first.get(LOCAL_ERROR_PRESENTATION)).toBe(true);
    first.set(LOCAL_ERROR_PRESENTATION, false);
    expect(second.get(LOCAL_ERROR_PRESENTATION)).toBe(true);
  });
});
