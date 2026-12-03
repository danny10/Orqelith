import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { ConflictNoticeComponent } from './conflict-notice.component';
afterEach(() => TestBed.resetTestingModule());
describe('Conflict notice', () => {
  it('announces that the draft is retained and labels the busy action', () => {
    const f = TestBed.createComponent(ConflictNoticeComponent);
    f.componentRef.setInput('busy', true);
    f.detectChanges();
    const root = f.nativeElement as HTMLElement;
    expect(root.querySelector('[role="status"]')?.textContent).toContain('Tu borrador se conserva');
    expect(root.querySelector('button')?.textContent).toContain('Consultando');
    expect(root.querySelector('button')?.disabled).toBe(true);
  });
});
