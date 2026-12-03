import { createFieldIdPrefix } from '../../shared/ui/field-id';
import { memberRoleOptions } from './member-selection';
import { Roles } from '../../core/auth/roles';
import { ChangeDetectionStrategy, Component, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import {
  ManagedMember,
  OPERATOR_PERMISSIONS,
} from '../../core/api/organization-management.contracts';
import { OrganizationSelectComponent } from '../../shared/ui/organization-select.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { PermissionPickerComponent } from '../../shared/ui/permission-picker.component';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { IconComponent } from '../../shared/ui/icon.component';
import type { MemberMode, MemberDialogData, MemberDialogResult } from './member-operation-types';
export type {
  BatchMode,
  MemberMode,
  MemberDialogData,
  MemberDialogResult,
} from './member-operation-types';
export { memberKey, membershipsOf } from './member-selection';
import { memberKey, membershipsOf, memberRoleName } from './member-selection';
const titles: Record<MemberMode, string> = {
  assign: 'Asignar organización',
  disable: 'Desactivar membresías',
  enable: 'Reactivar membresías',
  accountDisable: 'Desactivar cuentas',
  accountEnable: 'Reactivar cuentas',
  manage: 'Administrar organizaciones',
  edit: 'Editar acceso empresarial',
};
const descriptions: Record<MemberMode, string> = {
  assign:
    'Selecciona una membresía de origen por usuario y una empresa de destino. Se copian el rol y los permisos de origen.',
  disable:
    'Se suspende únicamente el acceso de las membresías elegidas. Si no quedan accesos activos, la cuenta queda suspendida.',
  enable: 'Restablece los accesos elegidos. Los bloqueos manuales de cuenta se conservan.',
  accountDisable:
    'Se bloquea la cuenta completa y se revocan sus sesiones. No se eliminan las membresías.',
  accountEnable:
    'Se habilita la cuenta; el acceso requiere una membresía y una organización activas.',
  manage: 'Consulta los accesos de esta cuenta y administra cada organización por separado.',
  edit: 'Modifica el rol y los permisos de esta membresía. No cambia los accesos de otras organizaciones.',
};
@Component({
  selector: 'app-member-operation-dialog',
  standalone: true,
  imports: [
    FormsModule,
    MatDialogModule,
    MatButtonModule,
    OrganizationSelectComponent,
    CatalogSelectComponent,
    PermissionPickerComponent,
    StatusPillComponent,
    IconComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<h2 mat-dialog-title><app-icon [name]="data.review?'alert':danger()?'pause':'users'"/> {{data.review?'Conflicto de operación':title}}</h2><mat-dialog-content><p>{{description}}</p>
@if(data.initial?.kind==='batch'){<p role="status">Selección revisada. Los registros que ya tienen el estado solicitado no se enviarán nuevamente. Confirma explícitamente los cambios pendientes.</p>}
@if(data.review){<p role="alert" class="form-error">{{data.conflictDetail}} El borrador se conserva para revisarlo. Cierra este formulario y vuelve a abrir la operación desde el listado actualizado.</p>}
@if(data.mode==='edit'){
 <p><strong>{{first.nombreCompleto}}</strong> · {{first.organizacion}}</p><label [attr.for]="roleInputId">Rol<app-catalog-select [inputId]="roleInputId" label="Rol" [options]="roles" [value]="role()" (valueChange)="changeRole($event)"/></label>
 @if(role()===roleIds.operator){<app-permission-picker [value]="permissions()" (valueChange)="permissions.set($event)"/>}@else if(role()===roleIds.consultation){<p>Solo lectura de cobros y pagos en la organización seleccionada.</p>}
 <label class="check"><input type="checkbox" [ngModel]="active()" (ngModelChange)="active.set($event)"> Membresía activa</label>
}@else if(data.mode==='manage'){
 <p><strong>{{first.nombreCompleto}}</strong> · {{data.rows.length}} cuenta</p><div class="member-list">@for(m of membershipsOf(first);track key(m)){<section class="member-item"><div><strong>{{m.organizacion}}</strong><small>{{roleName(m.rol)}}</small><app-status-pill [active]="m.activa&&m.organizacionActiva!==false"/>@if(m.organizacionActiva===false){<small>Organización inactiva</small>}</div><div class="member-actions"><button mat-stroked-button [disabled]="m.organizacionActiva===false" (click)="open('edit',m)">Editar acceso</button><button mat-stroked-button [disabled]="m.organizacionActiva===false" [class.danger-link]="m.activa" (click)="open(m.activa?'disable':'enable',m)">{{m.activa?'Desactivar':'Reactivar'}}</button></div></section>}</div>
}@else{
 <div class="counts summary-counts"><div><small>{{accountMode()?'Cuentas':'Usuarios'}} seleccionados</small><strong>{{data.rows.length}}</strong></div><div><small>{{accountMode()?'Cuentas':'Membresías'}} por procesar</small><strong>{{chosen().length}}</strong></div>@if(data.mode!=='assign'){<div><small>Ya en el estado solicitado</small><strong>{{omitted()}}</strong></div>}</div>
 @if(data.mode==='assign'){<app-organization-select label="Empresa de destino" [value]="target()" (valueChange)="target.set($event)"/>}
 <div class="member-list">@for(row of data.rows;track row.usuarioId){<section class="member-item"><div><strong>{{row.nombreCompleto}}</strong><small>{{row.email}}</small></div>@if(accountMode()){<small>{{accountEligible(row)?'Se procesará':'Sin cambios: ya está en el estado solicitado'}}</small>}@else{<div class="choices">@for(m of membershipsOf(row);track key(m)){<label><input [type]="data.mode==='assign'?'radio':'checkbox'" [attr.name]="'source-'+row.usuarioId" [checked]="chosenKeySet().has(key(m))" [disabled]="!eligible(m)" (change)="toggle(m)"><span>{{m.organizacion}} · {{roleName(m.rol)}}<small>{{!eligible(m)?(!inRecoveryScope(m)?'Fuera de la selección revisada':sameMemberState(m)?'Sin cambios: ya está en el estado solicitado':'No disponible para esta acción'):m.activa?'Membresía activa':'Membresía inactiva'}}</small></span></label>}</div>}</section>}</div>
 @if(data.mode==='disable'&&completeMemberships()){<div class="counts"><div><small>Cuentas que perderían su último acceso</small><strong>{{withoutAccess()}}</strong></div><div><small>Cuentas que conservarían otro acceso</small><strong>{{withAccess()}}</strong></div></div><small>Estimación según el listado actual. El backend vuelve a comprobar el acceso al confirmar.</small>}
 @if(data.mode!=='assign'&&chosen().length===0&&omitted()>0){<p>No hay registros seleccionados que requieran este cambio de estado.</p>}
 @if(data.mode==='assign'&&duplicate()){<p class="form-error">Una cuenta seleccionada ya está asociada al destino. Administra su membresía existente.</p>}
 <label>Motivo de la operación *<textarea rows="3" maxlength="500" [ngModel]="reason()" (ngModelChange)="reason.set($event)" required></textarea></label><small>El backend verifica permisos, estados y registra la operación en auditoría. Si falla una validación, no se aplica el lote.</small>
 @if(chosen().length>100){<p class="form-error">Selecciona como máximo 100 registros por operación.</p>}
}</mat-dialog-content><mat-dialog-actions align="end"><button mat-stroked-button [mat-dialog-close]="null">{{data.review?'Cerrar y actualizar':data.mode==='manage'?'Cerrar':'Cancelar'}}</button>@if(data.mode!=='manage'&&!data.review){<button mat-flat-button [class.danger-confirm]="danger()" [disabled]="!valid()" (click)="confirm()">{{data.mode==='edit'?'Guardar':title+' ('+chosen().length+')'}}</button>}</mat-dialog-actions>`,
  styleUrls: ['../../shared/ui/management-form.css', './member-operation-dialog.component.css'],
})
export class MemberOperationDialogComponent {
  readonly roleInputId = createFieldIdPrefix('member-dialog-role');
  readonly data = inject<MemberDialogData>(MAT_DIALOG_DATA);
  private readonly dialog = inject(
    MatDialogRef<MemberOperationDialogComponent, MemberDialogResult | null>,
  );
  readonly roleIds = Roles;
  readonly first = this.data.rows[0];
  readonly title = titles[this.data.mode];
  readonly description = descriptions[this.data.mode];
  private readonly restored = this.data.review ?? this.data.initial;
  readonly role = signal(
    this.restored?.kind === 'edit' ? this.restored.change.rol : this.first.rol,
  );
  readonly active = signal(
    this.restored?.kind === 'edit' ? this.restored.change.activa : this.first.activa,
  );
  readonly permissions = signal(
    (this.restored?.kind === 'edit'
      ? [...(this.restored.change.permisos ?? [])]
      : this.first.permisos.split(',').filter(Boolean)
    ).filter((grant) => OPERATOR_PERMISSIONS.some((allowed) => allowed === grant)),
  );
  readonly roles = memberRoleOptions(this.data.global);
  readonly key = memberKey;
  readonly membershipsOf = membershipsOf;
  readonly target = signal(this.restored?.kind === 'batch' ? this.restored.target : '');
  readonly reason = signal(this.restored?.kind === 'batch' ? this.restored.reason : '');
  readonly danger = computed(() => ['disable', 'accountDisable'].includes(this.data.mode));
  readonly accountMode = computed(() =>
    ['accountDisable', 'accountEnable'].includes(this.data.mode),
  );
  private readonly recoveredKeys =
    this.data.initial?.kind === 'batch' ? new Set(this.data.initial.rows.map(memberKey)) : null;
  readonly chosenKeys = signal(
    this.restored?.kind === 'batch' ? this.restored.rows.map(memberKey) : [],
  );
  readonly chosenKeySet = computed(() => new Set(this.chosenKeys()));
  readonly chosen = computed(() =>
    this.accountMode()
      ? this.data.rows.filter((m) => this.inRecoveryScope(m) && this.accountEligible(m))
      : this.data.rows
          .flatMap(membershipsOf)
          .filter((m) => this.chosenKeySet().has(memberKey(m)) && this.eligible(m)),
  );
  readonly omitted = computed(() =>
    this.accountMode()
      ? this.data.rows.filter((m) => this.inRecoveryScope(m) && !this.accountEligible(m)).length
      : this.data.rows
          .flatMap(membershipsOf)
          .filter((m) => this.inRecoveryScope(m) && this.sameMemberState(m)).length,
  );
  readonly completeMemberships = computed(
    () => this.data.global && this.data.rows.every((r) => !!r.membresias?.length),
  );
  private readonly chosenUserIds = computed(() => new Set(this.chosen().map((m) => m.usuarioId)));
  private readonly chosenMemberKeys = computed(() => new Set(this.chosen().map(memberKey)));
  readonly affectedUsers = computed(() =>
    this.data.rows.filter((r) => r.usuarioActivo && this.chosenUserIds().has(r.usuarioId)),
  );
  readonly withoutAccess = computed(
    () =>
      this.affectedUsers().filter(
        (r) =>
          !membershipsOf(r).some(
            (m) =>
              m.activa &&
              m.organizacionActiva !== false &&
              !this.chosenMemberKeys().has(memberKey(m)),
          ),
      ).length,
  );
  readonly withAccess = computed(() => this.affectedUsers().length - this.withoutAccess());
  readonly duplicate = computed(
    () =>
      this.data.mode === 'assign' &&
      !!this.target() &&
      this.data.rows.some(
        (r) =>
          this.chosenUserIds().has(r.usuarioId) &&
          membershipsOf(r).some((x) => x.organizacionId === this.target()),
      ),
  );
  readonly roleName = memberRoleName;
  changeRole(role: string): void {
    if (this.role() !== role) {
      this.role.set(role);
      this.permissions.set([]);
    }
  }
  inRecoveryScope(m: ManagedMember): boolean {
    return this.recoveredKeys === null || this.recoveredKeys.has(memberKey(m));
  }
  eligible(m: ManagedMember): boolean {
    if (!this.inRecoveryScope(m)) return false;
    if (this.recoveredKeys && !m.membresiaVersion) return false;
    if (!this.data.global && m.rol !== Roles.operator) return false;
    if (m.organizacionActiva === false) return false;
    return this.data.mode === 'assign'
      ? m.activa && m.usuarioActivo
      : this.data.mode === 'disable'
        ? m.activa
        : this.data.mode === 'enable'
          ? !m.activa
          : true;
  }
  sameMemberState(m: ManagedMember): boolean {
    return (
      (this.data.global || m.rol === Roles.operator) &&
      m.organizacionActiva !== false &&
      ((this.data.mode === 'disable' && !m.activa) || (this.data.mode === 'enable' && m.activa))
    );
  }
  accountEligible(m: ManagedMember): boolean {
    if (!this.inRecoveryScope(m) || (this.recoveredKeys && !m.version)) return false;
    return this.data.mode === 'accountDisable'
      ? m.usuarioActivo || m.suspendidoPorOrganizacion === true
      : !m.usuarioActivo;
  }
  toggle(m: ManagedMember): void {
    if (!this.eligible(m)) return;
    const k = memberKey(m);
    this.chosenKeys.update((old) =>
      this.data.mode === 'assign'
        ? [...old.filter((x) => !x.endsWith(':' + m.usuarioId)), k]
        : old.includes(k)
          ? old.filter((x) => x !== k)
          : [...old, k],
    );
  }
  open(mode: 'edit' | 'disable' | 'enable', member: ManagedMember): void {
    this.dialog.close({ kind: 'open', mode, member });
  }
  valid(): boolean {
    if (this.data.review) return false;
    if (this.data.mode === 'edit') return this.roles.some((r) => r.value === this.role());
    return (
      !!this.reason().trim() &&
      this.chosen().length > 0 &&
      this.chosen().length <= 100 &&
      (this.data.mode !== 'assign' ||
        (!!this.target() && !this.duplicate() && this.chosen().length === this.data.rows.length))
    );
  }
  confirm(): void {
    if (!this.valid()) return;
    if (this.data.mode === 'edit') {
      this.dialog.close({
        kind: 'edit',
        member: this.first,
        change: {
          rol: this.role(),
          activa: this.active(),
          permisos: this.role() === Roles.operator ? this.permissions() : [],
        },
      });
    } else {
      this.dialog.close({
        kind: 'batch',
        rows: this.chosen(),
        target: this.target(),
        reason: this.reason().trim(),
        omitted: this.omitted(),
      });
    }
  }
}
