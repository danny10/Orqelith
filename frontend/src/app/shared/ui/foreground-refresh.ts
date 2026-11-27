import { filter, fromEvent, merge, throttleTime, timer } from 'rxjs';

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
