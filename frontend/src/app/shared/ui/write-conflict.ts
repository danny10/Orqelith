import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Injectable, Injector, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, map, of, take } from 'rxjs';
import { MergePlan, MergeScalar, resolveMerge } from './concurrency-merge';
import {
  ConflictReviewData,
  ConflictReviewDialogComponent,
} from './conflict-review-dialog.component';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { problemMessage } from '../../core/api/problem-message';
import { SessionStore } from '../../core/auth/session.store';
import { OperationResultDialogComponent } from './operation-result-dialog.component';

/** Component-scoped conflict state. Never changes a version or retries a write. */
@Injectable()
export class WriteConflict {
  private readonly destroy = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly session = inject(SessionStore);
  private readonly rejected = signal(false);
  readonly blocked = this.rejected.asReadonly();
  private readonly visible = signal(false);
  readonly presenting = this.visible.asReadonly();
  private dialog: MatDialogRef<OperationResultDialogComponent, boolean | 'review'> | null = null;
  private reviewDialog: MatDialogRef<
    ConflictReviewDialogComponent,
    ReadonlyMap<string, readonly MergeScalar[]>
  > | null = null;
  private owner: string | null = null;
  private generation = 0;
  private readonly paused = signal(false);
  readonly editorPaused = this.paused.asReadonly();
  private editor: ((afterClose: () => void) => void) | null = null;

  attachEditor(suspend: (afterClose: () => void) => void): () => void {
    this.editor = suspend;
    return () => {
      if (this.editor === suspend) this.editor = null;
    };
  }

  private pauseEditor(next: () => void): void {
    this.paused.set(true);
    if (this.editor) this.editor(next);
    else next();
  }

  resumeEditor(): void {
    if (!this.presenting()) this.paused.set(false);
  }

  /** Read and classify a sensitive conflict before offering any action. */
  prepare(review: () => void): void {
    const key = this.contextKey();
    if (!key) return;
    this.reset();
    this.owner = key;
    const generation = this.generation;
    this.rejected.set(true);
    this.pauseEditor(() => {
      if (
        this.isCurrent(key) &&
        this.owner === key &&
        this.generation === generation &&
        this.blocked()
      )
        review();
    });
  }

  /** Terminal outcome: no write, no retry, no comparator for an operation without choices. */
  inform(title: string, description: string, success: boolean, afterClose?: () => void): void {
    const key = this.contextKey();
    if (!key) return;
    this.reset();
    this.owner = key;
    const generation = this.generation;
    this.visible.set(true);
    this.pauseEditor(() => {
      if (!this.isCurrent(key) || this.owner !== key || this.generation !== generation) return;
      const ref = this.injector.get(MatDialog).open(OperationResultDialogComponent, {
        width: '580px',
        maxWidth: 'calc(100vw - 32px)',
        panelClass: 'orq-confirm-dialog',
        data: { success, title, description, conflict: true },
      });
      this.dialog = ref;
      ref
        .afterClosed()
        .pipe(take(1), takeUntilDestroyed(this.destroy))
        .subscribe(() => {
          if (this.dialog !== ref) return;
          this.dialog = null;
          this.visible.set(false);
          this.paused.set(false);
          if (this.isCurrent(key) && this.generation === generation) afterClose?.();
        });
    });
  }

  constructor() {
    effect(() => {
      const key = this.contextKey();
      if (this.owner !== null && this.owner !== key) {
        this.reset();
      }
    });
    this.destroy.onDestroy(() => this.reset());
  }

  contextKey(): string | null {
    const user = this.session.tokens()?.userId;
    const context = this.session.contextId();
    const organization = this.session.organizationId();
    if (!user || this.session.contextChanging()) return null;
    return JSON.stringify([user, this.session.sessionId, context, organization]);
  }

  isCurrent(key: string | null): boolean {
    return key !== null && key === this.contextKey();
  }

  report(error: unknown, keepDraft: boolean, reason?: string, review?: () => void): boolean {
    if (!isWriteConflict(error)) return false;
    const detail = problemMessage(error);
    this.reject(reason ? `${detail} Motivo indicado: ${reason}` : detail, keepDraft, review);
    return true;
  }

