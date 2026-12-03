import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { PasswordPairComponent } from './password-pair.component';

afterEach(() => TestBed.resetTestingModule());
describe('Password pair field', () => {
  it('does not expose passwords by default and flags mismatch', () => {
    const fixture = TestBed.createComponent(PasswordPairComponent);
    fixture.componentRef.setInput('password', 'SyntheticOnly123!');
    fixture.componentRef.setInput('confirmation', 'different');
    fixture.detectChanges();
    const fields = fixture.nativeElement.querySelectorAll('input[type=password]');
    expect(fields.length).toBe(2);
    expect(fixture.componentInstance.mismatch()).toBe(true);
    expect(fixture.componentInstance.passwordDescription()).toContain('-rules');
    fixture.componentRef.setInput('confirmation', 'SyntheticOnly123!');
    fixture.detectChanges();
    expect(fixture.componentInstance.mismatch()).toBe(false);
  });
  it('does not mark an untouched optional empty field invalid', () => {
    const fixture = TestBed.createComponent(PasswordPairComponent);
    fixture.componentRef.setInput('optional', true);
    fixture.componentRef.setInput('showErrors', true);
    fixture.detectChanges();
    expect(fixture.componentInstance.showRules()).toBe(false);
    expect(fixture.componentInstance.mismatch()).toBe(false);
    expect(fixture.componentInstance.passwordDescription()).toBeNull();
  });
});
