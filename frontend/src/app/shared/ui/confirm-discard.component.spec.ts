import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MatDialogRef } from '@angular/material/dialog';
import { ConfirmDiscardComponent } from './confirm-discard.component';
afterEach(() => TestBed.resetTestingModule());
describe('Discard confirmation', () => {
  it('keeps both actions explicit non-submit buttons', () => {
    TestBed.configureTestingModule({
      providers: [{ provide: MatDialogRef, useValue: { close: vi.fn() } }],
    });
    const f = TestBed.createComponent(ConfirmDiscardComponent);
    f.detectChanges();
    const root = f.nativeElement as HTMLElement;
    expect(root.querySelectorAll('button[type="button"]')).toHaveLength(2);
    expect(root.querySelector('mat-dialog-content')?.textContent).toContain(
      'perderás la información',
    );
  });
});
