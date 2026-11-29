import {
  Directive,
  DestroyRef,
  effect,
  inject,
  input,
  output,
  TemplateRef,
  untracked,
  ViewContainerRef,
} from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { take } from 'rxjs';
import { WriteConflict } from './write-conflict';
/** A dismissal closes only the presentation; the owning component controls its draft and in-flight operation. */
@Directive({ selector: 'ng-template[orqDraftDialog]', standalone: true })
export class DraftDialogDirective {
  readonly open = input.required<boolean>({ alias: 'orqDraftDialog' });
  readonly dismissed = output<void>();
  private readonly dialog = inject(MatDialog);
  private readonly template = inject<TemplateRef<unknown>>(TemplateRef);
  private readonly container = inject(ViewContainerRef);
  private ref: MatDialogRef<unknown> | null = null;
  private closing: MatDialogRef<unknown> | null = null;
  private readonly conflict = inject(WriteConflict, { optional: true });
  private readonly destroy = inject(DestroyRef);
  constructor() {
    const detach = this.conflict?.attachEditor((afterClose) => {
      const ref = this.ref ?? this.closing;
      if (!ref) {
        afterClose();
        return;
      }
      const shouldClose = this.ref === ref;
      this.ref = null; // suspension is not a user dismissal
      this.closing = ref;
      ref
        .afterClosed()
        .pipe(take(1))
        .subscribe(() => {
          if (this.closing === ref) this.closing = null;
          if (!this.destroy.destroyed) afterClose();
        });
      if (shouldClose) ref.close();
    });
    effect(() => {
      const open = this.open() && !this.conflict?.editorPaused();
      untracked(() => {
        if (open && !this.ref) {
          const ref = this.dialog.open(this.template, {
            viewContainerRef: this.container,
            width: '680px',
            maxWidth: 'calc(100vw - 32px)',
            maxHeight: '90vh',
            panelClass: ['orq-confirm-dialog', 'orq-operation-dialog'],
            disableClose: false,
            autoFocus: 'dialog',
            ariaLabel: 'Formulario de operación',
          });
          this.ref = ref;
          ref
            .afterClosed()
            .pipe(take(1))
            .subscribe(() => {
              if (this.ref === ref) {
                this.ref = null;
                this.dismissed.emit();
              }
            });
        }
        if (!open) this.close();
      });
    });
    this.destroy.onDestroy(() => {
      detach?.();
      this.close();
    });
  }
  private close() {
    const ref = this.ref;
    this.ref = null;
    ref?.close();
  }
}
