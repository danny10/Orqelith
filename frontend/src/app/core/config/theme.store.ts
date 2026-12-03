import { Injectable, effect, signal } from '@angular/core';

function readDarkTheme(): boolean {
  try {
    return window.localStorage.getItem('orqelith.theme') === 'dark';
  } catch {
    return false;
  }
}

@Injectable({ providedIn: 'root' })
export class ThemeStore {
  readonly dark = signal(readDarkTheme());
  constructor() {
    effect(() => {
      document.documentElement.classList.toggle('dark-theme', this.dark());
      try {
        window.localStorage.setItem('orqelith.theme', this.dark() ? 'dark' : 'light');
      } catch {
        // The selected theme remains available for this page when storage is blocked.
      }
    });
  }
  toggle(): void {
    this.dark.update((v) => !v);
  }
}
