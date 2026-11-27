import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { describe, expect, it, vi } from 'vitest';
import { NotificationService } from './notification.service';
import { CorporateToastComponent } from './corporate-toast.component';

describe('Notificación corporativa única', () => {
  it('uses the existing top-right toast and a matching finite countdown', () => {
    const openFromComponent = vi.fn();
    TestBed.configureTestingModule({
      providers: [{ provide: MatSnackBar, useValue: { openFromComponent } }],
    });
    const notifications = TestBed.inject(NotificationService);
    notifications.success('Configuración actualizada', 'Altas habilitadas');
    notifications.error('Operación no completada');
    notifications.warning('Revisa la configuración');
    expect(openFromComponent).toHaveBeenCalledTimes(3);
    for (const call of openFromComponent.mock.calls) {
      const [component, options] = call;
      expect(component).toBe(CorporateToastComponent);
      expect(options.horizontalPosition).toBe('end');
      expect(options.verticalPosition).toBe('top');
      expect(options.data.duration).toBe(options.duration);
      expect(options.duration).toBeGreaterThan(0);
    }
  });
});
