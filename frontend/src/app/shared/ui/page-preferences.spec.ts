import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi
} from 'vitest';

import {
  readPageSize,
  validPageSize,
  writePageSize
} from './page-preferences';

describe('Preferencias de paginación', () => {

  beforeEach(() => {
    const storage = new Map<string, string>();

    vi.stubGlobal('localStorage', {
      get length() {
        return storage.size;
      },

      getItem: (key: string) =>
        storage.get(key) ?? null,

      setItem: (key: string, value: string) => {
        storage.set(key, value);
      },

      removeItem: (key: string) => {
        storage.delete(key);
      },

      clear: () => {
        storage.clear();
      },

      key: (index: number) =>
        Array.from(storage.keys())[index] ?? null
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('persiste valores válidos de manera independiente por pantalla', () => {
    writePageSize('organizations', 50);
    writePageSize('audit', 10);

    expect(readPageSize('organizations')).toBe(50);
    expect(readPageSize('audit')).toBe(10);
  });

  it('rechaza tamaños inválidos y conserva el valor seguro', () => {
    writePageSize('organizations', 5000);

    expect(readPageSize('organizations')).toBe(20);
    expect(validPageSize(0)).toBe(false);
    expect(validPageSize(100)).toBe(true);
  });

});