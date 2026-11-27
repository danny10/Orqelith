import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
@Component({
  selector: 'app-skeleton',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="skeleton" role="status" [attr.aria-label]="label()"><span class="sr-only">{{label()}}</span>@for(row of lines();track row){<div class="line" aria-hidden="true"></div>}</div>`,
  styles: [
    `.skeleton{padding:20px;border:1px solid var(--border);border-radius:14px;background:var(--surface);display:grid;gap:16px;margin:14px 0}.line{height:20px;border-radius:6px;background:linear-gradient(90deg,var(--background),var(--border),var(--background));background-size:200% 100%;animation:shine 1.8s linear infinite}.line:nth-child(2n){width:82%}.sr-only{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%)}@keyframes shine{to{background-position:-200% 0}}@media(prefers-reduced-motion:reduce){.line{animation:none}}`,
  ],
})
export class SkeletonComponent {
  readonly label = input('Cargando información');
  readonly rows = input(5);
  readonly lines = computed(() =>
    Array.from({ length: Math.min(12, Math.max(1, this.rows())) }, (_, i) => i),
  );
}
