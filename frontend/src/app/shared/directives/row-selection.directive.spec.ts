import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RowSelectionDirective } from './row-selection.directive';

@Component({
  selector: 'app-row-selection-test',
  standalone: true,
  imports: [RowSelectionDirective],
  template: `
    <table>
      <tbody>
        @for (index of [0, 1]; track index) {
          <tr [orqRowSelection]="checkbox">
            <td>
              <input
                #checkbox
                type="checkbox"
                [checked]="selected()[index]"
                [disabled]="disabled()"
                (change)="toggle(index)"
              />
            </td>
            <td class="data"><span>Registro</span></td>
            <td><button type="button" (click)="action()"><span>Editar</span></button></td>
            <td><a href="#" (click)="$event.preventDefault()">Ver</a></td>
          </tr>
        }
        <tr><td><input type="checkbox" /></td><td class="plain">Sin directiva</td></tr>
      </tbody>
    </table>
  `,
})
class RowSelectionHostComponent {
  readonly selected = signal([false, false]);
  readonly disabled = signal(false);
  readonly action = vi.fn();
  readonly toggle = vi.fn((index: number) => {
    this.selected.update((values) => values.map((value, i) => (i === index ? !value : value)));
  });
}

function setup() {
  const fixture = TestBed.createComponent(RowSelectionHostComponent);
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  const rows = Array.from(element.querySelectorAll('tr'));
  const click = (index: number, selector: string) => {
    rows[index].querySelector<HTMLElement>(selector)!.click();
    fixture.detectChanges();
  };
  return { fixture, host: fixture.componentInstance, rows, click };
}

describe('RowSelectionDirective', () => {
  it('toggles the existing checkbox once per row click and retains multiple selections', () => {
    const { host, click } = setup();
    click(0, '.data span');
    click(1, '.data');
    expect(host.selected()).toEqual([true, true]);
    click(0, '.data');
    expect(host.selected()).toEqual([false, true]);
    expect(host.toggle).toHaveBeenCalledTimes(3);
  });

  it('does not toggle twice when clicking the checkbox itself', () => {
    const { host, click } = setup();
    click(0, 'input');
    expect(host.selected()).toEqual([true, false]);
    expect(host.toggle).toHaveBeenCalledTimes(1);
  });

  it('preserves actions and links without changing selection', () => {
    const { host, click } = setup();
    click(0, 'button span');
    click(0, 'a');
    expect(host.action).toHaveBeenCalledOnce();
    expect(host.toggle).not.toHaveBeenCalled();
  });

  it('does not select a disabled checkbox or a row without the directive', () => {
    const { fixture, host, rows, click } = setup();
    host.disabled.set(true);
    fixture.detectChanges();
    click(0, '.data');
    click(2, '.plain');
    expect(host.toggle).not.toHaveBeenCalled();
    expect(rows[2].querySelector('input')!.checked).toBe(false);
  });
});
