import {
  HttpClient,
  HttpContext,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthTokens } from '../api/contracts';
import { ErrorStore } from '../auth/error.store';
import { LoadingStore } from '../auth/loading.store';
import { RefreshService } from '../auth/refresh.service';
import { SessionStore } from '../auth/session.store';
import { authInterceptor } from './auth.interceptor';
import { errorInterceptor, LOCAL_ERROR_PRESENTATION } from './error.interceptor';
import { loadingInterceptor } from './loading.interceptor';
import { refreshInterceptor } from './refresh.interceptor';

const url = '/clientes/api/personas';
const tokens: AuthTokens = {
  userId: 'user-a',
  email: 'test@example.test',
  accessToken: 'test-token-a',
  accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
  roles: ['Operador'],
  organizationId: 'org-a',
  contextId: 'context-a',
};
const otherContext: AuthTokens = {
  ...tokens,
  organizationId: 'org-b',
  contextId: 'context-b',
  accessToken: 'test-token-b',
};

function observer() {
  return { next: vi.fn(), error: vi.fn(), complete: vi.fn() };
}

describe('Refresh interceptor context isolation', () => {
  let http: HttpClient;
  let requests: HttpTestingController;
  let session: SessionStore;
  let errors: ErrorStore;
  let loading: LoadingStore;
  const renew = vi.fn();
  let requestsReady = false;

  beforeEach(() => {
    requestsReady = false;
    sessionStorage.clear();
    const storage = new Map<string, string>();
    vi.stubGlobal('localStorage', {
      getItem: (key: string) => storage.get(key) ?? null,
      setItem: (key: string, value: string) => {
        storage.set(key, value);
      },
      removeItem: (key: string) => {
        storage.delete(key);
      },
    });
    renew.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(
          withInterceptors([
            loadingInterceptor,
            errorInterceptor,
            refreshInterceptor,
            authInterceptor,
          ]),
        ),
        provideHttpClientTesting(),
        { provide: RefreshService, useValue: { renew } },
      ],
    });
    http = TestBed.inject(HttpClient);
    requests = TestBed.inject(HttpTestingController);
    requestsReady = true;
    session = TestBed.inject(SessionStore);
    errors = TestBed.inject(ErrorStore);
    loading = TestBed.inject(LoadingStore);
    session.set(tokens);
  });

  afterEach(() => {
    try {
      if (requestsReady) requests.verify();
    } finally {
      vi.unstubAllGlobals();
      sessionStorage.clear();
    }
  });

  it.each([
    '//external.test/api',
    '/\\external.test/api',
    '/\t/external.test/api',
    'https://external.test/api',
  ])('never attaches or renews a token for %s', (externalUrl) => {
    const result = observer();
    http.get(externalUrl).subscribe(result);
    const request = requests.expectOne(externalUrl);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(renew).not.toHaveBeenCalled();
    requests.expectNone(externalUrl);
    expect(result.error).toHaveBeenCalledWith(expect.any(HttpErrorResponse));
  });

  it.each([401, 403, 500])('discards a stale HTTP %i without renewing or notifying', (status) => {
    const result = observer();
    http.get(url).subscribe(result);
    const request = requests.expectOne(url);
    session.set(otherContext);
    errors.show('Current organization message');
    request.flush({ detail: 'Previous organization' }, { status, statusText: 'Failure' });

    expect(result.next).not.toHaveBeenCalled();
    expect(result.error).not.toHaveBeenCalled();
    expect(result.complete).toHaveBeenCalledTimes(1);
    expect(renew).not.toHaveBeenCalled();
    requests.expectNone(url);
    expect(errors.message()).toBe('Current organization message');
    expect(loading.loading()).toBe(false);
  });

  it('still discards a successful response from the previous organization', () => {
    const result = observer();
    http.get(url).subscribe(result);
    const request = requests.expectOne(url);
    session.set(otherContext);
    request.flush({ data: 'Previous organization' });

    expect(result.next).not.toHaveBeenCalled();
    expect(result.error).not.toHaveBeenCalled();
    expect(result.complete).toHaveBeenCalledTimes(1);
    expect(loading.loading()).toBe(false);
  });

  it.each([403, 500])('preserves current-context HTTP %i and global presentation', (status) => {
    const result = observer();
    http.get(url).subscribe(result);
    requests.expectOne(url).flush({}, { status, statusText: 'Failure' });

    expect(result.error).toHaveBeenCalledWith(expect.any(HttpErrorResponse));
    expect(result.error.mock.calls[0][0].status).toBe(status);
    expect(errors.message()).not.toBeNull();
    expect(loading.loading()).toBe(false);
  });

  it('preserves local error presentation in the current context', () => {
    const result = observer();
    const context = new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
    http.get(url, { context }).subscribe(result);
    requests.expectOne(url).flush({}, { status: 403, statusText: 'Forbidden' });

    expect(result.error).toHaveBeenCalledWith(expect.any(HttpErrorResponse));
    expect(errors.message()).toBeNull();
  });

  it('discards an error after logout without notifying or renewing', () => {
    const result = observer();
    http.get(url).subscribe(result);
    const request = requests.expectOne(url);
    session.clear();
    request.flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(result.error).not.toHaveBeenCalled();
    expect(result.complete).toHaveBeenCalledTimes(1);
    expect(renew).not.toHaveBeenCalled();
    expect(errors.message()).toBeNull();
  });

  it('preserves error delivery for exempt authentication endpoints', () => {
    const result = observer();
    const authUrl = '/auth/api/auth/contexto/empresa';
    http.post(authUrl, {}).subscribe(result);
    const request = requests.expectOne(authUrl);
    session.set(otherContext);
    request.flush({}, { status: 403, statusText: 'Forbidden' });

    expect(result.error).toHaveBeenCalledWith(expect.any(HttpErrorResponse));
    expect(renew).not.toHaveBeenCalled();
    expect(errors.message()).not.toBeNull();
  });

  it('retries a current-context 401 after a token renewal', () => {
    const pending = new Subject<AuthTokens>();
    renew.mockReturnValue(pending);
    const result = observer();
    http.get(url).subscribe(result);
    requests.expectOne(url).flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(renew).toHaveBeenCalledTimes(1);

    const rotated = { ...tokens, accessToken: 'test-token-renewed' };
    session.set(rotated);
    pending.next(rotated);
    pending.complete();
    const retry = requests.expectOne(url);
    expect(retry.request.headers.get('Authorization')).toBe('Bearer test-token-renewed');
    retry.flush({ data: 'Current organization' });

    expect(result.next).toHaveBeenCalledWith({ data: 'Current organization' });
    expect(result.error).not.toHaveBeenCalled();
    expect(result.complete).toHaveBeenCalledTimes(1);
    expect(errors.message()).toBeNull();
  });

  it('does not replay if the organization changes while renewal is pending', () => {
    const pending = new Subject<AuthTokens>();
    renew.mockReturnValue(pending);
    const result = observer();
    http.get(url).subscribe(result);
    requests.expectOne(url).flush({}, { status: 401, statusText: 'Unauthorized' });
    session.set(otherContext);
    pending.next(otherContext);
    pending.complete();

    requests.expectNone(url);
    expect(result.error).not.toHaveBeenCalled();
    expect(result.complete).toHaveBeenCalledTimes(1);
    expect(errors.message()).toBeNull();
    expect(loading.loading()).toBe(false);
  });

  it('discards an error from a retry that becomes stale', () => {
    const pending = new Subject<AuthTokens>();
    renew.mockReturnValue(pending);
    const result = observer();
    http.get(url).subscribe(result);
    requests.expectOne(url).flush({}, { status: 401, statusText: 'Unauthorized' });
    const rotated = { ...tokens, accessToken: 'test-token-renewed' };
    session.set(rotated);
    pending.next(rotated);
    pending.complete();
    const retry = requests.expectOne(url);
    session.set(otherContext);
    retry.flush({}, { status: 500, statusText: 'Failure' });

    expect(result.error).not.toHaveBeenCalled();
    expect(result.complete).toHaveBeenCalledTimes(1);
    expect(errors.message()).toBeNull();
    expect(loading.loading()).toBe(false);
  });
});
