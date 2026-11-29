import { ChangeDetectionStrategy, Component, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { ManagedMember, MemberChange } from '../../core/api/organization-management.contracts';
import { OrganizationSelectComponent } from '../../shared/ui/organization-select.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { PermissionPickerComponent } from '../../shared/ui/permission-picker.component';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { IconComponent } from '../../shared/ui/icon.component';
export type BatchMode = 'assign' | 'disable' | 'enable' | 'accountDisable' | 'accountEnable';
export type MemberMode = BatchMode | 'manage' | 'edit';
export interface MemberDialogData {
  mode: MemberMode;
  rows: ManagedMember[];
  global: boolean;
  review?: Exclude<MemberDialogResult, { kind: 'open' }>;
  initial?: Exclude<MemberDialogResult, { kind: 'open' }>;
  conflictDetail?: string;
}
export type MemberDialogResult =
  | { kind: 'batch'; rows: ManagedMember[]; target: string; reason: string; omitted: number }
  | { kind: 'edit'; member: ManagedMember; change: MemberChange }
  | { kind: 'open'; mode: 'edit' | 'disable' | 'enable'; member: ManagedMember };
export const memberKey = (m: ManagedMember) => `${m.organizacionId}:${m.usuarioId}`;
export const membershipsOf = (m: ManagedMember): ManagedMember[] =>
  m.membresias?.length ? m.membresias : [m];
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
 <p><strong>{{first.nombreCompleto}}</strong> · {{first.organizacion}}</p><label>Rol<app-catalog-select label="Rol" [options]="roles" [value]="role()" (valueChange)="changeRole($event)"/></label>
 @if(role()==='Operador'){<app-permission-picker [value]="permissions()" (valueChange)="permissions.set($event)"/>}@else if(role()==='Consulta'){<p>Solo lectura de clientes, cobros y pagos en la organización seleccionada.</p>}
 <label class="check"><input type="checkbox" [ngModel]="active()" (ngModelChange)="active.set($event)"> Membresía activa</label>
}@else if(data.mode==='manage'){
 <p><strong>{{first.nombreCompleto}}</strong> · {{data.rows.length}} cuenta</p><div class="member-list">@for(m of membershipsOf(first);track key(m)){<section class="member-item"><div><strong>{{m.organizacion}}</strong><small>{{roleName(m.rol)}}</small><app-status-pill [active]="m.activa&&m.organizacionActiva!==false"/>@if(m.organizacionActiva===false){<small>Organización inactiva</small>}</div><div class="member-actions"><button mat-stroked-button [disabled]="m.organizacionActiva===false" (click)="open('edit',m)">Editar acceso</button><button mat-stroked-button [disabled]="m.organizacionActiva===false" [class.danger-link]="m.activa" (click)="open(m.activa?'disable':'enable',m)">{{m.activa?'Desactivar':'Reactivar'}}</button></div></section>}</div>
}@else{
 <div class="counts summary-counts"><div><small>{{accountMode()?'Cuentas':'Usuarios'}} seleccionados</small><strong>{{data.rows.length}}</strong></div><div><small>{{accountMode()?'Cuentas':'Membresías'}} por procesar</small><strong>{{chosen().length}}</strong></div>@if(data.mode!=='assign'){<div><small>Ya en el estado solicitado</small><strong>{{omitted()}}</strong></div>}</div>
 @if(data.mode==='assign'){<app-organization-select label="Empresa de destino" [value]="target()" (valueChange)="target.set($event)"/>}
 <div class="member-list">@for(row of data.rows;track row.usuarioId){<section class="member-item"><div><strong>{{row.nombreCompleto}}</strong><small>{{row.email}}</small></div>@if(accountMode()){<small>{{accountEligible(row)?'Se procesará':'Sin cambios: ya está en el estado solicitado'}}</small>}@else{<div class="choices">@for(m of membershipsOf(row);track key(m)){<label><input [type]="data.mode==='assign'?'radio':'checkbox'" [attr.name]="'source-'+row.usuarioId" [checked]="chosenKeys().includes(key(m))" [disabled]="!eligible(m)" (change)="toggle(m)"><span>{{m.organizacion}} · {{roleName(m.rol)}}<small>{{!eligible(m)?(!inRecoveryScope(m)?'Fuera de la selección revisada':sameMemberState(m)?'Sin cambios: ya está en el estado solicitado':'No disponible para esta acción'):m.activa?'Membresía activa':'Membresía inactiva'}}</small></span></label>}</div>}</section>}</div>
 @if(data.mode==='disable'&&completeMemberships()){<div class="counts"><div><small>Cuentas que perderían su último acceso</small><strong>{{withoutAccess()}}</strong></div><div><small>Cuentas que conservarían otro acceso</small><strong>{{withAccess()}}</strong></div></div><small>Estimación según el listado actual. El backend vuelve a comprobar el acceso al confirmar.</small>}
 @if(data.mode!=='assign'&&chosen().length===0&&omitted()>0){<p>No hay registros seleccionados que requieran este cambio de estado.</p>}
 @if(data.mode==='assign'&&duplicate()){<p class="form-error">Una cuenta seleccionada ya está asociada al destino. Administra su membresía existente.</p>}
 <label>Motivo de la operación *<textarea rows="3" maxlength="500" [ngModel]="reason()" (ngModelChange)="reason.set($event)" required></textarea></label><small>El backend verifica permisos, estados y registra la operación en auditoría. Si falla una validación, no se aplica el lote.</small>
 @if(chosen().length>100){<p class="form-error">Selecciona como máximo 100 registros por operación.</p>}
}</mat-dialog-content><mat-dialog-actions align="end"><button mat-stroked-button [mat-dialog-close]="null">{{data.review?'Cerrar y actualizar':data.mode==='manage'?'Cerrar':'Cancelar'}}</button>@if(data.mode!=='manage'&&!data.review){<button mat-flat-button [class.danger-confirm]="danger()" [disabled]="!valid()" (click)="confirm()">{{data.mode==='edit'?'Guardar':title+' ('+chosen().length+')'}}</button>}</mat-dialog-actions>`,
  styles: [
    `:host{display:block}mat-dialog-content{display:grid;gap:14px}h2 app-icon{color:var(--brand-hover);vertical-align:middle}p{margin:0}small{display:block;color:var(--muted);font-size:12px}.counts{display:grid;grid-template-columns:1fr 1fr;gap:10px}.summary-counts{grid-template-columns:repeat(auto-fit,minmax(130px,1fr))}.counts>div{background:var(--background);border-radius:8px;padding:12px}.counts strong{font-size:24px}.member-list{max-height:280px;overflow:auto;border:1px solid var(--border);border-radius:10px}.member-item{padding:12px;display:grid;gap:8px;border-bottom:1px solid var(--border)}.member-item:last-child{border-bottom:0}.member-actions{display:flex;gap:8px;flex-wrap:wrap}.choices{display:grid;gap:8px}.choices label,.check{display:flex;align-items:center;gap:8px}label{display:grid;gap:6px;font-size:13px;color:var(--muted)}textarea{width:100%;border:1px solid var(--border);background:var(--surface);color:var(--text);border-radius:8px;padding:10px;font:inherit;resize:vertical}.danger-confirm:not(:disabled){background:#b91c1c;color:white}.danger-link{color:var(--danger)!important}`,
  ],
})
export class MemberOperationDialogComponent {
  readonly data = inject<MemberDialogData>(MAT_DIALOG_DATA);
  private readonly dialog = inject(
    MatDialogRef<MemberOperationDialogComponent, MemberDialogResult | null>,
  );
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
    this.restored?.kind === 'edit'
      ? [...(this.restored.change.permisos ?? [])]
      : this.first.permisos.split(',').filter(Boolean),
  );
  readonly roles = [
    { value: 'Operador', label: 'Operador' },
    ...(this.data.global
      ? [
          { value: 'Consulta', label: 'Consulta' },
          { value: 'AdministradorEmpresa', label: 'Administrador Empresa' },
        ]
      : []),
  ];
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
  readonly chosen = computed(() =>
    this.accountMode()
      ? this.data.rows.filter((m) => this.inRecoveryScope(m) && this.accountEligible(m))
      : this.data.rows
          .flatMap(membershipsOf)
          .filter((m) => this.chosenKeys().includes(memberKey(m)) && this.eligible(m)),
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
  readonly affectedUsers = computed(() =>
    this.data.rows.filter(
      (r) => r.usuarioActivo && this.chosen().some((m) => m.usuarioId === r.usuarioId),
    ),
  );
  readonly withoutAccess = computed(
    () =>
      this.affectedUsers().filter(
        (r) =>
          !membershipsOf(r).some(
            (m) =>
              m.activa &&
              m.organizacionActiva !== false &&
              !this.chosen().some((c) => memberKey(c) === memberKey(m)),
          ),
      ).length,
  );
  readonly withAccess = computed(() => this.affectedUsers().length - this.withoutAccess());
  readonly duplicate = computed(
    () =>
      this.data.mode === 'assign' &&
      !!this.target() &&
      this.chosen().some((m) =>
        this.data.rows.some(
          (r) =>
            r.usuarioId === m.usuarioId &&
            membershipsOf(r).some((x) => x.organizacionId === this.target()),
        ),
      ),
  );
  roleName(role: string): string {
    return role === 'AdministradorEmpresa' ? 'Administrador Empresa' : role;
  }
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
    if (!this.data.global && m.rol !== 'Operador') return false;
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
      (this.data.global || m.rol === 'Operador') &&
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
          permisos: this.role() === 'Operador' ? this.permissions() : [],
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
