import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatAutocompleteHarness } from '@angular/material/autocomplete/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { describe, expect, it } from 'vitest';
import { CatalogSelectComponent } from './catalog-select.component';

@Component({
  standalone: true,
  imports: [CatalogSelectComponent],
  template: `<label for="catalog-test-document">Tipo de identificación<app-catalog-select inputId="catalog-test-document" label="Tipo de identificación" [options]="options" [value]="value()" (valueChange)="change($event)"/></label>`,
})
class LabeledCatalogHost {
  readonly options = [
    { value: 'NIT', label: 'NIT' },
    { value: 'RUT', label: 'RUT' },
  ];
  readonly value = signal('');
  readonly changes: string[] = [];
  change(v: string): void {
    this.changes.push(v);
    this.value.set(v);
  }
}

describe('Selector de catálogo', () => {
  it('closes on selection and retains the display label and selected value', async () => {
    const fixture = TestBed.createComponent(CatalogSelectComponent);
    fixture.componentRef.setInput('options', [
      { value: 'CO', label: 'Colombia' },
      { value: 'AF', label: 'Afganistán' },
    ]);
    fixture.componentRef.setInput('value', '');
    const selected: string[] = [];
    fixture.componentInstance.valueChange.subscribe((v) => {
      selected.push(v);
      fixture.componentRef.setInput('value', v);
    });
    fixture.detectChanges();
    const harness =
      await TestbedHarnessEnvironment.loader(fixture).getHarness(MatAutocompleteHarness);
    await harness.focus();
    await harness.enterText('Col');
    await harness.selectOption({ text: 'Colombia' });
    await fixture.whenStable();
    expect(await harness.isOpen()).toBe(false);
    expect(await harness.getValue()).toBe('Colombia');
    expect(selected).toEqual(['CO']);
  });
  it('cancels the native label click without canceling selection, and reopens intentionally', async () => {
    const fixture = TestBed.createComponent(LabeledCatalogHost);
    fixture.detectChanges();
    const harness =
      await TestbedHarnessEnvironment.loader(fixture).getHarness(MatAutocompleteHarness);
    const field: HTMLInputElement = fixture.nativeElement.querySelector('input');
    const label: HTMLLabelElement = fixture.nativeElement.querySelector('label');
    expect(label.control).toBe(field);
    await harness.focus();
    const clickOption = async (text: string) => {
      const panel = document.getElementById(field.getAttribute('aria-controls') ?? '');
      const option = Array.from(panel?.querySelectorAll('mat-option') ?? []).find(
        (o) => o.textContent?.trim() === text,
      );
      expect(option).toBeDefined();
      const event = new MouseEvent('click', { bubbles: true, cancelable: true });
      option!.dispatchEvent(event);
      expect(event.defaultPrevented).toBe(true);
      await fixture.whenStable();
      expect(await harness.isOpen()).toBe(false);
    };
    await clickOption('NIT');
    expect(fixture.componentInstance.value()).toBe('NIT');
    expect(await harness.getValue()).toBe('NIT');
    field.click();
    await fixture.whenStable();
    expect(await harness.isOpen()).toBe(true);
    await clickOption('Sin selección');
    expect(fixture.componentInstance.value()).toBe('');
    expect(await harness.getValue()).toBe('');
    expect(fixture.componentInstance.changes).toEqual(['NIT', '']);
  });
});
