import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { environment } from '../../../environments/environment';
import { OrganizationManagementApi } from './organization-management.api';
import { ManagedMember } from './organization-management.contracts';
import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';

const member: ManagedMember = {
  usuarioId: 'user',
  organizacionId: 'org',
  organizacion: 'Empresa',
  nombreCompleto: 'Usuario',
  email: 'user@example.test',
  rol: 'Operador',
  permisos: 'clientes.read',
  activa: true,
  usuarioActivo: true,
  emailConfirmado: true,
  version: 'account-version',
  membresiaVersion: 'AAAAAAAAAAE=',
};
const base = `${environment.authApi}/api/usuarios/gestion`;

describe('Administrative concurrency contracts', () => {
  let api: OrganizationManagementApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(OrganizationManagementApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the selected membership version without changing the original snapshot', () => {
    const changes = { rol: 'Consulta', permisos: [], activa: true };
    api.editAccess(member, changes).subscribe();
    const request = http.expectOne(`${base}/org/user/membresia`);
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({
      cambios: { ...changes, membresiaVersion: member.membresiaVersion },
      rolAnterior: member.rol,
      permisosAnteriores: member.permisos,
      activaAnterior: member.activa,
    });
    expect(changes).not.toHaveProperty('membresiaVersion');
    expect(request.request.context.get(LOCAL_ERROR_PRESENTATION)).toBe(true);
    request.flush(null);
  });

  it('keeps the version of each selected membership in a batch', () => {
    const selection = [
      { organizacionId: 'org', usuarioId: 'user', membresiaVersion: 'AAAAAAAAAAE=' },
      { organizacionId: 'other', usuarioId: 'user', membresiaVersion: 'AAAAAAAAAAI=' },
    ];
    api.batch(selection, null, false, 'Prueba').subscribe();
    const request = http.expectOne(`${base}/membresias/lote`);
    expect(request.request.body.seleccion).toEqual(selection);
    expect(request.request.context.get(LOCAL_ERROR_PRESENTATION)).toBe(true);
    request.flush({ procesados: 2, omitidos: 0 });
  });

  it('sends account stamps independently of membership versions', () => {
    api.accountState([member, { ...member, organizacionId: 'other' }], false, 'Prueba').subscribe();
    const request = http.expectOne(`${base}/cuentas/estado`);
    expect(request.request.body).toEqual({
      usuarios: ['user'],
      versiones: { user: 'account-version' },
      activo: false,
      motivo: 'Prueba',
    });
    expect(request.request.context.get(LOCAL_ERROR_PRESENTATION)).toBe(true);
    request.flush({ procesados: 1, omitidos: 0 });
  });
});
