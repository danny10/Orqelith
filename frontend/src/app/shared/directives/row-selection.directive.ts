import { Directive, ElementRef, inject, input } from '@angular/core';

const INTERACTIVE =
  'a, button, input, select, textarea, label, summary, [contenteditable]:not([contenteditable="false"]), ' +
  '[tabindex], [role="button"], [role="link"], [role="checkbox"], [role="radio"], ' +
  '[role="switch"], [role="menuitem"], [role="combobox"], [role="textbox"]';

@Directive({
  selector: 'tr[orqRowSelection]',
  standalone: true,
  host: {
    class: 'orq-selectable-row',
    '(click)': 'selectRow($event)',
  },
})
export class RowSelectionDirective {
  readonly orqRowSelection = input.required<HTMLInputElement>();
  private readonly row = inject(ElementRef<HTMLTableRowElement>).nativeElement;

  selectRow(event: MouseEvent): void {
    const target = event.target;
    if (event.defaultPrevented || event.button !== 0 || !(target instanceof Element)) return;
    if (target.closest('tr') !== this.row) return;
    const interactive = target.closest(INTERACTIVE);
    if (interactive && interactive !== this.row && this.row.contains(interactive)) return;

    const checkbox = this.orqRowSelection();
    if (checkbox.type !== 'checkbox' || checkbox.matches(':disabled')) return;
    if (checkbox.closest('tr') !== this.row) return;
    checkbox.click();
  }
}
