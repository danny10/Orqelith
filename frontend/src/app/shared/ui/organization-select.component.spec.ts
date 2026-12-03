import { TestBed } from '@angular/core/testing';
import { MatAutocompleteHarness } from '@angular/material/autocomplete/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { describe, expect, it, vi } from 'vitest';
import { of, Subject } from 'rxjs';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { OrganizationSelectComponent } from './organization-select.component';

const page = {
  pagina: 1,
  tamanoPagina: 100,
  totalRegistros: 2,
  totalPaginas: 1,
  registros: [
    { id: 'a', nombre: 'Empresa A' },
    { id: 'b', nombre: 'Empresa B' },
  ],
};

describe('Selector de organizaciones', () => {
  it('ignores an old response as soon as a newer search is entered', () => {
    vi.useFakeTimers();
    const oldResponse = new Subject<typeof page>();
    const newResponse = new Subject<typeof page>();
    const destinations = vi.fn((query: string) => (query === 'old' ? oldResponse : newResponse));
    TestBed.configureTestingModule({
      providers: [{ provide: OrganizationManagementApi, useValue: { destinations } }],
    });
    const fixture = TestBed.createComponent(OrganizationSelectComponent);
    try {
      const component = fixture.componentInstance;
      component.searches.next('old');
      vi.advanceTimersByTime(200);
      expect(destinations).toHaveBeenCalledTimes(1);
      component.searches.next('new');
      oldResponse.next(page);
      expect(component.data()).toBeNull();
      vi.advanceTimersByTime(200);
      expect(destinations).toHaveBeenCalledTimes(2);
      const latest = { ...page, registros: [page.registros[1]] };
      newResponse.next(latest);
      expect(component.data()).toEqual(latest);
    } finally {
      fixture.destroy();
      vi.useRealTimers();
    }
  });
  it('prevents label activation and keeps selected organization after closing', async () => {
    TestBed.configureTestingModule({
      providers: [
        { provide: OrganizationManagementApi, useValue: { destinations: () => of(page) } },
      ],
    });
    const fixture = TestBed.createComponent(OrganizationSelectComponent);
    fixture.componentRef.setInput('onlyActive', false);
    fixture.componentInstance.data.set(page);
    const changes: string[] = [];
    fixture.componentInstance.valueChange.subscribe((v) => {
      changes.push(v);
      fixture.componentRef.setInput('value', v);
    });
    fixture.detectChanges();
    const harness =
      await TestbedHarnessEnvironment.loader(fixture).getHarness(MatAutocompleteHarness);
    const field: HTMLInputElement = fixture.nativeElement.querySelector('input');
    await harness.focus();
    const select = async (text: string) => {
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
    await select('Empresa A');
    expect(await harness.getValue()).toBe('Empresa A');
    field.click();
    await fixture.whenStable();
    expect(await harness.isOpen()).toBe(true);
    await select('Todas las empresas');
    expect(await harness.getValue()).toBe('');
    expect(changes).toEqual(['a', '']);
  });
});
