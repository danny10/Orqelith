import type { CanDeactivateFn } from '@angular/router';
import type { Observable } from 'rxjs';

export interface CanLeave {
  canLeave(): boolean | Observable<boolean>;
}

export const canLeaveGuard: CanDeactivateFn<CanLeave> = (component) => component.canLeave();
