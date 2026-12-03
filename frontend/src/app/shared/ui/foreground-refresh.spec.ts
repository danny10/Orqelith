import { Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { foregroundReads, foregroundRefreshEvents, SilentRefreshGate } from './foreground-refresh';

afterEach(() => {
  vi.useRealTimers();
  vi.restoreAllMocks();
});
describe('Actualización automática en primer plano', () => {
  it('agrupa foco y visibilidad, consulta periódicamente y se detiene al cancelar', () => {
    vi.useFakeTimers();
    vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    const tick = vi.fn();
    const subscription = foregroundRefreshEvents().subscribe(tick);
    try {
      window.dispatchEvent(new Event('focus'));
      document.dispatchEvent(new Event('visibilitychange'));
      expect(tick).toHaveBeenCalledTimes(1);
      vi.advanceTimersByTime(60_000);
      expect(tick).toHaveBeenCalledTimes(2);
      subscription.unsubscribe();
      vi.advanceTimersByTime(60_000);
      expect(tick).toHaveBeenCalledTimes(2);
    } finally {
      subscription.unsubscribe();
    }
  });
  it('no consulta mientras la página está oculta', () => {
    vi.useFakeTimers();
    vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');
    const tick = vi.fn();
    const subscription = foregroundRefreshEvents().subscribe(tick);
    try {
      window.dispatchEvent(new Event('focus'));
      vi.advanceTimersByTime(120_000);
      expect(tick).not.toHaveBeenCalled();
    } finally {
      subscription.unsubscribe();
    }
  });
});

describe('Silent refresh gate', () => {
  it('does not consume the interval for a blocked request and accepts the next eligible event', () => {
    const gate = new SilentRefreshGate();
    expect(gate.tryStart(false, 20_000)).toBe(false);
    expect(gate.tryStart(true, 20_000)).toBe(true);
    expect(gate.tryStart(true, 29_999)).toBe(false);
    expect(gate.tryStart(true, 30_000)).toBe(true);
  });
});

describe('Exhausted foreground reads', () => {
  it('only advances the gate when an actual request starts', () => {
    const gate = new SilentRefreshGate();
    gate.markStarted(20_000);
    expect(gate.isReady(29_999)).toBe(false);
    expect(gate.isReady(30_000)).toBe(true);
    expect(gate.isReady(30_001)).toBe(true);
    gate.markStarted(30_001);
    expect(gate.isReady(40_000)).toBe(false);
  });
});

describe('Shared foreground read stream', () => {
  it('starts immediately, ignores overlapping or blocked reads and cancels the active read', () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-01-01T00:00:00Z'));
    vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    let eligible = true;
    const pending: Subject<number>[] = [];
    const read = vi.fn(() => {
      const stream = new Subject<number>();
      pending.push(stream);
      return stream;
    });
    const received = vi.fn();
    const sub = foregroundReads(() => eligible, read).subscribe(received);
    try {
      expect(read).toHaveBeenCalledTimes(1);
      vi.advanceTimersByTime(60_000);
      expect(read).toHaveBeenCalledTimes(1);
      pending[0].next(1);
      pending[0].complete();
      eligible = false;
      vi.advanceTimersByTime(60_000);
      expect(read).toHaveBeenCalledTimes(1);
      eligible = true;
      vi.advanceTimersByTime(60_000);
      expect(read).toHaveBeenCalledTimes(2);
      sub.unsubscribe();
      pending[1].next(2);
      expect(received).toHaveBeenCalledTimes(1);
    } finally {
      sub.unsubscribe();
    }
  });
});
