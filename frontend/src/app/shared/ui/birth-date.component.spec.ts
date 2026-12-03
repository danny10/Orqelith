import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { BirthDateComponent } from './birth-date.component';

afterEach(() => TestBed.resetTestingModule());
describe('Birth date selection', () => {
  it('retains ISO value and renders leap day in local format', () => {
    TestBed.overrideComponent(BirthDateComponent, { set: { template: '' } });
    const fixture = TestBed.createComponent(BirthDateComponent);
    fixture.componentRef.setInput('value', '2000-02-29');
    fixture.detectChanges();
    const field = fixture.componentInstance;
    expect(field.display()).toBe('29/02/2000');
    field.openCalendar();
    expect(field.day()).toBe(29);
    expect(field.month()).toBe(1);
    const emitted = vi.fn();
    field.valueChange.subscribe(emitted);
    field.accept();
    expect(emitted).toHaveBeenCalledWith('2000-02-29');
    expect(field.opened()).toBe(false);
  });
  it('never emits a future birth date unless explicitly allowed', () => {
    TestBed.overrideComponent(BirthDateComponent, { set: { template: '' } });
    const fixture = TestBed.createComponent(BirthDateComponent);
    fixture.detectChanges();
    const field = fixture.componentInstance;
    field.year.set(field.today.getFullYear() + 1);
    field.month.set(0);
    field.day.set(1);
    const emitted = vi.fn();
    field.valueChange.subscribe(emitted);
    field.accept();
    expect(emitted).not.toHaveBeenCalled();
    fixture.componentRef.setInput('allowFuture', true);
    fixture.detectChanges();
    field.accept();
    expect(emitted).toHaveBeenCalledWith(`${field.today.getFullYear() + 1}-01-01`);
  });
});
