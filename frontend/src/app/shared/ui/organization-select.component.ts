import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatAutocompleteModule, MatAutocompleteTrigger } from '@angular/material/autocomplete';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, timer, switchMap, catchError, EMPTY, finalize } from 'rxjs';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { Destination } from '../../core/api/organization-management.contracts';
import { Paged } from '../../core/api/contracts';
import { problemMessage } from '../../core/api/problem-message';
import { IconComponent } from './icon.component';
@Component({
  selector: 'app-organization-select',
  standalone: true,
  imports: [FormsModule, MatAutocompleteModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<label class="orq-selector-label">{{label()}}<div class="orq-combo"><input [attr.aria-label]="label()" [ngModel]="value()" [ngModelOptions]="{standalone:true}"  (input)="searchFor($event)" (focus)="searches.next('')" [matAutocomplete]="auto" #trigger="matAutocompleteTrigger" [disabled]="disabled()" maxlength="180" placeholder="{{onlyActive()?'Seleccionar empresa':'Todas las empresas'}}" autocomplete="off"><app-icon name="chevron" class="orq-combo-arrow"/></div></label>
<mat-autocomplete #auto="matAutocomplete" class="orq-catalog-panel" [displayWith]="display" [requireSelection]="true" (optionSelected)="choose($event.option.value,trigger)" (closed)="restore(trigger)">
<mat-option (click)="cancelLabelActivation($event)" value="">{{onlyActive()?'Sin selección':'Todas las empresas'}}</mat-option>
@for(org of rows();track org.id){<mat-option (click)="cancelLabelActivation($event)" [value]="org.id">{{org.nombre}}</mat-option>}
@if(loading()){<mat-option (click)="cancelLabelActivation($event)" disabled>Consultando…</mat-option>}@else if(error()){<mat-option (click)="cancelLabelActivation($event)" disabled>{{error()}}</mat-option>}@else if(!rows().length){<mat-option (click)="cancelLabelActivation($event)" disabled>Sin coincidencias</mat-option>}@else if((data()?.totalRegistros??0)>rows().length){<mat-option (click)="cancelLabelActivation($event)" disabled>Escribe más caracteres para encontrar otras empresas.</mat-option>}
</mat-autocomplete>`,
  styleUrl: './organization-select.component.css',
})
export class OrganizationSelectComponent implements OnInit {
  readonly label = input('Organización');
  readonly onlyActive = input(true);
  readonly value = input('');
  readonly disabled = input(false);
  readonly valueChange = output<string>();
  private readonly api = inject(OrganizationManagementApi);
  private readonly destroy = inject(DestroyRef);
  readonly data = signal<Paged<Destination> | null>(null);
  readonly error = signal('');
  readonly loading = signal(false);
  readonly selected = signal<Destination | null>(null);
  readonly rows = computed(() => this.data()?.registros ?? []);
  readonly searches = new Subject<string>();
  readonly display = (id: string | null) =>
    !id
      ? ''
      : (this.rows().find((o) => o.id === id)?.nombre ??
        (this.selected()?.id === id ? this.selected()?.nombre : '') ??
        '');
  constructor() {
    this.searches
      .pipe(
        // Cancel immediately on a new query, including during the debounce interval.
        switchMap((q) =>
          timer(200).pipe(
            switchMap(() => {
              this.loading.set(true);
              this.error.set('');
              return this.api.destinations(q.trim(), 1, 100, this.onlyActive()).pipe(
                catchError((err) => {
                  this.data.set(null);
                  this.error.set(problemMessage(err));
                  return EMPTY;
                }),
                finalize(() => this.loading.set(false)),
              );
            }),
          ),
        ),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe((r) => this.data.set(r));
  }
  ngOnInit(): void {
    this.searches.next('');
  }
  searchFor(event: Event) {
    this.searches.next((event.target as HTMLInputElement).value);
  }
  // CDK can render the popover next to the input, inside its enclosing label.
  // Cancel the label's native forwarded click; Material still selects the option.
  cancelLabelActivation(event: MouseEvent): void {
    event.preventDefault();
  }
  private chosenValue: string | undefined;
  restore(trigger: MatAutocompleteTrigger): void {
    trigger.writeValue(this.chosenValue ?? this.value());
    this.chosenValue = undefined;
    this.searches.next('');
  }
  choose(id: string | null, trigger: MatAutocompleteTrigger): void {
    queueMicrotask(() => trigger.closePanel());
    if (!id) {
      this.chosenValue = '';
      this.selected.set(null);
      this.valueChange.emit('');
      return;
    }
    const item = this.rows().find((o) => o.id === id);
    if (item) {
      this.chosenValue = id;
      this.selected.set(item);
      this.valueChange.emit(id);
    }
  }
}
