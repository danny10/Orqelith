import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
@Component({
  selector: 'app-sort-header',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<button type="button" (click)="sortChange.emit(field())" [attr.aria-label]="label()+'; ordenar '+(active()&&direction()==='asc'?'descendente':'ascendente')">{{label()}} <span aria-hidden="true">{{active()?(direction()==='asc'?'↑':'↓'):'↕'}}</span></button>`,
  styleUrl: './sort-header.component.css',
})
export class SortHeaderComponent {
  readonly field = input.required<string>();
  readonly label = input.required<string>();
  readonly active = input(false);
  readonly direction = input<'asc' | 'desc'>('asc');
  readonly sortChange = output<string>();
}
