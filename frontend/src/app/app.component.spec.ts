import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AppComponent } from './app.component';
import { LoadingStore } from './core/auth/loading.store';
import { ErrorStore } from './core/auth/error.store';
import { SessionRevocationMonitor } from './core/auth/session-revocation-monitor.service';
import { SessionActivityMonitor } from './core/auth/session-activity-monitor.service';
import { NotificationService } from './shared/ui/notification.service';
afterEach(() => TestBed.resetTestingModule());
describe('Application feedback', () => {
  it('shows the loading indicator until all requests finish and reports an error once', () => {
    const error = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: SessionRevocationMonitor, useValue: {} },
        { provide: SessionActivityMonitor, useValue: {} },
        { provide: NotificationService, useValue: { error } },
      ],
    });
    const f = TestBed.createComponent(AppComponent);
    const loading = TestBed.inject(LoadingStore);
    const errors = TestBed.inject(ErrorStore);
    f.detectChanges();
    expect(f.nativeElement.querySelector('mat-progress-bar')).toBeNull();
    loading.start();
    loading.start();
    f.detectChanges();
    expect(f.nativeElement.querySelector('mat-progress-bar')).not.toBeNull();
    loading.stop();
    f.detectChanges();
    expect(f.nativeElement.querySelector('mat-progress-bar')).not.toBeNull();
    loading.stop();
    errors.show('Synthetic error');
    f.detectChanges();
    f.detectChanges();
    expect(f.nativeElement.querySelector('mat-progress-bar')).toBeNull();
    expect(error).toHaveBeenCalledTimes(1);
    expect(errors.message()).toBeNull();
  });
});
