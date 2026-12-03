import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { environment } from '../../../environments/environment';
import { PersonalAccountsApi } from './personal-accounts.api';

const base = `${environment.authApi}/api/personal/cuentas`;

describe('Personal account transport', () => {
  let api: PersonalAccountsApi;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(PersonalAccountsApi);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('keeps sensitive search terms in a POST body', () => {
    api.list(2, 'demo@example.test', 20).subscribe();
    const req = http.expectOne(`${base}/listar`);
    expect(req.request.method).toBe('POST');
    expect(req.request.params.keys()).toEqual([]);
    expect(req.request.body).toEqual({
      pagina: 2,
      busqueda: 'demo@example.test',
      tamanoPagina: 20,
    });
    req.flush({ registros: [], totalRegistros: 0, pagina: 2, tamanoPagina: 20 });
  });
  it('uses PATCH with the account version for state changes', () => {
    api.state('account', false, 'version', 'QA').subscribe();
    const req = http.expectOne(`${base}/account/estado`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({ activo: false, version: 'version', motivo: 'QA' });
    req.flush({ usuarioId: 'account', activo: false });
  });
});
