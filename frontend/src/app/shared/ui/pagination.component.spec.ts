import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { PaginationComponent } from './pagination.component';

describe('PaginationComponent', () => {
  function setup() {
    const fixture = TestBed.createComponent(PaginationComponent);
    fixture.componentRef.setInput('page', 1);
    fixture.componentRef.setInput('pages', 3);
    fixture.componentRef.setInput('total', 60);
    fixture.detectChanges();
    return fixture;
  }
  it('disables previous on the first page and emits the next page', () => {
    const fixture = setup();
    const emit = vi.fn();
    fixture.componentInstance.pageChange.subscribe(emit);
    const buttons = fixture.nativeElement.querySelectorAll(
      'button',
    ) as NodeListOf<HTMLButtonElement>;
    expect(buttons[0].disabled).toBe(true);
    buttons[1].click();
    expect(emit).toHaveBeenCalledWith(2);
    fixture.componentRef.setInput('page', 3);
    fixture.detectChanges();
    expect(buttons[1].disabled).toBe(true);
  });
  it('emits the selected page size and disables controls while loading', () => {
    const fixture = setup();
    const emit = vi.fn();
    fixture.componentInstance.sizeChange.subscribe(emit);
    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;
    select.value = '50';
    select.dispatchEvent(new Event('change'));
    expect(emit).toHaveBeenCalledWith(50);
    fixture.componentRef.setInput('busy', true);
    fixture.detectChanges();
    expect(select.disabled).toBe(true);
    expect(
      Array.from(
        fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
      ).every((b) => b.disabled),
    ).toBe(true);
  });
});
