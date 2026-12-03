import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { provideRouter } from '@angular/router';
import { NotFoundComponent } from './not-found.component';
afterEach(() => TestBed.resetTestingModule());
describe('NotFoundComponent information', () => {
  it('provides an informational main region without credential fields', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const f = TestBed.createComponent(NotFoundComponent);
    f.detectChanges();
    const root = f.nativeElement as HTMLElement;
    expect(root.querySelector('main')?.textContent).toContain('La página solicitada no existe.');
    expect(root.querySelector('input[type="password"]')).toBeNull();
  });
});
