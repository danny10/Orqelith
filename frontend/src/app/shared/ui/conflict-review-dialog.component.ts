import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MergeChoice, MergePlan, MergeScalar, resolveMerge } from './concurrency-merge';
import { IconComponent } from './icon.component';

export type ConflictReviewData = MergePlan<string> & { readonly applySelection?: boolean };

@Component({
  selector: 'app-conflict-review-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 mat-dialog-title><app-icon name="alert" /> Resolver cambios simultáneos</h2>
    <mat-dialog-content class="orq-conflict-content">
      <p>{{ applySelection ? 'Selecciona el nombre que deseas conservar.' : 'Revisa las diferencias. Los cambios compatibles se conservan en el formulario, sin guardar automáticamente.' }}</p>
      @for (group of conflicts; track group.key) {
        <fieldset>
          <legend>{{ group.label }}</legend>
          <p class="original"><strong>Valor original:</strong> {{ group.originalDisplay ?? display(group.original) }}</p>
          <div class="review-choices" role="radiogroup" [attr.aria-label]="group.label">
            <label><input type="radio" [attr.name]="'conflict-' + group.key" [checked]="choices().get(group.key) === 'current'" (change)="choose(group.key, 'current')" /><span><strong>Valor actual guardado</strong><span>{{ group.currentDisplay ?? display(group.current) }}</span></span></label>
            <label><input type="radio" [attr.name]="'conflict-' + group.key" [checked]="choices().get(group.key) === 'draft'" (change)="choose(group.key, 'draft')" /><span><strong>Tu modificación</strong><span>{{ group.draftDisplay ?? display(group.draft) }}</span></span></label>
          </div>
        </fieldset>
      } @empty {
        <p>No hay cambios que requieran una decisión. Puedes continuar editando con la versión actual.</p>
      }
      <p>{{ applySelection ? 'Al aplicar la selección se conservará el nombre actual o se guardará tu modificación con la versión consultada. Si hay otro conflicto, deberás resolverlo nuevamente.' : 'Continuar editando no guarda el registro. El servidor volverá a comprobar la versión cuando guardes.' }}</p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-stroked-button type="button" [mat-dialog-close]="null">Cerrar</button>
      <button mat-flat-button type="button" [disabled]="!ready()" (click)="confirm()">{{ applySelection ? 'Aplicar selección' : 'Continuar editando' }}</button>
    </mat-dialog-actions>
  `,
  styleUrl: './conflict-review-dialog.component.css',
})
export class ConflictReviewDialogComponent {
  private readonly plan = inject<ConflictReviewData>(MAT_DIALOG_DATA);
  readonly applySelection = this.plan.applySelection === true;
  private readonly ref =
    inject<
      MatDialogRef<ConflictReviewDialogComponent, ReadonlyMap<string, readonly MergeScalar[]>>
    >(MatDialogRef);
  readonly conflicts = this.plan.groups.filter((group) => this.plan.conflicts.includes(group.key));
  readonly choices = signal<ReadonlyMap<string, MergeChoice>>(new Map());
  readonly ready = computed(() => this.conflicts.every((group) => this.choices().has(group.key)));

  display(values: readonly MergeScalar[]): string {
    return values
      .map((value) => (value === null || value === '' ? 'No registrado' : String(value)))
      .join(' / ');
  }

  choose(key: string, value: unknown): void {
    if (!this.plan.conflicts.includes(key) || (value !== 'current' && value !== 'draft')) return;
    this.choices.update((choices) => new Map(choices).set(key, value));
  }

  confirm(): void {
    if (this.ready()) this.ref.close(resolveMerge(this.plan, this.choices()));
  }
}
