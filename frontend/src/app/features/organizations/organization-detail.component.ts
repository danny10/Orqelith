import { HttpErrorResponse } from '@angular/common/http';
import { NotificationService } from '../../shared/ui/notification.service';
import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  HostListener,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormsModule,
  ReactiveFormsModule,
  FormControl,
  FormRecord,
  Validators,
} from '@angular/forms';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { IconComponent } from '../../shared/ui/icon.component';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { finalize, Subject, switchMap, EMPTY, catchError, Observable, map, exhaustMap } from 'rxjs';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import {
  DetailResponse,
  ORGANIZATION_SECTIONS,
  OrganizationData,
  organizationData,
  normalizeOrganizationData,
} from '../../core/api/organization-management.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { applyOrganizationMerge, organizationMerge } from './organization-merge';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { SessionStore } from '../../core/auth/session.store';
import {
  ProvisionFieldsComponent,
  newProvision,
  validProvision,
} from './provision-fields.component';
import { fullName, documentNumber } from '../../core/api/personal-data';
import { FormStepperComponent } from '../../shared/ui/form-stepper.component';
import {
  COUNTRIES,
  CURRENCIES,
  ZONES,
  LANGUAGES,
  COMPANY_DOCUMENTS,
  withCurrent,
} from '../../shared/ui/form-catalogs';
import { GeographyService } from '../../shared/ui/geography.service';
import { MatDialog, MatDialogState } from '@angular/material/dialog';
import { ConfirmDiscardComponent } from '../../shared/ui/confirm-discard.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
@Component({
  providers: [WriteConflict],
  selector: 'app-organization-detail',
  standalone: true,
  imports: [
    CatalogSelectComponent,
    ConflictNoticeComponent,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    ProvisionFieldsComponent,
    FormStepperComponent,
    IconComponent,
    SkeletonComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './organization-detail.component.html',
  styleUrl: './organization-detail.component.css',
})
export class OrganizationDetailComponent {
  readonly writeConflict = inject(WriteConflict);
  private readonly provisionCdr = inject(ChangeDetectorRef);
  provisionChanged(): void {
    this.draftDirty = true;
    this.provisionCdr.markForCheck();
  }

  readonly session = inject(SessionStore);
  readonly isGlobal = computed(() => this.session.roles().includes('AdministradorGlobal'));
  private readonly notifications = inject(NotificationService);
  private readonly api = inject(OrganizationManagementApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  readonly creating = this.route.snapshot.routeConfig?.path === 'organizaciones/nueva';
  readonly sections = ORGANIZATION_SECTIONS;
  readonly info = signal<DetailResponse | null>(null);
  readonly error = signal('');
  readonly notice = signal('');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly editing = signal(this.creating);
  readonly conflict = signal(false);
  readonly reviewing = signal(false);
  readonly companyForm = new FormRecord<FormControl<string>>({});
  admins = [newProvision()];
  active = true;
  step = 1;
  expanded = 0;
  showErrors = false;
  private draftDirty = false;
  private committed = false;
  readonly fullName = fullName;
  addAdmin(): void {
    if (!this.saving() && this.admins.length < 50) {
      this.admins = [...this.admins, newProvision()];
      this.expanded = this.admins.length - 1;
      this.draftDirty = true;
    }
  }
  removeAdmin(index: number): void {
    if (!this.saving() && this.admins.length > 1) {
      this.admins[index].password = null;
      this.admins[index].confirmarPassword = null;
      this.admins = this.admins.filter((_, i) => i !== index);
      this.expanded = Math.min(index, this.admins.length - 1);
      this.draftDirty = true;
    }
  }
  required(key: keyof OrganizationData): boolean {
    return (
      key === 'nombre' ||
      (this.creating &&
        ['razonSocial', 'pais', 'tipoIdentificacion', 'numeroIdentificacion'].includes(key))
    );
  }
  readonly geo = inject(GeographyService);
  selectField(key: keyof OrganizationData, value: string) {
    const c = this.companyForm.controls[key];
    if (c.value === value) return;
    c.setValue(value);
    c.markAsDirty();
    c.markAsTouched();
    this.fieldChanged(key);
  }
  options(key: keyof OrganizationData) {
    const options =
      key === 'pais'
        ? COUNTRIES
        : key === 'tipoIdentificacion'
          ? COMPANY_DOCUMENTS
          : key === 'moneda'
            ? CURRENCIES
            : key === 'zonaHoraria'
              ? ZONES
              : key === 'idioma'
                ? LANGUAGES
                : key === 'departamento'
                  ? this.geo.regions(this.companyForm.controls['pais']?.value ?? null)
                  : key === 'ciudad'
                    ? this.geo.cities(
                        this.companyForm.controls['pais']?.value ?? null,
                        this.companyForm.controls['departamento']?.value ?? null,
                      )
                    : null;
    return options ? withCurrent(options, this.companyForm.controls[key]?.value ?? null) : null;
  }
  fieldChanged(key: keyof OrganizationData): void {
    if (key === 'pais') {
      this.geo.load(this.companyForm.controls['pais']?.value ?? null);
      this.companyForm.controls['departamento']?.setValue('');
      this.companyForm.controls['ciudad']?.setValue('');
    }
    if (key === 'departamento') this.companyForm.controls['ciudad']?.setValue('');
  }
  go(step: number): void {
    if (this.saving() || step < 1 || step > 3) return;
    if (step > this.step) {
      if (this.companyForm.invalid) {
        this.companyForm.markAllAsTouched();
        this.step = 1;
        return;
      }
      if (step === 3 && !this.validAdmin()) {
        this.showErrors = true;
        this.step = 2;
        const index = this.admins.findIndex((a) => !validProvision(a));
        if (index >= 0) this.expanded = index;
        return;
      }
    }
    this.step = step;
  }
  private hasDraft(): boolean {
    return (
      !this.committed &&
      this.editing() &&
      (this.draftDirty || this.companyForm.dirty || this.conflict())
    );
  }
  private readonly dialog = inject(MatDialog);
  canLeave(): boolean | Observable<boolean> {
    if (!this.session.loggedIn() || this.committed) return true;
    if (this.saving()) return false;
    if (!this.hasDraft()) return true;
    const ref = this.dialog.open<ConfirmDiscardComponent, undefined, boolean>(
      ConfirmDiscardComponent,
      {
        width: '480px',
        maxWidth: 'calc(100vw - 32px)',
        panelClass: 'orq-confirm-dialog',
        autoFocus: 'first-tabbable',
        closeOnNavigation: false,
      },
    );
    return ref.afterClosed().pipe(
      map((result) => result === true),
      finalize(() => {
        if (ref.getState() === MatDialogState.OPEN) ref.close(false);
      }),
    );
  }
  @HostListener('window:beforeunload', ['$event']) beforeUnload(event: BeforeUnloadEvent): void {
    if (this.session.loggedIn() && (this.hasDraft() || this.saving())) {
      event.preventDefault();
      event.returnValue = '';
    }
  }
  summary() {
    return this.draftData();
  }
  displayField(key: keyof OrganizationData, value: string | null | undefined): string {
    if (!value) return 'No registrado';
    if (key === 'idioma') {
      try {
        return new Intl.DisplayNames(['es'], { type: 'language' }).of(value) ?? value;
      } catch {
        return value;
      }
    }
    if (key === 'moneda') {
      try {
        const name = new Intl.DisplayNames(['es'], { type: 'currency' }).of(value);
        return name ? `${name} (${value})` : value;
      } catch {
        return value;
      }
    }
    const catalog =
      key === 'pais' ? COUNTRIES : key === 'tipoIdentificacion' ? COMPANY_DOCUMENTS : null;
    return catalog?.find((o) => o.value === value)?.label ?? value;
  }

  private resetForm(source?: OrganizationData): void {
    const model = source ?? organizationData();
    this.geo.load(model.pais);
    for (const section of this.sections)
      for (const field of section.fields) {
        const value = model[field.key] ?? '';
        const control = this.companyForm.controls[field.key];
        if (control) {
          control.reset(value);
          continue;
        }
        const checks = [Validators.maxLength(field.max)];
        if (this.required(field.key)) checks.push(Validators.required, Validators.pattern(/\S/));
        if (field.type === 'email') checks.push(Validators.email);
        if (field.type === 'url') checks.push(Validators.pattern(/^https:\/\/[^\s]+$/i));
        if (field.key === 'pais') checks.push(Validators.pattern(/^[a-z]{2}$/i));
        if (field.key === 'moneda') checks.push(Validators.pattern(/^[a-z]{3}$/i));
        if (field.key === 'numeroIdentificacion')
          checks.push(Validators.pattern(/^[A-Za-z0-9. -]+$/), (control) =>
            control.value && !/[A-Za-z0-9]/.test(String(control.value))
              ? { identificacion: true }
              : null,
          );
        this.companyForm.addControl(
          field.key,
          new FormControl(value, { nonNullable: true, validators: checks }),
        );
      }
  }
  private draftData(): OrganizationData {
    const result = organizationData();
    for (const section of this.sections)
      for (const field of section.fields) {
        const value = this.companyForm.controls[field.key]?.value ?? '';
        if (field.key === 'nombre') result.nombre = value;
        else result[field.key] = value || null;
      }
    return normalizeOrganizationData(result);
  }
  private saveError(err: unknown): void {
    if (
      !this.creating &&
      this.writeConflict.report(err, true, undefined, () => this.reviewDifferences())
    ) {
      this.conflict.set(true);
      return;
    }
    this.error.set(problemMessage(err));
  }

  reviewDifferences(): void {
    const original = this.info();
    const key = this.writeConflict.contextKey();
    const id = this.id();
    if (
      !original ||
      !key ||
      !this.editing() ||
      !this.conflict() ||
      this.saving() ||
      this.reviewing()
    )
      return;
    const stillCurrent = () =>
      this.writeConflict.isCurrent(key) &&
      this.id() === id &&
      this.info() === original &&
      this.editing() &&
      this.conflict();
    this.reviewing.set(true);
    this.error.set('');
    this.api
      .detail(id)
      .pipe(
        switchMap((latest) => {
          if (!stillCurrent()) return EMPTY;
          if (
            !latest.puedeEditar ||
            !latest.datos.rowVersion ||
            latest.datos.id !== original.datos.id
          ) {
            this.error.set('No puedes continuar editando este registro con los permisos actuales.');
            return EMPTY;
          }
          const current = organizationData(latest.datos);
          const draft = this.draftData();
          const plan = organizationMerge(organizationData(original.datos), draft, current);
          return this.writeConflict
            .review(plan)
            .pipe(map((values) => ({ latest, current, draft, values })));
        }),
        takeUntilDestroyed(this.destroy),
        finalize(() => this.reviewing.set(false)),
      )
      .subscribe({
        next: ({ latest, current, draft, values }) => {
          if (!values || !stillCurrent()) return;
          if (JSON.stringify(this.draftData()) !== JSON.stringify(draft)) {
            this.error.set(
              'El borrador cambió durante la revisión. Revisa las diferencias nuevamente.',
            );
            return;
          }
          const merged = applyOrganizationMerge(current, values);
          this.info.set(latest);
          this.resetForm(merged);
          this.companyForm.markAsDirty();
          this.writeConflict.reset();
          this.conflict.set(false);
          this.notice.set(
            'Diferencias revisadas. Puedes continuar editando y guardar cuando estés listo.',
          );
        },
        error: (err: unknown) => {
          if (stillCurrent()) this.error.set(problemMessage(err));
        },
      });
  }

  private canRefreshDetail(): boolean {
    return (
      !this.creating &&
      this.session.loggedIn() &&
      !this.loading() &&
      !this.editing() &&
      !this.saving() &&
      !this.reviewing() &&
      !this.conflict() &&
      this.info() !== null
    );
  }

  private refreshDetailInBackground(): Observable<DetailResponse> {
    const original = this.info();
    const key = this.writeConflict.contextKey();
    const id = this.id();
    if (!original || !key || !this.canRefreshDetail()) return EMPTY;
    const stillCurrent = () =>
      this.canRefreshDetail() &&
      this.writeConflict.isCurrent(key) &&
      this.id() === id &&
      this.info() === original;
    return this.api.detail(id).pipe(
      map((latest) => {
        if (stillCurrent() && latest.datos.id === original.datos.id) {
          this.info.set(latest);
        }
        return latest;
      }),
      catchError((err: unknown) => {
        if (stillCurrent() && err instanceof HttpErrorResponse && [403, 404].includes(err.status)) {
          this.info.set(null);
          this.error.set(problemMessage(err));
        }
        return EMPTY;
      }),
    );
  }

  private readonly requests = new Subject<string | null>();
  private readonly id = signal<string | null>(this.route.snapshot.paramMap.get('id'));
  constructor() {
    this.resetForm();
    this.destroy.onDestroy(() =>
      this.admins.forEach((a) => {
        a.password = null;
        a.confirmarPassword = null;
      }),
    );
    this.requests
      .pipe(
        switchMap((id) => {
          this.loading.set(true);
          return this.api.detail(id).pipe(
            catchError((err) => {
              this.error.set(problemMessage(err));
              return EMPTY;
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe((r) => {
        this.info.set(r);
        this.resetForm(organizationData(r.datos));
      });
    foregroundRefreshEvents()
      .pipe(
        exhaustMap(() => this.refreshDetailInBackground()),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe();
    this.route.paramMap
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe((params) => this.id.set(params.get('id')));
    effect(() => {
      const id = this.id();
      const ctx = this.session.contextId();
      if (!this.creating && (ctx || this.isGlobal())) {
        this.info.set(null);
        this.editing.set(false);
        this.writeConflict.reset();
        this.conflict.set(false);
        this.error.set('');
        this.requests.next(id);
      }
    });
  }
  reload(): void {
    this.error.set('');
    this.requests.next(this.id());
  }
  validAdmin(): boolean {
    return (
      this.admins.length > 0 &&
      this.admins.every((a) => !a.vincularExistente && validProvision(a)) &&
      new Set(this.admins.map((a) => a.email.trim().toLowerCase())).size === this.admins.length &&
      new Set(
        this.admins.map((a) =>
          [
            a.datosPersonales.paisDocumento,
            a.datosPersonales.tipoDocumento,
            documentNumber(a.datosPersonales.numeroDocumento),
          ].join(':'),
        ),
      ).size === this.admins.length
    );
  }
  startEdit(): void {
    if (!this.info()?.puedeEditar) return;
    this.resetForm(organizationData(this.info()!.datos));
    this.writeConflict.reset();
    this.conflict.set(false);
    this.editing.set(true);
    this.notice.set('');
  }
  cancel(): void {
    if (this.reviewing() || this.saving()) return;
    if (this.creating) {
      void this.router.navigateByUrl('/organizaciones');
      return;
    }
    this.resetForm(organizationData(this.info()?.datos));
    this.writeConflict.reset();
    this.conflict.set(false);
    this.editing.set(false);
    this.error.set('');
    this.reload();
  }
  save(): void {
    if (this.saving() || this.reviewing() || this.conflict()) return;
    if (this.companyForm.invalid) {
      this.companyForm.markAllAsTouched();
      return;
    }
    this.error.set('');
    this.notice.set('');
    this.conflict.set(false);
    if (this.creating) {
      if (this.step !== 3) {
        this.go(this.step + 1);
        return;
      }
      if (!this.validAdmin()) {
        this.go(2);
        this.showErrors = true;
        return;
      }
      this.saving.set(true);
      this.api
        .create(this.draftData(), this.admins, this.active)
        .pipe(
          takeUntilDestroyed(this.destroy),
          finalize(() => this.saving.set(false)),
        )
        .subscribe({
          next: (r) => {
            this.committed = true;
            this.admins.forEach((a) => {
              a.password = null;
              a.confirmarPassword = null;
            });
            if (r.invitacionEnviada === false) {
              this.notifications.warning(
                'Organización creada',
                'El correo no pudo entregarse; reenvía la invitación desde Administrar usuarios.',
              );
              this.editing.set(false);
              if (r.id)
                void this.router.navigate(['/organizaciones', r.id, 'usuarios'], {
                  state: { invitationFailed: true },
                });
            } else if (r.id) {
              this.notifications.success(
                'Organización creada correctamente',
                `${this.draftData().nombre} y ${this.admins.length} administrador(es) registrados.`,
              );
              void this.router.navigate(['/organizaciones', r.id]);
            }
          },
          error: (err) => this.saveError(err),
        });
      return;
    }
    const original = this.info();
    const key = this.writeConflict.contextKey();
    const id = this.id();
    if (key === null || !original?.puedeEditar || !original.datos.rowVersion) return;
    this.saving.set(true);
    this.api
      .update(original.datos.id, this.draftData(), original.datos.rowVersion)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (r) => {
          if (!this.writeConflict.isCurrent(key) || this.id() !== id) return;
          this.info.set(r);
          this.resetForm(organizationData(r.datos));
          this.editing.set(false);
          this.notifications.success(
            'Cambios guardados correctamente',
            `La información de ${r.datos.nombre} fue actualizada.`,
          );
        },
        error: (err) => {
          if (this.writeConflict.isCurrent(key) && this.id() === id) this.saveError(err);
        },
      });
  }
}
