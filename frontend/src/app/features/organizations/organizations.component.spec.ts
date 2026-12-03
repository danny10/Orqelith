import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { Roles } from '../../core/auth/roles';
import { SessionStore } from '../../core/auth/session.store';
import { GlobalOrganizationsComponent } from './global-organizations.component';
import { OrganizationDetailComponent } from './organization-detail.component';
import { OrganizationPickerComponent } from './organization-picker.component';
import { OrganizationsComponent } from './organizations.component';
@Component({ selector: 'app-global-organizations', standalone: true, template: 'Global' })
class GlobalStub {}
@Component({ selector: 'app-organization-detail', standalone: true, template: 'Detail' })
class DetailStub {}
@Component({ selector: 'app-organizations', standalone: true, template: 'Picker' })
class PickerStub {}
afterEach(() => TestBed.resetTestingModule());
describe('Organizations route composition', () => {
  it('uses the global list, picker or selected company detail as appropriate', () => {
    const session = {
      roles: signal<string[]>([Roles.globalAdmin]),
      organizationId: signal<string | null>(null),
    };
    TestBed.configureTestingModule({ providers: [{ provide: SessionStore, useValue: session }] });
    TestBed.overrideComponent(OrganizationsComponent, {
      remove: {
        imports: [
          GlobalOrganizationsComponent,
          OrganizationDetailComponent,
          OrganizationPickerComponent,
        ],
      },
      add: { imports: [GlobalStub, DetailStub, PickerStub] },
    });
    const fixture = TestBed.createComponent(OrganizationsComponent);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Global');
    session.roles.set([Roles.companyAdmin]);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Picker');
    session.organizationId.set('org');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Detail');
  });
});
