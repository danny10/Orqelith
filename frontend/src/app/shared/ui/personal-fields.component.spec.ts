import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { newPersonal } from '../../core/api/personal-data';
import { GeographyService } from './geography.service';
import { PersonalFieldsComponent } from './personal-fields.component';

function setup() {
  const geo = {
    load: vi.fn(),
    regions: vi.fn(() => []),
    cities: vi.fn(() => []),
    errors: signal({}),
  };
  TestBed.configureTestingModule({ providers: [{ provide: GeographyService, useValue: geo }] });
  TestBed.overrideComponent(PersonalFieldsComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(PersonalFieldsComponent);
  const model = newPersonal({
    paisResidencia: 'CO',
    departamento: 'Atlantico',
    ciudad: 'Barranquilla',
  });
  fixture.componentRef.setInput('model', model);
  fixture.detectChanges();
  const changed = vi.fn();
  fixture.componentInstance.changed.subscribe(changed);
  return { component: fixture.componentInstance, model, geo, changed };
}
afterEach(() => TestBed.resetTestingModule());
describe('Personal fields', () => {
  it('resets dependent location data and does not emit on an unchanged selection', () => {
    const s = setup();
    s.component.set('paisResidencia', 'CO');
    expect(s.changed).not.toHaveBeenCalled();
    s.component.set('paisResidencia', 'MX');
    expect(s.model.departamento).toBeNull();
    expect(s.model.ciudad).toBeNull();
    expect(s.geo.load).toHaveBeenCalledWith('MX');
    expect(s.changed).toHaveBeenCalledTimes(1);
  });
  it('exposes validation on touch and clears errors after correction', () => {
    const s = setup();
    expect(s.component.error('primerNombre')).toBeUndefined();
    s.component.touch('primerNombre');
    expect(s.component.error('primerNombre')).toBeDefined();
    s.component.set('primerNombre', 'Synthetic');
    expect(s.component.error('primerNombre')).toBeUndefined();
  });
});
