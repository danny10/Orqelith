import { ChangeDetectionStrategy, Component, input } from '@angular/core';

const paths = {
  brand: 'M12 2 21 7v10l-9 5-9-5V7z M12 7l5 3v4l-5 3-5-3v-4z',
  building:
    'M4 22V4a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v18M2 22h20M9 22v-5h6v5M8 7h2m4 0h2M8 11h2m4 0h2',
  dashboard: 'M3 3h7v9H3zM14 3h7v5h-7zM14 12h7v9h-7zM3 16h7v5H3z',
  users:
    'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8M22 21v-2a4 4 0 0 0-3-4M16 3a4 4 0 0 1 0 8',
  key: 'M21 7a6 6 0 1 0-11.3 2.8L2 17.5V22h4v-3h3v-3l3.2-3.2A6 6 0 0 0 21 7ZM17 7h.01',
  lock: 'M6 11V7a6 6 0 0 1 12 0v4M4 11h16v11H4zM12 15v3',
  shieldCheck: 'M12 2 21 6v6c0 5-4 8-9 10-5-2-9-5-9-10V6zM8 12l3 3 5-6',
  eye: 'M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7-10-7-10-7zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z',
  eyeOff:
    'M3 3l18 18M10 5.2A12 12 0 0 1 12 5c6.4 0 10 7 10 7a17 17 0 0 1-3 3.7M6.4 6.4C3.6 8.4 2 12 2 12s3.6 7 10 7c1.8 0 3.4-.5 4.8-1.2',
  menu: 'M3 6h18M3 12h18M3 18h18',
  plus: 'M12 5v14M5 12h14',
  search: 'M10.5 18a7.5 7.5 0 1 0 0-15 7.5 7.5 0 0 0 0 15ZM16 16l5 5',
  more: 'M4 12h2M11 12h2M18 12h2',
  edit: 'M12 20H4v-8L16 0l8 8zM13 4l7 7',
  check: 'M20 6 9 17l-5-5',
  pause: 'M9 5v14M15 5v14',
  chevron: 'm9 18 6-6-6-6',
  close: 'M6 6l12 12M18 6 6 18',
  alert: 'M12 3 2 21h20L12 3zm0 6v5m0 3h.01',
  exit: 'M10 17l5-5-5-5m5 5H3m12-9h5v18h-5',
  calendar: 'M3 5h18v16H3zM7 2v6M17 2v6M3 10h18',
  history: 'M3 12a9 9 0 1 0 2-6M3 4v5h5m4-2v5l3 2',
  info: 'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20Zm0 9v6m0-10h.01',
} as const;
export type UiIcon = keyof typeof paths;
@Component({
  selector: 'app-icon',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.65" stroke-linecap="round" stroke-linejoin="round"><path [attr.d]="paths[name()]"/></svg>`,
  styles: [
    `:host{display:inline-flex;align-items:center;justify-content:center;flex:none;width:1.25em;height:1.25em;vertical-align:middle}svg{width:100%;height:100%}`,
  ],
})
export class IconComponent {
  readonly name = input.required<UiIcon>();
  readonly paths = paths;
}
