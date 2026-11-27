import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { OverlayContainer } from '@angular/cdk/overlay';
import { describe, expect, it } from 'vitest';
import { ConfirmReasonComponent, ConfirmReasonData } from './confirm-reason.component';

describe('Modal corporativo: título e icono', () => {
  it.each([false, true])(
    'conserva un único título accesible con icono decorativo (danger=%s)',
    (danger) => {
      TestBed.configureTestingModule({ imports: [MatDialogModule] });
      const dialog = TestBed.inject(MatDialog);
      const data: ConfirmReasonData = {
        title: 'Confirmar operación',
        description: 'Prueba',
        confirmLabel: 'Confirmar',
        danger,
      };
      const ref = dialog.open(ConfirmReasonComponent, {
        data,
        panelClass: 'orq-confirm-dialog',
        enterAnimationDuration: 0,
        exitAnimationDuration: 0,
      });
      try {
        TestBed.inject(ApplicationRef).tick();
        const overlay = TestBed.inject(OverlayContainer).getContainerElement();
        const titles = overlay.querySelectorAll('h2[mat-dialog-title]');
        expect(titles.length).toBe(1);
        expect(titles[0].textContent?.trim()).toBe(data.title);
        expect(titles[0].querySelector('app-icon svg')?.getAttribute('aria-hidden')).toBe('true');
        expect(overlay.querySelector('textarea')).not.toBeNull();
      } finally {
        ref.close(null);
      }
    },
  );
});