  reject(detail: string, keepDraft: boolean, review?: () => void, discard?: () => void): void {
    const key = this.contextKey();
    if (key === null) return;
    this.reset();
    this.owner = key;
    const generation = this.generation;
    this.rejected.set(keepDraft);
    this.visible.set(true);
    this.pauseEditor(() => {
      if (!this.isCurrent(key) || this.owner !== key || this.generation !== generation) return;
      this.dialog = this.injector.get(MatDialog).open(OperationResultDialogComponent, {
        width: '580px',
        maxWidth: 'calc(100vw - 32px)',
        panelClass: 'orq-confirm-dialog',
        data: {
          success: false,
          title: 'Conflicto de operación',
          conflict: true,
          reviewAvailable: !!review && keepDraft,
          cancelLabel: discard ? 'Descartar operación' : undefined,
          description:
            review && keepDraft
              ? detail
              : `${detail} ${keepDraft ? 'El borrador se conserva para que puedas revisarlo. No se puede guardar con esta versión. Cierra el formulario y vuelve a abrirlo con los datos actualizados.' : 'Consulta el estado actual antes de confirmar una nueva operación.'}`,
        },
      });
      const ref = this.dialog;
      ref
        .afterClosed()
        .pipe(take(1), takeUntilDestroyed(this.destroy))
        .subscribe((result) => {
          if (this.dialog !== ref) return;
          this.dialog = null;
          this.visible.set(false);
          if (
            result === 'review' &&
            review &&
            this.isCurrent(key) &&
            this.generation === generation &&
            this.blocked()
          )
            review();
          else {
            this.paused.set(false);
            if (this.isCurrent(key) && this.generation === generation) discard?.();
          }
        });
    });
  }

  review(
    plan: MergePlan<string>,
    applySelection = false,
  ): Observable<ReadonlyMap<string, readonly MergeScalar[]> | null> {
    const key = this.contextKey();
    if (!this.blocked() || !this.isCurrent(this.owner) || this.reviewDialog) return of(null);
    this.closeDialog();
    // No incompatible fields: return the compatible draft, never an automatic write.
    if (plan.conflicts.length === 0) return of(resolveMerge(plan, new Map()));
    const generation = this.generation;
    return new Observable<ReadonlyMap<string, readonly MergeScalar[]> | null>((subscriber) => {
      this.pauseEditor(() => {
        if (
          subscriber.closed ||
          !this.isCurrent(key) ||
          this.generation !== generation ||
          !this.blocked()
        ) {
          subscriber.next(null);
          subscriber.complete();
          return;
        }
        const ref = this.injector
          .get(MatDialog)
          .open<
            ConflictReviewDialogComponent,
            ConflictReviewData,
            ReadonlyMap<string, readonly MergeScalar[]>
          >(ConflictReviewDialogComponent, {
            data: applySelection ? { ...plan, applySelection: true } : plan,
            width: '720px',
            maxWidth: 'calc(100vw - 32px)',
            maxHeight: '90vh',
            panelClass: 'orq-confirm-dialog',
            autoFocus: 'dialog',
          });
        this.reviewDialog = ref;
        this.visible.set(true);
        subscriber.add(
          ref
            .afterClosed()
            .pipe(
              take(1),
              map((result) => {
                if (this.reviewDialog !== ref) return null;
                this.reviewDialog = null;
                this.visible.set(false);
                const value = this.isCurrent(key) && this.blocked() ? (result ?? null) : null;
                if (!value) this.paused.set(false);
                return value;
              }),
            )
            .subscribe(subscriber),
        );
      });
    });
  }

  reset(): void {
    this.generation++;
    this.owner = null;
    this.rejected.set(false);
    this.closeDialog();
    this.paused.set(false);
  }

  private closeDialog(): void {
    this.visible.set(false);
    const ref = this.dialog;
    this.dialog = null;
    ref?.close();
    const review = this.reviewDialog;
    this.reviewDialog = null;
    review?.close();
  }
}

export function isWriteConflict(error: unknown): error is HttpErrorResponse {
  return error instanceof HttpErrorResponse && error.status === 409;
}
