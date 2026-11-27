import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
@Component({
  selector: 'app-form-stepper',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<nav class="orq-stepper" aria-label="Pasos del formulario">@for(label of labels();track label;let i=$index){<button type="button" [class.current]="step()===i+1" [class.complete]="step()>i+1" [attr.aria-current]="step()===i+1?'step':null" [disabled]="busy()||i+1>step()" (click)="stepChange.emit(i+1)"><span>{{step()>i+1?'✓':i+1}}</span>{{label}}</button>}</nav>`,
  styles: [
    `.orq-stepper{display:flex;gap:10px;background:var(--surface);border:1px solid var(--border);border-radius:14px;padding:12px;margin-bottom:18px}.orq-stepper button{flex:1;display:flex;align-items:center;justify-content:center;gap:8px;border:0;background:transparent;color:var(--muted);font:inherit;cursor:pointer}.orq-stepper button span{display:grid;place-items:center;width:32px;height:32px;border-radius:50%;background:var(--background)}.orq-stepper .current,.orq-stepper .complete{color:var(--success-text);font-weight:600}.orq-stepper .current span,.orq-stepper .complete span{background:#059669;color:white}.orq-stepper button:disabled{cursor:default}@media(max-width:650px){.orq-stepper button{flex-direction:column;font-size:12px}}`,
  ],
})
export class FormStepperComponent {
  readonly labels = input.required<readonly string[]>();
  readonly step = input.required<number>();
  readonly busy = input(false);
  readonly stepChange = output<number>();
}
