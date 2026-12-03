import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ThemeStore } from './theme.store';

describe('ThemeStore', () => {
  afterEach(() => {
    TestBed.resetTestingModule();
    vi.unstubAllGlobals();
    document.documentElement.classList.remove('dark-theme');
  });
  it('still toggles the theme when the browser denies storage', () => {
    vi.stubGlobal('localStorage', {
      getItem: () => {
        throw new Error('Storage denied');
      },
      setItem: () => {
        throw new Error('Storage denied');
      },
    });
    const store = TestBed.inject(ThemeStore);
    expect(store.dark()).toBe(false);
    store.toggle();
    TestBed.tick();
    expect(store.dark()).toBe(true);
    expect(document.documentElement.classList.contains('dark-theme')).toBe(true);
  });
});
