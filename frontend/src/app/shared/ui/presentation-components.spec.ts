import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MAT_SNACK_BAR_DATA, MatSnackBarRef } from '@angular/material/snack-bar';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SkeletonComponent } from './skeleton.component';
import { IconComponent } from './icon.component';
import { ConflictNoticeComponent } from './conflict-notice.component';
import { OperationNoticeComponent } from './operation-notice.component';
import { OperationResultDialogComponent } from './operation-result-dialog.component';
import { ConfirmDiscardComponent } from './confirm-discard.component';
import { CorporateToastComponent } from './corporate-toast.component';
import { NotificationService } from './notification.service';

afterEach(() => TestBed.resetTestingModule());
describe('Shared presentation controls', () => {
  it('bounds skeleton rows and provides an accessible loading label', () => {
    const f = TestBed.createComponent(SkeletonComponent);
    f.componentRef.setInput('rows', 50);
    f.componentRef.setInput('label', 'Cargando usuarios');
    f.detectChanges();
    expect(f.nativeElement.querySelectorAll('.line')).toHaveLength(12);
    expect(f.nativeElement.querySelector('[role="status"]').getAttribute('aria-label')).toBe(
      'Cargando usuarios',
    );
    f.componentRef.setInput('rows', 0);
    f.detectChanges();
    expect(f.nativeElement.querySelectorAll('.line')).toHaveLength(1);
  });
  it('renders a decorative icon and changes its path with the name', () => {
    const f = TestBed.createComponent(IconComponent);
    f.componentRef.setInput('name', 'check');
    f.detectChanges();
    const path = f.nativeElement.querySelector('path');
    const before = path.getAttribute('d');
    expect(f.nativeElement.querySelector('svg').getAttribute('aria-hidden')).toBe('true');
    f.componentRef.setInput('name', 'alert');
    f.detectChanges();
    expect(path.getAttribute('d')).not.toBe(before);
  });
  it('does not trigger conflict review while busy', () => {
    const f = TestBed.createComponent(ConflictNoticeComponent);
    const review = vi.fn();
    f.componentInstance.review.subscribe(review);
    f.componentRef.setInput('busy', true);
    f.detectChanges();
    const button = f.nativeElement.querySelector('button') as HTMLButtonElement;
    expect(button.disabled).toBe(true);
    button.click();
    expect(review).not.toHaveBeenCalled();
    f.componentRef.setInput('busy', false);
    f.detectChanges();
    button.click();
    expect(review).toHaveBeenCalledTimes(1);
  });
  it('uses the central notification service for success and errors', () => {
    const success = vi.fn(),
      error = vi.fn();
    TestBed.configureTestingModule({
      providers: [{ provide: NotificationService, useValue: { success, error } }],
    });
    const f = TestBed.createComponent(OperationNoticeComponent);
    f.componentRef.setInput('notice', null);
    f.detectChanges();
    expect(success).not.toHaveBeenCalled();
    f.componentRef.setInput('notice', { text: 'Saved', error: false });
    f.detectChanges();
    f.detectChanges();
    expect(success).toHaveBeenCalledTimes(1);
    f.componentRef.setInput('notice', { text: 'Failed', error: true });
    f.detectChanges();
    expect(error).toHaveBeenCalledWith('No se pudo completar la operación', 'Failed');
  });
  it('allows closing the toast through its accessible dismiss button', () => {
    const dismiss = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MAT_SNACK_BAR_DATA,
          useValue: { kind: 'warning', title: 'Synthetic warning', description: 'Details' },
        },
        { provide: MatSnackBarRef, useValue: { dismiss } },
      ],
    });
    const f = TestBed.createComponent(CorporateToastComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Synthetic warning');
    f.nativeElement.querySelector('button[aria-label="Cerrar notificación"]').click();
    expect(dismiss).toHaveBeenCalledTimes(1);
  });
  it('distinguishes reviewable conflicts from plain results', () => {
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            success: false,
            title: 'Conflict',
            description: 'Review',
            reviewAvailable: true,
            conflict: true,
          },
        },
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
      ],
    });
    const f = TestBed.createComponent(OperationResultDialogComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Revisar diferencias');
    expect(f.nativeElement.querySelector('.orq-conflict-content')).not.toBeNull();
  });
  it('presents explicit continue and discard choices', () => {
    TestBed.configureTestingModule({
      providers: [{ provide: MatDialogRef, useValue: { close: vi.fn() } }],
    });
    const f = TestBed.createComponent(ConfirmDiscardComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Continuar editando');
    expect(f.nativeElement.textContent).toContain('Salir sin guardar');
  });
});
