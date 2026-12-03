import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { OperationResultDialogComponent } from './operation-result-dialog.component';
afterEach(() => TestBed.resetTestingModule());
describe('Operation result actions', () => {
  it('shows only an acknowledgment when no review is available', () => {
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MAT_DIALOG_DATA,
          useValue: { success: true, title: 'Saved', description: 'Complete' },
        },
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
      ],
    });
    const f = TestBed.createComponent(OperationResultDialogComponent);
    f.detectChanges();
    const buttons = (f.nativeElement as HTMLElement).querySelectorAll('button');
    expect(buttons).toHaveLength(1);
    expect(buttons[0].textContent).toContain('Aceptar');
    expect(f.nativeElement.textContent).not.toContain('Revisar diferencias');
  });
});
