import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { newProvision, ProvisionFieldsComponent } from './provision-fields.component';

describe('ProvisionFieldsComponent', () => {
  it('clears new-account credentials when switching to an existing account', () => {
    const fixture = TestBed.createComponent(ProvisionFieldsComponent);
    const model = newProvision();
    model.password = 'Synthetic!123';
    model.confirmarPassword = 'Synthetic!123';
    fixture.componentRef.setInput('model', model);
    let notifications = 0;
    fixture.componentInstance.changed.subscribe(() => notifications++);
    fixture.componentInstance.selectMode(true);
    expect(model.vincularExistente).toBe(true);
    expect(model.password).toBeNull();
    expect(model.confirmarPassword).toBeNull();
    expect(model.enviarInvitacion).toBe(false);
    expect(notifications).toBe(1);
  });
  it('does not permit existing-account mode for a required new administrator', () => {
    const fixture = TestBed.createComponent(ProvisionFieldsComponent);
    const model = newProvision();
    fixture.componentRef.setInput('model', model);
    fixture.componentRef.setInput('allowExisting', false);
    fixture.componentInstance.selectMode(true);
    expect(model.vincularExistente).toBe(false);
  });
});
