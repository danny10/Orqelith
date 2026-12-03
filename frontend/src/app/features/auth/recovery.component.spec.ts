import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { provideRouter } from '@angular/router';
import { RecoveryComponent } from './recovery.component';
afterEach(() => TestBed.resetTestingModule());
describe('RecoveryComponent information', () => {
  it('provides an informational main region without credential fields', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const f = TestBed.createComponent(RecoveryComponent);
    f.detectChanges();
    const root = f.nativeElement as HTMLElement;
    expect(root.querySelector('main')?.textContent).toContain(
      'Contacta al administrador por un canal autorizado.',
    );
    expect(root.querySelector('input[type="password"]')).toBeNull();
  });
});
