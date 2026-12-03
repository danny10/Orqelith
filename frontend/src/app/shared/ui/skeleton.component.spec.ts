import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { SkeletonComponent } from './skeleton.component';
afterEach(() => TestBed.resetTestingModule());
describe('Skeleton accessibility', () => {
  it('renders five decorative rows and a single accessible status by default', () => {
    const fixture = TestBed.createComponent(SkeletonComponent);
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelectorAll('.line[aria-hidden="true"]')).toHaveLength(5);
    expect(root.querySelectorAll('[role="status"]')).toHaveLength(1);
    expect(root.querySelector('[role="status"]')?.getAttribute('aria-label')).toBe(
      'Cargando información',
    );
  });
});
