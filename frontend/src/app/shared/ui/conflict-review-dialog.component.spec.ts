import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { planMerge } from './concurrency-merge';
import { ConflictReviewDialogComponent } from './conflict-review-dialog.component';

describe('ConflictReviewDialogComponent', () => {
  it('requires an explicit radio choice per independent group and resolves only the draft', () => {
    const plan = planMerge([
      { key: 'name', label: 'Nombre', original: ['O'], current: ['A'], draft: ['B'] },
      { key: 'phone', label: 'Teléfono', original: ['0'], current: ['1'], draft: ['2'] },
    ]);
    const close = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: plan },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    const fixture = TestBed.createComponent(ConflictReviewDialogComponent);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;
    const radios = Array.from(host.querySelectorAll<HTMLInputElement>('input[type="radio"]'));
    expect(host.textContent).toContain('Continuar editando');
    expect(radios).toHaveLength(4);
    expect(radios.every((radio) => !radio.checked)).toBe(true);
    expect(radios[0].name).toBe(radios[1].name);
    expect(radios[0].name).not.toBe(radios[2].name);
    expect(fixture.componentInstance.ready()).toBe(false);
    radios[0].click();
    fixture.detectChanges();
    expect(fixture.componentInstance.ready()).toBe(false);
    radios[1].click();
    radios[2].click();
    fixture.detectChanges();
    expect(radios[0].checked).toBe(false);
    expect(radios[1].checked).toBe(true);
    expect(radios[2].checked).toBe(true);
    expect(fixture.componentInstance.ready()).toBe(true);
    expect(close).not.toHaveBeenCalled();
    fixture.componentInstance.confirm();
    expect(close).toHaveBeenCalledWith(
      new Map([
        ['name', ['B']],
        ['phone', ['1']],
      ]),
    );
  });
  it('uses the apply action only when the calling component explicitly opts in', () => {
    const plan = planMerge([
      { key: 'nombre', label: 'Nombre', original: ['O'], current: ['A'], draft: ['B'] },
    ]);
    const close = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { ...plan, applySelection: true } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    const fixture = TestBed.createComponent(ConflictReviewDialogComponent);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;
    expect(host.textContent).toContain('Aplicar selección');
    expect(host.textContent).not.toContain('Continuar editando');
    const confirm = Array.from(host.querySelectorAll('button')).find((button) =>
      button.textContent?.includes('Aplicar selección'),
    );
    expect(confirm?.disabled).toBe(true);
    host.querySelector<HTMLInputElement>('input[type="radio"]')?.click();
    fixture.detectChanges();
    expect(close).not.toHaveBeenCalled();
    expect(confirm?.disabled).toBe(false);
    confirm?.click();
    expect(close).toHaveBeenCalledWith(new Map([['nombre', ['A']]]));
  });
});
