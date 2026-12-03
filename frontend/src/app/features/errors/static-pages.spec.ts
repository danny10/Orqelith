import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, describe, expect, it } from 'vitest';
import { ForbiddenComponent } from './forbidden.component';
import { NotFoundComponent } from './not-found.component';
import { RecoveryComponent } from '../auth/recovery.component';
afterEach(() => TestBed.resetTestingModule());
describe('Safe navigation from informational pages', () => {
  it('provides a way back after forbidden access', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const f = TestBed.createComponent(ForbiddenComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('403');
    expect(f.nativeElement.querySelector('a').getAttribute('href')).toBe('/organizaciones');
  });
  it('provides a return to home after a missing route', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const f = TestBed.createComponent(NotFoundComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('404');
    expect(f.nativeElement.querySelector('a').getAttribute('href')).toBe('/');
  });
  it('does not expose an unimplemented recovery form', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const f = TestBed.createComponent(RecoveryComponent);
    f.detectChanges();
    expect(f.nativeElement.querySelector('form')).toBeNull();
    expect(f.nativeElement.querySelector('a').getAttribute('href')).toBe('/auth/login');
  });
});
