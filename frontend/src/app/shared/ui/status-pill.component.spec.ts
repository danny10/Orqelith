import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { StatusPillComponent } from './status-pill.component';

describe('StatusPillComponent', () => {
  it('renders text as well as color for both statuses', () => {
    const fixture = TestBed.createComponent(StatusPillComponent);
    fixture.componentRef.setInput('active', false);
    fixture.detectChanges();
    const pill = fixture.nativeElement.querySelector('.pill') as HTMLElement;
    expect(pill.textContent).toContain('Inactiva');
    expect(pill.classList.contains('active')).toBe(false);
    fixture.componentRef.setInput('active', true);
    fixture.detectChanges();
    expect(pill.textContent).toContain('Activa');
    expect(pill.classList.contains('active')).toBe(true);
  });
});
