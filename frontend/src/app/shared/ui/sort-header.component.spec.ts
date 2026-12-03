import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { SortHeaderComponent } from './sort-header.component';

describe('SortHeaderComponent', () => {
  it('announces the next sort direction and emits the configured field', () => {
    const fixture = TestBed.createComponent(SortHeaderComponent);
    fixture.componentRef.setInput('field', 'nombre');
    fixture.componentRef.setInput('label', 'Nombre');
    fixture.componentRef.setInput('active', true);
    fixture.componentRef.setInput('direction', 'asc');
    const emit = vi.fn();
    fixture.componentInstance.sortChange.subscribe(emit);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button') as HTMLButtonElement;
    expect(button.getAttribute('aria-label')).toContain('descendente');
    button.click();
    expect(emit).toHaveBeenCalledWith('nombre');
    fixture.componentRef.setInput('direction', 'desc');
    fixture.detectChanges();
    expect(button.getAttribute('aria-label')).toContain('ascendente');
  });
});
