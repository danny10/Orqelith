import { afterEach, describe, expect, it, vi } from 'vitest';
import { foregroundRefreshEvents } from './foreground-refresh';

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
