import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { OperationNoticeComponent } from './operation-notice.component';
import { NotificationService } from './notification.service';
afterEach(() => TestBed.resetTestingModule());
describe('Operation notice', () => {
  it('clears the notice without emitting another toast', () => {
    const success = vi.fn(),
      error = vi.fn();
    TestBed.configureTestingModule({
      providers: [{ provide: NotificationService, useValue: { success, error } }],
    });
    const f = TestBed.createComponent(OperationNoticeComponent);
    f.componentRef.setInput('notice', { text: 'Saved', error: false });
    f.detectChanges();
    f.componentRef.setInput('notice', null);
    f.detectChanges();
    expect(success).toHaveBeenCalledTimes(1);
    expect(error).not.toHaveBeenCalled();
  });
});
