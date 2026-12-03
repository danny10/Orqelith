import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { CatalogSelectComponent } from './catalog-select.component';
import { BirthDateComponent } from './birth-date.component';
import { PasswordPairComponent } from './password-pair.component';

describe('Accessible field errors', () => {
  it('forwards the catalog error reference to its input and clears it', () => {
    const fixture = TestBed.createComponent(CatalogSelectComponent);
    fixture.componentRef.setInput('options', []);
    fixture.componentRef.setInput('invalid', true);
    fixture.componentRef.setInput('describedBy', 'catalog-error');
    fixture.detectChanges();
    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');
    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(input.getAttribute('aria-describedby')).toBe('catalog-error');
    fixture.componentRef.setInput('invalid', false);
    fixture.componentRef.setInput('describedBy', null);
    fixture.detectChanges();
    expect(input.getAttribute('aria-invalid')).toBe('false');
    expect(input.hasAttribute('aria-describedby')).toBe(false);
  });

  it('forwards the date error reference to its input', () => {
    const fixture = TestBed.createComponent(BirthDateComponent);
    fixture.componentRef.setInput('invalid', true);
    fixture.componentRef.setInput('describedBy', 'date-error');
    fixture.detectChanges();
    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');
    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(input.getAttribute('aria-describedby')).toBe('date-error');
  });

  it('associates mismatch and rules with their inputs and removes resolved errors', () => {
    const fixture = TestBed.createComponent(PasswordPairComponent);
    fixture.componentRef.setInput('password', 'StrongPassword123!');
    fixture.componentRef.setInput('confirmation', 'different');
    fixture.detectChanges();
    const host: HTMLElement = fixture.nativeElement;
    const [password, confirmation] = Array.from(host.querySelectorAll('input[type=password]'));
    const error = host.querySelector('.field-error');
    const rules = host.querySelector('.password-rules');
    expect(error?.id).toBeTruthy();
    expect(rules?.id).toBeTruthy();
    expect(confirmation.getAttribute('aria-describedby')).toBe(error?.id);
    expect(password.getAttribute('aria-describedby')).toBe(rules?.id);
    fixture.componentRef.setInput('confirmation', 'StrongPassword123!');
    fixture.detectChanges();
    expect(confirmation.hasAttribute('aria-describedby')).toBe(false);
    expect(host.querySelector('.field-error')).toBeNull();
  });
});
