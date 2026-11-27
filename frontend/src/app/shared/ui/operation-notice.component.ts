import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  untracked,
} from '@angular/core';
import { NotificationService } from './notification.service';
@Component({
  selector: 'app-operation-notice',
  standalone: true,
  template: '',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OperationNoticeComponent {
  readonly notice = input.required<{ text: string; error: boolean } | null>();
  private readonly notifications = inject(NotificationService);
  constructor() {
    effect(() => {
      const n = this.notice();
      if (n)
        untracked(() => {
          if (n.error) this.notifications.error('No se pudo completar la operación', n.text);
          else this.notifications.success('Operación completada', n.text);
        });
    });
  }
}
