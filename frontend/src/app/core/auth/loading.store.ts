import { Injectable, computed, signal } from '@angular/core';
@Injectable({ providedIn: 'root' })
export class LoadingStore {
  private readonly count = signal(0);
  readonly loading = computed(() => this.count() > 0);
  start(): void {
    this.count.update((v) => v + 1);
  }
  stop(): void {
    this.count.update((v) => Math.max(0, v - 1));
  }
}
