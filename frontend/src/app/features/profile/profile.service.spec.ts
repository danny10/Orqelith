import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { environment } from '../../../environments/environment';
import { ProfileService, UserProfile } from './profile.service';

describe('ProfileService', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('consulta exclusivamente el perfil de la cuenta autenticada', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const service = TestBed.inject(ProfileService);
    const expected: UserProfile = {
      id: 'user-1',
      nombreCompleto: 'Usuario Demo',
      email: 'demo@example.test',
      activo: true,
      roles: ['Operador'],
    };
    let result: UserProfile | undefined;
    service.getMe().subscribe((value) => {
      result = value;
    });
    const request = TestBed.inject(HttpTestingController).expectOne(
      `${environment.authApi}/api/usuarios/me`,
    );
    expect(request.request.method).toBe('GET');
    request.flush({ success: true, message: '', data: expected });
    expect(result).toEqual(expected);
  });
});
