import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { AuthTokens, Paged } from '../../core/api/contracts';
import { PersonalAccount, PersonalAccountsApi } from '../../core/api/personal-accounts.api';
import { SessionStore } from '../../core/auth/session.store';
import { NotificationService } from '../../shared/ui/notification.service';
import { PersonalAccountsComponent } from './personal-accounts.component';

function create(total: number) {
  const token: AuthTokens = {
    userId: 'user',
    email: 'test@example.test',
    accessToken: 'test',
    accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
    roles: ['AdministradorGlobal'],
  };
  const page: Paged<PersonalAccount> = {
    pagina: 1,
    tamanoPagina: 20,
    totalRegistros: total,
    totalPaginas: Math.max(1, Math.ceil(total / 20)),
    registros: Array.from({ length: Math.min(total, 20) }, (_, i) => ({
      usuarioId: `test-${i}`,
      nombreCompleto: `Usuario ${i + 1}`,
      email: null,
      activo: true,
      cambioContrasenaPendiente: false,
      version: 'version',
    })),
  };
  const session = {
    tokens: signal(token),
    organizationId: signal(null),
    contextChanging: signal(false),
    passwordChangeRequired: signal(false),
    roles: signal(['AdministradorGlobal']),
    sessionId: 'session',
    contextId: signal('context'),
  };
  const list = vi.fn(() => of(page));
  const write = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: PersonalAccountsApi, useValue: { list, create: write, state: write } },
      { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
    ],
  });
  const fixture = TestBed.createComponent(PersonalAccountsComponent);
  fixture.detectChanges();
  fixture.detectChanges();
  return { fixture, write };
}

describe('Cuentas personales: presentación corporativa', () => {
  it.each([
    [0, '0 cuentas personales'],
    [1, '1 cuenta personal'],
    [25, '25 cuentas personales'],
  ] as const)('muestra el total %i fuera de la tabla sin duplicar encabezados', (total, label) => {
    const { fixture, write } = create(total);
    const host: HTMLElement = fixture.nativeElement;
    const count = host.querySelector('.accounts-toolbar .orq-record-count');
    const table = host.querySelector('table.orq-data-table');
    expect(count?.textContent?.trim()).toBe(label);
    expect(table?.getAttribute('aria-label')).toBe('Cuentas personales');
    expect(table?.querySelector('caption')).toBeNull();
    expect(table?.querySelectorAll('thead').length).toBe(1);
    expect(table?.querySelectorAll('thead th').length).toBe(5);
    expect(write).not.toHaveBeenCalled();
  });
});
