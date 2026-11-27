import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
@Component({
  selector: 'app-sort-header',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<button type="button" (click)="sortChange.emit(field())" [attr.aria-label]="label()+'; ordenar '+(active()&&direction()==='asc'?'descendente':'ascendente')">{{label()}} <span aria-hidden="true">{{active()?(direction()==='asc'?'↑':'↓'):'↕'}}</span></button>`,
  styles: [
    `button{border:0;background:transparent;color:inherit;font:inherit;text-transform:inherit;padding:0;cursor:pointer;text-align:left;white-space:nowrap}span{margin-left:4px}button:focus-visible{outline:2px solid var(--brand-hover);outline-offset:3px}`,
  ],
})
export class SortHeaderComponent {
  readonly field = input.required<string>();
  readonly label = input.required<string>();
  readonly active = input(false);
  readonly direction = input<'asc' | 'desc'>('asc');
  readonly sortChange = output<string>();
}
