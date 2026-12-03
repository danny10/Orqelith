import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { describe, expect, it } from 'vitest';
import { SessionStore } from '../../core/auth/session.store';
import { ProfileComponent } from './profile.component';
import { ProfileService, UserProfile } from './profile.service';

function setup(id: string) {
  const profile: UserProfile = {
    id,
    nombreCompleto: 'Synthetic user',
    email: 'synthetic@example.test',
    activo: true,
    roles: [],
  };
  TestBed.configureTestingModule({
    providers: [
      {
        provide: SessionStore,
        useValue: {
          tokens: signal({ userId: 'current' }),
          roles: signal([]),
          organizationId: signal(null),
          organizationRole: signal(null),
        },
      },
      { provide: ProfileService, useValue: { getMe: () => of(profile) } },
    ],
  });
  TestBed.overrideComponent(ProfileComponent, { set: { template: '' } });
  return TestBed.createComponent(ProfileComponent).componentInstance;
}

describe('ProfileComponent', () => {
  it('rejects a profile belonging to a different account', () => {
    const component = setup('other');
    expect(component.profile()).toBeNull();
    expect(component.error()).toContain('verificar');
    expect(component.pending()).toBe(false);
  });
  it('accepts a profile only for the active account', () => {
    const component = setup('current');
    expect(component.profile()?.id).toBe('current');
    expect(component.error()).toBe('');
  });
});
