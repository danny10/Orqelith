import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { IconComponent } from './icon.component';
afterEach(() => TestBed.resetTestingModule());
describe('Icon rendering', () => {
  it('keeps SVG decorative and uses the corporate stroke color', () => {
    const f = TestBed.createComponent(IconComponent);
    f.componentRef.setInput('name', 'brand');
    f.detectChanges();
    const svg = (f.nativeElement as HTMLElement).querySelector('svg')!;
    expect(svg.getAttribute('viewBox')).toBe('0 0 24 24');
    expect(svg.getAttribute('stroke')).toBe('currentColor');
    expect(svg.getAttribute('aria-hidden')).toBe('true');
    expect(svg.querySelector('path')?.getAttribute('d')).toBeTruthy();
  });
});
