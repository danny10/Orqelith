import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { provideRouter } from '@angular/router';
import { ForbiddenComponent } from './forbidden.component';
afterEach(() => TestBed.resetTestingModule());
describe('ForbiddenComponent information', () => {
  it('provides an informational main region without credential fields', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const f = TestBed.createComponent(ForbiddenComponent);
    f.detectChanges();
    const root = f.nativeElement as HTMLElement;
    expect(root.querySelector('main')?.textContent).toContain(
      'No tienes permiso para acceder a esta sección.',
    );
    expect(root.querySelector('input[type="password"]')).toBeNull();
  });
});
