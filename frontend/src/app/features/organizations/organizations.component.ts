import { Roles } from '../../core/auth/roles';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { SessionStore } from '../../core/auth/session.store';
import { GlobalOrganizationsComponent } from './global-organizations.component';
import { OrganizationPickerComponent } from './organization-picker.component';
import { OrganizationDetailComponent } from './organization-detail.component';
@Component({
  selector: 'app-organizations-page',
  standalone: true,
  imports: [GlobalOrganizationsComponent, OrganizationPickerComponent, OrganizationDetailComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
@if(isGlobal()){<app-global-organizations/>}@else if(session.organizationId()){<app-organization-detail/>}@else{<app-organizations/>}
`,
})
export class OrganizationsComponent {
  readonly session = inject(SessionStore);
  readonly isGlobal = computed(() => this.session.roles().includes(Roles.globalAdmin));
}
