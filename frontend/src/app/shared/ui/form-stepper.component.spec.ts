import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { FormStepperComponent } from './form-stepper.component';

describe('FormStepperComponent', () => {
  it('allows returning to completed steps but blocks future steps and busy navigation', () => {
    const fixture = TestBed.createComponent(FormStepperComponent);
    fixture.componentRef.setInput('labels', ['Datos', 'Acceso', 'Confirmación']);
    fixture.componentRef.setInput('step', 2);
    const emit = vi.fn();
    fixture.componentInstance.stepChange.subscribe(emit);
    fixture.detectChanges();
    const buttons = fixture.nativeElement.querySelectorAll(
      'button',
    ) as NodeListOf<HTMLButtonElement>;
    expect(buttons[0].disabled).toBe(false);
    expect(buttons[1].getAttribute('aria-current')).toBe('step');
    expect(buttons[2].disabled).toBe(true);
    buttons[2].click();
    expect(emit).not.toHaveBeenCalled();
    buttons[0].click();
    expect(emit).toHaveBeenCalledWith(1);
    fixture.componentRef.setInput('busy', true);
    fixture.detectChanges();
    expect(Array.from(buttons).every((button) => button.disabled)).toBe(true);
  });
});
