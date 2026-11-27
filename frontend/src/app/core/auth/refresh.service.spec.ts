import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { SessionStore } from './session.store';
import { RefreshService } from './refresh.service';
import { AuthTokens } from '../api/contracts';
import { BROWSER_SESSION_LOCKS, BrowserSessionLockService } from './browser-session-lock.service';
import { firstValueFrom } from 'rxjs';
import { TestLocks } from './browser-session-lock.testing';
import { AuthService } from './auth.service';
import { Injector } from '@angular/core';

const tokens: AuthTokens = {
  userId: 'u',
  email: 'test@example.test',
  accessToken: 'jwt',
  accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
  roles: ['Operador'],
  organizationId: 'org',
  contextId: 'context',
};

describe('RefreshService browser transport', () => {
  const navigateByUrl = vi.fn().mockResolvedValue(true);
  beforeEach(() => {
    sessionStorage.clear();
    navigateByUrl.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Router, useValue: { navigateByUrl } },
        { provide: BROWSER_SESSION_LOCKS, useValue: new TestLocks() },
      ],
    });
    TestBed.inject(SessionStore).set(tokens);
  });
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    sessionStorage.clear();
  });
  it('coalesces concurrent calls and sends only the cookie transport', async () => {
    const service = TestBed.inject(RefreshService);
    const first = firstValueFrom(service.renew());
    const second = firstValueFrom(service.renew());
    await Promise.resolve();
    const request = TestBed.inject(HttpTestingController).expectOne(
      `${environment.authApi}/api/auth/refresh`,
    );
    expect(request.request.body).toEqual({});
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.headers.get('X-Orqelith-Refresh-Attempt')).toMatch(/^[0-9a-f]{32}$/);
    expect(request.request.headers.get('X-Orqelith-Session')).toBe(
      TestBed.inject(SessionStore).browserHandle,
    );
    request.flush({ success: true, data: { ...tokens, accessToken: 'rotated' } });
    expect(await Promise.all([first, second])).toHaveLength(2);
    expect(TestBed.inject(SessionStore).accessToken).toBe('rotated');
    expect(sessionStorage.getItem('orqelith.session.v2')).not.toContain('rotated');
  });
  it('clears an expired session and returns to login', async () => {
    const result = firstValueFrom(TestBed.inject(RefreshService).renew()).catch(() => null);
    await Promise.resolve();
    TestBed.inject(HttpTestingController)
      .expectOne(`${environment.authApi}/api/auth/refresh`)
      .flush({}, { status: 401, statusText: 'Unauthorized' });
    await result;
    expect(TestBed.inject(SessionStore).loggedIn()).toBe(false);
    expect(navigateByUrl).toHaveBeenCalledWith('/auth/login');
  });
  it('rejects another company context instead of replaying operations with a different tenant', async () => {
    const result = firstValueFrom(TestBed.inject(RefreshService).renew()).catch(() => null);
    await Promise.resolve();
    TestBed.inject(HttpTestingController)
      .expectOne(`${environment.authApi}/api/auth/refresh`)
      .flush({
        success: true,
        data: { ...tokens, organizationId: 'other', contextId: 'other-context' },
      });
    expect(await result).toBeNull();
    expect(TestBed.inject(SessionStore).loggedIn()).toBe(false);
    expect(navigateByUrl).toHaveBeenCalledWith('/auth/login');
  });
  it('does not log out on transient server errors', async () => {
    const result = firstValueFrom(TestBed.inject(RefreshService).renew()).catch(() => null);
    await Promise.resolve();
    TestBed.inject(HttpTestingController)
      .expectOne(`${environment.authApi}/api/auth/refresh`)
      .flush({}, { status: 503, statusText: 'Unavailable' });
    await result;
    expect(TestBed.inject(SessionStore).loggedIn()).toBe(true);
    expect(navigateByUrl).not.toHaveBeenCalled();
  });
  it('reuses the same attempt after an interrupted delivery on restoration', async () => {
    const first = TestBed.inject(AuthService);
    const url = `${environment.authApi}/api/auth/refresh`;
    const http = TestBed.inject(HttpTestingController);
    const interrupted = firstValueFrom(first.refresh()).catch(() => null);
    await Promise.resolve();
    const original = http.expectOne(url);
    const nonce = original.request.headers.get('X-Orqelith-Refresh-Attempt');
    original.error(new ProgressEvent('error'));
    await interrupted;
    const secondStore = new SessionStore();
    const second = Injector.create({
      providers: [
        AuthService,
        BrowserSessionLockService,
        { provide: SessionStore, useValue: secondStore },
      ],
      parent: TestBed.inject(Injector),
    }).get(AuthService);
    const restored = firstValueFrom(second.restore());
    await vi.waitFor(() => {
      const requests = http.match(url);
      expect(requests).toHaveLength(1);
      expect(requests[0].request.headers.get('X-Orqelith-Refresh-Attempt')).toBe(nonce);
      requests[0].flush({ success: true, data: { ...tokens, accessToken: 'recovered' } });
    });
    expect(await restored).toBe(true);
    expect(secondStore.accessToken).toBe('recovered');
  });
  it('retries a transient restore error with the same attempt before clearing anything', async () => {
    const auth = TestBed.inject(AuthService);
    const restoredStore = new SessionStore();
    const restoredAuth = Injector.create({
      providers: [
        AuthService,
        BrowserSessionLockService,
        { provide: SessionStore, useValue: restoredStore },
      ],
      parent: TestBed.inject(Injector),
    }).get(AuthService);
    const url = `${environment.authApi}/api/auth/refresh`;
    const http = TestBed.inject(HttpTestingController);
    const restored = firstValueFrom(restoredAuth.restore());
    await Promise.resolve();
    const request = http.expectOne(url);
    const nonce = request.request.headers.get('X-Orqelith-Refresh-Attempt');
    request.flush({}, { status: 503, statusText: 'Unavailable' });
    expect(restoredStore.hasStoredSession).toBe(true);
    await vi.waitFor(() => {
      const requests = http.match(url);
      expect(requests).toHaveLength(1);
      expect(requests[0].request.headers.get('X-Orqelith-Refresh-Attempt')).toBe(nonce);
      requests[0].flush({ success: true, data: { ...tokens, accessToken: 'recovered' } });
    });
    expect(await restored).toBe(true);
    expect(restoredStore.accessToken).toBe('recovered');
    expect(auth.session.loggedIn()).toBe(true);
  });
  it('does not retry a definitive authorization failure during restore', async () => {
    const store = new SessionStore();
    const auth = Injector.create({
      providers: [
        AuthService,
        BrowserSessionLockService,
        { provide: SessionStore, useValue: store },
      ],
      parent: TestBed.inject(Injector),
    }).get(AuthService);
    const restored = firstValueFrom(auth.restore());
    await Promise.resolve();
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne(`${environment.authApi}/api/auth/refresh`)
      .flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(await restored).toBe(false);
    expect(store.hasStoredSession).toBe(false);
    http.expectNone(`${environment.authApi}/api/auth/refresh`);
  });
  it('does not retry rate limiting or erase the restore marker', async () => {
    const store = new SessionStore();
    const auth = Injector.create({
      providers: [
        AuthService,
        BrowserSessionLockService,
        { provide: SessionStore, useValue: store },
      ],
      parent: TestBed.inject(Injector),
    }).get(AuthService);
    const restored = firstValueFrom(auth.restore());
    await Promise.resolve();
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne(`${environment.authApi}/api/auth/refresh`)
      .flush({}, { status: 429, statusText: 'Too Many Requests' });
    expect(await restored).toBe(false);
    expect(store.hasStoredSession).toBe(true);
    http.expectNone(`${environment.authApi}/api/auth/refresh`);
  });
  it('waits for cookie rotation before sending a refresh from a duplicate tab', async () => {
    const first = TestBed.inject(AuthService);
    const secondStore = new SessionStore();
    const second = Injector.create({
      providers: [
        AuthService,
        BrowserSessionLockService,
        { provide: SessionStore, useValue: secondStore },
      ],
      parent: TestBed.inject(Injector),
    }).get(AuthService);
    const http = TestBed.inject(HttpTestingController);
    const url = `${environment.authApi}/api/auth/refresh`;
    const a = firstValueFrom(first.refresh());
    const b = firstValueFrom(second.restore());
    await Promise.resolve();
    const request = http.expectOne(url);
    http.expectNone(url);
    expect(secondStore.accessToken).toBeNull();
    request.flush({ success: true, data: { ...tokens, accessToken: 'first-rotation' } });
    await a;
    await vi.waitFor(() => {
      const pending = http.match(url);
      expect(pending).toHaveLength(1);
      expect(pending[0].request.headers.get('X-Orqelith-Session')).toBe(
        first.session.browserHandle,
      );
      pending[0].flush({ success: true, data: { ...tokens, accessToken: 'second-rotation' } });
    });
    expect(await b).toBe(true);
    expect(secondStore.accessToken).toBe('second-rotation');
  });
});
