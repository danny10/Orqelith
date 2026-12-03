import { Roles } from '../../core/auth/roles';
import { formatSessionRoles } from '../../layout/session-role-label';
import { IconComponent } from '../../shared/ui/icon.component';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { SessionStore } from '../../core/auth/session.store';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [MatCardModule, MatButtonModule, RouterLink, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<section class="content dashboard-page">
  <div class="page-heading"><span class="eyebrow">RESUMEN DEL ESPACIO DE TRABAJO</span><h1>Panel principal</h1><p>Tu sesión está autenticada y tu organización está activa.</p></div>
  <div class="dashboard-banner"><div><span class="eyebrow">CONTEXTO EMPRESARIAL</span><h2>{{session.organizationName() || 'Organización seleccionada'}}</h2><p>Acceso activo · {{roleLabel()}}</p></div><a mat-stroked-button routerLink="/organizaciones">{{session.roles().includes(roleIds.globalAdmin) ? 'Organizaciones' : 'Mi organización'}}</a></div>
  <div class="dashboard-grid">
    <mat-card class="info-card"><mat-card-content><div class="info-icon"><app-icon name="building"/></div><span class="eyebrow">ORGANIZACIÓN</span><h3>{{session.organizationName() || 'Contexto activo'}}</h3><p>Datos aislados por empresa</p></mat-card-content></mat-card>
    <mat-card class="info-card"><mat-card-content><div class="info-icon"><app-icon name="users"/></div><span class="eyebrow">CUENTA ACTIVA</span><h3 class="break-text">{{session.email()}}</h3><p>{{roleLabel()}}</p></mat-card-content></mat-card>
    <mat-card class="info-card"><mat-card-content><div class="info-icon"><app-icon name="check"/></div><span class="eyebrow">SEGURIDAD</span><h3>Sesión protegida</h3><p>Acceso sujeto a permisos del backend</p></mat-card-content></mat-card>
  </div>
  <div class="empty-panel"><strong>Indicadores financieros</strong><p>Los KPI de cobros, pagos y saldos aparecerán al integrar las consultas reales. No mostramos cifras inventadas.</p></div>
</section>`,
})
export class DashboardComponent {
  readonly roleIds = Roles;
  readonly session = inject(SessionStore);
  readonly roleLabel = () =>
    formatSessionRoles(
      this.session.organizationRole() ? [this.session.organizationRole()!] : this.session.roles(),
    );
}
