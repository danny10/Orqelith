// Vitest 4.1 aliases document.defaultView and window to the Node global in jsdom.
// Take Web Storage from Vitest's original jsdom window, not Node's native globals.
type StorageWindow = Pick<Window, 'localStorage' | 'sessionStorage'>;
const scope = globalThis as typeof globalThis & { jsdom?: { window: StorageWindow } };
const browser = scope.jsdom?.window;

if (!browser) {
  throw new Error('The Angular unit-test environment must provide a jsdom window.');
}

for (const key of ['localStorage', 'sessionStorage'] as const) {
  const storage = browser[key];
  if (!storage || typeof storage.getItem !== 'function' || typeof storage.setItem !== 'function') {
    throw new Error(`The jsdom window does not provide working ${key}.`);
  }

  if (!Object.is(browser, globalThis)) {
    Object.defineProperty(globalThis, key, {
      configurable: true,
      enumerable: true,
      writable: true,
      value: storage,
    });
  }
}

export {};
