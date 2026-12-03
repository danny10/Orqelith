import { exhaustMap, filter, fromEvent, merge, Observable, of, throttleTime, timer } from 'rxjs';

/** Read-only, foreground refresh; never counts as user activity. Consumers own cancellation. */
export function foregroundRefreshEvents() {
  return merge(
    timer(60_000, 60_000),
    fromEvent(window, 'focus'),
    fromEvent(document, 'visibilitychange'),
  ).pipe(
    filter(() => document.visibilityState === 'visible'),
    throttleTime(10_000),
  );
}

/** Per-view gate for manual/foreground lists; never blocks manual navigation. */
export class SilentRefreshGate {
  private lastRequestAt = 0;

  isReady(now = Date.now()): boolean {
    return now - this.lastRequestAt >= 10_000;
  }

  markStarted(now = Date.now()): void {
    this.lastRequestAt = now;
  }

  tryStart(eligible: boolean, now = Date.now()): boolean {
    if (!eligible || !this.isReady(now)) return false;
    this.markStarted(now);
    return true;
  }
}

/** A read starts immediately, then only on eligible foreground events. Overlapping
 * reads are ignored; the gate advances only when a request actually starts.
 * Consumers handle errors inside read() and own subscription cancellation. */
export function foregroundReads<T>(eligible: () => boolean, read: () => Observable<T>) {
  const gate = new SilentRefreshGate();
  return merge(
    of(true),
    foregroundRefreshEvents().pipe(filter(() => eligible() && gate.isReady())),
  ).pipe(
    exhaustMap(() => {
      gate.markStarted();
      return read();
    }),
  );
}
