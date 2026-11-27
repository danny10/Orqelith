import { Injectable, effect, signal } from '@angular/core';
@Injectable({ providedIn: 'root' })
export class ThemeStore {
  readonly dark = signal(localStorage.getItem('orqelith.theme') === 'dark');
  constructor() {
    effect(() => {
      document.documentElement.classList.toggle('dark-theme', this.dark());
      localStorage.setItem('orqelith.theme', this.dark() ? 'dark' : 'light');
    });
  }
  toggle(): void {
    this.dark.update((v) => !v);
  }
}
