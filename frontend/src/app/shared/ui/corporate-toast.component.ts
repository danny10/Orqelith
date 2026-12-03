import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_SNACK_BAR_DATA, MatSnackBarRef } from '@angular/material/snack-bar';
import { IconComponent } from './icon.component';
export interface ToastData {
  kind: 'success' | 'error' | 'warning';
  title: string;
  description?: string;
  duration?: number;
}
@Component({
  selector: 'app-corporate-toast',
  standalone: true,
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="toast" [class]="'toast '+data.kind"><div class="toast-content"><span class="toast-icon"><app-icon [name]="data.kind==='success'?'check':'alert'"/></span><div class="toast-copy"><strong>{{data.title}}</strong>@if(data.description){<p>{{data.description}}</p>}</div><button type="button" aria-label="Cerrar notificación" (click)="ref.dismiss()"><app-icon name="close"/></button></div><div class="toast-track" aria-hidden="true"><div class="toast-progress" [style.animation-duration.ms]="data.duration ?? 4000"></div></div></div>`,
  styleUrl: './corporate-toast.component.css',
})
export class CorporateToastComponent {
  readonly data = inject<ToastData>(MAT_SNACK_BAR_DATA);
  readonly ref = inject(MatSnackBarRef<CorporateToastComponent>);
}
