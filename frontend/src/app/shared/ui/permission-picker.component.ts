import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { OPERATOR_PERMISSIONS } from '../../core/api/organization-management.contracts';
import { IconComponent } from './icon.component';
export const PERMISSION_GROUPS = [
  {
    name: 'Clientes',
    icon: 'users' as const,
    items: [{ key: 'clientes.read', label: 'Consultar clientes' }],
  },
  {
    name: 'Cobros',
    icon: 'info' as const,
    items: [
      { key: 'cobros.read', label: 'Consultar cobros' },
      { key: 'cobros.write', label: 'Todos los permisos de escritura' },
      { key: 'cobros.create', label: 'Crear cobros' },
      { key: 'cobros.update', label: 'Modificar cobros' },
    ],
  },
  {
    name: 'Pagos',
    icon: 'key' as const,
    items: [
      { key: 'pagos.read', label: 'Consultar pagos' },
      { key: 'pagos.write', label: 'Todos los permisos de escritura' },
      { key: 'pagos.total', label: 'Registrar pago total' },
      { key: 'pagos.abono', label: 'Registrar abonos' },
    ],
  },
  {
    name: 'Aprobaciones',
    icon: 'key' as const,
    items: [
      { key: 'flujos.solicitar', label: 'Crear solicitudes' },
      { key: 'flujos.resolver', label: 'Resolver solicitudes asignadas' },
    ],
  },
] as const;
export function togglePermissions(
  current: readonly string[],
  keys: readonly string[],
  allowed: readonly string[] = OPERATOR_PERMISSIONS,
): string[] {
  const valid = keys.filter((k) => allowed.includes(k));
  const remove = valid.every((k) => current.includes(k));
  return allowed.filter((k) => (valid.includes(k) ? !remove : current.includes(k)));
}
@Component({
  selector: 'app-permission-picker',
  standalone: true,
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<fieldset class="permission-picker"><legend>Permisos autorizados</legend><p>Selecciona los accesos que podrá utilizar el operador. El permiso de todos los accesos de escritura incluye las acciones específicas de ese módulo. Para limitar una acción, desmarca primero el permiso general.</p>
<label class="perm-all"><input type="checkbox" [checked]="allChecked()" [indeterminate]="count()>0&&!allChecked()" [disabled]="!allowed().length||disabled()" (change)="toggle(allowed())"> Seleccionar todos <small>{{count()}} de {{allowed().length}}</small></label>
<div class="permission-grid">@for(group of groups;track group.name){@if(keys(group).length){<section><label class="perm-group"><input type="checkbox" [checked]="isChecked(keys(group))" [indeterminate]="some(keys(group))&&!isChecked(keys(group))" [disabled]="disabled()" (change)="toggle(keys(group))"><app-icon [name]="group.icon"/>{{group.name}}</label><div class="perm-items">@for(item of group.items;track item.key){@if(allowed().includes(item.key)){<label><input type="checkbox" [checked]="value().includes(item.key)" [disabled]="disabled()" (change)="toggle([item.key])">{{item.label}}</label>}}</div></section>}}</div></fieldset>`,
  styles: [
    `:host{display:block;min-width:0}.permission-picker{border:1px solid var(--border);border-radius:12px;padding:14px;margin:12px 0;min-width:0}.permission-picker legend{font-weight:650}.permission-picker p{color:var(--muted);font-size:13px;margin:0 0 10px}.permission-picker label{display:flex;align-items:center;gap:8px;margin:0;cursor:pointer}.permission-picker input{accent-color:var(--brand)}.perm-all{padding:12px;background:var(--success-bg);color:var(--success-text);border-radius:8px;font-weight:650}.perm-all small{margin-left:auto}.permission-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,165px),1fr));gap:10px;margin-top:10px}.permission-grid section{border:1px solid var(--border);border-radius:8px;overflow:hidden}.perm-group{padding:10px;background:var(--background);font-weight:650}.perm-group app-icon{color:var(--brand-hover)}.perm-items{padding:10px;display:grid;gap:10px;font-size:13px}`,
  ],
})
export class PermissionPickerComponent {
  readonly value = input.required<readonly string[]>();
  readonly allowed = input<readonly string[]>(OPERATOR_PERMISSIONS);
  readonly disabled = input(false);
  readonly valueChange = output<string[]>();
  readonly groups = PERMISSION_GROUPS;
  readonly count = computed(() => this.allowed().filter((k) => this.value().includes(k)).length);
  readonly allChecked = computed(
    () => this.allowed().length > 0 && this.count() === this.allowed().length,
  );
  keys(group: (typeof PERMISSION_GROUPS)[number]): string[] {
    return group.items.map((i) => i.key).filter((k) => this.allowed().includes(k));
  }
  isChecked(keys: readonly string[]): boolean {
    return keys.length > 0 && keys.every((k) => this.value().includes(k));
  }
  some(keys: readonly string[]): boolean {
    return keys.some((k) => this.value().includes(k));
  }
  toggle(keys: readonly string[]): void {
    if (!this.disabled())
      this.valueChange.emit(togglePermissions(this.value(), keys, this.allowed()));
  }
}
