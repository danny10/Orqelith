import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
@Component({
  selector: 'app-form-stepper',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<nav class="orq-stepper" aria-label="Pasos del formulario">@for(label of labels();track label;let i=$index){<button type="button" [class.current]="step()===i+1" [class.complete]="step()>i+1" [attr.aria-current]="step()===i+1?'step':null" [disabled]="busy()||i+1>step()" (click)="stepChange.emit(i+1)"><span>{{step()>i+1?'✓':i+1}}</span>{{label}}</button>}</nav>`,
  styleUrl: './form-stepper.component.css',
})
export class FormStepperComponent {
  readonly labels = input.required<readonly string[]>();
  readonly step = input.required<number>();
  readonly busy = input(false);
  readonly stepChange = output<number>();
}
