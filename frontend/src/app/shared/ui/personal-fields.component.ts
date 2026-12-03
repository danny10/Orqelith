import { createFieldIdPrefix } from './field-id';
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PersonalData, personalErrors } from '../../core/api/personal-data';
import {
  COUNTRIES,
  PERSONAL_DOCUMENTS,
  SEX_OPTIONS,
  CatalogOption,
  withCurrent,
} from './form-catalogs';
import { GeographyService } from './geography.service';
import { CatalogSelectComponent } from './catalog-select.component';
import { BirthDateComponent } from './birth-date.component';
interface Field {
  key: keyof PersonalData;
  label: string;
  max?: number;
  type?: string;
  required?: boolean;
  options?: readonly CatalogOption[];
}
@Component({
  selector: 'app-personal-fields',
  standalone: true,
  imports: [NgTemplateOutlet, FormsModule, CatalogSelectComponent, BirthDateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<h4>Información personal</h4>
@for(group of groups;track group.title){@if(group.title){<h4>{{group.title}}</h4>}<div class="orq-form-fields" [class.three]="group.three">@for(f of group.fields;track f.key){<ng-container *ngTemplateOutlet="field;context:{$implicit:f}"/>}</div>}
<details [open]="hasContact()"><summary>Contacto y ubicación (opcional)</summary><div class="orq-form-fields three">@for(f of locationFields;track f.key){<ng-container *ngTemplateOutlet="field;context:{$implicit:f}"/>}</div><div class="orq-form-fields">@for(f of contactFields;track f.key){<ng-container *ngTemplateOutlet="field;context:{$implicit:f}"/>}</div>@if(geo.errors()[model().paisResidencia||'']){<button type="button" (click)="geo.load(model().paisResidencia)">Reintentar catálogo geográfico</button>}</details>
<ng-template #field let-f><label [attr.for]="fieldIdPrefix + '-control-' + f.key">{{f.label}}{{f.required?' *':''}}
@if(f.type==='date'){<app-birth-date [inputId]="fieldIdPrefix + '-control-' + f.key" [label]="f.label" [value]="fieldValue(f.key)" [invalid]="!!error(f.key)" [describedBy]="error(f.key) ? fieldIdPrefix + '-' + f.key : null" (blurred)="touch(f.key)" (valueChange)="set(f.key,$event);touch(f.key)"/>}
@else if(f.options||f.key==='departamento'||f.key==='ciudad'){<app-catalog-select [inputId]="fieldIdPrefix + '-control-' + f.key" [label]="f.label" [options]="options(f)" [value]="fieldValue(f.key)" [invalid]="!!error(f.key)" [describedBy]="error(f.key) ? fieldIdPrefix + '-' + f.key : null" [disabled]="(f.key==='departamento'&&!model().paisResidencia)||(f.key==='ciudad'&&(!model().paisResidencia||!model().departamento))" (valueChange)="set(f.key,$event)" (blurred)="touch(f.key)"/>}
@else{<input [id]="fieldIdPrefix + '-control-' + f.key" [type]="f.type||'text'" [ngModel]="fieldValue(f.key)||''" [ngModelOptions]="{standalone:true}" (ngModelChange)="set(f.key,$event)" (blur)="touch(f.key)" [attr.maxlength]="f.max||null" [required]="!!f.required" [attr.aria-invalid]="!!error(f.key)" [attr.aria-describedby]="error(f.key) ? fieldIdPrefix + '-' + f.key : null">}
@if(error(f.key)){<small [id]="fieldIdPrefix + '-' + f.key" class="field-error" role="alert">{{error(f.key)}}</small>}</label></ng-template>`,
  styleUrl: './personal-fields.component.css',
})
export class PersonalFieldsComponent {
  readonly fieldIdPrefix = createFieldIdPrefix('personal');
  readonly model = input.required<PersonalData>();
  readonly showErrors = input(false);
  readonly changed = output<void>();
  readonly touched = signal<ReadonlySet<keyof PersonalData>>(new Set());
  readonly today = new Date().toISOString().slice(0, 10);
  readonly personalFields: readonly Field[] = [
    { key: 'primerNombre', label: 'Primer nombre', required: true, max: 60 },
    { key: 'segundoNombre', label: 'Segundo nombre', max: 60 },
    { key: 'primerApellido', label: 'Primer apellido', required: true, max: 60 },
    { key: 'segundoApellido', label: 'Segundo apellido', max: 60 },
    { key: 'paisDocumento', label: 'País del documento', required: true, options: COUNTRIES },
    {
      key: 'tipoDocumento',
      label: 'Tipo de identificación',
      required: true,
      options: PERSONAL_DOCUMENTS,
    },
    { key: 'numeroDocumento', label: 'Número de identificación', required: true, max: 50 },
    { key: 'fechaNacimiento', label: 'Fecha de nacimiento', type: 'date' },
    { key: 'sexo', label: 'Sexo', options: SEX_OPTIONS },
  ];
  readonly groups = [
    { title: '', three: false, fields: this.personalFields.slice(0, 4) },
    { title: 'Documento de identidad', three: true, fields: this.personalFields.slice(4, 7) },
    { title: 'Datos adicionales', three: false, fields: this.personalFields.slice(7) },
  ];
  readonly locationFields: readonly Field[] = [
    { key: 'paisResidencia', label: 'País de residencia', options: COUNTRIES },
    { key: 'departamento', label: 'Departamento / región' },
    { key: 'ciudad', label: 'Ciudad' },
  ];
  readonly contactFields: readonly Field[] = [
    { key: 'telefono', label: 'Teléfono', type: 'tel', max: 30 },
    { key: 'direccion', label: 'Dirección', max: 250 },
  ];
  readonly geo = inject(GeographyService);
  constructor() {
    effect(() => this.geo.load(this.model().paisResidencia));
  }
  fieldValue(key: keyof PersonalData) {
    return this.model()[key];
  }
  regions() {
    return this.geo.regions(this.model().paisResidencia);
  }
  options(f: Field) {
    return withCurrent(
      f.key === 'departamento'
        ? this.regions()
        : f.key === 'ciudad'
          ? this.geo.cities(this.model().paisResidencia, this.model().departamento)
          : (f.options ?? []),
      this.fieldValue(f.key),
    );
  }
  hasContact() {
    const p = this.model();
    return !!(p.telefono || p.paisResidencia || p.departamento || p.ciudad || p.direccion);
  }
  touch(key: keyof PersonalData) {
    this.touched.update((s) => new Set([...s, key]));
  }
  error(key: keyof PersonalData) {
    return this.showErrors() || this.touched().has(key)
      ? personalErrors(this.model())[key]
      : undefined;
  }
  set(key: keyof PersonalData, value: string) {
    const p = this.model();
    if (p[key] === (value || null)) return;
    p[key] = value || null;
    if (key === 'paisResidencia') {
      p.departamento = null;
      p.ciudad = null;
      this.geo.load(p.paisResidencia);
    }
    if (key === 'departamento') p.ciudad = null;
    this.changed.emit();
  }
}
