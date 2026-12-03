import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MAT_SNACK_BAR_DATA, MatSnackBarRef } from '@angular/material/snack-bar';
import { CorporateToastComponent } from './corporate-toast.component';
afterEach(() => TestBed.resetTestingModule());
describe('Corporate toast', () => {
  it('uses the provided duration and does not render an absent description', () => {
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MAT_SNACK_BAR_DATA,
          useValue: { kind: 'success', title: 'Saved', duration: 2500 },
        },
        { provide: MatSnackBarRef, useValue: { dismiss: vi.fn() } },
      ],
    });
    const f = TestBed.createComponent(CorporateToastComponent);
    f.detectChanges();
    const root = f.nativeElement as HTMLElement;
    expect(root.querySelector('.toast.success')).not.toBeNull();
    expect(root.querySelector('.toast-copy p')).toBeNull();
    expect(['2500ms', '2.5s']).toContain(
      root.querySelector<HTMLElement>('.toast-progress')?.style.animationDuration,
    );
  });
});
