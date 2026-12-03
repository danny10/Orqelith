import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { OPERATOR_PERMISSIONS } from '../../core/api/organization-management.contracts';
import { IconComponent } from './icon.component';
import { PERMISSION_GROUPS } from './permission-groups';
export { PERMISSION_GROUPS } from './permission-groups';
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
  styleUrl: './permission-picker.component.css',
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
