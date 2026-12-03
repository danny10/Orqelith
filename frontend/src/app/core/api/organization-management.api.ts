import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { localErrorContext } from '../interceptors/local-error-context';
import { environment } from '../../../environments/environment';
import { Paged } from './contracts';
import { accountStateSelection } from './account-state-selection';
import { PersonalData, normalizePersonal, fullName } from './personal-data';
import {
  UserBatchResult,
  OrganizationSelection,
  OrganizationImpact,
  OrganizationBatchResult,
  Destination,
  ManagedMember,
  ManagedFilter,
  MemberSelection,
  AuditEntry,
  AuditFilter,
  DetailResponse,
  Member,
  MemberChange,
  MemberFilter,
  OrganizationData,
  OrganizationFilter,
  OrganizationPage,
  ProvisionResult,
  ProvisionUser,
  normalizeProvision,
} from './organization-management.contracts';
@Injectable({ providedIn: 'root' })
export class OrganizationManagementApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.authApi}/api/organizaciones`;
  private url(id: string): string {
    return `${this.base}/${encodeURIComponent(id)}`;
  }
  list(pagina: number, filter: OrganizationFilter, tamanoPagina = 20) {
    return this.http.post<OrganizationPage>(`${this.base}/listar`, {
      pagina,
      tamanoPagina,
      ordenCampo: 'nombre',
      ordenDireccion: 'asc',
      ...filter,
    });
  }
  stateSelection(ids: string[]) {
    return this.http.post<OrganizationPage>(
      `${this.base}/listar`,
      { ids, pagina: 1, tamanoPagina: 100, ordenCampo: 'nombre', ordenDireccion: 'asc' },
      { context: localErrorContext() },
    );
  }
  detail(id: string | null) {
    return this.http.get<DetailResponse>(id ? this.url(id) : `${this.base}/actual`);
  }
  create(datos: OrganizationData, administradores: ProvisionUser[], activa: boolean) {
    return this.http.post<ProvisionResult>(this.base, {
      datos,
      administradores: administradores.map(normalizeProvision),
      activa,
    });
  }
  update(id: string, datos: OrganizationData, rowVersion: string) {
    return this.http.patch<DetailResponse>(
      this.url(id),
      { datos, rowVersion },
      { context: localErrorContext() },
    );
  }
  state(id: string, activa: boolean, motivo: string, rowVersion: string) {
    return this.http.patch<DetailResponse & { sesionesRevocadas: number }>(
      `${this.url(id)}/estado`,
      { activa, motivo, rowVersion },
    );
  }
  stateImpact(seleccion: OrganizationSelection[], activa: boolean) {
    return this.http.post<OrganizationImpact>(
      `${this.base}/estado/impacto`,
      { seleccion, activa },
      { context: localErrorContext() },
    );
  }
  batchState(seleccion: OrganizationSelection[], activa: boolean, motivo: string) {
    return this.http.post<OrganizationBatchResult>(
      `${this.base}/estado/lote`,
      {
        seleccion,
        activa,
        motivo,
      },
      { context: localErrorContext() },
    );
  }
  members(id: string, pagina: number, filter: MemberFilter, tamanoPagina = 20) {
    return this.http.post<Paged<Member>>(`${this.url(id)}/usuarios/listar`, {
      pagina,
      tamanoPagina,
      ordenCampo: 'nombre',
      ordenDireccion: 'asc',
      ...filter,
    });
  }
  addMember(id: string, usuario: ProvisionUser, rol: string, permisos: string[]) {
    return this.http.post<ProvisionResult>(`${this.url(id)}/usuarios`, {
      usuario: normalizeProvision(usuario),
      rol,
      permisos,
    });
  }
  changeMember(id: string, userId: string, body: MemberChange) {
    return this.http.patch<void>(`${this.url(id)}/usuarios/${encodeURIComponent(userId)}`, body);
  }
  resendInvite(id: string, userId: string) {
    return this.http.post<ProvisionResult>(
      `${this.url(id)}/usuarios/${encodeURIComponent(userId)}/invitacion`,
      {},
    );
  }
  private readonly management = `${environment.authApi}/api/usuarios/gestion`;
  managedMembers(pagina: number, filter: ManagedFilter, tamanoPagina: number) {
    return this.http.post<Paged<ManagedMember>>(`${this.management}/listar`, {
      pagina,
      tamanoPagina,
      ordenCampo: 'nombre',
      ordenDireccion: 'asc',
      ...filter,
    });
  }
  destinations(nombre: string, pagina = 1, tamanoPagina = 20, soloActivas = true) {
    return this.http.post<Paged<Destination>>(`${this.management}/destinos`, {
      nombre,
      pagina,
      tamanoPagina,
      soloActivas,
      ordenCampo: 'nombre',
      ordenDireccion: 'asc',
    });
  }
  batch(
    seleccion: MemberSelection[],
    destinoId: string | null,
    activa: boolean | null,
    motivo: string,
  ) {
    return this.http.post<UserBatchResult>(
      `${this.management}/membresias/lote`,
      {
        seleccion,
        destinoId,
        activa,
        motivo,
      },
      { context: localErrorContext() },
    );
  }
  editAccess(m: ManagedMember, cambios: MemberChange) {
    return this.http.patch<void>(
      `${this.management}/${encodeURIComponent(m.organizacionId)}/${encodeURIComponent(m.usuarioId)}/membresia`,
      {
        cambios: { ...cambios, membresiaVersion: m.membresiaVersion ?? null },
        rolAnterior: m.rol,
        permisosAnteriores: m.permisos,
        activaAnterior: m.activa,
      },
      { context: localErrorContext() },
    );
  }
  editAccount(m: ManagedMember, personal: PersonalData) {
    return this.http.patch<void>(
      `${this.management}/${encodeURIComponent(m.organizacionId)}/${encodeURIComponent(m.usuarioId)}`,
      {
        nombreCompleto: fullName(personal),
        telefono: personal.telefono || null,
        datosPersonales: normalizePersonal(personal),
        version: m.version,
      },
      { context: localErrorContext() },
    );
  }
  accountState(rows: ManagedMember[], activo: boolean, motivo: string) {
    const { usuarios, versiones } = accountStateSelection(rows);
    return this.http.post<UserBatchResult>(
      `${this.management}/cuentas/estado`,
      {
        usuarios,
        versiones,
        activo,
        motivo,
      },
      { context: localErrorContext() },
    );
  }
  audit(id: string, pagina: number, filter: AuditFilter, tamanoPagina = 20) {
    return this.http.post<Paged<AuditEntry>>(`${this.base}/auditoria/listar`, {
      pagina,
      tamanoPagina,
      ordenCampo: 'creadaUtc',
      ordenDireccion: 'desc',
      ...filter,
      organizacionId: id || null,
    });
  }
}
