import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import type { Paged } from '../../core/api/contracts';
import type { ManagedMember } from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { MemberListStore } from './member-list.store';

const page = (id: string): Paged<ManagedMember> => ({
  pagina: 1,
  tamanoPagina: 20,
  totalRegistros: 1,
  totalPaginas: 1,
  registros: [
    {
      usuarioId: id,
      organizacionId: 'org',
      organizacion: 'Empresa',
      nombreCompleto: id,
      email: `${id}@example.test`,
      rol: 'Operador',
      permisos: '',
      activa: true,
      usuarioActivo: true,
      emailConfirmado: true,
    },
  ],
});
function setup() {
  let key: string | null = 'first-context';
  const streams: Subject<Paged<ManagedMember>>[] = [];
  const managedMembers = vi.fn(() => {
    const stream = new Subject<Paged<ManagedMember>>();
    streams.push(stream);
    return stream.asObservable();
  });
  TestBed.configureTestingModule({
    providers: [
      MemberListStore,
      { provide: OrganizationManagementApi, useValue: { managedMembers } },
      {
        provide: WriteConflict,
        useValue: {
          contextKey: () => key,
          isCurrent: (owner: string | null) => owner !== null && owner === key,
        },
      },
    ],
  });
  return {
    store: TestBed.inject(MemberListStore),
    streams,
    managedMembers,
    changeContext: (value: string | null) => {
      key = value;
    },
  };
}
describe('Member list state and ownership', () => {
  it('cancels the old read as soon as the next search starts', () => {
    const { store, streams, managedMembers } = setup();
    store.search({ busqueda: 'first' });
    store.search({ busqueda: 'second' });
    expect(managedMembers).toHaveBeenCalledTimes(2);
    streams[0].next(page('old'));
    expect(store.data()).toBeNull();
    streams[1].next(page('new'));
    streams[1].complete();
    expect(store.data()?.registros[0].usuarioId).toBe('new');
    expect(store.loading()).toBe(false);
  });
  it('ignores a result for an obsolete company context and does not query without context', () => {
    const { store, streams, managedMembers, changeContext } = setup();
    store.search({});
    changeContext('other');
    streams[0].next(page('old'));
    streams[0].complete();
    expect(store.data()).toBeNull();
    changeContext(null);
    store.refresh();
    expect(managedMembers).toHaveBeenCalledTimes(1);
  });
});
