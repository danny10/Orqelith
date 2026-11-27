import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { OverlayModule } from '@angular/cdk/overlay';
import { UpperCasePipe } from '@angular/common';
import { A11yModule } from '@angular/cdk/a11y';
import { IconComponent } from './icon.component';
import { parseBirthDate, dateIso } from './calendar-date';
@Component({
  selector: 'app-birth-date',
  standalone: true,
  imports: [OverlayModule, A11yModule, IconComponent, UpperCasePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<div class="orq-combo date-control" cdkOverlayOrigin #origin="cdkOverlayOrigin"><input [attr.aria-label]="label() + ', día mes año'" placeholder="DD/MM/AAAA" maxlength="10" [value]="display()" [attr.aria-invalid]="invalid()" (blur)="blurred.emit()" (input)="typed($event)" (click)="openCalendar()" (keydown.alt.arrowdown)="openCalendar()"><button type="button" class="calendar-trigger" aria-label="Abrir calendario" [attr.aria-expanded]="opened()" (click)="opened()?opened.set(false):openCalendar()"><app-icon name="calendar"/></button></div>
<ng-template cdkConnectedOverlay [cdkConnectedOverlayOrigin]="origin" [cdkConnectedOverlayOpen]="opened()" [cdkConnectedOverlayHasBackdrop]="true" cdkConnectedOverlayBackdropClass="cdk-overlay-transparent-backdrop" (backdropClick)="opened.set(false)" (overlayKeydown)="onOverlayKey($event)">
<section class="orq-calendar" role="dialog" aria-modal="true" [attr.aria-label]="'Seleccionar '+label()" cdkTrapFocus [cdkTrapFocusAutoCapture]="true"><header><small><app-icon name="calendar"/> {{label() | uppercase}}</small><strong>{{day()}} de {{months[month()].toLowerCase()}} de {{year()}}</strong></header>
<div class="calendar-selects"><select aria-label="Mes" [value]="month()" (change)="setMonth($event)">@for(m of months;track $index){<option [value]="$index" [disabled]="!allowFuture()&&year()===today.getFullYear()&&$index>today.getMonth()">{{m}}</option>}</select><select cdkFocusInitial aria-label="Año" [value]="year()" (change)="setYear($event)">@for(y of years();track y){<option [value]="y">{{y}}</option>}</select></div>
<div class="calendar-grid">@for(w of weekdays;track $index){<span class="weekday">{{w}}</span>}@for(d of blanks();track $index){<span></span>}@for(d of days();track d){<button type="button" [class.selected]="day()===d" [attr.aria-pressed]="day()===d" [disabled]="future(d)" (click)="day.set(d);accept()">{{d}}</button>}</div>
<footer><button type="button" class="calendar-clear" (click)="valueChange.emit('');opened.set(false)">Limpiar</button></footer></section></ng-template>`,
  styles: [
    `:host{display:block;min-width:0}.date-control{position:relative}.calendar-trigger{position:absolute;right:5px;top:4px;width:36px;height:36px;border:0;background:transparent;color:var(--brand-hover);border-radius:6px;font-size:20px}.date-control input{padding-right:46px}`,
  ],
})
export class BirthDateComponent {
  readonly label = input('Fecha de nacimiento');
  readonly allowFuture = input(false);
  readonly value = input<string | null>(null);
  readonly invalid = input(false);
  readonly valueChange = output<string>();
  readonly blurred = output<void>();
  readonly today = new Date();
  readonly opened = signal(false);
  readonly months = [
    'Enero',
    'Febrero',
    'Marzo',
    'Abril',
    'Mayo',
    'Junio',
    'Julio',
    'Agosto',
    'Septiembre',
    'Octubre',
    'Noviembre',
    'Diciembre',
  ];
  readonly weekdays = ['L', 'M', 'M', 'J', 'V', 'S', 'D'];
  readonly years = computed(() => {
    const max = this.today.getFullYear() + (this.allowFuture() ? 10 : 0);
    return Array.from({ length: max - 1899 }, (_, i) => max - i);
  });
  readonly year = signal(this.today.getFullYear());
  readonly month = signal(this.today.getMonth());
  readonly day = signal(this.today.getDate());
  readonly blanks = computed(() =>
    Array.from({ length: (new Date(this.year(), this.month(), 1).getDay() + 6) % 7 }),
  );
  readonly days = computed(() =>
    Array.from({ length: new Date(this.year(), this.month() + 1, 0).getDate() }, (_, i) => i + 1),
  );
  readonly display = computed(() => {
    const v = this.value() ?? '';
    return /^\d{4}-\d{2}-\d{2}$/.test(v) ? v.split('-').reverse().join('/') : v;
  });
  typed(event: Event) {
    this.valueChange.emit(parseBirthDate((event.target as HTMLInputElement).value));
  }
  openCalendar() {
    const v = this.value() ?? '';
    const [y, m, d] = v.split('-').map(Number);
    const iso = dateIso(y, m - 1, d);
    const candidate = new Date(y, m - 1, d);
    if (
      iso === v &&
      candidate.getFullYear() === y &&
      candidate.getMonth() === m - 1 &&
      candidate.getDate() === d &&
      y >= 1900 &&
      (this.allowFuture() || candidate <= this.today)
    ) {
      this.year.set(y);
      this.month.set(m - 1);
      this.day.set(d);
    } else {
      this.year.set(this.today.getFullYear());
      this.month.set(this.today.getMonth());
      this.day.set(this.today.getDate());
    }
    this.opened.set(true);
  }
  setMonth(e: Event) {
    this.month.set(Number((e.target as HTMLSelectElement).value));
    this.day.set(1);
  }
  setYear(e: Event) {
    this.year.set(Number((e.target as HTMLSelectElement).value));
    if (
      !this.allowFuture() &&
      this.year() === this.today.getFullYear() &&
      this.month() > this.today.getMonth()
    )
      this.month.set(this.today.getMonth());
    this.day.set(1);
  }
  future(day: number) {
    return !this.allowFuture() && new Date(this.year(), this.month(), day) > this.today;
  }
  accept() {
    if (!this.future(this.day())) {
      this.valueChange.emit(dateIso(this.year(), this.month(), this.day()));
      this.opened.set(false);
    }
  }
  onOverlayKey(e: KeyboardEvent) {
    if (e.key === 'Escape') {
      e.preventDefault();
      this.opened.set(false);
    }
  }
}
