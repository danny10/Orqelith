import type { SessionLockManager } from './browser-session-lock.service';

export class TestLocks implements SessionLockManager {
  readonly names: string[] = [];
  private readonly queues = new Map<string, Promise<unknown>>();
  request<T>(name: string, callback: () => Promise<T>): Promise<T> {
    this.names.push(name);
    const result = (this.queues.get(name) ?? Promise.resolve()).then(callback);
    this.queues.set(
      name,
      result.catch(() => undefined),
    );
    return result;
  }
}
