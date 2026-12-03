import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
@Component({
  selector: 'app-skeleton',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="skeleton" role="status" [attr.aria-label]="label()"><span class="sr-only">{{label()}}</span>@for(row of lines();track row){<div class="line" aria-hidden="true"></div>}</div>`,
  styleUrl: './skeleton.component.css',
})
export class SkeletonComponent {
  readonly label = input('Cargando información');
  readonly rows = input(5);
  readonly lines = computed(() =>
    Array.from({ length: Math.min(12, Math.max(1, this.rows())) }, (_, i) => i),
  );
}
