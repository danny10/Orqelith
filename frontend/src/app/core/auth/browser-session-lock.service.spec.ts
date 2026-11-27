import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { firstValueFrom, of, Subject, throwError } from 'rxjs';
import { BROWSER_SESSION_LOCKS, BrowserSessionLockService } from './browser-session-lock.service';
import { SessionStore } from './session.store';
import { TestLocks } from './browser-session-lock.testing';
import { Injector } from '@angular/core';

describe('BrowserSessionLockService', () => {
  beforeEach(() => sessionStorage.clear());
  afterEach(() => sessionStorage.clear());
  it('serializes independent tab instances that share a cookie handle', async () => {
    const locks = new TestLocks();
    TestBed.configureTestingModule({
      providers: [{ provide: BROWSER_SESSION_LOCKS, useValue: locks }],
    });
    const first = TestBed.inject(BrowserSessionLockService);
    const secondStore = new SessionStore(); // duplicated tab: same handle, separate memory
    const secondInjector = Injector.create({
      providers: [BrowserSessionLockService, { provide: SessionStore, useValue: secondStore }],
      parent: TestBed.inject(Injector),
    });
    const second = secondInjector.get(BrowserSessionLockService);
    const response = new Subject<string>();
    const calls: string[] = [];
    const a = firstValueFrom(
      first.run(() => {
        calls.push('first');
        return response;
      }),
    );
    const b = firstValueFrom(
      second.run(() => {
        calls.push('second');
        return of('new-cookie');
      }),
    );
    await Promise.resolve();
    expect(calls).toEqual(['first']);
    expect(locks.names).toEqual(
      Array(2).fill(`orqelith.auth.cookie.${TestBed.inject(SessionStore).browserHandle}`),
    );
    response.next('rotated');
    response.complete();
    expect(await a).toBe('rotated');
    expect(await b).toBe('new-cookie');
    expect(calls).toEqual(['first', 'second']);
  });
  it('releases after rejection and does not block the next tab', async () => {
    TestBed.configureTestingModule({
      providers: [{ provide: BROWSER_SESSION_LOCKS, useValue: new TestLocks() }],
    });
    const lock = TestBed.inject(BrowserSessionLockService);
    const a = firstValueFrom(lock.run(() => throwError(() => new Error('401'))));
    const b = firstValueFrom(lock.run(() => of('next')));
    await expect(a).rejects.toThrow('401');
    expect(await b).toBe('next');
  });
  it('does not send a rotating request if browser coordination is unavailable', async () => {
    TestBed.configureTestingModule({
      providers: [{ provide: BROWSER_SESSION_LOCKS, useValue: null }],
    });
    let sent = false;
    const lock = TestBed.inject(BrowserSessionLockService);
    await expect(
      firstValueFrom(
        lock.run(() => {
          sent = true;
          return of('unsafe');
        }),
      ),
    ).rejects.toThrow('coordinación');
    expect(sent).toBe(false);
  });
  it('does not release a pending HTTP operation when the caller unsubscribes', async () => {
    TestBed.configureTestingModule({
      providers: [{ provide: BROWSER_SESSION_LOCKS, useValue: new TestLocks() }],
    });
    const lock = TestBed.inject(BrowserSessionLockService);
    const response = new Subject<string>();
    const subscription = lock.run(() => response).subscribe();
    await Promise.resolve();
    subscription.unsubscribe();
    let started = false;
    const next = firstValueFrom(
      lock.run(() => {
        started = true;
        return of('next');
      }),
    );
    await Promise.resolve();
    expect(started).toBe(false);
    response.next('done');
    response.complete();
    expect(await next).toBe('next');
  });
});
