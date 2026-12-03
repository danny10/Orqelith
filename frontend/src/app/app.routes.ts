import { Roles } from './core/auth/roles';
import { canLeaveGuard } from './core/guards/can-leave.guard';
import { Routes } from '@angular/router';
import {
  authGuard,
  initialMfaGuard,
  initialPasswordGuard,
  pendingGlobalMfaGuard,
} from './core/guards/auth.guard';
import {
  organizationGuard,
  organizationDetailGuard,
  companyNavigationGuard,
} from './core/guards/organization.guard';
import { workflowGuard } from './core/guards/workflow.guard';
import { roleGuard } from './core/guards/role.guard';
export const routes: Routes = [
  {
    path: 'auth/login',
    canActivate: [pendingGlobalMfaGuard],
    loadComponent: () =>
      import('./features/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'auth/confirmar-correo',
    canActivate: [pendingGlobalMfaGuard],
    loadComponent: () =>
      import('./features/auth/confirm-email.component').then((m) => m.ConfirmEmailComponent),
  },
  {
    path: 'auth/recuperar',
    canActivate: [pendingGlobalMfaGuard],
    loadComponent: () =>
      import('./features/auth/recovery.component').then((m) => m.RecoveryComponent),
  },
  {
    path: 'auth/cambiar-contrasena-inicial',
    canActivate: [initialPasswordGuard],
    loadComponent: () =>
      import('./features/auth/password-change.component').then((m) => m.PasswordChangeComponent),
  },
  {
    path: 'auth/configurar-mfa',
    canActivate: [initialMfaGuard],
    loadComponent: () =>
      import('./features/auth/initial-mfa.component').then((m) => m.InitialMfaComponent),
  },
  { path: 'auth/registro', redirectTo: 'auth/login', pathMatch: 'full' },
  {
    path: '403',
    canActivate: [pendingGlobalMfaGuard],
    loadComponent: () =>
      import('./features/errors/forbidden.component').then((m) => m.ForbiddenComponent),
  },
  {
    path: '',
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    loadComponent: () => import('./layout/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'organizaciones' },
      {
        path: 'mi-espacio',
        loadComponent: () =>
          import('./features/personal-space/personal-space.component').then(
            (m) => m.PersonalSpaceComponent,
          ),
      },
      {
        path: 'organizaciones',
        canActivate: [companyNavigationGuard],
        loadComponent: () =>
          import('./features/organizations/organizations.component').then(
            (m) => m.OrganizationsComponent,
          ),
      },
      {
        path: 'seleccionar-organizacion',
        canActivate: [companyNavigationGuard],
        loadComponent: () =>
          import('./features/organizations/organization-picker.component').then(
            (m) => m.OrganizationPickerComponent,
          ),
      },
      {
        path: 'cuentas-personales',
        canActivate: [roleGuard],
        data: { roles: [Roles.globalAdmin] },
        loadComponent: () =>
          import('./features/personal-accounts/personal-accounts.component').then(
            (m) => m.PersonalAccountsComponent,
          ),
      },
      {
        path: 'usuarios',
        canActivate: [roleGuard],
        data: { roles: [Roles.globalAdmin] },
        loadComponent: () =>
          import('./features/organizations/organization-members.component').then(
            (m) => m.OrganizationMembersComponent,
          ),
      },
      {
        path: 'auditoria',
        canActivate: [roleGuard],
        data: { roles: [Roles.globalAdmin] },
        loadComponent: () =>
          import('./features/organizations/organization-audit.component').then(
            (m) => m.OrganizationAuditComponent,
          ),
      },
      {
        path: 'organizaciones/nueva',
        canDeactivate: [canLeaveGuard],
        canActivate: [roleGuard],
        data: { roles: [Roles.globalAdmin] },
        loadComponent: () =>
          import('./features/organizations/organization-detail.component').then(
            (m) => m.OrganizationDetailComponent,
          ),
      },
      {
        path: 'organizaciones/:id/usuarios',
        canActivate: [roleGuard, organizationDetailGuard],
        data: { roles: [Roles.globalAdmin, Roles.companyAdmin] },
        loadComponent: () =>
          import('./features/organizations/organization-members.component').then(
            (m) => m.OrganizationMembersComponent,
          ),
      },
      {
        path: 'organizaciones/:id/auditoria',
        canActivate: [roleGuard, organizationDetailGuard],
        data: { roles: [Roles.globalAdmin] },
        loadComponent: () =>
          import('./features/organizations/organization-audit.component').then(
            (m) => m.OrganizationAuditComponent,
          ),
      },
      {
        path: 'organizaciones/:id',
        canActivate: [roleGuard, organizationDetailGuard],
        data: {
          roles: [Roles.globalAdmin, Roles.companyAdmin, Roles.operator, Roles.consultation],
        },
        loadComponent: () =>
          import('./features/organizations/organization-detail.component').then(
            (m) => m.OrganizationDetailComponent,
          ),
      },
      {
        path: 'cambiar-contrasena',
        loadComponent: () =>
          import('./features/auth/password-change.component').then(
            (m) => m.PasswordChangeComponent,
          ),
      },
      {
        path: 'seguridad',
        loadComponent: () =>
          import('./features/auth/account-security.component').then(
            (m) => m.AccountSecurityComponent,
          ),
      },
      {
        path: 'mi-perfil',
        loadComponent: () =>
          import('./features/profile/profile.component').then((m) => m.ProfileComponent),
      },
      {
        path: 'sesiones',
        loadComponent: () =>
          import('./features/sessions/sessions.component').then((m) => m.SessionsComponent),
      },
      {
        path: 'estructura/sucursales/:id/asignaciones',
        canActivate: [organizationGuard, roleGuard],
        data: { roles: [Roles.globalAdmin, Roles.companyAdmin] },
        loadComponent: () =>
          import('./features/branch-assignments/branch-assignments.component').then(
            (m) => m.BranchAssignmentsComponent,
          ),
      },
      {
        path: 'flujos',
        canActivate: [organizationGuard, workflowGuard],
        loadComponent: () =>
          import('./features/workflows/workflows.component').then((m) => m.WorkflowsComponent),
      },
      {
        path: 'estructura',
        canActivate: [organizationGuard, roleGuard],
        data: { roles: [Roles.globalAdmin, Roles.companyAdmin] },
        loadComponent: () =>
          import('./features/structure/structure.component').then((m) => m.StructureComponent),
      },
      {
        path: 'modulos',
        canActivate: [organizationGuard, roleGuard],
        data: {
          roles: [Roles.globalAdmin, Roles.companyAdmin, Roles.operator, Roles.consultation],
        },
        loadComponent: () =>
          import('./features/modules/modules.component').then((m) => m.ModulesComponent),
      },
      {
        path: 'dashboard',
        canActivate: [organizationGuard, roleGuard],
        data: {
          roles: [Roles.globalAdmin, Roles.companyAdmin, Roles.operator, Roles.consultation],
        },
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
    ],
  },
  {
    path: '**',
    canActivate: [pendingGlobalMfaGuard],
    loadComponent: () =>
      import('./features/errors/not-found.component').then((m) => m.NotFoundComponent),
  },
];
