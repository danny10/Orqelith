import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { MatAutocompleteModule, MatAutocompleteTrigger } from '@angular/material/autocomplete';
import { IconComponent } from './icon.component';
import { FormsModule } from '@angular/forms';
import { CatalogOption } from './form-catalogs';
const normalize = (s: string) =>
  s
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase();
@Component({
  selector: 'app-catalog-select',
  standalone: true,
  imports: [FormsModule, MatAutocompleteModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<div class="orq-combo"><input [attr.id]="inputId()" type="text" [attr.aria-label]="label()" [attr.aria-invalid]="invalid()" [attr.aria-describedby]="describedBy()" [disabled]="disabled()" [ngModel]="value()||null" [ngModelOptions]="{standalone:true}"  (input)="search($event)" (blur)="blurred.emit()" [matAutocomplete]="auto" #trigger="matAutocompleteTrigger" [placeholder]="placeholder()" autocomplete="off"><app-icon name="chevron" class="orq-combo-arrow"/></div>
<mat-autocomplete #auto="matAutocomplete" class="orq-catalog-panel" [displayWith]="display" [requireSelection]="true" (optionSelected)="select($event.option.value,trigger)" (closed)="restore(trigger)">@if(allowEmpty()){<mat-option (click)="cancelLabelActivation($event)" value="">{{emptyLabel()}}</mat-option>}@for(o of filtered().slice(0,200);track o.value){<mat-option (click)="cancelLabelActivation($event)" [value]="o.value">{{o.label}}</mat-option>}@if(filtered().length===0){<mat-option (click)="cancelLabelActivation($event)" disabled>Sin coincidencias</mat-option>}@else if(filtered().length>200){<mat-option (click)="cancelLabelActivation($event)" disabled>Escribe más caracteres para encontrar otras opciones.</mat-option>}</mat-autocomplete>`,
  styleUrl: './catalog-select.component.css',
})
export class CatalogSelectComponent {
  readonly allowEmpty = input(true);
  readonly options = input.required<readonly CatalogOption[]>();
  readonly value = input<string | null>(null);
  readonly inputId = input<string | null>(null);
  readonly label = input('Seleccionar');
  readonly placeholder = input('Seleccionar o buscar');
  readonly emptyLabel = input('Sin selección');
  readonly disabled = input(false);
  readonly invalid = input(false);
  readonly describedBy = input<string | null>(null);
  readonly valueChange = output<string>();
  readonly blurred = output<void>();
  readonly query = signal('');
  readonly filtered = computed(() => {
    const q = normalize(this.query());
    return this.options().filter((o) => normalize(o.label + ' ' + o.value).includes(q));
  });
  readonly display = (v: string | null) =>
    this.options().find((o) => o.value === v)?.label ?? v ?? '';
  search(event: Event) {
    this.query.set((event.target as HTMLInputElement).value);
  }
  // CDK can render the popover next to the input, inside its enclosing label.
  // Cancel the label's native forwarded click; Material still selects the option.
  cancelLabelActivation(event: MouseEvent): void {
    event.preventDefault();
  }
  private chosenValue: string | undefined;
  restore(trigger: MatAutocompleteTrigger) {
    this.query.set('');
    trigger.writeValue(this.chosenValue ?? this.value() ?? '');
    this.chosenValue = undefined;
  }
  select(v: string | null, trigger: MatAutocompleteTrigger): void {
    if ((!v && this.allowEmpty()) || this.options().some((o) => o.value === v)) {
      this.chosenValue = v ?? '';
      this.valueChange.emit(v ?? '');
    }
    queueMicrotask(() => trigger.closePanel());
  }
}
