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
  styles: [
    `.toast{--tone:var(--success-text);background:var(--surface);color:var(--text);border-radius:12px;overflow:hidden;border:1px solid var(--border);box-shadow:0 12px 30px #102b2526}.toast.error{--tone:var(--danger)}.toast.warning{--tone:var(--warning-text)}.toast-content{display:flex;align-items:flex-start;padding:15px;gap:12px}.toast-icon{background:var(--hover-surface);color:var(--tone);width:36px;height:36px;border-radius:50%;display:grid;place-items:center;flex:none;font-size:20px}.toast-copy{min-width:0;flex:1;overflow-wrap:anywhere}.toast strong{color:var(--tone);display:block;font:600 14px/1.45 'Segoe UI',Arial,sans-serif}.toast p{margin:5px 0 0;color:var(--text);font-size:13px}.toast button{background:transparent;border:0;color:var(--muted);padding:4px}.toast-track{height:4px;background:var(--border)}.toast-progress{height:100%;background:var(--tone);transform-origin:left;animation:orq-toast-life linear forwards}.toast button:focus-visible{outline:2px solid var(--brand);border-radius:6px}.toast button:hover{background:var(--hover-surface);border-radius:6px}@media(prefers-reduced-motion:reduce){.toast-progress{animation-timing-function:steps(4,end)}}@keyframes orq-toast-life{to{transform:scaleX(0)}}`,
  ],
})
export class CorporateToastComponent {
  readonly data = inject<ToastData>(MAT_SNACK_BAR_DATA);
  readonly ref = inject(MatSnackBarRef<CorporateToastComponent>);
}
